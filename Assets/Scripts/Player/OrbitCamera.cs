using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;         // drag your Player here
    public float distance = 4f;

    [Header("Look")]
    public Vector2 sensitivity = new Vector2(200f, 100f); // yaw, pitch speed
    public Vector2 pitchLimits = new Vector2(-30f, 70f);  // min, max degrees
    public float smoothTime = 0.05f;

    private Vector2 orbit;           // x = yaw, y = pitch
    private Vector3 camVel;
    private InputAction lookAction;

    void OnEnable()
    {
        // Mouse delta (also right stick on gamepad)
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
		if (GameManager.GetIsPaused()) return;

        // Read look input
        Vector2 look = lookAction.ReadValue<Vector2>();
        orbit.x += look.x * sensitivity.x * Time.deltaTime; // yaw
        orbit.y -= look.y * sensitivity.y * Time.deltaTime; // pitch (invert)
        orbit.y = Mathf.Clamp(orbit.y, pitchLimits.x, pitchLimits.y);

        // Build rotation and desired position
        Quaternion rot = Quaternion.Euler(orbit.y, orbit.x, 0f);
        Vector3 desiredPos = target.position - rot * Vector3.forward * distance;

        // Smooth follow
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref camVel, smoothTime);
        transform.rotation = rot;
    }
}
