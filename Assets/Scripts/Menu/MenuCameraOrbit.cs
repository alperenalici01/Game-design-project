using UnityEngine;

// the main menu camera: flies slowly around the island; the mouse tilts the view a little
public class MenuCameraOrbit : MonoBehaviour
{
    [SerializeField] private Vector3 center = Vector3.zero;
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private float radius = 19f;
    [SerializeField] private float height = 7f;
    [SerializeField] private float degreesPerSecond = 4f;
    [SerializeField] private float startAngle = 200f;
    [SerializeField] private float mouseTilt = 1.5f;     // metres the view leans towards the mouse
    [SerializeField] private Vector3 screenShift = new Vector3(-4f, 0f, 0f); // look past the island: it sits right of the menu

    private Vector2 tilt;

    void LateUpdate()
    {
        Vector2 wanted = Vector2.zero;
        if (UnityEngine.InputSystem.Mouse.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 mouse = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            wanted = new Vector2(mouse.x / Screen.width - 0.5f, mouse.y / Screen.height - 0.5f) * 2f;
            wanted = Vector2.ClampMagnitude(wanted, 1f);
        }
        tilt = Vector2.Lerp(tilt, wanted, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
        Place(Time.unscaledTime);
    }

    // where the camera is `time` seconds into the flight (the scene builder uses 0 for the editor view)
    public void Place(float time)
    {
        float angle = (startAngle + time * degreesPerSecond) * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Sin(angle) * radius, height + Mathf.Sin(time * 0.3f) * 0.4f, Mathf.Cos(angle) * radius);
        transform.LookAt(center + lookOffset);
        // look past the island so it sits to the right of the menu
        Vector3 shift = transform.right * (screenShift.x + tilt.x * mouseTilt) + Vector3.up * (screenShift.y + tilt.y * mouseTilt * 0.5f);
        transform.LookAt(center + lookOffset + shift);
    }
}
