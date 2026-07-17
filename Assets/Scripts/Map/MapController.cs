using System;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

public class MapController : MonoBehaviour
{
    [SerializeField]
    private const float STEP_SIZE = 1f;
    [SerializeField]
    private MissionsScriptableObject _missionsScriptableObject;
    [SerializeField]
    private GameObject _mapGameObject;
    [SerializeField]
    private AbstractMap _map;
    [SerializeField]
    private Vector3 _mapTargetPosition;

    [SerializeField] private TMP_InputField latitudeInputField;
    [SerializeField] private TMP_InputField longitudeInputField;
    [SerializeField] private Button confirmButton;

    private readonly float DEFAULT_LATITUDE = 40.2115f;
    private readonly float DEFAULT_LONGITUDE = -8.4292f;

    private readonly float minZoom = 14f;
    private readonly float maxZoom = 18f;

    private readonly Vector3 MAP_DEFAULT_POSITION = new Vector3(3.350086f, 0f, -1.663396f);

    public float mapHeightOffset;

    void Start()
    {
        latitudeInputField.text = DEFAULT_LATITUDE.ToString(CultureInfo.InvariantCulture);
        longitudeInputField.text = DEFAULT_LONGITUDE.ToString(CultureInfo.InvariantCulture);
        _missionsScriptableObject.flightPlanUpdateEvent.AddListener(_ChangeMapCoords);
        confirmButton.onClick.AddListener(OnConfirmButtonPressed);
    }

    void Update()
    {
        ForceMapPosition();
        HandleZoomInput();
    }

    private void _ChangeMapCoords(FlightPlans flightPlan)
    {
        if (flightPlan == null) return;

        try
        {
            JObject bbox = JObject.Parse(flightPlan.bounding_box);
            JArray coordinates = bbox["geometry"]["coordinates"][0] as JArray;

            double minLat = double.MaxValue, maxLat = double.MinValue;
            double minLon = double.MaxValue, maxLon = double.MinValue;

            foreach (JArray point in coordinates)
            {
                double lon = point[0].Value<double>();
                double lat = point[1].Value<double>();
                if (lat < minLat) minLat = lat;
                if (lat > maxLat) maxLat = lat;
                if (lon < minLon) minLon = lon;
                if (lon > maxLon) maxLon = lon;
            }

            Vector2d latLon = new Vector2d(
                (minLat + maxLat) / 2.0,
                (minLon + maxLon) / 2.0
            );
            UpdateMapPosition(latLon);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error changing map coords from FlightPlan: {ex.Message}");
        }
    }

    public void OnConfirmButtonPressed()
    {
        string latText = latitudeInputField.text;
        string lonText = longitudeInputField.text;

        if (float.TryParse(latText, NumberStyles.Float, CultureInfo.InvariantCulture, out float lat) &&
            float.TryParse(lonText, NumberStyles.Float, CultureInfo.InvariantCulture, out float lon))
        {
            Vector2d latLon = new Vector2d(lat, lon);
            UpdateMapPosition(latLon);
        }
        else
        {
            Debug.LogError($"Invalid Latitude or Longitude: '{latText}', '{lonText}'");
        }
    }

    private void UpdateMapPosition(Vector2d latLon)
    {
        if (latLon.x == 0 && latLon.y == 0) return;
        _map.UpdateMap(latLon, _map.Zoom);
    }

    private void HandleZoomInput()
    {
        float zoomDelta = 0f;

        if (OVRInput.GetDown(OVRInput.Button.Three))
        {
            zoomDelta += 0.5f;
        }

        if (OVRInput.GetDown(OVRInput.Button.Four))
        {
            zoomDelta -= 0.5f;
        }

        if (Mathf.Abs(zoomDelta) > 0f)
        {
            float newZoom = Mathf.Clamp(_map.Zoom + zoomDelta, minZoom, maxZoom);
            _map.UpdateMap(newZoom);
        }
    }

    public void ChangeMapCoords(double lat, double lon)
    {
        Vector2d latLon = new Vector2d(lat, lon);
        UpdateMapPosition(latLon);
    }

    private void ForceMapPosition()
    {
        _map.transform.localPosition =
            MAP_DEFAULT_POSITION + new Vector3(0f, mapHeightOffset, 0f);
    }
}
