using TMPro;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(CharacterController))]
public class EnemyAI : MonoBehaviour
{
	[Header("References")]
	public SoldierSO soldierSO;
	public Transform player;
	public LayerMask obstructionMask;
	public TextMeshProUGUI stateText;

	[Header("Stats")]
	public float viewRadius = 12f;
	[Range(0f, 360f)] public float viewAngle = 110f;
	public float rotationSharpness = 8f;

	[Header("Speeds")]
	public float patrolSpeed = 3f;
	public float chaseSpeed = 6f;

	[Header("Patrol")]
	public Transform[] patrolPoints;
	public float waitTimeAtPoint = 3f;
	private int patrolIndex = 0;
	private float waitTimer = 0f;

	[Header("Alert")]
	public float alertDuration = 3f;
	private float alertTimer = 0f;

	[Header("Stun")]
	public float timeToStun = 1.0f;
	private float stunTimer = 0f;

	[Header("Combat")]
	public float fireRate = 1f;
	public int bulletDamage = 10;
	public float fireRange = 20f;
	private float fireCooldown = 0f;

	[Header("Collision/Stop")]
	public float stopBuffer = 0.3f; // extra margin so never touches target

	[Header("State Flags")]
	public bool canSeePlayer;
	public bool isChasing;

	private NavMeshAgent agent;
	private CharacterController controller;

	public enum EnemyState
	{
		Patrol,
		Normal,
		Alert,
		Chase,
		Damaged,
		Dead
	}

	private EnemyState currentState = EnemyState.Patrol;
	private EnemyState prevState = EnemyState.Patrol;

	public EnemyState CurrentState => currentState;

	// =====================================================================
	// AWAKE
	// =====================================================================
	void Awake()
	{
		controller = GetComponent<CharacterController>();
		agent = GetComponent<NavMeshAgent>();

		viewRadius = soldierSO.enemyViewRadius;
		viewAngle = soldierSO.enemyViewAngle;

		agent.speed = patrolSpeed;
		agent.angularSpeed = rotationSharpness * 10f;

		// precise immediate braking when needed
		agent.autoBraking = true;
	}

	// =====================================================================
	// START
	// =====================================================================
	void Start()
	{
		player = GameObject.FindGameObjectWithTag("Player")?.transform;
		UpdateStateText();

		if (patrolPoints != null && patrolPoints.Length > 0)
			agent.SetDestination(patrolPoints[0].position);
	}

	// =====================================================================
	// UPDATE
	// =====================================================================
	void Update()
	{
		if (GameManager.GetIsPaused()) return;
		if (!player || !agent) return;

		// cooldowns
		if (fireCooldown > 0) fireCooldown -= Time.deltaTime;

		// detection runs every frame (dot-product method)
		DetectPlayerDot();

		switch (currentState)
		{
			case EnemyState.Patrol:
				PatrolBehaviour();
				if (canSeePlayer)
				{
					AlertNearbyEnemies();
					ChangeState(EnemyState.Chase);
				}
				break;

			case EnemyState.Normal:
				if (canSeePlayer)
				{
					AlertNearbyEnemies();
					ChangeState(EnemyState.Chase);
				}
				break;

			case EnemyState.Alert:
				agent.isStopped = true;

				// if sees player during alert -> immediate chase
				if (canSeePlayer)
				{
					AlertNearbyEnemies();
					ChangeState(EnemyState.Chase);
					break;
				}

				alertTimer -= Time.deltaTime;
				if (alertTimer <= 0f)
				{
					// if any other sensor/entity sees the player -> chase, else resume patrol
					if (SomeoneSeesPlayer())
					{
						AlertNearbyEnemies();
						ChangeState(EnemyState.Chase);
					}
					else
					{
						ChangeState(EnemyState.Patrol);
					}
				}
				break;

			case EnemyState.Chase:
				ChaseBehaviour();
				break;

			case EnemyState.Damaged:
				stunTimer -= Time.deltaTime;
				if (stunTimer <= 0f)
				{
						ChangeState(EnemyState.Chase);
				}
				break;

			case EnemyState.Dead:
				// nothing
				return;
		}
	}

