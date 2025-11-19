using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
	[SerializeField] SoldierSO soldierSO;
	[SerializeField] EnemyAI enemyAI;

	public int maxHealth = 50;
	public int currentHealth;

	void Awake()
	{
		maxHealth = soldierSO.enemyMaxHealth;
		currentHealth = maxHealth;
	}

	public void TakeDamage(int damage)
	{
		currentHealth -= Mathf.Max(0, damage);

		if (currentHealth <= 0)
		{
			currentHealth = 0;
			Die();
			Debug.Log("dead");
			return;
		}
		else
		{
			Debug.Log("damage");
		}

		enemyAI.OnExternalDamage();
	}

	void Die()
	{
		enemyAI.SetState(EnemyAI.EnemyState.Dead);
	}
}
