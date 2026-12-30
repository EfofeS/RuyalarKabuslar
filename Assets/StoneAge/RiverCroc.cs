using UnityEngine;

public class RiverCroc : BaseEnemy
{
    public PlayerController player;
    public StoneEncounter arena;
    public GameObject model, signal;
    Rigidbody2D body;
    Vector2 home, target;
    float timer;
    bool sweep;
    int attacks;
    public bool Fighting => arena && arena.Active && arena.Wave == 3 && Health > 0;
    public string Cue => state == State.Warning ? (sweep ? "KUYRUK DALGASI • ZIPLA" : "ISIRIK • UZAKLAŞ") : "";
    enum State { Waiting, Warning, Bite, Return }
    State state;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        home = body.position;
        Prepare();
    }

    void Prepare()
    {
        state = State.Waiting;
        timer = 0;
        attacks = 0;
        sweep = false;
        model.SetActive(true);
        signal.SetActive(false);
        body.simulated = !arena;
    }

    public override void ResetEncounter()
    {
        base.ResetEncounter();
        Prepare();
    }

    void FixedUpdate()
    {
        if (arena && (!arena.Active || arena.Wave != 3)) return;
        if (!body.simulated)
        {
            body.simulated = true;
            model.SetActive(true);
        }
        Vector2 delta = (Vector2)player.transform.position - home;
        if (state == State.Waiting && Time.time >= timer && (arena || Mathf.Abs(delta.x) < 6))
        {
            sweep = arena && attacks++ % 2 == 1;
            target = home + new Vector2(Mathf.Clamp(delta.x, -4, 4), 1.35f);
            if (arena)
            {
                float x = Mathf.Clamp(player.transform.position.x, arena.entrance + .7f, arena.exitGate.transform.position.x - 2);
                target = new Vector2(sweep ? home.x : x, .84f);
            }
            model.transform.localScale = new Vector3(Mathf.Sign(delta.x), 1, 1);
            state = State.Warning;
            signal.SetActive(true);
            timer = Time.time + .65f;
        }
        if (state == State.Warning && Time.time >= timer)
        {
            signal.SetActive(false);
            state = State.Bite;
            timer = Time.time + (arena ? 1.7f : .95f);
            if (sweep)
            {
                var material = signal.GetComponent<MeshRenderer>().sharedMaterial;
                foreach (int side in new[] { -1, 1 })
                    StoneShot.Launch(transform, new Vector2(home.x, .42f), Vector2.right * (side * 8), material, true);
            }
        }
        if (state == State.Bite)
        {
            body.MovePosition(Vector2.MoveTowards(body.position, target, 12 * Time.fixedDeltaTime));
            if (Time.time >= timer) state = State.Return;
        }
        if (state == State.Return)
        {
            body.MovePosition(Vector2.MoveTowards(body.position, home, 4 * Time.fixedDeltaTime));
            if (Vector2.Distance(body.position, home) < .08f)
            {
                state = State.Waiting;
                timer = Time.time + 1.3f;
            }
        }
    }

    void OnGUI()
    {
        if (!Fighting) return;
        float x = Screen.width * .5f - 160;
        GUI.Box(new Rect(x, 66, 320, 52), $"NEHİR BEKÇİSİ    {Health} / {maxHealth}    {Cue}");
        Color original = GUI.color;
        GUI.color = new Color(1, .56f, .22f);
        GUI.DrawTexture(new Rect(x + 10, 100, 300f * Health / maxHealth, 8), Texture2D.whiteTexture);
        GUI.color = original;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (state == State.Bite && other.TryGetComponent(out PlayerController hero))
            hero.TakeDamage(1, new Vector2(model.transform.localScale.x * 6, 6));
    }
}
