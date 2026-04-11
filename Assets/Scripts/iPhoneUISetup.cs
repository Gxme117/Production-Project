using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Auto-builds the iPhone GPS Server UI at runtime.
/// Attach to any GameObject in the iPhone GPS Server scene alongside iPhoneGPSServer.
/// No manual Canvas setup needed.
/// </summary>
[RequireComponent(typeof(iPhoneGPSServer))]
public class iPhoneUISetup : MonoBehaviour
{
    void Awake()
    {
        // Canvas
        var canvasGO = new GameObject("Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Background panel
        var bg    = CreatePanel(canvasGO.transform, "Background", Color.black);
        var bgRT  = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;

        // Title
        var title = CreateText(bg.transform, "Title", "4SIGHT\nGPS Server", 36, Color.white);
        var tRT   = title.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0, 0.75f);
        tRT.anchorMax = new Vector2(1, 1f);
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;

        // Status text
        var statusGO = CreateText(bg.transform, "Status", "Starting...", 24, Color.yellow);
        var sRT      = statusGO.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0, 0.5f);
        sRT.anchorMax = new Vector2(1, 0.75f);
        sRT.offsetMin = sRT.offsetMax = Vector2.zero;

        // Coords text
        var coordsGO = CreateText(bg.transform, "Coords", "Lat: --\nLon: --", 22, Color.cyan);
        var cRT      = coordsGO.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0, 0.25f);
        cRT.anchorMax = new Vector2(1, 0.5f);
        cRT.offsetMin = cRT.offsetMax = Vector2.zero;

        // IP text
        var ipGO = CreateText(bg.transform, "IP", "URL: --", 20, Color.green);
        var iRT  = ipGO.GetComponent<RectTransform>();
        iRT.anchorMin = new Vector2(0, 0f);
        iRT.anchorMax = new Vector2(1, 0.25f);
        iRT.offsetMin = iRT.offsetMax = Vector2.zero;

        // Wire up to iPhoneGPSServer
        var server = GetComponent<iPhoneGPSServer>();
        // Use reflection to set private serialized fields at runtime
        var type = typeof(iPhoneGPSServer);
        type.GetField("statusText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(server, statusGO.GetComponent<Text>());
        type.GetField("coordsText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(server, coordsGO.GetComponent<Text>());
        type.GetField("ipText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(server, ipGO.GetComponent<Text>());
    }

    private GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img   = go.AddComponent<Image>();
        img.color = color;
        go.AddComponent<RectTransform>();
        return go;
    }

    private GameObject CreateText(Transform parent, string name, string content, int size, Color color)
    {
        var go   = new GameObject(name);
        go.transform.SetParent(parent, false);
        var text           = go.AddComponent<Text>();
        text.text          = content;
        text.fontSize      = size;
        text.color         = color;
        text.alignment     = TextAnchor.MiddleCenter;
        text.font          = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        go.AddComponent<RectTransform>();
        return go;
    }
}
