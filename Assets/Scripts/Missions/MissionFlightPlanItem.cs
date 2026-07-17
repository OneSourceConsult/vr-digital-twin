using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MissionFlightPlanItem : MonoBehaviour
{
    private FlightPlans _flightPlan;
    private Toggle _toggle;
    private bool _isUpdatingToggle = false;
    [SerializeField] TextMeshProUGUI _name;
    [SerializeField] MissionsScriptableObject _missionStore;
    [SerializeField] ImagesScriptableObject _imagesStore;
    private AddModelsToMap _addModelsToMap;

    void Start()
    {
        if (!TryGetComponent(out _toggle))
        {
            Debug.LogError($"Error getting {typeof(Toggle).Name}");
        }
        if (_toggle != null)
        {
            _toggle.onValueChanged.AddListener(OnToggleValueChanged);
        }
        _addModelsToMap = FindObjectOfType<AddModelsToMap>();
    }

    private void OnEnable()
    {
        _missionStore.flightPlanUpdateEvent.AddListener(HandleFlightPlan);
    }

    private void OnDisable()
    {
        _missionStore.flightPlanUpdateEvent.RemoveListener(HandleFlightPlan);
    }

    private void HandleFlightPlan(FlightPlans flightPlan)
    {
        if (_toggle == null) return;

        _isUpdatingToggle = true;
        if (flightPlan == null)
        {
            _toggle.isOn = false;
        }
        else
        {
            _toggle.isOn = flightPlan.id == _flightPlan.id;
        }
        _isUpdatingToggle = false;
    }

    private void OnToggleValueChanged(bool isOn)
    {
        if (_isUpdatingToggle) return;

        if (isOn)
        {
            _missionStore.ShowFlightPlan(_flightPlan);
        }
        else
        {
            if (_missionStore.FlightPlan != null && _missionStore.FlightPlan.id == _flightPlan.id)
            {
                _missionStore.ShowFlightPlan(null);
            }
            // Destrói o modelo ao fazer untoggle
            if (_addModelsToMap != null)
            {
                _addModelsToMap.ShowModelOnMap(false);
            }
        }
    }

    internal void SetFlightPlan(FlightPlans flightPlan)
    {
        _flightPlan = flightPlan;
        _name.text = flightPlan.name;
    }

    private void OnDestroy()
    {
        if (_toggle != null)
        {
            _toggle.onValueChanged.RemoveListener(OnToggleValueChanged);
        }
        // Destrói o modelo ao destruir o objeto
        if (_addModelsToMap != null && _toggle != null && _toggle.isOn)
        {
            _addModelsToMap.ShowModelOnMap(false);
        }
    }
}