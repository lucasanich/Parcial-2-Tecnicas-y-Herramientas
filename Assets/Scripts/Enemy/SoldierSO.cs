using UnityEngine;

[CreateAssetMenu(fileName = "SoldierSO", menuName = "Scriptable Objects/SoldierSO")]
public class SoldierSO : ScriptableObject
{
    public int enemyMaxHealth;
    public int enemyViewRadius;
    public int enemyViewAngle;
}
