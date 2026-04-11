using UnityEngine;
using UnityEngine.Networking;
using CesiumForUnity;
using Unity.Mathematics;
using System.Collections;

/// <summary>
/// Polls an iPhone GPS server over Wi-Fi and keeps the CesiumGeoreference
/// origin in sync with the user's real-world GPS position.
///
/// The iPhone runs iPhoneGPSServer.cs which hosts a local HTTP server
/// at http://[iphone-ip]:8080/gps returning {"lat":..,"lon":..,"ready":true}
///
/// Setup:
///   1. Add this script to a GameObject in the Leeds scene (e.g. GPSManager).
///   2. Assign CesiumGeoreference in the Inspector.
///   3. Set iPhoneServerURL to your iPhone's hotspot IP (e.g. http://172.20.10.1:8080/gps)
///   4. iPhone hotspot on, Quest connected to it, iPhone GPS app running.
///
/// In the Unity Editor this does nothing — SimpleRouteVisualizer uses
/// its hardcoded Leeds coords for testing.
/// </summary>
public class LiveGPSTracker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CesiumGeoreference cesiumGeoreference;

    [Header("iPhone GPS Server")]
    [Tooltip("URL of the iPhone GPS server. Set this to your iPhone's hotspot IP.")]
    [SerializeField] private string iPhoneServerURL = "http://172.20.10.1:8080/gps";

    [Header("Settings")]
    [Tooltip("How often (seconds) to poll the iPhone server.")]
    [SerializeField] private float updateInterval = 1f;

    [Tooltip("Minimum movement in metres before recentering Cesium origin.")]
    [SerializeField] private float minimumMoveDistance = 2f;

    // Public read-only access for SimpleRouteVisualizer
    public double CurrentLatitude  { get; private set; }
    public double CurrentLongitude { get; private set; }
    public bool   IsReady          { get; private set; }

    // Singleton
    public static LiveGPSTracker Instance { get; private set; }

    private double _lastLat;
    private double _lastLon;

    void Awake()
    {
        Instance = this;

        if (cesiumGeoreference == null)
            cesiumGeoreference = FindFirstObjectByType<CesiumGeoreference>();
    }

    void Start()
    {
#if UNITY_EDITOR
        Debug.Log("[LiveGPSTracker] Editor mode — GPS polling disabled. Using hardcoded Leeds coords.");
#else
        StartCoroutine(PollGPS());
#endif
    }

    // ─────────────────────────────────────────────────────────────────────
    // HTTP POLLING LOOP
    // ─────────────────────────────────────────────────────────────────────

    private IEnumerator PollGPS()
    {
        Debug.Log($"[LiveGPSTracker] Polling iPhone GPS server at {iPhoneServerURL}");

        while (true)
        {
            using var req = UnityWebRequest.Get(iPhoneServerURL);
            req.timeout = 3; // seconds before giving up

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var data = JsonUtility.FromJson<GPSData>(req.downloadHandler.text);

                if (data != null && data.ready)
                {
                    double dist = HaversineMetres(_lastLat, _lastLon, data.lat, data.lon);

                    if (!IsReady || dist >= minimumMoveDistance)
                    {
                        CurrentLatitude  = data.lat;
                        CurrentLongitude = data.lon;
                        _lastLat         = data.lat;
                        _lastLon         = data.lon;

                        RecenterCesiumOrigin(data.lat, data.lon);

                        if (!IsReady)
                        {
                            IsReady = true;
                            Debug.Log($"[LiveGPSTracker] GPS ready → {data.lat:F6}, {data.lon:F6}");
                        }
                    }
                }
                else
                {
                    Debug.Log("[LiveGPSTracker] iPhone GPS not ready yet...");
                }
            }
            else
            {
                Debug.LogWarning($"[LiveGPSTracker] Poll failed: {req.error} — is the iPhone server running?");
            }

            yield return new WaitForSeconds(updateInterval);
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // CESIUM ORIGIN SHIFT
    // ─────────────────────────────────────────────────────────────────────

    private void RecenterCesiumOrigin(double lat, double lon)
    {
        if (cesiumGeoreference == null) return;

        cesiumGeoreference.latitude  = lat;
        cesiumGeoreference.longitude = lon;

        Debug.Log($"[LiveGPSTracker] Origin recentered → {lat:F6}, {lon:F6}");
    }

    // ─────────────────────────────────────────────────────────────────────
    // HAVERSINE DISTANCE
    // ─────────────────────────────────────────────────────────────────────

    private static double HaversineMetres(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        double dLat = (lat2 - lat1) * math.PI_DBL / 180.0;
        double dLon = (lon2 - lon1) * math.PI_DBL / 180.0;
        double a = math.sin(dLat / 2) * math.sin(dLat / 2) +
                   math.cos(lat1 * math.PI_DBL / 180.0) * math.cos(lat2 * math.PI_DBL / 180.0) *
                   math.sin(dLon / 2) * math.sin(dLon / 2);
        return R * 2 * math.atan2(math.sqrt(a), math.sqrt(1 - a));
    }

    // ─────────────────────────────────────────────────────────────────────
    // JSON MODEL
    // ─────────────────────────────────────────────────────────────────────

    [System.Serializable]
    private class GPSData
    {
        public double lat;
        public double lon;
        public bool   ready;
    }
}