	// =====================================================================
	// DETECCIÓN (DOT + raycast)
	// =====================================================================
	void DetectPlayerDot()
	{
		canSeePlayer = false;
		if (!player) return;

		Vector3 toPlayer = player.position - transform.position;
		float dist = toPlayer.magnitude;
		if (dist > viewRadius) return;

		Vector3 dir = toPlayer.normalized;
		Vector3 forward = transform.forward;

		float dot = Vector3.Dot(forward, dir);
		float minDot = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);

		if (dot >= minDot)
		{
			// raycast check — ignore triggers
			if (!Physics.Raycast(transform.position + Vector3.up * 0.8f, dir, dist, obstructionMask))
			{
				canSeePlayer = true;
			}
		}
	}

	// =====================================================================
	// PATROL
	// =====================================================================
	void PatrolBehaviour()
	{
		if (patrolPoints == null || patrolPoints.Length == 0) return;

		agent.speed = patrolSpeed;

		if (!agent.pathPending && agent.remainingDistance < 0.4f)
		{
			waitTimer += Time.deltaTime;
			if (waitTimer >= waitTimeAtPoint)
			{
				patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
				agent.SetDestination(patrolPoints[patrolIndex].position);
				waitTimer = 0f;
			}
		}
	}

	// =====================================================================
	// CHASE (frena INMEDIATAMENTE y rota mientras está detenido)
	// =====================================================================
	void ChaseBehaviour()
	{
		// ensure agent is trying to reach the player
		agent.speed = chaseSpeed;
		agent.autoBraking = false; // let us manually handle stopping logic

		// compute real stopping threshold so we never physically touch the player
		float desiredStopping = agent.stoppingDistance;
		float minStop = desiredStopping + agent.radius + stopBuffer;

		float dist = Vector3.Distance(transform.position, player.position);

		// if within minStop -> force immediate stop and rotate to face player
		if (dist <= minStop)
		{
			// immediate stop: stop agent, clear its path and zero velocity so no physics pushing
			agent.isStopped = true;
			agent.ResetPath();

			// zero agent velocity (prevents sliding/physics pushes)
#if UNITY_2019_1_OR_NEWER
			agent.velocity = Vector3.zero;
#endif

			// rotate to face player smoothly while stopped
			Vector3 lookDir = player.position - transform.position;
			lookDir.y = 0f;
			if (lookDir.sqrMagnitude > 0.001f)
			{
				Quaternion targetRot = Quaternion.LookRotation(lookDir, Vector3.up);
				transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSharpness);
			}
		}
		else
		{
			// resume movement toward player (immediate movement, no smoothing acceleration)
			if (agent.isStopped)
			{
				// clear old path and resume
				agent.isStopped = false;
			}
			agent.SetDestination(player.position);
		}

		// shoot only if has line of sight (canSeePlayer)
		if (canSeePlayer)
			TryShoot();
	}

	// =====================================================================
	// DISPARO
	// =====================================================================
	void TryShoot()
	{
		if (fireCooldown > 0f) return;

		fireCooldown = fireRate;
		Vector3 origin = transform.position + Vector3.up * 1.2f;
		Vector3 direction = (player.position + Vector3.up * 1f - origin).normalized;

		if (Physics.Raycast(origin, direction, out RaycastHit hit, fireRange))
		{
			// debug
			Debug.DrawRay(origin, direction * fireRange, Color.red, 0.2f);

			if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("PlayerHitbox"))
			{
				int finalDamage = Random.Range(bulletDamage - 1, bulletDamage + 1);
				var pc = player.GetComponent<PlayerController>();
				if (pc != null) pc.TakeDamage(finalDamage);
			}
		}
	}

	// =====================================================================
	// ALGUIEN VE AL JUGADOR?
	// =====================================================================
	bool SomeoneSeesPlayer()
	{
		// Enemigos
		EnemyAI[] enemies = FindObjectsOfType<EnemyAI>();
		foreach (var e in enemies)
			if (e.canSeePlayer && e.currentState != EnemyState.Dead)
				return true;

		// Cámaras
		CameraAI[] cams = FindObjectsOfType<CameraAI>();
		foreach (var c in cams)
			if (c.enabled && c.gameObject.activeInHierarchy && c.playerDetected)
				return true;

		return false;
	}

	// =====================================================================
	// CAMBIO DE ESTADO
	// =====================================================================
	void ChangeState(EnemyState newState)
	{
		if (currentState == EnemyState.Dead) return;
		if (currentState == newState) return;

		// store previous state (used after stun ends to decide next)
		prevState = currentState;
		currentState = newState;
		UpdateStateText();

		switch (newState)
		{
			case EnemyState.Patrol:
				agent.autoBraking = true;
				agent.isStopped = false;
				agent.speed = patrolSpeed;
				agent.stoppingDistance = 0.5f;
				if (patrolPoints != null && patrolPoints.Length > 0)
					agent.SetDestination(patrolPoints[patrolIndex].position);
				break;

			case EnemyState.Alert:
				agent.autoBraking = true;
				agent.isStopped = true;
				agent.stoppingDistance = 0.5f;
				alertTimer = alertDuration;
				break;

			case EnemyState.Chase:
				agent.autoBraking = false; // we handle stopping manually
				agent.isStopped = false;
				agent.speed = chaseSpeed;
				agent.stoppingDistance = 2.0f;
				agent.SetDestination(player.position);
				isChasing = true;
				break;

			case EnemyState.Damaged:
				agent.autoBraking = true;
				agent.isStopped = true;
				stunTimer = timeToStun;
				break;

			case EnemyState.Dead:
				agent.isStopped = true;
				agent.ResetPath();
				break;
		}
	}

	// =====================================================================
	// ALERTAR A TODOS LOS ENEMIGOS
	// =====================================================================
	void AlertNearbyEnemies()
	{
		EnemyAI[] all = FindObjectsOfType<EnemyAI>();
		foreach (var enemy in all)
		{
			if (enemy == this) continue;
			if (enemy.currentState == EnemyState.Patrol)
				enemy.ChangeState(EnemyState.Alert);
		}
	}

	// =====================================================================
	// SETTERS / EXTERNAL
	// =====================================================================
	public void SetState(EnemyState newState)
	{
		ChangeState(newState);
	}

	// Optional: helper used by EnemyHealth when taking damage to ensure immediate reaction
	public void OnExternalDamage()
	{
		if (currentState == EnemyState.Dead)
			return;

		if (currentState == EnemyState.Patrol || currentState == EnemyState.Chase)
		{
			ChangeState(EnemyState.Damaged);
			return;
		}

		// Para cualquier otro estado → comportamiento estándar
		ChangeState(EnemyState.Damaged);
	}

	// =====================================================================
	// UI ESTADO
	// =====================================================================
	void UpdateStateText()
	{
		if (!stateText) return;

		switch (currentState)
		{
			case EnemyState.Patrol: stateText.color = Color.cyan; break;
			case EnemyState.Normal: stateText.color = Color.green; break;
			case EnemyState.Alert: stateText.color = Color.yellow; break;
			case EnemyState.Chase: stateText.color = new Color(1f, 0.5f, 0f); break;
			case EnemyState.Damaged: stateText.color = Color.red; break;
			case EnemyState.Dead: stateText.color = Color.black; break;
		}

		stateText.text = currentState.ToString();
	}

	// =====================================================================
	// GIZMOS
	// =====================================================================
	void OnDrawGizmos()
	{
		if (player == null) return;

		Gizmos.color = canSeePlayer ? Color.red : Color.green;

		Vector3 forward = transform.forward * viewRadius;

		Quaternion leftRot = Quaternion.AngleAxis(-viewAngle / 2, Vector3.up);
		Vector3 leftBoundary = leftRot * transform.forward * viewRadius;

		Quaternion rightRot = Quaternion.AngleAxis(viewAngle / 2, Vector3.up);
		Vector3 rightBoundary = rightRot * transform.forward * viewRadius;

		Gizmos.DrawRay(transform.position, forward);
		Gizmos.DrawRay(transform.position, leftBoundary);
		Gizmos.DrawRay(transform.position, rightBoundary);

		int segments = 20;
		Vector3 prev = transform.position + leftBoundary;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			float ang = Mathf.Lerp(-viewAngle / 2, viewAngle / 2, t);
			Quaternion rot = Quaternion.AngleAxis(ang, Vector3.up);
			Vector3 point = transform.position + rot * transform.forward * viewRadius;
			Gizmos.DrawLine(prev, point);
			prev = point;
		}
	}
}
