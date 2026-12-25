using UnityEngine;

public class SkipTurn : MonoBehaviour
{
    public AudioClip skipTurnSound;

    private void OnMouseDown()
    {
        if (skipTurnSound != null)
        {
            AudioSource.PlayClipAtPoint(skipTurnSound, Camera.main.transform.position, 1f);
        }

        GameManager.Instance.SkipTurn();
    }
}