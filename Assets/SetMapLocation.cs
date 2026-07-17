using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System;
using System.Threading.Tasks;
using System.Threading;
using Mapbox.Unity.Map;
using Mapbox.Utils;

public class SetMapLocation : MonoBehaviour
{
    public TMP_InputField latitude;
    public TMP_InputField longitude;
    [SerializeField]
    private AbstractMap _map;
    [SerializeField]
    private GameObject _mapGameObject;
    [SerializeField]
    private MapController _mapController;

    public void SetLocation()
    {
        float parsedLat, parsedLng;
        bool success = true;

        success = float.TryParse(latitude.text, out parsedLat);
        if (!success)
            return;

        success = float.TryParse(longitude.text, out parsedLng);
        if (!success)
            return;

        foreach (Transform child in _mapController.transform)
        {
            GetComponent<Renderer>().enabled = false;
        }

        _mapController.ChangeMapCoords((double)parsedLat, (double)parsedLng);
        _map.SetCenterLatitudeLongitude(new Vector2d(parsedLat, parsedLng));
        _map.UpdateMap();
    }
}