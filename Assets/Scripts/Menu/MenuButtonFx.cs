using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// menu buttons grow a little and light up when the mouse is on them or the keyboard / gamepad
// has them selected, and make a click sound
[RequireComponent(typeof(Button))]
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float speed = 14f;

    [Header("Colours (leave Background empty: only the size changes)")]
    [SerializeField] private Graphic background;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = Color.white;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color labelNormal = Color.white;
    [SerializeField] private Color labelHover = Color.white;

    private bool pointerOn, selected;
    private Vector3 baseScale;
    private float glow;   // 0 = normal, 1 = hovered
    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        button.onClick.AddListener(() => MainMenu.PlayClick());
    }

    void OnDisable()
    {
        pointerOn = selected = false;
        glow = 0f;
        transform.localScale = baseScale;
        Paint();
    }

    void Update()
    {
        float target = (pointerOn || selected) && button.interactable ? 1f : 0f;
        glow = Mathf.Lerp(glow, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = baseScale * Mathf.Lerp(1f, hoverScale, glow);
        Paint();
    }

    private void Paint()
    {
        if (background != null) background.color = Color.Lerp(normalColor, hoverColor, glow);
        if (label != null) label.color = Color.Lerp(labelNormal, labelHover, glow);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerOn = true;
        // the mouse and the keyboard point at the same button
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData) { pointerOn = false; }
    public void OnSelect(BaseEventData eventData) { selected = true; MainMenu.PlayHover(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; }
}
