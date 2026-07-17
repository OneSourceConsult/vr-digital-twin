using UnityEngine;

public class OVRSmoothing : MonoBehaviour
{
    public Transform rawController;   // RightHandAnchor ou LeftHandAnchor
    public float posSmooth = 20f;
    public float rotSmooth = 20f;

    void LateUpdate()
    {
        transform.position = Vector3.Lerp(
            transform.position,
            rawController.position,
            Time.deltaTime * posSmooth
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            rawController.rotation,
            Time.deltaTime * rotSmooth
        );
    }
}
