using System.Collections;
using System.Collections.Generic;
using Meta.XR.Locomotion.Teleporter;
using UnityEngine;

public class ControllerRaycast : MonoBehaviour
{

    public Transform leftController;
    public Transform rightController;
    public float rayDistance = 20.0f;
    public LayerMask interactableLayer;

    // Update is called once per frame
    void Update()
    {
        DoRaycast(leftController);
        DoRaycast(rightController);
    }

    void DoRaycast(Transform controller)
    {
        Ray ray = new Ray(controller.position, controller.forward);
        Debug.DrawRay(controller.position, controller.forward * rayDistance, Color.red);

        if (Physics.Raycast(ray, out RaycastHit hitInfo, rayDistance, interactableLayer))
        {
            Rigidbody rb = hitInfo.collider.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger))
                {
                    rb.AddForce(controller.forward * 5f, ForceMode.Impulse);
                }
            }
            Debug.Log("Hit: " + hitInfo.collider.name);
            // Additional interaction logic can be added here
        }
    }
}
