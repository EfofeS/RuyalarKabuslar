using UnityEngine;
using UnityEngine.InputSystem;

public class RiverSkills : BaseAbility
{
    public int Fish { get; private set; }
    public int Wood { get; private set; }
    public BasicMeleeWeapon melee;
    public GameObject strike;
    public UnityEngine.Events.UnityEvent knockout = new();
    float nextMelee, strikeUntil;
    RopeSwing[] ropes;
    RopeSwing active;
    public override string MotionState => active ? active.MotionState : null;
    RiverSite[] sites;
    bool[] savedSites;
    int savedWood, savedFish;
    RiverSite nearby, fishing;
    PlayerController hero;
    Rigidbody2D body;
    float progress;
    bool armed = true;

    void Awake()
    {
        ropes = GetComponents<RopeSwing>();
        foreach (var rope in ropes)
        {
            rope.findTarget = KickTarget;
            rope.knockout.AddListener(knockout.Invoke);
        }
        sites = FindObjectsByType<RiverSite>();
        hero = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        savedSites = new bool[sites.Length];
        hero.respawn.CheckpointReached += SaveProgress;
        hero.respawn.respawned.AddListener(RestoreProgress);
    }

    void SaveProgress()
    {
        savedWood = Wood;
        savedFish = Fish;
        for (int i = 0; i < sites.Length; i++)
            savedSites[i] = sites[i].Sealed || !sites[i].gameObject.activeSelf;
    }

    void RestoreProgress()
    {
        Wood = savedWood;
        Fish = savedFish;
        for (int i = 0; i < sites.Length; i++) sites[i].Restore(savedSites[i]);
    }

    public bool Eat()
    {
        if (Fish == 0 || !hero.HealOne()) return false;
        Fish--;
        return true;
    }

    public void Interact(RiverSite site)
    {
        if (!site || !site.isActiveAndEnabled || site.Sealed ||
            Vector2.Distance(body.position, site.transform.position) > 2.2f) return;
        if (site.kind == RiverSite.Kind.Tree) Wood++;
        else if (site.kind == RiverSite.Kind.Cave && Wood >= 3) Wood -= 3;
        else return;
        site.Use();
    }

    public void Cast(RiverSite site, float dt)
    {
        if (!site || site.kind != RiverSite.Kind.Fishing || Fish >= 2 ||
            Vector2.Distance(body.position, site.transform.position) > 2.2f)
        {
            StopFishing();
            return;
        }
        if (site != fishing)
        {
            StopFishing();
            fishing = site;
            fishing.marker.SetActive(true);
        }
        progress += dt;
        if (progress >= 1.6f)
        {
            Fish++;
            StopFishing();
        }
    }

    void StopFishing()
    {
        if (fishing) fishing.marker.SetActive(false);
        fishing = null;
        progress = 0;
    }

    public override void Tick(float dt)
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (!keys.eKey.isPressed)
        {
            armed = true;
            foreach (var rope in ropes) if (rope != active || MotionState == null) rope.Tick(dt);
        }
        if (MotionState != null)
        {
            active.Tick(dt);
            return;
        }
        if (keys.qKey.wasPressedThisFrame) Eat();
        if (keys.eKey.isPressed && armed)
        {
            Activate();
            if (MotionState != null) return;
        }
        nearby = null;
        float best = 2.2f;
        foreach (var site in sites)
        {
            if (!site.isActiveAndEnabled || site.Sealed) continue;
            if (site.kind == RiverSite.Kind.Vine) continue;
            float distance = Vector2.Distance(site.transform.position, body.position);
            if (distance > best) continue;
            nearby = site;
            best = distance;
        }
        if (keys.eKey.wasPressedThisFrame) Interact(nearby);
        Cast(keys.fKey.isPressed ? nearby : null, dt);
    }

    public override void Activate()
    {
        foreach (var swing in ropes)
        {
            swing.Tick(Time.deltaTime);
            if (swing.MotionState == null) continue;
            active = swing;
            armed = false;
            GetComponentInChildren<StoneSling>()?.Cancel();
            StopFishing();
            return;
        }
    }

    BaseEnemy KickTarget()
    {
        StonePatrol best = null;
        float distance = 10;
        foreach (var enemy in FindObjectsByType<StonePatrol>())
        {
            Vector2 offset = (Vector2)enemy.transform.position - body.position;
            if (!enemy.Emerged || offset.x < 1 || offset.magnitude >= distance || Mathf.Abs(offset.y) > 3) continue;
            best = enemy;
            distance = offset.magnitude;
        }
        return best;
    }

    public void Punch()
    {
        if (Time.time < nextMelee || MotionState != null) return;
        nextMelee = Time.time + melee.cooldown;
        strikeUntil = Time.time + .12f;
        strike.transform.localPosition = new Vector3(hero.Facing, 0, -1.2f);
        strike.SetActive(true);
        melee.Attack(hero.Facing);
    }

    void LateUpdate()
    {
        if (Time.time >= strikeUntil) strike.SetActive(false);
    }

    public override void StepMotion(float dt) => active.StepMotion(dt);

    public override void Cancel()
    {
        StopFishing();
        if (active) active.Cancel();
        active = null;
        if (strike) strike.SetActive(false);
    }

    void OnGUI()
    {
        GUI.Box(new Rect(16, Screen.height - 44, 250, 30), $"Q  Balık {Fish}/2   •   Odun {Wood}");
        string hint = "";
        if (MotionState != null) hint = "A / D  Sallan    Sol tık  Tekme    E bırak  Ayrıl";
        else if (nearby && nearby.isActiveAndEnabled && !nearby.Sealed)
            hint = nearby.kind switch
            {
                RiverSite.Kind.Tree => "E   Ağacı kır   +1 odun",
                RiverSite.Kind.Cave => "E   Mağarayı mühürle   3 odun",
                _ => Fish == 2 ? "Balık çantası dolu" : $"F basılı tut   Balık tut   {progress / 1.6f:P0}"
            };
        else foreach (var site in sites)
            if (site.kind == RiverSite.Kind.Vine && Mathf.Abs(site.transform.position.x - body.position.x) < 8)
                hint = "Zıpla ve E basılı tut   •   Sarmaşık";
        if (hint.Length > 0) GUI.Box(new Rect((Screen.width - 340) / 2, Screen.height - 85, 340, 30), hint);
    }
}
