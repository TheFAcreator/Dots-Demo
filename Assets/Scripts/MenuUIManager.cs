using System.Collections;
using UnityEditor;
using UnityEngine;

public class MenuUIManager : MonoBehaviour
{
    internal static MenuUIManager Instance;

    public Camera camera;
    public Canvas menuCanvas;
    public Canvas charactersCanvas;
    public AudioClip playGameSound;
    public AudioClip menuMusic;

    private AudioSource audioSource;
    private MoveCamera moveCameraScript;

    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        moveCameraScript = camera.GetComponent<MoveCamera>();
        GameManager.Instance.musicManager.PlayPlaylist();
        GameManager.Instance.musicManager.SwitchMusic(menuMusic, 0f);
    }

    public void StartGame()
    {
        audioSource.PlayOneShot(playGameSound, 1f);
        StartCoroutine(moveCameraScript.MoveTo(moveCameraScript.dotsPos, moveCameraScript.dotsRot, 2f));
        menuCanvas.gameObject.SetActive(false);
        GameManager.Instance.InitializeGame();
        GameManager.Instance.StartCoroutine(GameManager.Instance.WaitAndStartTurn(3.5f));
    }

    public void ShowCharacters()
    {
        StartCoroutine(moveCameraScript.MoveTo(moveCameraScript.charactersPos, moveCameraScript.charactersRot, 1f));
        menuCanvas.gameObject.SetActive(false);
        StartCoroutine(ShowCharactersUI());
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    private IEnumerator ShowCharactersUI()
    {
        yield return new WaitForSeconds(0.8f);
        charactersCanvas.gameObject.SetActive(true);
    }
}