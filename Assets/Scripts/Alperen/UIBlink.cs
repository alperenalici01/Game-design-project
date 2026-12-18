using UnityEngine;
using UnityEngine.UI;

// fades a UI text or image in and out; keeps working while the game is paused
public class UIBlink : MonoBehaviour
{
    [SerializeField] private float speed = 3f;
    [SerializeField] private float minAlpha = 0.25f;

    private Graphic graphic;

    void Awake()
    {
        graphic = GetComponent<Graphic>();
    }

    void Update()
    {
        if (graphic == null) return;
        Color color = graphic.color;
        color.a = Mathf.Lerp(minAlpha, 1f, (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f);
        graphic.color = color;
    }
}
