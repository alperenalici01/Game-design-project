using UnityEngine;

// a platform that turns around its up axis, moved by physics (kinematic Rigidbody)
[RequireComponent(typeof(Rigidbody))]
public class AlperenSpinner : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 45f;   // negative = the other way round

    private Rigidbody body;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    void FixedUpdate()
    {
        body.MoveRotation(body.rotation * Quaternion.Euler(0f, degreesPerSecond * Time.fixedDeltaTime, 0f));
    }
}
