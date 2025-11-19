using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class HitmanCamera : MonoBehaviour
{
	[Header("Target")]
	public Transform target;
	public float height = 1.6f;
	public float shoulder = 0.55f;
	public float distance = 3.2f;

	[Header("Look")]
	public float yawSensitivity = 180f;
	public float pitchSensitivity = 110f;
	public Vector2 pitchLimits = new Vector2(-25f, 60f);
	public float followSmooth = 0.08f;

	[Header("Collision")]
	public float clipRadius = 0.2f;
	public LayerMask collisionMask = ~0;

	float yaw, pitch;
	Vector3 camVel;
	InputAction lookAction, swapShoulderAction;

	void Awake()
	{
		if (target) yaw = target.eulerAngles.y;
	}

	void OnEnable()
	{
		lookAction = new InputAction("Look", InputActionType.Value);
		lookAction.AddBinding("<Mouse>/delta");
		lookAction.AddBinding("<Gamepad>/rightStick");
		lookAction.Enable();

		swapShoulderAction = new InputAction("SwapShoulder", InputActionType.Button);
		swapShoulderAction.AddBinding("<Keyboard>/q");
		swapShoulderAction.AddBinding("<Keyboard>/v");
		swapShoulderAction.performed += _ => shoulder = -shoulder;
		swapShoulderAction.Enable();
	}

	void OnDisable()
	{
		lookAction?.Disable();
		if (swapShoulderAction != null)
		{
			swapShoulderAction.performed -= _ => shoulder = -shoulder;
			swapShoulderAction.Disable();
		}
	}

	void LateUpdate()
	{
		if (!target) return;

		if (GameManager.GetIsPaused()) return;

		// Look input
		Vector2 look = lookAction.ReadValue<Vector2>();
		yaw += look.x * yawSensitivity * Time.deltaTime;
		pitch -= look.y * pitchSensitivity * Time.deltaTime;
		pitch = Mathf.Clamp(pitch, pitchLimits.x, pitchLimits.y);

		Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

		// Shoulder pivot near player
		Vector3 pivot = target.position + Vector3.up * height + target.right * shoulder;

		// Desired camera position
		Vector3 desired = pivot - rot * Vector3.forward * distance;
		Vector3 dir = (desired - pivot).normalized;
		float len = Vector3.Distance(pivot, desired);

		// Collision
		if (Physics.SphereCast(pivot, clipRadius, dir, out RaycastHit hit, len, collisionMask, QueryTriggerInteraction.Ignore))
			desired = pivot + dir * Mathf.Max(0.05f, hit.distance - 0.05f);

		// Smooth follow
		transform.position = Vector3.SmoothDamp(transform.position, desired, ref camVel, followSmooth);
		transform.rotation = rot;
	}
}
