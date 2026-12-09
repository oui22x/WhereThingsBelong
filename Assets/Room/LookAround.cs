// Drag with the left or right mouse button to look around the room.
// Works with both the old Input Manager and the new Input System.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LookAround : MonoBehaviour
{
    public float sensitivity = 0.15f;
    public float minPitch = -80f, maxPitch = 80f;
    float yaw, pitch;

    void Start()
    {
        var e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void Update()
    {
        Vector2 delta = Vector2.zero;
        bool held = false;
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        if (m != null)
        {
            held = m.leftButton.isPressed || m.rightButton.isPressed;
            delta = m.delta.ReadValue();
        }
#else
        held = Input.GetMouseButton(0) || Input.GetMouseButton(1);
        delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
        if (!held) return;
        yaw -= delta.x * sensitivity;          // drag the room: move mouse left, view turns right
        pitch += delta.y * sensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
