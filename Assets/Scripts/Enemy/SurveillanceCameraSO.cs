using UnityEngine;

[CreateAssetMenu(fileName = "SurveillanceCameraSO", menuName = "Scriptable Objects/SurveillanceCameraSO")]
public class SurveillanceCameraSO : ScriptableObject
{
    public int cameraHealth;
    public int cameraVisionAngle;
    public int cameraVisionScope;
}
