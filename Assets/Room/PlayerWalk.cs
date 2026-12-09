// Walk around the room as the girl: W A S D / arrow keys to walk, mouse to look.
// V switches between the camera behind her and seeing through her eyes.
// Click the Game view to capture the mouse, press Esc to release it.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerWalk : MonoBehaviour
{
    public float walkSpeed = 1.4f;      // metres per second (a calm walk)
    public float lookSpeed = 0.12f;
    public Transform cam;

    [Header("Character (made by Room > Build Game)")]
    public bool thirdPerson = true;
    public float camDistance = 1.15f;
    public Transform model, legL, legR, armL, armR, holdPoint;

    [System.NonSerialized] public bool frozen;    // menus / memories: no walking or looking
    [System.NonSerialized] public bool lockMove;  // on the ladder: look around but don't walk
    [System.NonSerialized] public float currentCamDistance;
    [System.NonSerialized] public bool cameraOverride;   // used by the auto test

    const float EYE = 1.14f;
    CharacterController cc;
    float yaw, pitch, vy, phase, swing;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (cam == null) cam = GetComponentInChildren<Camera>().transform;
        yaw = transform.eulerAngles.y;
        pitch = 18f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        Vector2 move = Vector2.zero, look = Vector2.zero;
        bool esc = false, click = false, toggle = false;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; var m = Mouse.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x -= 1;
            esc = k.escapeKey.wasPressedThisFrame;
            toggle = k.vKey.wasPressedThisFrame;
        }
        if (m != null) { look = m.delta.ReadValue(); click = m.leftButton.wasPressedThisFrame; }
#else
        move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
        esc = Input.GetKeyDown(KeyCode.Escape);
        click = Input.GetMouseButtonDown(0);
        toggle = Input.GetKeyDown(KeyCode.V);
#endif
        if (esc) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (click) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (toggle && !frozen && model != null) thirdPerson = !thirdPerson;

        if (!frozen && Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += look.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - look.y * lookSpeed, -80f, 80f);
        }
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // walking
        if (frozen || lockMove) move = Vector2.zero;
        Vector3 dir = transform.right * move.x + transform.forward * move.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        vy = cc.isGrounded ? -1f : vy - 9.8f * Time.deltaTime;
        if (cc.enabled) cc.Move((dir * walkSpeed + Vector3.up * vy) * Time.deltaTime);

        AnimateBody(dir.magnitude);
        if (!cameraOverride) PlaceCamera();
    }

    void AnimateBody(float speed)
    {
        if (model == null) return;
        bool show = thirdPerson;
        foreach (var r in model.GetComponentsInChildren<Renderer>()) r.enabled = show;
        swing = Mathf.MoveTowards(swing, speed > 0.05f ? 1f : 0f, Time.deltaTime * 5f);
        phase += Time.deltaTime * 9f * Mathf.Max(speed, 0.0001f);
        float s = Mathf.Sin(phase) * 32f * swing;
        if (legL) legL.localRotation = Quaternion.Euler(s, 0, 0);
        if (legR) legR.localRotation = Quaternion.Euler(-s, 0, 0);
        if (armL) armL.localRotation = Quaternion.Euler(-s * 0.8f, 0, 4f);
        if (armR) armR.localRotation = Quaternion.Euler(s * 0.8f, 0, -4f);
        model.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * 0.025f * swing, 0f);
    }

    void PlaceCamera()
    {
        if (!thirdPerson || model == null)
        {
            currentCamDistance = 0f;
            cam.localPosition = new Vector3(0f, EYE, 0f);
            cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            return;
        }
        float p = Mathf.Clamp(pitch, -55f, 70f);
        var rot = Quaternion.Euler(p, yaw, 0f);
        Vector3 pivot = transform.position + Vector3.up * 1.6f;
        Vector3 back = rot * Vector3.back;
        float d = camDistance;
        // don't let the camera go through walls or furniture
        if (Physics.SphereCast(pivot, 0.1f, back, out var hit, camDistance, 1 << 2, QueryTriggerInteraction.Ignore))
            d = Mathf.Max(0.15f, hit.distance - 0.03f);
        currentCamDistance = d;
        cam.position = pivot + back * d + transform.right * 0.15f;
        cam.rotation = rot;
    }
}
