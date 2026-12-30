using UnityEngine;

public sealed class StoneAgeLevel : MonoBehaviour
{
    public PlayerController player;
    public Camera view;
    public StoneRex rex;
    public StoneEncounter arena;
    public float arenaStart, arenaEnd, exit;
    public bool Finished { get; private set; }
    float startedAt, elapsed;
    GUIStyle label, banner;
    BaseEnemy[] enemies;

    int savedPicks;
    float stretch;
    Transform avatar;

    void Start()
    {
        startedAt = Time.time;
        player.respawn.CheckpointReached += () => savedPicks = PassiveManager.Instance.Count;
        player.respawn.respawned.AddListener(() => PassiveManager.Instance.RestoreCount(savedPicks));
        enemies = FindObjectsByType<BaseEnemy>(FindObjectsInactive.Include);
        avatar = player.transform.Find("Body");
        player.Jumped += () => stretch = .24f;
        player.Landed += () => stretch = -.23f;
        foreach (var enemy in enemies)
            enemy.Damaged += amount => ShowImpact(enemy.transform.position, amount);
        player.respawn.respawned.AddListener(StoneShot.Clear);
    }

    void ShowImpact(Vector3 point, int damage)
    {
        for (int i = 0; i < 6; i++)
        {
            var spark = Instantiate(player.transform.Find("Visor"), point + Vector3.back * 2, Quaternion.Euler(0, 0, i * 60));
            spark.localScale = new Vector3(.23f, .09f, .12f);
            var fade = spark.gameObject.AddComponent<PixelFade>();
            fade.velocity = spark.right * 4;
        }
        var label = new GameObject("Damage").AddComponent<TextMesh>();
        label.transform.position = point + Vector3.up * 1.8f + Vector3.back * 2;
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 48;
        label.characterSize = .09f;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = "-" + damage;
        var drift = label.gameObject.AddComponent<PixelFade>();
        drift.velocity = Vector3.up * 1.5f;
        drift.lifetime = .48f;
    }

    float nextTrail;
    void LateUpdate()
    {
        avatar.localScale = new Vector3(.76f * (1 - stretch), 1.5f * (1 + stretch), .24f);
        avatar.localPosition = new Vector3(0, .75f * stretch, -.5f);
        avatar.GetComponent<MeshRenderer>().enabled = !player.Flashing || Mathf.Repeat(Time.time, .14f) > .05f;
        stretch = Mathf.MoveTowards(stretch, 0, Time.deltaTime * 1.9f);
        if (player.Dashing && Time.time >= nextTrail)
        {
            nextTrail = Time.time + .035f;
            var trail = Instantiate(avatar, avatar.position + Vector3.forward * .25f, Quaternion.identity);
            trail.localScale *= .7f;
            trail.gameObject.AddComponent<PixelFade>().lifetime = .12f;
        }
        var p = player.transform.position;
        bool inArena = p.x >= arenaStart && p.x < arenaEnd;
        bool bossView = inArena && !rex.Defeated;
        float focusX = bossView ? (p.x + rex.transform.position.x) * .5f : p.x + 2;
        float fit = (Mathf.Abs(p.x - rex.transform.position.x) * .5f + 5) / Mathf.Max(.6f, view.aspect);
        float zoom = bossView ? Mathf.Clamp(fit, 6.4f, 11.2f) : 6.4f;
        view.orthographicSize = Mathf.MoveTowards(view.orthographicSize, zoom, Time.deltaTime * 7);
        float halfWidth = view.orthographicSize * view.aspect;
        float x = Mathf.Clamp(focusX, halfWidth, exit + 8 - halfWidth);
        if (bossView && arenaEnd - arenaStart > 2 * halfWidth)
            x = Mathf.Clamp(x, arenaStart + halfWidth, arenaEnd - halfWidth);
        view.transform.parent.position = new Vector3(x, Mathf.Max(view.orthographicSize - 2.4f, p.y + 1.2f), -20);
        if (Finished || !rex.Defeated || p.x < exit) return;
        elapsed = Time.time - startedAt;
        Finished = true;
    }

    Texture2D heart;

    static Texture2D MakeHeart()
    {
        string[] rows = { "0110110", "1111111", "1111111", "0111110", "0011100", "0001000" };
        var icon = new Texture2D(9, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[72];
        for (int row = 0; row < rows.Length; row++)
        for (int col = 0; col < rows[row].Length; col++)
        {
            if (rows[row][col] != '1') continue;
            int index = (6 - row) * 9 + col + 1;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int neighbour = index + dy * 9 + dx;
                if (pixels[neighbour].a == 0) pixels[neighbour] = new Color32(25, 16, 25, 255);
            }
            pixels[index] = Color.white;
        }
        icon.SetPixels32(pixels);
        icon.Apply(false, true);
        return icon;
    }

