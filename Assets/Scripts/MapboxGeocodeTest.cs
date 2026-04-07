using UnityEngine;
using Mapbox.Unity;
using Mapbox.Geocoding;
using Mapbox.Utils;

public class MapboxGeocodeTest : MonoBehaviour
{
    [Header("Test Location Name")]
    public string placeName = "Leeds Town Hall";

    [ContextMenu("Test Geocode")]
    public void TestGeocode()
    {
        if (string.IsNullOrEmpty(placeName))
        {
            Debug.LogError("Place name is empty!");
            return;
        }

        Debug.Log("Sending geocode request for: " + placeName);

        var resource = new ForwardGeocodeResource(placeName);
        resource.Autocomplete = false;

        MapboxAccess.Instance.Geocoder.Geocode(resource, OnGeocodeResponse);
    }

    private void OnGeocodeResponse(ForwardGeocodeResponse res)
    {
        if (res == null || res.Features == null || res.Features.Count == 0)
        {
            Debug.LogError("Geocode failed — no results.");
            return;
        }

        var center = res.Features[0].Center;

        // Unity Mapbox SDK returns (lat, lon)
        double latitude = center.x;
        double longitude = center.y;

        Debug.Log("SUCCESS ✅");
        Debug.Log($"Latitude:  {latitude}");
        Debug.Log($"Longitude: {longitude}");
        Debug.Log($"Correct Vector2d for Mapbox Directions (lon, lat): ({longitude}, {latitude})");

        // Extra clarity print
        Debug.Log($"Vector2d format (lon, lat): ({longitude}, {latitude})");
    }
}