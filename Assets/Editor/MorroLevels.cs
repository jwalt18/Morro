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

// Level builders (menu bar: Morro > Levels > ...). Same idea as the combat tutorial builder:
// each one builds or fixes a level from the numbers below, so to change a level, edit the numbers and run it again.
//
//   1  Set Build Order                  MainMenu, Tutorial, Level1-4, Ending
//   2  Tutorial: Add Wall-Walk Section  adds a gap + orange wall before the finish (keeps your other changes)
//   3  Level 1 Forest                   a COPY of DemoLevel (the prototype layout) dressed as a forest, + wall walking
//   4  Level 2 Cave                     EDITS the maze: 2x size, flag finish, spike traps, pause menu, NPCs
//   5  Level 3 Mountain                 EDITS Level3: fog, torches, 5 lanterns, summit gate (keeps the rock ranges)
// Levels 2 and 3 are re-runnable: a second run starts again from the copy saved before the FIRST run.
//   6  Level 4 Castle (build)           NEW scene: snake boss, 3 levers, falling axe
// Before editing a scene that already exists, a copy is saved to Assets/Scenes/Backups.
public static partial class MorroTools
{
    const string LevelMats   = "Assets/Scenes/LevelData";
    const string BackupDir   = "Assets/Scenes/Backups";
    const string Level1Path  = "Assets/Scenes/Level1.unity";
    const string Level2Path  = "Assets/Scenes/Level2.unity";
    const string Level3Path  = "Assets/Scenes/Level3.unity";
    const string Level4Path  = "Assets/Scenes/Level4.unity";
    const string EndingPath  = "Assets/Scenes/Ending.unity";
    const string NpcModel    = "Assets/Enemies/FBX/Frog.fbx";        // a different frog from the players
    const string BossModel   = "Assets/Enemies/FBX/Snake_angry.fbx";
    const string SnakeCtrl   = "Assets/Enemies/Enemy Controllers/SnakeAnimator.controller";
    const string HissClip    = "Assets/Audio/SFX/snake-hiss.mp3";
    const string TorchModel  = "Assets/Fantasy_Props/FBX/Torch_Metal.fbx";
    const string LanternModel= "Assets/Fantasy_Props/FBX/Lantern_Wall.fbx";
    const string AxeModel    = "Assets/Fantasy_Props/FBX/Axe_Bronze.fbx";
    const string SpikesModel = "Assets/Platform_Pack_Quar/Level and Mechanics/FBX/Spikes.fbx";
    const string LeverPrefab = "Assets/Dungeon/Free Modular Low Poly Dungeon/lever.prefab";
    const string LeverBase   = "Assets/Dungeon/Free Modular Low Poly Dungeon/lever base.prefab";
    const string TowerModel  = "Assets/Castle_Pack/Models/FBX format/tower-square.fbx";
    const string BannerModel = "Assets/Castle_Pack/Models/FBX format/flag-banner-long.fbx";
    const string SkyDir      = "Packages/xyz.staggartcreations.skyboxes/Skyboxes/";

    // =====================================================================
    // NPC lines (Abuelo Coqui, the old coqui historian from the World Building Atlas).
    // Edit freely: they're also editable per level in the NPC's Inspector after building.
    // =====================================================================
    // The world story is told once, in full, by the intro (IntroStory). Abuelo's lines are about where the
    // frogs are NOW and what to do next, written to work for one player or two.
    static readonly string[] IntroPages =
    {
        "El Yunque, Puerto Rico.\n\nA rainforest of rivers, mist and mountains, home to more creatures than anyone can count.",
        "Five years ago, humans walked its trails. They built paths, gates and towers.\n\nWhen they left, they left their things behind.",
        "The animals made the ruins their homes. The coqui frogs, the smallest singers of the forest, learned to work the humans' old levers and stone plates.",
        "Two years ago a great snake rose in the Elfin Mountains. The coquis and their neighbours drove it away, but many were lost.",
        "Soon after, a guardian came to the old castle beyond the mountain. Its blessings brought peace, and the forest has sung its praise every night since.",
        "Last night, two young coquis saw the guardian in the moonlight... doing something strange.\n\nTonight they set out to learn the truth. First, they must learn to fight.",
    };
    static readonly string[] ForestLines =
    {
        "You saw it too? Then I am not just an old frog seeing things.",
        "To reach the castle you must cross my forest. The humans' gates still block the path.",
        "Pull the lever on your side. If a friend walks with you, the lever opens THEIR gate, and the stone plate on their side opens yours.",
        "The rivers are too wide to jump. Look for the glowing orange spots on the hedge, jump beside it and walk along it.",
        "Meet me past the flags. The cave is the only way to the mountain.",
    };
    static readonly string[] CaveLines =
    {
        "The spiders moved into this cave when the humans left. Lately there are far more of them than there should be.",
        "Reach the old exit at the far end. It opens the gate between the tunnels, so you can go on together.",
        "Something big nests past the exit. Hearts grow in its den if you need them.",
        "The map in the corner fills in as you explore. Use it.",
    };
    static readonly string[] MountainLines =
    {
        "This fog came the same week the guardian did. I do not think that is chance.",
        "Carry a torch to each of the five lanterns on the trail. A frog holding a torch cannot fight: drop it with Interact when you must.",
        "The old gates on this trail only open once the beasts in front of them are beaten.",
        "At the summit a giant wasp guards the road to the castle. When it stops and crouches, it is about to leap. Move!",
    };
    static readonly string[] CastleLines =
    {
        "So it is true. The guardian is the snake we drove from the mountain. It never left. It only changed its name.",
        "Your fists will not pierce its scales. But the humans hung a great axe above this hall, held back by three ropes.",
        "Pull the three levers to cut them. One lever is locked behind a gate; the stone plate opens it.",
        "When the first rope falls it will call its brood. Stay out of reach when it rears up and hisses.",
        "Go, little ones. Finish the story I could not.",
    };

    // =====================================================================
    // 1. Build order
    // =====================================================================
    [MenuItem("Morro/Levels/1  Set Build Order")]
    public static void SetBuildOrder()
    {
        var order = new[] { "Assets/Scenes/MainMenu.unity", TutorialPath, Level1Path, Level2Path, Level3Path, Level4Path, EndingPath };
        var scenes = order.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        foreach (var s in EditorBuildSettings.scenes)      // keep anything else (e.g. DemoLevel), switched off, at the end
            if (!order.Contains(s.path) && File.Exists(s.path)) scenes.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = scenes.ToArray();
        string missing = string.Join("\n", order.Where(p => !File.Exists(p)));
        EditorUtility.DisplayDialog("Morro", "Build order set.\n" + (missing.Length > 0 ? "Not built yet:\n" + missing : "All scenes present."), "OK");
    }

    // =====================================================================
    // 2. Tutorial: wall-walk section. The finish moves from z 178 to z 228 and a 16 m gap
    //    (z 186-202) with an orange-spotted wall on the left goes in front of it.
    // =====================================================================
    [MenuItem("Morro/Levels/2  Tutorial: Add Wall-Walk Section")]
    public static void TutorialWallWalk()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(TutorialPath, OpenSceneMode.Single);
        if (Find(scene, "WallWalkSection")) { EditorUtility.DisplayDialog("Morro", "The tutorial already has the wall-walk section.", "OK"); return; }
        Backup(TutorialPath);

        var level = Find(scene, "Level");
        Transform part(string n) => level ? level.transform.Find(n) : null;
        if (!level || !part("Floor") || !part("WallWest") || !part("WallEast") || !part("WallEnd"))
        { EditorUtility.DisplayDialog("Morro", "Couldn't find Level/Floor/WallWest/WallEast/WallEnd in the tutorial.", "OK"); return; }

        const float zMin = -6f, gapStart = 186f, gapEnd = 202f, zMax = 236f;
        float w = HalfWidth * 2f;
        var stone = Mat("Stone", new Color32(150, 146, 138, 255));
        var wood  = Mat("Wood", new Color32(120, 84, 52, 255));

        // Floor: before the gap + after it
        SetBox(part("Floor"), new Vector3(0, -0.5f, (zMin + gapStart) / 2f), new Vector3(w + 2, 1, gapStart - zMin));
        Box("Floor (after gap)", level, new Vector3(0, -0.5f, (gapEnd + zMax) / 2f), new Vector3(w + 2, 1, zMax - gapEnd), part("Floor").GetComponent<Renderer>().sharedMaterial);
        foreach (var side in new[] { "WallWest", "WallEast" })
        {
            var t = part(side);
            SetBox(t, new Vector3(t.position.x, WallHeight / 2, (zMin + zMax) / 2f), new Vector3(1, WallHeight, zMax - zMin));
        }
        part("WallEnd").position = new Vector3(0, WallHeight / 2, zMax + 0.5f);

        // The walkable wall: a slab just inside the west wall, a bit longer than the gap
        var section = new GameObject("WallWalkSection");
        var walkWall = Box("WallWalk Wall", level, new Vector3(-HalfWidth + 0.3f, WallHeight / 2, (gapStart + gapEnd) / 2f),
                           new Vector3(0.6f, WallHeight, gapEnd - gapStart + 8f), stone);
        AddWallWalk(walkWall);
        walkWall.GetComponent<WallWalkSurface>().spots.transform.SetParent(section.transform, true);

        // Move the finish and its board past the gap; checkpoint + instructions before it
        var finish = Find(scene, "FinishZone");
        if (finish) finish.transform.position = new Vector3(0, 0, 228f);
        var oldBoard = scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Board: Both frogs"));
        if (oldBoard) oldBoard.transform.position = new Vector3(-6.5f, 0f, 218f);
        AddCheckpoint("Checkpoint4", 172f);
        AddLabel("Orange spots = sticky wall!\nJump beside it, walk along it.\nJump again to let go.", new Vector3(6.5f, 0f, 176f), wood);
        var kill = Find(scene, "KillZone (safety net)");
        if (kill)
        {
            kill.transform.position = new Vector3(0, -12f, (zMin + zMax) / 2f);
            kill.GetComponent<BoxCollider>().size = new Vector3(200, 2, 500);
        }

