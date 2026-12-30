using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Events;

public static class StoneAgeBuilder
{
    public const string ScenePath = "Assets/StoneAge/StoneAge.unity";
    const string Folder = "Assets/StoneAge/";
    const float RunLength = 148;
    const int Sections = 5;
    const float SectionWidth = 130;

    [MenuItem("Tools/Stone Age/Build Level 1")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rock = Paint("Sandstone", 0x916241);
        var ledge = Paint("Ochre", 0xe0a055);
        var wall = Paint("Basalt", 0x4b3537);
        var cave = Paint("Distant rock", 0x382933);
        var bone = Paint("Bone", 0xf0d6a5);
        var orange = Paint("Danger", 0xec6847);
        var cyan = Paint("Player and checkpoints", 0x55ded3);
        var olive = Paint("Rex", 0x667e48);
        var gold = Paint("Weak point", 0xffcf55);
        var shadow = Paint("Cave shadow", 0x211923);
        var fern = Paint("Thorn vine", 0x79904d);
        var wing = Paint("Pterosaur", 0xb78bca);

        var level = new GameObject("Stone Age Level").AddComponent<StoneAgeLevel>();
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 6.4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.10f, .075f, .11f);
        camera.transform.position = new Vector3(11.5f, 4, -20);
        camera.gameObject.AddComponent<AudioListener>();
        level.view = camera;

        var hero = new GameObject("Player");
        hero.transform.position = new Vector3(4, .79f);
        hero.layer = LayerMask.NameToLayer("Ignore Raycast");
        var body = hero.AddComponent<Rigidbody2D>();
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var player = hero.AddComponent<PlayerController>();
        hero.GetComponent<BoxCollider2D>().size = new Vector2(.78f, 1.5f);
        hero.GetComponent<BoxCollider2D>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Core/TestGround/Smooth.physicsMaterial2D");
        player.config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>("Assets/Core/TestGround/Movement.asset");
        player.maxHealth = 5;
        body.gravityScale = player.config.gravityScale;
        Cube(hero.transform, "Body", 0, 0, -.5f, .76f, 1.5f, cyan);
        Cube(hero.transform, "Visor", 0, .4f, -.85f, .6f, .22f, bone);
        level.player = player;
        var skills = hero.AddComponent<RiverSkills>();
        player.traversal = skills;
        skills.melee = hero.AddComponent<BasicMeleeWeapon>();
        skills.strike = Cube(hero.transform, "Strike", 1, 0, -1.2f, 1.35f, .32f, gold);
        skills.strike.SetActive(false);
        var rig = new GameObject("Camera rig").transform;
        rig.position = camera.transform.position;
        camera.transform.SetParent(rig, true);
        var shake = camera.gameObject.AddComponent<CameraShakeHook>();
        shake.player = player;
        var hitstop = new GameObject("Hitstop").AddComponent<HitstopService>();
        UnityEventTools.AddPersistentListener(skills.knockout, shake.Request);
        UnityEventTools.AddPersistentListener(skills.knockout, hitstop.Freeze);
        new GameObject("Passives").AddComponent<PassiveManager>();
        var blue = Paint("River", 0x278aa8);
        var bark = Paint("Bark", 0xb67545);
        Checkpoint(null, 4, 0, cyan, gold);

        var sling = new GameObject("Stone Sling").AddComponent<StoneSling>();
        sling.shotMaterial = bone;
        var weapon = PrefabUtility.SaveAsPrefabAsset(sling.gameObject, Folder + "StoneSling.prefab");
        Object.DestroyImmediate(sling.gameObject);
        var kit = AssetDatabase.LoadAssetAtPath<EraLoadoutSO>(Folder + "Stone Age Loadout.asset");
        if (!kit)
        {
            kit = ScriptableObject.CreateInstance<EraLoadoutSO>();
            AssetDatabase.CreateAsset(kit, Folder + "Stone Age Loadout.asset");
        }
        kit.weaponPrefab = weapon.GetComponent<StoneSling>();
        EditorUtility.SetDirty(kit);

