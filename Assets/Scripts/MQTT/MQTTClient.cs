using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using MQTTnet;
using MQTTnet.Client;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;
using Application = UnityEngine.Application;

public class MQTTClient : MonoBehaviour
{
    private IMqttClient _client;

    [SerializeField] private string mqttURL;
    [SerializeField] private string clientID;
    [SerializeField] private string username;
    [SerializeField] private string password;

    [SerializeField] private UsersScriptableObject _usersStore;
    [SerializeField] private MissionsScriptableObject _missionsStore;
    [SerializeField] private StreamsScriptableObject _streamScriptableObject;

    private const string TOKEN_PREFIX = "camera-player";
    private const string MODEL = "3d_object";
    private const string START_STREAM_RESPONSE = "start_stream_response";
    private const string DATA = "data";

    private const string DRONE_COMMAND_TYPE = "ptz_action";
    private const string DRONE_COMMAND_TOPIC = "drone/{0}/commands";

    private const string START_STREAM_TOPIC = "devices/{0}/control_all_device";
    private const string START_STREAM_TYPE = "start_stream";

    void Start()
    {
        _client = new MqttFactory().CreateMqttClient();
        _client.Connected += OnConnected;
        _client.ApplicationMessageReceived += OnMessageReceived;
        _client.Disconnected += OnDisconnected;

        StartCoroutine(GetCertificate(cert =>
        {
            if (cert != null)
                ConnectMQTTAsync(cert);
            else
                Debug.LogError("[MQTT] Failed to load certificate");
        }));
    }

    void OnDestroy()
    {
        if (_client != null && _client.IsConnected)
        {
            _ = _client.DisconnectAsync();
        }
    }

    IEnumerator GetCertificate(Action<X509Certificate2> callback)
    {
        string certPath = $"{Application.streamingAssetsPath}/Certificates/star.mobitrust.org.crt";

        var req = UnityWebRequest.Get(certPath);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[MQTT] Failed to load certificate: {req.error}");
            callback(null);
            yield break;
        }

