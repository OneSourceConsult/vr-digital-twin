using GLTFast;
using System;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Collections;

public class HandleUserPins : MonoBehaviour
{
    private const string OPERATOR_MARKER_MODEL = "OperatorMarker.glb";
    private const float MARKERS_Y_OFFSET = 0.5f;

    [SerializeField] private UsersScriptableObject _usersScriptableObject;
    [SerializeField] private AbstractMap _map;
    [SerializeField] private Collider _renderBounds;
    [SerializeField] private MQTTClient mqttClient;

    [Header("Marker Settings")]
    [SerializeField] private float markerScale = 0.1f;

    private Dictionary<int, UserMarker> _mapMarkers;
    private bool _usersFetched;
    private bool _mapInitialized;
    private bool _needsMarkerUpdate = false;

    [SerializeField]
    private bool _debugMode = false; 

    void Start()
    {
        if (_debugMode)
        {
            Debug.Log("HandleUserPins: Debug Mode Enabled");
            Debug.Log("[HandleUserPins] Initializing");
        }
        _mapMarkers = new Dictionary<int, UserMarker>();

        if (_usersScriptableObject != null)
        {
            _usersScriptableObject.usersFetchedEvent.AddListener(CreateMarkers);
            _usersScriptableObject.usersGeoUpdateEvent.AddListener(OnUserGeoUpdated);
            if (_debugMode)
                Debug.Log("[HandleUserPins] Registered for user events");
        }
        else {
            Debug.LogError("[HandleUserPins] UsersScriptableObject is null");
        }

        if (_map != null)
        {
            _map.OnInitialized += OnMapInitialized;
            _map.OnUpdated += OnMapUpdated;
            if (_debugMode)
                Debug.Log("[HandleUserPins] Registered for map events");
        } else
        {
                Debug.LogError("[HandleUserPins] Map is null");
        }

            StartCoroutine(FallbackMapCheck());
    }

    void Update()
    {
        if (_needsMarkerUpdate)
        {
            _needsMarkerUpdate = false;
            UpdateAllMarkers();
        }

        if (_map != null && !_mapInitialized && _map.IsAccessTokenValid)
        {
            _mapInitialized = true;
            _needsMarkerUpdate = true;
        }
    }

    private IEnumerator FallbackMapCheck()
    {
        yield return new WaitForSeconds(3f);

        if (!_mapInitialized && _map != null)
        {
            OnMapInitialized();
            if (_debugMode)
                Debug.Log("[HandleUserPins] Fallback: Forcing map initialization");
        }
    }

    void OnMapInitialized()
    {
        _mapInitialized = true;
        _needsMarkerUpdate = true;
        if (_debugMode)
            Debug.Log("[HandleUserPins] Map initialized");
    }

    private void OnUserGeoUpdated()
    {
        if (_debugMode)
            Debug.Log("[HandleUserPins] User geo updated event received");
        _needsMarkerUpdate = true;
    }

    private void OnMapUpdated()
    {
        if (!_mapInitialized)
        {
            _mapInitialized = true;
            Debug.Log("[HandleUserPins] Map updated - setting initialized to true");
        }
            _needsMarkerUpdate = true;
    }



    private void UpdateAllMarkers()
    {
        if (_mapMarkers == null || _mapMarkers.Count == 0)
        {
            if (_debugMode)
                Debug.Log($"[HandleUserPins] Cannot update markers: usersFetched={_usersFetched}, mapInitialized={_mapInitialized}, markers={_mapMarkers?.Count}");
            return;
        }

        if(_debugMode)
            Debug.Log($"[HandleUserPins] Updating {_mapMarkers.Count} markers");

        foreach (var pair in _mapMarkers)
        {
            UpdateMarkerPosition(pair.Key, pair.Value);
        }
    }

    private void UpdateMarkerPosition(int userId, UserMarker marker)
    {
        if (marker?.PinGameObject == null)
        {
            Debug.LogError($"[HandleUserPins] Marker or GameObject is null for userId: {userId}");
            return;
        }

        if (!_mapInitialized)
        {
            Debug.LogWarning($"[HandleUserPins] Map not initialized yet. Cannot update marker for userId: {userId}");
            return;
        }

        Geo geo = GetUserGeoPosition(userId);

        if (geo.lat == 0 && geo.lon == 0)
        {
            Debug.LogWarning($"[HandleUserPins] Invalid geo coordinates for userId: {userId}. Skipping marker update.");
            return;
        }

        try
        {
            Vector3 worldPos = _map.GeoToWorldPosition(
                new Vector2d(geo.lat, geo.lon),
                true
            );

            worldPos.y = MARKERS_Y_OFFSET;

            marker.PinGameObject.transform.position = worldPos;

            RescaleMarker(marker.PinGameObject);
            UpdateBounds(marker.PinGameObject);

            if (_debugMode)
                Debug.Log($"[HandleUserPins] Updated marker position for userId: {userId} to {worldPos}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[HandleUserPins] Error updating marker position for userId: {userId}. Exception: {ex.Message}");
        }
    }

    private Geo GetUserGeoPosition(int userId)
    {
        Geo geo = new Geo();

        User user = _usersScriptableObject?.GetUser(userId);
        if (user != null)
        {
            user.data_configs ??= new();
            user.data_configs.portal ??= new();
            user.data_configs.portal.geo ??= new Geo();

            geo = user.data_configs.portal.geo;
        }

        return geo;
    }

