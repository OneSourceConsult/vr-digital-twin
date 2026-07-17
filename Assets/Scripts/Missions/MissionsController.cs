using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;

public class MissionsController : MonoBehaviour
{
    [SerializeField] private UsersScriptableObject _usersStore;
    [SerializeField] private MissionsScriptableObject _missionsStore;

    private SessionManager _sessionManager;

    private static readonly Queue<Action> _executionQueue = new Queue<Action>();

    void Start()
    {
        if (!TryGetComponent(out _sessionManager))
        {
            Debug.LogError($"{MethodBase.GetCurrentMethod().Name} - Error getting component SessionManager");
            Application.Quit();
        }
    }

    private void Update()
    {
        lock (_executionQueue)
        {
            while (_executionQueue.Count > 0) { _executionQueue.Dequeue().Invoke(); }
        }
    }

    private void OnEnable()
    {
        _missionsStore.updateMissionFlightPlansEvent.AddListener(HandleUpdateFlightPlans);
    }

    private void OnDisable()
    {
        _missionsStore.updateMissionFlightPlansEvent.RemoveListener(HandleUpdateFlightPlans);
    }

    private void HandleUpdateFlightPlans(int missionId)
    {
        lock (_executionQueue)
        {
            _executionQueue.Enqueue(() =>
            {
                try
                {
                    StartCoroutine(FetchMissionFlightPlans(missionId, (flightPlans) =>
                    {
                        if (!_missionsStore.Missions.TryGetValue(missionId, out Mission mission))
                        {
                            Debug.LogError("Could not get Mission from store");
                            return;
                        }
                        mission.flightPlans = flightPlans;
                        _missionsStore.UpdateMission(missionId, mission);
                    }));
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            });
        }
    }

    public IEnumerator FetchMissions(Action<List<Mission>> callback)
    {
        List<Mission> missions = new();
        UnityWebRequest request = null;
        try
        {
            request = UnityWebRequest.Get(_sessionManager.GetApiUrl() + "/missions");
            request.SetRequestHeader("Authorization", $"Bearer {_usersStore.AuthenticatedUser.token}");
            request.SetRequestHeader("Accept", "application/json");
            request.certificateHandler = new BypassCertificate();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            request = null;
        }
        if (request != null)
        {
            using (request)
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError(request.error);
                }
                else
                {
                    Debug.Log(request.result);
                    missions = JsonUtility.FromJson<MissionsResponse>(request.downloadHandler.text).missions;
                    foreach (var mission in missions)
                    {
                        StartCoroutine(FetchMissionFlightPlans(mission.id, (flightPlans) =>
                        {
                            mission.flightPlans = flightPlans;
                        }));
                    }
                }
                request.Dispose();
            }
        }
        callback(missions);
    }

#nullable enable
    public IEnumerator FetchMissionFlightPlans(int missionId, Action<Dictionary<int, FlightPlans>?> callback)
    {
        Dictionary<int, FlightPlans> fPlans = new();
        UnityWebRequest? request;
        try
        {
            Debug.Log($"FETCH FLIGHT PLANS: {_sessionManager.GetApiUrl()}/missions/{missionId}/flightplans");
            request = UnityWebRequest.Get(_sessionManager.GetApiUrl() + $"/missions/{missionId}/flightplans");
            request.SetRequestHeader("Authorization", $"Bearer {_usersStore.AuthenticatedUser.token}");
            request.SetRequestHeader("Accept", "application/json");
            request.certificateHandler = new BypassCertificate();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            request = null;
        }
        if (request != null)
        {
            using (request)
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError(request.error);
                }
                else
                {
                    List<FlightPlans> flightPlans = new();
                    try
                    {
                        flightPlans = JsonConvert.DeserializeObject<FlightPlansResponse>(request.downloadHandler.text)!.flight_plans;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        callback(fPlans);
                    }
                    foreach (var plan in flightPlans)
                    {
                        if (plan.flight_plan != null || plan.flight_plan == "")
                        {
                            plan.flightPlan = JsonConvert.DeserializeObject<FlightPlan>(plan.flight_plan);
                        }
                        if (plan.bounding_box != null || plan.bounding_box == "")
                        {
                            plan.boundingBox = JsonConvert.DeserializeObject<BoundingBox>(plan.bounding_box);
                        }
                        if (plan.wms_layers != null && plan.wms_layers != "")
                        {
                            try
                            {
                                JArray parsed = JArray.Parse(plan.wms_layers);

                                if (parsed.Count > 0 && parsed[0]["layers"] != null)
                                {
                                    plan.wmsLayers = new List<WMS_Layer?>();
                                    foreach (JToken container in parsed)
                                    {
                                        string? timestamp = container["timestamp"]?.ToString();
                                        JArray? layers = container["layers"] as JArray;
                                        if (layers == null) continue;
                                        foreach (JToken layerToken in layers)
                                        {
                                            WMS_Layer layer = new WMS_Layer
                                            {
                                                name = layerToken["name"]?.ToString(),
                                                link_2d = layerToken["link_2d"]?.ToString(),
                                                layer_2d = layerToken["layer_2d"]?.ToString(),
                                                link_3d = layerToken["link_3d"]?.ToString(),
                                                webodm = layerToken["webodm"]?.ToString(),
                                                timestamp = timestamp,
                                                georeference = layerToken["georeference"]?.ToObject<Georeference>()
                                            };
                                            plan.wmsLayers.Add(layer);
                                        }
                                    }
                                    Debug.Log($"[WMS] Formato V2: {plan.wmsLayers.Count} layers");
                                }
                                else
                                {
                                    plan.wmsLayers = JsonConvert.DeserializeObject<List<WMS_Layer?>>(plan.wms_layers);
                                    Debug.Log($"[WMS] Formato V1: {plan.wmsLayers?.Count} layers");
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.LogError($"[WMS] Erro ao fazer parse de wms_layers: {ex.Message}");
                                plan.wmsLayers = null;
                            }
                        }
                        fPlans.Add(plan.id, plan);
                    }
                    callback(fPlans);
                }
            }
        }
    }
#nullable disable

    public IEnumerator FetchMission(int id)
    {
        UnityWebRequest request = null;
        try
        {
            request = UnityWebRequest.Get($"{_sessionManager.GetApiUrl()}/mission/{id}");
            request.SetRequestHeader("Authorization", $"Bearer {_usersStore.AuthenticatedUser.token}");
            request.SetRequestHeader("Accept", "application/json");
            request.certificateHandler = new BypassCertificate();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            request = null;
        }
        if (request != null)
        {
            using (request)
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError(request.error);
                }
                else
                {
                    Debug.Log(request.result);
                    _missionsStore.ShowMission(JsonUtility.FromJson<MissionResponse>(request.downloadHandler.text).mission);
                    Debug.Log($"DEBUG mission -> The other show mission parameter {JsonUtility.FromJson<MissionResponse>(request.downloadHandler.text).mission}");
                }
                request.Dispose();
            }
        }
    }
}