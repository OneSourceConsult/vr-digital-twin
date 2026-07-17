using Mapbox.Unity.Map;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MapGrab : MonoBehaviour
{
    private bool _isGrabbed = false;
    private Vector3 _defaultPosition;
    private Vector3 _lastPosition;
    private double _minMovement;
    private Quaternion _fixedRotation;

    [SerializeField] private AbstractMap _abstractMap;
    [SerializeField] private MapController _mapController;
    [SerializeField] private GrabInteractable _grabInteractable;
    [SerializeField] private RayInteractable _rayInteractable;

    [SerializeField] private double _moveSpeed = 0.00005;

    private void Awake()
    {
        _grabInteractable.WhenStateChanged += OnStateChanged;
        _rayInteractable.WhenStateChanged += OnStateChanged;
    }

    private void OnStateChanged(InteractableStateChangeArgs state)
    {
        _isGrabbed = state.NewState == InteractableState.Select;
    }

    void Start()
    {
        _defaultPosition = transform.position;
        _lastPosition = transform.position;
        _minMovement = 0.7;
        _fixedRotation = transform.rotation ;
    }

    void Update()
    {
        if (_isGrabbed)
        {
            Vector3 movement = transform.position - _defaultPosition;

            if (movement.z >= _minMovement)
                _mapController.ChangeMapCoords(_abstractMap.CenterLatitudeLongitude.x - _moveSpeed,
                                               _abstractMap.CenterLatitudeLongitude.y);
            else if (movement.z <= -_minMovement)
                _mapController.ChangeMapCoords(_abstractMap.CenterLatitudeLongitude.x + _moveSpeed,
                                               _abstractMap.CenterLatitudeLongitude.y);

            if (movement.x >= _minMovement)
                _mapController.ChangeMapCoords(_abstractMap.CenterLatitudeLongitude.x,
                                               _abstractMap.CenterLatitudeLongitude.y - _moveSpeed);
            else if (movement.x <= -_minMovement)
                _mapController.ChangeMapCoords(_abstractMap.CenterLatitudeLongitude.x,
                                               _abstractMap.CenterLatitudeLongitude.y + _moveSpeed);
        }
        else
        {
            transform.position = _defaultPosition;
        }

        _lastPosition = transform.position;
        transform.rotation = _fixedRotation;
    }
}
