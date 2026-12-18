using UnityEngine;
using UnityEngine.InputSystem;

// platformer jump feel on top of PlayerJump: no floaty moon jumps.
//  - stronger gravity while rising, even stronger while falling (snappy arc)
//  - let go of Space early and the jump is cut short (tap = small hop, hold = full jump)
//  - fall speed is capped
// Only this scene's player uses it, so Physics.gravity stays untouched for everyone else.
[RequireComponent(typeof(Rigidbody))]
public class AlperenJumpFeel : MonoBehaviour
{
    [SerializeField] private float riseGravity = 1.7f;      // x normal gravity while going up
    [SerializeField] private float fallGravity = 2.4f;      // x normal gravity while coming down
    [SerializeField] private float shortHopGravity = 3.2f;  // x normal gravity going up after letting go of Space
    [SerializeField] private float maxFallSpeed = 22f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private Rigidbody body;
    private InputAction jumpAction;
    private bool jumpedByPlayer;   // the current upward motion started with Space (not a jump pad or a stomp)

    void Start()
    {
        body = GetComponent<Rigidbody>();
        jumpAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Jump") : null;
    }

    void Update()
    {
        if (jumpAction != null && jumpAction.WasPressedThisFrame() && IsGrounded()) jumpedByPlayer = true;
    }

    void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        float extra;   // how much gravity to add on top of the normal one

        if (velocity.y > 0.05f)
        {
            bool holding = jumpAction != null && jumpAction.IsPressed();
            extra = jumpedByPlayer && !holding ? shortHopGravity - 1f : riseGravity - 1f;
        }
        else
        {
            extra = fallGravity - 1f;
            if (velocity.y <= 0.05f && IsGrounded()) jumpedByPlayer = false;
        }

        body.AddForce(Physics.gravity * extra, ForceMode.Acceleration);

        if (velocity.y < -maxFallSpeed)
            body.linearVelocity = new Vector3(velocity.x, -maxFallSpeed, velocity.z);
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(body.position, Vector3.down, 1.1f, groundLayers, QueryTriggerInteraction.Ignore);
    }
}
