using Meta.WitAi;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class GeoServerManager : MonoBehaviour
{
    private const string GEOSERVER_URL = "https://geoserver.mobitrust.org/geoserver/IMFire/wms/reflect";
    private const string GEO_JSON = "application/json";

    private const string USERNAME = "admin";
    private const string PASSWORD = "QA09pok";

    // Start is called before the first frame update
    void Start()
    {
        SendRequest("IMFire:imfire_04545eb4-2c9c-43b3-bbdc-de027d8df4fe_20250521134652");
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void SendRequest(string layerName) 
    {
        StartCoroutine(GetWMSLayer(layerName));
    }

    IEnumerator GetWMSLayer(string layerName)
    {
        //string url = $"https://geoserver.mobitrust.org/geoserver/wms?service=WMS&version=2.0.1&request=GetMap&layers=IMFire:imfire_fb716527-03f4-4c4f-8642-619d6f008aff_20250702113220&bbox=-8.296138821323655,40.46665455936224,-8.244477673310735,40.49778450335345&width=512&height=512&srs=EPSG:4326&format=application/json";
        //string url = $"https://geoserver.mobitrust.org/geoserver/wfs?service=WFS&version=2.0.0&request=GetFeature&layers=IMFire:imfire_fb716527-03f4-4c4f-8642-619d6f008aff_20250702113220&outputFormat=application/json&srsName=EPSG:4326&bbox=-8.296138821323655,40.46665455936224,-8.244477673310735,40.49778450335345,EPSG:4326";
        string url = $"https://geoserver.mobitrust.org/geoserver/wps?service=WPS&request=GetCapabilities";

        string auth = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{USERNAME}:{PASSWORD}"));

        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        request.SetRequestHeader("Authorization", $"Basic {auth}");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"Error: {request.error}");
            Debug.LogError($"Response code: {request.responseCode}");
            Debug.LogError($"Result: {request.result}");
            Debug.LogError($"Raw response: {request.downloadHandler.text}");
        }
        else
        {
            Debug.Log($"DEBUG -> Result: {request}");
            Texture2D layer = DownloadHandlerTexture.GetContent(request);
            Material material = new Material(Shader.Find("Standard"))
            {
                mainTexture = layer,
                color = Color.white
            };

            Debug.Log($"Layer -> {layer.width}, {layer.height}");

            byte[] imageData = layer.EncodeToPNG();
            string path = Application.persistentDataPath + "/DownloadedImage.png";
            System.IO.File.WriteAllBytes(path, imageData);
            Debug.Log("Saved image to: " + path);
        }
    }
}
