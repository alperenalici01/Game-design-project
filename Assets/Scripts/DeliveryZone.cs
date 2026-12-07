using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    // the Round keeps the score now
    [SerializeField] private Round round;

    private void Awake()
    {
        if (round == null)
        {
            round = FindFirstObjectByType<Round>();
        }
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

        if (cargo.gameObject != null)
        {
            Destroy(cargo.gameObject);
        }
    }
}