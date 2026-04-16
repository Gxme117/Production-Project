using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

/// <summary>
/// Self-building World Space navigation UI for Quest 2.
///
/// Creates its own Canvas at runtime — no manual Unity setup needed.
/// Floats 2m in front of the camera and re-anchors when you turn > 40°.
///
/// Controls (Quest 2 controllers):
///   Right thumbstick up/down  — cycle preset destinations
///   Right A button            — start navigation / advance step
///   Right B button            — previous step
///   Left  Menu button         — show / hide panel
///
/// Attach to any active GameObject in the Leeds scene.
/// Assign routeVisualizer in the Inspector.
/// </summary>
public class QuestNavigationUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SimpleRouteVisualizer routeVisualizer;

    [Header("Preset Destinations (Leeds)")]
    [SerializeField] private string[] destinations = new string[]
    {
        "James Graham Building, Leeds Beckett University, Leeds",
        "Leeds Train Station, Leeds",
        "Briggate, Leeds",
        "Leeds Art Gallery, Leeds",
        "Kirkgate Market, Leeds",
        "Leeds Cathedral, Leeds",
        "Millennium Square, Leeds",
        "The Headrow, Leeds"
    };

    // ── UI references ──────────────────────────────────────────────────────
    private Canvas    _canvas;
    private Text      _titleText;
    private Text      _destLabel;
    private Text      _destText;
    private Text      _stepText;
    private Text      _counterText;
    private Text      _statusText;
    private GameObject _navPanel;   // shown while navigating
    private GameObject _destPanel;  // shown while picking destination

    // ── State ──────────────────────────────────────────────────────────────
    private List<string> _steps        = new();
    private int          _currentStep  = 0;
    private int          _destIndex    = 0;
    private bool         _navigating   = false;
    private bool         _visible      = true;

    // ── Controller input ───────────────────────────────────────────────────
    private InputDevice _leftController;
    private InputDevice _rightController;
    private bool        _aLast, _bLast, _menuLast;
    private float       _stickCooldown = 0f;

    // ── Anchor ─────────────────────────────────────────────────────────────
    private Camera    _cam;
    private Quaternion _lastYaw;
    private const float AnchorThreshold = 40f;
    private const float PanelDistance   = 2.0f;
    private const float HeightOffset    = -0.25f;

    // ══════════════════════════════════════════════════════════════════════
    // LIFECYCLE
    // ══════════════════════════════════════════════════════════════════════

    void Start()
    {
        _cam = Camera.main;
        BuildUI();
        RefreshControllers();
        InputDevices.deviceConnected    += _ => RefreshControllers();
        InputDevices.deviceDisconnected += _ => RefreshControllers();

        if (routeVisualizer != null)
        {
            routeVisualizer.OnRouteReady   += OnRouteReady;
            routeVisualizer.OnRouteFailed  += OnRouteFailed;
        }

        SnapToCamera();
        ShowDestPicker();
        SetStatus("Use right stick to pick a destination.\nPress A to navigate.");
    }

    void OnDestroy()
    {
        if (routeVisualizer != null)
        {
            routeVisualizer.OnRouteReady  -= OnRouteReady;
            routeVisualizer.OnRouteFailed -= OnRouteFailed;
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // UPDATE
    // ══════════════════════════════════════════════════════════════════════

    void Update()
    {
        HandleInput();
        AnchorPanel();
    }

    void HandleInput()
    {
        _stickCooldown -= Time.deltaTime;

        // ── Menu button — toggle visibility ──────────────────────────────
        if (_leftController.isValid &&
            _leftController.TryGetFeatureValue(CommonUsages.menuButton, out bool menu))
        {
            if (menu && !_menuLast) ToggleVisibility();
            _menuLast = menu;
        }

        if (!_visible) return;

        // ── Right thumbstick Y — cycle destinations ───────────────────────
        if (!_navigating && _stickCooldown <= 0f &&
            _rightController.isValid &&
            _rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick))
        {
            if (stick.y > 0.5f)  { CycleDestination(1);  _stickCooldown = 0.35f; }
            if (stick.y < -0.5f) { CycleDestination(-1); _stickCooldown = 0.35f; }
        }

        // ── A button — start nav / next step ─────────────────────────────
        if (_rightController.isValid &&
            _rightController.TryGetFeatureValue(CommonUsages.primaryButton, out bool a))
        {
            if (a && !_aLast)
            {
                if (!_navigating) StartNavigation();
                else              AdvanceStep();
            }
            _aLast = a;
        }

        // ── B button — prev step ──────────────────────────────────────────
        if (_rightController.isValid &&
            _rightController.TryGetFeatureValue(CommonUsages.secondaryButton, out bool b))
        {
            if (b && !_bLast && _navigating) PrevStep();
            _bLast = b;
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    // NAVIGATION LOGIC
    // ══════════════════════════════════════════════════════════════════════

    void CycleDestination(int dir)
    {
        _destIndex = (_destIndex + dir + destinations.Length) % destinations.Length;
        _destText.text = destinations[_destIndex];
    }

    void StartNavigation()
    {
        if (routeVisualizer == null) return;
        routeVisualizer.startLocationName = "";          // empty = use live GPS
        routeVisualizer.endLocationName   = destinations[_destIndex];
        SetStatus("Searching for route...");
        routeVisualizer.GenerateRouteFromLocationNames();
    }

    void OnRouteReady(List<string> steps)
    {
        _steps       = steps;
        _currentStep = 0;
        _navigating  = true;
        ShowNavPanel();

        if (steps.Count > 0)
        {
            SetStatus("Route found — follow the arrows.");
            UpdateStep();
        }
        else
        {
            SetStatus("Route found but no step data.");
        }
    }

    void OnRouteFailed()
    {
        SetStatus("Could not find route.\nPress A to try again.");
    }

    void AdvanceStep()
    {
        if (_currentStep < _steps.Count - 1)
        {
            _currentStep++;
            UpdateStep();
        }
        else
        {
            SetStatus("You have arrived!");
        }
    }

    void PrevStep()
    {
        if (_currentStep > 0)
        {
            _currentStep--;
            UpdateStep();
        }
    }

    void UpdateStep()
    {
        if (_steps.Count == 0) return;
        _stepText.text    = _steps[_currentStep];
        _counterText.text = $"Step {_currentStep + 1} / {_steps.Count}";
    }

    void SetStatus(string msg)
    {
        if (_statusText != null) _statusText.text = msg;
    }

    void ShowDestPicker()
    {
        _destPanel.SetActive(true);
        _navPanel.SetActive(false);
        if (destinations.Length > 0) _destText.text = destinations[_destIndex];
    }

    void ShowNavPanel()
    {
        _destPanel.SetActive(false);
        _navPanel.SetActive(true);
    }

    void ToggleVisibility()
    {
        _visible = !_visible;
        _canvas.gameObject.SetActive(_visible);
    }

    // ══════════════════════════════════════════════════════════════════════
    // PANEL ANCHORING
    // ══════════════════════════════════════════════════════════════════════

    void AnchorPanel()
    {
        if (_cam == null || !_visible) return;

        float yawDelta = Quaternion.Angle(
            Quaternion.Euler(0, _cam.transform.eulerAngles.y, 0), _lastYaw);

        if (yawDelta > AnchorThreshold) SnapToCamera();
    }

    void SnapToCamera()
    {
        if (_cam == null || _canvas == null) return;

        Vector3 flat = _cam.transform.forward; flat.y = 0; flat.Normalize();
        Vector3 target = _cam.transform.position + flat * PanelDistance + Vector3.up * HeightOffset;

        _canvas.transform.position = target;
        _canvas.transform.rotation = Quaternion.LookRotation(flat);

        _lastYaw = Quaternion.Euler(0, _cam.transform.eulerAngles.y, 0);
    }

    // ══════════════════════════════════════════════════════════════════════
    // CONTROLLER SETUP
    // ══════════════════════════════════════════════════════════════════════

    void RefreshControllers()
    {
        var left  = new List<InputDevice>();
        var right = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Left  | InputDeviceCharacteristics.Controller, left);
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller, right);
        if (left.Count  > 0) _leftController  = left[0];
        if (right.Count > 0) _rightController = right[0];
    }

    // ══════════════════════════════════════════════════════════════════════
    // UI CONSTRUCTION
    // ══════════════════════════════════════════════════════════════════════

    void BuildUI()
    {
        // ── Canvas ──────────────────────────────────────────────────────
        var canvasGO = new GameObject("NavigationCanvas");
        _canvas = canvasGO.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;

        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600, 400);
        canvasGO.transform.localScale = Vector3.one * 0.002f; // 2mm per pixel → ~1.2m wide panel

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Background ──────────────────────────────────────────────────
        var bg = MakePanel(canvasGO.transform, "BG", new Color(0.05f, 0.05f, 0.05f, 0.92f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // ── Title ───────────────────────────────────────────────────────
        _titleText = MakeText(bg.transform, "Title", "4SIGHT Navigation",
            new Vector2(0f, 0.85f), new Vector2(1f, 1f), 28, Color.white, FontStyle.Bold);

        // ── Status text ─────────────────────────────────────────────────
        _statusText = MakeText(bg.transform, "Status", "",
            new Vector2(0f, 0.05f), new Vector2(1f, 0.2f), 18, new Color(1f, 0.85f, 0.3f));

        // ── Destination picker panel ─────────────────────────────────────
        _destPanel = MakePanel(bg.transform, "DestPanel", Color.clear,
            new Vector2(0f, 0.2f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero).gameObject;

        MakeText(_destPanel.transform, "DestLabel", "DESTINATION",
            new Vector2(0f, 0.7f), new Vector2(1f, 1f), 18, new Color(0.6f, 0.6f, 0.6f));

        _destText = MakeText(_destPanel.transform, "DestValue", "",
            new Vector2(0f, 0.35f), new Vector2(1f, 0.75f), 24, Color.white);

        MakeText(_destPanel.transform, "Hint", "▲▼ Right stick to change   A to navigate",
            new Vector2(0f, 0.0f), new Vector2(1f, 0.35f), 16, new Color(0.5f, 0.9f, 0.5f));

        // ── Navigation panel ─────────────────────────────────────────────
        _navPanel = MakePanel(bg.transform, "NavPanel", Color.clear,
            new Vector2(0f, 0.2f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero).gameObject;

        _stepText = MakeText(_navPanel.transform, "Step", "",
            new Vector2(0f, 0.35f), new Vector2(1f, 1f), 22, Color.white);
        _stepText.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;

        _counterText = MakeText(_navPanel.transform, "Counter", "",
            new Vector2(0f, 0.0f), new Vector2(1f, 0.38f), 18, new Color(0.5f, 0.9f, 1f));

        MakeText(_navPanel.transform, "NavHint", "A = next step   B = prev step",
            new Vector2(0f, -0.05f), new Vector2(1f, 0.15f), 15, new Color(0.5f, 0.9f, 0.5f));

        _navPanel.SetActive(false);
    }

    // ── UI helpers ────────────────────────────────────────────────────────

    Image MakePanel(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img    = go.AddComponent<Image>();
        img.color  = color;
        var rt     = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return img;
    }

    Text MakeText(Transform parent, string name, string content,
        Vector2 anchorMin, Vector2 anchorMax, int fontSize, Color color,
        FontStyle style = FontStyle.Normal)
    {
        var go    = new GameObject(name);
        go.transform.SetParent(parent, false);
        var text  = go.AddComponent<Text>();
        text.text      = content;
        text.fontSize  = fontSize;
        text.color     = color;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.resizeTextForBestFit = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return text;
    }
}
