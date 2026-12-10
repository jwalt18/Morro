using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Editor-only tools. Menu bar: Morro > ...
//   Make Heart Pickup     -> builds Prefabs/HeartPickup.prefab and makes every enemy drop it
//   Build Combat Tutorial -> builds Scenes/CombatTutorial.unity from the layout below (re-runnable)
// Every run builds from scratch, so to change the level, edit the numbers below and run it again.
public static partial class MorroTools   // partial: the level builders live in MorroLevels.cs
{
    // ---------- asset paths ----------
    const string HeartModel   = "Assets/Platform_Pack_Quar/Powerups and Pickups/FBX/Heart.fbx";
    const string HeartPrefab  = "Assets/Prefabs/HeartPickup.prefab";
    const string DummyModel   = "Assets/Fantasy_Props/FBX/Dummy.fbx";
    const string GoalFlag     = "Assets/Platform_Pack_Quar/Level and Mechanics/FBX/Goal_Flag.fbx";
    const string CheckFlag    = "Assets/Castle_Pack/Models/FBX format/flag.fbx";
    const string SignTexture  = "Assets/Textures/Controls_Sign.png";
    const string Font         = "Assets/UI/Font/Kenney Future SDF.asset";
    const string PauseMenu    = "Assets/Prefabs/PauseMenu.prefab";
    const string DemoLevel    = "Assets/Scenes/DemoLevel.unity";
    const string TutorialPath = "Assets/Scenes/CombatTutorial.unity";
    const string TutorialData = "Assets/Scenes/CombatTutorial";          // materials + navmesh live here
    static readonly string[] EnemyPrefabs = { "Assets/Prefabs/Rat.prefab", "Assets/Prefabs/Snake.prefab", "Assets/Prefabs/Spider.prefab" };

    // =====================================================================
    // Heart pickup
    // =====================================================================
    [MenuItem("Morro/Make Heart Pickup")]
    public static void MakeHeartPickup()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(HeartModel);
        if (!model) { EditorUtility.DisplayDialog("Morro", "Heart model not found:\n" + HeartModel, "OK"); return; }

        var root = new GameObject("HeartPickup");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f;
        var pickup = root.AddComponent<HealthPickup>();
        pickup.healAmount = 10;          // same as the old HealthOrb

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        visual.transform.SetParent(root.transform, false);
        FitToSize(visual, 0.8f);                     // about 0.8 m across, like the old orb
        CenterOn(visual, root.transform.position);   // so it spins around its middle

        var heart = PrefabUtility.SaveAsPrefabAsset(root, HeartPrefab);
        Object.DestroyImmediate(root);

