using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > Build Main Menu Scene: the game's first screen.
// Behind the menu: a floating meadow island from the levels (cargo boxes, coins, a jump pad, a turtle),
// a lake with mountains, clouds; the camera circles it slowly.
// In front: Continue / Play (3 save slots) / Settings (sound + keys) / Quit,
// in the same navy-and-gold look as the level screens.
public static class BuildMainMenuScene
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string MaterialsPath = "Assets/Scenes/MainMenuMaterials.asset";
    private const string ArtFolder = "Assets/Art/Menu";
    private const string GradientPath = ArtFolder + "/MenuGradient.png";
    private const string MixerPath = "Assets/GameMixer.mixer";
    private const string MusicPath = "Assets/Audio 1/W10_Sounds/music_loop.wav";
    private const string ClickPath = "Assets/Audio/pickup.wav";
    private const string Nature = "Assets/ProjectPrefab/Mertcan/Low Poly Nature Pack Lite/Prefabs/";
    private const string Ilteris = "Assets/ProjectPrefab/Ilteris/";
    private const string Tunahan = "Assets/ProjectPrefab/Tunahan/";
    private const string CargoPath = "Assets/Cargo.prefab";

    // change the name here
    private const string GameTitle = "KARGO\nKOŞUSU";
    private const string Tagline = "Paketi kap, parkuru aş, zamanında teslim et!";

    // the level screens' colours
    private static readonly Color Navy = new Color(0.05f, 0.08f, 0.15f);
    private static readonly Color NavyLight = new Color(0.16f, 0.21f, 0.33f);
    private static readonly Color NavyHover = new Color(0.24f, 0.31f, 0.47f);
    private static readonly Color Gold = new Color(1f, 0.76f, 0.2f);
    private static readonly Color GoldHover = new Color(1f, 0.87f, 0.45f);
    private static readonly Color GoldDark = new Color(0.62f, 0.36f, 0.06f);
    private static readonly Color Ink = new Color(0.12f, 0.1f, 0.08f);
    private static readonly Color Red = new Color(0.78f, 0.22f, 0.2f);
    private static readonly Color RedHover = new Color(0.93f, 0.33f, 0.28f);
    private static readonly Color Muted = new Color(0.6f, 0.66f, 0.77f);
    private static readonly Color Sky = new Color(0.62f, 0.8f, 0.95f);

    private class Mats { public Material grass, earth, rock, water, wood, pad, padGlow, zone, flag, pole, cardboard, coin; }

    private static Mats m;
    private static Transform decor;
    private static Sprite rounded, knob, gradient;
    private static TMP_FontAsset font;
    private static Material shadowMaterial;
    private static readonly Dictionary<Material, Material> urpCopies = new Dictionary<Material, Material>();

    [MenuItem("Tools/Build Main Menu Scene")]
    public static void Build()
    {
        urpCopies.Clear();
        m = CreateMaterials();
        rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gradient = CreateGradientSprite();
        font = TMP_Settings.defaultFontAsset;
        shadowMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Drop Shadow.mat");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.72f, 0.78f, 0.86f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Sky;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 240f;

        decor = new GameObject("Island").transform;
        CreateCameraAndLight();
        CreateIsland();

        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        MainMenu menu = new GameObject("Main Menu").AddComponent<MainMenu>();
        CreateAudio(menu, mixer);
        CreateUserInterface(menu);

        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Built the main menu at " + ScenePath + " (first scene in the build list).");
    }

    // ------------------------------------------------------------------ 3D background

    private static void CreateCameraAndLight()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Sky;
        camera.fieldOfView = 50f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 500f;
        cameraObject.transform.position = new Vector3(-6f, 6f, -15f);
        cameraObject.transform.LookAt(new Vector3(0f, 1.5f, 0f));
        cameraObject.AddComponent<MenuCameraOrbit>().Place(0f);   // the editor shows the first frame

        GameObject sunlight = new GameObject("Directional Light", typeof(Light));
        sunlight.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        Light sun = sunlight.GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.93f, 0.78f);
        sun.shadows = LightShadows.Soft;
    }

    private static void CreateIsland()
    {
        System.Random random = new System.Random(7);
        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        // the floating meadow: grass cap, earth body getting narrower downwards
        Box("Grass", new Vector3(0f, -0.2f, 0f), new Vector3(14f, 0.4f, 12f), m.grass, decor);
        Box("Earth 1", new Vector3(0f, -1.4f, 0f), new Vector3(13.4f, 2f, 11.4f), m.earth, decor);
        Box("Earth 2", new Vector3(0.4f, -3f, -0.3f), new Vector3(10f, 1.4f, 8.6f), m.earth, decor);
        Box("Earth 3", new Vector3(0.8f, -4.2f, -0.5f), new Vector3(6f, 1.2f, 5f), m.rock, decor);
        Box("Earth 4", new Vector3(1.1f, -5.1f, -0.6f), new Vector3(2.6f, 1f, 2.2f), m.rock, decor);

        // the lake far below, mountains around it
        Box("Water", new Vector3(0f, -9f, 0f), new Vector3(600f, 0.2f, 600f), m.water, decor);
        Transform far = Group("Mountains", decor);
        for (int i = 0; i < 14; i++)
        {
            float angle = (i + Range(-0.3f, 0.3f)) / 14f * Mathf.PI * 2f;
            float distance = Range(120f, 170f);
            Prop(Nature + "mountain.prefab", new Vector3(Mathf.Cos(angle) * distance, -9f, Mathf.Sin(angle) * distance),
                Range(22f, 40f), Range(0f, 360f), far);
        }

        // trees and bushes along the back and the sides
        Transform plants = Group("Plants", decor);
        Prop(Nature + "tree01.prefab", new Vector3(-5f, 0f, 3.8f), 5.2f, 20f, plants);
        Prop(Nature + "pine.prefab", new Vector3(-3.2f, 0f, 4.6f), 6.2f, 0f, plants);
        Prop(Nature + "tree01.prefab", new Vector3(5.2f, 0f, 4.2f), 4.6f, 140f, plants);
        Prop(Nature + "pine.prefab", new Vector3(5.6f, 0f, -3.6f), 5.4f, 60f, plants);
        Prop(Nature + "bush.prefab", new Vector3(-5.6f, 0f, -1f), 1.1f, 0f, plants);
        Prop(Nature + "bush_berries_red.prefab", new Vector3(3.6f, 0f, 4.8f), 1f, 90f, plants);
        Prop(Nature + "bush.prefab", new Vector3(6f, 0f, 1f), 1f, 200f, plants);
        Prop(Nature + "rock_big.prefab", new Vector3(-5.4f, 0f, -4.4f), 1.4f, 30f, plants);
        Prop(Nature + "rock.prefab", new Vector3(4.2f, 0f, -4.8f), 0.6f, 0f, plants);
        Prop(Nature + "log.prefab", new Vector3(-1.5f, 0f, 4.8f), 0.6f, 80f, plants);
        Prop(Nature + "mushroom01_red.prefab", new Vector3(-4.2f, 0f, 2.4f), 0.5f, 0f, plants);
        Prop(Nature + "mushroom02_red.prefab", new Vector3(4.6f, 0f, 3f), 0.4f, 0f, plants);
        string[] flowers = { "flower_orange.prefab", "flower_pink.prefab", "flower_yellow.prefab" };
        for (int i = 0; i < 14; i++)
        {
            Vector3 spot = new Vector3(Range(-6.4f, 6.4f), 0f, Range(-5.4f, 5.4f));
            if (Mathf.Abs(spot.x) < 3.5f && Mathf.Abs(spot.z) < 3.5f) continue;   // keep the middle free
            Prop(Nature + flowers[i % flowers.Length], spot, Range(0.3f, 0.5f), Range(0f, 360f), plants);
        }
        for (int i = 0; i < 10; i++)
        {
            Vector3 spot = new Vector3(Range(-6.5f, 6.5f), 0f, Range(-5.5f, 5.5f));
            Prop(Nature + "grass01.prefab", spot, Range(0.25f, 0.4f), Range(0f, 360f), plants);
        }
        Transform fence = Group("Fence", decor);
        for (int i = 0; i < 4; i++)
            Prop(Nature + "fence.prefab", new Vector3(-6.6f, 0f, -3f + i * 1.9f), 0.9f, 90f, fence);

        // what the game is about: cargo waiting to be delivered
        Transform cargo = Group("Cargo", decor);
        Cargo(new Vector3(-1.6f, 0f, 0.6f), 1f, 12f, cargo);
        Cargo(new Vector3(-0.5f, 0f, 0.9f), 1f, -8f, cargo);
        Cargo(new Vector3(-1.05f, 1f, 0.75f), 0.9f, 25f, cargo);
        Cargo(new Vector3(-2.5f, 0f, -0.6f), 0.75f, 40f, cargo);

        // the green delivery zone and the jump pad
        Cylinder("Delivery Zone", new Vector3(2.4f, 0.03f, -1.6f), new Vector3(2.6f, 0.03f, 2.6f), m.zone, decor);
        Cylinder("Delivery Ring", new Vector3(2.4f, 0.02f, -1.6f), new Vector3(3f, 0.02f, 3f), m.wood, decor);
        Cylinder("Jump Pad", new Vector3(-3.4f, 0.12f, -3f), new Vector3(1.4f, 0.12f, 1.4f), m.pad, decor);
        Cylinder("Jump Pad Glow", new Vector3(-3.4f, 0.26f, -3f), new Vector3(1f, 0.03f, 1f), m.padGlow, decor);

        // a checkpoint flag
        Transform flag = Group("Checkpoint", decor);
        Cylinder("Pole", new Vector3(3.8f, 1.5f, 2.2f), new Vector3(0.12f, 1.5f, 0.12f), m.pole, flag);
        Box("Flag", new Vector3(4.35f, 2.6f, 2.2f), new Vector3(1f, 0.6f, 0.06f), m.flag, flag);

        // coins in an arc over the delivery zone
        Transform coins = Group("Coins", decor);
        for (int i = 0; i < 5; i++)
        {
            float t = i / 4f;
            Vector3 spot = new Vector3(Mathf.Lerp(-0.4f, 4.6f, t), 1.4f + Mathf.Sin(t * Mathf.PI) * 1.4f, Mathf.Lerp(-3.6f, 0.6f, t));
            GameObject coin = Prop(Tunahan + "coin.prefab", spot, 0.7f, 0f, coins);
            Paint(coin, m.coin);
            Float(coin, 120f, 0.15f, 2f);
        }

        // a turtle on patrol (standing still for the photo)
        GameObject turtle = Prop(Ilteris + "PF_TurtlePatrol.prefab", new Vector3(1f, 0f, 3f), 1.1f, 200f, decor);
        if (turtle != null) foreach (Animator animator in turtle.GetComponentsInChildren<Animator>()) animator.applyRootMotion = false;

        // two small floating islands
        SmallIsland(new Vector3(-12f, 1.5f, 6f), 3.4f, Nature + "pine.prefab", random);
        SmallIsland(new Vector3(11f, 3.2f, 7f), 2.8f, Nature + "tree01.prefab", random);
        SmallIsland(new Vector3(9f, -1.8f, -9f), 2.4f, null, random);

        // clouds
        Transform clouds = Group("Clouds", decor);
        string[] cloudModels = { "Cloud_1.fbx", "Cloud_2.fbx", "Cloud_3.fbx" };
        for (int i = 0; i < 9; i++)
        {
            float angle = i / 9f * Mathf.PI * 2f + Range(-0.2f, 0.2f);
            float distance = Range(20f, 38f);
            Vector3 spot = new Vector3(Mathf.Cos(angle) * distance, Range(9f, 16f), Mathf.Sin(angle) * distance);
            GameObject cloud = Prop(Ilteris + cloudModels[i % 3], spot, Range(2f, 3.5f), Range(0f, 360f), clouds);
            Float(cloud, 0f, 0.4f, Range(0.3f, 0.6f));
        }
    }

    private static void SmallIsland(Vector3 top, float size, string treePath, System.Random random)
    {
        Transform island = Group("Small Island", decor);
        island.position = top;
        Box("Grass", top + Vector3.down * 0.15f, new Vector3(size, 0.3f, size), m.grass, island);
        Box("Earth", top + Vector3.down * 0.9f, new Vector3(size * 0.9f, 1.2f, size * 0.9f), m.earth, island);
        Box("Rock", top + Vector3.down * 1.9f, new Vector3(size * 0.5f, 0.8f, size * 0.5f), m.rock, island);
        if (treePath != null) Prop(treePath, top + new Vector3(0.3f, 0f, 0.2f), size * 1.3f, (float)random.NextDouble() * 360f, island);
        else Cargo(top, 0.9f, 30f, island);
        Prop(Nature + "bush.prefab", top + new Vector3(-size * 0.3f, 0f, -size * 0.25f), 0.7f, 0f, island);

        // the whole island drifts up and down
        MenuFloat drift = island.gameObject.AddComponent<MenuFloat>();
        SerializedObject data = new SerializedObject(drift);
        data.FindProperty("bobHeight").floatValue = 0.35f;
        data.FindProperty("bobSpeed").floatValue = 0.5f + (float)random.NextDouble() * 0.3f;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Cargo(Vector3 surface, float height, float yaw, Transform parent)
    {
        GameObject box = Prop(CargoPath, surface, height, yaw, parent);
        if (box == null) Box("Cargo", surface + Vector3.up * height * 0.5f, Vector3.one * height, m.cardboard, parent);
        else Paint(box, m.cardboard);   // the level colours cargo by its type at runtime; here it is plain cardboard
    }

    private static void Paint(GameObject target, Material material)
    {
        if (target == null) return;
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
    }

    private static void Float(GameObject target, float spin, float height, float speed)
    {
        if (target == null) return;
        MenuFloat motion = target.AddComponent<MenuFloat>();
        SerializedObject data = new SerializedObject(motion);
        data.FindProperty("degreesPerSecond").floatValue = spin;
        data.FindProperty("bobHeight").floatValue = height;
        data.FindProperty("bobSpeed").floatValue = speed;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ sound

    private static void CreateAudio(MainMenu menu, AudioMixer mixer)
    {
        GameObject audioObject = new GameObject("Menu Audio");
        AudioSource music = audioObject.AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0.6f;
        AudioSource ui = audioObject.AddComponent<AudioSource>();
        ui.playOnAwake = false;
        if (mixer != null)
        {
            music.outputAudioMixerGroup = mixer.FindMatchingGroups("Music").FirstOrDefault();
            ui.outputAudioMixerGroup = mixer.FindMatchingGroups("SFX").FirstOrDefault();
        }
        else Debug.LogWarning("Main menu: " + MixerPath + " not found, music and effects sliders only change the master volume.");

        SerializedObject data = new SerializedObject(menu);
        data.FindProperty("mixer").objectReferenceValue = mixer;
        data.FindProperty("musicSource").objectReferenceValue = music;
        data.FindProperty("uiSource").objectReferenceValue = ui;
        data.FindProperty("clickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath);
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ menu UI

    private static void CreateUserInterface(MainMenu menu)
    {
        GameObject canvasObject = new GameObject("Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // navy shade on the left half, fading out towards the island
        Image shade = Rect("Left Shade", root, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1250f, 0f)).gameObject.AddComponent<Image>();
        shade.sprite = gradient;
        shade.color = Navy;
        shade.raycastTarget = false;

        Text("Version", root, "v0.1", 24f, Muted, TextAlignmentOptions.BottomRight,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-300f, 20f), new Vector2(-30f, 60f));

        SerializedObject data = new SerializedObject(menu);
        CreateMainScreen(root, data);
        CreateSlotsScreen(root, data, menu);
        CreateSettingsScreen(root, data);

        // black cover for fading between scenes
        RectTransform faderRect = Rect("Fader", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image black = faderRect.gameObject.AddComponent<Image>();
        black.color = new Color(0.02f, 0.03f, 0.06f);
        CanvasGroup fader = faderRect.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 0f;              // clear while editing; MainMenu fades in from black on play
        fader.blocksRaycasts = false;
        TMP_Text loading = Text("Loading", faderRect, "", 40f, Gold, TextAlignmentOptions.BottomRight,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-600f, 40f), new Vector2(-60f, 110f));
        data.FindProperty("fader").objectReferenceValue = fader;
        data.FindProperty("faderText").objectReferenceValue = loading;

        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static CanvasGroup MakeScreen(string name, Transform root)
    {
        RectTransform rect = Rect(name, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return rect.gameObject.AddComponent<CanvasGroup>();
    }

    private static void ScreenTitle(Transform screen, string text)
    {
        Text("Title", screen, "<b>" + text + "</b>", 84f, Gold, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -190f), new Vector2(1100f, -70f), true);
        Image line = Rect("Underline", screen, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(112f, -200f), new Vector2(232f, -192f))
            .gameObject.AddComponent<Image>();
        line.sprite = rounded;
        line.type = Image.Type.Sliced;
        line.color = Gold;
    }

    private static void CreateMainScreen(Transform root, SerializedObject data)
    {
        CanvasGroup screen = MakeScreen("Main Screen", root);
        Transform s = screen.transform;

        // chunky two-layer title: a dark copy a little lower makes it look carved
        Text("Title Depth", s, "<b>" + GameTitle + "</b>", 150f, GoldDark, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(106f, -450f), new Vector2(1100f, -88f)).lineSpacing = -18f;
        TMP_Text title = Text("Title", s, "<b>" + GameTitle + "</b>", 150f, Gold, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -440f), new Vector2(1100f, -78f), true);
        title.lineSpacing = -18f;
        Float(title.gameObject, 0f, 6f, 1.2f);
        Text("Tagline", s, Tagline, 34f, Color.white, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -510f), new Vector2(1000f, -455f), true);

        RectTransform column = Rect("Buttons", s, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        column.pivot = new Vector2(0f, 1f);
        column.anchoredPosition = new Vector2(110f, -560f);
        column.sizeDelta = new Vector2(480f, 420f);
        VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        Button continueButton = MenuButton("Continue Button", column, "DEVAM ET", Vector2.zero, new Vector2(480f, 104f), Gold, GoldHover, Ink, Ink, 46f);
        // small line under the label: which slot / level
        RectTransform label = (RectTransform)continueButton.transform.Find("Label");
        label.offsetMin = new Vector2(0f, 30f);
        TMP_Text info = Text("Info", continueButton.transform, "", 24f, new Color(0.3f, 0.2f, 0.08f), TextAlignmentOptions.Center,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 42f));
        Button play = MenuButton("Play Button", column, "OYNA", Vector2.zero, new Vector2(480f, 84f), Gold, GoldHover, Ink, Ink, 46f);
        Button settings = MenuButton("Settings Button", column, "AYARLAR", Vector2.zero, new Vector2(480f, 84f), NavyLight, NavyHover, Color.white, Gold, 42f);
        Button quit = MenuButton("Quit Button", column, "ÇIKIŞ", Vector2.zero, new Vector2(480f, 84f), NavyLight, Red, Color.white, Color.white, 42f);

        Text("Hint", s, "Fare, klavye veya gamepad ile seç   •   ESC: geri", 24f, Muted, TextAlignmentOptions.BottomLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 24f), new Vector2(1100f, 64f));

        data.FindProperty("mainScreen").objectReferenceValue = screen;
        data.FindProperty("continueButton").objectReferenceValue = continueButton;
        data.FindProperty("continueInfo").objectReferenceValue = info;
        data.FindProperty("playButton").objectReferenceValue = play;
        data.FindProperty("settingsButton").objectReferenceValue = settings;
        data.FindProperty("quitButton").objectReferenceValue = quit;
    }

    private static void CreateSlotsScreen(Transform root, SerializedObject data, MainMenu menu)
    {
        CanvasGroup screen = MakeScreen("Slots Screen", root);
        Transform s = screen.transform;
        ScreenTitle(s, "KAYITLAR");
        Text("Subtitle", s, "Bir kayıt seç: devam et ya da yeni bir oyuna başla.", 30f, Muted, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -270f), new Vector2(1100f, -220f));

        SerializedProperty slots = data.FindProperty("slots");
        slots.arraySize = SaveSystem.SlotCount;
        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            SaveSlotCard card = SlotCard(s, i, new Vector2(110f, -300f - i * 210f), menu);
            slots.GetArrayElementAtIndex(i).objectReferenceValue = card;
        }

        Button back = MenuButton("Back Button", s, "GERİ", new Vector2(110f, -950f), new Vector2(260f, 76f), NavyLight, NavyHover, Color.white, Gold, 36f);
        screen.gameObject.SetActive(false);
        data.FindProperty("slotsScreen").objectReferenceValue = screen;
        data.FindProperty("slotsBackButton").objectReferenceValue = back;
    }

    private static SaveSlotCard SlotCard(Transform parent, int slot, Vector2 topLeft, MainMenu menu)
    {
        RectTransform rect = Rect("Slot " + (slot + 1), parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = new Vector2(940f, 190f);
        Image background = rect.gameObject.AddComponent<Image>();
        background.sprite = rounded;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.1f, 0.15f, 0.26f, 0.95f);

        // gold stripe on the left
        Image stripe = Rect("Stripe", rect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 10f), new Vector2(10f, -10f)).gameObject.AddComponent<Image>();
        stripe.color = Gold;

        TMP_Text title = Text("Title", rect, "<b>KAYIT " + (slot + 1) + "</b>", 40f, Gold, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -66f), new Vector2(400f, -14f));
        TMP_Text info = Text("Info", rect, "", 32f, Color.white, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(34f, 10f), new Vector2(-290f, -68f));

        Button play = MenuButton("Play Button", rect, "YENİ OYUN", Vector2.zero, new Vector2(240f, 74f), Gold, GoldHover, Ink, Ink, 34f);
        Anchor(play, new Vector2(1f, 1f), new Vector2(-24f, -22f));
        Button fresh = MenuButton("New Button", rect, "BAŞTAN", Vector2.zero, new Vector2(170f, 56f), NavyLight, NavyHover, Color.white, Gold, 24f);
        Anchor(fresh, new Vector2(1f, 0f), new Vector2(-186f, 22f));
        Button delete = MenuButton("Delete Button", rect, "SİL", Vector2.zero, new Vector2(150f, 56f), new Color(0.45f, 0.14f, 0.14f), RedHover, Color.white, Color.white, 24f);
        Anchor(delete, new Vector2(1f, 0f), new Vector2(-24f, 22f));

        SaveSlotCard card = rect.gameObject.AddComponent<SaveSlotCard>();
        SerializedObject data = new SerializedObject(card);
        data.FindProperty("slot").intValue = slot;
        data.FindProperty("menu").objectReferenceValue = menu;
        data.FindProperty("titleText").objectReferenceValue = title;
        data.FindProperty("infoText").objectReferenceValue = info;
        data.FindProperty("playButton").objectReferenceValue = play;
        data.FindProperty("playLabel").objectReferenceValue = play.GetComponentInChildren<TMP_Text>();
        data.FindProperty("newButton").objectReferenceValue = fresh;
        data.FindProperty("deleteButton").objectReferenceValue = delete;
        data.FindProperty("deleteLabel").objectReferenceValue = delete.GetComponentInChildren<TMP_Text>();
        data.FindProperty("background").objectReferenceValue = background;
        data.ApplyModifiedPropertiesWithoutUndo();
        return card;
    }

    private static void CreateSettingsScreen(Transform root, SerializedObject data)
    {
        CanvasGroup screen = MakeScreen("Settings Screen", root);
        Transform s = screen.transform;
        ScreenTitle(s, "AYARLAR");

        Button soundTab = MenuButton("Sound Tab", s, "SES", new Vector2(110f, -240f), new Vector2(280f, 72f), NavyLight, NavyLight, Color.white, Color.white, 34f, false);
        soundTab.GetComponent<Image>().color = Gold;
        soundTab.GetComponentInChildren<TMP_Text>().color = Ink;
        Button controlsTab = MenuButton("Controls Tab", s, "KONTROLLER", new Vector2(404f, -240f), new Vector2(320f, 72f), NavyLight, NavyLight, Color.white, Color.white, 34f, false);

        RectTransform page = Rect("Page", s, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        page.pivot = new Vector2(0f, 1f);
        page.anchoredPosition = new Vector2(110f, -330f);
        page.sizeDelta = new Vector2(940f, 590f);
        Image pageImage = page.gameObject.AddComponent<Image>();
        pageImage.sprite = rounded;
        pageImage.type = Image.Type.Sliced;
        pageImage.color = new Color(0.08f, 0.12f, 0.21f, 0.92f);

        // sound
        RectTransform sound = Rect("Sound Page", page, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        (Slider master, TMP_Text masterValue) = VolumeRow(sound, "GENEL SES", -70f);
        (Slider music, TMP_Text musicValue) = VolumeRow(sound, "MÜZİK", -200f);
        (Slider sfx, TMP_Text sfxValue) = VolumeRow(sound, "EFEKTLER", -330f);
        Text("Note", sound, "Ayarlar otomatik kaydedilir ve tüm bölümlerde geçerlidir.", 26f, Muted, TextAlignmentOptions.BottomLeft,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(50f, 30f), new Vector2(-50f, 80f));

        // controls
        RectTransform controls = Rect("Controls Page", page, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        float y = -30f;
        foreach (var entry in GameSettings.Rebindable)
        {
            KeyRow(controls, entry.action, entry.part, entry.label, y);
            y -= 64f;
        }
        Text("Note", controls, "Tuşa tıkla, yeni tuşa bas (ESC: iptal).\nDolu bir tuş seçersen iki tuş yer değiştirir.", 24f, Muted, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(50f, y - 76f), new Vector2(-50f, y - 6f));
        Button reset = MenuButton("Reset Keys Button", controls, "VARSAYILANA DÖN", Vector2.zero, new Vector2(330f, 64f), NavyLight, NavyHover, Color.white, Gold, 28f);
        Anchor(reset, new Vector2(1f, 0f), new Vector2(-40f, 28f));
        controls.gameObject.SetActive(false);

        Button back = MenuButton("Back Button", s, "GERİ", new Vector2(110f, -950f), new Vector2(260f, 76f), NavyLight, NavyHover, Color.white, Gold, 36f);

        screen.gameObject.SetActive(false);
        data.FindProperty("settingsScreen").objectReferenceValue = screen;
        data.FindProperty("soundTab").objectReferenceValue = soundTab;
        data.FindProperty("controlsTab").objectReferenceValue = controlsTab;
        data.FindProperty("soundPage").objectReferenceValue = sound.gameObject;
        data.FindProperty("controlsPage").objectReferenceValue = controls.gameObject;
        data.FindProperty("masterSlider").objectReferenceValue = master;
        data.FindProperty("musicSlider").objectReferenceValue = music;
        data.FindProperty("sfxSlider").objectReferenceValue = sfx;
        data.FindProperty("masterValue").objectReferenceValue = masterValue;
        data.FindProperty("musicValue").objectReferenceValue = musicValue;
        data.FindProperty("sfxValue").objectReferenceValue = sfxValue;
        data.FindProperty("resetKeysButton").objectReferenceValue = reset;
        data.FindProperty("settingsBackButton").objectReferenceValue = back;
    }

    private static (Slider, TMP_Text) VolumeRow(Transform page, string label, float y)
    {
        Text(label + " Label", page, "<b>" + label + "</b>", 34f, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, y - 60f), new Vector2(330f, y));

        RectTransform rect = Rect(label + " Slider", page, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(330f, y - 48f), new Vector2(760f, y - 12f));
        Slider slider = rect.gameObject.AddComponent<Slider>();

        Image track = Rect("Background", rect, Vector2.zero, Vector2.one, new Vector2(0f, 8f), new Vector2(0f, -8f)).gameObject.AddComponent<Image>();
        track.sprite = rounded;
        track.type = Image.Type.Sliced;
        track.color = new Color(0.03f, 0.05f, 0.1f);

        RectTransform fillArea = Rect("Fill Area", rect, Vector2.zero, Vector2.one, new Vector2(4f, 10f), new Vector2(-4f, -10f));
        RectTransform fillRect = Rect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = rounded;
        fill.type = Image.Type.Sliced;
        fill.color = Gold;

        RectTransform handleArea = Rect("Handle Slide Area", rect, Vector2.zero, Vector2.one, new Vector2(18f, 0f), new Vector2(-18f, 0f));
        RectTransform handleRect = Rect("Handle", handleArea, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-22f, -6f), new Vector2(22f, 6f));
        Image handle = handleRect.gameObject.AddComponent<Image>();
        handle.sprite = knob;
        handle.color = Color.white;

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = GameSettings.DefaultVolume;
        ColorBlock colors = slider.colors;
        colors.highlightedColor = GoldHover;
        colors.selectedColor = GoldHover;
        colors.pressedColor = Gold;
        slider.colors = colors;

        TMP_Text value = Text(label + " Value", page, "%80", 34f, Gold, TextAlignmentOptions.MidlineRight,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(770f, y - 60f), new Vector2(890f, y));
        return (slider, value);
    }

    private static void KeyRow(Transform page, string action, string part, string label, float y)
    {
        RectTransform row = Rect(label + " Row", page, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, y - 56f), new Vector2(-40f, y));
        Image stripe = row.gameObject.AddComponent<Image>();
        stripe.sprite = rounded;
        stripe.type = Image.Type.Sliced;
        stripe.color = new Color(1f, 1f, 1f, 0.04f);
        stripe.raycastTarget = false;
        Text("Label", row, "<b>" + label + "</b>", 32f, Color.white, TextAlignmentOptions.MidlineLeft,
            Vector2.zero, Vector2.one, new Vector2(24f, 0f), new Vector2(-300f, 0f));

        // looks like the key caps on the level's controls panel
        Button key = MenuButton("Key Button", row, "-", Vector2.zero, new Vector2(240f, 52f),
            new Color(0.94f, 0.94f, 0.96f), GoldHover, new Color(0.1f, 0.1f, 0.15f), Ink, 28f);
        Anchor(key, new Vector2(1f, 0.5f), new Vector2(-12f, 0f));
        Shadow shadow = key.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(0f, -5f);

        KeyRebindRow rebind = row.gameObject.AddComponent<KeyRebindRow>();
        SerializedObject data = new SerializedObject(rebind);
        data.FindProperty("actionName").stringValue = action;
        data.FindProperty("compositePart").stringValue = part;
        data.FindProperty("keyButton").objectReferenceValue = key;
        data.FindProperty("keyText").objectReferenceValue = key.GetComponentInChildren<TMP_Text>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ UI building blocks

    private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static TMP_Text Text(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool dropShadow = false)
    {
        RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        if (dropShadow && shadowMaterial != null) tmp.fontSharedMaterial = shadowMaterial;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    // a rounded button; topLeft is measured from the screen's top-left corner
    private static Button MenuButton(string name, Transform parent, string label, Vector2 topLeft, Vector2 size,
        Color normal, Color hover, Color labelNormal, Color labelHover, float fontSize, bool fxColours = true)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = normal;
        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;   // MenuButtonFx does the hover look
        button.targetGraphic = image;
        TMP_Text text = Text("Label", rect, "<b>" + label + "</b>", fontSize, labelNormal, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        MenuButtonFx fx = rect.gameObject.AddComponent<MenuButtonFx>();
        if (fxColours)
        {
            SerializedObject data = new SerializedObject(fx);
            data.FindProperty("background").objectReferenceValue = image;
            data.FindProperty("normalColor").colorValue = normal;
            data.FindProperty("hoverColor").colorValue = hover;
            data.FindProperty("label").objectReferenceValue = text;
            data.FindProperty("labelNormal").colorValue = labelNormal;
            data.FindProperty("labelHover").colorValue = labelHover;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        return button;
    }

    // place a button relative to a corner of its parent (corner = anchor and pivot)
    private static void Anchor(Button button, Vector2 corner, Vector2 position)
    {
        RectTransform rect = (RectTransform)button.transform;
        Vector2 size = rect.sizeDelta;
        rect.anchorMin = rect.anchorMax = corner;
        rect.pivot = corner;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    // a horizontal fade: solid on the left, see-through on the right
    private static Sprite CreateGradientSprite()
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Art", "Menu");
        const int width = 256;
        Texture2D texture = new Texture2D(width, 4, TextureFormat.RGBA32, false);
        for (int x = 0; x < width; x++)
        {
            float t = x / (width - 1f);
            float alpha = t < 0.45f ? 0.86f : Mathf.Lerp(0.86f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f));
            for (int y = 0; y < 4; y++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        File.WriteAllBytes(GradientPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(GradientPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(GradientPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(GradientPath);
    }

    // ------------------------------------------------------------------ 3D building blocks

    private static GameObject Box(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.position = center;
        cube.transform.localScale = size;
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        return cube;
    }

    private static GameObject Cylinder(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.position = center;
        cylinder.transform.localScale = size;
        cylinder.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(cylinder.GetComponent<Collider>());
        return cylinder;
    }

    private static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    // a model standing on `surface`, scaled to `height`
    private static GameObject Prop(string assetPath, Vector3 surface, float height, float yaw, Transform parent)
    {
        GameObject model = Spawn(assetPath, parent);
        if (model == null) return null;
        model.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation;
        if (!TryBounds(model, out Bounds bounds) || bounds.size.y < 0.001f) return model;
        model.transform.localScale *= height / bounds.size.y;
        TryBounds(model, out bounds);
        model.transform.position += surface - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return model;
    }

    // only the looks of a team prefab: its scripts, colliders and physics are taken off
    private static GameObject Spawn(string assetPath, Transform parent)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null)
        {
            Debug.LogWarning("Main menu: could not load " + assetPath + " (skipped)");
            return null;
        }
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        if (PrefabUtility.IsPartOfPrefabInstance(model))
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = source.name;
        model.transform.SetParent(parent, false);
        model.transform.localPosition = Vector3.zero;

        // scripts first (some need the Rigidbody), a few passes for scripts that need each other
        for (int pass = 0; pass < 4; pass++)
            foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null) Object.DestroyImmediate(script);
        foreach (Joint joint in model.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(joint);
        foreach (Collider part in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(part);
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
        foreach (AudioSource sound in model.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(sound);
        UseUrpMaterials(model);
        return model;
    }

    // team assets on the built-in "Standard" shader render magenta in URP: give them URP copies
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

    private static Mats CreateMaterials()
    {
        if (AssetDatabase.LoadMainAssetAtPath(MaterialsPath) != null) AssetDatabase.DeleteAsset(MaterialsPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        bool first = true;
        Material Make(string name, Color color, float smoothness = 0.2f, bool glow = false)
        {
            Material material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (glow && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 0.6f);
            }
            if (first) AssetDatabase.CreateAsset(material, MaterialsPath);
            else AssetDatabase.AddObjectToAsset(material, MaterialsPath);
            first = false;
            return material;
        }

        Mats result = new Mats
        {
            grass = Make("Grass", new Color(0.36f, 0.68f, 0.33f)),
            earth = Make("Earth", new Color(0.45f, 0.29f, 0.19f)),
            rock = Make("Rock", new Color(0.5f, 0.47f, 0.45f)),
            water = Make("Water", new Color(0.22f, 0.5f, 0.78f), 0.9f),
            wood = Make("Wood", new Color(0.6f, 0.4f, 0.22f)),
            pad = Make("Pad Purple", new Color(0.55f, 0.3f, 0.85f)),
            padGlow = Make("Pad Glow", new Color(0.95f, 0.85f, 1f), 0.8f, true),
            zone = Make("Delivery Green", new Color(0.3f, 0.85f, 0.4f), 0.5f, true),
            flag = Make("Checkpoint Red", new Color(0.92f, 0.25f, 0.22f)),
            pole = Make("Pole", new Color(0.9f, 0.9f, 0.92f)),
            cardboard = Make("Cardboard", new Color(0.8f, 0.58f, 0.33f)),
            coin = Make("Coin Gold", new Color(1f, 0.76f, 0.12f), 0.7f, true),
        };
        AssetDatabase.SaveAssets();
        return result;
    }

    // MainMenu first, every other scene keeps its place after it
    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(scene => scene.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
