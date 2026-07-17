using Unity.VisualScripting;

[System.Serializable]
public class MQTTPayload
{
    public string token;
    public double timestamp;
    public string device_id;
    public string type;
    public string driver_device_id;
    public int mission_id;
    public string link_3d;
    public PayloadInfo info;

    public override string ToString()
    {
        return $"MQTT payload: \n" +
            $"token: {token}\n" +
            $"timestamp: {timestamp}\n" +
            $"device_id: {device_id}\n" +
            $"type: {type}\n" +
            $"driver_device_id: {driver_device_id}\n" +
            $"mission_id: {mission_id}" +
            $"link_3d: {link_3d}" +
            $"payload_info: {info}\n";
    }
}

[System.Serializable]
public class MQTTSendDefaultPayload
{
    public string type;
    public string token;
    public int timestamp;
    public string device_id;
    public string driver_device_id;
}

[System.Serializable]
public class MQTTDronePayload: MQTTSendDefaultPayload
{
    public string action;
}

[System.Serializable]
public class MQTTStartStream: MQTTSendDefaultPayload
{
    public string quality;
}

[System.Serializable]
public class MQTTPayloadGeneric : MQTTPayload
{
    public new PayloadInfo info;

    public override string ToString()
    {
        return base.ToString();
    }
        
}

[System.Serializable]
public class PayloadInfo
{
    public string value_type;
    public string value;
    public string label;
    public bool warning;

    public override string ToString()
    {
        return $"Payload info: " +
            $"value_type: {value_type}" +
            $"value: {value}" +
            $"label: {label}" +
            $"warning: {warning}";
    }
}

[System.Serializable]
public class MQTTPayloadGeo : MQTTPayload
{
    public new MQTTGeoInfo info;
}

[System.Serializable]
public class MQTTGeoInfo
{
    public string value_type;
    public Geo value;
}