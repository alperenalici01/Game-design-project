using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// the W A S D / SPACE panel on the left: every key turns green once you press it,
// and when all of them are green the panel fades away (and stays away after Play again)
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

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (finishedThisSession) gameObject.SetActive(false);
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

        Mark(ref w, keyW, keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed);
        Mark(ref a, keyA, keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
        Mark(ref s, keyS, keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
        Mark(ref d, keyD, keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
        Mark(ref space, keySpace, keyboard.spaceKey.isPressed);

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
