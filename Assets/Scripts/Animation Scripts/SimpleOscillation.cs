using System.Collections;
using UnityEngine;

public class SimpleOscillation : MonoBehaviour
{
    public float oscillationSpeed = 1f;
    public float oscillationAmplitude = 1f;
    public Vector3 oscillationDirection = Vector3.back;

    private Vector3 initialPosition;

    private void Start()
    {
        initialPosition = transform.position;
        StartCoroutine(Oscillate());
    }

    private IEnumerator Oscillate()
    {
        while (true)
        {
            transform.position = initialPosition + Mathf.Sin(Time.time * oscillationSpeed) * oscillationAmplitude * oscillationDirection;
            yield return null;
        }
    }
}