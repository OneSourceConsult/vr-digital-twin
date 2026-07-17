using Mapbox.Unity.Map;
using Mapbox.Utils;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;

public class HandleMissionModels : MonoBehaviour
{
    private const string GEOREFERENCING_FILE_NAME = "active_georeferencing.info.json";


    public const string MODEL_TAG = "FlightPlanModel";
    public const string MODEL_NAME = "ActiveMissionModel";
    public const string MODEL_INITIAL_NAME = "Node-0";
    public const string BOUNDING_BOX_NAME = "BoundingBox";

    private const string STATS = "stats";
    private const string BBOX = "bbox";
    private const string EPSG = "EPSG:4326";
    private const string MAX_X = "maxx";
    private const string MIN_X = "minx";
    private const string MAX_Y = "maxy";
    private const string MIN_Y = "miny";

    private const float MODEL_SPAWN_X_ROTATION_OFFSET = -90f;
    private const float MODEL_SPAWN_Z_ROTATION_OFFSET = 180f;
    private const float DEFAULT_MAP_ZOOM = 15f;

    [SerializeField]
    private MissionsScriptableObject _missionsScriptableObject;
    [SerializeField]
    private AbstractMap _map;
    [SerializeField]
    private MeshCollider _renderBounds;
    [SerializeField]
    private MapController _mapController;

    private bool _modelSpawned;
    private Transform _activeModelTransform;
    private Transform _mapTransform;
    private GameObject _boundingBox;
    private Vector2d? _modelCenter;

    // Start is called before the first frame update
    void Start()
    {
        _missionsScriptableObject.setupMissionModel.AddListener(SetupMissionModelOnMap);
        _missionsScriptableObject.missionModelReady.AddListener(AddModelToMap);

        _map.OnUpdated += () =>
        {
            Vector3 _ = UpdateBoundingBox();
        };

        _modelSpawned = false;
        _mapTransform = _map.transform;
    }

    private void SetupMissionModelOnMap(string modelUrl, string georeferencingUrl)
    {
        try
        {
            if (_boundingBox != null)
            {
                Destroy(_boundingBox);
                _modelCenter = null;
            }
            GetMissionFiles(modelUrl, georeferencingUrl);
        } catch (Exception ex) 
        {
            Debug.LogError($"Error setting up mission model - {ex.Message} {ex.StackTrace}");
        }
        
    }

    private void GetMissionFiles(string modelUrl, string georeferencingUrl)
    {
        Debug.Log("Get mission files");
        try
        {
            StartCoroutine(LoadFileFromURL(georeferencingUrl, (geo) =>
            {
                SaveGeoreferencingFile(geo);
                StartCoroutine(LoadFileFromURL(modelUrl, async (model) =>
                {
                    await Instantiate3DModel(modelUrl, model);
                }));
            }));
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error getting mission files - {ex.Message}");
        }
    }

#nullable enable
    private IEnumerator LoadFileFromURL(string url, Action<byte[]?> callback)
    {
        byte[]? model = null;
        UnityWebRequest? webRequest;

        try
        {
            webRequest = UnityWebRequest.Get(url);
            webRequest.certificateHandler = new BypassCertificate();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            webRequest = null;
        }
        if (webRequest != null)
        {
            using (webRequest)
            {
                yield return webRequest.SendWebRequest();

                if (webRequest.result == UnityWebRequest.Result.ConnectionError || webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError("Error: " + webRequest.error);
                }
                else
                {
                    model = webRequest.downloadHandler.data;
                }
            }
        }
        callback(model);
    }

    private void SaveGeoreferencingFile(byte[]? file)
    {
        if (file == null)
        {
            Debug.LogError("Georeferencing file not loaded");
            return;
        }

        string filePath = Path.Combine(Application.persistentDataPath, GEOREFERENCING_FILE_NAME);

        try
        {
            File.WriteAllBytes(filePath, file);
            Debug.Log($"File written successfully to: {filePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to write file: {ex.Message}");
        }
    }
#nullable disable

    private JObject GetFileCoordinates()
    {
        try 
        { 
            string persistentPath = Path.Combine(Application.persistentDataPath, GEOREFERENCING_FILE_NAME);
            if (!File.Exists(persistentPath))
            {
                return null;
            }
            string coordinatesFileContent = File.ReadAllText(persistentPath);
            JObject coordinatesJson = JObject.Parse(coordinatesFileContent);

            return (JObject)coordinatesJson[STATS][BBOX][EPSG][BBOX];
        }
        catch(Exception ex)
        {
            Debug.LogError($"Could not get georeferencing file - {ex.Message}");
            return null;
        }
    }

    private void GetModelCenter(JObject bboxJson)
    {
        try 
        {
            float maxX = bboxJson[MAX_X].ToObject<float>();
            float minX = bboxJson[MIN_X].ToObject<float>();
            float maxY = bboxJson[MAX_Y].ToObject<float>();
            float minY = bboxJson[MIN_Y].ToObject<float>();

            float midX = (maxX + minX) / 2;
            float midY = (maxY + minY) / 2;

            _modelCenter = new Vector2d(midY, midX);
        }
        catch(Exception ex)
        {
            Debug.LogError($"Error getting model center - {ex.Message}");
            _modelCenter = null;
        }
    }

    private void AddModelToMap()
    {
        try
        {
            JObject coordinates = GetFileCoordinates() ?? throw new Exception("Couldn't retrieve coordinates from georeferencing file");

            GetModelCenter(coordinates);

            if (_modelCenter == null)
            {
                throw new Exception("Couldn't calculate the model center");
            }

            Transform activeMissionModelTransform = _boundingBox.transform.Find(MODEL_NAME);
            if (activeMissionModelTransform == null)
            {
                throw new Exception("Couldn't find the model object");
            }
            _modelSpawned = true;
        }catch(Exception ex)
        {
            Debug.LogError($"Error adding model to map: {ex.Message}");
        }
    }

