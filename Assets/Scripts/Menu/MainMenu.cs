using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The main menu: Continue / Play (save slots) / Settings (sound + keys) / Quit.
// Tools > Build Main Menu Scene makes the scene and fills in every reference.
public class MainMenu : MonoBehaviour
{
    private static MainMenu instance;

    [Header("Screens")]
    [SerializeField] private CanvasGroup mainScreen;
    [SerializeField] private CanvasGroup slotsScreen;
    [SerializeField] private CanvasGroup settingsScreen;
    [SerializeField] private CanvasGroup fader;            // black, over everything: fades in and out
    [SerializeField] private TMP_Text faderText;

    [Header("Main screen")]
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueInfo;
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Save slots")]
    [SerializeField] private SaveSlotCard[] slots;
    [SerializeField] private Button slotsBackButton;

    [Header("Settings")]
    [SerializeField] private Button soundTab;
    [SerializeField] private Button controlsTab;
    [SerializeField] private GameObject soundPage;
    [SerializeField] private GameObject controlsPage;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text masterValue;
    [SerializeField] private TMP_Text musicValue;
    [SerializeField] private TMP_Text sfxValue;
    [SerializeField] private Button resetKeysButton;
    [SerializeField] private Button settingsBackButton;

    [Header("Look")]
    [SerializeField] private Color tabOnColor = new Color(1f, 0.76f, 0.2f);
    [SerializeField] private Color tabOffColor = new Color(0.16f, 0.21f, 0.33f);
    [SerializeField] private Color tabOnText = new Color(0.12f, 0.1f, 0.08f);
    [SerializeField] private Color tabOffText = Color.white;
    [SerializeField] private float screenFadeTime = 0.18f;
    [SerializeField] private float sceneFadeTime = 0.45f;

    [Header("Sound")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;

    private CanvasGroup current;
    private bool loading;
    private float lastHover;
    private float lastSfxPreview;
    private Coroutine screenFade;

    // ------------------------------------------------------------------ sounds (MenuButtonFx calls these)

    public static void PlayClick()
    {
        if (instance == null || instance.uiSource == null || instance.clickClip == null) return;
        instance.uiSource.pitch = 1f;
        instance.uiSource.PlayOneShot(instance.clickClip, 0.8f);
    }

    public static void PlayHover()
    {
        if (instance == null || instance.uiSource == null || instance.hoverClip == null) return;
        if (Time.unscaledTime - instance.lastHover < 0.06f || Time.unscaledTime < 0.5f) return;
        instance.lastHover = Time.unscaledTime;
        instance.uiSource.pitch = 1.6f;
        instance.uiSource.PlayOneShot(instance.hoverClip, 0.25f);
    }

    // ------------------------------------------------------------------ setup

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;   // a level may have left it stopped
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        continueButton.onClick.AddListener(ContinueLast);
        playButton.onClick.AddListener(() => Show(slotsScreen));
        settingsButton.onClick.AddListener(() => Show(settingsScreen));
        quitButton.onClick.AddListener(Quit);
        slotsBackButton.onClick.AddListener(Back);
        settingsBackButton.onClick.AddListener(Back);
        soundTab.onClick.AddListener(() => ShowSettingsPage(true));
        controlsTab.onClick.AddListener(() => ShowSettingsPage(false));
        resetKeysButton.onClick.AddListener(ResetKeys);

        masterSlider.SetValueWithoutNotify(GameSettings.Master);
        musicSlider.SetValueWithoutNotify(GameSettings.Music);
        sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
        masterSlider.onValueChanged.AddListener(OnMaster);
        musicSlider.onValueChanged.AddListener(OnMusic);
        sfxSlider.onValueChanged.AddListener(OnSfx);
        ShowVolumeTexts();
    }

    void Start()
    {
        GameSettings.Apply(mixer);
        if (musicSource != null && musicSource.clip != null) musicSource.Play();

        foreach (CanvasGroup screen in new[] { mainScreen, slotsScreen, settingsScreen }) Hide(screen);
        Show(mainScreen);
        if (fader != null) StartCoroutine(Fade(1f, 0f, sceneFadeTime));
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (loading || KeyRebindRow.Busy) return;

        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back && current != mainScreen) Back();

