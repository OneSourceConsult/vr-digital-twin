using LibTessDotNet;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class HandleWMSLayer : MonoBehaviour
{
    private const string LAYER_NAME = "layerContainer";
    private const float LAYER_OFFSET = 0.0001f;
    private const int JARRAY_ROOT = 0;
    private const int X = 0;
    private const int Y = 1;
    private const string LAYER_BASE_MATERIAL_PATH = "Materials/WMSLayerMaterial";

    [SerializeField]
    private AbstractMap _map;
    [SerializeField]
    private MapController _mapController;
    [SerializeField]
    private MissionsScriptableObject _missionsScriptableObject;
    [SerializeField]
    private MeshCollider _renderBounds;

    private GameObject _layersContainer;
    private float _layerOffset = 0;
    private int _layerCount = 0;

    private Vector2d? _wmsCenter = Vector2d.zero;
    private Vector3? wmsLayerPivotPointOffset = null;
    private bool layerSetupComplete = false;

    private Material _layersBaseMaterial;

    void Start()
    {
        _missionsScriptableObject.setupWMSLayer.AddListener(LoadGeoJsonFromFile);
        _layersBaseMaterial = Resources.Load<Material>(LAYER_BASE_MATERIAL_PATH);

        if( _layersBaseMaterial == null)
        {
            Debug.LogError($"WMS layer base Material not found");
        }

        _layersContainer = new GameObject(LAYER_NAME);
        _layersContainer.transform.SetParent(_map.transform);

        LoadGeoJsonFromFile("IMFire-imfire_406d676d-3d34-439e-94c8-37b04a06789e_20250616095051.json");
        RescaleAfterPivotChange();
    }

    void Update()
    {
        if (layerSetupComplete)
        {
            _layersContainer.transform.localPosition = _map.GeoToWorldPosition(_wmsCenter.Value, false);
            _layersContainer.transform.localPosition += new Vector3(0f, .5f, 0f);

            DeactivateWMSLayer();
        }
    }

    private void LoadGeoJsonFromFile(string path)
    {
        path = Path.Combine(Application.streamingAssetsPath, path);
        if (!File.Exists(path))
        {
            Debug.LogError("GeoJSON file not found: " + path);
            return;
        }
        LoadGeoJson(File.ReadAllText(path));
    }


    public void LoadGeoJson(string json)
    {
        try
        {
            JObject geoJson = JObject.Parse(json);
            JArray features = geoJson["features"] as JArray;
            if (features == null)
            {
                Debug.LogError("No features found in GeoJSON.");
                return;
            }

            foreach (JToken feature in features)
            {
                JToken geometry = feature["geometry"];
                if (geometry == null) continue;

                string type = geometry["type"].ToString();

                if (type == "MultiPolygon")
                {
                    JArray multiPolygons = geometry["coordinates"] as JArray;

                    if (!layerSetupComplete)
                    {
                        GetGeoJsonCenter(multiPolygons);
                    }


                    foreach (JArray polygonArray in multiPolygons)
                    {
                        CreatePolygonWithLibTess(polygonArray, feature["properties"]);
                    }
                }
            }
            _layersContainer.transform.localPosition = _map.GeoToWorldPosition(_wmsCenter.Value, true);
            _layersContainer.transform.position -= new Vector3(0f, -_mapController.mapHeightOffset, 0f);
            _layersContainer.transform.localScale /= 100;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading GeoJSON: {e.Message}");
        }
    }

    private void CreatePolygonWithLibTess(JArray rings, JToken properties)
    {
        try
        {
            GameObject polygon = new GameObject(properties?["title"]?.ToString() ?? "Polygon");
            polygon.transform.SetParent(_layersContainer.transform, false);

            _layerOffset -= LAYER_OFFSET * (++_layerCount);
            polygon.transform.position = new Vector3(0, _layerOffset, 0);
            AddOffsetToWMSLayerModel(polygon);

            MeshFilter mf = polygon.AddComponent<MeshFilter>();
            MeshRenderer mr = polygon.AddComponent<MeshRenderer>();

            if (properties?["stroke"] != null &&
                ColorUtility.TryParseHtmlString(properties["stroke"].ToString(), out Color color))
            {
                mr.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mr.material.color = color;
            }
            else
            {
                mr.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mr.material.color = Color.white;
            }

            Mesh mesh = BuildMeshWithLibTess(rings);
            mf.mesh = mesh;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error creating polygon: {e.Message}");
        }
    }

    private Mesh BuildMeshWithLibTess(JArray rings)
    {
        var tess = new Tess();

        // Compute map center to reduce floating point errors
        Vector3 mapCenter = _map.GeoToWorldPosition(_map.CenterLatitudeLongitude, true);

        foreach (JArray ring in rings)
        {
            var contour = new List<ContourVertex>();
            foreach (JArray coord in ring)
            {
                double lon = coord[0].Value<double>();
                double lat = coord[1].Value<double>();


                // Convert geo coordinates to Unity world positions via Mapbox
                Vector3 worldPos = _map.GeoToWorldPosition(new Vector2d(lat, lon), true);

                if (wmsLayerPivotPointOffset == null)
                {
                    CalcPivotPoint(worldPos);
                }

                // Offset relative to map center
                Vector3 pos = worldPos - wmsLayerPivotPointOffset.Value - mapCenter;

                pos.y = _map.QueryElevationInUnityUnitsAt(new Vector2d(lat, lon));

                contour.Add(new ContourVertex(new Vec3(pos.x, pos.z, pos.y), null));
            }

            tess.AddContour(contour.ToArray(), ContourOrientation.Original);
        }

        // Triangulate with EvenOdd winding
        tess.Tessellate(WindingRule.EvenOdd, ElementType.Polygons, 3);

        Vector3[] verts = new Vector3[tess.Vertices.Length];
        for (int i = 0; i < tess.Vertices.Length; i++)
        {

            verts[i] = new Vector3(
                tess.Vertices[i].Position.X,
                0f,
                tess.Vertices[i].Position.Y
            );
        }

        int[] indices = new int[tess.ElementCount * 3];
        for (int i = 0; i < tess.ElementCount; i++)
        {
            indices[i * 3 + 0] = tess.Elements[i * 3];
            indices[i * 3 + 1] = tess.Elements[i * 3 + 1];
            indices[i * 3 + 2] = tess.Elements[i * 3 + 2];
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts;
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }


    private float ParseFloat(float value, int decimalPlaces)
    {
        try
        {
            string parsedValueStr = value.ToString("F" + decimalPlaces);
            float.TryParse(parsedValueStr, out float parsedValue);

            return parsedValue;
        }
        catch (Exception ex)
        {
            Debug.Log($"Error parsing float - {ex.Message}");
            return -1f;
        }
    }

    private void AddOffsetToWMSLayerModel(GameObject layerObj)
    {
        try
        {
            float layerGlobalScale = _layersContainer.transform.lossyScale.x;
            layerObj.transform.position += new Vector3(layerGlobalScale * 10, 0, layerGlobalScale * 5);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error adding offset to WMS layer model: {ex.Message}");
        }
    }

    private void DeactivateWMSLayer()
    {
        try
        {
            Vector3 layerUnityPosition = _map.GeoToWorldPosition(_wmsCenter.Value, false);
            layerUnityPosition.y = _renderBounds.bounds.center.y;

            layerUnityPosition.x = ParseFloat(layerUnityPosition.x, 2);
            layerUnityPosition.z = ParseFloat(layerUnityPosition.z, 2);

            if (!_renderBounds.bounds.Contains(layerUnityPosition))
            {
                _layersContainer.SetActive(false);
                return;
            }
            _layersContainer.SetActive(true);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error deactivating WMS layer - {ex.Message}");
        }
    }

    private void RescaleAfterPivotChange()
    {
        try
        {
            _layersContainer.transform.localScale += new Vector3(.1f, .1f, .1f);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error rescaling WMS layer object - {ex.Message}");
        }
    }

    private void GetGeoJsonCenter(JArray coordinatesArray)
    {
        try
        {
            float[][] layerArray = coordinatesArray[JARRAY_ROOT][JARRAY_ROOT].ToObject<float[][]>();

            int midIndex = (int)MathF.Floor(layerArray.Length / 2);

            _wmsCenter = ParseDecimalCases(InvertXY(layerArray[midIndex]));
            layerSetupComplete = true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error getting geo json center - {ex.Message}");
        }
    }


#nullable enable
    private Vector2d? ParseDecimalCases(float[] coordinates, int decimalPlaces = 7)
    {
        try
        {
            int MULTIPLIER = (int)Math.Pow(10, decimalPlaces);

            double[] intPart = { Math.Truncate(coordinates[X]), Math.Truncate(coordinates[Y])};
            double[] decimalPart = { Math.Truncate((coordinates[X] - intPart[X]) * MULTIPLIER), Math.Truncate((coordinates[Y] - intPart[Y]) * MULTIPLIER) };

            return new Vector2d(intPart[X] + (decimalPart[X] / MULTIPLIER), intPart[Y] + decimalPart[Y] / MULTIPLIER);
        }catch(Exception ex)
        {
            Debug.LogError($"Error parsing decimal cases - {ex.Message}");
            return null; 
        }
    }
#nullable disable

    private float[] InvertXY(float[] coordinates) 
    {
        try
        {
            return new float[] {coordinates[Y], coordinates[X]};
        }
        catch (Exception ex) 
        {
            Debug.LogError($"Error inverting XY from coordinates - {ex.Message}");
            return new float[] { 0, 0 };
        }
    }

    private void CalcPivotPoint(Vector3 position)
    {
        try
        {
            wmsLayerPivotPointOffset = new Vector3(10f, 0, 5f);
        }catch(Exception ex)
        {
            wmsLayerPivotPointOffset = Vector3.zero;
            Debug.LogError($"Error calculating pivot point - {ex}");
        }
    }
}
