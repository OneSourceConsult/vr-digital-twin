using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using System;
using GLTFast;

public class LoadModel : MonoBehaviour
{
    [SerializeField] public GameObject _handle;
    [SerializeField] public RayInteractable _rayGrab;
    [SerializeField] public GrabInteractable _grabGrab;
    [SerializeField] public GameObject _collider;
    [SerializeField] private ImagesScriptableObject _imagesStore;
    [SerializeField] private GltfAsset _model;
    [SerializeField] private AddModelsToMap _addModelsToMap;
    [SerializeField] private MissionsScriptableObject _missionStore;
    [SerializeField] private float _modelHeightOffset = 0.3f;

    private float width;
    private const string MODEL_TAG = "FlightPlanModel";
    private const float MODEL_SCALE = 0.005f;
    private const float MODEL_SCALING_FACTOR_OFFSET = 0.85f;
    private const string LOCAL_MODELS_FOLDER = "3DModels";

    private void Start()
    {
        //StartCoroutine(LoadDefaultModel());
    }

    //private IEnumerator LoadDefaultModel()
    //{
    //    string localUrl = System.IO.Path.Combine(Application.streamingAssetsPath, LOCAL_MODELS_FOLDER, "model.glb");
    //    localUrl = localUrl.Replace("\\", "/");
    //
    //    // On Android/iOS, StreamingAssets requires a URI prefix
    //    if (!localUrl.StartsWith("http") && !localUrl.StartsWith("jar:"))
    //    {
    //        localUrl = "file://" + localUrl;
    //    }
    //
    //    Debug.Log($"[LoadModel] Loading default model from: {localUrl}");
    //
    //    UnityWebRequest localRequest = null;
    //
    //    try
    //    {
    //        localRequest = UnityWebRequest.Get(localUrl);
    //    }
    //    catch (Exception e)
    //    {
    //        Debug.LogException(e);
    //        yield break;
    //    }
    //
    //    using (localRequest)
    //    {
    //        yield return localRequest.SendWebRequest();
    //
    //        if (localRequest.result == UnityWebRequest.Result.ConnectionError ||
    //            localRequest.result == UnityWebRequest.Result.ProtocolError)
    //        {
    //            Debug.LogError($"[LoadModel] Default model not found at: {localUrl}. Make sure 'model.glb' exists in StreamingAssets/{LOCAL_MODELS_FOLDER}/");
    //            yield break;
    //        }
    //
    //        byte[] modelData = localRequest.downloadHandler.data;
    //        Uri sourceUri = new Uri(localUrl);
    //
    //        InstantiateGltfModel(modelData, sourceUri);
    //    }
    //}

    private void OnEnable()
    {
        _imagesStore.layerUpdatedEvent.AddListener(Load3dModel);
    }

    private void OnDisable()
    {
        _imagesStore.layerUpdatedEvent.RemoveListener(Load3dModel);
    }

    public void Load3dModel(WMS_Layer layer)
    {
        string url = null;
        string layerName = null;

        if (layer != null && layer.link_3d != null && layer.link_3d != "")
        {
            url = layer.link_3d;
        }

        if (layer != null && layer.layer != null && layer.layer != "")
        {
            layerName = layer.layer;
        }

        if (url == null)
        {
            return;
        }

        if (url.Contains("?"))
        {
            url = url.Split("?")[0];
        }

        StartCoroutine(LoadModelFromURLWithFallback(url, layerName, (modelData, sourceUri) =>
        {
            if (modelData == null)
            {
                Debug.LogError($"Model not loaded from network or local resources");
                return;
            }

            InstantiateGltfModel(modelData, sourceUri);
        }));
    }

    private async void InstantiateGltfModel(byte[] modelData, Uri sourceUri)
    {
        GltfImport gltf = new GltfImport();

        if (await gltf.LoadGltfBinary(modelData, sourceUri))
        {
            if (await gltf.InstantiateMainSceneAsync(transform))
            {
                CleanAllFlightPlanModels();

                Transform newModel = transform.GetChild(transform.childCount - 1);
                newModel.tag = MODEL_TAG;
                newModel.name = MODEL_TAG;

                AdjustModel(() =>
                {
                    _missionStore.missionFlightPlanLoaded.Invoke();

                    if (_addModelsToMap != null)
                    {
                        _addModelsToMap.RefreshModelOnMap();
                    }
                });
            }
            else
            {
                Debug.LogError($"[LoadModel] Model not instantiated");
            }
        }
        else
        {
            Debug.LogError($"[LoadModel] Failed to load GLTF binary");
        }
    }

    public void AdjustModel(Action onComplete = null)
    {
        _handle.SetActive(true);
        StartCoroutine(AdjustModelNextFrame(onComplete));
    }

