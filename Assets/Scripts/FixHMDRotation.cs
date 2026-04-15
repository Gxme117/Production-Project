using UnityEngine;

/// <summary>
/// Corrects inverted head tracking on Quest 2.
///
/// TrackedPoseDriver is applying the conjugate (inverse) of the HMD quaternion,
/// which causes looking left to show the right side and looking up to show down.
/// This script runs in LateUpdate (after TrackedPoseDriver's Update) and inverts
/// the rotation back to the correct orientation.
///
/// Attach to Main Camera (same GameObject as TrackedPoseDriver).
/// </summary>
[DefaultExecutionOrder(100)] // runs after TrackedPoseDriver
public class FixHMDRotation : MonoBehaviour
{
#if !UNITY_EDITOR
    void LateUpdate()
    {
        transform.localRotation = Quaternion.Inverse(transform.localRotation);
    }
#endif
}
