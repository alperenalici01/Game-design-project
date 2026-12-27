using TMPro;
using UnityEngine;
using UnityEngine.UI;

// one save slot on the Play screen: what is in it, and its buttons
public class SaveSlotCard : MonoBehaviour
{
    [SerializeField] private int slot;
    [SerializeField] private MainMenu menu;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text playLabel;
    [SerializeField] private Button newButton;      // only on a used slot: start over here
    [SerializeField] private Button deleteButton;
    [SerializeField] private TMP_Text deleteLabel;
    [SerializeField] private Image background;
    [SerializeField] private Color usedColor = new Color(0.1f, 0.15f, 0.26f, 0.95f);
    [SerializeField] private Color emptyColor = new Color(0.07f, 0.1f, 0.17f, 0.85f);

    // the next click on Delete / New really does it
    private bool confirmDelete, confirmNew;

    public Button PlayButton => playButton;

    void Awake()
    {
        playButton.onClick.AddListener(OnPlay);
        newButton.onClick.AddListener(OnNew);
        deleteButton.onClick.AddListener(OnDelete);
    }

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        confirmDelete = confirmNew = false;
        SaveData data = SaveSystem.Load(slot);
        bool used = data != null;

        titleText.text = "<b>KAYIT " + (slot + 1) + "</b>";
        if (used)
        {
            int levels = Mathf.Max(1, SaveSystem.LevelCount);
            string level = SaveSystem.IsFinished(data)
                ? "<color=#5BE06A>TÜM BÖLÜMLER BİTTİ</color>"
                : "Bölüm <b>" + Mathf.Min(data.level, levels) + "</b> / " + levels;
            infoText.text = level
                + "\n<size=80%><color=#FFC233>Skor</color> " + data.totalScore
                + "   <color=#FFC233>En iyi</color> " + data.bestScore
                + "   <color=#FFC233>Süre</color> " + SaveSystem.FormatTime(data.playSeconds)
                + "\n<color=#9AA7BF>" + data.savedAt + "</color></size>";
        }
        else
        {
            infoText.text = "<color=#9AA7BF>Boş kayıt</color>\n<size=80%><color=#9AA7BF>Yeni bir kargo turuna başla</color></size>";
        }

        playLabel.text = used ? "<b>DEVAM</b>" : "<b>YENİ OYUN</b>";
        newButton.gameObject.SetActive(used);
        SetNewLabel("<b>BAŞTAN</b>");
        deleteButton.gameObject.SetActive(used);
        deleteLabel.text = "<b>SİL</b>";
        if (background != null) background.color = used ? usedColor : emptyColor;
    }

    private void OnPlay()
    {
        if (SaveSystem.Exists(slot)) menu.ContinueSlot(slot);
        else menu.NewGameInSlot(slot);
    }

    private void OnNew()
    {
        // overwriting a save: ask once
        if (!confirmNew)
        {
            confirmNew = true;
            SetNewLabel("<b>EMİN MİSİN?</b>");
            return;
        }
        menu.NewGameInSlot(slot);
    }

    private void OnDelete()
    {
        if (!confirmDelete)
        {
            confirmDelete = true;
            deleteLabel.text = "<b>EMİN MİSİN?</b>";
            return;
        }
        SaveSystem.Delete(slot);
        menu.OnSlotsChanged();
        menu.Select(playButton.gameObject);
    }

    private void SetNewLabel(string text)
    {
        TMP_Text label = newButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = text;
    }
}
