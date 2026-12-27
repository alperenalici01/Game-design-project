using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// one line on the Controls tab: "ZIPLA  [SPACE]". Click the key, press a new one; Esc cancels.
public class KeyRebindRow : MonoBehaviour
{
    [SerializeField] private string actionName = "Jump";
    [SerializeField] private string compositePart = "";   // "up" / "down" / "left" / "right" inside WASD, empty for a button
    [SerializeField] private Button keyButton;
    [SerializeField] private TMP_Text keyText;

    // true while any row waits for a key (and one frame after): the menu leaves Esc alone then
    public static bool Busy => rebinding || Time.frameCount - lastFinishFrame <= 1;
    public static event System.Action BindingsChanged;

    private static bool rebinding;
    private static int lastFinishFrame = -10;

    private InputActionRebindingExtensions.RebindingOperation operation;
    private bool waitingForRelease;

    void Awake()
    {
        if (keyButton != null) keyButton.onClick.AddListener(StartRebind);
    }

    void OnEnable()
    {
        BindingsChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        BindingsChanged -= Refresh;
        if (operation != null) operation.Cancel();
        else if (waitingForRelease)
        {
            // closed before the key came up: the coroutine is gone, so give the lock back here
            waitingForRelease = false;
            rebinding = false;
            lastFinishFrame = Time.frameCount;
            Refresh();
        }
    }

    public void Refresh()
    {
        if (keyText == null) return;
        keyText.text = GameSettings.KeyName(actionName, compositePart);
    }

    public static void NotifyChanged()
    {
        BindingsChanged?.Invoke();
    }

    private void StartRebind()
    {
        if (rebinding) return;
        InputAction action = GameSettings.FindAction(actionName);
        int index = GameSettings.FindKeyboardBinding(action, compositePart);
        if (index < 0) return;
        StartCoroutine(Rebind(action, index));
    }

    private IEnumerator Rebind(InputAction action, int index)
    {
        rebinding = true;
        keyText.text = "TUŞA BAS...";

        // the Enter / Space that pressed this button must not become the new key
        waitingForRelease = true;
        while (Keyboard.current != null && Keyboard.current.anyKey.isPressed) yield return null;
        waitingForRelease = false;

        string oldPath = action.bindings[index].effectivePath;
        bool wasEnabled = action.enabled;
        action.Disable();   // an action can only be rebound while it is off

        operation = action.PerformInteractiveRebinding(index)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(_ => Finish(action, index, oldPath, wasEnabled, true))
            .OnCancel(_ => Finish(action, index, oldPath, wasEnabled, false))
            .Start();
    }

    private void Finish(InputAction action, int index, string oldPath, bool wasEnabled, bool changed)
    {
        operation?.Dispose();
        operation = null;
        if (wasEnabled) action.Enable();

        if (changed)
        {
            GameSettings.SwapIfTaken(action, index, oldPath);
            GameSettings.SaveBindings();
        }

        rebinding = false;
        lastFinishFrame = Time.frameCount;
        NotifyChanged();
        Refresh();
    }
}
