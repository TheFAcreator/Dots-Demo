using UnityEngine;

public class SimpleRotation : MonoBehaviour
{
    public float degreesPerSecond = 90f;
    public Vector3 rotationAxis = Vector3.up;

    private void Update()
    {
        transform.Rotate(rotationAxis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}