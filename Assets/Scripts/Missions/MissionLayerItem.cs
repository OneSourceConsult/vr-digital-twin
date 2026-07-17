using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionLayerItem : MonoBehaviour
{
    [SerializeField] ImagesScriptableObject _imageStore;
    [SerializeField] MissionsScriptableObject _missionStore;
    [SerializeField] TextMeshProUGUI _layerName;
    private WMS_Layer _layer;
    private Toggle _toggle;
    private AddModelsToMap _addModelsToMap;
    private bool _isUpdatingToggle = false;

    void Start()
    {
        if (!TryGetComponent(out _toggle))
        {
            UnityEngine.Debug.LogError($"Error getting {typeof(Toggle).Name}");
            return;
        }

        ToggleGroup toggleGroup = GetComponentInParent<ToggleGroup>();
        if (toggleGroup != null)
        {
            _toggle.group = toggleGroup;
            toggleGroup.allowSwitchOff = true;
        }

        _addModelsToMap = FindObjectOfType<AddModelsToMap>();
        _toggle.onValueChanged.AddListener(OnToggleChanged);
    }

    void OnDestroy()
    {
        if (_toggle != null)
        {
            _toggle.onValueChanged.RemoveListener(OnToggleChanged);
        }

        if (_addModelsToMap != null && _toggle != null && _toggle.isOn)
        {
            _addModelsToMap.ShowModelOnMap(false);
        }
    }

    private void OnToggleChanged(bool isOn)
    {
        if (_isUpdatingToggle) return;

        if (_layer == null)
        {
            UnityEngine.Debug.LogWarning("Layer is null in OnToggleChanged");
            return;
        }

        WMS_Layer layer = isOn ? _layer : null;
        _imageStore.Show3DImage(layer);

        if (_addModelsToMap != null)
        {
            _addModelsToMap.ShowModelOnMap(isOn);
        }
    }

    private void OnEnable()
    {
        _imageStore.layerUpdatedEvent.AddListener(HandleLayerUpdate);
        _missionStore.missionChangeEvent.AddListener(HandleMissionChange);
        _missionStore.flightPlanUpdateEvent.AddListener(HandleFlightPlanChange);
    }

    private void OnDisable()
    {
        _imageStore.layerUpdatedEvent.RemoveListener(HandleLayerUpdate);
        _missionStore.missionChangeEvent.RemoveListener(HandleMissionChange);
        _missionStore.flightPlanUpdateEvent.RemoveListener(HandleFlightPlanChange);
    }

    private void HandleLayerUpdate(WMS_Layer layer)
    {
        if (_toggle == null) return;

        _isUpdatingToggle = true;
        if (layer == null)
        {
            _toggle.isOn = false;
            if (_addModelsToMap != null)
                _addModelsToMap.ShowModelOnMap(false);
        }
        else
        {
            bool isSameLayer = !string.IsNullOrEmpty(_layer?.layer)
                ? layer.layer == _layer.layer
                : !string.IsNullOrEmpty(_layer?.name) && layer.name == _layer.name;

            _toggle.isOn = isSameLayer;
        }
        _isUpdatingToggle = false;
    }

    private void HandleMissionChange(Mission mission)
    {
        if (_addModelsToMap == null) return;
        _addModelsToMap.ShowModelOnMap(false);
    }

    private void HandleFlightPlanChange(FlightPlans flightPlan)
    {
        if (_addModelsToMap == null) return;

        if (flightPlan == null)
        {
            _addModelsToMap.ShowModelOnMap(false);
            return;
        }

        if (_toggle != null && _toggle.isOn)
        {
            _addModelsToMap.ShowModelOnMap(true);
        }
        else
        {
            _addModelsToMap.ShowModelOnMap(false);
        }
    }

    public void SetLayer(WMS_Layer layer)
    {
        _layer = layer;
        _layerName.text = !string.IsNullOrEmpty(layer.name) ? layer.name : layer.layer;

        if (_toggle != null && _toggle.isOn && _imageStore.Layer?.layer == _layer.layer)
        {
            _imageStore.Show3DImage(_layer);
        }
    }
}