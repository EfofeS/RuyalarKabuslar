using UnityEngine;
using UnityEngine.InputSystem;

// Keep the original prefab reference in the Stone Age loadout.
public sealed class StoneSling : BaseWeapon
{
    public Material shotMaterial;
    public const int Capacity = 5;
    public int Ammo { get; private set; } = Capacity;
    public bool NearRack { get; private set; }
    bool throwing;
    Vector2 aimPoint;
    float ready;
    Transform[] racks;
    RiverSkills skills;

    void Start()
    {
        skills = GetComponentInParent<RiverSkills>();
        var flags = FindObjectsByType<Checkpoint>();
        racks = System.Array.ConvertAll(flags, flag => flag.transform.Find("Spear rack"));
        skills.GetComponent<PlayerController>().respawn.respawned.AddListener(Refill);
    }

    void Refill() => Ammo = Capacity;

    void Update()
    {
        NearRack = false;
        foreach (var rack in racks)
            if (rack && Vector2.Distance(rack.position, transform.position) < 1.45f)
                NearRack = true;
        if (NearRack && Time.timeScale > 0 && Keyboard.current?.rKey.wasPressedThisFrame == true) Refill();
    }

    public bool Collect()
    {
        if (Ammo >= Capacity) return false;
        Ammo++;
        return true;
    }

    public override void Cancel() => throwing = false;

    public override bool ReadAttack()
    {
        var mouse = Mouse.current;
        if (mouse == null) return false;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            var view = Camera.main;
            if (!view || Ammo == 0 || Time.time < ready) return false;
            Vector3 pixel = mouse.position.ReadValue();
            pixel.z = view.WorldToScreenPoint(transform.position).z;
            aimPoint = view.ScreenToWorldPoint(pixel);
            throwing = true;
            return true;
        }
        if (!mouse.leftButton.wasPressedThisFrame) return false;
        throwing = false;
        return true;
    }

    public override void Attack(int facing)
    {
        if (!throwing) { skills.Punch(); return; }
        throwing = false;
        if (Time.time < ready || Ammo == 0) return;
        Vector2 origin = transform.position;
        Vector2 direction = (aimPoint - origin).normalized;
        if (direction == Vector2.zero) direction = Vector2.right * facing;
        Ammo--;
        ready = Time.time + .27f;
        StoneShot.Launch(transform.parent, origin + direction * .35f, direction * 21, shotMaterial, false, this);
    }
}
