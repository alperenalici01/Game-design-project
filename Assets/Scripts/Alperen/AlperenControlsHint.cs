using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// the W A S D / SPACE panel on the left: every key turns green once you press it,
// and when all of them are green the panel fades away (and stays away after Play again).
// The caps show the keys chosen in Settings > Controls.
[RequireComponent(typeof(CanvasGroup))]
public class AlperenControlsHint : MonoBehaviour
{
    [SerializeField] private Image keyW;
    [SerializeField] private Image keyA;
    [SerializeField] private Image keyS;
    [SerializeField] private Image keyD;
    [SerializeField] private Image keySpace;
    [SerializeField] private Color doneColor = new Color(0.3f, 0.85f, 0.35f);
    [SerializeField] private float fadeDelay = 0.5f;
    [SerializeField] private float fadeTime = 0.6f;

    private static bool finishedThisSession;

    private CanvasGroup group;
    private bool w, a, s, d, space;
    private float doneTimer = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        finishedThisSession = false;
    }

    private ButtonControl upKey, leftKey, downKey, rightKey, jumpKey;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (finishedThisSession) gameObject.SetActive(false);
    }

    void OnEnable()
    {
        upKey = Bound(keyW, "Move", "up");
        leftKey = Bound(keyA, "Move", "left");
        downKey = Bound(keyS, "Move", "down");
        rightKey = Bound(keyD, "Move", "right");
        jumpKey = Bound(keySpace, "Jump", "");
    }

    // the key the player uses now, and its name on the cap
    private static ButtonControl Bound(Image cap, string action, string part)
    {
        TMP_Text label = cap != null ? cap.GetComponentInChildren<TMP_Text>(true) : null;
        if (label != null)
        {
            // long names ("LEFT SHIFT") shrink to fit the cap
            if (!label.enableAutoSizing) label.fontSizeMax = label.fontSize;   // never bigger than the cap's own size
            label.fontSizeMin = 12f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = "<b>" + GameSettings.KeyName(action, part) + "</b>";
        }
        return GameSettings.KeyControl(action, part);
    }

    private static bool Held(ButtonControl key)
    {
        return key != null && key.isPressed;
    }

    void Update()
    {
        if (doneTimer >= 0f)
        {
            doneTimer += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01((doneTimer - fadeDelay) / fadeTime);
            if (doneTimer >= fadeDelay + fadeTime) gameObject.SetActive(false);
            return;
        }

        // only count presses while actually playing (not the key that closes the start screen)
        if (!PressAnyKeyToStart.HasStarted || Time.timeScale == 0f) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Mark(ref w, keyW, Held(upKey) || keyboard.upArrowKey.isPressed);
        Mark(ref a, keyA, Held(leftKey) || keyboard.leftArrowKey.isPressed);
        Mark(ref s, keyS, Held(downKey) || keyboard.downArrowKey.isPressed);
        Mark(ref d, keyD, Held(rightKey) || keyboard.rightArrowKey.isPressed);
        Mark(ref space, keySpace, Held(jumpKey));

        if (w && a && s && d && space)
        {
            finishedThisSession = true;
            doneTimer = 0f;
        }
    }

    private void Mark(ref bool done, Image cap, bool pressed)
    {
        if (done || !pressed) return;
        done = true;
        if (cap != null) cap.color = doneColor;
    }
}
