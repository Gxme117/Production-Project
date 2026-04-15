using UnityEngine;
using CesiumForUnity;
using UnityEngine.SceneManagement; // Optional, for robustness

public class GPSSimulator : MonoBehaviour
{
    [Header("Cesium")]
    public CesiumGeoreference georeference;

    [Header("Simulation")]
    public float speed = 20f; // m/s (walking speed)
    public bool autoWalk = false; // If true, moves in a fixed direction without input
    public Vector2 direction = new Vector2(0,1); // North by default

    private void Reset()
    {
        georeference = FindFirstObjectByType<CesiumGeoreference>();
    }

    private void Awake()
    {
        //Fallback in case Reset() isn't called (e.g., script added at runtime)
        if (georeference == null)
            georeference = FindFirstObjectByType<CesiumGeoreference>();

#if !UNITY_EDITOR
        // On device, LiveGPSTracker handles position via CesiumGeoreference.
        // GPSSimulator is editor-only — disable it so it doesn't interfere.
        enabled = false;
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR
        // Editor-only: WASD moves the Cesium world for testing.
        // Camera look is handled by the XR Device Simulator (right-click + drag).
        Vector2 input = new(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        if (input.sqrMagnitude < 0.01f) return;

        Camera cam = Camera.main;
        if (cam == null || georeference == null) return;

        Vector3 flat = cam.transform.forward;
        flat.y = 0;
        flat.Normalize();
        Vector3 right = cam.transform.right;
        right.y = 0;
        right.Normalize();

        Vector3 moveDir = (flat * input.y + right * input.x).normalized;
        georeference.transform.position += Time.deltaTime * speed * moveDir;
#else
        if (!autoWalk && !Input.GetKey(KeyCode.W)) return;

        Vector2 input = autoWalk ? direction.normalized :
            new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

        if (input.sqrMagnitude < 0.01f) return;

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 moveDir = (forward * input.y + right * input.x).normalized;

        georeference.transform.position += moveDir * speed * Time.deltaTime;

        if (input.sqrMagnitude > 0)
            transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
#endif
    }
}
