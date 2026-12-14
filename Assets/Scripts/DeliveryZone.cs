using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    // the Round keeps the score now
    [SerializeField] private Round round;
    // new: a sound, a burst of particles, a rising "+3"
    [SerializeField] private AudioClip deliverSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Popup popupPrefab;

    private AudioSource speaker;  // new: on this same object

    void Start()
    {
        speaker = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Who? the courier, carrying cargo
        PlayerCarry carry = other.GetComponent<PlayerCarry>();
        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        // Act: take the cargo, pay its points
        Cargo cargo = carry.HandOver();
        int points = cargo.Points();
        round.AddPoints(points);

        // new: celebrate where the cargo is
        Vector3 spot = cargo.transform.position;
        speaker.PlayOneShot(deliverSound);
        Instantiate(burstPrefab, spot, Quaternion.identity);
        Popup popup = Instantiate(popupPrefab, spot, Quaternion.identity);
        popup.Show("+" + points);

        Destroy(cargo.gameObject);
    }
}