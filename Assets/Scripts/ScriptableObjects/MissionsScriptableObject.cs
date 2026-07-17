using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEngine;
using UnityEngine.Events;
using Formatting = Newtonsoft.Json.Formatting;

[CreateAssetMenu(fileName = "MissionsScriptableObject", menuName = "ScriptableObjects/Missions")]
public class MissionsScriptableObject : ScriptableObject
{
    public FlightPlans FlightPlan { get; private set; } = null;
    public Mission Mission { get; private set; } = null;
    public Dictionary<int, Mission> Missions { get; private set; } = new();

    [System.NonSerialized]
    public UnityEvent<Mission> missionChangeEvent;
    [System.NonSerialized]
    public UnityEvent<FlightPlans> flightPlanUpdateEvent;

    /*
     * Called when mission model is loaded and inserted in the 'Model' gameObject
     */
    [System.NonSerialized]
    public UnityEvent missionFlightPlanLoaded;

    [System.NonSerialized]
    public UnityEvent<Dictionary<int, Mission>> missionsFetchEvent;
    [System.NonSerialized]
    public UnityEvent<int> updateMissionFlightPlansEvent;

    /*
     *  Called when a mission is selected
     */
    [System.NonSerialized]
    public UnityEvent<string, string> setupMissionModel;
    /*
     *  Called when the mission model is already loaded  
     */
    [System.NonSerialized]
    public UnityEvent missionModelReady;
    /*
     * Called when a WMS layer is selected
     */
    [System.NonSerialized]
    public UnityEvent<string> setupWMSLayer;

    private void OnEnable()
    {
        flightPlanUpdateEvent ??= new();
        missionChangeEvent ??= new UnityEvent<Mission>();
        missionsFetchEvent ??= new UnityEvent<Dictionary<int, Mission>>();
        
        updateMissionFlightPlansEvent ??= new();
        missionFlightPlanLoaded ??= new();
        
        setupMissionModel ??= new UnityEvent<string, string>();
        missionModelReady ??= new UnityEvent();

        setupWMSLayer ??= new UnityEvent<string>();
    }

    private void OnDisable()
    {
        flightPlanUpdateEvent = null;
        missionChangeEvent = null;
        missionsFetchEvent = null;
        updateMissionFlightPlansEvent = null;
        missionFlightPlanLoaded = null;
        missionModelReady = null;
        setupWMSLayer = null;
    }
    
    public void ShowFlightPlan(FlightPlans flightPlan)
    {
        FlightPlan = flightPlan;
        flightPlanUpdateEvent.Invoke(flightPlan);
    }

    public void ShowMission(Mission mission)
    {
        Mission = mission;
        flightPlanUpdateEvent.Invoke(null);
        missionChangeEvent.Invoke(mission);
    }

    public void FetchedMissions(Dictionary<int, Mission> missions)
    {
        Missions = missions;
        missionsFetchEvent.Invoke(missions);
    }

    internal void AddImageModel(int mission_id, string link_3d)
    {
        if (!Missions.TryGetValue(mission_id, out Mission mission))
        {
            // TO-DO
        }
    }

    internal void UpdateFlightPlans(int missionId)
    {
        updateMissionFlightPlansEvent.Invoke(missionId);
    }

    internal void MissionFlightPlanLoaded()
    {
        missionFlightPlanLoaded.Invoke();
    }

    internal void UpdateMission(int id, Mission mission)
    {
        Missions[id] = mission;
        MissionsUpdated();
    }

    internal void MissionsUpdated()
    {
        missionsFetchEvent?.Invoke(Missions);
    }

    internal void SetupMissionModel(string modelFileName, string georeferencingFileName)
    {
        setupMissionModel.Invoke(modelFileName, georeferencingFileName);
    }

    internal void MissionModelReady()
    {
        missionModelReady.Invoke();
    }

    public void SaveMissionsToJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            string json = JsonConvert.SerializeObject(Missions, Formatting.Indented);
            File.WriteAllText(path, json);

            Debug.Log($"Missions saved to {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving missions: {e}");
        }
    }

    public void LoadMissionsFromJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            if (!File.Exists(path))
            {
                Debug.Log("No missions file found.");
                return;
            }

            string json = File.ReadAllText(path);
            Missions = JsonConvert.DeserializeObject<Dictionary<int, Mission>>(json) ?? new();

            missionsFetchEvent.Invoke(Missions);

            Debug.Log("Missions loaded from JSON");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading missions: {e}");
        }
    }

    private string GetFilePath()
    {
        string basePath = Application.persistentDataPath;

        if (string.IsNullOrEmpty(basePath))
        {
            Debug.LogError("persistentDataPath is empty!");
            return null;
        }

        return Path.Combine(basePath, "missions.json");
    }

}
