using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    [SerializeField] private Round round;
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Popup popupPrefab;

    private AudioSource speaker;

    void Awake()
    {
        speaker = GetComponent<AudioSource>();
        if (round == null)
            round = FindFirstObjectByType<Round>();
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[DeliveryZone] Enter: {other.name}");

        PlayerCarry carry = other.GetComponentInParent<PlayerCarry>();
        if (carry == null || !carry.IsCarrying()) return;

        Cargo cargo = carry.HandOver();
        if (cargo == null) return;

        int points = cargo.Points();
        Vector3 spot = cargo.transform.position;

        if (round != null)
            round.AddPoints(points);

        if (LevelManager_Zafer.Instance != null)
        {
            LevelManager_Zafer.Instance.AddCoin();
        }
        else
            Debug.LogWarning("[DeliveryZone] Round referansı eksik.", this);

        if (speaker != null && deliverSound != null)
            speaker.PlayOneShot(deliverSound);

        if (burstPrefab != null)
            Instantiate(burstPrefab, spot, Quaternion.identity);

        if (popupPrefab != null)
        {
            Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
            if (popup != null)
                popup.Show("+" + points);
        }

        Destroy(cargo.gameObject);
    }
}