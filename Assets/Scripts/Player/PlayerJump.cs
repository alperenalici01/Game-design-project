using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerJump : MonoBehaviour
{
    [SerializeField] private float jumpForce = 4f;
    // which layers count as ground: set it to Ground!
    [SerializeField] private LayerMask groundLayers;

    private Rigidbody rb;
    private InputAction jumpAction;
    private PlayerAnimator anim; // new: shows the jump

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        jumpAction = InputSystem.actions.FindAction("Jump");
        anim = GetComponent<PlayerAnimator>();
    }

    void Update()
    {
        if (!PressAnyKeyToStart.HasStarted) return;
        // paused (tutorial card, Esc menu, round over): no jumping
        if (Time.timeScale == 0f) return;
        // only in the frame Space / South button goes down
        if (!jumpAction.WasPressedThisFrame()) return;
        if (!IsGrounded()) return; // no jumping in the air

        // one short kick upwards
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        // new: and the body shows it
        if (anim != null) anim.Jumped();
    }

    // is there Ground right under our feet?
    bool IsGrounded()
    {
        // from our middle, 1.1 m down: half our height + 0.1
        return Physics.Raycast(transform.position, Vector3.down,
            1.1f, groundLayers);
    }
}