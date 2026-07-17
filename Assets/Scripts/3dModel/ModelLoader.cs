using GLTFast;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class ModelLoader : MonoBehaviour
{
    public const string MODEL_TAG = "FlightPlanModel";

    public void Load3dModel(WMS_Layer layer)
    {
        string url = null;
        if (layer != null && layer.link_3d != null && layer.link_3d != "")
        {
            url = layer.link_3d;
        }

        if (url == null)
        {
            return;
        }

        if (url.Contains("?"))
        {
            url = url.Split("?")[0];
        }
        // url = "https://cloud.onesource.pt/s/WkPGXRaybmGt5g2/download/Rua-Porto-do-Meio-23-01-2024-textured_model.glb";
        url = "https://dev-minio.mobitrust.org/drone/3d_models/webodm_20250116164531_3d.glb?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Credential=OE3Z8ET3YD0UC5KLTV4I%2F20250602%2Fus-east-1%2Fs3%2Faws4_request&X-Amz-Date=20250602T084010Z&X-Amz-Expires=604800&X-Amz-Security-Token=eyJhbGciOiJIUzUxMiIsInR5cCI6IkpXVCJ9.eyJhY2Nlc3NLZXkiOiJPRTNaOEVUM1lEMFVDNUtMVFY0SSIsImV4cCI6MTc0ODg5NjgwMiwicGFyZW50IjoibW9iaXRydXN0In0.TJ5MXDKmw4PxaX8sgxuGvyAwqEPM_kcjZuV8nBHXdvf2r6kkGju2U2bVoQdtFbgyHu2CfBd3Q1NZKa2ABkkMcA&X-Amz-SignedHeaders=host&versionId=null&X-Amz-Signature=80ec145ef056fce1e42e9a9e897b0de40917c7a22825812df97f4a4fdb79aec6";
        StartCoroutine(LoadFileFromURL(url, async (model) =>
        {
            if (model == null)
            {
                Debug.LogError($"Model not loaded");
                return;
            }
            GLTFast.GltfImport gltf = new();


            if (await gltf.LoadGltfBinary(model, new Uri(url)))
            {

                if (await gltf.InstantiateMainSceneAsync(transform))
                {

                    Transform newModel = transform.GetChild(transform.childCount - 1);
                    newModel.tag = MODEL_TAG;
                    AdjustModelV2();

                }
                else
                {
                    Debug.LogError($"Model not instantiated");
                }
            }
        }));
    }
#nullable enable

    IEnumerator LoadFileFromURL(string url, Action<byte[]?> callback)
    {
        Debug.Log($"LOAD MODEL FROM URL: {url}");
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
#nullable disable

    public void AdjustModelV2()
    {
        return; 
    }
}
