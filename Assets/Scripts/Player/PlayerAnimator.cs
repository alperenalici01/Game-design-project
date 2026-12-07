using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    // the Animator sits on the Visual child
    [SerializeField] private Animator animator;

    private Rigidbody rb;   // the courier's body, on this root

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // how fast over the floor? leave out up and down
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);
    }

    // PlayerJump calls this at the moment of the kick
    public void Jumped()
    {
        animator.SetTrigger("Jump");
    }
}