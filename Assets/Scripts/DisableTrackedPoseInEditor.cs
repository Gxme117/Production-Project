using UnityEngine;
using UnityEngine.InputSystem.XR;

/// <summary>
/// Disables the TrackedPoseDriver in the Unity Editor so the XR Device Simulator
/// does not cause the Cesium world to drift. On a real Quest build this script
/// does nothing — TrackedPoseDriver stays active and tracks the headset normally.
/// </summary>
public class DisableTrackedPoseInEditor : MonoBehaviour
{
    void Awake()
    {
#if UNITY_EDITOR
        var tpd = GetComponent<TrackedPoseDriver>();
        if (tpd != null)
        {
            tpd.enabled = false;
            Debug.Log("[DisableTrackedPoseInEditor] TrackedPoseDriver disabled in Editor.");
        }
#endif
    }
}
