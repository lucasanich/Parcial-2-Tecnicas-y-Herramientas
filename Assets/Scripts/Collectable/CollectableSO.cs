using UnityEngine;

[CreateAssetMenu(fileName = "CollectableSO", menuName = "Scriptable Objects/CollectableSO")]
public class CollectableSO : ScriptableObject
{
	[Header("Settings")]
	public string collectableName;
	public int collectableValue;
}
