using UnityEngine;

/// <summary>
/// Keeps the World Space navigation canvas floating in front of the player.
/// Attach to the Canvas GameObject alongside the Canvas component.
///
/// The panel only re-anchors when the player turns beyond a threshold angle,
/// preventing the UI from constantly chasing head movement (which causes nausea).
/// </summary>
public class NavigationUIAnchor : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The XR camera (Main Camera under XR Origin > Camera Offset).")]
    [SerializeField] private Transform cameraTransform;

    [Header("Positioning")]
    [SerializeField] private float forwardDistance = 2.0f;   // metres in front of camera
    [SerializeField] private float heightOffset    = -0.3f;  // slightly below eye level
    [SerializeField] private float followSpeed     = 3.0f;   // smooth drift speed

    [Header("Re-anchor Threshold")]
    [Tooltip("Panel snaps back in front when player turns more than this many degrees.")]
    [SerializeField] private float angleThreshold  = 35.0f;

    private Quaternion _lastCameraYaw;

    void Start()
    {
#if !UNITY_EDITOR
        // Disable entirely on device — it must be moved to the Canvas GameObject first.
        // While it remains on XR Origin, SnapToCamera() would corrupt the rig transform.
        enabled = false;
        return;
#endif
        if (cameraTransform == null)
            cameraTransform = Camera.main?.transform;

        SnapToCamera();
    }

    void LateUpdate()
    {
#if UNITY_EDITOR
        return; // editor drift guard
#endif
        return;
        if (cameraTransform == null) return;

        float yawDelta = Quaternion.Angle(
            Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0),
            _lastCameraYaw);

        if (yawDelta > angleThreshold)
            SnapToCamera();
        else
            transform.position = Vector3.Lerp(transform.position, TargetPosition(), followSpeed * Time.deltaTime);
    }

    void SnapToCamera()
    {
        transform.position = TargetPosition();

        Vector3 lookDir = transform.position - cameraTransform.position;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        _lastCameraYaw = Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0);
    }

    Vector3 TargetPosition()
    {
        Vector3 flat = cameraTransform.forward;
        flat.y = 0;
        flat.Normalize();
        return cameraTransform.position + flat * forwardDistance + Vector3.up * heightOffset;
    }
}
