using UnityEngine;
using System.IO;
using Unity.SharpZipLib.Utils;
using Newtonsoft.Json.Linq;

public static class ZipFilesHandler
{
    private const string COORDINATES_FILE_PATH = "odm_georeferencing/odm_georeferenced_model.info.json";
    private const string MODEL_FILE_PATH = "odm_texturing/odm_textured_model_geo";
    private const string STATS = "stats";
    private const string BBOX = "bbox";
    private const string EPSG = "EPSG:4326";
    private const string MAX_X = "maxx";
    private const string MIN_X = "minx";
    private const string MAX_Y = "maxy";
    private const string MIN_Y = "miny";

    public static void Uncompress(string path, string extractPath)
    {
        ZipUtility.UncompressFromZip(Path.Combine(Application.persistentDataPath, path), null, Path.Combine(Application.persistentDataPath, extractPath));
        Debug.Log($"Uncompressed file: {Application.persistentDataPath + path} to: {Application.persistentDataPath + extractPath}");
    }

    public static JObject GetFileCoordinates(string path)
    {
        string persistentPath = Path.Combine(Application.persistentDataPath, path, COORDINATES_FILE_PATH);
        string coordinatesFileContent = File.ReadAllText(persistentPath);
        JObject coordinatesJson = JObject.Parse(coordinatesFileContent);
        return (JObject)coordinatesJson[STATS][BBOX][EPSG][BBOX];
    }

    public static float[] GetModelCenter(JObject bboxJson)
    {
        float maxX = bboxJson[MAX_X].ToObject<float>();
        float minX = bboxJson[MIN_X].ToObject<float>();
        float maxY = bboxJson[MAX_Y].ToObject<float>();
        float minY = bboxJson[MIN_Y].ToObject<float>();

        float midX = (maxX - minX) / 2;
        float midY = (maxY - minY) / 2;

        return new float[] { (maxX - minX) / 2, (maxY - minY) / 2 };
    }
}
