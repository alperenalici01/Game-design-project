using UnityEngine;

// platformer-style animation for a one-piece character model, driven by the Rigidbody:
//  walking  - a bouncy step, a little side sway and a forward lean that grow with speed
//  standing - a slow breathing motion
//  jumping  - a quick crouch at take-off, stretched tall while rising, relaxed at the top,
//             a squash when landing that springs back
// It moves a "rig" pivot that sits at the character's feet, so squashing keeps the feet on the ground.
public class AlperenCharacterAnimator : MonoBehaviour
{
    [SerializeField] private Transform rig;              // pivot at the feet, parent of the model
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float runSpeed = 5f;        // PlayerMove's max speed
    [SerializeField] private float stepsPerSecondAtRun = 2.6f;

    private Rigidbody body;
    private Vector3 restPosition;
    private Vector3 restScale;
    private Quaternion restRotation;

    private bool grounded = true;
    private float lastVerticalSpeed;
    private float stepPhase;
    private float landTimer = 1f;     // 0 right after landing, counts up
    private float takeoffTimer = 1f;  // 0 right after take-off, counts up
    private float landStrength;

    private Vector3 scaleNow = Vector3.one;
    private Vector3 tiltNow;
    private float liftNow;

    void Start()
    {
        body = GetComponent<Rigidbody>();
        if (rig == null) { enabled = false; return; }
        restPosition = rig.localPosition;
        restScale = rig.localScale;
        restRotation = rig.localRotation;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 velocity = body.linearVelocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        float run = Mathf.Clamp01(speed / Mathf.Max(0.1f, runSpeed));

        bool nowGrounded = Physics.Raycast(body.position, Vector3.down, 1.1f, groundLayers, QueryTriggerInteraction.Ignore);
        if (nowGrounded && !grounded)
        {
            landTimer = 0f;
            landStrength = Mathf.Clamp01(-lastVerticalSpeed / 9f);
        }
        if (!nowGrounded && grounded && velocity.y > 1.5f) takeoffTimer = 0f;
        grounded = nowGrounded;
        lastVerticalSpeed = velocity.y;
        landTimer += dt;
        takeoffTimer += dt;

        Vector3 scale = Vector3.one;
        Vector3 tilt = Vector3.zero;   // x = lean forward, z = sway
        float lift = 0f;

        if (grounded)
        {
            if (run > 0.05f)
            {
                stepPhase += dt * stepsPerSecondAtRun * Mathf.Lerp(0.6f, 1f, run) * Mathf.PI;
                float step = Mathf.Sin(stepPhase);
                lift = Mathf.Abs(step) * 0.05f * run;                      // small bounce on every step
                tilt = new Vector3(9f * run, 0f, step * 6f * run);          // lean in, sway side to side
                float squeeze = (1f - Mathf.Abs(step)) * 0.05f * run;      // a little squash between steps
                scale = new Vector3(1f + squeeze, 1f - squeeze, 1f + squeeze);
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 2.4f) * 0.02f;
                scale = new Vector3(1f - breath * 0.5f, 1f + breath, 1f - breath * 0.5f);
            }
        }
        else
        {
            float rise = Mathf.Clamp(velocity.y / 6f, -1f, 1f);
            if (rise > 0f)
            {
                scale = new Vector3(1f - 0.1f * rise, 1f + 0.18f * rise, 1f - 0.1f * rise);   // stretched going up
                tilt = new Vector3(6f * run - 4f * rise, 0f, 0f);
            }
            else
            {
                float fall = -rise;
                scale = new Vector3(1f + 0.04f * fall, 1f - 0.03f * fall, 1f + 0.04f * fall);
                tilt = new Vector3(6f * run + 6f * fall, 0f, 0f);                             // bracing to land
            }
        }

        // quick crouch the moment we leave the ground
        if (takeoffTimer < 0.08f)
        {
            float crouch = 1f - takeoffTimer / 0.08f;
            scale = Vector3.Scale(scale, new Vector3(1f + 0.12f * crouch, 1f - 0.18f * crouch, 1f + 0.12f * crouch));
        }

        // squash on landing, springs back with a small overshoot
        if (landTimer < 0.3f)
        {
            float t = landTimer / 0.3f;
            float spring = Mathf.Sin(t * Mathf.PI * 1.5f) * (1f - t);
            float amount = Mathf.Lerp(0.12f, 0.3f, landStrength) * spring;
            scale = Vector3.Scale(scale, new Vector3(1f + amount * 0.7f, 1f - amount, 1f + amount * 0.7f));
        }

        float blend = 1f - Mathf.Exp(-20f * dt);
        scaleNow = Vector3.Lerp(scaleNow, scale, landTimer < 0.3f || takeoffTimer < 0.08f ? 1f : blend);
        tiltNow = Vector3.Lerp(tiltNow, tilt, blend);
        liftNow = Mathf.Lerp(liftNow, lift, blend);

        rig.localPosition = restPosition + Vector3.up * liftNow;
        rig.localRotation = restRotation * Quaternion.Euler(tiltNow);
        rig.localScale = Vector3.Scale(restScale, scaleNow);
    }
}
