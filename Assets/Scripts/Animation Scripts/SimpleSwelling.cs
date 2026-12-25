using System.Collections;
using UnityEngine;

public class SimpleSwelling : MonoBehaviour
{
    public float swellUpDuration = 0.8f;
    public float swellDownDuration = 2f;
    public float swellScale = 1.8f;

    private void Start()
    {
        StartCoroutine(SwellContinuously());
    }

    private IEnumerator SwellContinuously()
    {
        Vector3 startScale = transform.localScale;
        float elapsedTime;

        while (true)
        {
            elapsedTime = 0f;
            while (elapsedTime < swellUpDuration)
            {
                float t = Mathf.Clamp01(elapsedTime / swellUpDuration);
                float scaleFactor = Mathf.SmoothStep(1f, swellScale, t);
                transform.localScale = startScale * scaleFactor;
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            elapsedTime = 0f;
            while (elapsedTime < swellDownDuration)
            {
                float t = Mathf.Clamp01(elapsedTime / swellDownDuration);
                float scaleFactor = Mathf.SmoothStep(swellScale, 1f, t);
                transform.localScale = startScale * scaleFactor;
                elapsedTime += Time.deltaTime;
                yield return null;
            }
        }
    }
}