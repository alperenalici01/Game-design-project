using UnityEngine;

// decoration behind the main menu: turns around and bobs up and down (coins, clouds, boxes)
public class MenuFloat : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 0f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 1.5f;

    private Vector3 start;
    private float phase;

    void Start()
    {
        start = transform.localPosition;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (degreesPerSecond != 0f) transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);
        transform.localPosition = start + Vector3.up * (Mathf.Sin(Time.unscaledTime * bobSpeed + phase) * bobHeight);
    }
}
