using UnityEngine;
using UnityEngine.XR.OpenXR;

/// <summary>
/// Enables Meta Quest passthrough on startup.
///
/// Requires:
///   1. Meta Quest: Passthrough feature enabled in
///      Project Settings > XR Plug-in Management > OpenXR > Android.
///   2. Main Camera background colour set to solid black with alpha = 0.
///   3. This script on any active GameObject in the scene.
///
/// In the Unity Editor this does nothing — passthrough only runs on device.
/// </summary>
public class QuestPassthrough : MonoBehaviour
{
#if !UNITY_EDITOR
    void Start()
    {
        // Get the passthrough feature from OpenXR
        var passthrough = OpenXRSettings.Instance.GetFeature<UnityEngine.XR.OpenXR.Features.MetaQuestSupport.MetaQuestFeature>();

        if (passthrough == null)
        {
            Debug.LogError("[QuestPassthrough] MetaQuestFeature not found. " +
                "Enable it in Project Settings > XR Plug-in Management > OpenXR > Android.");
            return;
        }

        // Set camera background to transparent so passthrough shows through
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = Color.clear;

        Debug.Log("[QuestPassthrough] Passthrough initialised.");
    }
#endif
}
