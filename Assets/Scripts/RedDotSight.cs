using UnityEngine;

[DisallowMultipleComponent]
public class RedDotSight : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;      // leave empty to auto-use this.transform
    public Transform muzzlePoint;          // optional; if set, ray starts here

    [Header("Raycast")]
    public LayerMask mask = ~0;            // include walls, enemies; exclude Player
    public float maxDistance = 100f;

    [Header("Dot look")]
    public float dotSize = 0.06f;          // world units
    public Color dotColor = Color.red;
    public float surfaceOffset = 0.01f;    // avoid z-fighting

    Transform dot;
    Material dotMat;

    void Awake()
    {
        if (!cameraTransform) cameraTransform = transform;
        EnsureDot();
    }

    void LateUpdate()
    {
        if (!cameraTransform) return;

        Vector3 origin = muzzlePoint ? muzzlePoint.position : cameraTransform.position;
        Vector3 dir = cameraTransform.forward;
        Vector3 pos = origin + dir * maxDistance;
        Vector3 normal = -dir;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, mask, QueryTriggerInteraction.Ignore))
        {
            pos = hit.point + hit.normal * surfaceOffset;
            normal = hit.normal;
        }

        dot.position = pos;
        // billboard to camera so it's always visible
        dot.LookAt(cameraTransform.position, Vector3.up);
        dot.localScale = Vector3.one * dotSize;
    }

    void EnsureDot()
    {
        // create quad
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "RedDot";
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(null, false);
        dot = go.transform;

        // unlit red material (pipeline-agnostic best effort)
        Shader s = Shader.Find("Unlit/Color");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("HDRP/Unlit");
        dotMat = new Material(s);
        dotMat.SetColor("_BaseColor", dotColor); // URP/HDRP
        if (dotMat.HasProperty("_Color")) dotMat.SetColor("_Color", dotColor); // Built-in
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = dotMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }
}