    private IEnumerator AdjustModelNextFrame(Action onComplete = null)
    {
        yield return null;
        yield return null;

        foreach (Transform child in transform)
        {
            if (child.CompareTag(MODEL_TAG))
            {
                child.localPosition = new Vector3(0, 0.1f, 0);
                child.localRotation = Quaternion.Euler(new Vector3(-90, 0, -90));
                child.localScale = new Vector3(MODEL_SCALE, MODEL_SCALE, MODEL_SCALE);

                yield return null;

                float fitFactor = ScaleMissionModelToFit(child);
                child.localScale *= fitFactor;

                yield return null;

                Renderer colliderRenderer = _collider.GetComponent<Renderer>();
                if (colliderRenderer != null)
                {
                    Bounds modelBounds = new Bounds();
                    bool initialized = false;

                    foreach (Renderer r in child.GetComponentsInChildren<Renderer>())
                    {
                        if (!initialized) { modelBounds = r.bounds; initialized = true; }
                        else modelBounds.Encapsulate(r.bounds);
                    }

                    if (initialized)
                    {
                        Vector3 offset = colliderRenderer.bounds.center - modelBounds.center;

                        child.localPosition += transform.InverseTransformDirection(offset);
                        child.localPosition += new Vector3(0, 0.05f, 0);
                    }
                }
            }
        }

        onComplete?.Invoke();
    }

    private void CleanAllFlightPlanModels()
    {
        GameObject[] allModels = GameObject.FindGameObjectsWithTag(MODEL_TAG);

        foreach (GameObject model in allModels)
        {
            DestroyImmediate(model);
        }

        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        foreach (GameObject obj in allObjects)
        {
            if (obj.name.Contains(MODEL_TAG))
            {
                DestroyImmediate(obj);
            }
        }
    }

    IEnumerator LoadModelFromURLWithFallback(string url, string layerName, Action<byte[], Uri> callback)
    {
        byte[] model = null;
        Uri sourceUri = new Uri(url);
        UnityWebRequest webRequest = null;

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

                if (webRequest.result == UnityWebRequest.Result.ConnectionError ||
                    webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogWarning($"Network error loading model: {webRequest.error}. Trying local fallback...");
                }
                else
                {
                    model = webRequest.downloadHandler.data;
                }
            }
        }

        // --- Fallback: load from StreamingAssets/3DModels/<layerName>.glb ---
        if (model == null && !string.IsNullOrEmpty(layerName))
        {
            string localUrl = System.IO.Path.Combine(Application.streamingAssetsPath, LOCAL_MODELS_FOLDER, $"{layerName}.glb");
            localUrl = localUrl.Replace("\\", "/");

            if (!localUrl.StartsWith("http") && !localUrl.StartsWith("jar:"))
            {
                localUrl = "file://" + localUrl;
            }

            Debug.LogWarning($"Trying local fallback at: {localUrl}");

            UnityWebRequest localRequest = null;
            try
            {
                localRequest = UnityWebRequest.Get(localUrl);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                localRequest = null;
            }

            if (localRequest != null)
            {
                using (localRequest)
                {
                    yield return localRequest.SendWebRequest();

                    if (localRequest.result == UnityWebRequest.Result.ConnectionError ||
                        localRequest.result == UnityWebRequest.Result.ProtocolError)
                    {
                        Debug.LogError($"Local model not found at: {localUrl}. Make sure the file exists as {layerName}.glb in StreamingAssets/{LOCAL_MODELS_FOLDER}/");
                    }
                    else
                    {
                        model = localRequest.downloadHandler.data;
                        sourceUri = new Uri(localUrl);
                        Debug.Log($"Loaded model from local StreamingAssets: {localUrl}");
                    }
                }
            }
        }

        callback(model, sourceUri);
    }

    private GameObject GetFlightPlanGameObject()
    {
        try
        {
            foreach (Transform t in GetComponentInChildren<Transform>())
            {
                if (t.CompareTag(MODEL_TAG))
                {
                    return t.gameObject;
                }
            }
            return null;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error getting flight plan model from Model transform - {ex.Message}");
            return null;
        }
    }

    private float ScaleMissionModelToFit(Transform missionModelTransform)
    {
        try
        {
            Renderer colliderRenderer = _collider.GetComponent<Renderer>();
            if (colliderRenderer == null)
                throw new Exception("Could not get collider bounds to calculate the scale factor");

            GameObject flightPlanModel = GetFlightPlanGameObject();
            if (flightPlanModel == null)
                throw new Exception("Could not find flight plan model");

            Physics.SyncTransforms();

            Bounds modelBounds = new Bounds();
            bool boundsInitialized = false;

            foreach (Renderer r in flightPlanModel.GetComponentsInChildren<Renderer>())
            {
                if (!boundsInitialized)
                {
                    modelBounds = r.bounds;
                    boundsInitialized = true;
                }
                else
                {
                    modelBounds.Encapsulate(r.bounds);
                }
            }

            if (!boundsInitialized)
                throw new Exception("Could not get mission model bounds");

            Vector3 colliderSize = colliderRenderer.bounds.size;
            Vector3 modelSize = modelBounds.size;

            float scaleFactor = Mathf.Min(
                colliderSize.x / modelSize.x,
                colliderSize.y / modelSize.y,
                colliderSize.z / modelSize.z
            ) * MODEL_SCALING_FACTOR_OFFSET;

            Debug.Log($"[LoadModel] ColliderSize: {colliderSize}, ModelSize: {modelSize}, ScaleFactor: {scaleFactor}");

            return scaleFactor;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error scaling mission model to fit: {ex}");
            return 1f;
        }
    }
}