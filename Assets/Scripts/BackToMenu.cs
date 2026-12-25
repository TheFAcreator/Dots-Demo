using System.Collections;
using UnityEngine;

public class BackToMenu : MonoBehaviour
{
    public Camera camera;
    public Canvas menuCanvas;
    public Canvas winOrCharactersCanvas;
    public AudioClip menuMusic;

    private void OnMouseDown()
    {
        MoveCamera moveCameraScript = camera.GetComponent<MoveCamera>();
        StartCoroutine(moveCameraScript.MoveTo(moveCameraScript.menuPos, moveCameraScript.menuRot, 1.5f));
        winOrCharactersCanvas.gameObject.SetActive(false);
        StartCoroutine(ShowMenuUI());
    }

    private IEnumerator ShowMenuUI()
    {
        MusicManager musicManager = GameManager.Instance.musicManager;
        if (!musicManager.IsPlayingTrack(menuMusic))
            musicManager.SwitchMusic(menuMusic, 1.5f);

        yield return new WaitForSeconds(1.25f);
        menuCanvas.gameObject.SetActive(true);
    }
}