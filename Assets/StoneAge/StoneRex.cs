using UnityEngine;

public sealed class StoneRex : BaseBoss
{
    enum Move { Dormant, Tell, Strike, Recover, Defeated }

    public PlayerController player;
    public GameObject jaws, warning, weakPoint, entranceGate, exitGate;
    public Material projectileMaterial;
    public float entrance, left, right;
    public bool Defeated => move == Move.Defeated;
    public bool Vulnerable => move == Move.Recover;
    public string Telegraph { get; private set; }
    Move move;
    Vector2 home, attackStart, attackTarget;
    Rigidbody2D body;
    float deadline;
    int attack, facing = -1;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        home = body.position;
    }

    void FixedUpdate()
    {
        if (move == Move.Defeated) return;
        if (move == Move.Dormant)
        {
            if (player.transform.position.x < entrance) return;
            entranceGate.SetActive(true);
            BeginTell();
            return;
        }

        if (move == Move.Strike && attack == 1)
            body.MovePosition(Vector2.MoveTowards(body.position, attackTarget, 14 * Time.fixedDeltaTime));
        if (Time.time < deadline) return;
        switch (move)
        {
            case Move.Tell:
                BeginStrike();
                break;
            case Move.Strike:
                move = Move.Recover;
                weakPoint.SetActive(true);
                deadline = Time.time + 1.85f;
                Telegraph = "SALDIR";
                break;
            case Move.Recover:
                attack = (attack + 1) % 3;
                BeginTell();
                break;
        }
    }

    void BeginTell()
    {
        move = Move.Tell;
        weakPoint.SetActive(false);
        warning.SetActive(true);
        attackStart = body.position;
        facing = player.transform.position.x < attackStart.x ? -1 : 1;
        jaws.transform.localScale = new Vector3(facing, 1, 1);
        attackTarget = new Vector2(Mathf.Clamp(attackStart.x + 15 * facing, left, right), attackStart.y);
        deadline = Time.time + 1.05f;
        Telegraph = attack == 0 ? "YER SARSINTISI — ZIPLA" : attack == 1 ? "HÜCUM — PLATFORM" : "ISIRIK — UZAKLAŞ";
    }

    void BeginStrike()
    {
        warning.SetActive(false);
        move = Move.Strike;
        deadline = Time.time + (attack == 1 ? 1 : .5f);
        if (attack == 0)
        {
            float floor = attackStart.y - 1.28f;
            StoneShot.Launch(transform, new Vector2(attackStart.x - 2.5f, floor), Vector2.left * 11, projectileMaterial, true);
            StoneShot.Launch(transform, new Vector2(attackStart.x + 2.5f, floor), Vector2.right * 11, projectileMaterial, true);
        }
        if (attack == 2 && Mathf.Abs(player.transform.position.y - attackStart.y) < 2.5f)
        {
            float distance = (player.transform.position.x - attackStart.x) * facing;
            if (distance >= 0 && distance < 6.5f) player.TakeDamage(1, new Vector2(facing * 8, 5));
        }
    }

    public override void TakeDamage(int damage, Vector2 impulse)
    {
        if (Vulnerable) base.TakeDamage(damage, Vector2.zero);
    }

    protected override void Die()
    {
        move = Move.Defeated;
        GetComponent<BoxCollider2D>().enabled = false;
        warning.SetActive(false);
        weakPoint.SetActive(false);
        entranceGate.SetActive(false);
        exitGate.SetActive(false);
        StoneShot.ClearHostile();
        Telegraph = "";
        died.Invoke();
        jaws.SetActive(false);
    }

    public override void ResetEncounter()
    {
        if (Defeated) return;
        base.ResetEncounter();
        body.position = home;
        attack = 0;
        move = Move.Dormant;
        Telegraph = "";
        jaws.transform.localScale = new Vector3(-1, 1, 1);
        entranceGate.SetActive(false);
        warning.SetActive(false);
        weakPoint.SetActive(false);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (move != Move.Strike || attack != 1 || !other.TryGetComponent(out PlayerController target)) return;
        target.TakeDamage(1, new Vector2(facing * 7, 5));
    }
}
