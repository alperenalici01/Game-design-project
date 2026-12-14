using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    // the Round keeps the score now
    [SerializeField] private Round round;

    [Header("Audio")]
    [SerializeField] private AudioClip deliverSound;

    private AudioSource speaker;

    private void Awake()
    {
        if (round == null)
        {
            round = FindAnyObjectByType<Round>();
        }

        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Who? the courier, carrying cargo
        PlayerCarry carry = other.GetComponentInParent<PlayerCarry>();
        if (carry == null || !carry.IsCarrying()) return;

        // Act: take the cargo, pay its points, remove it
        Cargo cargo = carry.HandOver();
        if (cargo == null) return;

        if (round == null)
        {
            Debug.LogWarning("DeliveryZone: No Round reference assigned in scene.", this);
            return;
        }

        round.AddPoints(cargo.Points());

        if (speaker != null && deliverSound != null)
        {
            speaker.PlayOneShot(deliverSound);
        }

        if (cargo.gameObject != null)
        {
            Destroy(cargo.gameObject);
        }
    }
}