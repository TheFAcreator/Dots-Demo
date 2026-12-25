using UnityEngine;

public class PlayAgain : MonoBehaviour
{
    public Canvas winCanvas;

    private void OnMouseDown()
    {
        winCanvas.gameObject.SetActive(false);
        MenuUIManager.Instance.StartGame();
    }
}