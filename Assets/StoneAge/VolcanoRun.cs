using UnityEngine;

public sealed class VolcanoRun : MonoBehaviour
{
    public PlayerController player;
    public Transform front, plume, plate, gate;
    public float Clock { get; private set; }
    float secondClimb, liftTime, gateHeight;
    bool unlocked;
    Rigidbody2D body;
    public Transform[] embers;
    public float distance = 66;
    public float speed = 4.5f;
    public bool Running { get; private set; }
    public bool Escaped { get; private set; }
    float elapsed;
    float lead;
    float climbTime;

    void Start()
    {
        body = player.GetComponent<Rigidbody2D>();
        player.respawn.respawned.AddListener(ResetRun);
        player.respawn.Fell += OnFall;
        ResetRun();
    }

    void OnFall()
    {
        if (!Running) return;
        float x = player.GetComponent<Rigidbody2D>().position.x - transform.position.x;
        elapsed = Mathf.Clamp(elapsed, 0, Mathf.Max(0, x / speed));
        if (x < 0) ResetRun();
    }

    void ResetRun()
    {
        Running = Escaped = false;
        elapsed = climbTime = secondClimb = liftTime = Clock = gateHeight = 0;
        unlocked = false;
        UpdateGate();
        front.gameObject.SetActive(false);
        plume.gameObject.SetActive(false);
    }

    void UpdateGate()
    {
        if (!gate || !plate) return;
        gate.localPosition = new Vector3(66.4f, 5 + gateHeight, 0);
        plate.localPosition = new Vector3(63.5f, unlocked ? -.06f : .08f, -.3f);
    }

    void FixedUpdate()
    {
        float x = player.transform.position.x - transform.position.x;
        if (Escaped || (!Running && (x < 0 || x >= distance))) return;
        if (!Running)
        {
            Running = true;
            front.gameObject.SetActive(true);
            plume.gameObject.SetActive(true);
        }
        float dt = Time.fixedDeltaTime;
        Clock += dt;
        if (!unlocked && x >= 61.65f && x <= 65.35f && body.position.y < 1.05f && body.position.y > .55f)
            unlocked = true;
        if (unlocked && gateHeight < 10)
        {
            gateHeight = Mathf.MoveTowards(gateHeight, 10, 14 * dt);
            UpdateGate();
        }
        bool first = x >= 23 && x < 34.6f && climbTime < 6;
        bool second = x >= 89 && x < 101 && secondClimb < 6;
        bool timing = ((x >= 60 && x < 78) || (x >= 118 && x < 138)) && liftTime < 7;
        if (first) climbTime += dt;
        if (second) secondClimb += dt;
        if (timing) liftTime += dt;
        elapsed += dt * (first || second ? .3f : timing ? .55f : 1);
        float edge = -7 + Mathf.Max(0, elapsed - 1.3f) * speed;
        lead = x - edge;
        front.localPosition = Vector3.right * edge;
        for (int i = 0; i < embers.Length; i++)
        {
            float t = Mathf.Repeat(elapsed * .73f + i * .147f, 1);
            float drift = (i % 2 == 0 ? -1 : 1) * (2 + i % 5);
            embers[i].localPosition = new Vector3(drift * t, 17 * t * (1 - t), 0);
        }
        if (x > 6 && x < distance - 3 && player.transform.position.y < -1.4f)
        {
            player.respawn.Fall();
            return;
        }
        if (lead < .38f)
        {
            player.respawn.Respawn();
            return;
        }
        if (x < distance) return;
        Running = false;
        Escaped = true;
        front.gameObject.SetActive(false);
        plume.gameObject.SetActive(false);
    }

    void OnGUI()
    {
        if (!Running) return;
        string message = elapsed < 2 ? "YANARDAĞ PATLADI!   SAĞA KOŞ" :
            $"LAV   {Mathf.Max(0, lead / speed):0.0} sn geride";
        float x = player.transform.position.x - transform.position.x;
        if ((x >= 21 && x < 34.6f) || (x >= 88 && x < 101))
            GUI.Box(new Rect((Screen.width - 360) * .5f, 56, 360, 30), "Duvara yaslan, Space ile karşı duvara sıçra");
        else if (x >= 55 && x < 67 && !unlocked)
            GUI.Box(new Rect((Screen.width - 320) * .5f, 56, 320, 30), "Kapıyı açmak için turkuaz plakaya bas");
        else if ((x >= 66 && x < 78) || (x >= 117 && x < 138))
            GUI.Box(new Rect((Screen.width - 320) * .5f, 56, 320, 30), "Turkuaz platformları yükselirken yakala");
        GUI.Box(new Rect((Screen.width - 282) * .5f, 18, 282, 30), message);
    }
}
