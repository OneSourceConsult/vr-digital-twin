using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
class SensorIcon
{
    public string name;
    public Sprite image;
}

public class UserDeviceSensor : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _value;
    [SerializeField] private UsersScriptableObject _usersStore;
    [SerializeField] private List<SensorIcon> _sensorIcons;

    public int UserId { get; set; } = -1;
    public string Driver { get; set; } = null;
    public string Sensor { get; set; } = null;
    private string Value { get; set; } = "N/A";

    void Start()
    {

    }

    void Update()
    {
        _value.text = Value;
    }

    private void OnEnable()
    {
        _usersStore.usersUpdateEvent.AddListener(SetValue);
    }

    private void OnDisable()
    {
        _usersStore.usersUpdateEvent.RemoveListener(SetValue);
    }

    private void SetValue(User user)
    {
        if (UserId < 0 || Driver == null || Sensor == null) { return; }
        if (UserId != user.id) { return; }
        if (user.sensors == null) { return; }
        if (!user.sensors.ContainsKey(Driver)) { return; }
        if (!user.sensors[Driver].ContainsKey(Sensor)) { return; }

        Value = user.sensors[Driver][Sensor].value;

        if (!string.IsNullOrEmpty(Value))
        {
            if (float.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedValue))
            {
                Value = parsedValue.ToString("F0");
            }
            else
            {
                Debug.LogWarning($"Failed to parse sensor value: '{Value}' for User {user.id}, Driver {Driver}, Sensor {Sensor}");
                Value = "N/A";
            }
        }
        else
        {
            Value = "N/A";
        }
    }

    internal void SetSensor(int userId, string driver, string sensor)
    {
        try
        {
            UserId = userId;
            Driver = driver;
            Sensor = sensor;
            SetIcon(sensor);
        }
        catch (Exception e)
        {
            Debug.LogError($"{MethodBase.GetCurrentMethod().Name} - Error setting sensor, e - {e.Message}");
        }
    }

    public void SetIcon(string type)
    {
        try
        {
            _sensorIcons.ForEach(icon =>
            {
                if (icon.name == type)
                {
                    _icon.sprite = icon.image;
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogError($"{MethodBase.GetCurrentMethod().Name} - Error setting icon, e - {e.Message}");
        }
    }
}