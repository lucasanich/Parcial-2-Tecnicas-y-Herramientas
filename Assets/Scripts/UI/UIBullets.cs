using UnityEngine;

using TMPro;

public class UIBullets : MonoBehaviour
{
	[SerializeField] TextMeshProUGUI bulletsText;


	public void UpdateText(int newBulletAmount, int reserveAmmo)
	{
		bulletsText.text = reserveAmmo + " / " + newBulletAmount;
	}
}
