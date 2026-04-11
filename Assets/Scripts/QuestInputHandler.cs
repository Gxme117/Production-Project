using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Maps Quest 2 controller input to navigation actions.
///
/// Controls:
///   Left thumbstick  — move through the Leeds world
///   Right A button   — trigger route generation (uses last-entered locations)
///   Left Menu button — toggle the navigation UI panel
///
/// Attach to the same GameObject as SimpleRouteVisualizer.
/// Assign the XR Origin's root Transform to cameraRig.
/// </summary>
public class QuestInputHandler : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveAction;       // Left thumbstick
    [SerializeField] private InputActionReference navigateAction;   // Right A button
    [SerializeField] private InputActionReference toggleUIAction;   // Left Menu button

    [Header("References")]
    [SerializeField] private SimpleRouteVisualizer routeVisualizer;
    [SerializeField] private Canvas navigationCanvas;
    [SerializeField] private Transform cameraRig;                   // XR Origin root

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    void OnEnable()
    {
        if (navigateAction != null)
        {
            navigateAction.action.performed += OnNavigatePressed;
            navigateAction.action.Enable();
        }
        if (toggleUIAction != null)
        {
            toggleUIAction.action.performed += OnToggleUI;
            toggleUIAction.action.Enable();
        }
        moveAction?.action.Enable();
    }

    void OnDisable()
    {
        if (navigateAction != null)
        {
            navigateAction.action.performed -= OnNavigatePressed;
            navigateAction.action.Disable();
        }
        if (toggleUIAction != null)
        {
            toggleUIAction.action.performed -= OnToggleUI;
            toggleUIAction.action.Disable();
        }
        moveAction?.action.Disable();
    }

    void Update()
    {
#if !UNITY_EDITOR
        if (moveAction == null || cameraRig == null) return;

        Vector2 stick = moveAction.action.ReadValue<Vector2>();
        if (stick.sqrMagnitude < 0.01f) return;

        // Move the Cesium world under the player (same pattern as GPSSimulator)
        var geo = FindFirstObjectByType<CesiumForUnity.CesiumGeoreference>();
        if (geo == null) return;

        Vector3 flat = cameraRig.forward;
        flat.y = 0;
        flat.Normalize();
        Vector3 right = cameraRig.right;
        right.y = 0;
        right.Normalize();

        Vector3 dir = (flat * stick.y + right * stick.x).normalized;
        geo.transform.position += dir * moveSpeed * Time.deltaTime;
#endif
    }

    void OnNavigatePressed(InputAction.CallbackContext ctx)
    {
        if (routeVisualizer == null) return;

        if (!string.IsNullOrEmpty(routeVisualizer.startLocationName) &&
            !string.IsNullOrEmpty(routeVisualizer.endLocationName))
            routeVisualizer.GenerateRouteFromLocationNames();
        else
            routeVisualizer.GenerateRouteFromInspector(); // falls back to the hardcoded Leeds demo route
    }

    void OnToggleUI(InputAction.CallbackContext ctx)
    {
        if (navigationCanvas != null)
            navigationCanvas.gameObject.SetActive(!navigationCanvas.gameObject.activeSelf);
    }
}
