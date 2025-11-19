using UnityEngine;

public class Billboarding : MonoBehaviour
{
	private void Update()
	{
		BillboardingLogic();
	}
	private void BillboardingLogic()
	{
		Vector3 targetDir = Camera.main.transform.position - transform.position;
		Vector3 rotation = Quaternion.LookRotation(targetDir).eulerAngles;
		transform.rotation = Quaternion.Euler(0, rotation.y, 0);
	}
}
