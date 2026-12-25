using System.Collections;
using UnityEngine;

public class MoveCamera : MonoBehaviour
{
    public Canvas winCanvas;

    internal Vector3 menuPos;
    internal Vector3 charactersPos;
    internal Vector3 dotsPos;
    internal Vector3 winPos;
    internal Quaternion menuRot;
    internal Quaternion charactersRot;
    internal Quaternion dotsRot;
    internal Quaternion winRot;

    private void Awake()
    {
        menuPos = new(780, 345, 1190);
        charactersPos = new(785, 330, 1175);
        dotsPos = new(2050, 370, 900);
        winPos = new(240, 285, 238);
        menuRot = Quaternion.Euler(15, 35, 0);
        charactersRot = Quaternion.Euler(15, -140, 0);
        dotsRot = Quaternion.Euler(-1, -91.5f, 0);
        winRot = Quaternion.Euler(24, 35, 2);
    }

    public IEnumerator MoveTo(Vector3 targetPosition, Quaternion targetRotation, float duration)
    {
        transform.GetPositionAndRotation(out Vector3 startPosition, out Quaternion startRotation);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            transform.SetPositionAndRotation(Vector3.Lerp(startPosition, targetPosition, t), Quaternion.Slerp(startRotation, targetRotation, t));
            yield return null;
        }

        transform.SetPositionAndRotation(targetPosition, targetRotation);
    }

    public IEnumerator Shake(float duration, float magnitude)
    {
        Vector3 originalPosition = transform.localPosition;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            transform.localPosition = originalPosition + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localPosition = originalPosition;
    }

    public IEnumerator ShowWinScreen()
    {
        yield return new WaitForSeconds(1.5f);
        winCanvas.gameObject.SetActive(true);
    }
}