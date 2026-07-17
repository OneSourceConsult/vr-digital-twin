using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using Formatting = Newtonsoft.Json.Formatting;

[CreateAssetMenu(fileName = "ImagesScriptableObject", menuName = "ScriptableObjects/Images")]
public class ImagesScriptableObject : ScriptableObject
{
    public WMS_Layer Layer { get; private set; }
    public List<WMS_Layer> Layers { get; private set; } = new();

    [NonSerialized] public UnityEvent<WMS_Layer> layerUpdatedEvent;
    [NonSerialized] public UnityEvent<List<WMS_Layer>> layersLoadedEvent;

    private void OnEnable()
    {
        layerUpdatedEvent ??= new();
        layersLoadedEvent ??= new();
    }

    private void OnDisable()
    {
        layerUpdatedEvent = null;
        layersLoadedEvent = null;
    }

    public void Show3DImage(WMS_Layer layer)
    {
        Layer = layer;
        layerUpdatedEvent.Invoke(layer);
    }

    public void SetLayersFromFlightPlans(List<FlightPlans> flightPlans)
    {
        Layers.Clear();
        foreach (var fp in flightPlans)
        {
            if (string.IsNullOrEmpty(fp.wms_layers))
                continue;
            try
            {
                List<WMS_Layer> parsed = JsonConvert.DeserializeObject<List<WMS_Layer>>(fp.wms_layers);
                if (parsed != null)
                    Layers.AddRange(parsed);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error parsing wms_layers: {e}");
            }
        }
        layersLoadedEvent?.Invoke(Layers);
        Debug.Log($"FlightPlans received: {flightPlans.Count}");
    }

    public IEnumerator CacheAllLayers()
    {
        foreach (var layer in Layers)
        {
            yield return LayerCacheService.DownloadImage(layer);
            yield return LayerCacheService.Download3D(layer);
        }

        SaveLayersToJson();
    }

    public void SaveLayersToJson()
    {
        string path = GetFilePath();
        string json = JsonConvert.SerializeObject(Layers, Formatting.Indented);
        Debug.Log($"Layers count before save: {Layers.Count}");
        File.WriteAllText(path, json);
        Debug.Log($"Saved {Layers.Count} layers to {path}");
    }

    public void LoadLayersFromJson()
    {
        string path = GetFilePath();
        if (!File.Exists(path)) return;

        string json = File.ReadAllText(path);
        Layers = JsonConvert.DeserializeObject<List<WMS_Layer>>(json) ?? new();

        layersLoadedEvent?.Invoke(Layers);
    }

    private string GetFilePath()
    {
        return Path.Combine(Application.persistentDataPath, "layers.json");
    }
}