    void OnDestroy()
    {
        if (heart) Destroy(heart);
    }

    void DrawEnemyHealth()
    {
        if (enemies == null || Event.current.type != EventType.Repaint) return;
        if (!heart) heart = MakeHeart();
        var previous = GUI.color;
        int pixel = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 390f), 1, 3);
        int stride = pixel * 10;
        foreach (var enemy in enemies)
        {
            if (!enemy || !enemy.isActiveAndEnabled || enemy.Health <= 0) continue;
            if (enemy is StonePatrol patrol && !patrol.Emerged) continue;
            if (enemy is StoneRex || enemy is RiverCroc { arena: not null }) continue;
            var point = view.WorldToScreenPoint(enemy.transform.position + Vector3.up * 1.16f);
            if (point.z <= 0 || point.x < 0 || point.x > Screen.width) continue;
            float x = Mathf.Round(point.x - (enemy.maxHealth * stride - pixel) * .5f);
            float y = Mathf.Round(Screen.height - point.y) - 8 * pixel;
            for (int i = 0; i < enemy.maxHealth; i++)
            {
                GUI.color = i < enemy.Health ? new Color(1, .28f, .35f) : new Color(.42f, .36f, .43f);
                GUI.DrawTexture(new Rect(x + i * stride, y, 9 * pixel, 8 * pixel), heart);
            }
        }
        GUI.color = previous;
    }

    void OnGUI()
    {
        DrawEnemyHealth();
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            banner = new GUIStyle(label) { fontSize = 23, alignment = TextAnchor.MiddleCenter };
        }
        GUI.Box(new Rect(16, 14, 232, 65), GUIContent.none);
        GUI.Label(new Rect(27, 18, 210, 28), $"TAŞ DEVRİ    CAN {player.Health}/{player.maxHealth}", label);
        GUI.Label(new Rect(27, 43, 210, 26), $"İLERLEME  {Mathf.Clamp01(player.transform.position.x / exit):P0}", label);
        var spears = player.GetComponentInChildren<StoneSling>();
        if (spears)
        {
            string action = spears.NearRack ? "R  Doldur" : spears.Ammo == 0 ? "Boş" : "";
            GUI.Box(new Rect(16, 109, 232, 30), GUIContent.none);
            GUI.Label(new Rect(26, 110, 226, 28), $"MIZRAK  {spears.Ammo}/{StoneSling.Capacity}     {action}", label);
        }
        GUI.color = Color.cyan;
        GUI.DrawTexture(new Rect(26, 72, 204 * player.DashCharge, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var pick = PassiveManager.Instance ? PassiveManager.Instance.Latest : null;
        if (pick) GUI.Label(new Rect(26, 80, 240, 25), pick.name, label);
        if (player.transform.position.x < 20)
            GUI.Label(new Rect(22, 146, 780, 30), "A / D  Hareket     Space  Zıpla     Shift  Atıl     Sol tık  Vur     Sağ tık  İmlece mızrak at", label);

        if (arena && arena.Active)
            GUI.Label(new Rect(0, 24, Screen.width, 42), $"DALGA {arena.Wave}/3    •    KALAN {arena.Remaining}", banner);

        if (player.transform.position.x >= arenaStart && !rex.Defeated)
        {
            float width = Mathf.Min(430, Screen.width - 40);
            float x = (Screen.width - width) * .5f;
            GUI.Box(new Rect(x, 16, width, 71), GUIContent.none);
            GUI.Label(new Rect(x, 17, width, 36), "T. REX", banner);
            GUI.Box(new Rect(x + 12, 59, width - 24, 12), GUIContent.none);
            Color original = GUI.color;
            GUI.color = new Color(1, .36f, .20f);
            GUI.DrawTexture(new Rect(x + 12, 59, (width - 24) * rex.Health / rex.maxHealth, 12), Texture2D.whiteTexture);
            GUI.color = original;
            GUI.Label(new Rect(x, 90, width, 38), rex.Telegraph, banner);
        }
        if (Finished)
        {
            var area = new Rect((Screen.width - 340) * .5f, (Screen.height - 100) * .5f, 340, 100);
            GUI.Box(area, GUIContent.none);
            GUI.Label(area, $"BÖLÜM TAMAMLANDI\n{(int)elapsed / 60:00}:{(int)elapsed % 60:00}", banner);
        }
    }
}