        int changed = 0;
        foreach (string path in EnemyPrefabs)
        {
            if (!File.Exists(path)) continue;
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                foreach (var death in scope.prefabContentsRoot.GetComponentsInChildren<EnemyDeath>(true))
                {
                    death.dropPrefab = heart;
                    changed++;
                }
        }
        EditorUtility.DisplayDialog("Morro", $"Made {HeartPrefab}\nEnemies now dropping it: {changed}", "OK");
    }

    // =====================================================================
    // Combat tutorial  (v2: wider rooms, walls too tall to jump, bigger sign, labels on boards at eye level)
    // Layout runs along +Z (the way the camera faces at spawn). Room width 24 m, walls 10 m tall
    // (the frog jumps about 6 m).
    //   z 0     spawn, controls sign (left), welcome board (right)
    //   z 22    training dummy
    //   z 35    wall with 6 m doorway, checkpoint after it
    //   z 58    spider
    //   z 75    wall, checkpoint
    //   z 102   rat
    //   z 120   wall, checkpoint
    //   z 145   snake
    //   z 165   wall
    //   z 178   finish flag
    // Enemies are 25+ m from the previous room because detection is distance-only (walls don't block it).
    // =====================================================================
    const float HalfWidth = 12f, WallHeight = 10f, Door = 6f;

    [MenuItem("Morro/Build Combat Tutorial")]
    public static void BuildCombatTutorial()
    {
        if (File.Exists(TutorialPath) &&
            !EditorUtility.DisplayDialog("Morro", "CombatTutorial already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(TutorialData);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Packages/xyz.staggartcreations.skyboxes/Skyboxes/Sky_Noon.mat");
        if (sky) RenderSettings.skybox = sky;

        // 1. Copy the working player setup (join, split screen, spawns, lobby camera, light, UI input) from DemoLevel
        if (!CopyPlayerRig(scene, out var join)) return;
        var pause = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenu), scene);
        if (!pause) Debug.LogWarning("[Morro] PauseMenu prefab not found");

        // 2. Level geometry (this is what the NavMesh is baked from)
        var level = new GameObject("Level");
        var ground = Mat("Ground", new Color32(118, 160, 96, 255));
        var stone  = Mat("Stone",  new Color32(150, 146, 138, 255));
        var wood   = Mat("Wood",   new Color32(120, 84, 52, 255));

        float zMin = -6f, zMax = 190f, len = zMax - zMin, zMid = (zMin + zMax) / 2f, w = HalfWidth * 2f;
        Box("Floor", level, new Vector3(0, -0.5f, zMid), new Vector3(w + 2, 1, len), ground);
        Box("WallWest", level, new Vector3(-HalfWidth - 0.5f, WallHeight / 2, zMid), new Vector3(1, WallHeight, len), stone);
        Box("WallEast", level, new Vector3(HalfWidth + 0.5f, WallHeight / 2, zMid), new Vector3(1, WallHeight, len), stone);
        Box("WallBack", level, new Vector3(0, WallHeight / 2, zMin - 0.5f), new Vector3(w + 2, WallHeight, 1), stone);
        Box("WallEnd", level, new Vector3(0, WallHeight / 2, zMax + 0.5f), new Vector3(w + 2, WallHeight, 1), stone);
        foreach (float z in new[] { 35f, 75f, 120f, 165f }) Doorway(level, z, stone);

        // 3. NavMesh: bake from the level geometry only, save it next to the scene
        var surface = level.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();
        string navPath = TutorialData + "/NavMesh-CombatTutorial.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);

        // 4. Start area
        Place(join.spawnPoints[0], new Vector3(-1.5f, 1f, 0f));
        Place(join.spawnPoints[1], new Vector3(1.5f, 1f, 0f));
        if (join.lobbyCamera)
        {
            join.lobbyCamera.transform.position = new Vector3(0, 14, -14);
            join.lobbyCamera.transform.LookAt(new Vector3(0, 0, 14));
        }
        AddControlsSign(new Vector3(-6.5f, 0f, 9f), wood);
        AddLabel("Welcome, frog!\nRead the sign, then head forward.", new Vector3(6.5f, 0f, 9f), wood);

        // 5. Room 1: training dummy
        AddLabel("Practice on the dummy:\nAttack x3 = punch, punch, hurricane kick", new Vector3(-6.5f, 0f, 16f), wood);
        AddDummy(new Vector3(0, 0, 22f));

        // 6. Checkpoints just past each doorway
        AddCheckpoint("Checkpoint1", 38f);
        AddCheckpoint("Checkpoint2", 78f);
        AddCheckpoint("Checkpoint3", 123f);

        // 7. Enemy rooms (board on the left as you walk in)
        AddLabel("Spider: fast but fragile.\nHit it before it reaches you.", new Vector3(-6.5f, 0f, 41f), wood);
        AddEnemy("Assets/Prefabs/Spider.prefab", new Vector3(0, 0, 58f));
        AddLabel("Rat: hits harder.\nYour kick knocks it back.", new Vector3(-6.5f, 0f, 81f), wood);
        AddEnemy("Assets/Prefabs/Rat.prefab", new Vector3(0, 0, 102f));
        AddLabel("Snake: when it hisses,\nstep back, then punish.", new Vector3(-6.5f, 0f, 126f), wood);
        AddEnemy("Assets/Prefabs/Snake.prefab", new Vector3(0, 0, 145f));

        // 8. Finish + safety net
        AddLabel("Both frogs on the flag\nto finish!", new Vector3(-6.5f, 0f, 170f), wood);
        AddFinish(new Vector3(0, 0, 178f));
        var kill = new GameObject("KillZone (safety net)");
        kill.transform.position = new Vector3(0, -12f, zMid);
        var kc = kill.AddComponent<BoxCollider>(); kc.isTrigger = true; kc.size = new Vector3(200, 2, 400);
        kill.AddComponent<KillZone>();

        // 9. Save, add to Build Settings right after the main menu
        EditorSceneManager.SaveScene(scene, TutorialPath);
        AddToBuildSettings(TutorialPath, 1);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Morro", "Built " + TutorialPath + "\nPress Play to try it.", "OK");
    }

    // ---------- tutorial helpers ----------

    static bool CopyPlayerRig(Scene target, out SplitScreenJoin join)
    {
        join = null;
        var src = EditorSceneManager.OpenScene(DemoLevel, OpenSceneMode.Additive);
        var wanted = new[] { "PlayerManager", "SpawnP1", "SpawnP2", "LobbyCamera", "EventSystem", "Directional Light" };
        var copies = new Dictionary<string, GameObject>();
        SceneManager.SetActiveScene(target);

        foreach (var go in src.GetRootGameObjects())
        {
            if (!wanted.Contains(go.name) || copies.ContainsKey(go.name)) continue;
            var copy = Object.Instantiate(go);
            copy.name = go.name;
            SceneManager.MoveGameObjectToScene(copy, target);
            copies[go.name] = copy;
        }
        EditorSceneManager.CloseScene(src, true);

        var missing = wanted.Where(n => !copies.ContainsKey(n)).ToList();
        if (missing.Count > 0 || !copies["PlayerManager"].GetComponent<SplitScreenJoin>())
        {
            EditorUtility.DisplayDialog("Morro", "DemoLevel is missing: " + string.Join(", ", missing) +
                "\n(The tutorial copies its player setup from DemoLevel.)", "OK");
            return false;
        }

        // Re-point references at the copies (they still pointed into DemoLevel)
        join = copies["PlayerManager"].GetComponent<SplitScreenJoin>();
        join.spawnPoints = new[] { copies["SpawnP1"].transform, copies["SpawnP2"].transform };
        join.lobbyCamera = copies["LobbyCamera"];
        EditorUtility.SetDirty(join);
        return true;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"{TutorialData}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(string name, GameObject parent, Vector3 pos, Vector3 size, Material mat)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent.transform);
        b.transform.position = pos;
        b.transform.localScale = size;
        b.GetComponent<Renderer>().sharedMaterial = mat;
        return b;
    }

    static void Doorway(GameObject parent, float z, Material mat)
    {
        float side = HalfWidth - Door / 2f;                       // width of each wall piece
        float x = Door / 2f + side / 2f;
        Box($"Wall z{z} L", parent, new Vector3(-x, WallHeight / 2, z), new Vector3(side, WallHeight, 1), mat);
        Box($"Wall z{z} R", parent, new Vector3(x, WallHeight / 2, z), new Vector3(side, WallHeight, 1), mat);
    }

    static void Place(Transform t, Vector3 pos) { if (t) t.position = pos; }

    // Boards face -Z (toward players walking in). Turn them toward the middle of the room too,
    // so a frog running down the centre line reads them at an angle instead of edge-on.
    const float BoardTurn = 40f;
    static Quaternion FaceCenter(Vector3 pos) =>
        Quaternion.Euler(0f, pos.x < -0.5f ? -BoardTurn : pos.x > 0.5f ? BoardTurn : 0f, 0f);

    static void AddControlsSign(Vector3 basePos, Material wood)
    {
        const float W = 6.4f, H = 4f, Bottom = 1.2f;              // board size (same 1.6:1 shape as the image), height off the ground
        var sign = new GameObject("ControlsSign");
        sign.transform.position = basePos;
        sign.transform.rotation = FaceCenter(basePos);
        foreach (float x in new[] { -W / 2 + 0.2f, W / 2 - 0.2f })
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(sign.transform, false);
            post.transform.localPosition = new Vector3(x, (Bottom + H) / 2f, 0.08f);
            post.transform.localScale = new Vector3(0.25f, Bottom + H, 0.25f);
            post.GetComponent<Renderer>().sharedMaterial = wood;
        }
        var board = GameObject.CreatePrimitive(PrimitiveType.Quad);   // a Quad faces -Z: toward the players at spawn
        board.name = "Board";
        Object.DestroyImmediate(board.GetComponent<Collider>());
        board.transform.SetParent(sign.transform, false);
        board.transform.localPosition = new Vector3(0, Bottom + H / 2f, 0);
        board.transform.localScale = new Vector3(W, H, 1f);

        string path = TutorialData + "/ControlsSign.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SignTexture));
        m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        board.GetComponent<Renderer>().sharedMaterial = m;
    }

    // A small wooden notice board standing on the ground, text at about eye level (camera height ~2-3 m).
    static void AddLabel(string text, Vector3 basePos, Material wood)
    {
        const float W = 6f, H = 2f, Bottom = 1f;
        var root = new GameObject("Board: " + text.Split('\n')[0]);
        root.transform.position = basePos;
        root.transform.rotation = FaceCenter(basePos);

        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Plank";
        board.transform.SetParent(root.transform, false);
        board.transform.localPosition = new Vector3(0, Bottom + H / 2f, 0.1f);
        board.transform.localScale = new Vector3(W, H, 0.15f);
        board.GetComponent<Renderer>().sharedMaterial = wood;
        foreach (float x in new[] { -W / 2 + 0.3f, W / 2 - 0.3f })
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(x, (Bottom + H) / 2f, 0.25f);
            post.transform.localScale = new Vector3(0.2f, Bottom + H, 0.2f);
            post.GetComponent<Renderer>().sharedMaterial = wood;
        }

        var go = new GameObject("Text");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector3(0, Bottom + H / 2f, -0.05f);   // just in front of the plank
        var t = go.AddComponent<TextMeshPro>();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        if (font) t.font = font;
        t.text = text;
        t.fontSize = 3.6f;
        t.enableAutoSizing = true;                 // shrink long lines to fit the plank instead of spilling off it
        t.fontSizeMin = 2f; t.fontSizeMax = 3.6f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color32(250, 243, 222, 255);
        t.rectTransform.sizeDelta = new Vector2(W - 0.5f, H - 0.3f);
    }

    static void AddDummy(Vector3 pos)
    {
        var root = new GameObject("TrainingDummy");
        root.transform.position = pos;
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1f, 0); col.height = 2f; col.radius = 0.5f;
        var health = root.AddComponent<Health>();
        health.maxHealth = 30;
        health.invulnerableTime = 0.1f;   // the combo hits every ~0.5 s, so every hit should register

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(DummyModel);
        Transform visual = root.transform;
        if (model)
        {
            var v = (GameObject)PrefabUtility.InstantiatePrefab(model);
            v.transform.SetParent(root.transform, false);
            FitHeight(v, 2f);
            visual = v.transform;
        }
        var dummy = root.AddComponent<TrainingDummy>();
        dummy.visual = visual;
    }

    static void AddCheckpoint(string name, float z)
    {
        var cp = new GameObject(name);
        cp.transform.position = new Vector3(0, 0, z);
        var bc = cp.AddComponent<BoxCollider>(); bc.isTrigger = true;
        bc.center = new Vector3(0, 1.5f, 0); bc.size = new Vector3(HalfWidth * 2f + 1f, 3, 1.5f);
        cp.AddComponent<Checkpoint>();

        var flagModel = AssetDatabase.LoadAssetAtPath<GameObject>(CheckFlag);
        if (flagModel)
        {
            var f = (GameObject)PrefabUtility.InstantiatePrefab(flagModel);
            f.transform.SetParent(cp.transform, false);
            f.transform.localPosition = new Vector3(Door / 2f + 1.5f, 0, 0);   // beside the doorway
            FitHeight(f, 2.5f);
        }
    }

    static void AddEnemy(string prefabPath, Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab) { Debug.LogWarning("[Morro] Missing " + prefabPath); return; }
        var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        e.transform.position = pos;
        e.transform.rotation = Quaternion.Euler(0, 180, 0);   // face the incoming players
    }

    static void AddFinish(Vector3 pos)
    {
        var fz = new GameObject("FinishZone");
        fz.transform.position = pos;
        var bc = fz.AddComponent<BoxCollider>(); bc.isTrigger = true;
        bc.center = new Vector3(0, 1.5f, 0); bc.size = new Vector3(6, 3, 4);
        fz.AddComponent<FinishZone>();

        var flagModel = AssetDatabase.LoadAssetAtPath<GameObject>(GoalFlag);
        if (flagModel)
        {
            var f = (GameObject)PrefabUtility.InstantiatePrefab(flagModel);
            f.transform.SetParent(fz.transform, false);
            FitHeight(f, 3f);
        }
    }

    static void AddToBuildSettings(string path, int index)
    {
        var list = EditorBuildSettings.scenes.Where(s => File.Exists(s.path) && s.path != path).ToList();   // also drops missing scenes
        index = Mathf.Clamp(index, 0, list.Count);
        list.Insert(index, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }


    // =====================================================================
    // Main menu forest: a cozy clearing behind the menu buttons.
    // Adds (or replaces) a "MenuForest" object in the MainMenu scene and moves the camera to look at it.
    // Re-runnable: change the numbers / lists below and run it again.
    // =====================================================================
    const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    const string FrogModel    = "Assets/Allies/Frogman/Frog Man by Polygonal Mind - YWkleQeQka.fbx";
    const string FrogAnimCtrl = "Assets/Allies/Frogman/FrogAnimator.controller";
    const string SF = "Assets/Stylized_Forest/";
    const string NP = "Assets/Nature_Pack/FBX/";   // the models sit in the FBX subfolder

    [MenuItem("Morro/Build Menu Forest")]
    public static void BuildMenuForest()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        FixForestMaterials(false);   // make sure the trees have their textures first
        var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == "MenuForest")) Object.DestroyImmediate(old);

        var root = new GameObject("MenuForest");
        var rng = new System.Random(7);   // fixed seed: same forest every rebuild (change it for a different layout)
        Directory.CreateDirectory(TutorialData);

        // Ground: a big soft-green disc, slightly darker under the trees
        var grass = Mat("MenuGrass", new Color32(126, 168, 98, 255));
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = "Ground"; g.transform.SetParent(root.transform);
        g.transform.position = new Vector3(0, -0.05f, 6); g.transform.localScale = new Vector3(90, 0.05f, 90);
        g.GetComponent<Renderer>().sharedMaterial = grass;

        // Pond with lily pads, left of the clearing
        var water = Mat("MenuWater", new Color32(92, 150, 170, 255));
        var pond = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pond.name = "Pond"; pond.transform.SetParent(root.transform);
        pond.transform.position = new Vector3(-4.5f, 0.01f, 6f); pond.transform.localScale = new Vector3(5f, 0.02f, 3.6f);
        pond.GetComponent<Renderer>().sharedMaterial = water;
        for (int i = 0; i < 4; i++)
            Spawn(root, NP + "Lilypad.fbx", new Vector3(-4.5f + Rand(rng, -1.6f, 1.6f), 0.04f, 6f + Rand(rng, -1f, 1f)), 0.6f, rng);

        // Frog relaxing on a stump, right of centre (the buttons sit in the middle of the screen)
        Spawn(root, NP + "TreeStump_Moss.fbx", new Vector3(3.2f, 0, 3.2f), 0.6f, rng, fixedYaw: 0f);
        var frogAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FrogModel);
        if (frogAsset)
        {
            var frog = (GameObject)PrefabUtility.InstantiatePrefab(frogAsset);
            frog.name = "MenuFrog"; frog.transform.SetParent(root.transform);
            FitHeight(frog, 1.6f);
            frog.transform.position = new Vector3(3.2f, frog.transform.position.y + 0.6f, 3.2f);
            frog.transform.rotation = Quaternion.Euler(0, 200, 0);   // turned toward the camera
            var anim = frog.GetComponentInChildren<Animator>() ?? frog.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FrogAnimCtrl);
            anim.applyRootMotion = false;   // default state is Idle
        }

        // Trees: a ring around the clearing, kept out of the camera's view line
        string[] trees = { SF + "CommonTree_1.fbx", SF + "CommonTree_2.fbx", SF + "CommonTree_3.fbx", SF + "CommonTree_4.fbx",
                           SF + "CommonTree_5.fbx", SF + "Pine_1.fbx", SF + "Pine_2.fbx", SF + "Pine_3.fbx", SF + "TwistedTree_1.fbx" };
        for (int i = 0; i < 70; i++)
        {
            float a = Rand(rng, 0f, Mathf.PI * 2f), r = Rand(rng, 11f, 38f);
            var pos = new Vector3(Mathf.Cos(a) * r, 0, 6f + Mathf.Sin(a) * r);
            if (BlocksView(pos, 3f)) continue;
            Spawn(root, Pick(rng, trees), pos, Rand(rng, 5f, 9f), rng);
        }

        // Undergrowth: bushes, ferns, flowers, mushrooms, rocks, grass tufts
        string[] small = { SF + "Bush_Common.fbx", SF + "Bush_Common_Flowers.fbx", SF + "Fern_1.fbx", SF + "Flower_3_Group.fbx",
                           SF + "Flower_4_Group.fbx", SF + "Mushroom_Common.fbx", SF + "Mushroom_Laetiporus.fbx", SF + "Rock_Medium_1.fbx",
                           SF + "Clover_1.fbx", SF + "Grass_Common_Short.fbx", SF + "Grass_Wispy_Tall.fbx", SF + "Plant_1.fbx" };
        for (int i = 0; i < 160; i++)
        {
            float a = Rand(rng, 0f, Mathf.PI * 2f), r = Rand(rng, 2.5f, 20f);
            var pos = new Vector3(Mathf.Cos(a) * r, 0, 6f + Mathf.Sin(a) * r);
            if (BlocksView(pos, 1.2f) || InRect(pos, -7.5f, -1.5f, 3.8f, 8.2f) || InRect(pos, 2f, 4.4f, 2f, 4.4f)) continue;   // keep the pond and stump clear
            Spawn(root, Pick(rng, small), pos, Rand(rng, 0.4f, 1.2f), rng);
        }

        // Camera: eye height, looking into the clearing
        var cam = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
        if (cam)
        {
            cam.transform.position = new Vector3(0, 2.2f, -6f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1.2f, 6f) - cam.transform.position);
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 55f;
        }

        // Warm late-afternoon light, soft green-gold fog that hides the edge of the world
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Packages/xyz.staggartcreations.skyboxes/Skyboxes/Sky_Sunset.mat");
        if (sky) RenderSettings.skybox = sky;
        var sun = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun)
        {
            sun.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
            sun.color = new Color32(255, 222, 170, 255);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color32(196, 205, 160, 255);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(190, 200, 210, 255);
        RenderSettings.ambientEquatorColor = new Color32(150, 165, 120, 255);
        RenderSettings.ambientGroundColor = new Color32(80, 90, 60, 255);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Morro", "Built the menu forest in MainMenu.\nPress Play (or look through the Game view) to see it.", "OK");
    }

    // Camera at (0, 2.2, -6) looking toward +Z: skip anything sitting in the cone between camera and clearing.
    static bool BlocksView(Vector3 p, float margin)
    {
        if (p.z < -7f) return false;                       // behind the camera
        float halfWidth = 2.5f + (p.z + 6f) * 0.5f;        // the view widens with distance
        return Mathf.Abs(p.x) < halfWidth + margin && p.z < 14f;
    }

    static bool InRect(Vector3 p, float x0, float x1, float z0, float z1) => p.x > x0 && p.x < x1 && p.z > z0 && p.z < z1;
    static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static string Pick(System.Random r, string[] list) => list[r.Next(list.Length)];

    static GameObject Spawn(GameObject parent, string path, Vector3 pos, float height, System.Random rng, float? fixedYaw = null)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) { Debug.LogWarning("[Morro] Missing " + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(parent.transform);
        go.transform.rotation = Quaternion.Euler(0, fixedYaw ?? Rand(rng, 0f, 360f), 0);
        FitHeight(go, height);
        go.transform.position = new Vector3(pos.x, go.transform.position.y + pos.y, pos.z);
        return go;
    }

    // =====================================================================
    // Toon look (needs the Unity Toon Shader package, com.unity.toonshader)
    // Makes TOON COPIES of the URP materials used in the open scene (or in the selected prefabs) and swaps
    // them in. The original materials are never changed, so undoing = Edit > Undo, or reverting the scene.
    // =====================================================================
    const string ToonFolder = "Assets/ToonMaterials";

    [MenuItem("Morro/Toon/Convert Open Scene")]
    public static void ToonScene()
    {
        var shader = FindToonShader(); if (!shader) return;
        var renderers = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true));
        int n = ToonRenderers(renderers, shader);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Morro", $"Converted {n} material slots to Toon. Save the scene to keep it.", "OK");
    }

    [MenuItem("Morro/Toon/Convert Player + Enemy Prefabs")]
    public static void ToonPrefabs()
    {
        var shader = FindToonShader(); if (!shader) return;
        int n = 0;
        foreach (string path in new[] { "Assets/Prefabs/Player.prefab", "Assets/Prefabs/HeartPickup.prefab" }.Concat(EnemyPrefabs))
        {
            if (!File.Exists(path)) continue;
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                n += ToonRenderers(scope.prefabContentsRoot.GetComponentsInChildren<Renderer>(true), shader);
        }
        EditorUtility.DisplayDialog("Morro", $"Converted {n} material slots on the player, heart and enemy prefabs.", "OK");
    }

    // Final-version pass: every scene in Build Settings + the player, heart, enemy and boss prefabs.
    // Safe to run again (already-toon materials are skipped). Run it after the level builders.
    [MenuItem("Morro/Toon/Convert ALL Levels + Prefabs")]
    public static void ToonEverything()
    {
        var shader = FindToonShader(); if (!shader) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int n = 0;
        foreach (var entry in EditorBuildSettings.scenes.Where(e => e.enabled && File.Exists(e.path) && !ToonSkipScenes.Contains(e.path)))
        {
            var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            n += ToonRenderers(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true)), shader);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        foreach (string path in new[] { "Assets/Prefabs/Player.prefab", HeartPrefab, "Assets/Prefabs/SpiderQueen.prefab", "Assets/Prefabs/GiantWasp.prefab" }.Concat(EnemyPrefabs))
        {
            if (!File.Exists(path)) continue;
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                n += ToonRenderers(scope.prefabContentsRoot.GetComponentsInChildren<Renderer>(true), shader);
        }
        EditorUtility.DisplayDialog("Morro", $"Toon pass done: {n} material slots converted across all levels and prefabs.\nGlowing, cut-out and see-through materials were left as they are.", "OK");
    }

    // Morro's own toon shader (Assets/Shaders/MorroToon.shader). The Unity Toon Shader package was removed:
    // its 0.13.4-preview doesn't compile on Unity 6000.6 / URP 17.6 ("redefinition of '_Surface'"), so every
    // material converted to it rendered pink.
    const string ToonShaderName = "Morro/Toon";
    // Scenes that keep their original (URP Lit) look: the cave's textured dungeon walls read better without toon bands.
    static readonly string[] ToonSkipScenes = { "Assets/Scenes/Level2.unity" };

    // Toon copy -> the material it was copied from (the file name ends in the first 6 characters of the source's ID)
    static Material SourceOfToon(Material toonMat, string toonPath, Dictionary<string, string> sources)
    {
        string name = Path.GetFileNameWithoutExtension(toonPath);
        string key = name.Substring(name.LastIndexOf('_') + 1);
        if (!sources.TryGetValue(key, out var srcPath)) return null;
        string srcName = toonMat.name.EndsWith(" (Toon)") ? toonMat.name.Substring(0, toonMat.name.Length - 7) : toonMat.name;
        var all = AssetDatabase.LoadAllAssetsAtPath(srcPath).OfType<Material>().ToList();
        return all.FirstOrDefault(x => x.name == srcName) ?? all.FirstOrDefault();
    }

    static Dictionary<string, string> MaterialSources()
    {
        var sources = new Dictionary<string, string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Concat(AssetDatabase.FindAssets("t:Model", new[] { "Assets" })))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(ToonFolder)) continue;
            string key = guid.Substring(0, 6);
            if (!sources.ContainsKey(key)) sources[key] = path;
        }
        return sources;
    }

    // Puts the original materials back on everything in the open scene (used for the cave).
    [MenuItem("Morro/Toon/Undo Toon in Open Scene")]
    public static void UndoToonOpenScene() { int n = UndoToon(SceneManager.GetActiveScene()); EditorUtility.DisplayDialog("Morro", $"Put back {n} original materials. Save the scene to keep it.", "OK"); }

    public static int UndoToon(Scene scene)
    {
        var sources = MaterialSources();
        int n = 0;
        foreach (var r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                string path = AssetDatabase.GetAssetPath(m);
                if (!path.StartsWith(ToonFolder)) continue;
                var src = SourceOfToon(m, path, sources);
                if (!src) continue;
                mats[i] = src; changed = true; n++;
            }
            if (changed) { Undo.RecordObject(r, "Undo toon"); r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return n;
    }

    // Art bible pass: every text in every level, menu and prefab uses the art bible font (Kenney Future).
    [MenuItem("Morro/Art Bible Pass (fonts)")]
    public static void ArtBibleFonts()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        if (!font) { EditorUtility.DisplayDialog("Morro", "Font not found: " + Font, "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int n = 0;
        foreach (var entry in EditorBuildSettings.scenes.Where(e => File.Exists(e.path)))
        {
            var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMP_Text>(true)))
                if (t.font != font) { Undo.RecordObject(t, "Font"); t.font = font; EditorUtility.SetDirty(t); n++; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                foreach (var t in scope.prefabContentsRoot.GetComponentsInChildren<TMP_Text>(true))
                    if (t.font != font) { t.font = font; n++; }
        }
        EditorUtility.DisplayDialog("Morro", $"Art bible pass: {n} texts switched to Kenney Future.", "OK");
    }

    static Shader ToonShaderOrNull()
    {
        var s = Shader.Find(ToonShaderName);
        return s && s.isSupported && !ShaderUtil.ShaderHasError(s) ? s : null;   // isSupported: Unity can also drop a shader without an "error"
    }

    static Shader FindToonShader()
    {
        var s = ToonShaderOrNull();
        if (s) return s;
        EditorUtility.DisplayDialog("Morro", "The Morro/Toon shader is missing or has errors (see the Console).\nNothing was converted, so nothing turns pink.", "OK");
        return null;
    }

    // Fixes pink AND white toon materials.
    //  1. Every material in Assets/ToonMaterials gets its texture and colour back from the material it was copied
    //     from (the source's ID is in the file name, e.g. Bark_NormalTree_079b2b = first 6 characters of its ID).
    //     The first version of this tool wiped them to white; this undoes that.
    //  2. Any material whose shader is missing, broken or the old Toon package gets Morro/Toon, or URP Lit if
    //     Morro/Toon can't run. Texture and colour are only written when they could be read, never replaced by blanks.
    [MenuItem("Morro/Toon/Repair Pink or White Materials")]
    public static void RepairPink()
    {
        var toon = ToonShaderOrNull();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var target = toon ? toon : lit;

        // Source materials by the first 6 characters of their ID
        var sources = MaterialSources();

        int restored = 0, switched = 0, noSource = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) continue;
            bool isToonCopy = path.StartsWith(ToonFolder);
            string sn = m.shader ? m.shader.name : "";
            bool broken = !m.shader || sn.StartsWith("Toon") || sn == "Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(m.shader) || !m.shader.isSupported;
            if (!isToonCopy && !broken) continue;

            if (broken || (isToonCopy && m.shader != target)) { m.shader = target; switched++; }

            if (isToonCopy)
            {
                Material src = SourceOfToon(m, path, sources);
                if (src)
                {
                    Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
                    Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                    if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", src.HasProperty("_BaseMap") ? src.GetTextureScale("_BaseMap") : Vector2.one); }
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                    restored++;
                }
                else noSource++;
            }
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Morro",
            $"Shader used: {(toon ? "Morro/Toon" : "URP Lit (Morro/Toon can't run here: select Assets/Shaders/MorroToon.shader and send me the errors shown in its Inspector)")}\n" +
            $"Toon materials given their texture and colour back: {restored}\nWithout a source to copy from (left as they are): {noSource}\nMaterials switched to the working shader: {switched}", "OK");
    }

    static int ToonRenderers(IEnumerable<Renderer> renderers, Shader toon)
    {
        Directory.CreateDirectory(ToonFolder);
        int count = 0;
        foreach (var r in renderers)
        {
            if (r is ParticleSystemRenderer || r.GetComponent<TMP_Text>()) continue;
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (!src || src.shader == toon) continue;
                string sn = src.shader.name;
                if (!sn.Contains("Lit") || sn.Contains("Unlit")) continue;   // only lit surfaces; keep unlit signs, UI, skies
                // Glowing (wall-walk spots, fire), cut-out (leaves) and see-through materials stay URP Lit:
                // the toon copy would lose the glow, turn leaves into solid squares and make glass opaque.
                if (src.IsKeywordEnabled("_EMISSION") || src.IsKeywordEnabled("_ALPHATEST_ON") ||
                    (src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f) ||
                    (src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f)) continue;
                mats[i] = ToonCopy(src, toon);
                changed = true; count++;
            }
            if (changed) { Undo.RecordObject(r, "Toon"); r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
        }
        AssetDatabase.SaveAssets();
        return count;
    }

    static Material ToonCopy(Material src, Shader toon)
    {
        string safe = string.Join("_", src.name.Split(Path.GetInvalidFileNameChars()));
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));        // stable between sessions
        string path = $"{ToonFolder}/{safe}_{(guid.Length >= 6 ? guid.Substring(0, 6) : "scene")}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;

        Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : (src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null);
        Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);

        m = new Material(toon) { name = src.name + " (Toon)" };
        void T(string p, Texture t) { if (m.HasProperty(p)) m.SetTexture(p, t); }
        void C(string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        void F(string p, float f) { if (m.HasProperty(p)) m.SetFloat(p, f); }
        T("_MainTex", tex); T("_BaseMap", tex); T("_1st_ShadeMap", tex); T("_2nd_ShadeMap", tex);
        C("_BaseColor", col);
        C("_1st_ShadeColor", col * 0.78f);            // soft first shadow band
        C("_2nd_ShadeColor", col * 0.58f);            // darker core shadow
        F("_BaseColor_Step", 0.55f); F("_BaseShade_Feather", 0.02f);   // crisp light/shadow edge = cel look
        F("_ShadeColor_Step", 0.3f); F("_1st2nd_Shades_Feather", 0.02f);
        F("_Outline_Width", 0.6f); C("_Outline_Color", new Color(0.15f, 0.13f, 0.1f, 1f));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }


    // =====================================================================
    // Stylized forest materials
    // The Stylized_Forest FBX files carry their own materials with NO textures (so trees render
    // flat light green), while the textures sit in Textures/Stylized_Forest. This builds a proper
    // URP material per name (texture + alpha cut-out + double-sided for leaves) and tells each FBX
    // to use it. Model files are not changed; only their import settings (remaps).
    // =====================================================================
    const string ForestTex = "Assets/Textures/Stylized_Forest/";
    const string ForestMats = "Assets/Stylized_Forest/Materials (Fixed)";

    [MenuItem("Morro/Fix Stylized Forest Materials")]
    public static void FixForestMaterials() => FixForestMaterials(true);

    static void FixForestMaterials(bool showDialog)
    {
        Directory.CreateDirectory(ForestMats);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        int fixedCount = 0; var missing = new HashSet<string>();

        foreach (string fbx in Directory.GetFiles("Assets/Stylized_Forest", "*.fbx"))
        {
            string path = fbx.Replace('\\', '/');
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!importer) continue;
            bool changed = false;
            foreach (var embedded in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                var tex = FindForestTexture(embedded.name);
                if (!tex) { missing.Add(embedded.name); continue; }
                var mat = ForestMaterial(embedded.name, tex, lit);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), mat);
                changed = true;
            }
            if (changed) { importer.SaveAndReimport(); fixedCount++; }
        }
        AssetDatabase.SaveAssets();
        if (showDialog)
            EditorUtility.DisplayDialog("Morro", $"Fixed materials on {fixedCount} forest models." +
                (missing.Count > 0 ? "\nNo texture found for: " + string.Join(", ", missing) : ""), "OK");
    }

    static Texture2D FindForestTexture(string matName)
    {
        // Leaves prefer the "_C" texture (the cut-out version); special cases where names differ
        var names = new List<string> { matName + "_C", matName };
        if (matName == "Leaves_Pine") names.InsertRange(0, new[] { "Leaf_Pine_C", "Leaf_Pine" });
        if (matName.StartsWith("Rocks")) names.Add("Rocks_Diffuse");
        if (matName.StartsWith("PathRocks") || matName.StartsWith("RockPath")) names.Add("PathRocks_Diffuse");
        foreach (string n in names)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ForestTex + n + ".png");
            if (t) return t;
        }
        return null;
    }

    static Material ForestMaterial(string name, Texture2D tex, Shader lit)
    {
        string path = $"{ForestMats}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.1f);
        bool cutout = name.Contains("Lea") || name.Contains("Grass") || name.Contains("Flower") || name.Contains("Fern") || name.Contains("Petal");
        if (cutout)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);                                         // leaves visible from both sides
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- model sizing helpers (models come in all sizes) ----------

    static Bounds RenderBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void FitHeight(GameObject go, float height)
    {
        float h = RenderBounds(go).size.y;
        if (h > 0.0001f) go.transform.localScale *= height / h;
        var b = RenderBounds(go);
        go.transform.position += Vector3.up * (go.transform.parent ? go.transform.parent.position.y - b.min.y : -b.min.y);   // stand on the ground
    }

    static void FitToSize(GameObject go, float size)
    {
        float s = RenderBounds(go).size.magnitude / Mathf.Sqrt(3f);
        if (s > 0.0001f) go.transform.localScale *= size / s;
    }

    static void CenterOn(GameObject go, Vector3 point)
    {
        go.transform.position += point - RenderBounds(go).center;
    }
}
