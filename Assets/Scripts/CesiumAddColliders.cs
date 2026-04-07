using UnityEngine;
using System.Collections.Generic;

public class CesiumAddColliders : MonoBehaviour
{
    [Tooltip("How often (in seconds) to scan for new Cesium tile meshes.")]
    public float checkInterval = 1f;

    HashSet<MeshFilter> processed = new HashSet<MeshFilter>();
    float timer = 0f;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        var meshes = GetComponentsInChildren<MeshFilter>();

        foreach (var mf in meshes)
        {
            if (mf.sharedMesh == null) continue;
            if (processed.Contains(mf)) continue;

            MeshCollider col = mf.gameObject.GetComponent<MeshCollider>();
            if (!col)
            {
                col = mf.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = mf.sharedMesh;
            }

            processed.Add(mf);
        }
    }
}