        RebakeNavMesh(level.GetComponent<NavMeshSurface>(), TutorialData + "/NavMesh-CombatTutorial.asset");
        ToonPass(scene);
        Save(scene, TutorialPath, "Added the wall-walk section to the combat tutorial (gap at z 186-202, finish moved to z 228).");
    }

    [MenuItem("Morro/Levels/2b Tutorial: Add Story Intro")]
    public static void TutorialIntro()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureResourcesFont();
        var scene = EditorSceneManager.OpenScene(TutorialPath, OpenSceneMode.Single);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == "Story Intro")) Object.DestroyImmediate(old);
        var intro = new GameObject("Story Intro").AddComponent<IntroStory>();
        intro.pages = IntroPages;
        intro.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        ToonPass(scene);
        Save(scene, TutorialPath, "Added the story intro to the tutorial. It shows after New Game (Play the tutorial directly: clear it with Edit > Clear All PlayerPrefs to see it again).");
    }

    // =====================================================================
    // 3. Level 1: Small forest = a copy of DemoLevel (built from the low-code prototype), dressed as a forest.
    //    Same layout: two lanes split by a hedge (P1 west, P2 east). The plate in P2's lane opens gate A in P1's
    //    lane; the lever past P1's gate opens gate B in P2's lane. New: the two rivers are 10 m wide (too far
    //    to jump), so each has an orange-spotted stretch of the middle hedge to wall-walk along, as in the prototype.
    // =====================================================================
    [MenuItem("Morro/Levels/3  Level 1 Forest (from DemoLevel)")]
    public static void BuildForest()
    {
        if (!ConfirmNew(Level1Path)) return;
        EnsureResourcesFont();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // nothing open while the file is replaced
        File.Copy(DemoLevel, Level1Path, true);                                        // keeps Level1's .meta, so its ID stays the same
        AssetDatabase.ImportAsset(Level1Path);
        var scene = EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
        var join = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<SplitScreenJoin>(true)).FirstOrDefault(j => j);

        var grass = TexMat("ForestGrass", "Assets/Textures/Stylized_Forest/Grass.png", new Vector2(30, 6), new Color32(190, 220, 160, 255));
        var hedge = TexMat("Hedge", "Assets/Textures/Stylized_Forest/Leaves_NormalTree.png", new Vector2(40, 3), new Color32(120, 170, 100, 255));
        var bark  = LMat("ForestWood", new Color32(120, 84, 52, 255));
        var water = LMat("Stream", new Color32(80, 150, 185, 255));
        var stone = LMat("ForestStone", new Color32(140, 140, 132, 255));

        // Re-colour the prototype blocks
        foreach (var go in scene.GetRootGameObjects())
        {
            string n = go.name;
            Material m = n.StartsWith("Ground") ? grass : n.StartsWith("Water") && !n.Contains("KillZone") ? water :
                         n.StartsWith("Wall") ? hedge : n.StartsWith("Gate") ? bark : null;
            if (m) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
            // Checkpoint walls and the finish strip stay as invisible triggers; flags mark them instead
            if (n.Contains("Checkpoint") || n == "FinishZone" || n.Contains("KillZone"))
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        // Flags: one per lane at each checkpoint, two at the finish
        foreach (var go in scene.GetRootGameObjects().Where(g => g.name.Contains("Checkpoint")).ToList())
            FlagAt(CheckFlag, new Vector3(Mathf.Sign(go.transform.position.x) * 90f, 0, go.transform.position.z + 2f), 2.5f);
        var finish = Find(scene, "FinishZone");
        if (finish) foreach (float x in new[] { -50f, 50f }) FlagAt(GoalFlag, new Vector3(x, 0, finish.transform.position.z), 3f);

        // Lever and plate swapped so ONE player can finish (and two still need each other):
        //   - the lever now stands in player 1's lane, BEFORE gate A
        //       2 players: it opens gate B (player 2's gate)      1 player: it opens gate A (and B)
        //   - the plate now sits in player 2's lane, PAST gate B: player 2 stands on it to open gate A for player 1
        var gateA = Find(scene, "GateA") ? Find(scene, "GateA").GetComponent<Gate>() : null;
        var gateB = Find(scene, "GateB") ? Find(scene, "GateB").GetComponent<Gate>() : null;
        var leverGo = Find(scene, "LeverB");
        var plateGo = Find(scene, "PressurePlateA");
        if (gateA && gateB && leverGo && plateGo)
        {
            leverGo.transform.position = new Vector3(gateA.transform.position.x + 7f, leverGo.transform.position.y, -8f);
            var lever = leverGo.GetComponent<Lever>();
            lever.gates = new[] { gateB };
            lever.soloGates = new[] { gateA, gateB };
            plateGo.transform.position = new Vector3(plateGo.transform.position.x, plateGo.transform.position.y, 12f);
            var plateComp = plateGo.GetComponent<PressurePlate>();
            plateComp.gates = new[] { gateA };
            EditorUtility.SetDirty(lever); EditorUtility.SetDirty(plateComp);
            // The gates' only collider was a small child box, so a frog could jump through the gap: one solid box on the gate itself
            foreach (var g in new[] { gateA, gateB })
            {
                if (!g.GetComponent<BoxCollider>()) g.gameObject.AddComponent<BoxCollider>();
                var temp = g.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("(temp)"));
                if (temp) DressGate(temp.gameObject, CastleGate);       // real gate model instead of the grey block
            }
        }
        else Debug.LogWarning("[Morro] Forest: GateA/GateB/LeverB/PressurePlateA not all found; lever and plate not moved.");

        // Wall walking over each river: an orange-spotted stretch of the middle hedge (spots on both faces = both lanes)
        var walk = new GameObject("WallWalk Hedges");
        foreach (var w in scene.GetRootGameObjects().Where(g => g.name.StartsWith("Water") && g.name.Contains("temp")).ToList())
        {
            var b = Box("WallWalk over " + w.name, walk, new Vector3(0, 4f, w.transform.position.z), new Vector3(1.4f, 8f, 18f), stone);
            AddWallWalk(b);
        }

        // Abuelo in P1's lane, Abuela in P2's lane (the hedge splits the players from the start)
        if (join && join.spawnPoints.Length >= 2)
        {
            AddNpc(join.spawnPoints[0].position + new Vector3(6f, 0, 6f), 210f, ForestLines, "Abuelo Coqui");
            AddNpc(join.spawnPoints[1].position + new Vector3(-6f, 0, 6f), 150f, ForestLines, "Abuela Coqui");
        }

        // Trees outside the arena walls and along the outer walls inside; bushes and flowers in the lanes
        FixForestMaterials(false);
        var props = new GameObject("ForestDressing");
        var rng = new System.Random(11);
        string[] trees = { SF + "CommonTree_1.fbx", SF + "CommonTree_2.fbx", SF + "CommonTree_3.fbx", SF + "CommonTree_4.fbx", SF + "CommonTree_5.fbx", SF + "TwistedTree_1.fbx" };
        string[] small = { SF + "Bush_Common.fbx", SF + "Bush_Common_Flowers.fbx", SF + "Fern_1.fbx", SF + "Flower_3_Group.fbx", SF + "Flower_4_Group.fbx", SF + "Mushroom_Common.fbx", SF + "Rock_Medium_1.fbx" };
        for (float t = -110f; t <= 110f; t += 7f)
        {
            Spawn(props, Pick(rng, trees), new Vector3(t, 0, Rand(rng, 104f, 116f)), Rand(rng, 9f, 14f), rng);
            Spawn(props, Pick(rng, trees), new Vector3(t, 0, -Rand(rng, 104f, 116f)), Rand(rng, 9f, 14f), rng);
            Spawn(props, Pick(rng, trees), new Vector3(Rand(rng, 104f, 116f), 0, t), Rand(rng, 9f, 14f), rng);
            Spawn(props, Pick(rng, trees), new Vector3(-Rand(rng, 104f, 116f), 0, t), Rand(rng, 9f, 14f), rng);
        }
        var keepClear = scene.GetRootGameObjects()
            .Where(g => g.name.StartsWith("Gate") || g.name.StartsWith("Lever") || g.name.StartsWith("PressurePlate") || g.name.StartsWith("Spawn"))
            .Select(g => g.transform.position).ToList();
        for (int i = 0; i < 260; i++)
        {
            var p = new Vector3(Rand(rng, -97f, 97f), 0, Rand(rng, -97f, 97f));
            if (Mathf.Abs(p.x) < 3f || Mathf.Abs(Mathf.Abs(p.z) - 65f) < 8f || Mathf.Abs(p.z) < 3f) continue;   // divider, rivers, gate wall
            if (keepClear.Any(k => Flat(k - p) < 8f)) continue;
            bool edge = Mathf.Abs(p.x) > 90f;
            Spawn(props, Pick(rng, edge ? trees : small), p, edge ? Rand(rng, 7f, 11f) : Rand(rng, 0.5f, 1.3f), rng);
        }

        var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyDir + "Sky_Noon.mat");
        if (sky) RenderSettings.skybox = sky;
        SetDaylight(scene, new Color32(255, 236, 200, 255), 1.2f, new Color32(196, 210, 165, 255), 0.006f);
        EnsureJoinPrompt(scene, join);
        ToonPass(scene);
        Save(scene, Level1Path, "Built Level 1 from DemoLevel (forest look, wall-walk hedges over both rivers, 2 NPCs, solo-friendly lever).");
        AddToBuildSettings(Level1Path, 2);
    }

    static void FlagAt(string model, Vector3 pos, float height)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        if (!asset) return;
        var f = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        f.transform.position = pos;
        FitHeight(f, height);
        f.transform.position = new Vector3(pos.x, f.transform.position.y, pos.z);
    }

    // =====================================================================
    // 4. Level 2: the teammate's cave maze. Scales the maze 2x (walls, floor, ceiling, doors, lever),
    //    moves spawns and spiders to match, rebakes the NavMesh, swaps the finish for the tutorial's flag,
    //    adds spike traps in the corridors, the pause menu and the NPC.
    // =====================================================================
    [MenuItem("Morro/Levels/4  Level 2 Cave (maze, minimap, Spider Queen)")]
    public static void FixCave()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureResourcesFont();
        var scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
        if (Find(scene, "Maze (x2)"))
        {
            if (!EditorUtility.DisplayDialog("Morro", "Level 2 was already changed. Start again from the copy saved before the first run?", "Rebuild", "Cancel")) return;
            if (!RestoreOriginal(Level2Path)) return;
            scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
        }
        Backup(Level2Path);
        const float k = 2f;

        var join = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<SplitScreenJoin>(true)).FirstOrDefault(j => j);
        var keep = new HashSet<string> { "EventSystem", "Directional Light" };
        var oldFinish = Find(scene, "FinishZone");
        Vector3 oldFinishPos = oldFinish ? oldFinish.transform.position * k : Vector3.zero;
        if (oldFinish) Object.DestroyImmediate(oldFinish);

        // Things that move but keep their size: players' spawns, enemies, cameras, the player manager
        var maze = new GameObject("Maze (x2)");
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go == maze || keep.Contains(go.name)) continue;
            bool moveOnly = go.GetComponentInChildren<NavMeshAgent>(true) || go.GetComponentInChildren<Camera>(true) ||
                            go.GetComponent<SplitScreenJoin>() || go.name.Contains("Spawn");
            if (moveOnly) go.transform.position *= k;
            else go.transform.SetParent(maze.transform, true);
        }
        maze.transform.localScale = Vector3.one * k;
        var gates = Object.FindObjectsByType<Gate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var gate in gates) { gate.openOffset *= k; EditorUtility.SetDirty(gate); }

        // Bars between the two players' halves: solid box colliders, so a frog can't squeeze between the bars
        int barred = 0;
        foreach (var r in maze.GetComponentsInChildren<MeshRenderer>(true))
            if (r.GetComponentsInParent<Transform>(true).Any(t => t.name.ToLower().Contains("bars")) && !r.GetComponent<BoxCollider>())
            { r.gameObject.AddComponent<BoxCollider>(); barred++; }

        // Which floor spots can the frogs actually walk to? Bake with every gate open, then path-find from each spawn.
        var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
        foreach (var gate in gates) gate.gameObject.SetActive(false);
        foreach (var s in surfaces) s.BuildNavMesh();
        var tri = NavMesh.CalculateTriangulation();
        float floorY = tri.vertices.Length > 0 ? tri.vertices.Min(v => v.y) : 0f;
        var spots = new List<Vector3>();
        for (int i = 0; i < tri.indices.Length; i += 3)
        {
            Vector3 c = (tri.vertices[tri.indices[i]] + tri.vertices[tri.indices[i + 1]] + tri.vertices[tri.indices[i + 2]]) / 3f;
            if (c.y < floorY + 1.5f) spots.Add(c);      // the maze has a ceiling: ignore the navmesh on top of it
        }
        var starts = join ? join.spawnPoints.Where(t => t).Select(t => t.position).ToList() : new List<Vector3>();
        var reach = starts.Select(st => new HashSet<int>(Reachable(st, spots))).ToList();
        var both = Enumerable.Range(0, spots.Count).Where(i => reach.Count > 0 && reach.All(r => r.Contains(i))).ToList();
        var any  = Enumerable.Range(0, spots.Count).Where(i => reach.Any(r => r.Contains(i))).ToList();
        var walkable = (both.Count > 0 ? both : any).Select(i => spots[i]).ToList();
        foreach (var gate in gates) gate.gameObject.SetActive(true);
        foreach (var s in surfaces) RebakeNavMesh(s, "Assets/Scenes/Level2/NavMesh-" + s.gameObject.name + ".asset");

        // The old exit: the walkable spot closest to where the old finish strip was (the west edge)
        Vector3 exitPos = oldFinishPos;
        if (walkable.Count > 0)
        {
            var best = walkable.OrderBy(p => Mathf.Abs(p.x - oldFinishPos.x)).First();
            exitPos = new Vector3(best.x, floorY, best.z);
            if (NavMesh.FindClosestEdge(best, out NavMeshHit e, NavMesh.AllAreas) && e.distance < 2f)
                exitPos += (best - e.position).normalized * (2f - e.distance);      // off the wall a little
        }
        else Debug.LogWarning("[Morro] Couldn't work out which spots are reachable; using the old finish position.");

        // 1. The bars "bars.002" and "bars.002 (2)" (with the rows stacked above them) become two sliding gates.
        //    The corridor between them is the way to the Spider Queen's den. They open with TWO levers:
        //    one at player 2's old exit, one near the middle of the maze (0, 0, 0) for player 1. One player: either lever.
        var barParts = maze.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("bars.002")).ToList();
        var columns = barParts.GroupBy(t => Mathf.Round(t.position.z)).OrderBy(gp => gp.Key).ToList();
        var barGates = new List<Gate>();
        foreach (var col in columns)
        {
            var holder = new GameObject($"Bars Gate (z {col.Key:0})");
            holder.transform.SetParent(maze.transform, false);
            holder.transform.position = new Vector3(col.First().position.x, floorY, col.Key);
            foreach (var t in col) t.SetParent(holder.transform, true);
            var g = holder.AddComponent<Gate>();
            g.openOffset = new Vector3(0, -12f, 0);           // in the maze's 2x space: sinks 24 m, out of sight under the floor
            g.speed = 6f;
            barGates.Add(g);
        }
        if (barGates.Count < 2) Debug.LogWarning($"[Morro] Cave: expected 2 columns of bars.002, found {barGates.Count}.");
        float barsX = barParts.Count > 0 ? barParts.Average(t => t.position.x) : 0f;
        float zLow = columns.Count > 0 ? columns.First().Key : 0f, zHigh = columns.Count > 1 ? columns.Last().Key : zLow + 6f;
        float zMid = (zLow + zHigh) / 2f;

        // Which way does the corridor between the bars run? Bake with the bars open and follow it both ways along x.
        foreach (var g in barGates) g.gameObject.SetActive(false);
        foreach (var s in surfaces) s.BuildNavMesh();
        var mazeBounds = RenderBounds(maze);
        float Reach(int dir)
        {
            float x = barsX, last = barsX;
            for (int step = 0; step < 200; step++)
            {
                x += dir * 2f;
                if (!NavMesh.SamplePosition(new Vector3(x, floorY, zMid), out NavMeshHit hh, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hh.position.y - floorY) > 1.5f) break;
                last = x;
            }
            return last;
        }
        float endPlus = Reach(1), endMinus = Reach(-1);
        // choose the end closer to the maze's outer edge (that's where the route leaves the maze)
        int dx = (mazeBounds.max.x - endPlus) <= (endMinus - mazeBounds.min.x) ? 1 : -1;
        float corridorEnd = dx > 0 ? endPlus : endMinus;
        float edgeX = dx > 0 ? mazeBounds.max.x : mazeBounds.min.x;
        foreach (var g in barGates) g.gameObject.SetActive(true);

        // Levers
        var leverP2 = MakeLever(exitPos, "Lever (player 2, old exit)");
        Vector3 p1Spot = new Vector3(0, floorY, 0);
        if (NavMesh.SamplePosition(p1Spot, out NavMeshHit p1Hit, 10f, NavMesh.AllAreas)) p1Spot = p1Hit.position;
        var leverP1 = MakeLever(p1Spot, "Lever (player 1, middle)");
        var bothLevers = new GameObject("Bars Gates (both levers)").AddComponent<MultiLeverGate>();
        bothLevers.levers = new[] { leverP1, leverP2 };
        bothLevers.gates = barGates.ToArray();
        bothLevers.message = "The bars slide open! Follow the corridor between them.";
        var nest = new GameObject("Spider Nest (near the exit)");
        nest.transform.position = exitPos;
        var nestSpawn = nest.AddComponent<EnemySpawner>();
        nestSpawn.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spider.prefab");
        nestSpawn.interval = 20f; nestSpawn.maxAlive = 3; nestSpawn.spawnRadius = 10f; nestSpawn.activateRadius = 30f;

        // 2. From the corridor's end, a 5 m opening through the maze's outer wall into the Spider Queen's den.
        //    Only wall pieces between the corridor's end and the outer edge are switched off.
        var den = new GameObject("Spider Den");
        var denStone = LMat("DenStone", new Color32(70, 62, 66, 255));
        var denFloor = LMat("DenFloor", new Color32(58, 52, 50, 255));
        float cutFrom = Mathf.Min(corridorEnd, edgeX), cutTo = Mathf.Max(corridorEnd, edgeX);
        var carve = new Bounds(new Vector3((cutFrom + cutTo) / 2f + dx * 1.5f, floorY + 3f, zMid), new Vector3(cutTo - cutFrom + 3f, 5f, 4.5f));
        int carved = 0;
        foreach (var r in maze.GetComponentsInChildren<Renderer>())
        {
            var b = r.bounds;
            if (!b.Intersects(carve) || b.size.y < 2f || b.min.y > floorY + 4f) continue;   // floors and the ceiling stay
            if (r.GetComponentInParent<Gate>()) continue;                                   // never the bars gates
            r.gameObject.SetActive(false);
            carved++;
        }
        foreach (var c in maze.GetComponentsInChildren<Collider>())
        {
            var b = c.bounds;
            if (b.Intersects(carve) && b.size.y >= 2f && b.min.y <= floorY + 4f && !c.GetComponentInParent<Gate>()) c.enabled = false;
        }
        Vector3 denC = new Vector3(edgeX + dx * 34f, floorY, zMid);
        float nearSide = denC.x - dx * 22f;          // the den wall facing the maze
        Box("Den Tunnel Floor", den, new Vector3((corridorEnd + nearSide) / 2f, floorY - 0.5f, zMid), new Vector3(Mathf.Abs(nearSide - corridorEnd) + 2f, 1, 6), denFloor);
        foreach (float side in new[] { -1f, 1f })
            Box("Den Tunnel Wall", den, new Vector3((edgeX + nearSide) / 2f, floorY + 5f, zMid + side * 3.5f), new Vector3(Mathf.Abs(nearSide - edgeX) + 1f, 10, 1), denStone);
        Box("Den Floor", den, denC + new Vector3(0, -0.5f, 0), new Vector3(44, 1, 44), denFloor);
        Box("Den Wall N", den, denC + new Vector3(0, 6, 22.5f), new Vector3(46, 12, 1), denStone);
        Box("Den Wall S", den, denC + new Vector3(0, 6, -22.5f), new Vector3(46, 12, 1), denStone);
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Den Wall (maze side)", den, denC + new Vector3(-dx * 22.5f, 6, side * 13.5f), new Vector3(1, 12, 18), denStone);   // 8 m doorway in the middle
            Box("Den Wall (far side)", den, denC + new Vector3(dx * 22.5f, 6, side * 13.5f), new Vector3(1, 12, 18), denStone);
        }
        var denGate = AddGate("Den Gate", den, denC + new Vector3(dx * 22.5f, 6, 0), new Vector3(1.5f, 12, 9), denStone);
        Box("Alcove Floor", den, denC + new Vector3(dx * 29.5f, -0.5f, 0), new Vector3(14, 1, 10), denFloor);
        foreach (float side in new[] { -1f, 1f }) Box("Alcove Wall", den, denC + new Vector3(dx * 29.5f, 6, side * 5.5f), new Vector3(14, 12, 1), denStone);
        Box("Alcove Back", den, denC + new Vector3(dx * 37f, 6, 0), new Vector3(1, 12, 12), denStone);
        foreach (var t in new[] { new Vector3(18, 0, 18), new Vector3(-18, 0, 18), new Vector3(18, 0, -18), new Vector3(-18, 0, -18) })
            Flame(den.transform, 2.5f, 0.45f, 18f, 4f).transform.position = denC + t + Vector3.up * 2.5f;
        DressGate(denGate.gameObject, DungeonBars);

        foreach (var s in surfaces) RebakeNavMesh(s, "Assets/Scenes/Level2/NavMesh-" + s.gameObject.name + ".asset");

        AddCheckpointAt("Checkpoint (den tunnel)", new Vector3(edgeX - dx * 2f, floorY, zMid), 2.5f);
        var queen = AddSpiderQueen(denC + new Vector3(dx * 6f, 0, 0));
        var denWake = new GameObject("Den Entrance (wakes the Queen)");
        denWake.transform.position = new Vector3(nearSide + dx * 3f, floorY, zMid);
        var dwc = denWake.AddComponent<BoxCollider>(); dwc.isTrigger = true; dwc.center = new Vector3(0, 2, 0); dwc.size = new Vector3(4, 4, 10);
        denWake.AddComponent<ZoneTrigger>().wakeBosses = new[] { queen.GetComponent<BossSleep>() };
        var arena = new GameObject("Den Gate Opener").AddComponent<ArenaGate>();
        arena.enemies = new[] { queen };
        arena.gates = new[] { denGate };
        arena.message = "The Spider Queen is beaten. The gate is open!";
        foreach (var h in new[] { new Vector3(16, 0.8f, 16), new Vector3(16, 0.8f, -16), new Vector3(-16, 0.8f, 16), new Vector3(-16, 0.8f, -16) })
            AddHeart(denC + h);
        Vector3 flagPos = denC + new Vector3(dx * 31f, 0, 0);
        AddFinish(flagPos);

        // Wider, higher camera for the maze, and the explored-areas minimap
        var cam = new GameObject("Level Camera (maze)").AddComponent<LevelCamera>();
        cam.distance = 9f; cam.minPitch = 15f; cam.maxPitch = 75f;
        var mapB = mazeBounds; mapB.Encapsulate(den.GetComponentsInChildren<Renderer>().Select(r => r.bounds.min).DefaultIfEmpty(mapB.min).Aggregate((a, b) => Vector3.Min(a, b)));
        var map = new GameObject("Maze Minimap").AddComponent<MazeMinimap>();
        map.bounds = mapB;
        map.floorY = floorY;
        map.landmarks = new[] { leverP1.transform, leverP2.transform };
        map.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        if (!Find(scene, "KillZone (safety net)")) AddKillZone(new Vector3(0, floorY - 15f, 0), new Vector3(600, 2, 600));

        if (!Object.FindAnyObjectByType<global::PauseMenu>(FindObjectsInactive.Include)) AddPauseMenu(scene);
        // One NPC per player half (the bars keep them apart at the start)
        string[] npcNames = { "Abuelo Coqui", "Abuela Coqui" };
        for (int i = 0; join && i < Mathf.Min(2, join.spawnPoints.Length); i++)
        {
            if (!join.spawnPoints[i]) continue;
            Vector3 npcPos = join.spawnPoints[i].position + new Vector3(2.5f, 0, 2.5f);
            if (NavMesh.SamplePosition(npcPos, out NavMeshHit npcHit, 6f, NavMesh.AllAreas)) npcPos = npcHit.position;
            AddNpc(npcPos, 180f, CaveLines, npcNames[i]);
        }
        EnsureJoinPrompt(scene, join);

        // (no toon pass here: the cave keeps its textured dungeon look)
        Save(scene, Level2Path, $"Level 2: maze doubled; {barGates.Count} bars gates opened by the levers at the old exit {exitPos:F0} and the middle {p1Spot:F0}; " +
                                $"the corridor between the bars runs {(dx > 0 ? "east" : "west")} to x {corridorEnd:F0}; {carved} wall pieces cut from there to the den; flag behind the den gate at {flagPos:F0}.\n\nWalk it once: the opening should start at the END of the bars corridor.");
    }

    // =====================================================================
    // 5. Level 3: Elfin Mountain in the fog. Keeps the teammate's rock ranges (moved out as backdrop).
    //   z 0     camp: spawn, NPC, 2 torches, lantern 1
    //   z 26    cliff with an opening on the right;  lantern 2 in the far-left corner, 2 spiders
    //   z 56    cliff, opening on the left;  a ramp up to a ledge with lantern 3, a rat and a snake
    //   z 86    cliff, opening on the right;  a gap crossed by wall walking (left cliff has spots)
    //   z 100+  lanterns 4 and 5, enemies;  z 128 summit gate (opens when all 5 are lit);  z 136 flag
    // =====================================================================
    [MenuItem("Morro/Levels/5  Level 3 Mountain (fog, torches, lanterns)")]
    public static void BuildMountain()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Level3Path, OpenSceneMode.Single);
        if (Find(scene, "Mountain Trail"))
        {
            if (!EditorUtility.DisplayDialog("Morro", "Level 3 already has the trail. Start again from the copy saved before the first run?", "Rebuild", "Cancel")) return;
            if (!RestoreOriginal(Level3Path)) return;
            scene = EditorSceneManager.OpenScene(Level3Path, OpenSceneMode.Single);
        }
        Backup(Level3Path);

        EnsureResourcesFont();
        const float half = 34f, cliffH = 22f, zMin = -10f, zMax = 196f;    // the wasp arena runs from z 132 to 180
        var rock  = TexMat("MountainRock", "Assets/Textures/Stylized_Forest/Rocks_Diffuse.png", new Vector2(12, 4), new Color32(150, 150, 155, 255));
        var soil  = TexMat("MountainGround", "Assets/Textures/Stylized_Forest/PathRocks_Diffuse.png", new Vector2(14, 40), new Color32(140, 150, 130, 255));
        var wood  = LMat("MountainWood", new Color32(110, 78, 50, 255));
        var spot  = LMat("MountainStone", new Color32(120, 118, 112, 255));

        // The teammate's rock ranges become the mountains around the trail. Each range is ~60 m long, so place it
        // by its real size: its inner edge 8 m outside the cliffs, never inside the play area.
        var ranges = scene.GetRootGameObjects().Where(g => g.name.StartsWith("Mountain_Range")).ToList();
        float[] rangeZ = { 20f, 60f, 100f, 130f };
        for (int i = 0; i < ranges.Count; i++)
        {
            var t = ranges[i].transform;
            int side = i % 2 == 0 ? -1 : 1;
            t.localScale = Vector3.one * 1.5f;
            t.rotation = Quaternion.Euler(0, 90, 0);                 // run the range along the trail, not across it
            t.position = new Vector3(side * (half + 40f), 0, rangeZ[i % rangeZ.Length]);
            var b = RenderBounds(ranges[i]);
            float shiftX = side < 0 ? (-half - 8f) - b.max.x : (half + 8f) - b.min.x;
            t.position += new Vector3(shiftX, -2f - b.min.y, rangeZ[i % rangeZ.Length] - b.center.z);
        }
        var join = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<SplitScreenJoin>(true)).FirstOrDefault(j => j);
        if (!join) { EditorUtility.DisplayDialog("Morro", "Level3 has no PlayerManager with SplitScreenJoin.", "OK"); return; }

        var trail = new GameObject("Mountain Trail");
        // Ground with a gap at z 90-102
        Box("Ground A", trail, new Vector3(0, -0.5f, (zMin + 90f) / 2f), new Vector3(half * 2, 1, 90f - zMin), soil);
        Box("Ground B", trail, new Vector3(0, -0.5f, (102f + zMax) / 2f), new Vector3(half * 2, 1, zMax - 102f), soil);
        foreach (float x in new[] { -half - 1f, half + 1f })
            Box(x < 0 ? "Cliff West" : "Cliff East", trail, new Vector3(x, cliffH / 2, (zMin + zMax) / 2), new Vector3(2, cliffH, zMax - zMin), rock);
        Box("Cliff South", trail, new Vector3(0, cliffH / 2, zMin - 1f), new Vector3(half * 2 + 4, cliffH, 2), rock);
        Box("Cliff North", trail, new Vector3(0, cliffH / 2, zMax + 1f), new Vector3(half * 2 + 4, cliffH, 2), rock);

        // Invisible walls 80 m tall just outside the cliffs: nothing (wall walking, rocks, knockback) gets a frog out
        var bounds = new GameObject("Bounds (invisible)");
        void Fence(Vector3 c, Vector3 size) { var f = new GameObject("Fence"); f.transform.SetParent(bounds.transform); f.transform.position = c; f.AddComponent<BoxCollider>().size = size; }
        Fence(new Vector3(-half - 2.5f, 40f, (zMin + zMax) / 2), new Vector3(3, 80, zMax - zMin + 10));
        Fence(new Vector3(half + 2.5f, 40f, (zMin + zMax) / 2), new Vector3(3, 80, zMax - zMin + 10));
        Fence(new Vector3(0, 40f, zMin - 2.5f), new Vector3(half * 2 + 10, 80, 3));
        Fence(new Vector3(0, 40f, zMax + 2.5f), new Vector3(half * 2 + 10, 80, 3));

        // Switchback cliffs: each has one 8 m opening
        WallWithGaps(trail, 26f, half, cliffH, rock, new[] { (24f, 8f) }, 3f);
        WallWithGaps(trail, 56f, half, cliffH, rock, new[] { (-24f, 8f) }, 3f);
        WallWithGaps(trail, 86f, half, cliffH, rock, new[] { (24f, 8f) }, 3f);

        // A ledge (4 m up) with a ramp, in the middle zone
        Box("Ledge", trail, new Vector3(20f, 2f, 72f), new Vector3(16f, 4f, 12f), rock);
        var ramp = Box("Ramp", trail, new Vector3(5.5f, 1.9f, 72f), new Vector3(13.5f, 0.6f, 8f), spot);
        ramp.transform.rotation = Quaternion.Euler(0, 0, 17f);

        // Wall-walk cliff along the west side of the gap
        var walk = Box("WallWalk Cliff", trail, new Vector3(-half + 0.5f, cliffH / 2, 96f), new Vector3(1f, cliffH, 22f), rock);
        AddWallWalk(walk);

        // Summit gate at z 128
        WallWithGaps(trail, 128f, half, cliffH, rock, new[] { (0f, 8f) }, 3f);
        var summit = AddGate("Summit Gate", trail, new Vector3(0, cliffH / 2, 128f), new Vector3(8, cliffH, 2), wood);
        summit.openOffset = new Vector3(0, -cliffH - 0.5f, 0);

        // Combat gates in the openings at z 56 and z 86: they open once that zone's enemies are beaten
        var combatGate2 = AddGate("Combat Gate (z56)", trail, new Vector3(-24f, cliffH / 2, 56f), new Vector3(8, cliffH, 2.5f), wood);
        var combatGate3 = AddGate("Combat Gate (z86)", trail, new Vector3(24f, cliffH / 2, 86f), new Vector3(8, cliffH, 2.5f), wood);
        combatGate2.openOffset = combatGate3.openOffset = new Vector3(0, -cliffH - 0.5f, 0);

        // Wasp arena past the summit gate (z 130-180), then a boss gate at z 182 and the flag behind it
        WallWithGaps(trail, 182f, half, cliffH, rock, new[] { (0f, 8f) }, 3f);
        var bossGate = AddGate("Wasp Gate", trail, new Vector3(0, cliffH / 2, 182f), new Vector3(8, cliffH, 2), wood);
        bossGate.openOffset = new Vector3(0, -cliffH - 0.5f, 0);
        foreach (var gg in new[] { summit, combatGate2, combatGate3, bossGate }) DressGate(gg.gameObject, CastleGate);

        RebakeNavMesh(AddSurface(trail), LevelMats + "/NavMesh-Level3.asset");

        // Start, NPC, torches (one each), lanterns
        Place(join.spawnPoints[0], new Vector3(-2f, 1f, 0f));
        Place(join.spawnPoints[1], new Vector3(2f, 1f, 0f));
        PlaceLobbyCamera(join, new Vector3(0, 12, -9), new Vector3(0, 0, 10));
        AddNpc(new Vector3(-6f, 0f, 6f), 160f, MountainLines);
        AddTorch(new Vector3(-1.5f, 0f, 4f));
        AddTorch(new Vector3(1.5f, 0f, 4f));

        var lanterns = new GameObject("Lanterns");
        Vector3[] lanternSpots = { new(8, 0, 14), new(-30, 0, 46), new(22, 4, 74), new(-28, 0, 112), new(28, 0, 118) };
        var ignitables = lanternSpots.Select((p, i) => AddLantern(lanterns, p, "Lantern " + (i + 1))).ToArray();
        var goal = new GameObject("Lantern Goal").AddComponent<IgniteGoal>();
        goal.targets = ignitables;
        goal.gates = new[] { summit };
        goal.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);

        // Enemies (zones 2 and 3 hold their gates shut until beaten)
        var zone2 = new[] { EnemyAt("Assets/Prefabs/Spider.prefab", new Vector3(-20, 0, 40)), EnemyAt("Assets/Prefabs/Spider.prefab", new Vector3(-10, 0, 48)),
                            EnemyAt("Assets/Prefabs/Rat.prefab", new Vector3(-26, 0, 50)) };
        var zone3 = new[] { EnemyAt("Assets/Prefabs/Rat.prefab", new Vector3(-8, 0, 76)), EnemyAt("Assets/Prefabs/Snake.prefab", new Vector3(14, 0, 64)),
                            EnemyAt("Assets/Prefabs/Spider.prefab", new Vector3(20, 0, 80)) };
        EnemyAt("Assets/Prefabs/Spider.prefab", new Vector3(-18, 0, 114));
        EnemyAt("Assets/Prefabs/Rat.prefab", new Vector3(18, 0, 112));
        EnemyAt("Assets/Prefabs/Snake.prefab", new Vector3(0, 0, 120));
        var g2 = new GameObject("Combat Gate Opener (z56)").AddComponent<ArenaGate>(); g2.enemies = zone2; g2.gates = new[] { combatGate2 };
        var g3 = new GameObject("Combat Gate Opener (z86)").AddComponent<ArenaGate>(); g3.enemies = zone3; g3.gates = new[] { combatGate3 };

        // The Giant Wasp
        var wasp = AddWaspBoss(new Vector3(0, 0, 160f));
        var gw = new GameObject("Wasp Gate Opener").AddComponent<ArenaGate>();
        gw.enemies = new[] { wasp }; gw.gates = new[] { bossGate };
        gw.message = "The Giant Wasp is beaten. The road to the castle is open!";
        // The puzzle: light the 3 altars with a torch and a great fireball kills the wasp
        var altarsRoot = new GameObject("Altars");
        var altars = new[] { new Vector3(-22, 0, 146), new Vector3(22, 0, 146), new Vector3(0, 0, 174) }
            .Select((a, i) => AddAltar(altarsRoot, a, "Altar " + (i + 1))).ToArray();
        var fire = new GameObject("Altar Fireball").AddComponent<AltarFireball>();
        fire.altars = altars; fire.target = wasp;
        var waspWake = new GameObject("Summit (wakes the wasp)");
        waspWake.transform.position = new Vector3(0, 0, 133f);
        var wwc = waspWake.AddComponent<BoxCollider>(); wwc.isTrigger = true; wwc.center = new Vector3(0, 2, 0); wwc.size = new Vector3(12, 4, 3);
        var wz = waspWake.AddComponent<ZoneTrigger>();
        wz.wakeBosses = new[] { wasp.GetComponent<BossSleep>() };
        wz.message = "Light the three altars with a torch!";
        var arenaLights = new GameObject("Arena Braziers");
        foreach (var t in new[] { new Vector3(-24, 0, 138), new Vector3(24, 0, 138), new Vector3(-24, 0, 176), new Vector3(24, 0, 176) })
            Flame(arenaLights.transform, 2.5f, 0.5f, 22f, 5f).transform.position = t + Vector3.up * 2.5f;

        // Checkpoints, hearts, finish, safety net
        AddCheckpointAt("Checkpoint1", new Vector3(24, 0, 30f), 5f);
        AddCheckpointAt("Checkpoint2", new Vector3(-24, 0, 60f), 5f);
        AddCheckpointAt("Checkpoint3", new Vector3(24, 0, 88f), 5f);
        AddHeart(new Vector3(-30, 0.8f, 40)); AddHeart(new Vector3(26, 4.8f, 70)); AddHeart(new Vector3(0, 0.8f, 108));
        AddCheckpointAt("Checkpoint4 (wasp arena)", new Vector3(0, 0, 133f), 5f);
        AddHeart(new Vector3(-26, 0.8f, 150)); AddHeart(new Vector3(26, 0.8f, 150)); AddHeart(new Vector3(0, 0.8f, 176));
        AddFinish(new Vector3(0, 0, 189f));
        if (!Find(scene, "KillZone (safety net)")) AddKillZone(new Vector3(0, -10f, 70f), new Vector3(300, 2, 400));
        if (!Object.FindAnyObjectByType<global::PauseMenu>(FindObjectsInactive.Include)) AddPauseMenu(scene);
        EnsureJoinPrompt(scene, join);

        // Pines and boulders along the cliffs (outside the NavMesh bake, so enemies path straight past them)
        var props = new GameObject("MountainDressing");
        var rng = new System.Random(3);
        string[] pines = { SF + "Pine_1.fbx", SF + "Pine_2.fbx", SF + "Pine_3.fbx", SF + "Pine_4.fbx", SF + "DeadTree_1.fbx" };
        string[] rocks = { SF + "Rock_Medium_1.fbx", SF + "Rock_Medium_2.fbx", SF + "Rock_Medium_3.fbx" };
        for (float z = zMin + 4; z < zMax - 4; z += 5f)
            foreach (int s in new[] { -1, 1 })
            {
                if (z > 76 && z < 110 && s < 0) continue;                 // keep the whole wall-walk approach and cliff clear
                if (Mathf.Abs(z - 26) < 6 || Mathf.Abs(z - 56) < 6 || Mathf.Abs(z - 86) < 6 || Mathf.Abs(z - 128) < 6 || Mathf.Abs(z - 182) < 6) continue;   // gateways
                bool isRock = rng.Next(3) == 0;
                var prop = Spawn(props, Pick(rng, isRock ? rocks : pines), new Vector3(s * Rand(rng, half - 4f, half - 1.5f), 0, z),
                                 isRock ? Rand(rng, 1.5f, 3.5f) : Rand(rng, 5f, 11f), rng);
                AddPropCollider(prop, isRock);                              // testers walked through them
            }

        // Fog: you see about 12-15 m; the torches and lit lanterns are the light
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional))
        { l.intensity = 0.15f; l.color = new Color32(150, 165, 200, 255); l.transform.rotation = Quaternion.Euler(50, -30, 0); }
        var nightSky = AssetDatabase.LoadAssetAtPath<Material>(SkyDir + "Sky_Night.mat");
        if (nightSky) RenderSettings.skybox = nightSky;     // fog doesn't cover the sky, so make the sky dark too
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.05f;
        RenderSettings.fogColor = new Color32(28, 31, 38, 255);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(52, 57, 70, 255);

        ToonPass(scene);
        Save(scene, Level3Path, "Level 3: mountain trail, fog, 2 torches, 5 lanterns, 2 combat gates, the summit gate and the Giant Wasp arena.");
    }

    // =====================================================================
    // 6. Level 4: Castle. Entrance hall (spawn + NPC) to the south, a 56 x 56 courtyard arena.
    //    The snake sits in the middle; the axe hangs over it from a beam. Levers on the west, north and east walls.
    // =====================================================================
    [MenuItem("Morro/Levels/6  Level 4 Castle (snake boss)")]
    public static void BuildCastle()
    {
        if (!ConfirmNew(Level4Path)) return;
        EnsureResourcesFont();
        var scene = NewLevelScene(out var join, "Sky_Dusk.mat");
        if (scene == default) return;

        const float half = 28f, wallH = 16f;
        var stone = LMat("CastleStone", new Color32(128, 124, 132, 255));
        var floor = LMat("CastleFloor", new Color32(96, 92, 100, 255));
        var dais  = LMat("CastleDais", new Color32(70, 66, 74, 255));
        var wood  = LMat("CastleWood", new Color32(100, 70, 45, 255));
        var rope  = LMat("Rope", new Color32(190, 160, 110, 255));

        var level = new GameObject("Level");
        Box("Arena Floor", level, new Vector3(0, -0.5f, 0), new Vector3(half * 2, 1, half * 2), floor);
        Box("Hall Floor", level, new Vector3(0, -0.5f, -half - 14f), new Vector3(14, 1, 28), floor);
        Box("Wall West", level, new Vector3(-half - 1, wallH / 2, 0), new Vector3(2, wallH, half * 2 + 4), stone);
        Box("Wall East", level, new Vector3(half + 1, wallH / 2, 0), new Vector3(2, wallH, half * 2 + 4), stone);
        Box("Wall North", level, new Vector3(0, wallH / 2, half + 1), new Vector3(half * 2 + 4, wallH, 2), stone);
        WallWithGaps(level, -half - 1f, half + 2f, wallH, stone, new[] { (0f, 8f) }, 2f);      // south wall, 8 m archway
        Box("Hall West", level, new Vector3(-8, wallH / 2, -half - 14f), new Vector3(2, wallH, 28), stone);
        Box("Hall East", level, new Vector3(8, wallH / 2, -half - 14f), new Vector3(2, wallH, 28), stone);
        Box("Hall Back", level, new Vector3(0, wallH / 2, -half - 29f), new Vector3(18, wallH, 2), stone);
        var daisGo = Box("Dais", level, new Vector3(0, 0.25f, 0), new Vector3(12, 0.5f, 12), dais);
        daisGo.transform.rotation = Quaternion.Euler(0, 45, 0);
        RebakeNavMesh(AddSurface(level), LevelMats + "/NavMesh-Level4.asset");

        // Dressing: towers in the corners, banners on the walls
        var props = new GameObject("CastleDressing");
        foreach (var c in new[] { new Vector3(-half, 0, -half), new Vector3(half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half) })
            AddMeshColliders(SpawnFixed(props, TowerModel, c, 26f));   // the model has none: frogs walked through
        foreach (var b in new[] { new Vector3(-half + 0.1f, 8, -14), new Vector3(-half + 0.1f, 8, 14), new Vector3(half - 0.1f, 8, -14), new Vector3(half - 0.1f, 8, 14), new Vector3(-12, 8, half - 0.1f), new Vector3(12, 8, half - 0.1f) })
        {
            var banner = SpawnFixed(props, BannerModel, b, 7f);
            if (banner) banner.transform.rotation = Quaternion.LookRotation(new Vector3(-b.x, 0, -b.z).normalized) * banner.transform.rotation;   // keep the model's own import rotation
        }

        // The boss
        var boss = AddBoss(Vector3.zero);

        // The axe: a pendulum hung from a beam straight above the snake, pulled aside to the east and tied there by 3 ropes.
        // When the last rope is cut it swings down and the BLADE hits the snake's head.
        const float axeLen = 7f, heldAngle = 75f;
        float pivotY = boss.headHeight + axeLen + 0.6f;
        Box("Axe Beam", props, new Vector3(0, pivotY + 0.6f, 0), new Vector3(1.2f, 1.2f, half * 2 + 4), wood);
        var axeDrop = new GameObject("Axe Drop").AddComponent<AxeDrop>();
        axeDrop.boss = boss;
        axeDrop.heldAngle = heldAngle;
        axeDrop.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        var pivot = new GameObject("Axe Pivot").transform;
        pivot.SetParent(axeDrop.transform);
        pivot.position = new Vector3(0, pivotY, 0);
        axeDrop.pivot = pivot;
        var axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AxeModel);
        if (axeAsset)
        {
            var axe = (GameObject)PrefabUtility.InstantiatePrefab(axeAsset);
            axe.transform.SetParent(pivot);
            StandUpLongest(axe);
            FitHeight(axe, axeLen);
            if (HeadIsAtTop(axe)) axe.transform.rotation = Quaternion.Euler(180, 0, 0) * axe.transform.rotation;   // blade down
            var b = RenderBounds(axe);
            axe.transform.position += new Vector3(-b.center.x, pivotY - b.max.y, -b.center.z);              // handle end at the pivot
        }
        // Ropes from the raised blade to the top of the east wall
        pivot.localRotation = Quaternion.Euler(0, 0, heldAngle);
        Vector3 blade = pivot.TransformPoint(new Vector3(0, -axeLen + 0.8f, 0));
        // (left raised, as it will be at Play; AxeDrop sets the same angle when the level starts)
        var ropes = new List<GameObject>();
        foreach (float z in new[] { -1.5f, 0f, 1.5f })
        {
            var r = RopeBetween(blade + new Vector3(0, 0, z * 0.3f), new Vector3(half - 0.5f, wallH, z * 4f), rope);
            r.name = "Rope " + (ropes.Count + 1);
            r.transform.SetParent(axeDrop.transform, true);
            ropes.Add(r);
        }
        axeDrop.ropes = ropes.ToArray();

        // Snakes join the fight once the first rope is cut
        var summons = boss.gameObject.AddComponent<EnemySpawner>();
        summons.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Snake.prefab");
        summons.interval = 14f; summons.maxAlive = 2; summons.spawnRadius = 14f; summons.activateRadius = 0f; summons.startEnabled = false;
        axeDrop.bossSummons = summons;

        // Levers on three walls, numbered to match the ropes. Lever 2 (north) sits in a gated alcove:
        // a stone plate opens it while a frog stands on it (one player: the plate latches open).
        // Levers 1 (west) and 3 (east) sit on ledges 7 m up the walls: climb crates (1 high, then 2 high) to reach them.
        const float ledgeTop = 7f, crate = 2.4f;
        var climb = new GameObject("Lever Climbs");
        foreach (int sx in new[] { -1, 1 })
        {
            float wallX = sx * (half - 2.5f);
            Box("Lever Ledge", climb, new Vector3(wallX, ledgeTop - 0.5f, -1.5f), new Vector3(5f, 1f, 10f), stone);
            AddCrateStack(climb, new Vector3(sx * (half - 3.5f), 0, -14f), 1, crate);
            AddCrateStack(climb, new Vector3(sx * (half - 3.5f), 0, -10f), 2, crate);
        }
        Vector3[] leverSpots = { new(-half + 2.5f, ledgeTop, 0), new(0, 0, half - 1.5f), new(half - 2.5f, ledgeTop, 0) };
        for (int i = 0; i < 3; i++) AddBossLever(leverSpots[i], axeDrop, i, wood);
        // Lever 2's alcove: walls too tall to jump, a roof, and see-through bars as its gate
        foreach (float x in new[] { -4.5f, 4.5f }) Box("Alcove Wall", level, new Vector3(x, 6f, half - 3.5f), new Vector3(1, 12, 7), stone);
        Box("Alcove Roof", level, new Vector3(0, 12.5f, half - 3.5f), new Vector3(10, 1, 7), stone);
        var alcoveGate = AddGate("Alcove Gate", level, new Vector3(0, 6f, half - 7f), new Vector3(8, 12, 1), wood);
        DressGate(alcoveGate.gameObject, DungeonBars);
        var plateMat = LMat("Plate", new Color32(170, 165, 150, 255));
        AddPlate(new Vector3(-16f, 0f, 14f), plateMat, alcoveGate);
        var plate = Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None).First(p => p.gates.Contains(alcoveGate));
        plate.latchWhenSolo = true;

        // Real castle wall models over the grey wall blocks
        foreach (var w in level.GetComponentsInChildren<Transform>().Where(t => t.parent == level.transform &&
                     (t.name.StartsWith("Wall") || t.name.StartsWith("Hall W") || t.name.StartsWith("Hall E") || t.name.StartsWith("Hall B") || t.name.StartsWith("Alcove Wall"))).Select(t => t.gameObject).ToList())
            DressWall(w, CastleWall);

        // The snake stays still until a frog walks through the arena doorway
        var wake = new GameObject("Boss Wake Zone");
        wake.transform.position = new Vector3(0, 2f, -half + 2f);
        wake.AddComponent<BoxCollider>().size = new Vector3(10, 4, 4);
        wake.AddComponent<BossWakeZone>().boss = boss;

        // Spawn in the hall, NPC by the archway, checkpoint at the arena entrance, hearts in the corners
        Place(join.spawnPoints[0], new Vector3(-2f, 1f, -half - 22f));
        Place(join.spawnPoints[1], new Vector3(2f, 1f, -half - 22f));
        PlaceLobbyCamera(join, new Vector3(0, 22, -half - 26f), new Vector3(0, 0, 0));
        AddNpc(new Vector3(4f, 0f, -half - 10f), 200f, CastleLines);
        AddCheckpointAt("Checkpoint (arena door)", new Vector3(0, 0, -half - 4f), 6f);
        AddHeart(new Vector3(-half + 4, 0.8f, -half + 4)); AddHeart(new Vector3(half - 4, 0.8f, half - 4));
        AddHeart(new Vector3(-half + 4, 0.8f, half - 4)); AddHeart(new Vector3(half - 4, 0.8f, -half + 4));
        AddKillZone(new Vector3(0, -10f, -10f), new Vector3(200, 2, 200));
        EnsureJoinPrompt(scene, join);

        SetDaylight(scene, new Color32(200, 190, 220, 255), 0.9f, new Color32(80, 78, 96, 255), 0.01f);
        ToonPass(scene);
        SaveNew(scene, Level4Path, 5, "Built Level 4 (castle boss: plate-gated lever, snake adds, swinging axe).\n\nCheck the axe in the Scene view: the blade should be at the bottom. If not, rotate the model under Axe Drop/Axe Pivot by 180 on X.");
    }

    // =====================================================================
    // Building blocks
    // =====================================================================

    // Runtime UI (screen messages) loads the art-bible font from Resources; copy it there once.
    static void EnsureResourcesFont()
    {
        const string dest = "Assets/Resources/Kenney Future SDF.asset";
        if (File.Exists(dest) || !File.Exists(Font)) return;
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.CopyAsset(Font, dest);
    }

    // Toon materials for everything in the scene, done by every builder so new levels are always toon.
    // Silent (no dialog); skips if the Unity Toon Shader isn't installed.
    static void ToonPass(Scene scene)
    {
        var toon = ToonShaderOrNull();
        if (!toon) { Debug.LogWarning("[Morro] Toon shader not found; level left with URP Lit materials."); return; }
        int n = ToonRenderers(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true)), toon);
        Debug.Log($"[Morro] Toon pass: {n} material slots converted in {scene.name}");
    }

    const string DungeonBars = "Assets/Dungeon/Free Modular Low Poly Dungeon/bars.001.prefab";
    const string CastleGate  = "Assets/Castle_Pack/Models/FBX format/gate.fbx";
    const string CastleWall  = "Assets/Castle_Pack/Models/FBX format/wall.fbx";
    const string Crate       = "Assets/Dungeon/Free Modular Low Poly Dungeon/wooden box.prefab";
    const string Pillar      = "Assets/Dungeon/Free Modular Low Poly Dungeon/pillar.prefab";

    static Lever MakeLever(Vector3 pos, string name)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 1f, 0); col.size = new Vector3(3f, 2f, 3f);
        var lever = root.AddComponent<Lever>();
        lever.handle = LeverModel(root);
        lever.gates = new Gate[0];
        return lever;
    }

    // Puts a model inside a box (world space) without breaking it:
    //  - the model keeps its own import rotation (Blender exports carry one; overwriting it laid models on
    //    their side, which is what scrambled the castle walls and the alcove gate)
    //  - it is stretched by an unrotated holder, so "wider" really means wider in the world, whatever
    //    way the model itself is turned
    //  - alignLongSide turns it 90 degrees (on top of its own rotation) when its long side runs the other way
    static GameObject FitModelToBox(string modelPath, Bounds target, bool alignLongSide, string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (!asset) return null;
        var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        foreach (var c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var holder = new GameObject(name);
        m.transform.SetParent(holder.transform, true);
        var b = RenderBounds(m);
        if (alignLongSide && (target.size.x >= target.size.z) != (b.size.x >= b.size.z))
        {
            m.transform.rotation = Quaternion.Euler(0, 90, 0) * m.transform.rotation;
            b = RenderBounds(m);
        }
        m.transform.position -= b.center;                                  // model centred on the holder
        holder.transform.localScale = new Vector3(target.size.x / Mathf.Max(0.01f, b.size.x),
                                                  target.size.y / Mathf.Max(0.01f, b.size.y),
                                                  target.size.z / Mathf.Max(0.01f, b.size.z));
        holder.transform.position = target.center;
        return holder;
    }

    // A real model in place of a gate's grey block: stretched to the block, the block's own renderer switched off
    // (its collider stays, so it still blocks). The castle alcove and the den use bars, so you can see through.
    static void DressGate(GameObject gate, string modelPath)
    {
        var box = gate ? gate.GetComponent<Renderer>() : null;
        if (!gate) return;
        Bounds target = box ? box.bounds : RenderBounds(gate);
        var m = FitModelToBox(modelPath, target, true, gate.name + " (model)");
        if (!m) return;
        m.transform.SetParent(gate.transform, true);
        if (box) box.enabled = false;
    }

    // Real wall models (Castle Pack) tiled along a grey wall block; the block keeps its collider, loses its renderer.
    static void DressWall(GameObject wall, string modelPath)
    {
        var box = wall ? wall.GetComponent<Renderer>() : null;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (!asset || !box) return;
        Bounds t = box.bounds;
        bool alongX = t.size.x >= t.size.z;
        float length = alongX ? t.size.x : t.size.z;
        // piece length: about as long as the wall is tall, so the models aren't stretched thin or fat
        int count = Mathf.Max(1, Mathf.RoundToInt(length / Mathf.Max(1f, t.size.y)));
        float seg = length / count;
        var holder = new GameObject(wall.name + " (models)");
        holder.transform.SetParent(wall.transform.parent, true);
        for (int i = 0; i < count; i++)
        {
            Vector3 centre = alongX ? new Vector3(t.min.x + seg * (i + 0.5f), t.center.y, t.center.z)
                                    : new Vector3(t.center.x, t.center.y, t.min.z + seg * (i + 0.5f));
            Vector3 size = alongX ? new Vector3(seg, t.size.y, t.size.z) : new Vector3(t.size.x, t.size.y, seg);
            var piece = FitModelToBox(modelPath, new Bounds(centre, size), true, "Wall piece");
            if (piece) piece.transform.SetParent(holder.transform, true);
        }
        box.enabled = false;
    }

    // A tiled texture material (for walls and floors that are still plain blocks)
    static Material TexMat(string name, string texPath, Vector2 tiling, Color tint)
    {
        var m = LMat(name, tint);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject EnemyAtGO(string prefabPath, Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab) { Debug.LogWarning("[Morro] Missing " + prefabPath); return null; }
        var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        e.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180, 0));
        return e;
    }

    static Health EnemyAt(string prefabPath, Vector3 pos)
    {
        var e = EnemyAtGO(prefabPath, pos);
        return e ? e.GetComponentInChildren<Health>() : null;
    }

    // Trees: a trunk capsule (you can walk under the leaves). Rocks: their real shape.
    static void AddPropCollider(GameObject prop, bool isRock)
    {
        if (!prop) return;
        if (isRock) { AddMeshColliders(prop); return; }
        var b = RenderBounds(prop);
        var c = prop.AddComponent<CapsuleCollider>();
        float s = prop.transform.lossyScale.y;
        c.radius = 0.45f / Mathf.Max(0.001f, prop.transform.lossyScale.x);
        c.height = b.size.y / Mathf.Max(0.001f, s);
        c.center = prop.transform.InverseTransformPoint(new Vector3(prop.transform.position.x, b.center.y, prop.transform.position.z));
    }

    static GameObject RopeBetween(Vector3 a, Vector3 b, Material m)
    {
        var r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(r.GetComponent<Collider>());
        r.transform.position = (a + b) / 2f;
        r.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
        r.transform.localScale = new Vector3(0.15f, Vector3.Distance(a, b) / 2f, 0.15f);    // a cylinder is 2 units tall
        r.GetComponent<Renderer>().sharedMaterial = m;
        return r;
    }

    // Is the axe's wide part (the head) in the top third of the model? Compares mesh width near the top and bottom.
    static bool HeadIsAtTop(GameObject axe)
    {
        var b = RenderBounds(axe);
        float top = 0f, bottom = 0f;
        foreach (var mf in axe.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                float k = (w.y - b.min.y) / Mathf.Max(0.001f, b.size.y);
                float width = Mathf.Abs(w.x - b.center.x) + Mathf.Abs(w.z - b.center.z);
                if (k > 0.66f) top = Mathf.Max(top, width);
                else if (k < 0.33f) bottom = Mathf.Max(bottom, width);
            }
        }
        return top > bottom;
    }

    // ---------- bosses (saved as prefabs so their summons and toon materials are set up once) ----------

    const string SpiderQueenPrefab = "Assets/Prefabs/SpiderQueen.prefab";
    const string WaspBossPrefab = "Assets/Prefabs/GiantWasp.prefab";

    static EnemyStats StatsAsset(string name, string copyFrom, System.Action<EnemyStats> set)
    {
        string path = $"Assets/Enemies/Enemy Stats/{name}.asset";
        var st = AssetDatabase.LoadAssetAtPath<EnemyStats>(path);
        if (!st)
        {
            var src = AssetDatabase.LoadAssetAtPath<EnemyStats>(copyFrom);
            st = src ? Object.Instantiate(src) : ScriptableObject.CreateInstance<EnemyStats>();
            AssetDatabase.CreateAsset(st, path);
        }
        set(st);
        EditorUtility.SetDirty(st);
        return st;
    }

    // Spider Queen: the normal spider at 3.5x size, slower, much more health, dark purple, calls spiders every 10 s.
    static Health AddSpiderQueen(Vector3 pos)
    {
        var stats = StatsAsset("SpiderQueen", "Assets/Enemies/Enemy Stats/Spider.asset", st =>
        {
            st.maxHealth = 120; st.damage = 3; st.moveSpeed = 6f; st.detectRange = 40f; st.attackRange = 7f;
            st.attackCooldown = 1.4f; st.knockback = 4f; st.returnToSpawn = false; st.idleToPatrolDelay = 0f;
        });
        var spider = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Spider.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(spider);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        go.name = "Spider Queen";
        go.transform.localScale = Vector3.one * 3.5f;
        go.GetComponentInChildren<EnemyBrain>().stats = stats;
        foreach (var hb in go.GetComponentsInChildren<HealthBar>(true)) hb.gameObject.SetActive(false);   // the boss bar replaces the small one
        var purple = new Color(0.32f, 0.12f, 0.38f);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            if (!(r is ParticleSystemRenderer) && !r.GetComponentInParent<Canvas>())
                r.sharedMaterials = r.sharedMaterials.Select(src => Tinted(src, c => Grey(c).r > 0.75f ? new Color(0.9f, 0.1f, 0.1f) : Color.Lerp(c, purple, 0.7f), "Queen")).ToArray();
        var kb = go.GetComponentInChildren<Knockback>(); if (kb) kb.resistance = 6f;
        var host = go.GetComponentInChildren<Health>().gameObject;      // boss parts go next to her Health and brain
        var bar = host.AddComponent<BossHealthBar>(); bar.bossName = "Spider Queen"; bar.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        var brood = host.AddComponent<BossBrood>();                     // waves of 3 spiders; each death stuns her, a cleared wave costs her 30%
        brood.minion = spider;
        var sleep = host.AddComponent<BossSleep>();                     // still until a frog enters the den
        sleep.keepOffUntilAwake = new Behaviour[] { host.GetComponent<EnemyBrain>(), brood };
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, SpiderQueenPrefab, InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 90, 0));
        return host.GetComponent<Health>();     // (no toon: the cave keeps its original look)
    }

    // Giant Wasp: a hovering wasp model with 150 health, a sting, and a telegraphed leap (LeapAttack).
    static Health AddWaspBoss(Vector3 pos)
    {
        var stats = StatsAsset("GiantWasp", "Assets/Enemies/Enemy Stats/Rat.asset", st =>
        {
            st.maxHealth = 150; st.damage = 2; st.moveSpeed = 5.5f; st.detectRange = 45f; st.attackRange = 4.5f;
            st.attackCooldown = 2f; st.knockback = 4f; st.attackWindup = 0.4f; st.attackDuration = 0.9f;
            st.hissDuration = 0f; st.returnToSpawn = false; st.idleToPatrolDelay = 0f;
        });
        var go = new GameObject("Giant Wasp");
        var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 2.2f, 0); col.height = 4f; col.radius = 1.6f;
        var agent = go.AddComponent<NavMeshAgent>(); agent.radius = 1.4f; agent.height = 4f; agent.angularSpeed = 360f;
        var health = go.AddComponent<Health>(); health.maxHealth = stats.maxHealth; health.invulnerableTime = 0.15f;
        go.AddComponent<Knockback>().resistance = 6f;
        var death = go.AddComponent<EnemyDeath>();
        death.shrinkOnDeath = true;
        death.dropPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeartPrefab);
        var brain = go.AddComponent<EnemyBrain>(); brain.stats = stats;
        var model = new GameObject("Model").transform;
        model.SetParent(go.transform, false);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Enemies/FBX/Wasp.fbx");
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(model, false);
            FitHeight(m, 3.5f);
        }
        model.localPosition = new Vector3(0, 1.2f, 0);                    // hovering
        model.gameObject.AddComponent<HoverBob>();
        var leap = go.AddComponent<LeapAttack>(); leap.model = model;
        leap.cooldown = 10f; leap.damage = 4; leap.windup = 1.4f;          // easier after playtest: the altars are the real way to win
        var bar = go.AddComponent<BossHealthBar>(); bar.bossName = "Giant Wasp"; bar.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        var sleep = go.AddComponent<BossSleep>();                          // still until a frog walks through the summit gate
        sleep.keepOffUntilAwake = new Behaviour[] { brain, leap };
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, WaspBossPrefab, InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180, 0));
        ToonPrefab(WaspBossPrefab);
        return health;
    }

    static void ToonPrefab(string path)
    {
        var toon = ToonShaderOrNull();
        if (!toon || !File.Exists(path)) return;
        using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            ToonRenderers(scope.prefabContentsRoot.GetComponentsInChildren<Renderer>(true), toon);
    }

    static Material LMat(string name, Color color)
    {
        Directory.CreateDirectory(LevelMats);
        string path = $"{LevelMats}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GlowMat(string name, Color color, float glow)
    {
        var m = LMat(name, color);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * glow);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Find(Scene s, string name) => s.GetRootGameObjects().FirstOrDefault(g => g.name == name);
    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    static void SetBox(Transform t, Vector3 pos, Vector3 size) { t.position = pos; t.localScale = size; }

    static void Backup(string path)
    {
        Directory.CreateDirectory(BackupDir);
        string dest = $"{BackupDir}/{Path.GetFileNameWithoutExtension(path)} {System.DateTime.Now:yyyy-MM-dd HHmm}.unity";
        AssetDatabase.CopyAsset(path, dest);
    }

    static bool ConfirmNew(string path)
    {
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Morro", path + " exists. Rebuild it from scratch? (A backup copy is saved first.)", "Rebuild", "Cancel"))
            return false;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        if (File.Exists(path)) Backup(path);
        return true;
    }

    // New empty scene with the player setup from DemoLevel and the pause menu
    static Scene NewLevelScene(out SplitScreenJoin join, string sky)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyDir + sky);
        if (skyMat) RenderSettings.skybox = skyMat;
        if (!CopyPlayerRig(scene, out join)) return default;
        AddPauseMenu(scene);
        return scene;
    }

    static void AddPauseMenu(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenu);
        if (prefab) PrefabUtility.InstantiatePrefab(prefab, scene);
        else Debug.LogWarning("[Morro] PauseMenu prefab not found");
    }

    static void Save(Scene scene, string path, string message)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Morro", message, "OK");
    }

    static void SaveNew(Scene scene, string path, int buildIndex, string message)
    {
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path, buildIndex);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Morro", message + "\n\nRun Morro > Levels > 1 Set Build Order once all levels exist.", "OK");
    }

    static NavMeshSurface AddSurface(GameObject root)
    {
        var s = root.AddComponent<NavMeshSurface>();
        s.collectObjects = CollectObjects.Children;
        s.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        return s;
    }

    static void RebakeNavMesh(NavMeshSurface surface, string assetPath)
    {
        if (!surface) { Debug.LogWarning("[Morro] No NavMeshSurface to bake"); return; }
        surface.BuildNavMesh();
        Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
        EditorUtility.SetDirty(surface);
    }

    static void PlaceLobbyCamera(SplitScreenJoin join, Vector3 pos, Vector3 lookAt)
    {
        if (!join.lobbyCamera) return;
        join.lobbyCamera.transform.position = pos;
        join.lobbyCamera.transform.LookAt(lookAt);
    }

    static void FloorPiece(GameObject parent, float z0, float z1, float half, Material m) =>
        Box($"Floor z{z0:0}-{z1:0}", parent, new Vector3(0, -0.5f, (z0 + z1) / 2f), new Vector3(half * 2 + 2, 1, z1 - z0), m);

    // A wall across the level at z, with openings: (centre x, width) pairs
    static void WallWithGaps(GameObject parent, float z, float half, float height, Material m, (float x, float w)[] gaps, float thickness = 1f)
    {
        float x = -half;
        foreach (var g in gaps.OrderBy(g => g.x))
        {
            float end = g.x - g.w / 2f;
            if (end > x) Box($"Wall z{z:0}", parent, new Vector3((x + end) / 2f, height / 2f, z), new Vector3(end - x, height, thickness), m);
            x = g.x + g.w / 2f;
        }
        if (half > x) Box($"Wall z{z:0}", parent, new Vector3((x + half) / 2f, height / 2f, z), new Vector3(half - x, height, thickness), m);
    }

    static Gate AddGate(string name, GameObject parent, Vector3 pos, Vector3 size, Material m)
    {
        var g = Box(name, parent, pos, size, m);
        var gate = g.AddComponent<Gate>();
        gate.openOffset = new Vector3(0, -size.y - 0.2f, 0);
        gate.speed = 6f;
        return gate;
    }

    static void AddPlate(Vector3 pos, Material m, Gate gate)
    {
        var root = new GameObject("PressurePlate");
        root.transform.position = pos;
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 0.5f, 0); col.size = new Vector3(3, 1, 3);
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Plate";
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0, 0.06f, 0);
        visual.transform.localScale = new Vector3(2.6f, 0.12f, 2.6f);
        visual.GetComponent<Renderer>().sharedMaterial = m;
        var plate = root.AddComponent<PressurePlate>();
        plate.gates = new[] { gate };
        plate.plateVisual = visual.transform;
    }

    static void AddLever(Vector3 pos, Gate gate)
    {
        var root = new GameObject("Lever");
        root.transform.position = pos;
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0, 1f, 0); col.size = new Vector3(3f, 2f, 3f);
        var handle = LeverModel(root);
        var lever = root.AddComponent<Lever>();
        lever.gates = new[] { gate };
        lever.handle = handle;
    }

    // Dungeon-pack lever on a base. Returns an empty PIVOT that holds the handle: Lever/BossLever rotate the pivot,
    // because the model itself carries an import rotation (Blender export) that must not be overwritten.
    static Transform LeverModel(GameObject root)
    {
        var pivot = new GameObject("Handle Pivot").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0, 0.35f, 0);

        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LeverBase);
        var handlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LeverPrefab);
        if (basePrefab && handlePrefab)
        {
            var b = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            b.transform.SetParent(root.transform, false);
            FitHeight(b, 0.4f);
            CenterXZ(b, root.transform.position);
            var h = (GameObject)PrefabUtility.InstantiatePrefab(handlePrefab);
            h.transform.SetParent(pivot, false);
            FitHeight(h, 1.1f);
            CenterXZ(h, pivot.position);
            foreach (var c in b.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var c in h.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }
        else
        {
            var stick = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(stick.GetComponent<Collider>());
            stick.transform.SetParent(pivot, false);
            stick.transform.localPosition = new Vector3(0, 0.6f, 0);
            stick.transform.localScale = new Vector3(0.15f, 1.2f, 0.15f);
        }
        return pivot;
    }

    static void CenterXZ(GameObject go, Vector3 point)
    {
        var c = RenderBounds(go).center;
        go.transform.position += new Vector3(point.x - c.x, 0, point.z - c.z);
    }

    static void AddMeshColliders(GameObject go)
    {
        if (!go) return;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
    }

    static void AddCheckpointAt(string name, Vector3 pos, float halfWidth)
    {
        var cp = new GameObject(name);
        cp.transform.position = pos;
        var bc = cp.AddComponent<BoxCollider>(); bc.isTrigger = true;
        bc.center = new Vector3(0, 1.5f, 0); bc.size = new Vector3(halfWidth * 2f, 3, 2f);
        cp.AddComponent<Checkpoint>();
        var flagModel = AssetDatabase.LoadAssetAtPath<GameObject>(CheckFlag);
        if (flagModel)
        {
            var f = (GameObject)PrefabUtility.InstantiatePrefab(flagModel);
            f.transform.SetParent(cp.transform, false);
            f.transform.localPosition = new Vector3(halfWidth - 1f, 0, 0);
            FitHeight(f, 2.5f);
        }
    }

    static void AddKillZone(Vector3 pos, Vector3 size)
    {
        var kill = new GameObject("KillZone (safety net)");
        kill.transform.position = pos;
        var kc = kill.AddComponent<BoxCollider>(); kc.isTrigger = true; kc.size = size;
        kill.AddComponent<KillZone>();
    }

    static void AddHeart(Vector3 pos)
    {
        var heart = AssetDatabase.LoadAssetAtPath<GameObject>(HeartPrefab);
        if (!heart) return;
        var h = (GameObject)PrefabUtility.InstantiatePrefab(heart);
        h.transform.position = pos;
    }

    // A wall slab that frogs can walk along: WallWalkSurface + orange spots saved in the scene
    static void AddWallWalk(GameObject wall)
    {
        var surface = wall.AddComponent<WallWalkSurface>();
        surface.BuildSpots(GlowMat("WallWalkSpot", surface.spotColor, 3f));
        surface.spots.transform.SetParent(null, true);     // outside the level root, so the NavMesh bake ignores them
        EditorUtility.SetDirty(surface);
    }

    static void AddSpikeTrap(GameObject parent, Vector3 pos, float phase)
    {
        var root = new GameObject("SpikeTrap");
        root.transform.SetParent(parent.transform);
        root.transform.position = pos;
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 0.75f, 0); col.size = new Vector3(3f, 1.5f, 3f);

        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);   // dark frame so players spot the tile
        plate.name = "Frame";
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetParent(root.transform, false);
        plate.transform.localPosition = new Vector3(0, 0.03f, 0);
        plate.transform.localScale = new Vector3(3.2f, 0.06f, 3.2f);
        plate.GetComponent<Renderer>().sharedMaterial = LMat("SpikeFrame", new Color32(45, 40, 40, 255));

        var spikesRoot = new GameObject("Spikes").transform;
        spikesRoot.SetParent(root.transform, false);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SpikesModel);
        if (asset)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            s.transform.SetParent(spikesRoot, false);
            foreach (var c in s.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var b = RenderBounds(s);
            float wide = Mathf.Max(b.size.x, b.size.z);
            if (wide > 0.001f) s.transform.localScale *= 2.8f / wide;
            b = RenderBounds(s);
            s.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }
        var trap = root.AddComponent<SpikeTrap>();
        trap.spikes = spikesRoot;
        trap.phase = phase;
        trap.hiddenDepth = 1.2f;
    }

    static void AddTorch(Vector3 pos)
    {
        var root = new GameObject("Torch");
        root.transform.position = pos;
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 0.6f, 0); col.radius = 0.9f;
        float top = 1.2f;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(TorchModel);
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(root.transform, false);
            FitHeight(m, 1.2f);
            top = RenderBounds(m).max.y - pos.y;
        }
        var torch = root.AddComponent<TorchItem>();
        torch.flame = Flame(root.transform, top, 0.4f, 22f, 6f).transform;     // big warm circle of light (testers couldn't see)
        torch.flameLight = torch.flame.GetComponentInChildren<Light>();
    }

    // A stone altar (Dungeon pack pillar) that a torch sets on fire: used for the Giant Wasp puzzle
    static Ignitable AddAltar(GameObject parent, Vector3 pos, string name)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent.transform);
        root.transform.position = pos;
        float top = 1.6f;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Pillar);
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(root.transform, false);
            FitHeight(m, 1.6f);
            CenterXZ(m, pos);
            AddMeshColliders(m);
        }
        else Box("Altar Block", root, pos + Vector3.up * 0.8f, new Vector3(1.4f, 1.6f, 1.4f), LMat("MountainStone", new Color32(120, 118, 112, 255)));
        var lit = Flame(root.transform, top + 0.3f, 0.7f, 18f, 5f);
        var ign = root.AddComponent<Ignitable>();
        ign.litVisual = lit;
        ign.igniteRadius = 3f;
        var hint = new GameObject("Unlit glow").AddComponent<Light>();
        hint.transform.SetParent(root.transform, false);
        hint.transform.localPosition = new Vector3(0, top + 0.5f, 0);
        hint.type = LightType.Point; hint.range = 6f; hint.intensity = 1.5f; hint.color = new Color32(255, 110, 80, 255);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(ign.onLit, hint.gameObject.SetActive, false);
        return ign;
    }

    static Ignitable AddLantern(GameObject parent, Vector3 pos, string name)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent.transform);
        root.transform.position = pos;
        var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post.name = "Post";
        post.transform.SetParent(root.transform, false);
        post.transform.localPosition = new Vector3(0, 1.1f, 0);
        post.transform.localScale = new Vector3(0.25f, 2.2f, 0.25f);
        post.GetComponent<Renderer>().sharedMaterial = LMat("MountainWood", new Color32(110, 78, 50, 255));
        float top = 2.4f;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(LanternModel);
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(root.transform, false);
            FitHeight(m, 0.8f);
            m.transform.position += Vector3.up * 2.2f;
            top = 2.6f;
        }
        var lit = Flame(root.transform, top, 0.3f, 22f, 5f);
        var ign = root.AddComponent<Ignitable>();
        ign.litVisual = lit;
        ign.igniteRadius = 3f;
        // A faint cold glow so an unlit lantern can still be found in the fog
        var hint = new GameObject("Unlit glow").AddComponent<Light>();
        hint.transform.SetParent(root.transform, false);
        hint.transform.localPosition = new Vector3(0, top, 0);
        hint.type = LightType.Point; hint.range = 5f; hint.intensity = 1f; hint.color = new Color32(120, 160, 255, 255);
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(ign.onLit, hint.gameObject.SetActive, false);
        return ign;
    }

    // Glowing ball + point light; returns the object (both are its children)
    static GameObject Flame(Transform parent, float height, float size, float range, float intensity)
    {
        var flame = new GameObject("Flame");
        flame.transform.SetParent(parent, false);
        flame.transform.localPosition = new Vector3(0, height, 0);
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Fire";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.SetParent(flame.transform, false);
        ball.transform.localScale = new Vector3(size, size * 1.5f, size);
        ball.GetComponent<Renderer>().sharedMaterial = GlowMat("Fire", new Color32(255, 150, 40, 255), 3f);
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(flame.transform, false);
        light.transform.localPosition = Vector3.up * 0.3f;
        light.type = LightType.Point;
        light.color = new Color32(255, 170, 90, 255);
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        return flame;
    }

    static void AddNpc(Vector3 pos, float yaw, string[] lines, string npcName = "Abuelo Coqui")
    {
        var root = new GameObject(npcName + " (NPC)");
        root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.6f;

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(NpcModel) ?? AssetDatabase.LoadAssetAtPath<GameObject>(FrogModel);
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(root.transform, false);
            FitHeight(m, 1.5f);
            // Older look: each of the model's own colours faded a little toward grey (copies; originals untouched).
            // (The model has no texture: its colours ARE its materials, so they must be kept, not replaced.)
            foreach (var r in m.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(src => Tinted(src, c => Color.Lerp(c, Grey(c), 0.35f) * 0.95f, "Elder")).ToArray();
        }
        // Walking stick
        var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stick.name = "Walking Stick";
        Object.DestroyImmediate(stick.GetComponent<Collider>());
        stick.transform.SetParent(root.transform, false);
        stick.transform.localPosition = new Vector3(0.55f, 0.8f, 0.3f);
        stick.transform.localRotation = Quaternion.Euler(8f, 0, -6f);
        stick.transform.localScale = new Vector3(0.07f, 0.8f, 0.07f);
        stick.GetComponent<Renderer>().sharedMaterial = LMat("ForestWood", new Color32(120, 84, 52, 255));

        var npc = root.AddComponent<NpcDialogue>();
        npc.lines = lines;
        npc.npcName = npcName;
        npc.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        npc.promptHeight = 2.3f;
    }

    static SnakeBoss AddBoss(Vector3 pos)
    {
        var root = new GameObject("Giant Snake (Boss)");
        root.transform.position = pos;
        var col = root.AddComponent<CapsuleCollider>();     // so frogs can't walk through it
        col.center = new Vector3(0, 2.5f, 0); col.height = 5f; col.radius = 3.5f;

        var modelRoot = new GameObject("Model");
        modelRoot.transform.SetParent(root.transform, false);
        float height = 6f;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BossModel) ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Enemies/FBX/Snake.fbx");
        Animator anim = null;
        if (asset)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            m.transform.SetParent(modelRoot.transform, false);
            FitHeight(m, height);
            // Red and black: the main (first) colour red, other colours black, very light ones (eyes, fangs) kept
            foreach (var r in m.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select((src, i) => Tinted(src,
                    c => Grey(c).r > 0.75f ? c : i == 0 ? new Color(0.75f, 0.08f, 0.06f) : new Color(0.08f, 0.07f, 0.07f), "Boss")).ToArray();
            anim = m.GetComponentInChildren<Animator>();
            if (!anim) anim = m.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SnakeCtrl);
            anim.applyRootMotion = false;
        }
        var boss = root.AddComponent<SnakeBoss>();
        boss.model = modelRoot.transform;
        boss.animator = anim;
        boss.headHeight = height * 0.75f;
        boss.hissSound = AssetDatabase.LoadAssetAtPath<AudioClip>(HissClip);
        return boss;
    }

    // Dungeon-pack wooden crates stacked `count` high, each `size` metres, with solid colliders (climbing steps)
    static void AddCrateStack(GameObject parent, Vector3 basePos, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 centre = basePos + Vector3.up * (size * (i + 0.5f));
            var c = FitModelToBox(Crate, new Bounds(centre, Vector3.one * size), false, "Crate");
            if (!c) { Box("Crate", parent, centre, Vector3.one * size, LMat("CastleWood", new Color32(100, 70, 45, 255))); continue; }
            c.transform.SetParent(parent.transform, true);
            var box = c.AddComponent<BoxCollider>();          // on the unrotated holder: an exact cube
            box.center = Vector3.zero;
            box.size = Vector3.one * size;
            // the holder is scaled, so give the collider the size in the holder's own units
            var ls = c.transform.lossyScale;
            box.size = new Vector3(size / ls.x, size / ls.y, size / ls.z);
        }
    }

    static void AddBossLever(Vector3 pos, AxeDrop axeDrop, int index, Material wood)
    {
        var root = new GameObject($"Boss Lever {index + 1}");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.LookRotation(new Vector3(-pos.x, 0, -pos.z).normalized);   // face the middle
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;                         // a reach zone, not a wall: Interact works anywhere near it
        col.center = new Vector3(0, 1f, 0); col.size = new Vector3(3f, 2f, 3f);
        var lever = root.AddComponent<BossLever>();
        lever.axeDrop = axeDrop;
        lever.ropeIndex = index;
        lever.handle = LeverModel(root);
        var light = new GameObject("Signal").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0, 2.5f, 0);
        light.type = LightType.Point; light.range = 6f; light.intensity = 3f; light.color = new Color(1f, 0.25f, 0.2f);
        lever.signal = light;
    }

    // A re-coloured copy of a material, saved next to the level materials (originals untouched).
    // recolor gets the material's own colour and returns the new one.
    static Material Tinted(Material src, System.Func<Color, Color> recolor, string tag)
    {
        if (!src) return src;
        string path = $"{LevelMats}/{src.name} ({tag}).mat";
        Directory.CreateDirectory(LevelMats);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : m.HasProperty("_Color") ? "_Color" : null;
        if (prop != null)
        {
            Color c = recolor(src.GetColor(prop));
            c.a = 1f;
            m.SetColor(prop, c);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Color Grey(Color c) { float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; return new Color(g, g, g, c.a); }

    // The "Click any key or button to join" text: copied from DemoLevel's LobbyCamera if this level's lobby camera has none
    static void EnsureJoinPrompt(Scene scene, SplitScreenJoin join)
    {
        if (!join) return;
        if (!join.lobbyCamera)
        {
            var cam = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            if (!cam) { Debug.LogWarning("[Morro] No lobby camera in " + scene.name); return; }
            join.lobbyCamera = cam.gameObject;
        }
        if (join.lobbyCamera.GetComponentInChildren<TMP_Text>(true)) return;   // already has it

        var src = EditorSceneManager.OpenScene(DemoLevel, OpenSceneMode.Additive);
        var canvas = src.GetRootGameObjects().Where(g => g.name == "LobbyCamera").Select(g => g.transform.Find("Canvas")).FirstOrDefault(t => t);
        SceneManager.SetActiveScene(scene);
        if (canvas)
        {
            var copy = Object.Instantiate(canvas.gameObject);
            copy.name = "Canvas";
            SceneManager.MoveGameObjectToScene(copy, scene);
            copy.transform.SetParent(join.lobbyCamera.transform, false);
            var c = copy.GetComponent<Canvas>();
            if (c && c.renderMode != RenderMode.ScreenSpaceOverlay) c.worldCamera = join.lobbyCamera.GetComponent<Camera>();
        }
        else Debug.LogWarning("[Morro] DemoLevel's LobbyCamera/Canvas not found; no join text copied.");
        EditorSceneManager.CloseScene(src, true);
        EditorUtility.SetDirty(join);
    }

    // Puts back the copy of a scene saved before its FIRST build (oldest file in Scenes/Backups for that scene)
    static bool RestoreOriginal(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        var oldest = Directory.Exists(BackupDir)
            ? Directory.GetFiles(BackupDir, name + " *.unity").OrderBy(f => f).FirstOrDefault() : null;
        if (oldest == null) { EditorUtility.DisplayDialog("Morro", "No backup of " + name + " found in " + BackupDir, "OK"); return false; }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // close the scene before replacing its file
        Backup(path);                                                                   // keep the current one too, just in case
        File.Copy(oldest, path, true);
        AssetDatabase.ImportAsset(path);
        return true;
    }

    // Floor spots reachable on foot from `from` (NavMesh paths)
    static IEnumerable<int> Reachable(Vector3 from, List<Vector3> spots)
    {
        if (!NavMesh.SamplePosition(from, out NavMeshHit start, 8f, NavMesh.AllAreas)) yield break;
        var path = new NavMeshPath();
        int step = Mathf.Max(1, spots.Count / 1500);         // check at most ~1500 spots, it's plenty
        for (int i = 0; i < spots.Count; i += step)
            if (NavMesh.CalculatePath(start.position, spots[i], NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                yield return i;
    }

    static GameObject SpawnFixed(GameObject parent, string path, Vector3 pos, float height)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) { Debug.LogWarning("[Morro] Missing " + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(parent.transform);
        FitHeight(go, height);
        go.transform.position = new Vector3(pos.x, go.transform.position.y + pos.y, pos.z);
        return go;
    }

    // Turn a model so its longest side points up (models are exported lying down, standing up, ...)
    static void StandUpLongest(GameObject go)
    {
        var s = RenderBounds(go).size;
        if (s.x > s.y && s.x >= s.z) go.transform.rotation = Quaternion.Euler(0, 0, 90) * go.transform.rotation;
        else if (s.z > s.y && s.z > s.x) go.transform.rotation = Quaternion.Euler(90, 0, 0) * go.transform.rotation;
    }

    static void SetDaylight(Scene scene, Color sunColor, float intensity, Color fogColor, float fogDensity)
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional))
        { l.color = sunColor; l.intensity = intensity; l.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(40, -30, 0); }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = fogColor;
    }
}
