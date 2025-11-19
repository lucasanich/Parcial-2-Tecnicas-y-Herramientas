using UnityEngine;

[DisallowMultipleComponent]
public class RedDotSightSimple : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;     // leave empty: auto-uses this.transform (Main Camera)
    public Transform muzzlePoint;         // optional: assign your MuzzlePoint

    [Header("Raycast")]
    public LayerMask mask = ~0;           // include walls/Default/Enemy; exclude Player
    public float maxDistance = 100f;

    [Header("Dot look")]
    [Tooltip("Diameter in world units. Start big, then shrink.")]
    public float dotDiameter = 0.12f;     // try 0.12, then 0.06 later
    public Color dotColor = Color.red;
    public float surfaceOffset = 0.02f;   // keep dot above the surface to avoid flicker
    public bool hideWhenNoHit = false;    // if true, hide when ray hits nothing

    Transform dot;
    Material dotMat;
    Camera cam;

    void Awake()
    {
        if (!cameraTransform) cameraTransform = transform;
        cam = GetComponent<Camera>() ?? Camera.main;
        EnsureDot();
    }

    void EnsureDot()
    {
        if (dot) return;

        // Make a tiny sphere (easier to see than a quad)
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "RedDot";
        DestroyImmediate(g.GetComponent<Collider>()); // no collider

        dot = g.transform;
        dot.localScale = Vector3.one * dotDiameter;

        // Unlit red material (works in Built-in/URP/HDRP)
        Shader s = Shader.Find("Unlit/Color");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("HDRP/Unlit");
        dotMat = new Material(s);
        if (dotMat.HasProperty("_BaseColor")) dotMat.SetColor("_BaseColor", dotColor); // URP/HDRP
        if (dotMat.HasProperty("_Color"))     dotMat.SetColor("_Color",     dotColor); // Built-in

        var mr = g.GetComponent<MeshRenderer>();
        mr.sharedMaterial = dotMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;

        // Put it on Ignore Raycast so it never interferes
        int ignore = LayerMask.NameToLayer("Ignore Raycast");
        if (ignore >= 0) g.layer = ignore;
    }

    void LateUpdate()
    {
        if (!cameraTransform) return;

        Vector3 origin = muzzlePoint ? muzzlePoint.position : cameraTransform.position;
        Vector3 dir    = cameraTransform.forward;

        bool hasHit = Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, mask, QueryTriggerInteraction.Ignore);

        Vector3 pos = hasHit ? hit.point + hit.normal * surfaceOffset
                             : origin + dir * maxDistance;

        dot.position = pos;
        dot.localScale = Vector3.one * dotDiameter;
        dot.gameObject.SetActive(!hideWhenNoHit || hasHit);
    }
}
