using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Genel pause davranışı. Sahneye özel kamera ve bitiş bağlantıları dışarıdan yapılır.
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public class MertcanPauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject overlay;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Text musicValue;
    [SerializeField] private Behaviour[] blockedInputs = new Behaviour[0];
    [SerializeField] private AudioMixer musicMixer;
    [SerializeField] private string musicParameter = "MusicVolume";
    [SerializeField] private string musicPreferenceKey = "music";
    [SerializeField] private UnityEvent<bool> onPauseChanged = new UnityEvent<bool>();
    [SerializeField] private UnityEvent<float> onMusicChanged = new UnityEvent<float>();

    private bool[] inputWasEnabled;
    private bool restoreInputsLate;
    private float previousTimeScale;
    private bool blocked;
    public bool IsPaused { get; private set; }
    public UnityEvent<bool> PauseChanged => onPauseChanged;
    public UnityEvent<float> MusicChanged => onMusicChanged;

    private void Awake()
    {
        inputWasEnabled = new bool[blockedInputs.Length];
        overlay.SetActive(false);
        musicSlider.onValueChanged.AddListener(ChangeMusic);
    }

    private void Update()
    {
        if (IsPaused)
        {
            FitPanel();
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                Resume();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Pause();
    }

    public void Pause()
    {
        // Başlangıç/sonuç ekranı zamanı zaten durdurduysa pause bu duruma sahip çıkmaz.
        if (IsPaused || blocked || Time.timeScale <= 0f)
            return;
        // Önceki devam etme karesinden kalmış bir geri açma isteği varsa tamamla.
        RestoreInputs();
        previousTimeScale = Time.timeScale;
        IsPaused = true;
        for (int i = 0; i < blockedInputs.Length; i++)
        {
            if (blockedInputs[i] == null || blockedInputs[i] == this) continue;
            inputWasEnabled[i] = blockedInputs[i].enabled;
            blockedInputs[i].enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        float value = ReadMusicVolume();
        musicSlider.interactable = musicMixer != null;
        musicSlider.SetValueWithoutNotify(value);
        RefreshMusicValue(value);
        Time.timeScale = 0f;
        overlay.SetActive(true);
        onPauseChanged.Invoke(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Canvas.ForceUpdateCanvases();
        FitPanel();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        Close(!blocked);
    }

    // Bitiş gibi dış durumlar pause'u kapatabilir; zamanı veya kontrolleri geri açmaz.
    public void SetBlocked(bool value)
    {
        blocked = value;
        if (!value) return;
        restoreInputsLate = false;
        if (IsPaused) Close(false);
    }

    private void Close(bool resumeGame)
    {
        IsPaused = false;
        overlay.SetActive(false);
        onPauseChanged.Invoke(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (!resumeGame) return;
        Time.timeScale = previousTimeScale;
        // Devam etmek için basılan Space/E aynı karede zıplama veya kargo bırakma yapmasın.
        restoreInputsLate = true;
    }

    private void LateUpdate()
    {
        RestoreInputs();
    }

    private void RestoreInputs()
    {
        if (!restoreInputsLate) return;
        restoreInputsLate = false;
        if (blocked) return;
        for (int i = 0; i < blockedInputs.Length; i++)
            if (blockedInputs[i] != null && blockedInputs[i] != this)
                blockedInputs[i].enabled = inputWasEnabled[i];
    }

    private void ChangeMusic(float value)
    {
        if (musicMixer == null) return;
        value = Mathf.Clamp01(value);
        musicMixer.SetFloat(musicParameter, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
        if (!string.IsNullOrEmpty(musicPreferenceKey)) PlayerPrefs.SetFloat(musicPreferenceKey, value);
        onMusicChanged.Invoke(value);
        RefreshMusicValue(value);
    }

    private float ReadMusicVolume()
    {
        if (musicMixer != null && musicMixer.GetFloat(musicParameter, out float decibels))
            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        return string.IsNullOrEmpty(musicPreferenceKey) ? 0.8f : PlayerPrefs.GetFloat(musicPreferenceKey, 0.8f);
    }

    private void RefreshMusicValue(float value)
    {
        musicValue.text = musicMixer != null ? Mathf.RoundToInt(value * 100f) + "%" : "--";
    }

    private void FitPanel()
    {
        var screen = (RectTransform)overlay.transform;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Min(640f, Mathf.Max(220f, screen.rect.width - 48f)));
        panel.localScale = Vector3.one * Mathf.Clamp((screen.rect.height - 48f) / 360f, 0.1f, 1f);
    }

    private void OnDisable()
    {
        if (IsPaused) Close(!blocked);
        RestoreInputs();
    }

    private void OnDestroy()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(ChangeMusic);
    }
}
