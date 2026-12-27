using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ahmet sahnesinin bağımsız pause ekranı. Mertcan'ın yöneticilerini kullanmaz.
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public class AhmetPauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject overlay;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Text musicValue;
    [SerializeField] private AudioMixer musicMixer;
    [SerializeField] private Behaviour[] pausedInputs = new Behaviour[0];

    private bool[] inputWasEnabled;
    private bool restoreInputs;
    private float previousTimeScale;
    public bool IsPaused { get; private set; }

    private void Awake()
    {
        inputWasEnabled = new bool[pausedInputs.Length];
        overlay.SetActive(false);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
    }

    private void Start()
    {
        float value = PlayerPrefs.GetFloat("music", .8f);
        musicSlider.SetValueWithoutNotify(value);
        SetMusicVolume(value);
    }

    private void Update()
    {
        if (IsPaused)
        {
            FitPanel();
            // Fare sürgüyü kullanır; devam etme yalnızca klavye tuşlarıyla olur.
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                Resume();
            return;
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Pause();
    }

    public void Pause()
    {
        // Başlangıç kartı veya başka bir ekran oyunu zaten durdurmuşsa açılma.
        if (IsPaused || Time.timeScale <= 0f) return;
        RestoreInputs();
        previousTimeScale = Time.timeScale;
        IsPaused = true;
        for (int i = 0; i < pausedInputs.Length; i++)
        {
            if (pausedInputs[i] == null || pausedInputs[i] == this) continue;
            inputWasEnabled[i] = pausedInputs[i].enabled;
            pausedInputs[i].enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (musicMixer != null && musicMixer.GetFloat("MusicVolume", out float decibels))
            musicSlider.SetValueWithoutNotify(Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f)));
        RefreshMusicValue(musicSlider.value);
        Time.timeScale = 0f;
        overlay.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Canvas.ForceUpdateCanvases();
        FitPanel();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        overlay.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Time.timeScale = previousTimeScale;
        // Devam tuşu Space/E ise aynı karede zıplama veya kargo bırakma yapmasın.
        restoreInputs = true;
    }

    private void LateUpdate()
    {
        RestoreInputs();
    }

    private void RestoreInputs()
    {
        if (!restoreInputs) return;
        restoreInputs = false;
        for (int i = 0; i < pausedInputs.Length; i++)
            if (pausedInputs[i] != null && pausedInputs[i] != this)
                pausedInputs[i].enabled = inputWasEnabled[i];
    }

    private void SetMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        if (musicMixer != null)
            musicMixer.SetFloat("MusicVolume", Mathf.Log10(Mathf.Max(value, .0001f)) * 20f);
        PlayerPrefs.SetFloat("music", value);
        RefreshMusicValue(value);
    }

    private void RefreshMusicValue(float value)
    {
        musicValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void FitPanel()
    {
        var screen = (RectTransform)overlay.transform;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Min(640f, Mathf.Max(220f, screen.rect.width - 48f)));
        panel.localScale = Vector3.one * Mathf.Clamp((screen.rect.height - 48f) / 360f, .1f, 1f);
    }

    private void OnDisable()
    {
        if (IsPaused) Resume();
        RestoreInputs();
    }

    private void OnDestroy()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
    }
}