        callback(new X509Certificate2(req.downloadHandler.data));
    }

    async void ConnectMQTTAsync(X509Certificate2 certCA)
    {
        try
        {
            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(mqttURL)
                .WithClientId($"{clientID}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}")
                .WithCredentials(username, password)
                .WithTls(new MqttClientOptionsBuilderTlsParameters
                {
                    UseTls = true,
                    AllowUntrustedCertificates = true,
                    IgnoreCertificateChainErrors = true,
                    IgnoreCertificateRevocationErrors = true,
                    Certificates = new List<byte[]> { certCA.Export(X509ContentType.Cert) }
                })
                .WithProtocolVersion(MQTTnet.Serializer.MqttProtocolVersion.V311)
                .WithCleanSession()
                .Build();

            await _client.ConnectAsync(options);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MQTT] Connection error: {ex.Message}");
        }
    }

    private void OnDisconnected(object sender, MqttClientDisconnectedEventArgs e)
    {
        if (e.Exception != null)
        {
            Debug.LogError($"[MQTT] Disconnection exception: {e.Exception.Message}");
        }
    }

    async void OnConnected(object sender, MqttClientConnectedEventArgs e)
    {
        try
        {
            await _client.SubscribeAsync("drone_images");
            await _client.SubscribeAsync("devices/+/data");
            await _client.SubscribeAsync("devices/+/control_all_device");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MQTT] Subscription error: {ex.Message}");
        }
    }

    void OnMessageReceived(object sender, MqttApplicationMessageReceivedEventArgs e)
    {
        string payloadStr = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);

        MQTTPayloadGeneric genericData = null;

        try
        {
            genericData = JsonUtility.FromJson<MQTTPayloadGeneric>(payloadStr);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MQTT] Failed to parse generic payload: {ex.Message}");
            return;
        }

        if (genericData == null || genericData.info == null)
        {
            Debug.LogWarning("[MQTT] Invalid generic payload structure");
            return;
        }

        if (genericData.type == MODEL)
        {
            _missionsStore.UpdateFlightPlans(genericData.mission_id);
            return;
        }

        if (genericData.type == START_STREAM_RESPONSE)
        {
            _streamScriptableObject.SetActiveStream();
            return;
        }

        if (genericData.type != DATA || genericData.driver_device_id == null)
        {
            return;
        }

        User user = _usersStore.Users.Values
            .FirstOrDefault(u => u.devices.Any(d => d.uuid == genericData.device_id));

        if (user == null)
        {
            return;
        }

        user.sensors ??= new Dictionary<string, Dictionary<string, UserSensor>>();

        if (genericData.driver_device_id.Contains("Geo"))
        {
            ProcessGeoData(payloadStr, user, genericData.device_id);
            return;
        }

        foreach (string driver in _usersStore.Drivers)
        {
            if (!genericData.driver_device_id.Contains(driver))
                continue;

            UserSensor sensor = new UserSensor(
                genericData.device_id,
                genericData.info.value_type,
                genericData.info.value,
                null,
                genericData.info.warning
            );

            UpdateUserSensors(user, driver, sensor);
            _usersStore.UpdateUserSensor(user);
            break;
        }
    }

    private void ProcessGeoData(string payloadStr, User user, string deviceId)
    {

        MQTTPayloadGeo geoData;
        try
        {
            geoData = JsonUtility.FromJson<MQTTPayloadGeo>(payloadStr);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MQTT Geo] Failed to parse geo payload: {ex.Message}");
            return;
        }

        if (geoData == null || geoData.info == null || geoData.info.value == null)
        {
            Debug.LogWarning("[MQTT Geo] Invalid geo payload structure");
            return;
        }

        if (geoData.info.value.lat == 0 && geoData.info.value.lon == 0)
        {
            return;
        }

        UserSensor sensor = new UserSensor(
            deviceId,
            "geo",
            null,
            new[] { geoData.info.value.lat, geoData.info.value.lon, geoData.info.value.alt },
            false
        );

        user.data_configs ??= new();
        user.data_configs.portal ??= new();
        user.data_configs.portal.geo ??= new Geo();

        user.data_configs.portal.geo.lat = geoData.info.value.lat;
        user.data_configs.portal.geo.lon = geoData.info.value.lon;
        user.data_configs.portal.geo.alt = geoData.info.value.alt;

        UpdateUserSensors(user, "Geo", sensor);
        _usersStore.UpdateUserGeoLocation(user);
    }

    private User UpdateUserSensors(User user, string driver, UserSensor sensor)
    {
        if (!user.sensors.ContainsKey(driver))
            user.sensors[driver] = new Dictionary<string, UserSensor>();

        user.sensors[driver][sensor.name.ToLower()] = sensor;
        return user;
    }

    public async void ActivateGeoDriver(string deviceId, string driverDeviceId, double? alt = null)
    {
        if (_client == null || !_client.IsConnected)
        {
            Debug.LogWarning("[MQTT] Cannot activate geo driver - client not connected");
            return;
        }

        var payload = new
        {
            type = DATA,
            token = $"{clientID}_{DateTime.Now.Ticks}",
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            device_id = deviceId,
            driver_device_id = driverDeviceId,
            info = new
            {
                value = new { lat = 0, lon = 0, alt = alt ?? 0 }
            }
        };

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"devices/{deviceId}/data")
            .WithPayload(JsonConvert.SerializeObject(payload))
            .WithExactlyOnceQoS()
            .WithRetainFlag()
            .Build();

        await _client.PublishAsync(message);
    }

    public async void PublishDroneCommand(string command, string deviceId, string driverDeviceId)
    {
        if (_client == null || !_client.IsConnected)
        {
            Debug.LogWarning("[MQTT] Cannot publish drone command - client not connected");
            return;
        }

        var payload = new
        {
            type = DRONE_COMMAND_TYPE,
            token = $"{clientID}_{DateTime.Now.Ticks}",
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            device_id = deviceId,
            driver_device_id = driverDeviceId,
            action = command
        };

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(string.Format(DRONE_COMMAND_TOPIC, deviceId))
            .WithPayload(JsonConvert.SerializeObject(payload))
            .WithExactlyOnceQoS()
            .WithRetainFlag()
            .Build();

        await _client.PublishAsync(message);
    }

    public async void PublishStartStreamMessage(string deviceId, string driverDeviceId)
    {
        if (_client == null || !_client.IsConnected)
        {
            Debug.LogWarning("[MQTT] Cannot publish stream start - client not connected");
            return;
        }

        var payload = new
        {
            type = START_STREAM_TYPE,
            token = $"{TOKEN_PREFIX}_{DateTime.Now.Ticks}",
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            device_id = deviceId,
            driver_device_id = driverDeviceId
        };

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(string.Format(START_STREAM_TOPIC, deviceId))
            .WithPayload(JsonConvert.SerializeObject(payload))
            .WithExactlyOnceQoS()
            .WithRetainFlag()
            .Build();

        await _client.PublishAsync(message);
    }

    public bool IsConnected()
    {
        return _client != null && _client.IsConnected;
    }
}