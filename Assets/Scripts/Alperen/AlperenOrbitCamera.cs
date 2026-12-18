using UnityEngine;
using UnityEngine.InputSystem;

// third-person camera: move the mouse to look around the player, scroll to zoom.
// While playing the cursor is hidden and locked; on the start screen, the pause menu
// and the end screen it comes back so the buttons can be clicked.
// The camera slides in front of walls instead of looking through them.
// PlayerMove walks relative to this camera's facing, so W is always "away from the camera".
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Camera))]
public class AlperenOrbitCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float lookHeight = 1.2f;
    [SerializeField] private float distance = 9f;
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private float maxDistance = 14f;
    [SerializeField] private float yaw = 0f;
    [SerializeField] private float pitch = 28f;
    [SerializeField] private float minPitch = -10f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private float mouseSensitivity = 0.12f;    // degrees per pixel
    [SerializeField] private float stickSpeed = 140f;           // degrees per second (gamepad)
    [SerializeField] private float zoomStep = 1f;               // metres per wheel notch
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [SerializeField] private float collisionRadius = 0.3f;

    private float currentDistance;
    private bool skipNextDelta = true;

    void Start()
    {
        currentDistance = distance;
        Place();
    }

    void Update()
    {
        bool playing = PressAnyKeyToStart.HasStarted && Time.timeScale > 0f && Application.isFocused;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;
        if (!playing)
        {
            skipNextDelta = true;
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();
            // the first frame after locking the cursor can carry a big jump: ignore it
            if (skipNextDelta) { delta = Vector2.zero; skipNextDelta = false; }
            yaw += delta.x * mouseSensitivity;
            pitch -= delta.y * mouseSensitivity;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomStep, minDistance, maxDistance);
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.rightStick.ReadValue();
            yaw += stick.x * stickSpeed * Time.unscaledDeltaTime;
            pitch -= stick.y * stickSpeed * Time.unscaledDeltaTime;
        }

        yaw = Mathf.Repeat(yaw, 360f);
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void LateUpdate()
    {
        if (target != null) Place();
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Place()
    {
        Vector3 pivot = target.position + Vector3.up * lookHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        // pull the camera in when a wall or platform is between it and the player
        float wanted = distance;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, back, distance, obstacleLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(target)) continue;
            if (hit.distance <= 0f) continue;
            wanted = Mathf.Min(wanted, Mathf.Max(0.5f, hit.distance - 0.1f));
        }

        // snap in quickly (never look through a wall), ease back out
        currentDistance = wanted < currentDistance
            ? wanted
            : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));

        transform.SetPositionAndRotation(pivot + back * currentDistance, rotation);
    }
}
