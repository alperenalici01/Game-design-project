using UnityEngine;

// on the player: whatever moves or spins under your feet takes you along
// (moving platforms, spinning discs). Works in the physics step, so it never fights the Rigidbody.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody))]
public class AlperenPlatformCarry : MonoBehaviour
{
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float probeDistance = 1.2f;   // from the body centre down (capsule half height 0.9)

    private Rigidbody body;
    private Transform platform;
    private Vector3 lastPosition;
    private Quaternion lastRotation;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        Transform below = null;
        // rising from a jump: let go of the platform
        if (body.linearVelocity.y < 1.5f &&
            Physics.SphereCast(body.position, 0.3f, Vector3.down, out RaycastHit hit, probeDistance - 0.3f,
                groundLayers, QueryTriggerInteraction.Ignore))
        {
            below = hit.collider.transform;
        }

        if (below != null && below == platform)
        {
            // how far the platform moved and turned since the last physics step
            Quaternion turn = below.rotation * Quaternion.Inverse(lastRotation);
            Vector3 carried = below.position + turn * (body.position - lastPosition);
            body.position = carried;

            float yaw = Mathf.DeltaAngle(0f, turn.eulerAngles.y);
            if (Mathf.Abs(yaw) > 0.001f) body.rotation = Quaternion.Euler(0f, yaw, 0f) * body.rotation;
        }

        platform = below;
        if (platform != null)
        {
            lastPosition = platform.position;
            lastRotation = platform.rotation;
        }
    }
}