        player.loadout = kit;
        player.respawn = new GameObject("Respawn").AddComponent<RespawnManager>();
        player.respawn.player = player;
        player.respawn.deathY = -7;
        Solid(null, "Start boundary", -1, 10, 2, 24, wall);
        for (int section = 0; section < Sections; section++)
        {
            float start = section * SectionWidth;
            float end = SectionWidth + (section == 4 ? RunLength : 0);
            string[] names = { "Flint Ridge", "Fern Ravine", "Fossil Basin", "Ash Cliffs", "Nest Approach" };
            var area = new GameObject($"0{section + 1} {names[section]}");
            area.transform.position = Vector3.right * start;
            var root = area.transform;
            float x = 0;

            for (int step = 0; step < 9; step++)
            {
                if (section == 4 && step == 2)
                {
                    Volcano(root, x, player, wall, rock, ledge, fern, bark, orange, gold);
                    x += RunLength;
                }
                float width = 7 + (step + section) % 3;
                float top = step == 0 ? 0 : ((step + section) % 4) * .43f;
                Solid(root, $"Stone shelf {step + 1}", x + width / 2, top - 1.1f, width, 2.2f, rock);
                Cube(root, "Shelf edge", x + width / 2, top - .17f, -.28f, width, .24f, ledge);
                if (step > 0 && (step + section) % 2 == 0)
                {
                    Platform(root, "Upper route", x + 1, top + 1.9f, 3.1f, ledge);
                    Platform(root, "Upper route", x + 4.7f, top + 2.9f, 3.1f, ledge);
                }

                if (step == 3)
                {
                    var pack = section switch
                    {
                        0 => new[] { StonePatrol.Species.Raptor, StonePatrol.Species.Pterosaur },
                        1 => new[] { StonePatrol.Species.Spitter, StonePatrol.Species.Raptor, StonePatrol.Species.Pterosaur },
                        2 => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Raptor },
                        3 => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Pterosaur, StonePatrol.Species.Raptor },
                        _ => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Spitter, StonePatrol.Species.Pterosaur }
                    };
                    PopulateCave(root, x + width * .53f, top, rock, shadow, player, olive, wing, fern, orange, gold, pack);
                }

                if (step is 1 or 5 or 7)
                    Thorns(root, x + width * .63f, top, step == 7 ? 1.9f : 1.4f, fern, orange, false);
                if (step == 2 || (step == 8 && section >= 1))
                    Thorns(root, x + width * .65f, top, 1.25f, fern, orange, false);
                if (step == 6 && section != 0)
                    Thorns(root, x + 3.8f, top + 3.75f, 1.65f, fern, orange, true);
                if (step is 0 or 1 or 2 or 4 or 6 or 8)
                    Tree(root, x + 1.6f, top, bark, fern, olive);
                float gap = step < 8 ? 2.1f + ((step + section) % 3) * .32f : 0;
                if (step == 4)
                {
                    gap = 9;
                    SwingVine(root, x + width + gap / 2, 6.8f, fern, bark);
                }
                if (step == 6)
                {
                    gap = 5;
                    float bank = x + width;
                    River(root, bank + gap / 2, 0, blue, cyan, gold, olive, player, section % 2 == 1);
                    Fishing(root, bank - .8f, top, cyan, gold);
                    Solid(root, "Riverbed", bank + gap / 2, -1.55f, gap, 1, rock);
                }
                x += width + gap;
            }

            Solid(root, "Low trail", (x + end) / 2, -1.1f, end - x + .02f, 2.2f, rock);
            for (int p = 0; p < 7; p++)
            {
                float bx = 5 + p * 18;
                float height = 4 + (p * 3 + section * 7) % 10;
                Cube(root, "Basalt silhouette", bx, height * .5f - 1, 5, 11, height, cave);
                Cube(root, "Basalt crown", bx + 1.5f, height - .2f, 4, 7, 3, cave);
                if (p % 2 == 1)
                {
                    Cube(root, "Fossil rib", bx + 2, 4.0f, 2.5f, .34f, 4.5f, wall);
                    Cube(root, "Fossil rib", bx + 2.8f, 4.75f, 2.5f, .34f, 4.5f, wall);
                    Cube(root, "Fossil rib", bx + 3.6f, 4.0f, 2.5f, .34f, 4.5f, wall);
                }
            }

            float trail = x + 4;
            float mouth = (trail + end) * .5f;
            if (section == Sections / 2)
            {
                var fight = area.AddComponent<StoneEncounter>();
                fight.entryCheckpoint = Checkpoint(root, x + 1.2f, 0, cyan, gold);
                level.arena = fight;
                fight.player = player;
                fight.entrance = start + trail + 1.4f;
                fight.entranceGate = Solid(root, "Arena entrance", trail, 13, .8f, 26, wall);
                fight.entranceGate.SetActive(false);
                fight.exitGate = Solid(root, "Arena exit", end - 1.7f, 13, .9f, 26, wall);
                Platform(root, "Arena perch west", trail + 7, 1.6f, 4.1f, ledge);
                Platform(root, "Arena perch east", end - 6, 2.35f, 4.1f, ledge);
                fight.croc = River(root, mouth - 2.6f, .58f, blue, cyan, gold, olive, player, true);
                fight.croc.arena = fight;
                fight.croc.maxHealth = 16;
                fight.croc.transform.localScale = Vector3.one * 1.6f;
                Fishing(root, mouth - 5.9f, 0, cyan, gold);
                fight.defenders = PopulateCave(root, mouth + 2.8f, 0, rock, shadow, player, olive, wing, fern, orange, gold,
                    new[] { StonePatrol.Species.Raptor, StonePatrol.Species.Spitter,
                        StonePatrol.Species.Horned, StonePatrol.Species.Pterosaur,
                        StonePatrol.Species.Raptor, StonePatrol.Species.Spitter }, true);
                for (int index = 0; index < fight.defenders.Length; index++)
                {
                    var defender = fight.defenders[index];
                    defender.arena = fight;
                    defender.wakeDistance = 40;
                    defender.wave = index / 2 + 1;
                    defender.emergenceDelay = .15f + .5f * (index % 2);
                }
            }
            else
            {
                Platform(root, "Fossil shelf", trail + 5, 1.85f, 5.8f, ledge);
                Platform(root, "Vine-crossing shelf", end - 7, 2.6f, 5, ledge);
                Thorns(root, trail + 6.5f, 0, 1.9f, fern, orange, false);
                Thorns(root, end - 7, 4, 1.75f, fern, orange, true);
                var pack = section switch
                {
                    0 => new[] { StonePatrol.Species.Spitter, StonePatrol.Species.Raptor },
                    1 => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Raptor },
                    3 => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Spitter, StonePatrol.Species.Pterosaur },
                    _ => new[] { StonePatrol.Species.Horned, StonePatrol.Species.Raptor, StonePatrol.Species.Pterosaur }
                };
                Thorns(root, end - 3.2f, 0, 1.35f, fern, orange, false);
                PopulateCave(root, mouth, 0, rock, shadow, player, olive, wing, fern, orange, gold, pack);
            }
        }

        var reward = new GameObject("Dream Echo");
        reward.transform.position = level.arena.exitGate.transform.position + new Vector3(1, -9, 0);
        var trigger = reward.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1, 18);
        var portal = reward.AddComponent<BossTrigger>();
        var picker = reward.AddComponent<DreamEchoPicker>();
        picker.first = AssetDatabase.LoadAssetAtPath<DreamEchoPassiveSO>("Assets/Core/TestGround/Swift Step.asset");
        picker.second = AssetDatabase.LoadAssetAtPath<DreamEchoPassiveSO>("Assets/Core/TestGround/Cloud Leap.asset");
        picker.hitstop = hitstop;
        picker.blink = TestGroundBuilder.CreateBlink();
        UnityEventTools.AddPersistentListener(portal.entered, picker.Show);
        UnityEventTools.AddPersistentListener(player.respawn.respawned, picker.Close);

        float nest = Sections * SectionWidth + RunLength;
        var den = new GameObject("08 T. rex Nest").transform;
        den.position = Vector3.right * nest;
        Solid(den, "Approach and nest floor", 34, -1.1f, 68, 2.2f, rock);
        Checkpoint(den, 8, 0, cyan, gold);
        var entry = Solid(den, "Arena entrance gate", 12, 12, 1, 24, wall);
        entry.SetActive(false);
        var exitGate = Solid(den, "Arena exit gate", 54, 12, 1, 24, wall);
        Solid(den, "Exit boundary", 68, 12, 1, 24, wall);
        for (int i = 0; i < 5; i++)
        {
            float px = 17 + i * 8;
            Cube(den, "Cave pillar", px, 3.5f, 4, 6, 13, cave);
            Cube(den, "Bone column", px + .8f, 3, 2, .4f, 5, wall);
        }
        Platform(den, "West dodge perch", 22, 1.65f, 4.2f, ledge);
        Platform(den, "Central dodge perch", 33, 2.35f, 4.2f, ledge);
        Platform(den, "East dodge perch", 44, 1.65f, 4.2f, ledge);
        for (int i = 0; i < 3; i++)
        {
            Cube(den, "Exit pillar", 60 + i * 1.8f, 2, .65f, .5f, 4, cyan);
            Cube(den, "Exit lintel", 60 + i * 1.8f, 4, .65f, 1.8f, .5f, cyan);
        }

        var rex = new GameObject("T. rex").AddComponent<StoneRex>();
        rex.transform.SetParent(den, false);
        rex.transform.localPosition = new Vector3(37, 1.65f);
        rex.maxHealth = 44;
        rex.player = player;
        rex.entrance = nest + 16;
        rex.left = nest + 17;
        rex.right = nest + 49;
        rex.entranceGate = entry;
        rex.exitGate = exitGate;
        rex.projectileMaterial = orange;
        var rexBody = rex.GetComponent<Rigidbody2D>();
        rexBody.bodyType = RigidbodyType2D.Kinematic;
        rexBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        var hit = rex.gameObject.AddComponent<BoxCollider2D>();
        hit.isTrigger = true;
        hit.size = new Vector2(4.2f, 2.7f);
        var model = new GameObject("Box silhouette");
        model.transform.SetParent(rex.transform, false);
        model.transform.localScale = new Vector3(-1, 1, 1);
        rex.jaws = model;
        Cube(model.transform, "Torso", 0, .55f, -.6f, 3.3f, 2.3f, olive);
        Cube(model.transform, "Neck", 1.55f, 1.4f, -.6f, 1.5f, 2.3f, olive);
        Cube(model.transform, "Skull", 2.85f, 2.1f, -.72f, 2.2f, 1.45f, olive);
        Cube(model.transform, "Jaw", 2.8f, 1.25f, -.8f, 1.85f, .35f, wall);
        Cube(model.transform, "Eye", 3.42f, 2.42f, -1.08f, .29f, .28f, gold);
        Cube(model.transform, "Teeth", 3f, 1.5f, -1.08f, .88f, .2f, bone);
        Cube(model.transform, "Tail base", -2.05f, .6f, -.55f, 1.6f, .85f, olive);
        Cube(model.transform, "Tail tip", -3.23f, .98f, -.52f, 1.15f, .5f, olive);
        Cube(model.transform, "Forelimb", 1.7f, .25f, -1.12f, .8f, .25f, gold);
        Cube(model.transform, "Front leg", .83f, -.84f, -.83f, .73f, 1.6f, olive);
        Cube(model.transform, "Rear leg", -.88f, -.84f, -.8f, .76f, 1.6f, olive);
        rex.warning = Cube(model.transform, "Attack warning", 0, 3.18f, -1, 2.5f, .18f, orange);
        rex.weakPoint = Cube(model.transform, "Weak point", .22f, .58f, -1.2f, 1.6f, .75f, gold);
        rex.warning.SetActive(false);
        rex.weakPoint.SetActive(false);
        level.rex = rex;
        level.arenaStart = nest + 12;
        level.arenaEnd = nest + 54;
        level.exit = nest + 61;
        rig.position = new Vector3(12, 4, -20);

        foreach (var site in Object.FindObjectsByType<RiverSite>())
        {
            if (site.kind != RiverSite.Kind.Vine) continue;
            var swing = hero.AddComponent<RopeSwing>();
            swing.routeRope = true;
            swing.anchor = site.transform;
            swing.rope = site.marker.transform;
            swing.boot = Cube(hero.transform, "Kick", .64f, -.19f, -1.2f, 1.35f, .32f, gold).transform;
            swing.boot.gameObject.SetActive(false);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(item => item.path == ScenePath))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    static Material Paint(string name, int rgb)
    {
        string path = Folder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Cube(Transform parent, string name, float x, float y, float z, float width, float height, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = new Vector3(x, y, z);
        cube.transform.localScale = new Vector3(width, height, .24f);
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        return cube;
    }

    static GameObject Solid(Transform parent, string name, float x, float y, float width, float height, Material material)
    {
        var block = new GameObject(name);
        block.transform.SetParent(parent, false);
        block.transform.localPosition = new Vector3(x, y);
        block.AddComponent<BoxCollider2D>().size = new Vector2(width, height);
        Cube(block.transform, "Box", 0, 0, 0, width, height, material);
        return block;
    }

    static void Platform(Transform parent, string name, float x, float y, float width, Material material)
    {
        var block = Solid(parent, name, x, y, width, .4f, material);
        block.GetComponent<BoxCollider2D>().usedByEffector = true;
        block.AddComponent<PlatformEffector2D>().surfaceArc = 150;
    }

    static Checkpoint Checkpoint(Transform parent, float x, float floor, Material pole, Material lit)
    {
        var block = new GameObject("Checkpoint");
        block.transform.SetParent(parent, false);
        block.transform.localPosition = new Vector3(x, floor + .8f);
        var checkpoint = block.AddComponent<Checkpoint>();
        var trigger = block.GetComponent<BoxCollider2D>();
        trigger.size = new Vector2(1.3f, 1.65f);
        trigger.isTrigger = true;
        Cube(block.transform, "Pole", 0, 0, -.25f, .18f, 1.6f, pole);
        Cube(block.transform, "Flag", .35f, .52f, -.25f, .72f, .42f, pole);
        var glow = Cube(block.transform, "Activated", .35f, .52f, -.55f, .72f, .42f, lit);
        glow.SetActive(false);
        UnityEventTools.AddBoolPersistentListener(checkpoint.activated, glow.SetActive, true);
        var rack = new GameObject("Spear rack").transform;
        rack.SetParent(block.transform, false);
        rack.localPosition = Vector3.right * 1.15f;
        for (int i = -1; i <= 1; i++)
        {
            Cube(rack, "Shaft", i * .26f, -.16f, -.45f, .07f, 1.25f, lit);
            Cube(rack, "Tip", i * .26f, .49f, -.45f, .16f, .16f, pole).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        Cube(rack, "Rack", 0, -.45f, -.55f, .93f, .32f, pole);
        return checkpoint;
    }

    static void SwingVine(Transform root, float x, float y, Material fern, Material bark)
    {
        var vine = new GameObject("Swing vine").AddComponent<RiverSite>();
        vine.kind = RiverSite.Kind.Vine;
        vine.transform.SetParent(root, false);
        vine.transform.localPosition = new Vector3(x, Mathf.Max(8.35f, y + .65f), 0);
        vine.marker = Cube(vine.transform, "Vine", 0, -3, 0, .075f, 6, fern);
        Cube(vine.transform, "Branch", 0, 0, 0, 2, .4f, bark);
    }

    static void Volcano(Transform parent, float x, PlayerController player, Material wall, Material rock,
        Material ledge, Material fern, Material bark, Material orange, Material gold)
    {
        var run = new GameObject("Volcano escape").AddComponent<VolcanoRun>();
        var root = run.transform;
        root.SetParent(parent, false);
        root.localPosition = Vector3.right * x;
        run.player = player;
        run.distance = RunLength - 2;
        var lava = Paint("Molten rock", 0xd73e21);
        for (int i = 0; i < 6; i++)
            Cube(root, "Crater ridge", -3, i * 1.15f, 3, 19 - 2.75f * i, 1.25f, wall);
        Cube(root, "Crater", -3, 6.4f, 2, 4, .48f, orange);
        run.plume = new GameObject("Eruption").transform;
        run.plume.SetParent(root, false);
        run.plume.localPosition = new Vector3(-3, 6.5f, 1);
        run.embers = new Transform[16];
        for (int i = 0; i < run.embers.Length; i++)
            run.embers[i] = Cube(run.plume, "Ember", 0, 0, 0, .36f, .42f, i % 3 == 0 ? gold : orange).transform;
        run.front = new GameObject("Lava front").transform;
        run.front.SetParent(root, false);
        Cube(run.front, "Flow", -9, 3, -2, 18, 14, lava);
        for (int i = 0; i < 14; i++)
            Cube(run.front, "Foam", -.26f - i % 3 * .17f, i - 3.5f, -2.3f, .72f, 1, i % 3 == 0 ? gold : orange);
        run.front.gameObject.SetActive(false);
        run.plume.gameObject.SetActive(false);
        Cube(root, "Lava pool", RunLength/2, -3.5f, .4f, RunLength-9, 3, lava);
        Cube(root, "Hot surface", RunLength/2, -2, .2f, RunLength-9, .3f, orange);
        void Shelf(float left, float right, float top)
        {
            float center = (left + right) / 2;
            Solid(root, "Basalt step", center, top - 1, right - left, 2, rock);
            Cube(root, "Landing edge", center, top - .12f, -.28f, right - left, .24f, ledge);
        }
        Shelf(0, 6, 0);
        Shelf(8.5f, 13, 1.35f);
        SwingVine(root, 18, 7.9f, fern, bark);
        var firstVine = root.Find("Swing vine");
        firstVine.Find("Branch").localPosition = new Vector3(-.75f,.13f,0);
        firstVine.Find("Vine").localPosition = new Vector3(-.85f,-3.11f,0);
        // Crawl under the left overhang, then rebound between the two solid faces.
        Shelf(23, 31.5f, 1.2f);
        Solid(root, "Wall jump west", 28.3f, 6.23f, 1.6f, 5.2f, rock);
        Solid(root, "Wall jump east", 33.05f, 2.5f, 3.1f, 8.6f, rock);
        Shelf(37.5f, 42.5f, 1.8f);
        SwingVine(root, 47.5f, 8.25f, fern, bark);
        Shelf(52.5f, 57.5f, 1.3f);
        Shelf(60, 68, 0);
        var cyan = Paint("Player and checkpoints", 0x55ded3);
        run.plate = Cube(root, "Pressure plate", 63.5f, .08f, -.3f, 3, .16f, cyan).transform;
        run.gate = Solid(root, "Lift gate", 66.4f, 5, .7f, 10, wall).transform;
        for (int i = 0; i < 3; i++)
            Cube(run.gate, "Gate stripe", 0, -4.5f+i*.45f, -.3f, .74f, .13f, cyan);

        void Lift(float center, float low, float high, float width, float phase)
        {
            var platform = Solid(root,"Rising basalt",center,low-.35f,width,.7f,rock);
            var rb = platform.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var lift = platform.AddComponent<BasaltLift>();
            lift.run = run;
            lift.travel = high-low;
            lift.phase = phase;
            Cube(platform.transform,"Lift rim",0,.24f,-.3f,width,.2f,cyan);
            for(int i=0;i<=6;i++)
                Cube(root,"Lift track",center,low-.35f+i*(high-low)/6,1,.13f,.13f,cyan);
        }
        Lift(73,.3f,3.3f,3.8f,0);
        Shelf(78, 86, 3.9f);
        Thorns(root,82.4f,3.9f,1.5f,fern,orange,false);
        Shelf(89, 98, 1.6f);
        Solid(root,"Chimney west",93.3f,7.1f,1.6f,5.8f,rock);
        Solid(root,"Chimney east",99.45f,3.1f,2.9f,9.4f,rock);
        Shelf(104,108,2.1f);
        SwingVine(root,113,8.5f,fern,bark);
        Shelf(118,122,1.8f);
        Lift(126.5f,.5f,3.3f,3.2f,0);
        Lift(133.3f,1.3f,4.1f,3.2f,Mathf.PI);
        Shelf(138,RunLength,2.2f);
        Thorns(root,142.7f,2.2f,1.7f,fern,orange,false);
    }

    static void Tree(Transform root, float x, float y, Material bark, Material fern, Material olive)
    {
        var tree = new GameObject("Wood tree").AddComponent<RiverSite>();
        tree.transform.SetParent(root, false);
        tree.transform.localPosition = new Vector3(x, y + .8f, .8f);
        tree.kind = RiverSite.Kind.Tree;
        Cube(tree.transform, "Trunk", 0, .45f, 0, .55f, 2.5f, bark);
        Cube(tree.transform, "Canopy", 0, 1.95f, 0, 2.5f, .85f, olive);
        Cube(tree.transform, "Crown", -.2f, 2.59f, 0, 1.6f, .55f, fern);
    }

    static void Fishing(Transform root, float x, float y, Material water, Material gold)
    {
        var spot = new GameObject("Fishing bank").AddComponent<RiverSite>();
        spot.kind = RiverSite.Kind.Fishing;
        spot.transform.SetParent(root, false);
        spot.transform.localPosition = new Vector3(x, y + .8f, -.4f);
        Cube(spot.transform, "Bank mark", 0, -.73f, 0, 1.3f, .14f, water);
        spot.marker = Cube(spot.transform, "Fishing line", 1.2f, -.5f, 0, .07f, 2.5f, gold);
        spot.marker.SetActive(false);
    }

    static RiverCroc River(Transform root, float x, float y, Material blue, Material cyan,
        Material gold, Material green, PlayerController player, bool ambush)
    {
        Cube(root, "River", x, y - .71f, -.18f, 5, 1.5f, blue);
        Cube(root, "Waterline", x, y, -.36f, 5, .10f, cyan);
        if (y > 0) Cube(root, "Water depth", x, y - .28f, -.39f, 5, .58f, blue);
        if (!ambush) return null;
        var croc = new GameObject("Ambush crocodile").AddComponent<RiverCroc>();
        croc.transform.SetParent(root, false);
        croc.transform.localPosition = new Vector3(x, y - .34f, -.85f);
        croc.player = player;
        croc.maxHealth = 4;
        croc.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var hit = croc.gameObject.AddComponent<BoxCollider2D>();
        hit.size = new Vector2(2.4f, .87f);
        hit.isTrigger = true;
        croc.model = new GameObject("Crocodile");
        var model = croc.model.transform;
        model.SetParent(croc.transform, false);
        Cube(model, "Back", -.25f, 0, 0, 1.68f, .65f, green);
        Cube(model, "Snout", .89f, 0, 0, 1.13f, .37f, green);
        Cube(model, "Eye", .39f, .36f, -.14f, .23f, .20f, gold);
        Cube(model, "Tail", -1.35f, 0, 0, .68f, .25f, green);
        croc.signal = Cube(model, "Lunge signal", 0, .9f, 0, 1.5f, .14f, gold);
        return croc;
    }

    static void Cave(Transform parent, float x, float y, float scale, Material rim, Material shadow)
    {
        var opening = new GameObject("Dinosaur cave mouth").transform;
        opening.SetParent(parent, false);
        opening.localPosition = new Vector3(x, y, 1.55f);
        opening.localScale = Vector3.one * scale;
        Cube(opening, "Dark opening", 0, 1.12f, 0, 2.55f, 2.25f, shadow);
        Cube(opening, "Left jamb", -1.59f, .97f, -.12f, .65f, 1.95f, rim);
        Cube(opening, "Right jamb", 1.59f, .97f, -.12f, .65f, 1.95f, rim);
        Cube(opening, "Lower lintel", 0, 2.18f, -.12f, 3.75f, .5f, rim);
        Cube(opening, "Upper lintel", .22f, 2.58f, -.12f, 2.65f, .35f, rim);
    }

    static void Thorns(Transform parent, float x, float y, float width, Material stem, Material tip, bool hanging)
    {
        var host = new GameObject(hanging ? "Hanging thorn vine" : "Ground thorns");
        host.transform.SetParent(parent, false);
        host.transform.localPosition = new Vector3(x, y + (hanging ? -.35f : .28f));
        var trigger = host.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(width - .15f, .58f);
        trigger.isTrigger = true;
        host.AddComponent<StoneThorns>();
        if (hanging) Cube(host.transform, "Hanging stem", 0, .9f, -.20f, .18f, 1.7f, stem);
        float sign = hanging ? -1 : 1;
        Cube(host.transform, "Thorn bed", 0, -.19f * sign, -.26f, width, .26f, stem);
        for (int index = 0; index < 4; index++)
        {
            float dx = width * ((index + .5f) / 4 - .5f);
            Cube(host.transform, "Thorn base", dx, .03f * sign, -.31f, width * .15f, .26f, stem);
            Cube(host.transform, "Thorn tip", dx, (.22f + .06f * (index % 2)) * sign, -.34f, .10f, .21f, tip);
        }
    }

    static StonePatrol[] PopulateCave(Transform parent, float x, float floor, Material rim, Material shadow,
        PlayerController player, Material olive, Material wing, Material fern, Material danger, Material warning,
        StonePatrol.Species[] species, bool arena = false)
    {
        Cave(parent, x, floor, 1.1f, rim, shadow);
        var pack = new StonePatrol[species.Length];
        RiverSite site = null;
        if (!arena)
        {
            site = new GameObject("Sealable cave").AddComponent<RiverSite>();
            site.transform.SetParent(parent, false);
            site.transform.localPosition = new Vector3(x, floor + .8f, 0);
            site.kind = RiverSite.Kind.Cave;
            site.pack = pack;
            site.marker = new GameObject("Barricade");
            site.marker.transform.SetParent(site.transform, false);
            for (int i = 0; i < 3; i++)
                Cube(site.marker.transform, "Log", 0, -.45f + i * .68f, .6f, 3, .46f, rim);
            site.marker.SetActive(false);
        }
        for (int index = 0; index < pack.Length; index++)
        {
            Material skin = species[index] switch
            {
                StonePatrol.Species.Pterosaur => wing,
                StonePatrol.Species.Spitter => fern,
                StonePatrol.Species.Horned => danger,
                _ => olive
            };
            pack[index] = SpawnDinosaur(parent, x, floor + .625f, player, skin, danger, warning, species[index]);
            pack[index].emergenceDelay = .12f + .48f * index;
            pack[index].cave = site;
        }
        return pack;
    }

    static StonePatrol SpawnDinosaur(Transform parent, float x, float y, PlayerController player,
        Material skin, Material danger, Material warning, StonePatrol.Species species)
    {
        var host = new GameObject(species.ToString());
        host.transform.SetParent(parent, false);
        host.transform.localPosition = new Vector3(x, y);
        int enemyLayer = LayerMask.NameToLayer("Ignore Raycast");
        host.layer = enemyLayer;
        var patrol = host.AddComponent<StonePatrol>();
        patrol.player = player;
        patrol.projectileMaterial = danger;
        patrol.species = species;
        bool flying = patrol.Flying;
        patrol.maxHealth = species switch
        {

            StonePatrol.Species.Pterosaur or StonePatrol.Species.Spitter => 2,
            StonePatrol.Species.Raptor => 3,
            StonePatrol.Species.Horned => 5,
            _ => 4
        };
        var body = host.GetComponent<Rigidbody2D>();
        body.bodyType = flying ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        body.gravityScale = flying ? 0 : 3.5f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var box = host.AddComponent<BoxCollider2D>();
        box.isTrigger = flying;
        box.size = flying ? new Vector2(1.7f, .65f) : new Vector2(1.4f, 1.25f);
        if (!flying)
        {
            box.excludeLayers = 1 << enemyLayer;
            box.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Core/TestGround/Smooth.physicsMaterial2D");
            var contact = new GameObject("Contact damage");
            contact.layer = enemyLayer;
            contact.transform.SetParent(host.transform, false);
            var trigger = contact.AddComponent<BoxCollider2D>();
            trigger.size = box.size + Vector2.one * .12f;
            trigger.isTrigger = true;
        }
        var model = new GameObject("Box silhouette");
        model.transform.SetParent(host.transform, false);
        patrol.model = model;
        var visual = model.transform;
        if (flying)
        {
            Cube(visual, "Torso", 0, 0, -.48f, .9f, .46f, skin);
            Cube(visual, "Head", .54f, .19f, -.5f, .5f, .37f, skin);
            Cube(visual, "Beak", .92f, .13f, -.51f, .33f, .16f, warning);
            Cube(visual, "Crest", .28f, .47f, -.50f, .23f, .35f, skin);
            Cube(visual, "Eye", .66f, .27f, -.68f, .10f, .1f, warning);
            patrol.wing = new GameObject("Wing pivot").transform;
            patrol.wing.SetParent(visual, false);
            Cube(patrol.wing, "Upper wing", -.5f, .38f, -.70f, 1.14f, .30f, skin);
            Cube(patrol.wing, "Wing tip", -1.06f, .59f, -.72f, .68f, .25f, skin);
        }
        else
        {
            Cube(visual, "Torso", -.06f, -.05f, -.46f, .91f, .64f, skin);
            Cube(visual, "Neck", .39f, .25f, -.48f, .39f, .63f, skin);
            Cube(visual, "Head", .67f, .45f, -.50f, .67f, .37f, skin);
            Cube(visual, "Jaw", .77f, .20f, -.51f, .46f, .13f, skin);
            Cube(visual, "Eye", .81f, .48f, -.68f, .11f, .1f, warning);
            Cube(visual, "Tail", -.69f, .05f, -.44f, .79f, .29f, skin);
            Cube(visual, "Hind leg", -.26f, -.43f, -.53f, .22f, .48f, skin);
            Cube(visual, "Front leg", .18f, -.43f, -.53f, .20f, .48f, skin);
            switch (species)
            {
                case StonePatrol.Species.Spitter:
                    Cube(visual, "Throat sac", .39f, .03f, -.68f, .36f, .32f, warning);
                    break;

                case StonePatrol.Species.Horned:
                    Cube(visual, "Armored frill", .36f, .39f, -.68f, .42f, .78f, warning);
                    Cube(visual, "Front horn", 1.02f, .38f, -.67f, .4f, .16f, warning);
                    break;
                case StonePatrol.Species.Raptor:
                    Cube(visual, "Sickle claw", .3f, -.59f, -.60f, .29f, .13f, warning);
                    break;
            }
        }
        patrol.warning = Cube(visual, "Spit signal", 0, .95f, -.70f, 1.28f, .13f, warning);
        patrol.warning.SetActive(false);
        return patrol;
    }
}
