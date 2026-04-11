using UnityEngine;
using UnityEngine.UI;
using System.Net;
using System.Threading;
using System.Text;

/// <summary>
/// Runs on the iPhone build only.
/// Reads device GPS and hosts a minimal HTTP server on port 8080.
/// The Quest 2 polls http://[iphone-ip]:8080/gps to get live coordinates.
///
/// Setup:
///   1. Add this script to a GameObject in the iPhone GPS Server scene.
///   2. Assign the status Text fields in the Inspector.
///   3. Build to iPhone (iOS target).
///   4. Create an iPhone hotspot, connect Quest to it.
///   5. Open this app on the iPhone before putting the headset on.
/// </summary>
public class iPhoneGPSServer : MonoBehaviour
{
#if UNITY_IOS
    [Header("UI")]
    [SerializeField] private Text statusText;
    [SerializeField] private Text coordsText;
    [SerializeField] private Text ipText;

    [Header("Settings")]
    [SerializeField] private int port = 8080;
    [SerializeField] private float gpsUpdateInterval = 1f;

    // Shared GPS state (accessed from both main thread and HTTP thread)
    private double _lat = 0;
    private double _lon = 0;
    private bool   _gpsReady = false;
    private readonly object _lock = new object();

    private HttpListener _listener;
    private Thread       _serverThread;
    private bool         _running = false;

    // ─────────────────────────────────────────────────────────────────────
    // LIFECYCLE
    // ─────────────────────────────────────────────────────────────────────

    void Start()
    {
        SetStatus("Starting GPS...");
        StartCoroutine(StartGPS());
    }

    void OnDestroy()
    {
        StopServer();
        Input.location.Stop();
    }

    // ─────────────────────────────────────────────────────────────────────
    // GPS
    // ─────────────────────────────────────────────────────────────────────

    private System.Collections.IEnumerator StartGPS()
    {
        if (!Input.location.isEnabledByUser)
        {
            SetStatus("ERROR: Location services disabled.\nEnable in iPhone Settings > Privacy > Location.");
            yield break;
        }

        Input.location.Start(1f, 1f);

        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1f);
            maxWait--;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            SetStatus("ERROR: GPS failed to start.\nStatus: " + Input.location.status);
            yield break;
        }

        SetStatus("GPS ready. Starting server...");
        StartServer();
        StartCoroutine(PollGPS());
    }

    private System.Collections.IEnumerator PollGPS()
    {
        while (true)
        {
            if (Input.location.status == LocationServiceStatus.Running)
            {
                var data = Input.location.lastData;
                lock (_lock)
                {
                    _lat      = data.latitude;
                    _lon      = data.longitude;
                    _gpsReady = true;
                }

                if (coordsText != null)
                    coordsText.text = $"Lat: {data.latitude:F6}\nLon: {data.longitude:F6}\nAcc: ±{data.horizontalAccuracy:F1}m";
            }

            yield return new WaitForSeconds(gpsUpdateInterval);
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // HTTP SERVER
    // ─────────────────────────────────────────────────────────────────────

    private void StartServer()
    {
        string localIP = GetLocalIP();
        string url     = $"http://*:{port}/";

        _listener = new HttpListener();
        _listener.Prefixes.Add(url);

        try
        {
            _listener.Start();
            _running = true;

            _serverThread = new Thread(ServerLoop) { IsBackground = true };
            _serverThread.Start();

            SetStatus($"Server running\nQuest: poll http://{localIP}:{port}/gps");

            if (ipText != null)
                ipText.text = $"http://{localIP}:{port}/gps";

            Debug.Log($"[iPhoneGPSServer] Listening on http://{localIP}:{port}/gps");
        }
        catch (System.Exception e)
        {
            SetStatus("ERROR: Could not start server.\n" + e.Message);
            Debug.LogError("[iPhoneGPSServer] " + e.Message);
        }
    }

    private void StopServer()
    {
        _running = false;
        _listener?.Stop();
        _serverThread?.Join(1000);
    }

    private void ServerLoop()
    {
        while (_running)
        {
            try
            {
                var context  = _listener.GetContext();
                var request  = context.Request;
                var response = context.Response;

                string json;

                if (request.Url.AbsolutePath == "/gps")
                {
                    double lat, lon;
                    bool ready;

                    lock (_lock)
                    {
                        lat   = _lat;
                        lon   = _lon;
                        ready = _gpsReady;
                    }

                    json = ready
                        ? $"{{\"lat\":{lat:F8},\"lon\":{lon:F8},\"ready\":true}}"
                        : "{\"ready\":false}";
                }
                else
                {
                    json = "{\"error\":\"Use /gps\"}";
                }

                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType     = "application/json";
                response.ContentLength64 = buffer.Length;
                response.AddHeader("Access-Control-Allow-Origin", "*");
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
            catch (HttpListenerException)
            {
                // Listener was stopped — exit cleanly
                break;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[iPhoneGPSServer] Request error: " + e.Message);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // HELPERS
    // ─────────────────────────────────────────────────────────────────────

    private string GetLocalIP()
    {
        try
        {
            var host    = System.Net.Dns.GetHostName();
            var entries = System.Net.Dns.GetHostAddresses(host);
            foreach (var ip in entries)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    return ip.ToString();
            }
        }
        catch { }
        return "unknown";
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;
        Debug.Log("[iPhoneGPSServer] " + msg);
    }

#else
    void Start()
    {
        Debug.Log("[iPhoneGPSServer] This script only runs on iOS builds.");
    }
#endif
}
