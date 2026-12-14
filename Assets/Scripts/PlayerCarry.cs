using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCarry : MonoBehaviour
{
    [SerializeField] private Transform carryPoint;
    [SerializeField] private AudioClip pickupSound; // new

    private Cargo carried; // null = hands empty
    private Rigidbody rb; // the courier's body
    private float baseMass; // its mass with empty hands
    private AudioSource voice; // new: plays the courier's sounds

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        baseMass = rb.mass;
        voice = GetComponent<AudioSource>();
    }
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            DropCargo();
        }
    }

    public bool IsCarrying()
    {
        return carried != null;
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Trigger: " + other.name);
        Cargo cargo = other.GetComponent<Cargo>();
        if (cargo == null) return;
        if (IsCarrying()) return;
        if (!cargo.CanBePickedUp()) return;

        carried = cargo;
        cargo.PickUp(carryPoint);
        rb.mass = baseMass + cargo.Weight();
        Debug.Log("Playing pickup, voice=" + (voice != null) + ", clip=" + (pickupSound != null));
        voice.PlayOneShot(pickupSound);
    }
    public void DropCargo()
    {
        if (!IsCarrying()) return;

        Cargo dropped = carried;
        carried.Drop();
        carried = null;
        rb.mass = baseMass;

        Vector3 pos = dropped.transform.position;
        pos.y = 0.9f;
        dropped.transform.position = pos;

        Rigidbody cargoRb = dropped.GetComponent<Rigidbody>();
        if (cargoRb != null)
        {
            cargoRb.linearVelocity = Vector3.zero;
            cargoRb.angularVelocity = Vector3.zero;
            cargoRb.useGravity = false;
            cargoRb.isKinematic = true;
        }
    }
    // the green zone calls this
    public Cargo HandOver()
    {
        Cargo cargo = carried;
        carried = null; // hands empty again
        rb.mass = baseMass; // light again
        return cargo;
    }
}