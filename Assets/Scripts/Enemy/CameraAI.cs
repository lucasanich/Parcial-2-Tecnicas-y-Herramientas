using UnityEngine;

public class CameraAI : MonoBehaviour, IDamageable
{
	[Header("Values")]
	[SerializeField] int vida;
	[SerializeField] bool isDestroyed;
	[SerializeField] int visionAngle;
	[SerializeField] int visionScope;

	[Header("References")]
	[SerializeField] SurveillanceCameraSO scSO;
	[SerializeField] private GameObject player;
	[SerializeField] private Transform pivot;
	[SerializeField] private Renderer rend;
	[SerializeField] private LayerMask obstructionMask;

	public bool playerDetected;

	// Lista de todos los enemigos
	private EnemyAI[] enemyAIs;

	void Start()
	{
		vida = scSO.cameraHealth;
		isDestroyed = false;
		visionAngle = scSO.cameraVisionAngle;
		visionScope = scSO.cameraVisionScope;

		player = GameObject.FindGameObjectWithTag("Player");
		rend = GetComponent<Renderer>();

		enemyAIs = FindObjectsOfType<EnemyAI>();
	}

	void Update()
	{
		if (isDestroyed || !player) return;

		Vector3 toPlayer = player.transform.position - transform.position;
		float distance = toPlayer.magnitude;
		Vector3 dirToPlayer = toPlayer.normalized;

		float angle = Vector3.Angle(transform.forward, dirToPlayer);
		bool withinAngle = angle <= visionAngle / 2f;
		bool withinDistance = distance <= visionScope;

		playerDetected = false;

		if (withinAngle && withinDistance)
		{
			if (!Physics.Raycast(transform.position, dirToPlayer, distance, obstructionMask))
			{
				playerDetected = true;
				Debug.Log("Jugador detectado!");

				// ---- NUEVO ----
				foreach (EnemyAI ai in enemyAIs)
				{
					// no tocar muertos
					if (ai.CurrentState == EnemyAI.EnemyState.Dead)
						continue;

					// no bajar al que ya está persiguiendo
					if (ai.CurrentState == EnemyAI.EnemyState.Chase)
						continue;

					ai.SetState(EnemyAI.EnemyState.Alert);
				}
				// ----------------

				Debug.DrawRay(transform.position, dirToPlayer * distance, Color.red);

				if (pivot != null)
					pivot.LookAt(player.transform.position);
				else
					transform.LookAt(player.transform.position);
			}
			else
			{
				Debug.DrawRay(transform.position, dirToPlayer * distance, Color.yellow);
			}
		}
		else
		{
			Debug.DrawRay(transform.position, dirToPlayer * visionScope, Color.green);
		}
	}

	public void TakeDamage(int damage)
	{
		vida -= damage;
		if (vida <= 0)
		{
			isDestroyed = true;
			if (rend != null)
				rend.material.color = Color.black;
		}
	}

	void OnDrawGizmos()
	{
		if (isDestroyed) return;

		Gizmos.color = playerDetected ? Color.red : Color.green;

		Vector3 origin = transform.position;
		Vector3 forward = transform.forward;

		Quaternion leftRot = Quaternion.AngleAxis(-visionAngle / 2f, Vector3.up);
		Quaternion rightRot = Quaternion.AngleAxis(visionAngle / 2f, Vector3.up);

		Vector3 leftBoundary = leftRot * forward * visionScope;
		Vector3 rightBoundary = rightRot * forward * visionScope;

		Gizmos.DrawRay(origin, leftBoundary);
		Gizmos.DrawRay(origin, rightBoundary);

		int segments = 20;
		Vector3 prevPoint = origin + leftBoundary;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			float ang = Mathf.Lerp(-visionAngle / 2f, visionAngle / 2f, t);
			Quaternion rot = Quaternion.AngleAxis(ang, Vector3.up);
			Vector3 point = origin + rot * forward * visionScope;
			Gizmos.DrawLine(prevPoint, point);
			prevPoint = point;
		}
	}
}
