using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using System.IO.Compression;
using Unity.SharpZipLib.Core;
using GLTFast;
using System.Threading.Tasks;
using UnityEngine.UIElements;

public class testCSV : MonoBehaviour
{
    GameObject flightPlanModel;

    void Start()
    {
        //ZipFilesHandler.Uncompress("all.zip", "test");
        float[] testCoords = ZipFilesHandler.GetModelCenter(ZipFilesHandler.GetFileCoordinates("test"));

        loadAsync("test");
    }

    private async void loadAsync(string path)
    {
        string testUrl = Path.Combine(Application.persistentDataPath, path ,"odm_texturing/odm_textured_model_geo.glb");

        GltfImport gltf = new GltfImport();
        if (await gltf.Load(testUrl))
        {
            flightPlanModel = new GameObject("GLBModel");
            await gltf.InstantiateMainSceneAsync(flightPlanModel.transform);
        }
        else
        {
            Debug.LogError("Failed to load GLB model at: " + testUrl);
        }
    }
}
