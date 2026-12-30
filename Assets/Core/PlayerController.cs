using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour, IDamageable
{
    public PlayerMovementConfig config;
    public EraLoadoutSO loadout;
    public BaseAbility traversal;
    public RespawnManager respawn;
    public int Facing { get; private set; } = 1;
    public event System.Action Jumped, Dashed, Landed;
    [Min(1)] public int maxHealth = 3;
    public int Health { get; private set; }
    public bool Dashing => Time.time < dashEnd;
    public float DashCharge => Mathf.Clamp01(1 - (dashReady - Time.time) / Mathf.Max(.001f, config.dashCooldown));
    public string State { get; private set; } = "IDLE";
    bool wasGrounded;
    public float invulnerability = .8f, hitStun = .16f;
    float protectedUntil, staggerUntil;
    public bool Flashing => Time.time < protectedUntil;
    public float JumpMultiplier { get; set; } = 1;

    public void RestoreCheckpointHealth(int value)
    {
        Health = Mathf.Clamp(value, 1, maxHealth);
        protectedUntil = Time.time + invulnerability;
    }

    public bool HealOne()
    {
        if (Health <= 0 || Health >= maxHealth) return false;
        Health++;
        return true;
    }

    public void RestoreHealth()
    {
        Health = maxHealth;
        protectedUntil = Time.time + invulnerability;
    }

    readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    Rigidbody2D body;
    BaseWeapon weapon;
    BaseAbility ability;
    float axis, jumpUntil = -1, groundedUntil = -1, dashEnd, dashReady, lockEnd;
    int dashDirection;
    bool held, rising, dashQueued, attackQueued, started;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        Health = maxHealth;
    }

    void Start()
    {
        started = true;
        Equip(loadout);
        if (PassiveManager.Instance) PassiveManager.Instance.Bind(this);
    }

    void OnEnable()
    {
        if (started && PassiveManager.Instance) PassiveManager.Instance.Bind(this);
    }

    void OnDisable()
    {
        if (PassiveManager.Instance) PassiveManager.Instance.Bind(null);
        ResetMotion();
    }

    public void Equip(EraLoadoutSO kit)
    {
        if (weapon) { weapon.Cancel(); weapon.gameObject.SetActive(false); Destroy(weapon.gameObject); }
        if (ability) { ability.Cancel(); ability.gameObject.SetActive(false); Destroy(ability.gameObject); }
        loadout = kit;
        weapon = kit && kit.weaponPrefab ? Instantiate(kit.weaponPrefab, transform, false) : null;
        ability = kit && kit.abilityPrefab ? Instantiate(kit.abilityPrefab, transform, false) : null;
    }

    void Update()
    {
        if (Time.timeScale == 0 || Time.time < staggerUntil) return;
        if (traversal && traversal.isActiveAndEnabled)
        {
            traversal.Tick(Time.deltaTime);
            if (traversal.MotionState != null) return;
        }
        attackQueued |= weapon && weapon.ReadAttack();
        var k = Keyboard.current;
        axis = k == null ? 0 : k.dKey.ReadValue() - k.aKey.ReadValue();
        held = k != null && k.spaceKey.isPressed;
        if (k != null)
        {
            if (k.spaceKey.wasPressedThisFrame) jumpUntil = Time.time + config.jumpBuffer;
            dashQueued |= k.leftShiftKey.wasPressedThisFrame;
            if (k.kKey.wasPressedThisFrame) ability?.Activate();
            if (k.kKey.wasReleasedThisFrame) ability?.Cancel();
        }
        if (Time.deltaTime > 0) ability?.Tick(Time.deltaTime);
    }

    void FixedUpdate()
    {
        var c = config;
        float now = Time.time;
        if (now < staggerUntil) return;
        if (traversal && traversal.isActiveAndEnabled && traversal.MotionState != null)
        {
            State = traversal.MotionState;
            Facing = 1;
            dashEnd = lockEnd = 0;
            groundedUntil = jumpUntil = -1;
            dashQueued = attackQueued = rising = wasGrounded = false;
            traversal.StepMotion(Time.fixedDeltaTime);
            return;
        }
        var v = body.linearVelocity;
        bool ground = false;
        int wall = 0;
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            var n = contacts[i].normal;
            if (n.y > .65f)
            {
                var support = contacts[i].collider.attachedRigidbody;
                if (v.y <= .1f || (support && v.y <= support.linearVelocity.y + .2f)) ground = true;
            }
            if (Mathf.Abs(n.x) > .8f) wall = n.x > 0 ? 1 : -1;
        }
        if (ground && !wasGrounded) Landed?.Invoke();
        if (ground) groundedUntil = now + c.coyoteTime;
        if (axis != 0 && now >= lockEnd && now >= dashEnd) Facing = axis > 0 ? 1 : -1;
        if (dashQueued && now >= dashReady)
        {
            dashDirection = Facing;
            dashEnd = now + c.dashDuration;
            dashReady = now + c.dashCooldown;
            Dashed?.Invoke();
            rising = false;
        }
        dashQueued = false;
        if (attackQueued && (now >= dashEnd || c.attackCancelsDash))
        {
            dashEnd = 0;
            weapon?.Attack(Facing);
        }
        attackQueued = false;
        if (now <= jumpUntil && (now >= dashEnd || c.jumpCancelsDash)
            && (now <= groundedUntil || wall != 0))
        {
            dashEnd = 0;
            if (now <= groundedUntil) v.y = c.jumpSpeed * JumpMultiplier;
            else
            {
                Facing = wall;
                v = new Vector2(wall * c.wallJump.x, c.wallJump.y);
                lockEnd = now + c.wallJumpLock;
            }
            jumpUntil = groundedUntil = -1;
            rising = true;
            ground = false;
            Jumped?.Invoke();
        }

        bool dashing = now < dashEnd;
        body.gravityScale = dashing ? 0 : c.gravityScale;
        if (dashing) v = Vector2.right * (dashDirection * c.dashSpeed);
        else
        {
            if (rising && !held && v.y > 0) v.y *= c.jumpCut;
            rising &= held && v.y > 0;
            if (now >= lockEnd)
            {
                var passives = PassiveManager.Instance;
                float speed = passives ? passives.ModifySpeed(c.speed) : c.speed;
                float rate = axis == 0 ? c.deceleration : c.acceleration;
                v.x = Mathf.MoveTowards(v.x, axis * speed, rate * Time.fixedDeltaTime);
            }
            if (!ground && wall * axis < 0) v.y = Mathf.Max(v.y, -c.wallSlideSpeed);
        }
        body.linearVelocity = v;
        wasGrounded = ground;
        State = dashing ? "DASH" : ground ? (axis == 0 ? "IDLE" : "RUN")
            : v.y > 0 ? "JUMP" : wall * axis < 0 ? "SLIDE" : "FALL";
    }

    public void TakeDamage(int damage, Vector2 impulse)
    {
        if (damage <= 0 || Dashing || Flashing || Health == 0) return;
        Health = Mathf.Max(0, Health - damage);
        if (Health == 0 && respawn)
        {
            respawn.Respawn();
            return;
        }
        ResetMotion();
        protectedUntil = Time.time + invulnerability;
        staggerUntil = Time.time + hitStun;
        State = "HIT";
        body.linearVelocity = impulse;
    }

    public void ResetMotion()
    {
        dashQueued = attackQueued = rising = false;
        dashEnd = dashReady = lockEnd = staggerUntil = 0;
        wasGrounded = false;
        State = "IDLE";
        jumpUntil = groundedUntil = -1;
        body.linearVelocity = Vector2.zero;
        if (config) body.gravityScale = config.gravityScale;
        weapon?.Cancel();
        ability?.Cancel();
        if (traversal) traversal.Cancel();
    }
}
