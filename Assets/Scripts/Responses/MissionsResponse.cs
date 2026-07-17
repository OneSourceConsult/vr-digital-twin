using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class MissionsResponse
{
    public List<Mission> missions;
}

[System.Serializable]
public class MissionResponse
{
    public Mission mission;
}

[System.Serializable]
public class FlightPlansResponse
{
    [JsonProperty("flight_plans")] public List<FlightPlans> flight_plans;

    override
    public string ToString()
    {
        string final_string = "";
        foreach (FlightPlans flight_plan in flight_plans)
        {
            final_string += flight_plan.ToString();
        }
        return final_string;
    }
}

#nullable enable
[System.Serializable]
public class FlightPlans
{
    [JsonProperty("id")] public int id;
    [JsonProperty("mission_id")] public int mission_id;
    [JsonProperty("name")] public string? name;
    [JsonProperty("timestamp")] public string? timestamp;
    [JsonProperty("bounding_box")] public string? bounding_box;
    public BoundingBox? boundingBox;
    [JsonProperty("flight_plan")] public string? flight_plan;
    public FlightPlan? flightPlan;
    [JsonProperty("wms_layers")] public string? wms_layers;
    public List<WMS_Layer?>? wmsLayers;

    override
    public string ToString()
    {
        string final_string = "Flight Plans: \n" +
            $"id: {id}\n" +
            $"mission_id: {mission_id}\n" +
            $"name: {name}\n" +
            $"bounding_box: {boundingBox}\n" +
            $"flightplan: {flightPlan}\n";
        if (wmsLayers != null)
        {
            foreach (WMS_Layer layer in wmsLayers)
            {
                if (layer != null)
                {
                    final_string += layer.ToString();
                }
                else
                {
                    final_string += "layer is null";
                }
            }
        }
        else
        {
            final_string += "wms layers empty";
        }
        return final_string;
    }

}
#nullable disable

[System.Serializable]
public class BoundingBox
{
    [JsonProperty("type")] public string type;
}

[System.Serializable]
public class FlightPlan
{
    [JsonProperty("mission_type")] public string mission_type;
    [JsonProperty("name")] public string name;

    override
    public string ToString()
    {
        return "FlighPlan:\n" +
            $"mission_type: {mission_type}\n" +
            $"name: {name}\n";
    }
}


[System.Serializable]
public class WMS_Layers
{
    public List<WMS_Layer> wms_layer;

    override
    public string ToString()
    {
        string final_string = "";
        foreach (WMS_Layer layer in wms_layer)
        {
            final_string += layer.ToString();
        }
        return final_string;
    }
}

[System.Serializable]
public class Georeference
{
    [JsonProperty("latitude")] public double latitude;
    [JsonProperty("longitude")] public double longitude;
    [JsonProperty("height")] public double height;
    [JsonProperty("native_scale")] public float native_scale;
}

[System.Serializable]
public class WMS_Layer
{
    [JsonProperty("layer")]
    public string layer;

    [JsonProperty("link")]
    public string link;

    [JsonProperty("link_3d")]
    public string link_3d;

    [JsonProperty("timestamp")]
    public string timestamp;

    [JsonProperty("watermask_layer")]
    public string watermask_layer;

    [JsonProperty("name")]
    public string name;

    [JsonProperty("link_2d")]
    public string link_2d;

    [JsonProperty("layer_2d")]
    public string layer_2d;

    [JsonProperty("webodm")]
    public string webodm;

    [JsonProperty("georeference")]
    public Georeference georeference;

    [JsonIgnore] public string localImagePath;
    [JsonIgnore] public string local3DPath;

    public override string ToString()
    {
        return "WMS_Layer:\n" +
               $"layer: {layer}\n" +
               $"link: {link}\n" +
               $"link_3d: {link_3d}\n" +
               $"timestamp: {timestamp}\n" +
               $"watermask_layer: {watermask_layer}\n" +
               $"name: {name}\n" +
               $"link_2d: {link_2d}\n" +
               $"layer_2d: {layer_2d}\n" +
               $"webodm: {webodm}\n";
    }
}

public static class LayerCacheService
{
    private static string BaseFolder =>
        Path.Combine(Application.persistentDataPath, "layers");

