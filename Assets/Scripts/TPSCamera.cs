using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class TPSCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;      // drag the Player here

    [Header("Framing")]
    public float distance = 3.5f; // how far behind
    public float height   = 1.6f; // eye height
    public float shoulder = 0.5f; // right shoulder offset

    [Header("Look")]
    public float yawSensitivity   = 180f;
    public float pitchSensitivity = 120f;
    public Vector2 pitchLimits    = new Vector2(-20f, 60f);
    public float followSmooth     = 0.08f;

    [Header("Collision")]
    public LayerMask collisionMask = ~0; // what can block the camera

    float yaw, pitch;
    Vector3 camVel;
    InputAction lookAction;

    void Awake()
    {
        if (target) yaw = target.eulerAngles.y; // start looking where the player faces
    }

    void OnEnable()
    {
        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddBinding("<Mouse>/delta");
        lookAction.AddBinding("<Gamepad>/rightStick");
        lookAction.Enable();
    }

    void OnDisable()
    {
        lookAction?.Disable();
    }

    void LateUpdate()
    {
        if (!target) return;

        // read look input
        Vector2 look = lookAction.ReadValue<Vector2>();
        yaw   += look.x * yawSensitivity   * Time.deltaTime;
        pitch -= look.y * pitchSensitivity * Time.deltaTime;
        pitch  = Mathf.Clamp(pitch, pitchLimits.x, pitchLimits.y);

        // pivot near the player’s head/shoulder
        Vector3 pivot = target.position + Vector3.up * height + target.right * shoulder;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

        // desired camera position (always behind the player relative to rotation)
        Vector3 desiredPos = pivot - rot * Vector3.forward * distance;

        // simple collision: pull camera closer if something blocks
        if (Physics.Linecast(pivot, desiredPos, out RaycastHit hit, collisionMask, QueryTriggerInteraction.Ignore))
            desiredPos = hit.point + hit.normal * 0.1f;

        // move & aim
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref camVel, followSmooth);
        transform.rotation = rot;
    }
}
