using UnityEngine;

using TMPro;

public class UIPlayerLife : MonoBehaviour
{
	[SerializeField] TextMeshProUGUI playerLifeText;


	public void UpdateText(int newPlayerLife)
	{
		playerLifeText.text = newPlayerLife.ToString();
	}
}