    // =========================
    // PATHS
    // =========================
    public static string GetImagePath(WMS_Layer layer)
    {
        Directory.CreateDirectory(BaseFolder);
        return Path.Combine(BaseFolder, $"{layer.layer}.png");
    }

    public static string Get3DPath(WMS_Layer layer)
    {
        Directory.CreateDirectory(BaseFolder);
        return Path.Combine(BaseFolder, $"{layer.layer}.glb");
    }

    // =========================
    // RESOLVE (ONLINE / OFFLINE)
    // =========================
    public static string ResolveImagePath(WMS_Layer layer)
    {
        string path = GetImagePath(layer);

        if (File.Exists(path))
        {
            layer.localImagePath = path;
            return path;
        }

        string resourcePath = $"Layers/{layer.layer}";
        if (Resources.Load(resourcePath) != null)
            return resourcePath;

        return layer.link; // fallback remoto
    }

    public static string Resolve3DPath(WMS_Layer layer)
    {
        string path = Get3DPath(layer);

        if (File.Exists(path))
        {
            layer.local3DPath = path;
            return path;
        }

        string resourcePath = $"Models/{layer.layer}";
        if (Resources.Load(resourcePath) != null)
            return resourcePath;

        return layer.link_3d;
    }

    // =========================
    // DOWNLOAD IMAGE
    // =========================
    public static IEnumerator DownloadImage(WMS_Layer layer)
    {
        if (string.IsNullOrEmpty(layer.link))
            yield break;

        string path = GetImagePath(layer);

        using var req = UnityWebRequestTexture.GetTexture(layer.link);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            byte[] data = req.downloadHandler.data;
            File.WriteAllBytes(path, data);
            layer.localImagePath = path;
            Debug.Log($"Image cached: {path}");
        }
        else
        {
            Debug.LogError($"Image download failed: {req.error}");
        }
    }

    // =========================
    // DOWNLOAD 3D
    // =========================
    public static IEnumerator Download3D(WMS_Layer layer)
    {
        if (string.IsNullOrEmpty(layer.link_3d))
            yield break;

        string path = Get3DPath(layer);

        using var req = UnityWebRequest.Get(layer.link_3d);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            File.WriteAllBytes(path, req.downloadHandler.data);
            layer.local3DPath = path;
            Debug.Log($"3D cached: {path}");
        }
        else
        {
            Debug.LogError($"3D download failed: {req.error}");
        }
    }

    // =========================
    // LOAD IMAGE GENERIC
    // =========================
    public static IEnumerator LoadImage(WMS_Layer layer, Action<Texture2D> callback)
    {
        string path = ResolveImagePath(layer);

        if (path.StartsWith("http"))
        {
            using var req = UnityWebRequestTexture.GetTexture(path);
            yield return req.SendWebRequest();
            callback(DownloadHandlerTexture.GetContent(req));
        }
        else if (path.Contains(Application.persistentDataPath))
        {
            byte[] data = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(data);
            callback(tex);
        }
        else
        {
            Texture2D tex = Resources.Load<Texture2D>(path);
            callback(tex);
        }
    }
}


//[System.Serializable]
//public class FlightPlansResponse
//{
//    public List<FlightPlans> flight_plans;
//}

//[System.Serializable]
//public class FlightPlans
//{
//    public int id;
//    public int mission_id;
//    public string name;
//    public string timestamp;
//    public string bounding_box;
//    public BoundingBox boundingBox;
//    public string flight_plan;
//    public FlightPlan flightPlan;
//    public string wms_layers;
//    public List<WMS_Layer?> wmsLayers;
//}

//[System.Serializable]
//public class BoundingBox
//{
//    public string type;
//    public List<string> properties;
//}

//[System.Serializable]
//public class FlightPlan
//{
//    public string mission_type;
//    public string name;
//}


//[System.Serializable]
//public class WMS_Layers
//{
//    public List<WMS_Layer> wms_layer;
//}

//[System.Serializable]
//public class WMS_Layer
//{
//    [JsonProperty("link")]
//    public string link;

//    [JsonProperty("3d_link")]
//    public string link_3d;
//}