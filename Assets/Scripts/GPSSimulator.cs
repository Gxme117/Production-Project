using UnityEngine;
using CesiumForUnity;
using UnityEngine.SceneManagement; // Optional, for robustness

public class GPSSimulator : MonoBehaviour
{
    [Header("Cesium")]
    public CesiumGeoreference georeference;

    [Header("Simulation")]
    public float speed = 5f; // m/s (walking speed)
    public bool autoWalk = true;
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
    }

    private void Update()
    {
        if (!autoWalk && !Input.GetKey(KeyCode.W)) return;

        Vector2 input = autoWalk ? direction.normalized : 
            new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

        if (input.sqrMagnitude < 0.01f) return;

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 moveDir = (forward * input.y + right * input.x).normalized;

        Vector3 currentEcef = georeference.transform.position;
        Vector3 newEcef = currentEcef + moveDir * speed * Time.deltaTime;

        georeference.transform.position = newEcef;

        if (input.sqrMagnitude > 0)
            transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
    }
}
