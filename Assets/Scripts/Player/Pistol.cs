using UnityEngine;
using UnityEngine.InputSystem;

[AddComponentMenu("Combat/Pistol (Raycast)")]
[DisallowMultipleComponent]
public class Pistol : MonoBehaviour
{
	[Header("References")]
	public Transform cameraTransform;
	public Transform muzzlePoint;
	public UIBullets uiBullets;
	public PlayerController playerController;

	[Header("Pistol Stats (editable)")]
	[Min(0.01f)] public float cadence = 3f;
	[Min(0f)] public float range = 50f;
	[Min(1)] public int damage = 25;

	[Header("Ammo")]
	public int magazineSize = 15;
	public int reserveSize = 15;

	public int currentAmmo;
	public int reserveAmmo;

	public float reloadTime = 1f;
	private bool isReloading;
	private float reloadEndTime;

	[Header("Effects (optional)")]
	public GameObject impactPrefab;
	public ParticleSystem muzzleFlash;

	[Header("Hit Detection")]
	public LayerMask hittableLayers = ~0;

	[Header("Debug")]
	public bool drawDebugRay = true;

	float lastShotTime = -999f;

	InputAction fireAction;
	InputAction reloadAction;
	InputAction respawnAmmoAction;   // F1

	// -------------------- LIFECYCLE --------------------

	void Reset() { AutoWireCamera(); AutoFindOrCreateMuzzlePoint(); }

	void Awake()
	{
		if (!cameraTransform) AutoWireCamera();
		if (!muzzlePoint) AutoFindOrCreateMuzzlePoint();

		currentAmmo = magazineSize;
		reserveAmmo = reserveSize;

		uiBullets.UpdateText(currentAmmo, reserveAmmo);
	}

	void OnEnable()
	{
		// Disparo
		fireAction = new InputAction("Fire", InputActionType.Button);
		fireAction.AddBinding("<Mouse>/leftButton");
		fireAction.AddBinding("<Gamepad>/rightTrigger");
		fireAction.performed += OnFirePerformed;
		fireAction.Enable();

		// Recarga manual con R
		reloadAction = new InputAction("Reload", InputActionType.Button);
		reloadAction.AddBinding("<Keyboard>/r");
		reloadAction.performed += _ => TryReload();
		reloadAction.Enable();

		// Restaurar balas con F1
		respawnAmmoAction = new InputAction("RespawnAmmo", InputActionType.Button);
		respawnAmmoAction.AddBinding("<Keyboard>/f1");
		respawnAmmoAction.performed += _ => ResetAmmoOnRespawn();
		respawnAmmoAction.Enable();
	}

	void OnDisable()
	{
		fireAction?.Disable(); fireAction?.Dispose();
		reloadAction?.Disable(); reloadAction?.Dispose();
		respawnAmmoAction?.Disable(); respawnAmmoAction?.Dispose();
	}

	void Update()
	{
		if (GameManager.GetIsPaused()) return;

		if (isReloading && Time.time >= reloadEndTime)
			FinishReload();

		if (drawDebugRay && cameraTransform)
		{
			Vector3 origin = muzzlePoint ? muzzlePoint.position : cameraTransform.position;
			Debug.DrawRay(origin, cameraTransform.forward * Mathf.Min(range, 100f), Color.yellow);
		}
	}

	// -------------------- SHOOT --------------------

	void OnFirePerformed(InputAction.CallbackContext ctx) => TryFire();

	void TryFire()
	{
		if (GameManager.GetIsPaused()) return;

		if (!playerController.IsAlive) return;
		if (isReloading) return;

		float cooldown = 1f / Mathf.Max(0.01f, cadence);
		if (Time.time - lastShotTime < cooldown) return;

		if (currentAmmo <= 0)
		{
			Debug.Log("Cargador vacío.");
			return; // NO recarga automática
		}

		lastShotTime = Time.time;
		Fire();
	}

	public void TakeAmmo(int ammoAmount)
	{
		if (ammoAmount <= 0) return;

		// La reserva NO tiene límite
		reserveAmmo += ammoAmount;

		// Si estaba recargando, cancelar para evitar inconsistencias
		if (isReloading)
			isReloading = false;

		uiBullets.UpdateText(currentAmmo, reserveAmmo);

		Debug.Log($"Ammo recogida: +{ammoAmount}. → {currentAmmo}/{reserveAmmo}");
	}

	void Fire()
	{
		currentAmmo--;
		uiBullets.UpdateText(currentAmmo, reserveAmmo);

		if (muzzleFlash) muzzleFlash.Play();

		Vector3 origin = muzzlePoint ? muzzlePoint.position
			: (cameraTransform ? cameraTransform.position : transform.position);
		Vector3 dir = cameraTransform ? cameraTransform.forward : transform.forward;

		if (Physics.Raycast(origin, dir, out RaycastHit hit, range, hittableLayers, QueryTriggerInteraction.Ignore))
		{
			if (impactPrefab)
				Instantiate(impactPrefab, hit.point, Quaternion.LookRotation(hit.normal));

			var damageable = hit.collider.GetComponentInParent<IDamageable>();

			if (damageable != null && hit.collider.tag != "Player")
			{
				damageable.TakeDamage(damage);
			}

			if (hit.rigidbody && !hit.rigidbody.isKinematic)
				hit.rigidbody.AddForceAtPosition(dir * 50f, hit.point, ForceMode.Impulse);
		}
	}

	// -------------------- RELOAD --------------------

	void TryReload()
	{
		if (GameManager.GetIsPaused()) return;
		if (isReloading) return;
		if (currentAmmo >= magazineSize) return;
		if (reserveAmmo <= 0) return;

		isReloading = true;
		reloadEndTime = Time.time + reloadTime;

		Debug.Log("Recargando...");
	}

	void FinishReload()
	{
		isReloading = false;

		int needed = magazineSize - currentAmmo;
		int load = Mathf.Min(needed, reserveAmmo);

		currentAmmo = magazineSize;
		reserveAmmo -= magazineSize;

		uiBullets.UpdateText(currentAmmo, reserveAmmo);
	}

	// -------------------- RESPAWN (F1) --------------------

	public void ResetAmmoOnRespawn()
	{
		if (GameManager.GetIsPaused()) return;
		currentAmmo = magazineSize;
		reserveAmmo = reserveSize;

		uiBullets.UpdateText(currentAmmo, reserveAmmo);

		Debug.Log("Munición restaurada.");
	}

	// -------------------- HELPERS --------------------

	void AutoWireCamera()
	{
		var cam = GetComponentInChildren<Camera>() ?? Camera.main;
		cameraTransform = cam ? cam.transform : transform;
	}

	void AutoFindOrCreateMuzzlePoint()
	{
		var found = transform.Find("MuzzlePoint");
		if (found) { muzzlePoint = found; return; }

		var go = new GameObject("MuzzlePoint");
		go.transform.SetParent(transform, false);
		go.transform.localPosition = new Vector3(0f, -0.05f, 0.2f);
		go.transform.localRotation = Quaternion.identity;
		muzzlePoint = go.transform;
	}
}
