using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LockMapPosition : MonoBehaviour
{
    private float fixedY = 1f;

    void LateUpdate()
    {
        Vector3 pos = transform.position;
        transform.position = new Vector3(pos.x, fixedY, pos.z);
    }
}