using UnityEngine;

public sealed class StonePatrol : BaseEnemy
{
    public enum Species { Raptor, Spitter, Horned, Pterosaur }

    public Species species;
    public PlayerController player;
    public StoneEncounter arena;
    public Material projectileMaterial;
    public float wakeDistance = 13;
    public float emergenceDelay;
    public int wave;
    public RiverSite cave;
    public GameObject model, warning;
    public Transform wing;

    enum Attack { None, Tell, Strike, Recover }
    Attack attack;
    Rigidbody2D body;
    BoxCollider2D feet;
    ContactFilter2D terrain;
    readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    Vector2 home, diveTarget;
    float deadline, nextAttack, nextJump, emergedAt, emergeAt = -1;
    bool emerged;
    int facing, jumpDirection;

    public bool Emerged => emerged;
    public bool Flying => species == Species.Pterosaur;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        feet = GetComponent<BoxCollider2D>();
        home = body.position;
        terrain = new ContactFilter2D { useTriggers = false };
        terrain.SetLayerMask(1 << LayerMask.NameToLayer("Default"));
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        HideInCave();
    }

    public override void ResetEncounter()
    {
        base.ResetEncounter();
        HideInCave();
    }

    void HideInCave()
    {
        emerged = false;
        emergeAt = -1;
        facing = -1;
        jumpDirection = 0;
        attack = Attack.None;
        body.simulated = false;
        model.SetActive(false);
        warning.SetActive(false);
    }

    void FixedUpdate()
    {
        float now = Time.time;
        Vector2 target = player.transform.position;
        if (!emerged)
        {
            if (arena && (!arena.Active || arena.Wave != wave)) return;
            if (cave && cave.Sealed) return;
            if (Vector2.Distance(target, home) > wakeDistance)
            {
                emergeAt = -1;
                return;
            }
            if (emergeAt < 0) emergeAt = now + emergenceDelay;
            if (now < emergeAt) return;
            emerged = true;
            emergedAt = now;
            nextAttack = now + 1.1f;
            nextJump = now;
            body.simulated = true;
            model.SetActive(true);
        }

        Vector2 offset = target - body.position;
        if (body.position.y < home.y - 9)
        {
            if (arena) ResetEncounter();
            else Die();
            return;
        }

        if (Flying) Fly(target, offset, now);
        else Run(offset, now);
        warning.SetActive(attack == Attack.Tell);
        model.transform.localScale = new Vector3(facing, 1, 1);
    }

    void Run(Vector2 offset, float now)
    {
        if (attack != Attack.Strike && Mathf.Abs(offset.x) > .22f) facing = offset.x > 0 ? 1 : -1;
        float distance = Mathf.Abs(offset.x);
        bool inRange = distance < 32 && Mathf.Abs(offset.y) < 6;
        bool levelTarget = Mathf.Abs(offset.y) < 1.4f;
        bool ground = Probe(body.position + Vector2.down * (feet.size.y * .5f - .04f), Vector2.down, .22f);
        if (ground) jumpDirection = 0;
        float speed = 0;
        int travel = facing;
        if (attack == Attack.Recover && now >= deadline) attack = Attack.None;

        switch (species)
        {
            case Species.Raptor:
                speed = inRange ? 5 : 0;
                break;
            case Species.Spitter:
                speed = inRange && distance > 7 ? 3.1f : 0;
                if (distance < 3 && levelTarget)
                {
                    travel = -facing;
                    speed = 2.7f;
                }
                if (attack == Attack.None && now >= nextAttack && inRange && distance < 10
                    && !Probe(body.position, offset.normalized, offset.magnitude))
                {
                    attack = Attack.Tell;
                    deadline = now + .55f;
                }
                if (attack == Attack.Tell)
                {
                    speed = 0;
                    if (now >= deadline)
                    {
                        StoneShot.Launch(transform, body.position, offset.normalized * 8.5f, projectileMaterial, true);
                        attack = Attack.Recover;
                        deadline = now + .4f;
                        nextAttack = now + 2.4f;
                    }
                }
                break;
            case Species.Horned:
                speed = inRange ? 2.5f : 0;
                if (attack == Attack.None && ground && levelTarget && distance < 8 && now >= nextAttack)
                {
                    attack = Attack.Tell;
                    deadline = now + .65f;
                }
                if (attack == Attack.Tell)
                {
                    speed = 0;
                    if (now >= deadline)
                    {
                        attack = Attack.Strike;
                        deadline = now + .65f;
                    }
                }
                if (attack == Attack.Strike)
                {
                    speed = 9.5f;
                    if (now >= deadline || Probe(body.position, Vector2.right * travel, .82f))
                    {
                        attack = Attack.Recover;
                        deadline = now + .9f;
                        nextAttack = now + 2.5f;
                    }
                }
                if (attack == Attack.Recover) speed = 0;
                break;
        }
        var v = body.linearVelocity;
        float look = feet.size.x * .5f + .5f;
        var ahead = body.position + Vector2.right * (travel * look);
        bool gap = !Probe(ahead, Vector2.down, 1.42f);
        bool step = Probe(body.position, Vector2.right * travel, look);
        bool pounce = species == Species.Raptor && distance < 3.8f && offset.y > .65f;
        if (ground && speed > 0 && (gap || step || pounce))
        {
            if (now >= nextJump)
            {
                v.y = species == Species.Raptor ? 14.8f : 12.8f;
                nextJump = now + .76f;
                jumpDirection = travel;
            }
            else if (gap || step) speed = 0;
        }
        v.x = jumpDirection == 0 ? travel * speed : jumpDirection * 6.2f;
        body.linearVelocity = v;
    }

    void Fly(Vector2 target, Vector2 offset, float now)
    {
        float cruiseHeight = Mathf.Clamp(target.y + 2.55f, home.y + 2.8f, home.y + 6.2f);
        Vector2 destination = new(target.x, cruiseHeight);
        if (arena)
            destination.x = Mathf.Clamp(destination.x, arena.entranceGate.transform.position.x + 1.25f,
                arena.exitGate.transform.position.x - 1.25f);
        float speed = 5.4f;
        if (now - emergedAt < .65f) destination.x = home.x;
        else if (attack == Attack.None && now >= nextAttack && Mathf.Abs(offset.x) < 9 && offset.y < -1)
        {
            attack = Attack.Tell;
            deadline = now + .46f;
            diveTarget = target + new Vector2(Mathf.Sign(offset.x) * 2, .12f);
        }
        if (attack == Attack.Tell)
        {
            destination = body.position;
            if (now >= deadline)
            {
                attack = Attack.Strike;
                deadline = now + .72f;
            }
        }
        if (attack == Attack.Strike)
        {
            destination = diveTarget;
            speed = 11;
            if (now >= deadline || Vector2.Distance(body.position, diveTarget) < .45f)
            {
                attack = Attack.Recover;
                deadline = now + .8f;
                nextAttack = now + 2.4f;
            }
        }
        if (attack == Attack.Recover && now >= deadline) attack = Attack.None;
        if (Mathf.Abs(offset.x) > .1f) facing = offset.x > 0 ? 1 : -1;
        wing.localRotation = Quaternion.Euler(0, 0, 22 * Mathf.Sin((now - emergedAt) * 16));
        body.MovePosition(Vector2.MoveTowards(body.position, destination, speed * Time.fixedDeltaTime));
    }

    bool Probe(Vector2 origin, Vector2 direction, float distance)
    {
        return Physics2D.Raycast(origin, direction, terrain, groundHits, distance) > 0;
    }

    public override void TakeDamage(int damage, Vector2 impulse)
    {
        if (species == Species.Horned && attack != Attack.Recover && impulse.x * facing < -.01f) return;
        base.TakeDamage(damage, Vector2.zero);
    }

    protected override void Die()
    {
        if (cave) cave.DelaySpawn();
        base.Die();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!emerged || !other.TryGetComponent(out PlayerController target)) return;
        float away = Mathf.Sign(target.transform.position.x - transform.position.x);
        int damage = species == Species.Horned && attack == Attack.Strike ? 2 : 1;
        target.TakeDamage(damage, new Vector2(away * 6, 5));
    }
}
