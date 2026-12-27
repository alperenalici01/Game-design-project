using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

// Settings that live for the whole game: volume and key bindings.
// They are loaded before the first scene, so every level uses them, also without the main menu.
public static class GameSettings
{
    // "music" and "sfx" are the same keys VolumeSettings uses: both screens share the values
    private const string MasterKey = "master";
    private const string MusicKey = "music";
    private const string SfxKey = "sfx";
    private const string BindingsKey = "bindings";

    public const float DefaultVolume = 0.8f;

    // the keys the settings screen can change: action name + composite part ("" = a plain button)
    public static readonly (string action, string part, string label)[] Rebindable =
    {
        ("Move", "up", "İLERİ"),
        ("Move", "down", "GERİ"),
        ("Move", "left", "SOL"),
        ("Move", "right", "SAĞ"),
        ("Jump", "", "ZIPLA"),
        ("Interact", "", "KARGO BIRAK"),
    };

    public static float Master => PlayerPrefs.GetFloat(MasterKey, 1f);
    public static float Music => PlayerPrefs.GetFloat(MusicKey, DefaultVolume);
    public static float Sfx => PlayerPrefs.GetFloat(SfxKey, DefaultVolume);

    public static InputActionAsset Actions => InputSystem.actions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        AudioListener.volume = Master;
        LoadBindings();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // ------------------------------------------------------------------ volume

    public static void SetMaster(float value)
    {
        PlayerPrefs.SetFloat(MasterKey, value);
        AudioListener.volume = value;   // works in every scene, mixer or not
    }

    public static void SetMusic(float value)
    {
        PlayerPrefs.SetFloat(MusicKey, value);
        ApplyToSceneMixers();
    }

    public static void SetSfx(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, value);
        ApplyToSceneMixers();
    }

    public static void Apply(AudioMixer mixer)
    {
        if (mixer == null) return;
        mixer.SetFloat("MusicVolume", ToDecibels(Music));
        mixer.SetFloat("SfxVolume", ToDecibels(Sfx));
    }

    // every mixer that a sound in the open scenes plays through
    public static void ApplyToSceneMixers()
    {
        AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
        foreach (AudioSource source in sources)
        {
            if (source.outputAudioMixerGroup != null) Apply(source.outputAudioMixerGroup.audioMixer);
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToSceneMixers();
    }

    private static float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }

    // ------------------------------------------------------------------ key bindings

    // the keyboard binding of an action (part = "up"/"down"/... inside the WASD composite, "" for a button)
    public static int FindKeyboardBinding(InputAction action, string part)
    {
        if (action == null) return -1;
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            bool wantPart = !string.IsNullOrEmpty(part);
            if (wantPart && (!binding.isPartOfComposite || binding.name != part)) continue;
            if (!wantPart && (binding.isComposite || binding.isPartOfComposite)) continue;
            if (binding.path != null && binding.path.StartsWith("<Keyboard>/")) return i;
        }
        return -1;
    }

    public static InputAction FindAction(string actionName)
    {
        return Actions != null ? Actions.FindAction(actionName) : null;
    }

    // what to write on a key cap, e.g. "W" or "SPACE"
    public static string KeyName(string actionName, string part)
    {
        InputAction action = FindAction(actionName);
        int index = FindKeyboardBinding(action, part);
        if (index < 0) return "-";
        string name = action.GetBindingDisplayString(index, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        return string.IsNullOrEmpty(name) ? "-" : name.ToUpperInvariant();
    }

    // the key that is bound right now (null if none): for scripts that check a key by hand
    public static ButtonControl KeyControl(string actionName, string part)
    {
        InputAction action = FindAction(actionName);
        int index = FindKeyboardBinding(action, part);
        if (index < 0) return null;
        return InputSystem.FindControl(action.bindings[index].effectivePath) as ButtonControl;
    }

    // a key was given to one action: if another changeable action had it, that one gets the old key
    public static void SwapIfTaken(InputAction changed, int changedIndex, string oldPath)
    {
        string newPath = changed.bindings[changedIndex].effectivePath;
        foreach (var entry in Rebindable)
        {
            InputAction other = FindAction(entry.action);
            int index = FindKeyboardBinding(other, entry.part);
            if (index < 0 || (other == changed && index == changedIndex)) continue;
            if (other.bindings[index].effectivePath == newPath)
                other.ApplyBindingOverride(index, oldPath);
        }
    }

    public static void SaveBindings()
    {
        if (Actions == null) return;
        PlayerPrefs.SetString(BindingsKey, Actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    public static void ResetBindings()
    {
        if (Actions == null) return;
        Actions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(BindingsKey);
        PlayerPrefs.Save();
    }

    private static void LoadBindings()
    {
        if (Actions == null) return;
        string json = PlayerPrefs.GetString(BindingsKey, "");
        if (!string.IsNullOrEmpty(json)) Actions.LoadBindingOverridesFromJson(json);
    }
}
