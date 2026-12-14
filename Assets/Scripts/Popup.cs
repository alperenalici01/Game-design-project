using UnityEngine;
using TMPro;

public class Popup : MonoBehaviour
{
    // how fast it rises, how long it lives
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;  // seconds since it appeared

    void Awake()
    {
        // Awake runs inside Instantiate: before Show is called
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        // turn to the camera, like a sign held up to it
        transform.rotation = Camera.main.transform.rotation;
    }

    // the zone calls this right after making the copy
    public void Show(string message)
    {
        text.text = message;
    }

    void Update()
    {
        age += Time.deltaTime;
        // rise, fade out, then remove itself
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }
}
