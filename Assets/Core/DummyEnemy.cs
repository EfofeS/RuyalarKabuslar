using UnityEngine;

public class DummyEnemy : BaseEnemy
{
    public PlayerController target;
    public SpriteRenderer warning;
    public LayerMask terrain = 1;
    public float speed = 1.8f, windup = .48f, recovery = .85f;
    Rigidbody2D body;
    Collider2D victim;
    int facing = -1;
    float strikeAt, ready, recoil;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        if (target) victim = target.GetComponent<Collider2D>();
    }

    public override void ResetEncounter()
    {
        base.ResetEncounter();
        facing = -1;
        strikeAt = ready = recoil = 0;
        if (warning) warning.enabled = false;
    }

    public override void TakeDamage(int damage, Vector2 impulse)
    {
        base.TakeDamage(damage, impulse);
        recoil = Time.time + .1f;
    }

    void FixedUpdate()
    {
        if (!victim) return;
        float now = Time.time;
        Vector2 p = body.position;
        Vector2 delta = (Vector2)victim.bounds.center - p;
        if (strikeAt > 0)
        {
            warning.color = new Color(1, .34f, .06f, .4f + .3f * Mathf.Sin(now * 35));
            if (now < strikeAt) return;
            strikeAt = 0;
            ready = now + recovery;
            warning.color = Color.white;
            if (victim.bounds.Intersects(warning.bounds))
                target.TakeDamage(1, new Vector2(7 * facing, 5));
            return;
        }

        warning.enabled = now < ready - recovery + .09f;
        if (now < recoil || now < ready) return;
        if (Mathf.Abs(delta.x) < 2.25f && Mathf.Abs(delta.y) < 1.2f &&
            !Physics2D.Raycast(p, delta, delta.magnitude, terrain))
        {
            facing = delta.x < 0 ? -1 : 1;
            body.linearVelocityX = 0;
            strikeAt = now + windup;
            warning.transform.localPosition = Vector3.right * (1.32f * facing);
            warning.enabled = true;
            warning.color = new Color(1, .35f, .05f, .6f);
            return;
        }

        Vector2 ahead = Vector2.right * facing;
        if (Physics2D.Raycast(p, ahead, .8f, terrain) ||
            !Physics2D.Raycast(p + ahead * .85f, Vector2.down, 1.1f, terrain))
            facing *= -1;
        body.linearVelocityX = facing * speed;
    }
}
