using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Newtonsoft.Json;
using System.IO;

[CreateAssetMenu(fileName = "UsersScriptableObject", menuName = "ScriptableObjects/Users")]
public class UsersScriptableObject : ScriptableObject
{
    public List<string> Drivers { get; private set; } = new()
    {
        "Gas",
        "Bitalino",
        "Hexoskin",
        "Micro",
        "Geo"
    };

    public User AuthenticatedUser { get; set; } = null;
    public User User { get; private set; } = null;
    public Dictionary<int, User> Users { get; private set; } = new();

    [NonSerialized] public UnityEvent<User> showUserEvent;
    [NonSerialized] public UnityEvent<Dictionary<int, User>> usersFetchedEvent;
    [NonSerialized] public UnityEvent<User> usersUpdateEvent;
    [NonSerialized] public UnityEvent usersGeoUpdateEvent;

    private void OnEnable()
    {
        showUserEvent ??= new UnityEvent<User>();
        usersFetchedEvent ??= new UnityEvent<Dictionary<int, User>>();
        usersUpdateEvent ??= new UnityEvent<User>();
        usersGeoUpdateEvent ??= new UnityEvent();
    }


#nullable enable
    public User? GetUser(int id)
    {
        return Users.GetValueOrDefault(id);
    }
#nullable disable

    public void ShowUser(User user)
    {
        if (user == User)
            user = null;

        User = user;
        showUserEvent.Invoke(user);
    }

    public void FetchedUsers(Dictionary<int, User> users)
    {
        Users = users;
        usersFetchedEvent.Invoke(users);
        usersGeoUpdateEvent.Invoke();
    }

    public void UpdateUserSensor(User user)
    {
        if (!Users.ContainsKey(user.id)) return;

        Users[user.id] = user;
        usersUpdateEvent.Invoke(user);
    }

    public void UpdateUserGeoLocation(User user)
    {
        if (!Users.ContainsKey(user.id)) return;

        Users[user.id] = user;
        usersGeoUpdateEvent.Invoke();
    }

    public void SetUserGeoLocationOverride(int userId, double lat, double lon, double alt = 0)
    {
        if (!Users.ContainsKey(userId))
        {
            Debug.LogError($"User {userId} not found");
            return;
        }

        User user = Users[userId];
        user.data_configs ??= new();
        user.data_configs.portal ??= new();
        user.data_configs.portal.geo ??= new Geo();

        user.data_configs.portal.geo.lat = lat;
        user.data_configs.portal.geo.lon = lon;
        user.data_configs.portal.geo.alt = alt;

        UpdateUserGeoLocation(user);
    }

    public void SaveUsersToJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            string json = JsonConvert.SerializeObject(Users, Formatting.Indented);
            File.WriteAllText(path, json);

            Debug.Log($"Users saved to {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving users: {e}");
        }
    }

    public void LoadUsersFromJson()
    {
        try
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path)) return;

            if (!File.Exists(path))
            {
                Debug.Log("No users file found.");
                return;
            }

            string json = File.ReadAllText(path);
            Users = JsonConvert.DeserializeObject<Dictionary<int, User>>(json) ?? new();

            usersFetchedEvent.Invoke(Users);
            usersGeoUpdateEvent.Invoke();

            Debug.Log("Users loaded from JSON");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading users: {e}");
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

        return Path.Combine(basePath, "users.json");
    }
}
