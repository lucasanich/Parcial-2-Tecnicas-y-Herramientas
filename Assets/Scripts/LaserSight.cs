using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserSight : MonoBehaviour
{
    public Transform muzzle;
    public float maxDistance = 100f;
    public LayerMask mask = ~0;

    LineRenderer lr;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.alignment = LineAlignment.View;
        lr.numCapVertices = 4;
    }

    void LateUpdate()
    {
        if (!muzzle) return;
        Vector3 origin = muzzle.position;
        Vector3 dir = transform.forward;
        Vector3 end = origin + dir * maxDistance;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, mask, QueryTriggerInteraction.Ignore))
            end = hit.point;

        lr.SetPosition(0, origin);
        lr.SetPosition(1, end);
    }
}
