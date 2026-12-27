using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > Build Alperen Scene: builds a long tutorial course out of the team's assets.
// Every section teaches one thing, first safely, then for real:
//  1 meadow hurdles (jump)          2 stairs and gaps            3 bridge and spike strips
//  4 turtle island (stomp)          5 moving platforms           6 jump pad up a cliff
//  7 ice slalom                      8 rotating discs             9 sweeping arm
// 10 collapsing tiles               11 rolling boulders           12 maze garden with a crab
// 13 pipe climb to the exit door
public static class BuildAlperenScene
{
    private const string ScenePath = "Assets/Scenes/alperen scene.unity";
    private const string MaterialsPath = "Assets/Scenes/AlperenLevelMaterials.asset";
    private const string CharacterPath = "Assets/ProjectPrefab/Tunahan/Mario.prefab";
    private const string TurtlePath = "Assets/ProjectPrefab/Ilteris/PF_TurtlePatrol.prefab";
    private const string WallPath = "Assets/Maze/Prefabs/Wall_2M.prefab";
    private const string Ilteris = "Assets/ProjectPrefab/Ilteris/";
    private const string Nature = "Assets/ProjectPrefab/Mertcan/Low Poly Nature Pack Lite/Prefabs/";
    private const string Maze = "Assets/Maze/Prefabs/";
    private const string Tunahan = "Assets/ProjectPrefab/Tunahan/";

    private const float RoundSeconds = 360f;

    private class Mats
    {
        public Material grass, earth, wood, stone, coin, hazard, ice, mover, pad, padGlow, flag, pole, water, exit, crumble;
    }

    // state for one build
    private static int ground;
    private static Mats m;
    private static Transform platforms, hazards, movers, coins, enemies, decor, checkpoints;
    private static Rigidbody playerBody;
    private static GameObject wallPrefab;
    private static readonly Dictionary<Material, Material> urpCopies = new Dictionary<Material, Material>();

    [MenuItem("Tools/Build Alperen Scene")]
    public static void Build()
    {
        ground = LayerMask.NameToLayer("Ground");
        if (ground < 0) throw new System.InvalidOperationException("The Ground layer is missing.");
        wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WallPath);
        if (wallPrefab == null) throw new System.InvalidOperationException("Could not load " + WallPath);

