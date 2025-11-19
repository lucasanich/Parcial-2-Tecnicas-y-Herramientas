using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, IDamageable
{
	[Header("Movement")]
	public float moveSpeed = 4f;
	public float rotationSharpness = 12f;
	public float gravity = -20f;

	[Header("Crouch")]
	public float crouchSpeed;
	public float crouchHeight = 1f;
	public float standHeight = 2f;

	[Header("References")]
	public Transform cameraTransform;
	public Transform capsule;
	public Transform hitbox;            // OBJETO HIJO CON EL MESH RENDERER
	public UIPlayerLife uiPlayerLife;

	[Header("Stats")]
	public int maxHealth = 100;
	public int currentHealth = 100;

	public int maxStamina = 10;
	public int currentStamina = 10;

	[Header("Stamina Regen")]
	public float staminaRegenPerSecond = 1f;
	public bool staminaRegenEnabled = true;

	private CharacterController controller;
	private InputAction moveAction;
	private InputAction crouchAction;

	private float verticalVelocity;
	private float staminaRegenBuffer;
	private bool isCrouching;

	private Vector3 initialPosition;
	private Quaternion initialRotation;
	private Color originalColor;

	public bool IsAlive => currentHealth > 0;

	void Awake()
	{
		controller = GetComponent<CharacterController>();

		if (!cameraTransform)
		{
			var cam = Camera.main;
			if (cam) cameraTransform = cam.transform;
		}

		// Guardamos spawn original
		initialPosition = transform.position;
		initialRotation = transform.rotation;

		// Guardamos color original del hitbox
		originalColor = hitbox.GetComponent<Renderer>().material.color;

		// Clampeo inicial
		currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
		currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;

		crouchSpeed = moveSpeed - (moveSpeed / 100.0f * 25.0f);
	}

	void OnEnable()
	{
		moveAction = new InputAction("Move", InputActionType.Value);
		var wasd = moveAction.AddCompositeBinding("2DVector");
		wasd.With("Up", "<Keyboard>/w");
		wasd.With("Down", "<Keyboard>/s");
		wasd.With("Left", "<Keyboard>/a");
		wasd.With("Right", "<Keyboard>/d");
		moveAction.AddBinding("<Gamepad>/leftStick");
		moveAction.Enable();

		crouchAction = new InputAction("Crouch", InputActionType.Button);
		crouchAction.AddBinding("<Keyboard>/ctrl");
		crouchAction.AddBinding("<Keyboard>/c");
		crouchAction.AddBinding("<Gamepad>/rightStickPress");
		crouchAction.Enable();
	}

	void OnDisable()
	{
		moveAction?.Disable();
		crouchAction?.Disable();
	}

	void Update()
	{
		if (GameManager.GetIsPaused()) return;

		if (Keyboard.current.f1Key.wasPressedThisFrame)
			Respawn();

		if (!IsAlive) return;

		HandleCrouch();
		HandleMovement();
		HandleStaminaRegen();
	}

	private void HandleMovement()
	{
		Vector2 move = moveAction.ReadValue<Vector2>();
		Vector3 input = new Vector3(move.x, 0f, move.y);

		Vector3 camF = cameraTransform.forward; camF.y = 0f; camF.Normalize();
		Vector3 camR = cameraTransform.right; camR.y = 0f; camR.Normalize();

		Vector3 moveWorld = camF * input.z + camR * input.x;

		if (moveWorld.sqrMagnitude > 0.0001f)
		{
			Quaternion targetRot = Quaternion.LookRotation(moveWorld, Vector3.up);
			float t = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
			transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
		}

		if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
		verticalVelocity += gravity * Time.deltaTime;

		float currentSpeed = isCrouching ? crouchSpeed : moveSpeed;
		Vector3 velocity = moveWorld.normalized * currentSpeed + Vector3.up * verticalVelocity;
		controller.Move(velocity * Time.deltaTime);
	}

	private void HandleCrouch()
	{
		bool crouchHeld = crouchAction.ReadValue<float>() > 0.5f;

		isCrouching = crouchHeld;

		controller.height = isCrouching ? crouchHeight : standHeight;
		capsule.localScale = new Vector3(1f,
										 isCrouching ? crouchHeight / 2 : standHeight / 2,
										 1f);
		capsule.localPosition = new Vector3(0f, isCrouching ? 0.5f : 1f, 0f);

		controller.center = new Vector3(0f, controller.height / 2f, 0f);
	}

	private void HandleStaminaRegen()
	{
		if (!staminaRegenEnabled) return;
		if (currentStamina >= maxStamina || staminaRegenPerSecond <= 0f) return;

		staminaRegenBuffer += staminaRegenPerSecond * Time.deltaTime;
		if (staminaRegenBuffer >= 1f)
		{
			int pts = Mathf.FloorToInt(staminaRegenBuffer);
			staminaRegenBuffer -= pts;
			currentStamina = Mathf.Clamp(currentStamina + pts, 0, maxStamina);
		}
	}

	// ======== DAÑO ========

	public void TakeDamage(int amount)
	{
		if (!IsAlive) return;

		currentHealth -= amount;
		if (currentHealth < 0) currentHealth = 0;

		uiPlayerLife.UpdateText(currentHealth);

		if (!IsAlive)
			Die();
	}

	public void Heal(int healthToHeal)
	{
		if (currentHealth < maxHealth)
		{
			currentHealth += healthToHeal;

			if (currentHealth > maxHealth)
			{
				currentHealth = maxHealth;
			}

			uiPlayerLife.UpdateText(currentHealth);
		}
	}

	private void Die()
	{
		// Se pinta el hitbox de negro
		hitbox.GetComponent<Renderer>().material.color = Color.black;

		verticalVelocity = 0f;
	}

	// ======== RESPAWN ========

	private void Respawn()
	{
		// Stats
		currentHealth = maxHealth;
		currentStamina = maxStamina;
		uiPlayerLife.UpdateText(currentHealth);

		// Posición
		controller.enabled = false;
		transform.position = initialPosition;
		transform.rotation = initialRotation;
		controller.enabled = true;

		// Color original
		hitbox.GetComponent<Renderer>().material.color = originalColor;
	}
}
