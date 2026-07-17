using UnityEngine;

public class SetRigStartPosition : MonoBehaviour
{
    public Vector3 startPosition = new Vector3(0, 2, -5);

    void Start()
    {
        transform.position = startPosition;
    }
}