    private void CreateMarkers(Dictionary<int, User> users)
    {
        if (_debugMode)
        {
            Debug.Log($"[HandleUserPins] Creating markers for {users.Count} users");
        }
        _usersFetched = true;

        foreach (var pair in users)
        {
            if (_mapMarkers.ContainsKey(pair.Key))
            {
                if (_debugMode)
                    Debug.LogWarning($"[HandleUserPins] Marker already exists for userId: {pair.Key}. Skipping creation.");
                continue;
            }

            var marker = new UserMarker(pair.Value);
            _mapMarkers.Add(pair.Key, marker);
            CreateUserMarker(marker);
        }
    }

    private async void CreateUserMarker(UserMarker marker)
    {
        try
        {
            if (_debugMode)
                Debug.Log($"[HandleUserPins] Creating marker for userId: {marker.User.id}");
            string modelPath = Path.Combine(Application.streamingAssetsPath, OPERATOR_MARKER_MODEL);

            if (_debugMode)
                Debug.Log($"[HandleUserPins] Loading model from path: {modelPath}");

            var gltf = new GltfImport();
            bool loaded = await gltf.Load(modelPath);

            if (!loaded)
            {
                Debug.LogError($"[HandleUserPins] Failed to load GLTF model for userId: {marker.User.id}. Using fallback marker.");
                CreateFallbackMarker(marker);
                return;
            }

            GameObject markerObject = new GameObject($"Marker_{marker.User.id}_{marker.User.name}");
            marker.PinGameObject = markerObject;

            markerObject.SetActive(false);

            try
            {
                await gltf.InstantiateMainSceneAsync(markerObject.transform);
                if (_debugMode)
                    Debug.Log($"[HandleUserPins] Successfully instantiated GLTF model for userId: {marker.User.id}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[HandleUserPins] Error instantiating GLTF model for userId: {marker.User.id}. Exception: {ex.Message}. Using fallback marker.");
                CreateFallbackMarkerVisual(markerObject);
            }

            if (_map != null)
            {
                markerObject.transform.SetParent(_map.transform, false);
            }

            Vector3 initialPos = Vector3.zero;
            initialPos.y = MARKERS_Y_OFFSET;
            markerObject.transform.position = initialPos;
            if (_debugMode)
                Debug.Log($"[HandleUserPins] Marker created for userId: {marker.User.id} at initial position {initialPos}");
        }
        catch (Exception ex)
        {
        }
    }

    private void CreateFallbackMarker(UserMarker marker)
    {
        GameObject markerObject = new GameObject($"Marker_{marker.User.id}_{marker.User.name}");
        marker.PinGameObject = markerObject;

        markerObject.SetActive(false);

        CreateFallbackMarkerVisual(markerObject);

        if (_map != null)
        {
            markerObject.transform.SetParent(_map.transform, false);
        }

        Vector3 initialPos = Vector3.zero;
        initialPos.y = MARKERS_Y_OFFSET;
        markerObject.transform.position = initialPos;
    }

    private void CreateFallbackMarkerVisual(GameObject markerObject)
    {
        var debugRenderer = markerObject.AddComponent<MeshRenderer>();
        var debugFilter = markerObject.AddComponent<MeshFilter>();

        debugFilter.mesh = CreateSimpleMarkerMesh();
        debugRenderer.material = new Material(Shader.Find("Standard"));
        debugRenderer.material.color = Color.red;
    }

    private Mesh CreateSimpleMarkerMesh()
    {
        Mesh mesh = new Mesh();

        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-0.5f, 0, -0.5f),
            new Vector3(0.5f, 0, -0.5f),
            new Vector3(-0.5f, 1, -0.5f),
            new Vector3(0.5f, 1, -0.5f),
            new Vector3(-0.5f, 0, 0.5f),
            new Vector3(0.5f, 0, 0.5f),
            new Vector3(-0.5f, 1, 0.5f),
            new Vector3(0.5f, 1, 0.5f)
        };

        int[] triangles = new int[]
        {
            0, 2, 1, 1, 2, 3,
            4, 5, 6, 5, 7, 6,
            0, 1, 4, 1, 5, 4,
            2, 6, 3, 3, 6, 7,
            0, 4, 2, 2, 4, 6,
            1, 3, 5, 3, 7, 5
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        return mesh;
    }

    private void UpdateBounds(GameObject marker)
    {
        if (_renderBounds == null || marker == null) return;

        Vector3 pos = marker.transform.position;
        pos.y = _renderBounds.bounds.center.y;

        bool isInBounds = _renderBounds.bounds.Contains(pos);
        marker.SetActive(isInBounds);
    }

    private void RescaleMarker(GameObject marker)
    {
        if (marker == null || _map == null) return;

        float scale = (1f / _map.transform.localScale.x) * markerScale;
        marker.transform.localScale = Vector3.one * scale;
    }

    public void StartDeviceGeoTracking(string deviceId, string driverDeviceId)
    {
        if (mqttClient == null) return;

        mqttClient.ActivateGeoDriver(deviceId, driverDeviceId);
    }
}

[System.Serializable]
public class UserMarker
{
    public User User { get; private set; }
    public GameObject PinGameObject { get; set; }

    public UserMarker(User user)
    {
        User = user;
        PinGameObject = null;
    }
}