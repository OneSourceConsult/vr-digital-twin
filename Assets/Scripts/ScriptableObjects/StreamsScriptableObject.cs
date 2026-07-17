using System;
using Oculus.Interaction;
using Oculus.Platform.Models;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using System.IO;
using Newtonsoft.Json;


[CreateAssetMenu(fileName = "StreamsScriptableObject", menuName = "ScriptableObjects/Streams")]
public class StreamsScriptableObject : ScriptableObject
{
    public Dictionary<int, User> Streams { get; private set; } = new();
    private MQTTClient _mqttClient;

    private ulong activeStreamId = 0;

    public ulong ActiveStreamId 
    { 
        get
        {
            return activeStreamId;
        }
        private set
        {
            activeStreamId = value;
        }
    }

    private User activeUser = null;

    public User ActiveUser
    {
        get
        {
            return activeUser;
        }
        private set
        {
            activeUser = value;
        }
    }

    [System.NonSerialized]
    public UnityEvent<Dictionary<int, User>> streamsFetchedEvent;
    [System.NonSerialized]
    public UnityEvent<User, ulong> watchStreamEvent;
    [System.NonSerialized]
    public UnityEvent<ulong> activeStreamUpdatedEvent;
    [System.NonSerialized]
    public UnityEvent<int> streamRemovedEvent;
    [System.NonSerialized]
    public UnityEvent<int> streamStarted;

    private void OnEnable()
    {
        streamsFetchedEvent ??= new();
        watchStreamEvent ??= new();
        activeStreamUpdatedEvent ??= new();
        streamRemovedEvent ??= new();
        streamStarted ??= new();

        _mqttClient = FindObjectOfType<MQTTClient>();
        if (_mqttClient != null) {
        }
    }

    private void OnDisable()
    {
        streamsFetchedEvent = null;
        watchStreamEvent = null;
        activeStreamUpdatedEvent = null;
        streamRemovedEvent = null;
        streamStarted = null;
    }

    public void FetchedStreams(Dictionary<int, User> streams)
    {
        Streams = streams;
        streamsFetchedEvent.Invoke(streams);
    }

    public void AddStream(User user, ulong streamId)
    {
        if (streamId == 0 || user == null) 
        {
            return;
        }
        watchStreamEvent.Invoke(user, streamId);
    }

    public void StartStream(User user, ulong streamId)
    {
        if (user == null || streamId == 0) { return; }

        ActiveUser = user;
        ActiveStreamId = streamId;
        _mqttClient.PublishStartStreamMessage(user.streams[0].device_id, user.streams[0].driver_device_id);
    }

    public void SetActiveStream()
    {
        try
        {
            if (ActiveUser == null || ActiveStreamId == 0) {
                Debug.Log($"Error setting stream activeUser = {ActiveUser.name} and ActiveStreamId = {ActiveStreamId}");    
                return; 
            }
            Debug.Log($"Trying to set stream");
            activeStreamUpdatedEvent.Invoke(ActiveStreamId);
            Debug.Log($"Stream setted to {ActiveStreamId}");
        }
        catch(Exception e)
        {
            Debug.LogError($"Error setting stream {ActiveStreamId} - {e.Message} - {e.StackTrace}");
        }
    }

    //public void RemoveStream(int streamId)
    //{
    //    Streams.Remove(streamId);
    //    streamRemovedEvent.Invoke(streamId);
    //}

    public void SaveStreamsToJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            string json = JsonConvert.SerializeObject(Streams, Formatting.Indented);
            File.WriteAllText(path, json);

            Debug.Log($"Streams saved to {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving streams: {e}");
        }
    }

    public void LoadStreamsFromJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            if (!File.Exists(path))
            {
                Debug.Log("No streams file found.");
                return;
            }

            string json = File.ReadAllText(path);
            Streams = JsonConvert.DeserializeObject<Dictionary<int, User>>(json) ?? new();

            streamsFetchedEvent.Invoke(Streams);

            Debug.Log("Streams loaded from JSON");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading streams: {e}");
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

        return Path.Combine(basePath, "streams.json");
    }

}
