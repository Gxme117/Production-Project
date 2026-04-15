using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Replaces TrackedPoseDriver with direct XR InputDevice reading.
/// Bypasses TrackedPoseDriver entirely to rule it out as the inversion source.
///
/// Setup:
///   1. Add this to Main Camera.
///   2. DISABLE the TrackedPoseDriver component on Main Camera (uncheck it in Inspector).
///   3. Build and test — if tracking is still inverted, the issue is in OpenXR itself.
/// </summary>
[DefaultExecutionOrder(100)]
public class FixHMDRotation : MonoBehaviour
{
#if !UNITY_EDITOR
    private InputDevice _hmd;

    void OnEnable()
    {
        RefreshHMD();
        InputDevices.deviceConnected    += _ => RefreshHMD();
        InputDevices.deviceDisconnected += _ => RefreshHMD();
    }

    void OnDisable()
    {
        InputDevices.deviceConnected    -= _ => RefreshHMD();
        InputDevices.deviceDisconnected -= _ => RefreshHMD();
    }

    void RefreshHMD()
    {
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
        if (devices.Count > 0) _hmd = devices[0];
    }

    void Update()
    {
        if (!_hmd.isValid) return;

        if (_hmd.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
            transform.localRotation = rot;

        if (_hmd.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos))
            transform.localPosition = pos;
    }
#endif
}