        urpCopies.Clear();
        m = CreateMaterials();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.7f, 0.76f, 0.84f);

        Transform level = new GameObject("Level").transform;
        platforms = Group("Platforms", level);
        hazards = Group("Hazards", level);
        movers = Group("Moving Parts", level);
        coins = Group("Coins", level);
        enemies = Group("Enemies", level);
        checkpoints = Group("Checkpoints", level);
        decor = Group("Decoration", level);

        GameObject player = CreatePlayer(level, new Vector3(0f, 1.0f, -8f));
        CreateCamera(player.transform);
        CreateLight();

        Section01_Meadow();
        Section02_Stairs();
        Section03_SpikeBridge();
        Section04_TurtleIsland();
        Section05_MovingPlatforms();
        Section06_JumpPadCliff();
        Section07_IceSlalom();
        Section08_RotatingDiscs();
        Section09_SweepingArm();
        Section10_CollapsingTiles();
        Section11_RollingBoulders();
        Section12_MazeGarden();
        Section13_PipesAndExit();
        CreateScenery();

        // falling anywhere off the course
        KillBox("Fall Reset", new Vector3(0f, -5f, 140f), new Vector3(120f, 1f, 360f), hazards);

        GameObject managerObject = new GameObject("Level Manager");
        LevelManager manager = managerObject.AddComponent<LevelManager>();
        PressAnyKeyToStart startScreen = managerObject.AddComponent<PressAnyKeyToStart>();
        SetBool(startScreen, "showOnlyOnce", true);   // only when the game first opens
        PauseMenu pauseMenu = managerObject.AddComponent<PauseMenu>();
        BackToMainMenu backToMenu = managerObject.AddComponent<BackToMainMenu>();

        int coinCount = coins.GetComponentsInChildren<CoinPickup>(true).Length;
        CreateUserInterface(manager, startScreen, pauseMenu, backToMenu, coinCount);

        SerializedObject managerData = new SerializedObject(manager);
        managerData.FindProperty("player").objectReferenceValue = playerBody;
        managerData.FindProperty("coinsParent").objectReferenceValue = coins;
        managerData.FindProperty("enemiesParent").objectReferenceValue = enemies;
        managerData.FindProperty("roundLength").floatValue = RoundSeconds;
        managerData.ApplyModifiedPropertiesWithoutUndo();

        ValidateContents(player, manager, coins, enemies);
        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Built the Alperen tutorial course at " + ScenePath + " (" + coinCount + " coins).");
    }

    // ------------------------------------------------------------------ sections

    // 1. start meadow, z -12..12, top y 0: two hurdles that can only be jumped
    private static void Section01_Meadow()
    {
        Island("Start Meadow", new Vector3(0f, 0f, 0f), new Vector3(18f, 2f, 24f));
        Checkpoint("Start", new Vector3(-6.5f, 0f, -8f), new Vector3(0f, 0f, -8f), 0f);

        Box("Hurdle Low", new Vector3(0f, 0.3f, -2f), new Vector3(18f, 0.6f, 0.9f), m.wood, platforms, true, ground);
        Fitted(Nature + "log.prefab", new Vector3(-4.5f, 0.35f, -2f), new Vector3(8.5f, 0.7f, 1f), decor);
        Fitted(Nature + "log.prefab", new Vector3(4.5f, 0.35f, -2f), new Vector3(8.5f, 0.7f, 1f), decor);
        Box("Hurdle High", new Vector3(0f, 0.6f, 4f), new Vector3(18f, 1.2f, 1.2f), m.stone, platforms, true, ground);

        Coin(new Vector3(0f, 1.6f, -2f));
        Coin(new Vector3(-4f, 2.1f, 4f));
        Coin(new Vector3(4f, 2.1f, 4f));
        CoinLine(new Vector3(0f, 1.1f, 7f), new Vector3(0f, 1.1f, 10.5f), 3);

        Prop(Nature + "pine.prefab", new Vector3(-7.5f, 0f, -10f), 5f, 0f);
        Prop(Nature + "pine.prefab", new Vector3(7.6f, 0f, -6f), 4.5f, 40f);
        Prop(Nature + "tree01.prefab", new Vector3(-7.4f, 0f, 8f), 4.2f, 10f);
        Prop(Nature + "tent_blue.prefab", new Vector3(6.2f, 0f, -10.2f), 2f, -30f);
        Prop(Nature + "bush_berries_red.prefab", new Vector3(-7.6f, 0f, 1f), 1f, 0f);
        Prop(Nature + "bush.prefab", new Vector3(7.6f, 0f, 9f), 1.1f, 0f);
        Prop(Nature + "mushroom01_red.prefab", new Vector3(-6.5f, 0f, -4.5f), 0.6f, 0f);
        Prop(Nature + "mushroom02_brown.prefab", new Vector3(6.8f, 0f, 1.5f), 0.55f, 0f);
        Prop(Nature + "flower_yellow.prefab", new Vector3(-3f, 0f, -10.8f), 0.5f, 0f);
        Prop(Nature + "flower_pink.prefab", new Vector3(3.2f, 0f, 10.8f), 0.5f, 0f);
        Prop(Nature + "flower_orange.prefab", new Vector3(-5.2f, 0f, 10.6f), 0.5f, 0f);
        Prop(Nature + "stone.prefab", new Vector3(5f, 0f, 6.5f), 0.5f, 0f);
    }

    // 2. stairs up, then a drop over a real gap, z 13..35
    private static void Section02_Stairs()
    {
        Island("Step 1", new Vector3(0f, 0.8f, 15f), new Vector3(8f, 1.6f, 4f));
        Island("Step 2", new Vector3(-1.5f, 1.6f, 20f), new Vector3(7f, 1.8f, 3f));
        Island("Step 3", new Vector3(1.5f, 2.4f, 25f), new Vector3(7f, 2f, 3f));
        Island("Landing Stairs", new Vector3(0f, 1f, 32f), new Vector3(12f, 2f, 6f));
        Checkpoint("Stairs", new Vector3(-5.2f, 1f, 30.5f), new Vector3(0f, 1f, 31f), 12f);

        Coin(new Vector3(0f, 2.1f, 15f));
        Coin(new Vector3(-1.5f, 2.9f, 20f));
        Coin(new Vector3(1.5f, 3.7f, 25f));
        Coin(new Vector3(0.8f, 3.6f, 28f));   // over the gap: jump through it

        Prop(Maze + "Pilar.prefab", new Vector3(4.6f, 0.8f, 15f), 2.2f, 0f);
        Prop(Ilteris + "Grass_3.fbx", new Vector3(-4.8f, 1f, 33.8f), 0.8f, 0f);
        Prop(Ilteris + "rocks.fbx", new Vector3(5f, 1f, 34f), 0.9f, 0f);
    }

    // 3. narrow bridge, then a field with two spike strips to jump, z 35..57
    private static void Section03_SpikeBridge()
    {
        Island("Bridge", new Vector3(0f, 1f, 40f), new Vector3(4f, 1f, 10f), m.wood, m.wood);
        for (float z = 35.5f; z < 45f; z += 1f)
            Box("Plank Line", new Vector3(0f, 1.005f, z), new Vector3(4f, 0.01f, 0.08f), m.earth, decor, false);
        Island("Spike Field", new Vector3(0f, 1f, 51f), new Vector3(12f, 2f, 12f));

        Spikes("Spike Strip 1", new Vector3(0f, 1f, 48f), 12f, 1.6f);
        Spikes("Spike Strip 2", new Vector3(0f, 1f, 53.5f), 12f, 1.6f);
        Coin(new Vector3(-3f, 2.9f, 48f));
        Coin(new Vector3(3f, 2.9f, 53.5f));
        CoinLine(new Vector3(0f, 2.1f, 36.5f), new Vector3(0f, 2.1f, 43.5f), 3);

        Prop(Ilteris + "Skull.fbx", new Vector3(5.2f, 1f, 46f), 0.5f, -20f);
        Prop(Ilteris + "Rock_1.fbx", new Vector3(-5.3f, 1f, 56f), 0.9f, 0f);
    }

    // 4. turtle island: stomp two turtles (touching them from the side restarts), z 59..75
    private static void Section04_TurtleIsland()
    {
        Island("Turtle Island", new Vector3(0f, 1f, 67f), new Vector3(16f, 2f, 16f));
        Checkpoint("Turtles", new Vector3(-7f, 1f, 60.5f), new Vector3(0f, 1f, 60.5f), 16f);

        Turtle("Turtle 1", new Vector3(-5f, 1f, 64.5f), new Vector3(5f, 1f, 64.5f), 1.4f);
        Turtle("Turtle 2", new Vector3(5f, 1f, 70f), new Vector3(-5f, 1f, 70f), 1.9f);
        CoinLine(new Vector3(-5f, 2.2f, 67.2f), new Vector3(5f, 2.2f, 67.2f), 4);

        Prop(Ilteris + "Tree_Fruit.fbx", new Vector3(-6.6f, 1f, 73.5f), 3.6f, 0f);
        Prop(Ilteris + "Tree.fbx", new Vector3(6.7f, 1f, 61f), 3.4f, 60f);
        Prop(Ilteris + "flowers.fbx", new Vector3(6.5f, 1f, 74f), 0.7f, 0f);
        Prop(Ilteris + "Grass_3.fbx", new Vector3(-6.5f, 1f, 66f), 0.7f, 0f);
    }

    // 5. moving platforms over the void, z 75..99
    private static void Section05_MovingPlatforms()
    {
        Shuttle("Shuttle 1", new Vector3(-4f, 1f, 79.5f), new Vector3(4f, 0.6f, 4f), Vector3.right, 8f, 2.2f, 0.8f, 0f);
        Shuttle("Shuttle 2", new Vector3(4f, 1f, 86f), new Vector3(4f, 0.6f, 4f), Vector3.left, 8f, 2.2f, 0.8f, 1.5f);
        Shuttle("Shuttle 3", new Vector3(0f, 1f, 92f), new Vector3(4f, 0.6f, 4f), Vector3.forward, 4f, 1.6f, 1f, 0f);
        Coin(new Vector3(0f, 2.2f, 79.5f));
        Coin(new Vector3(0f, 2.2f, 86f));
        Coin(new Vector3(0f, 2.2f, 96f));
    }

    // 6. a cliff only the jump pad gets you up, z 99..117
    private static void Section06_JumpPadCliff()
    {
        Island("Pad Landing", new Vector3(0f, 1f, 104f), new Vector3(12f, 2f, 9f));
        Checkpoint("Jump Pad", new Vector3(-5.2f, 1f, 101f), new Vector3(0f, 1f, 101f), 12f);
        JumpPad(new Vector3(0f, 1f, 106.2f), 14f);
        Island("Cliff Top", new Vector3(0f, 5f, 113f), new Vector3(10f, 6f, 8f));
        CoinLine(new Vector3(0f, 3.5f, 106.2f), new Vector3(0f, 6.5f, 108.4f), 3);   // the launch path

        Prop(Nature + "rock_big.prefab", new Vector3(-5f, 1f, 107.5f), 2.2f, 0f);
        Prop(Nature + "rock_big.prefab", new Vector3(5f, 1f, 107.8f), 1.8f, 90f);
        Prop(Nature + "pine.prefab", new Vector3(3.8f, 5f, 115.5f), 4f, 0f);
    }

    // 7. ice slalom: you keep sliding when you let go, z 117..145
    private static void Section07_IceSlalom()
    {
        GameObject ice = Island("Ice Slide", new Vector3(0f, 5f, 127f), new Vector3(7f, 1f, 20f), m.ice, m.stone);
        foreach (Collider part in ice.GetComponentsInChildren<Collider>()) part.gameObject.AddComponent<Slippery>();

        SpikeBlock("Ice Spikes 1", new Vector3(-1.75f, 5f, 122f), new Vector3(3.5f, 0.8f, 1f));
        SpikeBlock("Ice Spikes 2", new Vector3(1.75f, 5f, 127f), new Vector3(3.5f, 0.8f, 1f));
        SpikeBlock("Ice Spikes 3", new Vector3(-1.75f, 5f, 132f), new Vector3(3.5f, 0.8f, 1f));
        Coin(new Vector3(1.75f, 5.9f, 122f));
        Coin(new Vector3(-1.75f, 5.9f, 127f));
        Coin(new Vector3(1.75f, 5.9f, 132f));

        Island("Ice Exit", new Vector3(0f, 5f, 141f), new Vector3(10f, 2f, 8f));
        Checkpoint("Discs", new Vector3(-4.2f, 5f, 139f), new Vector3(0f, 5f, 139.5f), 10f);
        Prop(Nature + "tree_dead01.prefab", new Vector3(4f, 5f, 143.5f), 3f, 0f);
    }

    // 8. two spinning discs as stepping stones, the second one carries spikes, z 145..169
    private static void Section08_RotatingDiscs()
    {
        Disc("Disc 1", new Vector3(0f, 5f, 149.5f), 3f, 0.7f, false);
        Disc("Disc 2", new Vector3(0f, 5f, 157f), 3f, -0.9f, true);
        Island("Disc Landing", new Vector3(0f, 5f, 165f), new Vector3(12f, 2f, 7f));
        Checkpoint("Sweeper", new Vector3(-5.2f, 5f, 163.5f), new Vector3(0f, 5f, 163.5f), 12f);
        Coin(new Vector3(0f, 6.2f, 149.5f));
        Coin(new Vector3(0f, 6.2f, 157f));
    }

    // 9. an arena with a sweeping bar: jump over it or get pushed off, z 170..184
    private static void Section09_SweepingArm()
    {
        Island("Sweeper Arena", new Vector3(0f, 5f, 177f), new Vector3(14f, 2f, 14f), m.stone, m.earth);

        GameObject pivot = new GameObject("Sweeper");
        pivot.transform.SetParent(movers, false);
        pivot.transform.position = new Vector3(0f, 5f, 177f);
        Rigidbody body = pivot.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "Sweeper Bar";
        bar.transform.SetParent(pivot.transform, false);
        bar.transform.localScale = new Vector3(13.6f, 0.4f, 0.5f);
        bar.GetComponent<MeshRenderer>().sharedMaterial = m.hazard;

        GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hub.name = "Sweeper Hub";
        hub.transform.SetParent(pivot.transform, false);
        hub.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        hub.transform.localScale = new Vector3(1.2f, 0.5f, 1.2f);
        hub.GetComponent<MeshRenderer>().sharedMaterial = m.stone;

        MertcanRotatingArm arm = pivot.AddComponent<MertcanRotatingArm>();
        SerializedObject armData = new SerializedObject(arm);
        armData.FindProperty("armBody").objectReferenceValue = bar.transform;
        armData.FindProperty("armAngularSpeed").floatValue = 65f;
        armData.FindProperty("armHeight").floatValue = 0.45f;
        armData.ApplyModifiedPropertiesWithoutUndo();

        Coin(new Vector3(-4.5f, 6.1f, 177f));
        Coin(new Vector3(4.5f, 6.1f, 177f));
        Coin(new Vector3(0f, 6.1f, 181.5f));
    }

    // 10. tiles that fall a moment after you land on them, z 184..204
    private static void Section10_CollapsingTiles()
    {
        float[] z = { 187.5f, 192f, 196.5f, 201f };
        float[] x = { 0f, 1.6f, -1.6f, 0f };
        for (int i = 0; i < z.Length; i++)
        {
            CollapsingTile("Crumbling Tile " + (i + 1), new Vector3(x[i], 5f, z[i]));
            Coin(new Vector3(x[i], 6.2f, z[i]));
        }
    }

    // 11. a corridor with two boulders rolling across it, z 204..232
    private static void Section11_RollingBoulders()
    {
        Island("Boulder Corridor", new Vector3(0f, 5f, 218f), new Vector3(12f, 2f, 28f), m.stone, m.earth);
        Checkpoint("Boulders", new Vector3(-5.2f, 5f, 206f), new Vector3(0f, 5f, 206f), 12f);
        WallRail(-6.15f, 5f, 204f, 28f, 0.35f);
        WallRail(6.15f, 5f, 204f, 28f, 0.35f);

        Boulder("Boulder 1", new Vector3(-5f, 6f, 215f), new Vector3(5f, 6f, 215f), 4.5f, false);
        Boulder("Boulder 2", new Vector3(-5f, 6f, 223f), new Vector3(5f, 6f, 223f), 5.5f, true);
        CoinLine(new Vector3(0f, 6.1f, 210f), new Vector3(0f, 6.1f, 229f), 5);
    }

    // 12. a zig-zag maze garden with a crab to stomp, z 232..256
    private static void Section12_MazeGarden()
    {
        Island("Maze Garden", new Vector3(0f, 5f, 244f), new Vector3(16f, 2f, 24f));
        Checkpoint("Maze", new Vector3(-7f, 5f, 233.5f), new Vector3(0f, 5f, 233.5f), 16f);

        WallLine(-8f, 3f, 237.5f, 5f, 0.7f);
        WallLine(-3f, 8f, 243f, 5f, 0.7f);
        WallLine(-8f, 3f, 248.5f, 5f, 0.7f);
        Prop(Maze + "Pilar.prefab", new Vector3(3.2f, 5f, 237.5f), 3.2f, 0f);
        Prop(Maze + "Pilar.prefab", new Vector3(-3.2f, 5f, 243f), 3.2f, 0f);
        Prop(Maze + "Pilar.prefab", new Vector3(3.2f, 5f, 248.5f), 3.2f, 0f);

        Crab("Crab Enemy", new Vector3(-6f, 5f, 245.8f), new Vector3(6f, 5f, 245.8f), 2.2f);
        Coin(new Vector3(-7f, 5.9f, 240f));   // dead-end corners
        Coin(new Vector3(7f, 5.9f, 246f));
        Coin(new Vector3(-7f, 5.9f, 251f));
        CoinLine(new Vector3(5.5f, 5.9f, 234.5f), new Vector3(5.5f, 5.9f, 236.5f), 2);

        Prop(Maze + "Tree_2_V1.prefab", new Vector3(6.8f, 5f, 254.5f), 3f, 0f);
        Prop(Maze + "Tree_1_V2.prefab", new Vector3(-6.8f, 5f, 254.5f), 3f, 0f);
    }

    // 13. pipes as stepping stones up to the finish and the exit door, z 256..286
    private static void Section13_PipesAndExit()
    {
        Pipe("Pipe 1", new Vector3(0f, 5.8f, 259f));
        Pipe("Pipe 2", new Vector3(1.2f, 6.8f, 263.5f));
        Pipe("Pipe 3", new Vector3(-0.6f, 7.6f, 268f));
        Coin(new Vector3(0f, 7.1f, 259f));
        Coin(new Vector3(1.2f, 8.1f, 263.5f));
        Coin(new Vector3(-0.6f, 8.9f, 268f));

        Island("Finish Island", new Vector3(0f, 7f, 278f), new Vector3(16f, 2f, 14f));
        Checkpoint("Finish", new Vector3(-7f, 7f, 272.5f), new Vector3(0f, 7f, 272.5f), 16f);
        CoinLine(new Vector3(-3f, 8f, 276f), new Vector3(3f, 8f, 276f), 3);

        // the exit: a door frame with a trigger inside
        Fitted(Ilteris + "door-large-open.fbx", new Vector3(0f, 9f, 283f), new Vector3(4.2f, 4f, 0.8f), decor);
        GameObject exit = new GameObject("Level Exit");
        exit.transform.SetParent(decor, false);
        exit.transform.position = new Vector3(0f, 8.8f, 283f);
        BoxCollider trigger = exit.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(3f, 3.6f, 1.2f);
        exit.AddComponent<LevelExit>();
        Box("Exit Glow", new Vector3(0f, 7.1f, 283f), new Vector3(3.2f, 0.05f, 1.4f), m.exit, decor, false);

        Prop(Tunahan + "Goal.prefab", new Vector3(5.5f, 7f, 282f), 6f, 0f);
        Prop(Nature + "tent_red.prefab", new Vector3(-6f, 7f, 283.5f), 2f, 20f);
        Prop(Ilteris + "flowers-tall.fbx", new Vector3(-3.2f, 7f, 284f), 0.9f, 0f);
        Prop(Ilteris + "flowers.fbx", new Vector3(3f, 7f, 284.2f), 0.7f, 0f);
        Prop(Nature + "pine.prefab", new Vector3(-7f, 7f, 278f), 4.5f, 0f);
        Prop(Nature + "pine.prefab", new Vector3(7f, 7f, 275f), 4f, 70f);
    }

    // far background: water below, hills, clouds and a few bees
    // the landscape around the course: a lake ringed by mountains, green foothills,
    // little wooded islands, rocks in the water, big clouds and a light haze for depth.
    // Everything is placed with a fixed random seed (same look every build) and pushed
    // outwards until it no longer touches the course area.
    private static void CreateScenery()
    {
        Transform scenery = Group("Scenery", decor);
        System.Random random = new System.Random(2026);
        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        Vector3 lakeCentre = new Vector3(0f, 0f, 140f);
        const float waterY = -6.5f;

        Box("Water", new Vector3(0f, waterY, 140f), new Vector3(900f, 0.2f, 1100f), m.water, scenery, false);

        // haze: far mountains fade into the sky colour
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.74f, 0.83f, 0.93f);
        RenderSettings.fogStartDistance = 110f;
        RenderSettings.fogEndDistance = 620f;

        // 1. a ring of mountains around the lake (ellipse, long side along the course)
        for (int i = 0; i < 18; i++)
        {
            float angle = (i + Range(-0.25f, 0.25f)) / 18f * Mathf.PI * 2f;
            Vector3 spot = lakeCentre + new Vector3(Mathf.Cos(angle) * Range(175f, 215f), waterY, Mathf.Sin(angle) * Range(290f, 330f));
            GameObject mountain = Prop(Nature + "mountain.prefab", spot, Range(45f, 95f), Range(0f, 360f), scenery);
            KeepClear(mountain, Outward(spot, lakeCentre));
        }

        // 2. green foothills in front of the mountains
        string[] hills = { "hills01.prefab", "hills02.prefab" };
        for (int i = 0; i < 16; i++)
        {
            float angle = (i + 0.5f + Range(-0.3f, 0.3f)) / 16f * Mathf.PI * 2f;
            Vector3 spot = lakeCentre + new Vector3(Mathf.Cos(angle) * Range(105f, 135f), waterY, Mathf.Sin(angle) * Range(225f, 255f));
            GameObject hill = Prop(Nature + hills[i % 2], spot, Range(12f, 26f), Range(0f, 360f), scenery);
            KeepClear(hill, Outward(spot, lakeCentre));
        }

        // 3. small wooded islands on both sides of the course
        for (int i = 0; i < 12; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 spot = new Vector3(side * Range(52f, 90f), waterY, -20f + i * 27f + Range(-6f, 6f));
            Island(scenery, spot, Range(5f, 9f), random, i == 3);
        }

        // 4. rocks breaking the water surface
        string[] rocks = { Nature + "rock_big.prefab", Ilteris + "Rock_1.fbx", Ilteris + "Rock_2.fbx", Nature + "rock.prefab" };
        for (int i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 spot = new Vector3(side * Range(40f, 120f), waterY - 0.6f, Range(-40f, 330f));
            KeepClear(Prop(rocks[i % rocks.Length], spot, Range(1.5f, 5f), Range(0f, 360f), scenery), new Vector3(side, 0f, 0f));
        }

        // 5. big clouds high above the lake, a few small ones closer to the course
        string[] clouds = { "Cloud_1.fbx", "Cloud_2.fbx", "Cloud_3.fbx" };
        for (int i = 0; i < 26; i++)
        {
            Vector3 spot = new Vector3(Range(-260f, 260f), Range(38f, 70f), Range(-180f, 470f));
            Prop(Ilteris + clouds[i % 3], spot, Range(5f, 12f), Range(0f, 360f), scenery);
        }
        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Prop(Ilteris + clouds[i % 3], new Vector3(side * Range(22f, 40f), Range(16f, 24f), -5f + i * 30f), Range(2f, 3.5f), Range(0f, 360f), scenery);
        }

        // bees bobbing over flowers (decoration only)
        Bee(new Vector3(-3f, 1.6f, -10f));
        Bee(new Vector3(6.5f, 2.6f, 74f));
        Bee(new Vector3(-3f, 8.6f, 284f));
    }

    private static Vector3 Outward(Vector3 spot, Vector3 centre)
    {
        Vector3 direction = spot - centre;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.right;
    }

    // a round grassy islet just above the water with a little forest on it
    private static void Island(Transform parent, Vector3 waterSpot, float radius, System.Random random, bool camp)
    {
        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        float top = waterSpot.y + 0.8f;
        Transform island = new GameObject("Islet").transform;
        island.SetParent(parent, false);
        island.position = new Vector3(waterSpot.x, top, waterSpot.z);

        GameObject land = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        land.name = "Islet Ground";
        Object.DestroyImmediate(land.GetComponent<Collider>());
        land.transform.SetParent(island, false);
        land.transform.position = new Vector3(waterSpot.x, top - 0.6f, waterSpot.z);
        land.transform.localScale = new Vector3(radius * 2f, 0.6f, radius * 2f);
        land.GetComponent<MeshRenderer>().sharedMaterial = m.grass;
        GameObject shore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shore.name = "Islet Shore";
        Object.DestroyImmediate(shore.GetComponent<Collider>());
        shore.transform.SetParent(island, false);
        shore.transform.position = new Vector3(waterSpot.x, top - 1.1f, waterSpot.z);
        shore.transform.localScale = new Vector3(radius * 2.3f, 0.5f, radius * 2.3f);
        shore.GetComponent<MeshRenderer>().sharedMaterial = m.crumble;   // sandy rim

        string[] trees = { Nature + "pine.prefab", Nature + "pine.prefab", Nature + "tree01.prefab", Ilteris + "Tree.fbx", Maze + "Tree_3_V1.prefab" };
        int count = Mathf.RoundToInt(radius * 0.8f);
        for (int t = 0; t < count; t++)
        {
            float angle = Range(0f, Mathf.PI * 2f);
            float distance = Range(0f, radius * 0.75f);
            Vector3 spot = island.position + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            Prop(trees[random.Next(trees.Length)], spot, Range(4f, 8.5f), Range(0f, 360f), island);
        }
        for (int b = 0; b < 3; b++)
        {
            float angle = Range(0f, Mathf.PI * 2f);
            Vector3 spot = island.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * 0.85f;
            Prop(b == 0 ? Nature + "rock_big.prefab" : Nature + "bush.prefab", spot, b == 0 ? 1.4f : 0.9f, Range(0f, 360f), island);
        }
        if (camp)
        {
            Prop(Nature + "tent_red.prefab", island.position + new Vector3(radius * 0.3f, 0f, -radius * 0.4f), 2f, Range(0f, 360f), island);
            Prop(Nature + "log.prefab", island.position + new Vector3(-radius * 0.2f, 0f, -radius * 0.5f), 0.5f, Range(0f, 360f), island);
        }
    }

    // the course runs along z from about -15 to 290 and is at most ~18 m wide; scenery must stay
    // well outside that box (with room for the camera to orbit) so it never covers a platform
    private static readonly Bounds CourseArea = new Bounds(new Vector3(0f, 10f, 140f), new Vector3(70f, 60f, 360f));

    private static void KeepClear(GameObject model, Vector3 pushDirection)
    {
        if (model == null) return;
        for (int i = 0; i < 60 && TryBounds(model, out Bounds bounds) && bounds.Intersects(CourseArea); i++)
            model.transform.position += pushDirection * 10f;
    }

    // ------------------------------------------------------------------ player, camera, light

    private static GameObject CreatePlayer(Transform parent, Vector3 position)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.SetParent(parent, false);
        player.transform.position = position;
        player.GetComponent<MeshRenderer>().enabled = false;
        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = 0.42f;

        playerBody = player.AddComponent<Rigidbody>();
        playerBody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        playerBody.interpolation = RigidbodyInterpolation.Interpolate;
        playerBody.collisionDetectionMode = CollisionDetectionMode.Continuous;

        player.AddComponent<PlayerMove>();
        PlayerJump jump = player.AddComponent<PlayerJump>();
        SerializedObject jumpData = new SerializedObject(jump);
        jumpData.FindProperty("jumpForce").floatValue = 8.4f;   // ~2.1 m high with the snappier gravity below
        jumpData.FindProperty("groundLayers").intValue = 1 << ground;
        jumpData.ApplyModifiedPropertiesWithoutUndo();

        // platformer gravity: quick up, quicker down, tap for a small hop
        SetLayerMask(player.AddComponent<AlperenJumpFeel>(), "groundLayers", 1 << ground);

        // no friction: you slide down walls instead of sticking to them
        PhysicsMaterial slick = new PhysicsMaterial("Player No Friction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };
        AssetDatabase.AddObjectToAsset(slick, MaterialsPath);
        capsule.sharedMaterial = slick;

        // rides the moving platforms and the spinning discs
        AlperenPlatformCarry carry = player.AddComponent<AlperenPlatformCarry>();
        SetLayerMask(carry, "groundLayers", 1 << ground);

        GameObject characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
        if (characterPrefab == null) throw new System.InvalidOperationException("Could not load " + CharacterPath);

        // the rig pivot sits at the feet so squash and stretch keep the feet on the ground
        GameObject rig = new GameObject("Character Rig");
        rig.transform.SetParent(player.transform, false);
        rig.transform.localPosition = new Vector3(0f, -0.9f, 0f);
        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
        character.name = "Character";
        character.transform.SetParent(rig.transform, false);
        character.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        character.transform.localRotation = Quaternion.identity;
        foreach (Collider part in character.GetComponentsInChildren<Collider>(true)) part.enabled = false;
        foreach (Animator animator in character.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        UseUrpMaterials(character);

        // stand the model's feet exactly on the bottom of the capsule
        if (TryBounds(character, out Bounds look))
            character.transform.position += Vector3.up * (player.transform.position.y - 0.9f - look.min.y);

        AlperenCharacterAnimator animation = player.AddComponent<AlperenCharacterAnimator>();
        SerializedObject animationData = new SerializedObject(animation);
        animationData.FindProperty("rig").objectReferenceValue = rig.transform;
        animationData.FindProperty("groundLayers").intValue = 1 << ground;
        animationData.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static void CreateCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = target.position + new Vector3(0f, 5.4f, -8f);
        cameraObject.transform.LookAt(target.position + Vector3.up * 1.2f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 900f;

        // mouse look + scroll zoom, pulls in front of walls
        AlperenOrbitCamera orbit = cameraObject.AddComponent<AlperenOrbitCamera>();
        SerializedObject data = new SerializedObject(orbit);
        data.FindProperty("target").objectReferenceValue = target;
        data.FindProperty("obstacleLayers").intValue = (1 << ground) | 1;   // Ground + Default (walls)
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateLight()
    {
        GameObject sunlight = new GameObject("Directional Light", typeof(Light));
        sunlight.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
        Light sun = sunlight.GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.93f, 0.78f);
        sun.shadows = LightShadows.Soft;
    }

    // ------------------------------------------------------------------ building blocks

    // a platform: earth body with a grass cap; topCenter is the walkable surface
    private static GameObject Island(string name, Vector3 topCenter, Vector3 size, Material top = null, Material body = null)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(platforms, false);
        Box(name + " Body", topCenter + Vector3.down * (0.16f + (size.y - 0.16f) * 0.5f),
            new Vector3(size.x, size.y - 0.16f, size.z), body ?? m.earth, root.transform, true, ground);
        Box(name + " Top", topCenter + Vector3.down * 0.08f, new Vector3(size.x, 0.16f, size.z), top ?? m.grass, root.transform, true, ground);
        return root;
    }

    private static GameObject Box(string name, Vector3 center, Vector3 size, Material material, Transform parent, bool collider, int layer = -1, bool trigger = false)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.position = center;
        cube.transform.localScale = size;
        if (material != null) cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (layer >= 0) cube.layer = layer;
        if (!collider) Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
        else if (trigger) cube.GetComponent<BoxCollider>().isTrigger = true;
        return cube;
    }

    private static GameObject KillBox(string name, Vector3 center, Vector3 size, Transform parent)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);
        box.transform.position = center;
        BoxCollider trigger = box.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = size;
        box.AddComponent<KillZone>();
        return box;
    }

    // a strip of floor spikes across the path; the trigger sits just above the surface
    private static void Spikes(string name, Vector3 surface, float width, float depth)
    {
        GameObject strip = KillBox(name, surface + Vector3.up * 0.3f, new Vector3(width, 0.6f, depth), hazards);
        int tiles = Mathf.Max(1, Mathf.RoundToInt(width / 2f));
        float tileWidth = width / tiles;
        for (int i = 0; i < tiles; i++)
        {
            float x = surface.x - width * 0.5f + tileWidth * (i + 0.5f);
            Fitted(Ilteris + "Hazard_SpikeTrap.fbx", new Vector3(x, surface.y + 0.22f, surface.z), new Vector3(tileWidth, 0.45f, depth), strip.transform);
        }
    }

    // a spiky block standing on a surface
    private static GameObject SpikeBlock(string name, Vector3 surface, Vector3 size, Transform parent = null)
    {
        GameObject block = KillBox(name, surface + Vector3.up * (size.y * 0.5f), size + new Vector3(0.1f, 0f, 0.1f), parent ?? hazards);
        Box(name + " Core", surface + Vector3.up * (size.y * 0.5f), size * 0.96f, m.hazard, block.transform, true);
        Fitted(Ilteris + "spike-block-wide.fbx", surface + Vector3.up * (size.y * 0.5f), size, block.transform);
        return block;
    }

    private static void Coin(Vector3 position)
    {
        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        coin.name = "Coin";
        coin.transform.SetParent(coins, false);
        coin.transform.position = position;
        coin.transform.localScale = new Vector3(0.65f, 0.85f, 0.25f);
        coin.GetComponent<MeshRenderer>().sharedMaterial = m.coin;
        coin.GetComponent<SphereCollider>().isTrigger = true;
        coin.AddComponent<CoinPickup>();
        coin.AddComponent<HoverBob>();
    }

    private static void CoinLine(Vector3 from, Vector3 to, int count)
    {
        for (int i = 0; i < count; i++) Coin(Vector3.Lerp(from, to, count == 1 ? 0.5f : i / (count - 1f)));
    }

    // a flag: walk through its trigger and you restart here
    private static void Checkpoint(string name, Vector3 flagSurface, Vector3 spawnSurface, float width)
    {
        GameObject root = new GameObject("Checkpoint " + name);
        root.transform.SetParent(checkpoints, false);
        root.transform.position = new Vector3(0f, flagSurface.y, flagSurface.z);

        Box("Pole", flagSurface + Vector3.up * 1.15f, new Vector3(0.14f, 2.3f, 0.14f), m.pole, root.transform, false);
        GameObject flag = Box("Flag", flagSurface + new Vector3(0.5f, 2f, 0f), new Vector3(0.9f, 0.55f, 0.06f), m.flag, root.transform, false);

        GameObject spawn = new GameObject("Spawn Point");
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.position = spawnSurface + Vector3.up * 1.0f;

        if (width > 0f)
        {
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(spawnSurface.x, 1.5f, 0f);
            trigger.size = new Vector3(width, 3f, 2f);
            AlperenCheckpoint checkpoint = root.AddComponent<AlperenCheckpoint>();
            SerializedObject data = new SerializedObject(checkpoint);
            data.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
            data.FindProperty("flag").objectReferenceValue = flag.GetComponent<MeshRenderer>();
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            flag.GetComponent<MeshRenderer>().sharedMaterial = m.exit;   // the start flag
        }
    }

    private static void Turtle(string name, Vector3 from, Vector3 to, float speed)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePath);
        if (prefab == null) throw new System.InvalidOperationException("Could not load " + TurtlePath);
        GameObject turtle = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        turtle.name = name;
        turtle.transform.SetParent(enemies, false);
        turtle.transform.position = from + Vector3.down * 0.15f;
        turtle.transform.rotation = Quaternion.identity;
        TurtlePatrol patrol = turtle.GetComponentInChildren<TurtlePatrol>(true);
        if (patrol == null) throw new System.InvalidOperationException("The turtle prefab has no patrol script.");
        patrol.transform.position = from + Vector3.down * 0.15f;
        SerializedObject data = new SerializedObject(patrol);
        data.FindProperty("speed").floatValue = speed;
        data.ApplyModifiedPropertiesWithoutUndo();
        Transform pointB = data.FindProperty("pointB").objectReferenceValue as Transform;
        if (pointB != null) pointB.position = to + Vector3.down * 0.15f;
        patrol.gameObject.AddComponent<StompableEnemy>();
    }

    private static void Crab(string name, Vector3 from, Vector3 to, float speed)
    {
        GameObject crab = new GameObject(name);
        crab.transform.SetParent(enemies, false);
        crab.transform.position = from;
        BoxCollider trigger = crab.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.45f, 0f);
        trigger.size = new Vector3(1.4f, 0.9f, 1.4f);
        Prop(Ilteris + "Crab.fbx", from, 0.8f, 90f, crab.transform);

        GameObject pointB = new GameObject(name + " Point B");
        pointB.transform.SetParent(enemies, false);
        pointB.transform.position = to;
        TurtlePatrol patrol = crab.AddComponent<TurtlePatrol>();
        SerializedObject data = new SerializedObject(patrol);
        data.FindProperty("pointB").objectReferenceValue = pointB.transform;
        data.FindProperty("speed").floatValue = speed;
        data.ApplyModifiedPropertiesWithoutUndo();
        crab.AddComponent<StompableEnemy>();
    }

    // a root with a solid box collider and a separate visual child (for things that move)
    private static GameObject Slab(string name, Vector3 center, Vector3 size, Material material, Transform parent, out Transform visual)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = center;
        root.layer = ground;
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = size;
        visual = Box(name + " Visual", center, size, material, root.transform, false).transform;
        return root;
    }

    private static void Shuttle(string name, Vector3 topCenter, Vector3 size, Vector3 direction, float distance, float speed, float wait, float phase)
    {
        GameObject platform = Slab(name, topCenter + Vector3.down * (size.y * 0.5f), size, m.mover, movers, out Transform visual);
        Fitted(Maze + "Floor_3M.prefab", topCenter + Vector3.up * 0.02f, new Vector3(size.x, 0.04f, size.z), visual);
        MertcanShuttlePlatform shuttle = platform.AddComponent<MertcanShuttlePlatform>();
        SerializedObject data = new SerializedObject(shuttle);
        data.FindProperty("shuttleDirection").vector3Value = direction;
        data.FindProperty("shuttleDistance").floatValue = distance;
        data.FindProperty("shuttleSpeed").floatValue = speed;
        data.FindProperty("shuttleEndWait").floatValue = wait;
        data.FindProperty("shuttleStartPhase").floatValue = phase;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CollapsingTile(string name, Vector3 topCenter)
    {
        Vector3 size = new Vector3(3f, 0.6f, 3f);
        GameObject tile = Slab(name, topCenter + Vector3.down * 0.3f, size, m.crumble, platforms, out Transform visual);
        MertcanCollapsingPlatform collapse = tile.AddComponent<MertcanCollapsingPlatform>();
        SerializedObject data = new SerializedObject(collapse);
        data.FindProperty("collapsePlayerBody").objectReferenceValue = playerBody;
        data.FindProperty("collapseVisual").objectReferenceValue = visual;
        data.FindProperty("collapseDelay").floatValue = 0.7f;
        data.FindProperty("collapseRespawnDelay").floatValue = 2.5f;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void JumpPad(Vector3 surface, float launchSpeed)
    {
        GameObject pad = new GameObject("Jump Pad");
        pad.transform.SetParent(movers, false);
        pad.transform.position = surface + Vector3.up * 0.07f;
        pad.layer = ground;
        BoxCollider box = pad.AddComponent<BoxCollider>();
        box.size = new Vector3(2.4f, 0.14f, 2.4f);
        JumpPad launcher = pad.AddComponent<JumpPad>();
        SerializedObject data = new SerializedObject(launcher);
        data.FindProperty("launchSpeed").floatValue = launchSpeed;
        data.ApplyModifiedPropertiesWithoutUndo();

        GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plate.name = "Pad Plate";
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetParent(pad.transform, false);
        plate.transform.localScale = new Vector3(2.6f, 0.12f, 2.6f);
        plate.GetComponent<MeshRenderer>().sharedMaterial = m.pad;
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        glow.name = "Pad Glow";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(pad.transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        glow.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
        glow.GetComponent<MeshRenderer>().sharedMaterial = m.padGlow;
    }

    private static void Disc(string name, Vector3 topCenter, float radius, float speed, bool withSpikes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(movers, false);
        root.transform.position = topCenter;
        Rigidbody spinBody = root.AddComponent<Rigidbody>();
        spinBody.isKinematic = true;
        spinBody.useGravity = false;
        spinBody.interpolation = RigidbodyInterpolation.Interpolate;
        AlperenSpinner spin = root.AddComponent<AlperenSpinner>();
        SerializedObject data = new SerializedObject(spin);
        data.FindProperty("degreesPerSecond").floatValue = speed * 60f;
        data.ApplyModifiedPropertiesWithoutUndo();

        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name + " Surface";
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localPosition = new Vector3(0f, -0.3f, 0f);
        disc.transform.localScale = new Vector3(radius * 2f, 0.3f, radius * 2f);
        disc.GetComponent<MeshRenderer>().sharedMaterial = m.mover;
        disc.layer = ground;
        MeshCollider meshCollider = disc.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = disc.GetComponent<MeshFilter>().sharedMesh;
        meshCollider.convex = true;

        if (withSpikes)
        {
            SpikeBlock(name + " Spikes A", topCenter + new Vector3(radius - 0.8f, 0f, 0f), new Vector3(1f, 0.7f, 1f), root.transform);
            SpikeBlock(name + " Spikes B", topCenter + new Vector3(-radius + 0.8f, 0f, 0f), new Vector3(1f, 0.7f, 1f), root.transform);
        }
    }

    private static void Boulder(string name, Vector3 from, Vector3 to, float speed, bool startAtEnd)
    {
        GameObject boulder = new GameObject(name);
        boulder.transform.SetParent(hazards, false);
        boulder.transform.position = startAtEnd ? to : from;
        SphereCollider sphere = boulder.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 1f;
        Rigidbody body = boulder.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        boulder.AddComponent<KillZone>();
        Fitted(Ilteris + "Rock_2.fbx", boulder.transform.position, new Vector3(2f, 2f, 2f), boulder.transform);

        Transform a = new GameObject(name + " Route A").transform;
        a.SetParent(hazards, false);
        a.position = from;
        Transform b = new GameObject(name + " Route B").transform;
        b.SetParent(hazards, false);
        b.position = to;

        MertcanRollingBall roll = boulder.AddComponent<MertcanRollingBall>();
        SerializedObject data = new SerializedObject(roll);
        SerializedProperty route = data.FindProperty("ballRoute");
        route.arraySize = 2;
        route.GetArrayElementAtIndex(0).objectReferenceValue = a;
        route.GetArrayElementAtIndex(1).objectReferenceValue = b;
        data.FindProperty("ballSpeed").floatValue = speed;
        data.FindProperty("ballEndWait").floatValue = 0.6f;
        data.FindProperty("ballStartAtEnd").boolValue = startAtEnd;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Pipe(string name, Vector3 topCenter)
    {
        // only a short pipe floats in the air; a cloud puff hides where it ends,
        // so the pipes look like they hover on clouds instead of standing on long columns
        const float height = 1.6f;
        float bottom = topCenter.y - height;
        Vector3 center = new Vector3(topCenter.x, bottom + height * 0.5f, topCenter.z);
        GameObject pipe = new GameObject(name);
        pipe.transform.SetParent(platforms, false);
        pipe.transform.position = center;
        pipe.layer = ground;
        BoxCollider box = pipe.AddComponent<BoxCollider>();
        box.size = new Vector3(2.3f, height, 2.3f);
        if (Fitted(Tunahan + "greeen pipe.prefab", center, new Vector3(2.4f, height, 2.4f), pipe.transform) == null)
        {
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(column.GetComponent<Collider>());
            column.transform.SetParent(pipe.transform, false);
            column.transform.localScale = new Vector3(2.4f, height * 0.5f, 2.4f);
            column.GetComponent<MeshRenderer>().sharedMaterial = m.grass;
        }

        Prop(Ilteris + "Cloud_2.fbx", new Vector3(topCenter.x, bottom - 0.75f, topCenter.z), 1.5f, 20f, pipe.transform);
        Prop(Ilteris + "Cloud_1.fbx", new Vector3(topCenter.x + 1.1f, bottom - 0.55f, topCenter.z - 0.6f), 0.9f, 140f, pipe.transform);
        Prop(Ilteris + "Cloud_3.fbx", new Vector3(topCenter.x - 1.1f, bottom - 0.6f, topCenter.z + 0.5f), 1f, 260f, pipe.transform);
    }

    private static void Bee(Vector3 position)
    {
        GameObject bee = Prop(Ilteris + "Bee.fbx", position, 0.5f, 150f);
        if (bee != null) bee.AddComponent<Bobber>();
    }

    // a line of Maze walls along x at a given z (blocks the way, can't be jumped)
    private static void WallLine(float fromX, float toX, float z, float baseY, float heightScale)
    {
        for (float x = fromX; x < toX - 0.01f; x += 2f)
        {
            float length = Mathf.Min(2f, toX - x);
            GameObject wall = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab);
            wall.name = "Maze Wall";
            wall.transform.SetParent(platforms, false);
            wall.transform.position = new Vector3(x + length, baseY, z);   // the wall's pivot is its right end
            wall.transform.localScale = new Vector3(length * 0.5f, heightScale, 1f);
        }
    }

    // a low wall along z at a given x (keeps you from rolling off the side)
    private static void WallRail(float x, float baseY, float startZ, float length, float heightScale)
    {
        for (float offset = 0f; offset < length - 0.01f; offset += 2f)
        {
            float segment = Mathf.Min(2f, length - offset);
            GameObject wall = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab);
            wall.name = "Wall Rail";
            wall.transform.SetParent(platforms, false);
            wall.transform.position = new Vector3(x, baseY, startZ + offset);
            wall.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            wall.transform.localScale = new Vector3(segment * 0.5f, heightScale, 1f);
        }
    }

    // ------------------------------------------------------------------ props from the team's asset folders

    // uniform scale to a height, standing with its bottom on 'surface'
    private static GameObject Prop(string assetPath, Vector3 surface, float height, float yaw, Transform parent = null)
    {
        GameObject model = Spawn(assetPath, parent ?? decor);
        if (model == null) return null;
        model.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation;
        if (!TryBounds(model, out Bounds bounds) || bounds.size.y < 0.001f) return model;
        model.transform.localScale *= height / bounds.size.y;
        TryBounds(model, out bounds);
        model.transform.position += surface - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return model;
    }

    // stretched to fill a box exactly (centre + size in world space)
    private static GameObject Fitted(string assetPath, Vector3 center, Vector3 size, Transform parent)
    {
        GameObject model = Spawn(assetPath, parent);
        if (model == null) return null;
        if (!TryBounds(model, out Bounds bounds)) return model;
        Vector3 scale = model.transform.localScale;
        model.transform.localScale = new Vector3(
            scale.x * size.x / Mathf.Max(0.001f, bounds.size.x),
            scale.y * size.y / Mathf.Max(0.001f, bounds.size.y),
            scale.z * size.z / Mathf.Max(0.001f, bounds.size.z));
        TryBounds(model, out bounds);
        model.transform.position += center - bounds.center;
        return model;
    }

    private static GameObject Spawn(string assetPath, Transform parent)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null)
        {
            Debug.LogWarning("Alperen scene: could not load " + assetPath + " (skipped)");
            return null;
        }
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.name = source.name;
        model.transform.SetParent(parent, false);
        model.transform.localPosition = Vector3.zero;
        foreach (Collider part in model.GetComponentsInChildren<Collider>(true)) part.enabled = false;
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        UseUrpMaterials(model);
        return model;
    }

    // some team assets still use the built-in "Standard" shader, which renders magenta in URP:
    // give this scene URP copies of those materials (the original assets stay untouched)
    private static void UseUrpMaterials(GameObject model)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                if (source == null || !NeedsUrpCopy(source.shader)) continue;
                if (!urpCopies.TryGetValue(source, out Material copy))
                {
                    copy = new Material(lit) { name = source.name + " (URP)" };
                    if (source.HasProperty("_MainTex") && source.GetTexture("_MainTex") != null)
                    {
                        copy.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                        copy.SetTextureScale("_BaseMap", source.GetTextureScale("_MainTex"));
                        copy.SetTextureOffset("_BaseMap", source.GetTextureOffset("_MainTex"));
                    }
                    copy.SetColor("_BaseColor", source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
                    copy.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") * 0.5f : 0.2f);
                    AssetDatabase.AddObjectToAsset(copy, MaterialsPath);
                    urpCopies[source] = copy;
                }
                materials[i] = copy;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = materials;
        }
    }

    private static bool NeedsUrpCopy(Shader shader)
    {
        if (shader == null || !shader.isSupported) return true;
        string name = shader.name;
        return name == "Standard" || name.StartsWith("Standard (") || name.StartsWith("Legacy Shaders/") ||
               name.StartsWith("Mobile/") || name == "Hidden/InternalErrorShader";
    }

    private static bool TryBounds(GameObject model, out Bounds bounds)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        bounds = default;
        if (renderers.Length == 0) return false;
        bounds = renderers[0].bounds;
        foreach (Renderer part in renderers.Skip(1)) bounds.Encapsulate(part.bounds);
        return true;
    }

    // ------------------------------------------------------------------ screen UI

    private static void CreateUserInterface(LevelManager manager, PressAnyKeyToStart startScreen, PauseMenu pauseMenu, BackToMainMenu backToMenu, int coinCount)
    {
        GameObject canvasObject = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        Color gold = new Color(1f, 0.76f, 0.2f);
        int minutes = Mathf.RoundToInt(RoundSeconds) / 60;
        int seconds = Mathf.RoundToInt(RoundSeconds) % 60;

        TMP_Text coinText = Text("Coin Text", root, "Coins 0 / " + coinCount, 46f, gold, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(640f, -30f));
        TMP_Text timeText = Text("Time Text", root, minutes + ":" + seconds.ToString("00"), 56f, Color.white, TextAlignmentOptions.Top,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-200f, -110f), new Vector2(200f, -24f));
        ControlsPanel(root);

        // press any key (only when the game first opens)
        GameObject startPanel = Panel("Start Panel", root, new Color(0.05f, 0.08f, 0.15f, 0.93f));
        Text("Title", startPanel.transform, "<b>ALPEREN BOLUMU</b>", 120f, gold, TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.82f), Vector2.zero, Vector2.zero);
        TMP_Text prompt = Text("Press Any Key", startPanel.transform, "HERHANGI BIR TUSA BAS", 60f, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.1f, 0.24f), new Vector2(0.9f, 0.36f), Vector2.zero, Vector2.zero);
        prompt.gameObject.AddComponent<UIBlink>();
        SetReference(startScreen, "startPanel", startPanel);

        // Esc
        GameObject pausePanel = Panel("Pause Panel", root, new Color(0f, 0f, 0f, 0.75f));
        Text("Paused", pausePanel.transform, "<b>DURAKLATILDI</b>", 96f, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.75f), Vector2.zero, Vector2.zero);
        Button resume = UIButton("Resume Button", pausePanel.transform, "DEVAM ET", new Vector2(0.5f, 0.4f));
        UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(pauseMenu.Resume));
        Button pauseToMenu = UIButton("Main Menu Button", pausePanel.transform, "ANA MENU", new Vector2(0.5f, 0.27f));
        UnityEventTools.AddPersistentListener(pauseToMenu.onClick, new UnityAction(backToMenu.GoToMenu));
        pausePanel.SetActive(false);
        SetReference(pauseMenu, "pausePanel", pausePanel);

        // round end
        GameObject endPanel = Panel("End Panel", root, new Color(0.05f, 0.08f, 0.15f, 0.9f));
        LevelEndScreen endScreen = endPanel.AddComponent<LevelEndScreen>();
        TMP_Text result = Text("Result Text", endPanel.transform, "", 64f, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.85f), Vector2.zero, Vector2.zero);
        Button again = UIButton("Play Again Button", endPanel.transform, "TEKRAR OYNA", new Vector2(0.5f, 0.28f));
        UnityEventTools.AddPersistentListener(again.onClick, new UnityAction(endScreen.PlayAgain));
        Button endToMenu = UIButton("Main Menu Button", endPanel.transform, "ANA MENU", new Vector2(0.5f, 0.15f));
        UnityEventTools.AddPersistentListener(endToMenu.onClick, new UnityAction(backToMenu.GoToMenu));
        SetReference(endScreen, "resultText", result);
        endPanel.SetActive(false);

        SerializedObject managerData = new SerializedObject(manager);
        managerData.FindProperty("coinText").objectReferenceValue = coinText;
        managerData.FindProperty("timeText").objectReferenceValue = timeText;
        managerData.FindProperty("endScreen").objectReferenceValue = endScreen;
        managerData.ApplyModifiedPropertiesWithoutUndo();
    }

    // left side of the screen: W A S D to walk, SPACE to jump
    private static void ControlsPanel(Transform root)
    {
        GameObject panel = new GameObject("Controls Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(30f, 0f);
        rect.sizeDelta = new Vector2(300f, 330f);
        panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.15f, 0.55f);

        Image w = KeyCap(panel.transform, "W", new Vector2(150f, -50f), 62f);
        Image a = KeyCap(panel.transform, "A", new Vector2(80f, -118f), 62f);
        Image s = KeyCap(panel.transform, "S", new Vector2(150f, -118f), 62f);
        Image d = KeyCap(panel.transform, "D", new Vector2(220f, -118f), 62f);
        PanelLabel(panel.transform, "YURU", -172f);
        Image space = KeyCap(panel.transform, "SPACE", new Vector2(150f, -236f), 230f);
        PanelLabel(panel.transform, "ZIPLA", -292f);

        // pressed keys turn green; when all are green the panel fades out
        panel.AddComponent<CanvasGroup>().blocksRaycasts = false;
        AlperenControlsHint hint = panel.AddComponent<AlperenControlsHint>();
        SetReference(hint, "keyW", w);
        SetReference(hint, "keyA", a);
        SetReference(hint, "keyS", s);
        SetReference(hint, "keyD", d);
        SetReference(hint, "keySpace", space);
    }

    private static Image KeyCap(Transform parent, string label, Vector2 center, float width)
    {
        GameObject cap = new GameObject("Key " + label, typeof(RectTransform), typeof(Image), typeof(Shadow));
        cap.transform.SetParent(parent, false);
        RectTransform rect = cap.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.anchoredPosition = center;
        rect.sizeDelta = new Vector2(width, 62f);
        cap.GetComponent<Image>().color = new Color(0.94f, 0.94f, 0.96f);
        Shadow shadow = cap.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(0f, -5f);
        Text("Label", cap.transform, "<b>" + label + "</b>", 30f, new Color(0.1f, 0.1f, 0.15f), TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return cap.GetComponent<Image>();
    }

    private static void PanelLabel(Transform parent, string text, float y)
    {
        Text(text + " Label", parent, "<b>" + text + "</b>", 32f, new Color(1f, 0.76f, 0.2f), TextAlignmentOptions.Center,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, y - 22f), new Vector2(0f, y + 22f));
    }

    private static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static TMP_Text Text(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button UIButton(string name, Transform parent, string label, Vector2 anchor)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(420f, 100f);
        buttonObject.GetComponent<Image>().color = new Color(1f, 0.76f, 0.2f);
        Text("Label", buttonObject.transform, "<b>" + label + "</b>", 44f, new Color(0.12f, 0.1f, 0.08f), TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return buttonObject.GetComponent<Button>();
    }

    // ------------------------------------------------------------------ validation and setup

    [MenuItem("Tools/Validate Alperen Scene")]
    public static void ValidateSavedScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject player = GameObject.Find("Player");
        LevelManager manager = Object.FindAnyObjectByType<LevelManager>();
        Transform coinGroup = GameObject.Find("Coins")?.transform;
        Transform enemyGroup = GameObject.Find("Enemies")?.transform;
        if (!scene.IsValid() || player == null || manager == null || coinGroup == null || enemyGroup == null)
            throw new System.InvalidOperationException("The saved Alperen scene is missing required objects.");
        ValidateContents(player, manager, coinGroup, enemyGroup);
        Debug.Log("Validated the Alperen tutorial course.");
    }

    private static void ValidateContents(GameObject player, LevelManager manager, Transform coinGroup, Transform enemyGroup)
    {
        void Require(bool ok, string message)
        {
            if (!ok) throw new System.InvalidOperationException(message);
        }

        Require(player.GetComponent<Rigidbody>() != null && player.GetComponent<PlayerMove>() != null && player.GetComponent<PlayerJump>() != null,
            "Player physics or movement components are missing.");
        Require(player.transform.Find("Character Rig/Character") != null && player.GetComponent<AlperenCharacterAnimator>() != null,
            "The player character or its animation is missing.");
        Require(player.GetComponent<AlperenPlatformCarry>() != null, "The player cannot ride moving platforms.");
        Require(coinGroup.GetComponentsInChildren<CoinPickup>(true).Length >= 30, "The course needs at least 30 coins.");
        Require(enemyGroup.GetComponentsInChildren<StompableEnemy>(true).Length >= 3, "The course needs its turtles and crab.");
        Require(Object.FindObjectsByType<AlperenCheckpoint>().Length >= 8, "Checkpoints are missing.");
        Require(Object.FindObjectsByType<MertcanShuttlePlatform>().Length == 3, "Moving platforms are missing.");
        Require(Object.FindObjectsByType<MertcanCollapsingPlatform>().Length == 4, "Collapsing tiles are missing.");
        Require(Object.FindObjectsByType<MertcanRollingBall>().Length == 2, "Rolling boulders are missing.");
        Require(Object.FindObjectsByType<AlperenSpinner>().Length == 2, "Rotating discs are missing.");
        Require(Object.FindAnyObjectByType<MertcanRotatingArm>() != null, "The sweeping arm is missing.");
        Require(Object.FindAnyObjectByType<JumpPad>() != null, "The jump pad is missing.");
        Require(Object.FindAnyObjectByType<Slippery>() != null, "The ice slide is missing.");
        Require(Object.FindAnyObjectByType<LevelExit>() != null, "The level exit is missing.");
        Require(Object.FindAnyObjectByType<AlperenOrbitCamera>() != null, "The mouse camera is missing.");
        GameObject fall = GameObject.Find("Fall Reset");
        Require(fall != null && fall.GetComponent<KillZone>() != null && fall.GetComponent<BoxCollider>().isTrigger, "The fall reset is missing.");

        SerializedObject data = new SerializedObject(manager);
        foreach (string field in new[] { "player", "coinsParent", "enemiesParent", "coinText", "timeText", "endScreen" })
            Require(data.FindProperty(field).objectReferenceValue != null, "Level Manager field '" + field + "' is not set.");
        PressAnyKeyToStart start = manager.GetComponent<PressAnyKeyToStart>();
        Require(start != null && new SerializedObject(start).FindProperty("startPanel").objectReferenceValue != null, "The start screen is missing.");
        PauseMenu pause = manager.GetComponent<PauseMenu>();
        Require(pause != null && new SerializedObject(pause).FindProperty("pausePanel").objectReferenceValue != null, "The pause menu is missing.");
        GameObject controls = GameObject.Find("UI/Controls Panel");
        Require(controls != null && controls.GetComponent<AlperenControlsHint>() != null, "The left-side controls panel is missing.");
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(scene => scene.path == ScenePath);
        // first level: right after the main menu, if there is one
        int first = scenes.Count > 0 && scenes[0].path == BuildMainMenuScene.ScenePath ? 1 : 0;
        scenes.Insert(first, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Mats CreateMaterials()
    {
        if (AssetDatabase.LoadMainAssetAtPath(MaterialsPath) != null) AssetDatabase.DeleteAsset(MaterialsPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        bool first = true;
        Material Make(string name, Color color, float smoothness = 0.2f)
        {
            Material material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (first) AssetDatabase.CreateAsset(material, MaterialsPath);
            else AssetDatabase.AddObjectToAsset(material, MaterialsPath);
            first = false;
            return material;
        }

        Mats result = new Mats
        {
            grass = Make("Grass", new Color(0.36f, 0.68f, 0.33f)),
            earth = Make("Earth", new Color(0.45f, 0.29f, 0.19f)),
            wood = Make("Wood", new Color(0.6f, 0.4f, 0.22f)),
            stone = Make("Stone", new Color(0.62f, 0.63f, 0.66f)),
            coin = Make("Coin Gold", new Color(1f, 0.76f, 0.12f), 0.7f),
            hazard = Make("Hazard Red", new Color(0.86f, 0.2f, 0.18f)),
            ice = Make("Ice", new Color(0.72f, 0.9f, 1f), 0.95f),
            mover = Make("Mover Blue", new Color(0.25f, 0.5f, 0.9f)),
            pad = Make("Pad Purple", new Color(0.55f, 0.3f, 0.85f)),
            padGlow = Make("Pad Glow", new Color(0.95f, 0.85f, 1f), 0.8f),
            flag = Make("Checkpoint Red", new Color(0.92f, 0.25f, 0.22f)),
            pole = Make("Pole", new Color(0.9f, 0.9f, 0.92f)),
            water = Make("Water", new Color(0.22f, 0.5f, 0.78f), 0.9f),
            exit = Make("Exit Cyan", new Color(0.17f, 0.85f, 0.75f), 0.6f),
            crumble = Make("Crumbling Sand", new Color(0.86f, 0.72f, 0.45f)),
        };
        AssetDatabase.SaveAssets();
        return result;
    }

    private static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static void SetBool(Object target, string property, bool value)
    {
        SerializedObject data = new SerializedObject(target);
        data.FindProperty(property).boolValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayerMask(Object target, string property, int mask)
    {
        SerializedObject data = new SerializedObject(target);
        data.FindProperty(property).intValue = mask;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetReference(Object target, string property, Object value)
    {
        SerializedObject data = new SerializedObject(target);
        data.FindProperty(property).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
