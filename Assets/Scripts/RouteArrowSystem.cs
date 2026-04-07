using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Places a trail of directional 3D arrows along the route drawn by SimpleRouteVisualizer.
///
/// Setup:
///   1. Add this script to the SAME GameObject as SimpleRouteVisualizer.
///   2. Assign the SimpleRouteVisualizer field in the Inspector.
///   3. Hit Play — arrows appear automatically when a route is drawn.
///
/// No prefab or external assets required — the arrow mesh is built procedurally.
/// </summary>
public class RouteArrowSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SimpleRouteVisualizer routeVisualizer;

    [Header("Arrow Appearance")]
    [SerializeField] private Color arrowColor = new Color(0.1f, 0.48f, 1f, 1f);
    [SerializeField] private float arrowScale = 4f;

    [Header("Glow")]
    [Tooltip("Emission multiplier. Requires a Bloom post-processing volume in your scene to see the glow. 0 = no glow.")]
    [SerializeField] private float glowIntensity = 3f;

    [Header("Placement")]
    [Tooltip("Distance in metres between each arrow along the route.")]
    [SerializeField] private float spacingMetres = 6f;

    [Tooltip("Height offset above the route geometry points (metres).")]
    [SerializeField] private float heightOffset = 1.5f;

    [Header("Options")]
    [Tooltip("Hide the LineRenderer when arrows are shown.")]
    [SerializeField] private bool hideLineRenderer = true;

    [Header("Performance")]
    [SerializeField] private int initialPoolSize = 300;

    // ── Internals ──────────────────────────────────────────────────────────
    readonly List<GameObject> pool   = new();
    readonly List<GameObject> active = new();
    Mesh     arrowMesh;
    Material arrowMat;

    // ═══════════════════════════════════════════════════════════════════════
    // LIFECYCLE
    // ═══════════════════════════════════════════════════════════════════════

    void Start()
    {
        if (routeVisualizer == null)
        {
            Debug.LogError("[RouteArrowSystem] routeVisualizer is not assigned.");
            return;
        }

        arrowMesh = BuildArrowMesh();
        arrowMat  = BuildMaterial();

        for (int i = 0; i < initialPoolSize; i++)
            pool.Add(CreatePooledArrow());

        routeVisualizer.OnRouteGeometryReady += OnGeometryReady;
    }

    void OnDestroy()
    {
        if (routeVisualizer != null)
            routeVisualizer.OnRouteGeometryReady -= OnGeometryReady;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // ROUTE HANDLER
    // ═══════════════════════════════════════════════════════════════════════

    void OnGeometryReady(Vector3[] worldPoints)
    {
        ReturnAllToPool();

        if (hideLineRenderer)
        {
            var lr = routeVisualizer.GetComponent<LineRenderer>();
            if (lr != null) lr.enabled = false;
        }

        var samples = ArcLengthSample(worldPoints, spacingMetres);

        foreach (var (pos, dir) in samples)
        {
            var arrow = Acquire();
            arrow.transform.position = pos + Vector3.up * heightOffset;

            if (dir.sqrMagnitude > 0.001f)
                arrow.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            arrow.SetActive(true);
            active.Add(arrow);
        }

        Debug.Log($"[RouteArrowSystem] Placed {active.Count} arrows at {spacingMetres}m intervals.");
    }

    // ═══════════════════════════════════════════════════════════════════════
    // ARC-LENGTH SAMPLING
    // Resamples the non-uniform Mapbox polyline at a fixed spacing.
    // ═══════════════════════════════════════════════════════════════════════

    static List<(Vector3 pos, Vector3 dir)> ArcLengthSample(Vector3[] pts, float spacing)
    {
        var result = new List<(Vector3, Vector3)>();
        if (pts == null || pts.Length < 2) return result;

        float accumulated = 0f;   // distance walked so far along the polyline
        float nextTarget  = 0f;   // cumulative distance at which to place the next arrow

        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 a      = pts[i];
            Vector3 b      = pts[i + 1];
            float   segLen = Vector3.Distance(a, b);

            if (segLen < 0.001f) continue;

            Vector3 dir = (b - a) / segLen;   // unit direction for this segment

            // Place as many arrows as fit inside this segment
            while (nextTarget <= accumulated + segLen)
            {
                float t   = (nextTarget - accumulated) / segLen;
                Vector3 p = Vector3.Lerp(a, b, t);
                result.Add((p, dir));
                nextTarget += spacing;
            }

            accumulated += segLen;
        }

        return result;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // OBJECT POOL
    // ═══════════════════════════════════════════════════════════════════════

    void ReturnAllToPool()
    {
        foreach (var a in active) { a.SetActive(false); pool.Add(a); }
        active.Clear();
    }

    GameObject Acquire()
    {
        if (pool.Count > 0)
        {
            var go = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);
            return go;
        }

        Debug.LogWarning("[RouteArrowSystem] Pool exhausted — expanding. Consider increasing initialPoolSize.");
        return CreatePooledArrow();
    }

    GameObject CreatePooledArrow()
    {
        var go = new GameObject("RouteArrow");
        go.transform.SetParent(routeVisualizer.transform, false);
        go.transform.localScale = Vector3.one * arrowScale;

        var mf = go.AddComponent<MeshFilter>();
        mf.mesh = arrowMesh;

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial     = arrowMat;
        mr.shadowCastingMode  = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows     = false;

        go.SetActive(false);
        return go;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // PROCEDURAL CHEVRON MESH
    //
    // Flat chevron lying in the XZ plane, tip pointing in +Z.
    // LookRotation(direction, up) orients the +Z axis along the route,
    // so the tip always faces the direction of travel.
    // Double-sided (front + back triangles) for visibility from any angle.
    //
    //        * 0  ← tip (leading edge, direction of travel)
    //       / \
    //      /   \
    //    1*     *5  ← outer wings
    //     |     |
    //    2*     *4  ← arm backs
    //       \ /
    //        *3  ← centre notch (V-cutout gives the chevron shape)
    // ═══════════════════════════════════════════════════════════════════════

    static Mesh BuildArrowMesh()
    {
        var vertices = new Vector3[]
        {
            new( 0.00f, 0f,  0.40f),   // 0  tip
            new( 0.50f, 0f,  0.00f),   // 1  right outer wing
            new( 0.30f, 0f, -0.25f),   // 2  right arm back
            new( 0.00f, 0f, -0.05f),   // 3  centre notch  (V-cutout)
            new(-0.30f, 0f, -0.25f),   // 4  left arm back
            new(-0.50f, 0f,  0.00f),   // 5  left outer wing
        };

        var triangles = new int[]
        {
            // Front face (CCW from above)
            0, 1, 2,
            0, 2, 3,
            0, 3, 4,
            0, 4, 5,
            // Back face (reversed winding — visible from below)
            0, 2, 1,
            0, 3, 2,
            0, 4, 3,
            0, 5, 4,
        };

        var mesh = new Mesh { name = "RouteChevronMesh" };
        mesh.vertices  = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MATERIAL
    // Uses URP Lit with emission so the chevrons glow in supported scenes.
    // Bloom post-processing must be enabled on the URP camera for the halo
    // effect — without it the arrows are still bright and vivid.
    // ═══════════════════════════════════════════════════════════════════════

    Material BuildMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit")
                  ?? Shader.Find("Standard");

        if (shader == null)
        {
            Debug.LogError("[RouteArrowSystem] Could not find a suitable shader.");
            return new Material(Shader.Find("Standard"));
        }

        var mat = new Material(shader) { name = "RouteArrowMat" };

        mat.SetColor("_BaseColor", arrowColor);
        mat.SetColor("_Color",     arrowColor);

        // Emission — colour values > 1 (HDR) trigger Bloom if it is active
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", arrowColor * glowIntensity);

        mat.enableInstancing = true;
        return mat;
    }
}
