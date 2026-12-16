using UnityEngine;

// Ses ayarlarını iki sonuç ekranında ortak gösterir. Ses seviyelerini mevcut VolumeSettings yönetir.
[DisallowMultipleComponent]
public class MertcanAudioPanel : MonoBehaviour
{
    [SerializeField] private MertcanLevelCompletion completion;
    [SerializeField] private GameObject settingsOverlay;
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private RectTransform victoryPanel;
    [SerializeField] private RectTransform gameOverPanel;
    [SerializeField] private UnityEngine.UI.Text[] labels;

    private void Awake()
    {
        if (settingsOverlay != null) settingsOverlay.SetActive(false);
    }

    private void Start()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (labels == null) return;
        foreach (UnityEngine.UI.Text label in labels)
            if (label != null) label.font = font;
    }

    private void LateUpdate()
    {
        if (completion == null || settingsOverlay == null || settingsPanel == null) return;
        bool visible = completion.IsFinished;
        if (settingsOverlay.activeSelf != visible)
        {
            settingsOverlay.SetActive(visible);
            if (visible) Canvas.ForceUpdateCanvases();
        }
        if (!visible) return;

        RectTransform screen = settingsOverlay.GetComponent<RectTransform>();
        RectTransform result = completion.IsGameOver ? gameOverPanel : victoryPanel;
        if (screen == null || result == null) return;

        // Sonuç ve ayarlar küçük ekranlarda da birbirinin üzerine binmeden birlikte küçülür.
        float scale = Mathf.Clamp((screen.rect.height - 48f) / 500f, 0.1f, 1f);
        float width = Mathf.Min(680f, Mathf.Max(220f, screen.rect.width - 48f));
        result.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        result.anchoredPosition = new Vector2(result.anchoredPosition.x, 80f * scale);
        result.localScale = Vector3.one * scale;
        settingsPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        settingsPanel.anchoredPosition = new Vector2(0f, -177f * scale);
        settingsPanel.localScale = Vector3.one * scale;
    }
}
