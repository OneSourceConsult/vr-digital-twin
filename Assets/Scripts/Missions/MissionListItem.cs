using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MissionListItem : MonoBehaviour
{
    private Mission _mission;
    [SerializeField] private TextMeshProUGUI _missionName;
    [SerializeField] private MissionsScriptableObject _missionsStore;

    private Transform _content;
    private Toggle _toggle;
    private bool _isUpdatingToggle = false;

    void Start()
    {
        if (!TryGetComponent(out _toggle))
        {
            Debug.LogError($"Error getting {typeof(Toggle).Name}");
        }
        _content = gameObject.transform.parent;

        if (_toggle != null)
        {
            _toggle.onValueChanged.AddListener(OnToggleValueChanged);
        }
    }

    private void OnEnable()
    {
        _missionsStore.missionChangeEvent.AddListener(HandleMissionUpdate);
    }

    private void OnDisable()
    {
        _missionsStore.missionChangeEvent.RemoveListener(HandleMissionUpdate);
    }

    private void HandleMissionUpdate(Mission mission)
    {
        if (_toggle == null) { return; }

        _isUpdatingToggle = true;

        if (mission == null)
        {
            _toggle.isOn = false;
        }
        else
        {
            _toggle.isOn = mission.id == _mission.id;
        }

        _isUpdatingToggle = false;
    }

    private void OnToggleValueChanged(bool isOn)
    {
        if (_isUpdatingToggle) return;

        if (isOn)
        {
            _missionsStore.ShowMission(_mission);
        }
        else
        {
            if (_missionsStore.Mission != null && _missionsStore.Mission.id == _mission.id)
            {
                _missionsStore.ShowMission(null);
            }
        }
    }

    public void SetMission(Mission mission)
    {
        _mission = mission;
        _missionName.text = _mission.name;
    }

    private void OnDestroy()
    {
        if (_toggle != null)
        {
            _toggle.onValueChanged.RemoveListener(OnToggleValueChanged);
        }
    }
}