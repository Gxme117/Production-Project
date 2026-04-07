using UnityEngine;
using CesiumForUnity;
using Unity.Mathematics;  // For double3

[RequireComponent(typeof(TrailRenderer))]
public class GroundTrail : MonoBehaviour
{
    public TrailRenderer trail;
    public float heightAboveGround = 0.1f;
    public int maxPoints = 500;
    public LayerMask terrainLayer = -1;  // For raycast (all layers)

    private CesiumGlobeAnchor anchor;
    private float originalTime;

    void Awake()
    {
        trail = GetComponent<TrailRenderer>();
        anchor = gameObject.AddComponent<CesiumGlobeAnchor>();
        
        // Fix obsolete height: Set via longitudeLatitudeHeight.z
        var llh = anchor.longitudeLatitudeHeight;
        anchor.longitudeLatitudeHeight = new double3(llh.x, llh.y, heightAboveGround);
        
        anchor.detectTransformChanges = true;  // Auto-sync Transform to globe
        anchor.adjustOrientationForGlobeWhenMoving = true;  // Keep upright on curves
        
        originalTime = trail.time;  // Store for length limiting
    }

    void LateUpdate()
    {
        // Optional: Raycast for exact terrain snap (uncomment for hilly areas like Leeds)
        /*
        Vector3 worldPos = transform.position;
        Ray ray = new Ray(worldPos + Vector3.up * 1000f, Vector3.down);  // From above down
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, terrainLayer))
        {
            worldPos = hit.point + Vector3.up * heightAboveGround;
            // Update anchor position (ECEF)
            anchor.positionGlobeFixed = new double3(worldPos.x, worldPos.y, worldPos.z);
            anchor.Sync();
        }
        */

        // Limit trail length (can't set positionCount directly)
        if (GetTrailLength() > maxPoints * trail.minVertexDistance)
        {
            trail.time = 0f;  // Clear instantly
            trail.Clear();    // Remove all points
            trail.time = originalTime;  // Restore fade time
        }
    }

    // Helper: Calculate approximate trail length (from Unity docs/forums)
    private float GetTrailLength()
    {
        Vector3[] points = new Vector3[trail.positionCount];
        trail.GetPositions(points);  // ← This is the real method!
        if (points.Length < 2) return 0f;
        
        float length = 0f;
        Vector3 start = points[0];
        for (int i = 1; i < points.Length; i++)
        {
            length += Vector3.Distance(start, points[i]);
            start = points[i];
        }
        return length;
    }
}