using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DPadController : MonoBehaviour
{
    [SerializeField] private MQTTClient mqttClient;
    [SerializeField] private string deviceId;
    [SerializeField] private string driverDeviceId;
    private const string STOP_COMMAND = "stop_movement";

    private string _lastCommandSent = STOP_COMMAND;
    private string _currentCommand = STOP_COMMAND;
    private bool _isButtonPressed = false;

    private void Start()
    {

    }
    private void Update()
    {
        string commandToSend = _isButtonPressed ? _currentCommand : STOP_COMMAND;

        if (_lastCommandSent != commandToSend)
        {
            SendCommand(commandToSend);
        }
    }

    private void SendCommand(string command)
    {
        _lastCommandSent = command;
        mqttClient.PublishDroneCommand(command, deviceId, driverDeviceId);
    }

    public void OnButtonDown(string direction)
    {
        _currentCommand = direction;
        _isButtonPressed = true;
        Debug.Log($"Direction pressed -> {direction}");
    }

    public void OnButtonUp()
    {
        _isButtonPressed = false;
    }
}