    private void AdjustCreatedModel(Transform newModel, Vector3 targetSize)
    {
        try
        {
            if (newModel == null)
            {
                throw new Exception("Got newModel transform as null value");
            }

            _activeModelTransform = newModel;
            _activeModelTransform.name = MODEL_NAME;
            _activeModelTransform.tag = MODEL_TAG;

            _activeModelTransform.SetParent(_boundingBox.transform);

            _activeModelTransform.transform.Rotate(new Vector3(MODEL_SPAWN_X_ROTATION_OFFSET, 0, MODEL_SPAWN_Z_ROTATION_OFFSET));
            _activeModelTransform.localPosition = new Vector3(0, 0.1f, _boundingBox.transform.localScale.z * 0.33f);

            Bounds bboxBounds = CalculateBounds(newModel.gameObject);

            Vector3 bboxScale = _boundingBox.transform.localScale * CalcScaleFactor() * 0.5f;

            Vector3 scale = new Vector3(
                targetSize.x / bboxBounds.size.x,
                targetSize.y / bboxBounds.size.y,
                targetSize.z / bboxBounds.size.z
            );
            scale *= 0.5f;

            float uniformScale = Mathf.Min(scale.x, scale.y, scale.z);
            newModel.localScale *= uniformScale;
        }
        catch(Exception ex) 
        {
            Debug.LogError($"Error adjusting created model: {ex.Message}");
        }
    }

    private Vector3 UpdateBoundingBox()
    {
        try
        {
            if (_boundingBox == null)
            {
                _boundingBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _boundingBox.transform.name = BOUNDING_BOX_NAME;
                _boundingBox.transform.SetParent(_mapTransform);
                ChangeBBoxMaterial(_boundingBox);
            }

            JObject modelBoundingBox = GetFileCoordinates();

            Vector2d topLeft = new Vector2d(modelBoundingBox[MIN_X].ToObject<float>(), modelBoundingBox[MAX_Y].ToObject<float>());
            Vector2d bottomRight = new Vector2d(modelBoundingBox[MAX_X].ToObject<float>(), modelBoundingBox[MIN_Y].ToObject<float>());

            Vector3 bbTopLeft = _map.GeoToWorldPosition(topLeft, true);
            Vector3 bbBottomRight = _map.GeoToWorldPosition(bottomRight, true);
            GetModelCenter(modelBoundingBox);

            Vector3 size = new Vector3(
                Mathf.Abs(bbTopLeft.x - bbBottomRight.x),
                0f,
                Mathf.Abs(bbTopLeft.z - bbBottomRight.z)
            );
            size.y = Mathf.Min(size.x, size.z);

            Vector3 newWorldPosition = _map.GeoToWorldPosition(_modelCenter.Value, false);

            newWorldPosition.y = -_mapController.mapHeightOffset;

            _boundingBox.transform.position = newWorldPosition;
            _boundingBox.transform.localScale = size / _map.transform.localScale.x;

            return size;
    }catch(Exception e)
        {
            Debug.LogError($"Error updating bounding box: {e}");
            return Vector3.zero;
        }
    }

    private void ChangeBBoxMaterial(GameObject bbox)
    {
        Renderer rend = bbox.GetComponent<Renderer>();
        Material transparentMat = new Material(Shader.Find("StencilClear"));
        transparentMat.color = new Color(0f, 1f, 0f, 0.3f);
        transparentMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        transparentMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        transparentMat.SetInt("_ZWrite", 0);
        transparentMat.DisableKeyword("_ALPHATEST_ON");
        transparentMat.EnableKeyword("_ALPHABLEND_ON");
        transparentMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        transparentMat.renderQueue = 3000;

        rend.material = transparentMat;
    }

#nullable enable
    private async Task Instantiate3DModel(string modelUrl, byte[]? model)
    {
        if (model == null)
        {
            Debug.LogError($"Model not loaded");
            return;
        }

        GLTFast.GltfImport gltf = new();

        if (await gltf.LoadGltfBinary(model, new Uri(modelUrl)))
        {

            if (await gltf.InstantiateMainSceneAsync(_mapTransform))
            {
                Vector3? bboxPosition = null;
                
                bboxPosition = UpdateBoundingBox();

                AdjustCreatedModel(_mapTransform.Find(MODEL_INITIAL_NAME), bboxPosition.Value);
            }
            else
            {
                Debug.LogError($"Model not instantiated");
            }
        }

        _missionsScriptableObject.MissionModelReady();
    }
#nullable disable

    private Bounds CalculateBounds(GameObject bbox)
    {
        var renderers = bbox.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    private float CalcScaleFactor()
    {
        return Mathf.Pow(2f, (_map.AbsoluteZoom - DEFAULT_MAP_ZOOM));
    }

    private void DeactivateMissionModel()
    {
        try
        {
            if (_modelCenter == null)
            {
                throw new Exception($"_modelCenter value is null");
            }

            Vector3 missionModelUnityPosition = _map.GeoToWorldPosition(_modelCenter.Value, false);
            missionModelUnityPosition.y = _renderBounds.bounds.center.y;

            if (!_renderBounds.bounds.Contains(missionModelUnityPosition))
            {
                _activeModelTransform.gameObject.SetActive(false);
            }
            _activeModelTransform.gameObject.SetActive(true);
        }
        catch (Exception ex) 
        {
            Debug.LogError($"Error deactivating mission model - {ex.Message}");
        }
    }
}