        // the mouse clicked on nothing: give the keyboard / gamepad a button again
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && current != null)
        {
            bool navigating = (Keyboard.current != null && (Keyboard.current.upArrowKey.wasPressedThisFrame ||
                               Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame))
                              || (Gamepad.current != null && Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.25f);
            if (navigating) Select(FirstButton(current));
        }
    }

    // ------------------------------------------------------------------ screens

    private void Show(CanvasGroup screen)
    {
        if (current != null && current != screen) Hide(current);
        current = screen;
        screen.gameObject.SetActive(true);

        if (screen == mainScreen) RefreshContinue();
        if (screen == slotsScreen) OnSlotsChanged();
        if (screen == settingsScreen) ShowSettingsPage(true);

        if (screenFade != null) StopCoroutine(screenFade);
        screenFade = StartCoroutine(FadeScreen(screen));
        Select(FirstButton(screen));
    }

    private static void Hide(CanvasGroup screen)
    {
        screen.alpha = 0f;
        screen.interactable = false;
        screen.blocksRaycasts = false;
        screen.gameObject.SetActive(false);
    }

    private IEnumerator FadeScreen(CanvasGroup screen)
    {
        RectTransform rect = (RectTransform)screen.transform;
        Vector2 home = rect.anchoredPosition;
        home.x = 0f;
        screen.interactable = true;
        screen.blocksRaycasts = true;
        for (float t = 0f; t < screenFadeTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / screenFadeTime);
            screen.alpha = k;
            rect.anchoredPosition = home + Vector2.right * (1f - k) * -40f;
            yield return null;
        }
        screen.alpha = 1f;
        rect.anchoredPosition = home;
    }

    private void Back()
    {
        Show(mainScreen);
    }

    private GameObject FirstButton(CanvasGroup screen)
    {
        if (screen == mainScreen) return continueButton.gameObject.activeSelf ? continueButton.gameObject : playButton.gameObject;
        if (screen == slotsScreen && slots.Length > 0) return slots[0].PlayButton.gameObject;
        if (screen == settingsScreen) return soundTab.gameObject;
        return null;
    }

    public void Select(GameObject target)
    {
        if (EventSystem.current == null || target == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(target);
    }

    // ------------------------------------------------------------------ main

    private void RefreshContinue()
    {
        int slot = SaveSystem.LastSlot;
        SaveData data = slot >= 0 ? SaveSystem.Load(slot) : null;
        continueButton.gameObject.SetActive(data != null);
        if (data != null && continueInfo != null)
            continueInfo.text = "Kayıt " + (slot + 1) + "  •  Bölüm " + Mathf.Min(data.level, Mathf.Max(1, SaveSystem.LevelCount));
    }

    private void ContinueLast()
    {
        int slot = SaveSystem.LastSlot;
        if (slot >= 0) ContinueSlot(slot);
    }

    private void Quit()
    {
        if (loading) return;
        StartCoroutine(QuitRoutine());
    }

    private IEnumerator QuitRoutine()
    {
        loading = true;
        if (faderText != null) faderText.text = "";
        yield return Fade(0f, 1f, sceneFadeTime);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------ save slots

    public void OnSlotsChanged()
    {
        foreach (SaveSlotCard card in slots) card.Refresh();
    }

    public void NewGameInSlot(int slot)
    {
        if (loading || !CanStart()) return;
        SaveSystem.NewGame(slot);
        LoadLevel(SaveSystem.Active.level);
    }

    public void ContinueSlot(int slot)
    {
        if (loading || !CanStart()) return;
        if (!SaveSystem.Continue(slot)) { OnSlotsChanged(); return; }
        LoadLevel(SaveSystem.Active.level);
    }

    private static bool CanStart()
    {
        if (SaveSystem.LevelCount > 0 && SaveSystem.MenuIsFirstScene) return true;
        Debug.LogWarning("Main menu: put MainMenu first in the scene list and at least one level after it (Tools > Build Main Menu Scene does this).");
        return false;
    }

    private void LoadLevel(int buildIndex)
    {
        StartCoroutine(LoadRoutine(buildIndex));
    }

    private IEnumerator LoadRoutine(int buildIndex)
    {
        loading = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (faderText != null) faderText.text = "YÜKLENİYOR...";
        float startVolume = musicSource != null ? musicSource.volume : 0f;

        for (float t = 0f; t < sceneFadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / sceneFadeTime;
            if (fader != null) fader.alpha = k;
            if (musicSource != null) musicSource.volume = startVolume * (1f - k);
            yield return null;
        }
        if (fader != null) fader.alpha = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    private IEnumerator Fade(float from, float to, float time)
    {
        if (fader == null) yield break;
        fader.blocksRaycasts = true;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            fader.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        fader.alpha = to;
        fader.blocksRaycasts = to > 0.5f;
    }

    // ------------------------------------------------------------------ settings

    private void ShowSettingsPage(bool sound)
    {
        soundPage.SetActive(sound);
        controlsPage.SetActive(!sound);
        Paint(soundTab, sound);
        Paint(controlsTab, !sound);
    }

    private void Paint(Button tab, bool on)
    {
        Image image = tab.GetComponent<Image>();
        if (image != null) image.color = on ? tabOnColor : tabOffColor;
        TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.color = on ? tabOnText : tabOffText;
    }

    private void OnMaster(float value)
    {
        GameSettings.SetMaster(value);
        ShowVolumeTexts();
    }

    private void OnMusic(float value)
    {
        GameSettings.SetMusic(value);
        GameSettings.Apply(mixer);
        ShowVolumeTexts();
    }

    private void OnSfx(float value)
    {
        GameSettings.SetSfx(value);
        GameSettings.Apply(mixer);
        ShowVolumeTexts();
        // let the player hear how loud effects are now
        if (uiSource == null || clickClip == null || Time.unscaledTime - lastSfxPreview < 0.15f) return;
        lastSfxPreview = Time.unscaledTime;
        uiSource.PlayOneShot(clickClip, 0.6f);
    }

    private void ShowVolumeTexts()
    {
        if (masterValue != null) masterValue.text = "%" + Mathf.RoundToInt(masterSlider.value * 100f);
        if (musicValue != null) musicValue.text = "%" + Mathf.RoundToInt(musicSlider.value * 100f);
        if (sfxValue != null) sfxValue.text = "%" + Mathf.RoundToInt(sfxSlider.value * 100f);
    }

    private void ResetKeys()
    {
        GameSettings.ResetBindings();
        KeyRebindRow.NotifyChanged();
    }
}
