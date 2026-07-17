using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoreManager : MonoBehaviour
{
    [SerializeField]
    private UsersScriptableObject _usersStore;
    [SerializeField]
    private MissionsScriptableObject _missionsStore;
    [SerializeField]
    private StreamsScriptableObject _streamsStore;
    [SerializeField]
    private ImagesScriptableObject _imagesStore;

    private void Awake()
    {
        // Check if the device has no internet connection
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            // No internet available - load data from local JSON cache as fallback
            Debug.Log("[StoreManager] No internet connection - loading data from local cache...");
            _usersStore.LoadUsersFromJson();
            _missionsStore.LoadMissionsFromJson();
            _streamsStore.LoadStreamsFromJson();
            _imagesStore.LoadLayersFromJson();
        }
        else
        {
            // Internet is available - skip local load and fetch from API instead
            Debug.Log("[StoreManager] Internet connection available - skipping local cache.");
        }

        //_usersStore.LoadUsersFromJson();
        //_missionsStore.LoadMissionsFromJson();
        //_streamsStore.LoadStreamsFromJson();
        //_imagesStore.LoadLayersFromJson();
    }

    // Called when the application is paused (e.g. user switches to another app)
    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            // Save all store data to local JSON when the app is paused
            _usersStore.SaveUsersToJson();
            _missionsStore.SaveMissionsToJson();
            _streamsStore.SaveStreamsToJson();
            _imagesStore.SaveLayersToJson();
        }
    }

    // Called when the application is about to quit
    void OnApplicationQuit()
    {
        // Save all store data to local JSON before the app closes
        _usersStore.SaveUsersToJson();
        _missionsStore.SaveMissionsToJson();
        _streamsStore.SaveStreamsToJson();
        _imagesStore.SaveLayersToJson();
    }
}