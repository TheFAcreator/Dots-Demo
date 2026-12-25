using System.Collections.Generic;
using UnityEngine;

public class ObstacleManager : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject spikePrefab;
    public GameObject wheelPrefab;

    [Header("Hierarchy")]
    public Transform obstaclesParent;

    private readonly HashSet<Vector2Int> blockedSquares = new();

    public void Initialize(Dictionary<Vector2Int, Dot> dots)
    {
        blockedSquares.Clear();

        if (obstaclesParent != null)
        {
            for (int i = obstaclesParent.childCount - 1; i >= 0; i--)
                Destroy(obstaclesParent.GetChild(i).gameObject);
        }

        // Find eligible dots for spikes.
        List<Dot> availableDots = new();

        foreach (Dot dot in dots.Values)
        {
            dot.isBlocked = false;

            if (!IsStartingPosition(dot.coordinates))
                availableDots.Add(dot);
        }

        // Randomly place two spikes.
        for (int i = 0; i < 2; i++)
        {
            int index = Random.Range(0, availableDots.Count);

            Dot selectedDot = availableDots[index];
            availableDots.RemoveAt(index);

            selectedDot.isBlocked = true;
            selectedDot.dotRenderer.enabled = false;
            selectedDot.dotRenderer2.enabled = false;

            Instantiate(spikePrefab, selectedDot.transform.position, spikePrefab.transform.rotation, obstaclesParent);
        }

        // Generate all 45 possible wheel positions.
        List<Vector2Int> availableSquares = new();

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 9; x++)
            {
                availableSquares.Add(new Vector2Int(x, y));
            }
        }

        // Randomly place two wheels.
        for (int i = 0; i < 2; i++)
        {
            int index = Random.Range(0, availableSquares.Count);

            Vector2Int square = availableSquares[index];
            availableSquares.RemoveAt(index);

            blockedSquares.Add(square);

            Vector3 center =
                (
                    dots[square].transform.position +
                    dots[square + Vector2Int.right].transform.position +
                    dots[square + Vector2Int.up].transform.position +
                    dots[square + Vector2Int.one].transform.position
                ) / 4f;

            Instantiate(wheelPrefab, center, wheelPrefab.transform.rotation, obstaclesParent);
        }

        Debug.Log("Two spikes and two wheels generated.");
    }

    private bool IsStartingPosition(Vector2Int coordinates)
    {
        return coordinates == new Vector2Int(0, 0) ||
               coordinates == new Vector2Int(0, 5) ||
               coordinates == new Vector2Int(9, 5) ||
               coordinates == new Vector2Int(9, 0);
    }

    public bool IsDiagonalBlocked(Dot currentDot, Dot targetDot)
    {
        Vector2Int current = currentDot.coordinates;
        Vector2Int target = targetDot.coordinates;

        if (Mathf.Abs(target.x - current.x) != 1 ||
            Mathf.Abs(target.y - current.y) != 1)
            return false;

        Vector2Int square = new(
            Mathf.Min(current.x, target.x),
            Mathf.Min(current.y, target.y)
        );

        return blockedSquares.Contains(square);
    }
}