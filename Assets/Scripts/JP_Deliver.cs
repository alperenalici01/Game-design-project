using UnityEngine;

// Plays a sound when a player carrying cargo (coin) touches this zone.
// Put it on the same object as DeliveryZone (the one with the trigger collider).
[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(-100)]   // run before DeliveryZone, while the player still carries the coin
public class JP_Deliver : MonoBehaviour
{
    [SerializeField] private AudioClip deliverSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private AudioSource speaker;

    private void Start()
    {
        speaker = GetComponent<AudioSource>();
        speaker.playOnAwake = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Who? a player, carrying a coin
        PlayerCarry carry = other.GetComponentInParent<PlayerCarry>();
        if (carry == null) return;
        if (!carry.IsCarrying()) return;

        if (deliverSound != null)
        {
            speaker.PlayOneShot(deliverSound, volume);
        }
    }
}
