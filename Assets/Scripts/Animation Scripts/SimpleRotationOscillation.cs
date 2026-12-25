using System.Collections;
using UnityEngine;

public class SimpleRotationOscillation : MonoBehaviour
{
    public float oscillationSpeed = 1f;
    public float oscillationAmplitude = 1f;
    public Vector3 oscillationDirection = Vector3.back;

    private Quaternion initialRotation;

    private void Start()
    {
        initialRotation = transform.rotation;
        StartCoroutine(Oscillate());
    }

    private IEnumerator Oscillate()
    {
        while (true)
        {
            transform.rotation = initialRotation * Quaternion.AngleAxis(Mathf.Sin(Time.time * oscillationSpeed) * oscillationAmplitude, oscillationDirection);
            yield return null;
        }
    }
}