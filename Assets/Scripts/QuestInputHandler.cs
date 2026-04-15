using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Minimal Quest 2 locomotion.
/// Attach this script directly to the XR Origin GameObject.
///
/// Left thumbstick  = move (direction follows where your head looks)
/// Right A button   = generate route
/// Left Menu button = toggle navigation UI
/// </summary>
public class QuestInputHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SimpleRouteVisualizer routeVisualizer;
    [SerializeField] private Canvas navigationCanvas;

    [Header("Movement")]
    [SerializeField] private float moveSpeed  = 3f;
    [SerializeField] private float turnSpeed  = 90f; // degrees per second

    private Camera      _cam;
    private InputDevice _leftController;
    private InputDevice _rightController;
    private bool        _aPressedLast;
    private bool        _menuPressedLast;

    void Start()
    {
        _cam = Camera.main;
        RefreshControllers();
        InputDevices.deviceConnected    += _ => RefreshControllers();
        InputDevices.deviceDisconnected += _ => RefreshControllers();
    }

    void OnDestroy()
    {
        InputDevices.deviceConnected    -= _ => RefreshControllers();
        InputDevices.deviceDisconnected -= _ => RefreshControllers();
    }

    void RefreshControllers()
    {
        var left  = new List<InputDevice>();
        var right = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Left  | InputDeviceCharacteristics.Controller, left);
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller, right);
        if (left.Count  > 0) _leftController  = left[0];
        if (right.Count > 0) _rightController = right[0];
    }

#if !UNITY_EDITOR
    void Update()
    {
        HandleMovement();
        HandleButtons();
    }
#endif

    void HandleMovement()
    {
        if (_cam == null) return;

        // Left thumbstick — move in the direction the camera is actually facing (including vertical)
        if (_leftController.isValid &&
            _leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 moveStick) &&
            moveStick.sqrMagnitude >= 0.1f)
        {
            // Full 3D forward — if you look up and push forward, you move upward
            Vector3 forward = _cam.transform.forward;
            Vector3 right   = _cam.transform.right;
            transform.position += (forward * moveStick.y + right * moveStick.x) * moveSpeed * Time.deltaTime;
        }

        // Right thumbstick — X turns left/right, Y moves up/down
        if (_rightController.isValid &&
            _rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 turnStick))
        {
            if (Mathf.Abs(turnStick.x) >= 0.1f)
            {
                float newYaw = transform.eulerAngles.y + turnStick.x * turnSpeed * Time.deltaTime;
                transform.eulerAngles = new Vector3(0f, newYaw, 0f);
            }

            if (Mathf.Abs(turnStick.y) >= 0.1f)
                transform.position += Vector3.up * turnStick.y * moveSpeed * Time.deltaTime;
        }
    }

    void HandleButtons()
    {
        // Right A — trigger route
        if (_rightController.isValid &&
            _rightController.TryGetFeatureValue(CommonUsages.primaryButton, out bool aPressed))
        {
            if (aPressed && !_aPressedLast) TriggerRoute();
            _aPressedLast = aPressed;
        }

        // Left Menu — toggle UI
        if (_leftController.isValid &&
            _leftController.TryGetFeatureValue(CommonUsages.menuButton, out bool menuPressed))
        {
            if (menuPressed && !_menuPressedLast) ToggleUI();
            _menuPressedLast = menuPressed;
        }
    }

    void TriggerRoute()
    {
        if (routeVisualizer == null) return;
        if (!string.IsNullOrEmpty(routeVisualizer.startLocationName) &&
            !string.IsNullOrEmpty(routeVisualizer.endLocationName))
            routeVisualizer.GenerateRouteFromLocationNames();
        else
            routeVisualizer.GenerateRouteFromInspector();
    }

    void ToggleUI()
    {
        if (navigationCanvas != null)
            navigationCanvas.gameObject.SetActive(!navigationCanvas.gameObject.activeSelf);
    }
}
