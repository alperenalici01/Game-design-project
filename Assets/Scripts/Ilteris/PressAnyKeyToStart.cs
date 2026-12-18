using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class PressAnyKeyToStart : MonoBehaviour
{
    public static bool HasStarted { get; private set; }

    [SerializeField] private GameObject startPanel;
    // true: the start screen appears only when the game first opens, not after Play again / reloads
    [SerializeField] private bool showOnlyOnce = false;

    private static bool startedOnce;

    // a fresh Play in the editor shows the start screen again (also without domain reload)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        startedOnce = false;
    }

    void Awake()
    {
        if (showOnlyOnce && startedOnce)
        {
            HasStarted = true;
            if (startPanel != null)
                startPanel.SetActive(false);
            return;
        }

        HasStarted = false;
        Time.timeScale = 0f;

        if (startPanel == null)
            startPanel = CreateStartPanel();
    }

    void Start()
    {
        // the LevelManager stops time in its Awake: run again if we skip the start screen
        if (HasStarted)
            Time.timeScale = 1f;
    }

    void Update()
    {
        if (HasStarted)
            return;

        if (WasAnyKeyPressed())
        {
            startedOnce = true;
            HasStarted = true;
            Time.timeScale = 1f;
            if (startPanel != null)
                startPanel.SetActive(false);
        }
    }

    private static bool WasAnyKeyPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        if (Mouse.current != null &&
            (Mouse.current.leftButton.wasPressedThisFrame ||
             Mouse.current.rightButton.wasPressedThisFrame ||
             Mouse.current.middleButton.wasPressedThisFrame))
            return true;

        if (Pen.current != null &&
            (Pen.current.tip.wasPressedThisFrame ||
             Pen.current.eraser.wasPressedThisFrame))
            return true;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonNorth.wasPressedThisFrame ||
                Gamepad.current.buttonSouth.wasPressedThisFrame ||
                Gamepad.current.buttonEast.wasPressedThisFrame ||
                Gamepad.current.buttonWest.wasPressedThisFrame ||
                Gamepad.current.startButton.wasPressedThisFrame ||
                Gamepad.current.selectButton.wasPressedThisFrame ||
                Gamepad.current.dpad.up.wasPressedThisFrame ||
                Gamepad.current.dpad.down.wasPressedThisFrame ||
                Gamepad.current.dpad.left.wasPressedThisFrame ||
                Gamepad.current.dpad.right.wasPressedThisFrame)
                return true;
        }

        return false;
    }

    private static GameObject CreateStartPanel()
    {
        GameObject canvasObject = new GameObject("Press Any Key Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("Press Any Key Panel");
        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image background = panel.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.82f);

        GameObject titleObject = new GameObject("Press Any Key Text");
        titleObject.transform.SetParent(panel.transform, false);
        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.35f);
        titleRect.anchorMax = new Vector2(0.9f, 0.65f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        TMP_Text title = titleObject.AddComponent<TextMeshProUGUI>();
        title.text = "OYUNA BASLAMAK ICIN HERHANGI BIR TUSA BAS";
        title.fontSize = 54f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = Color.white;
        title.textWrappingMode = TextWrappingModes.Normal;

        return panel;
    }
}
