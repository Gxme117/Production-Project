using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Renders controller models at the tracked Quest 2 hand positions.
///
/// Setup:
///   1. Attach this script to any active GameObject in the scene.
///   2. In the Inspector, drag in:
///        Left Model Prefab  →  Assets/Samples/XR Interaction Toolkit/3.4.1/
///                               Starter Assets/Prefabs/Controllers/XR Controller Left.prefab
///        Right Model Prefab →  ...XR Controller Right.prefab
///   3. If no prefabs are assigned, simple placeholder shapes are used instead.
/// </summary>
public class QuestControllerVisuals : MonoBehaviour
{
    [Header("XRI Controller Prefabs (drag from Starter Assets)")]
    [SerializeField] private GameObject leftModelPrefab;
    [SerializeField] private GameObject rightModelPrefab;

    private GameObject _leftModel;
    private GameObject _rightModel;
    private Transform  _xrRoot;

    // ══════════════════════════════════════════════════════════════════════════

    void Start()
    {
        _leftModel  = SpawnModel(leftModelPrefab,  "LeftControllerModel");
        _rightModel = SpawnModel(rightModelPrefab, "RightControllerModel");
    }

    void Update()
    {
        TrackController(XRNode.LeftHand,  _leftModel);
        TrackController(XRNode.RightHand, _rightModel);
    }

    // ── Spawn ─────────────────────────────────────────────────────────────────

    GameObject SpawnModel(GameObject prefab, string fallbackName)
    {
        if (prefab != null)
            return Instantiate(prefab);

        // Fallback: simple capsule shape so tracking is still visible
        return BuildFallbackModel(fallbackName);
    }

    // ── Tracking ──────────────────────────────────────────────────────────────

    void TrackController(XRNode node, GameObject model)
    {
        Vector3    localPos = InputTracking.GetLocalPosition(node);
        Quaternion localRot = InputTracking.GetLocalRotation(node);

        bool tracked = localPos != Vector3.zero;
        model.SetActive(tracked);
        if (!tracked) return;

        Transform root = GetXRRoot();
        // XRI controller prefabs have a 180° offset baked in — correct it here.
        Quaternion corrected = localRot * Quaternion.Euler(180f, 0f, 180f);

        if (root != null)
        {
            model.transform.position = root.TransformPoint(localPos);
            model.transform.rotation = root.rotation * corrected;
        }
        else
        {
            model.transform.position = localPos;
            model.transform.rotation = corrected;
        }
    }

    // ── Fallback primitive model ──────────────────────────────────────────────

    GameObject BuildFallbackModel(string name)
    {
        var root = new GameObject(name);

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(root.transform, false);
        body.transform.localScale    = new Vector3(0.033f, 0.055f, 0.033f);
        body.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Destroy(body.GetComponent<Collider>());

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(root.transform, false);
        head.transform.localScale    = new Vector3(0.042f, 0.018f, 0.042f);
        head.transform.localPosition = new Vector3(0f, 0f, 0.07f);
        Destroy(head.GetComponent<Collider>());

        return root;
    }

    // ── XR root ───────────────────────────────────────────────────────────────

    Transform GetXRRoot()
    {
        if (_xrRoot != null) return _xrRoot;
        var cam = Camera.main;
        if (cam == null) return null;
        _xrRoot = cam.transform;
        while (_xrRoot.parent != null) _xrRoot = _xrRoot.parent;
        return _xrRoot;
    }
}
