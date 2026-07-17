using System;
using UnityEngine;
//using UnityEngine.Splines;
public class Move3DModel : MonoBehaviour
{
    [SerializeField]
    private MissionsScriptableObject _missionsScriptableObject;
    [SerializeField]
    private float _newPosX = -0.7f;
    private string MODEL_TAG = "FlightPlanModel";
    public GameObject targetObject;
    private Vector3 rotAngle = new Vector3(0f, 90f, -31f);
    private Vector3 newScale = new Vector3(0.005f, 0.005f, 0.005f);
    private float moveSpeed = 1.5f;
    private float rotSpeed = 1.5f;
    private float scaleSpeed = 1.5f;
    private Vector3 startPos;
    private Quaternion startRot;
    private Vector3 startScale;
    private bool isMoving = false;
    private bool movingToNewPos = true;
    private void Start()
    {
        _missionsScriptableObject.missionFlightPlanLoaded.AddListener(ChangeTargetObject);
        if (targetObject != null)
        {
            startPos = targetObject.transform.localPosition;
            startRot = targetObject.transform.localRotation;
            startScale = targetObject.transform.localScale;
        }
    }
    public void OnObjectClicked()
    {
        if (targetObject != null)
        {
            movingToNewPos = !movingToNewPos;
            isMoving = true;
        }
    }
    private void Update()
    {
        if (isMoving)
        {
            Vector3 newPos = new Vector3(_newPosX, 3f, 0f);
            if (movingToNewPos)
            {
                targetObject.transform.localPosition = Vector3.Lerp(targetObject.transform.localPosition, newPos, Time.deltaTime * moveSpeed);
                targetObject.transform.localRotation = Quaternion.RotateTowards(targetObject.transform.localRotation, Quaternion.Euler(rotAngle), Time.deltaTime * rotSpeed * 100f);
                targetObject.transform.localScale = Vector3.Lerp(targetObject.transform.localScale, newScale, Time.deltaTime * scaleSpeed);
            }
            else
            {
                targetObject.transform.localPosition = Vector3.Lerp(
                    targetObject.transform.localPosition,
                    startPos,
                    Time.deltaTime * moveSpeed
                );
                targetObject.transform.localRotation = Quaternion.RotateTowards(
                    targetObject.transform.localRotation,
                    startRot,
                    Time.deltaTime * rotSpeed * 100f
                );
                targetObject.transform.localScale = Vector3.Lerp(
                    targetObject.transform.localScale,
                    startScale,
                    Time.deltaTime * scaleSpeed
                );
            }
        }
    }
    private void ChangeTargetObject()
    {
        try
        {
            foreach (Transform trans in GetComponentInChildren<Transform>())
            {
                if (trans.CompareTag(MODEL_TAG))
                {
                    targetObject = trans.gameObject;
                    startPos = targetObject.transform.localPosition;
                    startRot = targetObject.transform.localRotation;
                    startScale = targetObject.transform.localScale;
                    if (_missionsScriptableObject.Mission.name == "6GVersus mapping")
                    {
                        startPos = new Vector3(-0.227f, 0.3f, 0.025f);
                        targetObject.transform.localPosition = startPos;
                        Debug.Log($"[Move3DModel] Adjusted position for mission: {_missionsScriptableObject.Mission.name}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error changing target object - {ex.Message}");
        }
    }
}