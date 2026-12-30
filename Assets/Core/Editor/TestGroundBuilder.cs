using UnityEditor;
using static TestGroundPixels;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TestGroundBuilder
{
    [MenuItem("Tools/Core/Build TestGround")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        const string folder = "Assets/Core/TestGround";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Core", "TestGround");
        var square = White;
        var smooth = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(folder + "/Smooth.physicsMaterial2D");
        if (!smooth)
        {
            smooth = new PhysicsMaterial2D("Smooth") { friction = 0, bounciness = 0 };
            AssetDatabase.CreateAsset(smooth, folder + "/Smooth.physicsMaterial2D");
        }

        GameObject Block(string name, float x, float y, float width, float height, Sprite sprite = null, bool trigger = false)
        {
            var obj = new GameObject(name);
            obj.transform.position = new Vector3(x, y);
            sprite ??= Surface(Mathf.RoundToInt(width * 16), Mathf.RoundToInt(height * 16), false);
            Render(obj, sprite, width, height, trigger ? -1 : 0);
            var box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            box.isTrigger = trigger;
            return obj;
        }

        void Ledge(float x, float y)
        {
            var ledge = Block("One Way", x, y, 3, .5f, Surface(48, 8, true));
            ledge.GetComponent<BoxCollider2D>().usedByEffector = true;
            var platform = ledge.AddComponent<PlatformEffector2D>();
            platform.useOneWay = true;
            platform.surfaceArc = 150;
        }

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        var rig = new GameObject("Camera Rig").AddComponent<TestGroundCamera>();
        rig.transform.position = new Vector3(-6, 3, 0);
        camera.transform.SetParent(rig.transform, false);
        camera.transform.localPosition = Vector3.back * 10;
        camera.orthographic = true;
        camera.orthographicSize = 7f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.08f, .10f, .15f);
        camera.gameObject.AddComponent<AudioListener>();
        var shake = camera.gameObject.AddComponent<CameraShakeHook>();
        var grid = new GameObject("Grid").AddComponent<SpriteRenderer>();
        grid.sprite = Grid();
        grid.drawMode = SpriteDrawMode.Tiled;
        grid.size = new Vector2(112, 48);
        grid.transform.position = new Vector3(12, 6, 0);
        grid.sortingOrder = -10;

        Block("Floor", -6, -.5f, 18, 1);
        Block("Shaft Left", -14.5f, 6, 1, 12);
        Block("Shaft Right", -10, 6, 1, 8);
        Ledge(-8, 10);
        Ledge(-5, 7.5f);
        Ledge(-2, 5);
        Ledge(-5, 2.5f);
        Block("Patrol Arena", 20, -.5f, 18, 1);
        Block("Portal Terrace", 35, 1, 12, 2);
        Block("End Wall", 40.5f, 5, 1, 6);
        Ledge(22, 2.5f);
        Ledge(25, 5);
        Ledge(28, 7.5f);
        var pit = new GameObject("DeathPit").AddComponent<BoxCollider2D>();
        pit.transform.position = new Vector3(7, -2.5f);
        pit.size = new Vector2(8, 1);
        pit.isTrigger = true;
        pit.gameObject.AddComponent<DeathPit>();

        var arc = new GameObject("Slash");
        arc.AddComponent<PixelFade>();
        var renderer = arc.AddComponent<SpriteRenderer>();
        renderer.sprite = Glow(false);
        renderer.sortingOrder = 10;
        var slash = PrefabUtility.SaveAsPrefabAsset(arc, folder + "/Slash.prefab");
        Object.DestroyImmediate(arc);
        string path = folder + "/BasicMelee.prefab";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?
            PrefabUtility.LoadPrefabContents(path) : new GameObject("Basic Melee");
        if (!source.TryGetComponent(out BasicMeleeWeapon weapon)) weapon = source.AddComponent<BasicMeleeWeapon>();
        weapon.slashPrefab = slash.GetComponent<PixelFade>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
        if (source.scene == scene) Object.DestroyImmediate(source);
        else PrefabUtility.UnloadPrefabContents(source);
        var kit = Data<EraLoadoutSO>("Loadout");
        kit.weaponPrefab = prefab.GetComponent<BasicMeleeWeapon>();
        EditorUtility.SetDirty(kit);
        AssetDatabase.SaveAssetIfDirty(kit);
        var config = Data<PlayerMovementConfig>("Movement");

        var hero = Block("Player", -6, .8f, .8f, 1.5f, Hero());
        rig.target = hero.transform;
        hero.layer = LayerMask.NameToLayer("Ignore Raycast");
        hero.GetComponent<BoxCollider2D>().sharedMaterial = smooth;
        var body = hero.AddComponent<Rigidbody2D>();
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.freezeRotation = true;
        body.gravityScale = config.gravityScale;
        var player = hero.AddComponent<PlayerController>();
        var avatar = hero.GetComponentInChildren<SpriteRenderer>();
        avatar.transform.localScale = new Vector3(1.3f, 1.33333f, 1);
        avatar.sortingOrder = 5;
        hero.AddComponent<HeroVisuals>().visual = avatar;
        shake.player = player;
        player.config = config;
        player.loadout = kit;
        player.respawn = new GameObject("Respawn").AddComponent<RespawnManager>();
        player.respawn.player = player;
        new GameObject("Passives").AddComponent<PassiveManager>();
        var hitstop = new GameObject("Hitstop").AddComponent<HitstopService>();

        var dummy = Block("DummyEnemy", 21, .8f, 1.25f, 1.5f, Enemy(false));
        dummy.layer = hero.layer;
        var dummyBody = dummy.AddComponent<Rigidbody2D>();
        dummyBody.freezeRotation = true;
        dummyBody.mass = 4;
        dummyBody.linearDamping = 5;
        var patrol = dummy.AddComponent<DummyEnemy>();
        patrol.target = player;
        patrol.warning = Render(dummy, square, 2.1f, 1.1f, 4);
        patrol.warning.enabled = false;
        var feedback = dummy.AddComponent<EnemyVisuals>();
        feedback.visual = dummy.GetComponentInChildren<SpriteRenderer>();
        feedback.visual.sortingOrder = 3;
        feedback.white = square;
        feedback.flash = Enemy(true);
        var frame = Render(dummy, square, 1.1f, .16f, 6);
        frame.color = new Color(.18f, .18f, .26f);
        frame.transform.localPosition = Vector3.up * .99f;
        var fill = Render(dummy, square, 1, .08f, 7);
        fill.color = new Color(1, .23f, .32f);
        fill.transform.localPosition = frame.transform.localPosition;
        feedback.fill = fill.transform;

        var bag = Object.Instantiate(dummy, new Vector3(13, .8f, 0), Quaternion.identity);
        bag.name = "Knockout Target";
        bag.layer = 0;
        bag.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
        var target = bag.GetComponent<DummyEnemy>();
        target.target = null;
        var swing = hero.AddComponent<RopeSwing>();
        player.traversal = swing;
        swing.target = target;
        var anchor = new GameObject("Swing Anchor");
        anchor.transform.position = new Vector3(7, 7.5f);
        swing.anchor = anchor.transform;
        Render(anchor, Echo(), .8f, .8f, 4).color = Color.cyan;
        var rope = Render(anchor, square, .075f, 6, 2);
        rope.color = new Color(.45f, .94f, 1);
        rope.transform.localPosition = new Vector3(-2.45f, -1.75f);
        rope.transform.up = new Vector3(4.9f, 3.5f);
        swing.rope = rope.transform;
        var grip = Render(rope.gameObject, square, 9, .035f, 3);
        grip.transform.localPosition = Vector3.down * .5f;
        grip.color = new Color(1, .79f, .22f);
        var leg = Render(hero, square, 1, .26f, 6);
        leg.transform.localPosition = new Vector3(.64f, -.19f);
        leg.color = Color.cyan;
        var boot = Render(leg.gameObject, square, .29f, 1.7f, 7);
        boot.transform.localPosition = Vector3.right * .43f;
        swing.boot = leg.transform;
        leg.gameObject.SetActive(false);
        UnityEventTools.AddPersistentListener(swing.knockout, shake.Request);
        UnityEventTools.AddPersistentListener(swing.knockout, hitstop.Freeze);
        var checkpoint = Block("Checkpoint", -1, .81f, 1.15f, 1.62f, Flag(), true).AddComponent<Checkpoint>();
        var flag = checkpoint.GetComponentInChildren<SpriteRenderer>();
        flag.color = new Color(.48f, .65f, .48f);
        UnityEventTools.AddObjectPersistentListener<SpriteRenderer>(checkpoint.activated, checkpoint.LightFlag, flag);
        var boss = Block("Dummy Boss Trigger", 37, 3.55f, 1.4f, 3.1f, Glow(true), true).AddComponent<BossTrigger>();
        boss.GetComponentInChildren<SpriteRenderer>().transform.localScale = new Vector3(1.45f, 1.8f, 1);
        var blink = CreateBlink();
        var picker = boss.gameObject.AddComponent<DreamEchoPicker>();
        picker.hitstop = hitstop;
        picker.blink = blink;
        picker.first = Reward("Swift Step", Sprint(), 1.2f, 1, "+20% run speed");
        picker.second = Reward("Cloud Leap", Leap(), 1, 1.15f, "+15% jump speed");
        UnityEventTools.AddPersistentListener(boss.entered, picker.Show);
        UnityEventTools.AddPersistentListener(player.respawn.respawned, picker.Close);
        var hud = new GameObject("HUD").AddComponent<TestGroundHUD>();
        hud.player = player;
        hud.heart = Heart().texture;
        hud.echo = Echo().texture;
        hud.blink = blink.GetComponent<CanvasGroup>();

        EditorSceneManager.SaveScene(scene, folder + "/TestGround.unity");
        Selection.activeGameObject = hero;
    }

    static DreamEchoPassiveSO Reward(string name, Sprite icon, float speed, float jump, string text)
    {
        var reward = Data<DreamEchoPassiveSO>(name);
        if (reward.icon) return reward;
        reward.icon = icon.texture;
        reward.description = text;
        reward.speedMultiplier = speed;
        reward.jumpMultiplier = jump;
        EditorUtility.SetDirty(reward);
        AssetDatabase.SaveAssetIfDirty(reward);
        return reward;
    }

    static T Data<T>(string name) where T : ScriptableObject
    {
        string path = "Assets/Core/TestGround/" + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static SpriteRenderer Render(GameObject parent, Sprite sprite, float w, float h, int order)
    {
        var visual = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        visual.transform.SetParent(parent.transform, false);
        visual.transform.localScale = new Vector3(w / sprite.bounds.size.x, h / sprite.bounds.size.y, 1);
        visual.sprite = sprite;
        visual.sortingOrder = order;
        return visual;
    }

    public static HeavyBlinkHook CreateBlink()
    {
        var canvas = new GameObject("Blink Canvas", typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        black.color = Color.black;
        var rect = black.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        black.gameObject.AddComponent<CanvasGroup>().alpha = 0;
        return black.gameObject.AddComponent<HeavyBlinkHook>();
    }
}
