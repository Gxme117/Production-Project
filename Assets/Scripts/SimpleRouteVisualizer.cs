using UnityEngine;
using Mapbox.Geocoding;
using Mapbox.Unity;
using Mapbox.Directions;
using Mapbox.Utils;
using CesiumForUnity;
using Unity.Mathematics;
using System.Collections;
using System.Collections.Generic;
using System;

public class SimpleRouteVisualizer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CesiumGeoreference cesiumGeoreference;

    [Header("Line Settings")]
    [SerializeField] private Material lineMaterial;
    [SerializeField] private float heightOffset = 1.5f;

    [Header("Manual Route Input (Latitude, Longitude)")]
    public double manualStartLatitude;
    public double manualStartLongitude;
    public double manualEndLatitude;
    public double manualEndLongitude;

    [Header("Location Name Input")]
    public string startLocationName;
    public string endLocationName;

    // Turn-by-turn instructions extracted from the last route response.
    public List<string> RouteInstructions { get; private set; } = new List<string>();

    // Fires when a route is successfully drawn. Passes the list of step instructions.
    public event Action<List<string>> OnRouteReady;

    // Fires when a route is successfully drawn. Passes the world-space positions of
    // each geometry point — used by RouteArrowSystem to place directional arrows.
    public event Action<Vector3[]> OnRouteGeometryReady;

    // Fires when a route request fails (no results, API error, etc.).
    public event Action OnRouteFailed;

    private LineRenderer lineRenderer;

    void Start()
    {
        transform.SetParent(cesiumGeoreference.transform, false);
        StartCoroutine(GenerateAfterTilesLoad());
    }

    IEnumerator GenerateAfterTilesLoad()
    {
        yield return new WaitForSeconds(2.0f);
        GenerateRoute();
    }

    // ⭐ KEEP ORIGINAL WORKING STARTUP ROUTE
    private void GenerateRoute()
    {
        if (cesiumGeoreference == null)
        {
            Debug.LogError("Assign CesiumGeoreference!");
            return;
        }

        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.material = lineMaterial;
            lineRenderer.widthMultiplier = 0.5f;
            lineRenderer.useWorldSpace = true;
        }

        lineRenderer.enabled = false;

        var directions = MapboxAccess.Instance.Directions;

        // Use live GPS if available on device, otherwise fall back to hardcoded Leeds coords
        double startLat = 53.8003, startLon = -1.5497;
        var gps = LiveGPSTracker.Instance;
        if (gps != null && gps.IsReady)
        {
            startLat = gps.CurrentLatitude;
            startLon = gps.CurrentLongitude;
            Debug.Log($"[SimpleRouteVisualizer] Using live GPS start: {startLat:F6}, {startLon:F6}");
        }

        Vector2d start = new Vector2d(startLat, startLon);
        Vector2d end   = new Vector2d(53.7716, -1.5598); // LS11 7DN, Beeston, Leeds

        var resource = new DirectionResource(
            new Vector2d[] { start, end },
            RoutingProfile.Walking
        );

        resource.Steps = true;

        directions.Query(resource, HandleRouteResponse);
    }

    // ⭐ INSPECTOR BUTTON TO GENERATE NEW ROUTE
    [ContextMenu("Generate Route From Inspector")]
    public void GenerateRouteFromInspector()
    {
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.material = lineMaterial;
            lineRenderer.widthMultiplier = 0.5f;
            lineRenderer.useWorldSpace = true;
        }

        lineRenderer.enabled = false;

        Vector2d start = new Vector2d(manualStartLatitude, manualStartLongitude);
        Vector2d end   = new Vector2d(manualEndLatitude, manualEndLongitude);

        StartCoroutine(GenerateRouteRoutine(start, end));
    }

    private IEnumerator GenerateRouteRoutine(Vector2d start, Vector2d end)
    {
        yield return new WaitForSeconds(1.0f);

        var directions = MapboxAccess.Instance.Directions;

        var resource = new DirectionResource(
            new Vector2d[] { start, end },
            RoutingProfile.Walking
        );

        resource.Steps = true;

        directions.Query(resource, HandleRouteResponse);
    }

    [ContextMenu("Generate Route From Location Names")]
    public void GenerateRouteFromLocationNames()
    {
        if (string.IsNullOrEmpty(startLocationName) || string.IsNullOrEmpty(endLocationName))
        {
            Debug.LogError("Location names are empty!");
            return;
        }

        StartCoroutine(GeocodeLocationsAndGenerate());
    }

    private IEnumerator GeocodeLocationsAndGenerate()
{
    var geocoder = MapboxAccess.Instance.Geocoder;

    bool startDone = false;
    bool endDone = false;

    Vector2d startCoords = Vector2d.zero;
    Vector2d endCoords = Vector2d.zero;

    // If start field is empty and live GPS is ready, use device position
    var gps = LiveGPSTracker.Instance;
    if (string.IsNullOrEmpty(startLocationName) && gps != null && gps.IsReady)
    {
        startCoords = new Vector2d(gps.CurrentLatitude, gps.CurrentLongitude);
        startDone = true;
        Debug.Log($"[SimpleRouteVisualizer] Using live GPS as start: {startCoords}");
    }
    else
    {
    // Geocode Start
    // NOTE: Mapbox geocoder Feature.Center is (longitude, latitude) per GeoJSON.
    //       DirectionResource waypoints use (latitude, longitude), so we swap x/y here.
    geocoder.Geocode(new ForwardGeocodeResource(startLocationName), (ForwardGeocodeResponse startRes) =>
    {
        if (startRes != null && startRes.Features != null && startRes.Features.Count > 0)
        {
            var center = startRes.Features[0].Center;
            startCoords = new Vector2d(center.y, center.x); // (lat, lon)
        }
        else
        {
            Debug.LogError("Start location not found: " + startLocationName);
        }

        startDone = true;
    });
    }

    // Geocode End
    geocoder.Geocode(new ForwardGeocodeResource(endLocationName), (ForwardGeocodeResponse endRes) =>
    {
        if (endRes != null && endRes.Features != null && endRes.Features.Count > 0)
        {
            var center = endRes.Features[0].Center;
            endCoords = new Vector2d(center.y, center.x); // (lat, lon)
        }
        else
        {
            Debug.LogError("End location not found: " + endLocationName);
        }

        endDone = true;
    });

    // Wait for both
    while (!startDone || !endDone)
        yield return null;

    // Now generate route using your EXACT existing logic
    StartCoroutine(GenerateRouteRoutine(startCoords, endCoords));
}
    void HandleRouteResponse(DirectionsResponse res)
    {
        if (res == null || res.Routes == null || res.Routes.Count == 0)
        {
            Debug.LogError("No route returned from Mapbox Directions.");
            OnRouteFailed?.Invoke();
            return;
        }

        var route = res.Routes[0];

        // --- Draw route line ---
        int count = route.Geometry.Count;
        Vector3[] points = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            var coord = route.Geometry[i];

            double lat = coord.x;
            double lon = coord.y;

            double3 llh = new double3(lon, lat, 83);
            double3 ecef = CesiumWgs84Ellipsoid.LongitudeLatitudeHeightToEarthCenteredEarthFixed(llh);
            double3 unityDouble = cesiumGeoreference.TransformEarthCenteredEarthFixedPositionToUnity(ecef);

            Vector3 pos = (Vector3)(float3)unityDouble;
            pos.y += 20f;
            points[i] = pos;
        }

        lineRenderer.positionCount = points.Length;
        lineRenderer.SetPositions(points);
        lineRenderer.enabled = true;

        // --- Extract turn-by-turn instructions ---
        var steps = new List<string>();
        if (route.Legs != null)
        {
            foreach (var leg in route.Legs)
            {
                if (leg.Steps == null) continue;
                foreach (var step in leg.Steps)
                {
                    if (step?.Maneuver?.Instruction != null)
                        steps.Add(step.Maneuver.Instruction);
                }
            }
        }

        RouteInstructions = steps;
        Debug.Log($"Route drawn: {count} geometry points, {steps.Count} steps.");
        OnRouteGeometryReady?.Invoke(points);
        OnRouteReady?.Invoke(RouteInstructions);
    }
}
