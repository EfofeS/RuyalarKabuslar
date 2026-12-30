using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

[RequireComponent(typeof(PlayerController))]
[DefaultExecutionOrder(-10)]
public class RopeSwing : BaseAbility
{
    public Transform anchor, rope, boot;
    public BaseEnemy target;
    // A route with multiple ropes can supply a different enemy for each kick.
    public bool routeRope;
    public System.Func<BaseEnemy> findTarget;
    public UnityEvent knockout = new();
    [Min(.1f)] public float length = 6;
    public float kickSpeed = 19;
    [Min(0)] public float freeDamping = .65f;
    Rigidbody2D body;
    PlayerController player;
    Collider2D victim;
    float angle, angularSpeed, flight, retryAt;
    bool attached, kickQueued, release, armed = true;
    public float grabRadius = 1.4f, pumpStrength = 2.4f;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
    Vector2 launch;

    public override string MotionState => flight > 0 ? "FLYING KICK" : attached ? "SWING" : null;
    Vector2 Pivot => anchor.position;
    Vector2 Grip => Pivot + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * length;
    bool InReach => Vector2.Distance(body.position, Grip) <= grabRadius;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        player = GetComponent<PlayerController>();
        if (target) victim = target.GetComponent<Collider2D>();
        Vector2 initial = rope.position - anchor.position;
        angle = Mathf.Atan2(initial.x, -initial.y);
        if (!routeRope) target.died.AddListener(ScheduleRetry);
    }

    void ScheduleRetry() => retryAt = Time.time + 3;

    public override void Activate()
    {
        if (!armed || !InReach || MotionState != null) return;
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
            if (contacts[i].normal.y > .65f) return;
        Vector2 tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        angularSpeed = (angularSpeed + Vector2.Dot(body.linearVelocity, tangent) / length) * .5f;
        attached = true;
        armed = false;
    }

    public override void Tick(float deltaTime)
    {
        bool held = Keyboard.current?.eKey.isPressed == true;
        if (!held) armed = true;
        if (held) Activate();
        if (!attached) return;
        if (Mouse.current?.leftButton.wasPressedThisFrame == true) QueueKick();
        release = !held && !kickQueued;
    }

    public void QueueKick()
    {
        if (attached) kickQueued = true;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        angularSpeed -= 40f / length * Mathf.Sin(angle) * dt;
        if (attached)
        {
            var keys = Keyboard.current;
            float input = keys == null ? 0 : keys.dKey.ReadValue() - keys.aKey.ReadValue();
            angularSpeed += input * pumpStrength * Mathf.Cos(angle) * dt;
            angularSpeed = Mathf.Clamp(angularSpeed, -3, 3);
        }
        else angularSpeed *= Mathf.Exp(-freeDamping * dt);
        angle += angularSpeed * dt;
        if (!attached && Mathf.Abs(angle) < .003f && Mathf.Abs(angularSpeed) < .008f)
            angle = angularSpeed = 0;
    }

    public override void StepMotion(float dt)
    {
        body.gravityScale = 0;
        if (attached)
        {
            if (kickQueued && angle >= -.12f && angularSpeed > 0)
            {
                attached = kickQueued = false;
                flight = .48f;
                boot.gameObject.SetActive(true);
                if (routeRope)
                {
                    target = findTarget?.Invoke();
                    victim = target ? target.GetComponent<Collider2D>() : null;
                }
                launch = target ? ((Vector2)target.transform.position - body.position).normalized * kickSpeed
                                : Vector2.right * kickSpeed;
            }
            else if (release)
            {
                body.linearVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (angularSpeed * length);
                Cancel();
                return;
            }
            else
            {
                body.linearVelocity = Vector2.ClampMagnitude((Grip - body.position) / dt, 18);
                return;
            }
        }
        body.linearVelocity = launch;
        flight -= dt;
        if (victim && victim.isActiveAndEnabled && victim.bounds.SqrDistance(boot.position) < .49f)
        {
            target.TakeDamage(target.Health, Vector2.right * 8);
            body.linearVelocity = new Vector2(5, 5);
            Cancel();
            knockout.Invoke();
        }
        else if (flight <= 0) Cancel();
    }

    public override void Cancel()
    {
        attached = kickQueued = release = false;
        flight = 0;
        if (boot) boot.gameObject.SetActive(false);
        if (body && player.config) body.gravityScale = player.config.gravityScale;
    }

    void OnDisable() => Cancel();

    void LateUpdate()
    {
        if (!routeRope && !target.gameObject.activeSelf && Time.time >= retryAt &&
            Mathf.Abs(body.position.x - target.transform.position.x) > 2) target.ResetEncounter();
        Vector2 end = Grip;
        Vector2 line = end - Pivot;
        rope.position = (Pivot + end) * .5f;
        rope.up = -line;
        rope.localScale = new Vector3(.075f, line.magnitude, 1);
    }

    void OnGUI()
    {
        if (routeRope || Time.timeScale == 0 || (!attached && !InReach)) return;
        GUI.Box(new Rect(Screen.width / 2f - 150, Screen.height - 78, 300, 32),
            attached ? (kickQueued ? "Kick ready" : "A / D   Swing      Left click   Kick") : "Jump + hold E   /   Grab rope");
    }
}
