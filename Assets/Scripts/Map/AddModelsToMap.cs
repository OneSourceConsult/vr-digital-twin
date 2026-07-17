using Mapbox.Unity.Map;
using Mapbox.Utils;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class AddModelsToMap : MonoBehaviour
{
    [SerializeField] private AbstractMap _map;
    [SerializeField] private GameObject _model;
    [SerializeField] private float _modelScale = 1.0f;
    [SerializeField] private MissionsScriptableObject _missionStore;
    private GameObject _spawnedModel;
    private bool _shouldShowModel = false;
    private Vector2d? _currentLocation = null;

    public void ShowModelOnMap(bool isOn)
    {
        Debug.Log($"[AddModelsToMap] ShowModelOnMap called: isOn={isOn}, FlightPlan={_missionStore.FlightPlan?.name ?? "NULL"}");
        _shouldShowModel = isOn;
        DestroyCurrentModel();

        if (isOn && _missionStore.FlightPlan != null)
        {
            _currentLocation = GetFlightPlanCenter(_missionStore.FlightPlan);
            Debug.Log($"[AddModelsToMap] Center calculated: {_currentLocation?.ToString() ?? "NULL"}");
            if (_currentLocation != null)
            {
                SpawnModelAtLocation(_currentLocation.Value);
                Debug.Log($"[AddModelsToMap] Model spawned at {_currentLocation.Value}");
            }
        }
    }

    public void RefreshModelOnMap()
    {
        if (_shouldShowModel && _missionStore.FlightPlan != null)
        {
            DestroyCurrentModel();
            _currentLocation = GetFlightPlanCenter(_missionStore.FlightPlan);
            if (_currentLocation != null)
            {
                SpawnModelAtLocation(_currentLocation.Value);
            }
        }
    }

    private Vector2d? GetFlightPlanCenter(FlightPlans flightPlan)
    {
        try
        {
            if (string.IsNullOrEmpty(flightPlan.bounding_box))
            {
                Debug.LogWarning("[AddModelsToMap] FlightPlan bounding_box is null or empty");
                return null;
            }

            JObject bbox = JObject.Parse(flightPlan.bounding_box);
            JArray coordinates = bbox["geometry"]["coordinates"][0] as JArray;

            if (coordinates == null || coordinates.Count == 0)
            {
                Debug.LogWarning("[AddModelsToMap] No coordinates found in bounding_box");
                return null;
            }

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

            double centerLat = (minLat + maxLat) / 2.0;
            double centerLon = (minLon + maxLon) / 2.0;

            Debug.Log($"[AddModelsToMap] Calculated center: lat={centerLat}, lon={centerLon}");
            return new Vector2d(centerLat, centerLon);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[AddModelsToMap] Error getting FlightPlan center: {ex.Message}");
            return null;
        }
    }

    private void SpawnModelAtLocation(Vector2d location)
    {
        _spawnedModel = Instantiate(_model);
        _spawnedModel.transform.localPosition = _map.GeoToWorldPosition(location, false);
        _spawnedModel.transform.localScale = new Vector3(_modelScale, _modelScale, _modelScale);
        _spawnedModel.transform.rotation = Quaternion.Euler(0, -90, 0);

        DisableMeshRenderer("Collider");
        DisableMeshRenderer("HandleSphere");
    }

    private void DestroyCurrentModel()
    {
        if (_spawnedModel != null)
        {
            Destroy(_spawnedModel);
            _spawnedModel = null;
        }
    }

    private void DisableMeshRenderer(string childName)
    {
        if (_spawnedModel == null) return;

        Transform childTransform = _spawnedModel.transform.Find(childName);
        if (childTransform != null)
        {
            MeshRenderer meshRenderer = childTransform.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }
        }
    }

    void Update()
    {
        if (_spawnedModel != null && _currentLocation != null)
        {
            _spawnedModel.transform.localPosition = _map.GeoToWorldPosition(_currentLocation.Value, false);
            _spawnedModel.transform.localScale = new Vector3(_modelScale, _modelScale, _modelScale);
            _spawnedModel.transform.rotation = Quaternion.Euler(0, -90, 0);
            CheckModelBounds();
        }
        else if (_shouldShowModel && _spawnedModel == null)
        {
            Debug.LogWarning("[AddModelsToMap] Model should be visible but _spawnedModel is null!");
        }
    }

    private void CheckModelBounds()
    {
        if (_spawnedModel == null || _map == null) return;

        Vector3 modelPosition = _spawnedModel.transform.localPosition;
        float tileSize = _map.UnityTileSize;
        float halfWidth = (tileSize * 3) / 2f;
        float halfHeight = (tileSize * 3) / 2f;

        bool isWithinBounds = modelPosition.x >= -halfWidth &&
                              modelPosition.x <= halfWidth &&
                              modelPosition.z >= -halfHeight &&
                              modelPosition.z <= halfHeight;

        SetModelVisibility(isWithinBounds);
    }

    private void SetModelVisibility(bool visible)
    {
        if (_spawnedModel == null) return;

        MeshRenderer[] meshRenderers = _spawnedModel.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in meshRenderers)
        {
            if (renderer.gameObject.name != "Collider" && renderer.gameObject.name != "HandleSphere")
            {
                renderer.enabled = visible;
            }
        }
    }

    void OnDestroy()
    {
        DestroyCurrentModel();
    }
}