using UnityEngine;

public class Collectable : MonoBehaviour
{
	[Header("Values")]
	[SerializeField] string collectableName;
	[SerializeField] int collectableValue;

	[Header("References")]
	[SerializeField] private CollectableSO collectableSO;
	[SerializeField] GameObject player;



	private void Start()
	{
		collectableName = collectableSO.collectableName;
		collectableValue = collectableSO.collectableValue;

		player = GameObject.FindGameObjectWithTag("Player");
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.tag == "Player")
		{
			if (tag == "Health")
			{
				player.GetComponent<PlayerController>().Heal(collectableValue);
			}
			else if (tag == "Bullets")
			{
				Camera.main.GetComponent<Pistol>().TakeAmmo(collectableValue);
			}
				
			Destroy(gameObject);
		}
	}


}
