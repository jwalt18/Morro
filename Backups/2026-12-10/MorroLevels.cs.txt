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
    static readonly string[] ForestLines =
    {
        "Ah, young ones. Come, sit a moment. I am Abuelo Coqui, keeper of this forest's stories.",
        "Five summers ago the humans walked these trails. They left their things behind: levers, gates, stone plates. We frogs have learned to use them.",
        "Two years ago an evil snake was driven out of the Elfin Mountain. Many coquis were lost before it fled.",
        "Since then a guardian in the castle beyond the mountain has blessed us with peace. Or so we are told.",
        "But you saw it too, didn't you? The guardian doing something... odd. I fear our peace is a story with a missing page.",
        "The hedge between us splits the path in two. You each walk your own side, but you cannot finish alone.",
        "The stone plate on one side opens the gate on the OTHER side. Stand on it so your friend can pass, then they pull the lever to open yours.",
        "The water is too wide to jump. But where a wall wears bright orange spots, a coqui's feet can hold. Jump beside it and walk along it. Jump again to let go.",
        "Meet at the flags at the forest's edge. The cave comes next.",
    };
    static readonly string[] CaveLines =
    {
        "Careful now. This cave was a human tunnel once. Now it belongs to the spiders.",
        "The passages twist like an old vine. Remember your turns.",
        "Watch the floor. The spikes rise and fall on a rhythm. Wait for them to drop, then hop across.",
        "Some doors only open from the other side. If one of you is stuck, the other may hold the key.",
        "Find the flag at the far end of the maze. The Elfin Mountain waits beyond.",
    };
    static readonly string[] MountainLines =
    {
        "The Elfin Mountain. I was born on these slopes, long before the fog.",
        "This fog rolled in when the guardian came. Without light, you will walk in circles until morning.",
        "Take a torch. Hold its flame close to a lantern and it will catch.",
        "But a frog holding a torch cannot fight. Drop it with Interact when you must, and guard each other.",
        "Light every lantern on the trail and the old gate at the summit will open.",
        "And listen. That hissing in the fog... I have heard it before. Two years ago.",
    };
    static readonly string[] CastleLines =
    {
        "So it is true. The guardian is the snake we drove from the mountain. It never left. It only changed its name.",
        "Your fists will not hurt it. Its scales are too thick.",
        "But look up. The humans hung a great axe over this hall, held by three ropes.",
        "Each lever cuts one rope. Pull all three and let the axe fall.",
        "Stay out of its reach. When it rears back and hisses, it is about to strike. Dodge the venom it spits from afar.",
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
        Save(scene, TutorialPath, "Added the wall-walk section to the combat tutorial (gap at z 186-202, finish moved to z 228).");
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
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // nothing open while the file is replaced
        File.Copy(DemoLevel, Level1Path, true);                                        // keeps Level1's .meta, so its ID stays the same
        AssetDatabase.ImportAsset(Level1Path);
        var scene = EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
        var join = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<SplitScreenJoin>(true)).FirstOrDefault(j => j);

        var grass = LMat("ForestGrass", new Color32(118, 166, 92, 255));
        var hedge = LMat("Hedge", new Color32(58, 102, 52, 255));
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
        Save(scene, Level1Path, "Built Level 1 from DemoLevel (forest look, wall-walk hedges over both rivers, 2 NPCs).");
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
    [MenuItem("Morro/Levels/4  Level 2 Cave (double size, flag, traps, NPC)")]
    public static void FixCave()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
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

        // Finish: the flag at the walkable spot closest to where the old finish strip was (the west edge)
        Vector3 flagPos = oldFinishPos;
        if (walkable.Count > 0)
        {
            var best = walkable.OrderBy(p => Mathf.Abs(p.x - oldFinishPos.x)).First();
            flagPos = new Vector3(best.x, floorY, best.z);
            if (NavMesh.FindClosestEdge(best, out NavMeshHit e, NavMesh.AllAreas) && e.distance < 2f)
                flagPos += (best - e.position).normalized * (2f - e.distance);      // off the wall a little
        }
        else Debug.LogWarning("[Morro] Couldn't work out which spots are reachable; flag placed where the old finish was.");
        AddFinish(flagPos);
        spots = walkable.Count > 0 ? walkable : spots;     // traps only where players can actually go

        // Spike traps: in corridor middles (2+ m from any wall), away from spawns, the flag and each other
        var avoid = new List<Vector3> { flagPos };
        if (join) avoid.AddRange(join.spawnPoints.Where(t => t).Select(t => t.position));
        var traps = new GameObject("SpikeTraps");
        var rng = new System.Random(5);
        int placed = 0;
        foreach (var p in spots.OrderBy(_ => rng.Next()))
        {
            if (placed >= 10) break;
            if (!NavMesh.FindClosestEdge(p, out NavMeshHit edgeHit, NavMesh.AllAreas) || edgeHit.distance < 2f) continue;
            if (avoid.Any(a => Flat(a - p) < 14f)) continue;
            AddSpikeTrap(traps, new Vector3(p.x, floorY, p.z), placed * 0.7f);
            avoid.Add(p);
            placed++;
        }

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

        Save(scene, Level2Path, $"Level 2: maze doubled, flag at {flagPos:F0} (reachable from {(both.Count > 0 ? "both spawns" : "one spawn only")}), " +
                                $"{placed} spike traps, {barred} bar pieces made solid, NPCs added.\n\nWalk it once to check the flag and traps.");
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

        const float half = 34f, cliffH = 22f, zMin = -10f, zMax = 144f;
        var rock  = LMat("MountainRock", new Color32(92, 96, 100, 255));
        var soil  = LMat("MountainGround", new Color32(78, 92, 70, 255));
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

        // Enemies
        AddEnemy("Assets/Prefabs/Spider.prefab", new Vector3(-20, 0, 40));
        AddEnemy("Assets/Prefabs/Spider.prefab", new Vector3(-10, 0, 48));
        AddEnemy("Assets/Prefabs/Rat.prefab", new Vector3(-8, 0, 76));
        AddEnemy("Assets/Prefabs/Snake.prefab", new Vector3(14, 0, 64));
        AddEnemy("Assets/Prefabs/Spider.prefab", new Vector3(-18, 0, 114));
        AddEnemy("Assets/Prefabs/Rat.prefab", new Vector3(18, 0, 112));
        AddEnemy("Assets/Prefabs/Snake.prefab", new Vector3(0, 0, 120));

        // Checkpoints, hearts, finish, safety net
        AddCheckpointAt("Checkpoint1", new Vector3(24, 0, 30f), 5f);
        AddCheckpointAt("Checkpoint2", new Vector3(-24, 0, 60f), 5f);
        AddCheckpointAt("Checkpoint3", new Vector3(24, 0, 88f), 5f);
        AddHeart(new Vector3(-30, 0.8f, 40)); AddHeart(new Vector3(26, 4.8f, 70)); AddHeart(new Vector3(0, 0.8f, 108));
        AddFinish(new Vector3(0, 0, 136f));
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
                if (z > 88 && z < 104 && s < 0) continue;   // keep the wall-walk cliff clear
                Spawn(props, Pick(rng, rng.Next(3) == 0 ? rocks : pines), new Vector3(s * Rand(rng, half - 4f, half - 1.5f), 0, z), Rand(rng, 4f, 11f), rng);
            }

        // Fog: you see about 12-15 m; the torches and lit lanterns are the light
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional))
        { l.intensity = 0.15f; l.color = new Color32(150, 165, 200, 255); l.transform.rotation = Quaternion.Euler(50, -30, 0); }
        var nightSky = AssetDatabase.LoadAssetAtPath<Material>(SkyDir + "Sky_Night.mat");
        if (nightSky) RenderSettings.skybox = nightSky;     // fog doesn't cover the sky, so make the sky dark too
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.075f;
        RenderSettings.fogColor = new Color32(28, 31, 38, 255);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(34, 38, 48, 255);

        Save(scene, Level3Path, "Level 3: mountain trail, fog, 2 torches, 5 lanterns and the summit gate.");
    }

    // =====================================================================
    // 6. Level 4: Castle. Entrance hall (spawn + NPC) to the south, a 56 x 56 courtyard arena.
    //    The snake sits in the middle; the axe hangs over it from a beam. Levers on the west, north and east walls.
    // =====================================================================
    [MenuItem("Morro/Levels/6  Level 4 Castle (snake boss)")]
    public static void BuildCastle()
    {
        if (!ConfirmNew(Level4Path)) return;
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
            if (banner) banner.transform.rotation = Quaternion.LookRotation(new Vector3(-b.x, 0, -b.z).normalized);
        }

        // The boss
        var boss = AddBoss(Vector3.zero);

        // Beam across the arena with the axe hanging from 3 ropes, right over the snake's head
        Box("Axe Beam", level, new Vector3(0, wallH + 1f, 0), new Vector3(half * 2 + 4, 1.2f, 1.2f), wood).transform.SetParent(props.transform, true);
        var axeDrop = new GameObject("Axe Drop").AddComponent<AxeDrop>();
        axeDrop.boss = boss;
        axeDrop.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        var axeRoot = new GameObject("Axe");
        axeRoot.transform.SetParent(axeDrop.transform);
        float axeBottom = boss.headHeight + 5f;
        axeRoot.transform.position = new Vector3(0, axeBottom, 0);   // pivot at the blade's bottom edge: AxeDrop drops this point onto the head
        var axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AxeModel);
        float axeTop = axeBottom + 7f;
        if (axeAsset)
        {
            var axe = (GameObject)PrefabUtility.InstantiatePrefab(axeAsset);
            axe.transform.SetParent(axeRoot.transform);
            StandUpLongest(axe);            // turn the model so its longest side is vertical
            FitHeight(axe, 7f);
            var b = RenderBounds(axe);
            axe.transform.position += new Vector3(-b.center.x, axeBottom - b.min.y, -b.center.z);
            axeTop = RenderBounds(axe).max.y;
        }
        axeDrop.axe = axeRoot.transform;
        var ropes = new List<GameObject>();
        float beamY = wallH + 0.4f;
        foreach (float x in new[] { -1.2f, 0f, 1.2f })
        {
            var r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            r.name = "Rope " + (ropes.Count + 1);
            Object.DestroyImmediate(r.GetComponent<Collider>());
            r.transform.SetParent(axeRoot.transform);   // ropes slip down with the axe
            float len = beamY - axeTop;
            r.transform.position = new Vector3(x, axeTop + len / 2f, 0);
            r.transform.localScale = new Vector3(0.15f, len / 2f, 0.15f);    // a cylinder is 2 units tall
            r.GetComponent<Renderer>().sharedMaterial = rope;
            ropes.Add(r);
        }
        axeDrop.ropes = ropes.ToArray();

        // Levers on three walls, numbered to match the ropes
        Vector3[] leverSpots = { new(-half + 1.5f, 0, 0), new(0, 0, half - 1.5f), new(half - 1.5f, 0, 0) };
        for (int i = 0; i < 3; i++) AddBossLever(leverSpots[i], axeDrop, i, wood);

        // Spawn in the hall, NPC by the archway, checkpoint at the arena entrance, hearts in the corners
        Place(join.spawnPoints[0], new Vector3(-2f, 1f, -half - 22f));
        Place(join.spawnPoints[1], new Vector3(2f, 1f, -half - 22f));
        PlaceLobbyCamera(join, new Vector3(0, 22, -half - 26f), new Vector3(0, 0, 0));
        AddNpc(new Vector3(4f, 0f, -half - 10f), 200f, CastleLines);
        AddCheckpointAt("Checkpoint (arena door)", new Vector3(0, 0, -half - 4f), 6f);
        AddHeart(new Vector3(-half + 4, 0.8f, -half + 4)); AddHeart(new Vector3(half - 4, 0.8f, half - 4));
        AddKillZone(new Vector3(0, -10f, -10f), new Vector3(200, 2, 200));
        EnsureJoinPrompt(scene, join);

        SetDaylight(scene, new Color32(200, 190, 220, 255), 0.9f, new Color32(80, 78, 96, 255), 0.01f);
        SaveNew(scene, Level4Path, 5, "Built Level 4 (castle boss).\n\nCheck the axe: if it hangs blade-up, rotate the model under Axe Drop/Axe by 180 on X.");
    }

    // =====================================================================
    // Building blocks
    // =====================================================================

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
        surface.BuildSpots(GlowMat("WallWalkSpot", surface.spotColor, 0.8f));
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
        torch.flame = Flame(root.transform, top, 0.35f, 10f, 3f).transform;
        torch.flameLight = torch.flame.GetComponentInChildren<Light>();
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
        var lit = Flame(root.transform, top, 0.3f, 16f, 4f);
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
