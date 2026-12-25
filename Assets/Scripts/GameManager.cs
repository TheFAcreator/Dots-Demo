using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public Camera camera;
    public AudioClip dotMoveSound;
    public AudioClip winMusic;
    public AudioClip combatMusic;

    [Header("Board")]
    public Transform dotsParent;
    public Transform trajectoriesParent;
    public ObstacleManager obstacleManager;

    [Header("Players")]
    public GameObject[] players = new GameObject[4];
    public Vector3[] startingPositions;
    public Color[] playerColors;

    [Header("UI")]
    public Canvas skipTurnAbilityUnavailableCanvas;
    public Canvas skipTurnAbilityAvailableCanvas;
    public Canvas noMovesAvailable;
    public TextMeshProUGUI[] eliminationCanvas;
    public TextMeshProUGUI isEliminatedWords;
    public TextMeshProUGUI isTheWinnerWords;
    public TextMeshProUGUI skipTurnAvailable;
    public TextMeshProUGUI[] turnIdentifiers;
    public TextMeshProUGUI turnWord;
    public GameObject skipTurnPrefab;

    private Player[] playerScripts = new Player[4];
    private readonly Dictionary<Vector2Int, Dot> dotLookup = new();
    private readonly Dictionary<string, Trajectory> trajectoryLookup = new();
    private readonly Vector2Int[] directions =
    {
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1),
        new(1, 1),
        new(1, -1),
        new(-1, 1),
        new(-1, -1)
    };
    private MoveCamera moveCameraScript;
    private Player CurrentPlayer => playerScripts[currentPlayerIndex];
    internal MusicManager musicManager;
    private int currentPlayerIndex;
    private bool gameEnded;
    private bool isMoving;
    private int eliminatedPlayers;

    private void Awake()
    {
        Instance = this;
        GameObject musicObject = GameObject.Find("MusicManager");
        musicManager = musicObject != null ? musicObject.GetComponent<MusicManager>() : null;
        playerScripts = new Player[players.Length];
    }

    internal void InitializeGame()
    {
        moveCameraScript = camera.GetComponent<MoveCamera>();
        dotLookup.Clear();
        trajectoryLookup.Clear();

        if (musicManager != null)
            musicManager.PlayPlaylist();

        int k = 0;
        foreach (GameObject player in players)
        {
            player.transform.position = startingPositions[k++];
            Player playerScript = player.GetComponentInChildren<Player>();

            if (playerScript != null)
                playerScripts[playerScript.playerID] = playerScript;
        }

        Dot[] allDots = dotsParent.GetComponentsInChildren<Dot>(true);

        foreach (Dot dot in allDots)
        {
            dot.isOccupied = false;
            dot.occupyingPlayerID = -1;
            dot.ResetForNewGame();
            dot.SetPlayerOnDot(false);

            dotLookup.Add(dot.coordinates, dot);
        }
        obstacleManager.Initialize(dotLookup);

        Trajectory[] allTrajectories =
            trajectoriesParent.GetComponentsInChildren<Trajectory>(true);

        foreach (Trajectory trajectory in allTrajectories)
        {
            trajectory.isOccupied = false;
            trajectory.ownerID = -1;
            trajectory.gameObject.SetActive(false);

            string key = GetTrajectoryKey(
                trajectory.dotA, trajectory.dotB);

            trajectoryLookup.Add(key, trajectory);
        }

        Vector2Int[] startingCoordinates =
        {
            new(0, 0),
            new(0, 5),
            new(9, 5),
            new(9, 0)
        };

        for (int i = 0; i < players.Length; i++)
        {
            Dot startingDot = dotLookup[startingCoordinates[i]];

            playerScripts[i].Initialize(startingDot);

            startingDot.isOccupied = true;
            startingDot.occupyingPlayerID = i;
            startingDot.SetPlayerOnDot(true);
        }

        currentPlayerIndex = 0;
        gameEnded = false;
        eliminatedPlayers = 0;
    }

    private string GetTrajectoryKey(Dot a, Dot b)
    {
        Vector2Int first = a.coordinates;
        Vector2Int second = b.coordinates;

        if (first.x > second.x ||
            (first.x == second.x && first.y > second.y))
        {
            (first, second) = (second, first);
        }

        return $"{first.x},{first.y}-{second.x},{second.y}";
    }

    private Trajectory GetTrajectory(Dot a, Dot b)
    {
        string key = GetTrajectoryKey(a, b);

        if (trajectoryLookup.TryGetValue(key, out Trajectory trajectory))
            return trajectory;

        return null;
    }

    internal void StartTurn()
    {
        if (gameEnded)
            return;

        turnWord.gameObject.SetActive(true);
        turnIdentifiers[currentPlayerIndex].gameObject.SetActive(true);

        CurrentPlayer.GetComponent<SimpleColorGradient>().enabled = true;

        if (!CurrentPlayer.hasUsedSkip)
        {
            skipTurnPrefab.SetActive(true);
            skipTurnAbilityAvailableCanvas.gameObject.SetActive(true);
        }
        else
            skipTurnAbilityUnavailableCanvas.gameObject.SetActive(true);

        ClearHighlights();

        List<Dot> legalMoves = GetLegalMoves(CurrentPlayer);

        foreach (Dot dot in legalMoves)
            dot.SetAvailable(true);

        if (legalMoves.Count == 0)
        {
            if (CurrentPlayer.hasUsedSkip)
            {
                skipTurnAbilityUnavailableCanvas.gameObject.SetActive(false);
                noMovesAvailable.gameObject.SetActive(true);
                StartCoroutine(WaitAndEliminate());
                eliminatedPlayers++;
            }
            else
            {
                skipTurnAvailable.gameObject.SetActive(true);
            }
        }
    }

    private List<Dot> GetLegalMoves(Player player)
    {
        List<Dot> legalMoves = new();
        Dot currentDot = player.currentDot;

        foreach (Vector2Int direction in directions)
        {
            Vector2Int targetCoordinates = currentDot.coordinates + direction;

            if (!dotLookup.TryGetValue(
                targetCoordinates, out Dot targetDot))
                continue;

            if (targetDot.isOccupied)
                continue;

            if (targetDot.isBlocked)
                continue;

            if (obstacleManager.IsDiagonalBlocked(currentDot, targetDot))
                continue;

            Trajectory trajectory = GetTrajectory(currentDot, targetDot);
            if (trajectory == null)
                continue;

            if (WouldCrossOccupiedTrajectory(currentDot, targetDot))
                continue;

            legalMoves.Add(targetDot);
        }

        return legalMoves;
    }

    private bool WouldCrossOccupiedTrajectory(Dot currentDot, Dot targetDot)
    {
        Vector2Int current = currentDot.coordinates;
        Vector2Int target = targetDot.coordinates;

        if (Mathf.Abs(target.x - current.x) != 1 ||
            Mathf.Abs(target.y - current.y) != 1)
        {
            return false;
        }

        Dot oppositeA = dotLookup[new Vector2Int(current.x, target.y)];
        Dot oppositeB = dotLookup[new Vector2Int(target.x, current.y)];
        Trajectory crossingTrajectory = GetTrajectory(oppositeA, oppositeB);

        return crossingTrajectory != null && crossingTrajectory.isOccupied;
    }

    public void TryMoveTo(Dot targetDot)
    {
        if (gameEnded || isMoving || CurrentPlayer.isEliminated)
            return;

        Player player = CurrentPlayer;

        List<Dot> legalMoves = GetLegalMoves(player);
        if (!legalMoves.Contains(targetDot))
            return;

        AudioSource.PlayClipAtPoint(dotMoveSound, Camera.main.transform.position, 0.5f);
        Dot oldDot = player.currentDot;
        oldDot.SetPlayerOnDot(false);
        oldDot.normalColor = playerColors[currentPlayerIndex];

        Trajectory trajectory = GetTrajectory(oldDot, targetDot);

        Vector2Int trajectoryDirection = trajectory.dotB.coordinates - trajectory.dotA.coordinates;
        Vector2Int movementDirection = targetDot.coordinates - oldDot.coordinates;
        bool reverse = trajectoryDirection.x * movementDirection.x + trajectoryDirection.y * movementDirection.y < 0;
        trajectory.SetVisuals(player.playerID, 0f, reverse);
        trajectory.gameObject.SetActive(true);
        trajectory.isOccupied = true;
        trajectory.ownerID = player.playerID;

        targetDot.isOccupied = true;
        targetDot.occupyingPlayerID = player.playerID;
        targetDot.SetPlayerOnDot(true);

        player.currentDot = targetDot;

        ClearHighlights();
        StartCoroutine(MovePlayer(player, targetDot.transform.position, trajectory));
    }

    public void SkipTurn()
    {
        if (gameEnded || CurrentPlayer.isEliminated || CurrentPlayer.hasUsedSkip)
            return;

        CurrentPlayer.hasUsedSkip = true;

        AdvanceTurn();
    }

    private void EliminateCurrentPlayer()
    {
        if (eliminatedPlayers == 2)
            musicManager.SwitchMusic(combatMusic, 1f);
        StartCoroutine(moveCameraScript.Shake(1f, 10));
        Player player = CurrentPlayer;
        player.isEliminated = true;
        ClearHighlights();
        player.playerDestroyedPrefab.SetActive(true);
        player.playerRenderer.enabled = false;
    }

    private IEnumerator WaitAndEliminate()
    {
        yield return new WaitForSeconds(2f);
        EliminateCurrentPlayer();
        eliminationCanvas[currentPlayerIndex].gameObject.SetActive(true);
        isEliminatedWords.gameObject.SetActive(true);
        yield return new WaitForSeconds(3f);
        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        ClearPlayerModifications();

        if (gameEnded)
            return;

        if (CheckForWinner())
            return;

        int attempts = 0;

        do
        {
            currentPlayerIndex = (currentPlayerIndex + 1) % players.Length;
            attempts++;
        } while (CurrentPlayer.isEliminated && attempts < players.Length);

        StartCoroutine(WaitAndStartTurn(0.5f));
    }

    private bool CheckForWinner()
    {
        Player winner = null;
        int activePlayers = 0;

        foreach (Player player in playerScripts)
        {
            if (!player.isEliminated)
            {
                activePlayers++;
                winner = player;
            }
        }

        if (activePlayers > 1)
            return false;

        gameEnded = true;
        ClearHighlights();

        eliminationCanvas[winner.playerID].gameObject.SetActive(true);
        isTheWinnerWords.gameObject.SetActive(true);
        StartCoroutine(WaitAndGoToWinScreen(winner.playerID));

        return true;
    }

    private IEnumerator WaitAndGoToWinScreen(int winnerIndex)
    {
        musicManager.SwitchMusic(winMusic, 2f);
        yield return new WaitForSeconds(2.5f);
        eliminationCanvas[winnerIndex].gameObject.SetActive(false);
        isTheWinnerWords.gameObject.SetActive(false);
        StartCoroutine(moveCameraScript.MoveTo(moveCameraScript.winPos, moveCameraScript.winRot, 1.5f));
        StartCoroutine(moveCameraScript.ShowWinScreen());
    }

    private IEnumerator MovePlayer(Player player, Vector3 targetPosition, Trajectory trajectory)
    {
        Transform playerTransform = players[player.playerID].transform;

        Vector3 startPosition = playerTransform.position;
        float duration = 0.5f;
        float elapsed = 0f;

        isMoving = true;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            playerTransform.position = Vector3.Lerp(startPosition, targetPosition, t);
            trajectory.SetReveal(t - 0.1f);

            yield return null;
        }

        playerTransform.position = targetPosition;
        trajectory.SetReveal(1f);
        isMoving = false;

        AdvanceTurn();
    }

    internal IEnumerator WaitAndStartTurn(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        StartTurn();
    }

    private void ClearHighlights()
    {
        foreach (Dot dot in dotLookup.Values)
            dot.SetAvailable(false);
    }

    private void ClearPlayerModifications()
    {
        CurrentPlayer.GetComponent<SimpleColorGradient>().enabled = false;
        CurrentPlayer.RestoreDefaultColor();
        skipTurnPrefab.SetActive(false);
        skipTurnAbilityUnavailableCanvas.gameObject.SetActive(false);
        skipTurnAbilityAvailableCanvas.gameObject.SetActive(false);
        skipTurnAvailable.gameObject.SetActive(false);
        noMovesAvailable.gameObject.SetActive(false);
        turnIdentifiers[currentPlayerIndex].gameObject.SetActive(false);
        turnWord.gameObject.SetActive(false);
        eliminationCanvas[currentPlayerIndex].gameObject.SetActive(false);
        isEliminatedWords.gameObject.SetActive(false);
    }
}