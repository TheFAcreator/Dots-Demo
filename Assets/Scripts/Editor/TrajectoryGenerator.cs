using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class TrajectoryGenerator : EditorWindow
{
    private Transform dotsParent;
    private Transform trajectoriesParent;
    private Trajectory prefab;

    [MenuItem("Tools/Dots/Generate Trajectories")]
    public static void Open()
    {
        GetWindow<TrajectoryGenerator>("Trajectory Generator");
    }

    private void OnGUI()
    {
        GUILayout.Label("Trajectory Generator", EditorStyles.boldLabel);

        dotsParent = (Transform)EditorGUILayout.ObjectField(
            "Dots Parent", dotsParent, typeof(Transform), true);

        trajectoriesParent = (Transform)EditorGUILayout.ObjectField(
            "Trajectories Parent", trajectoriesParent, typeof(Transform), true);

        prefab = (Trajectory)EditorGUILayout.ObjectField(
            "Trajectory Prefab", prefab, typeof(Trajectory), false);

        GUILayout.Space(10);

        if (GUILayout.Button("Generate 194 Trajectories"))
            Generate();
    }

    private void Generate()
    {
        if (dotsParent == null || trajectoriesParent == null || prefab == null)
        {
            Debug.LogError("Assign all three references first.");
            return;
        }

        Dictionary<Vector2Int, Dot> dots = new();

        // Validate and collect all 60 dots.
        foreach (Transform child in dotsParent)
        {
            Match match = Regex.Match(
                child.name, @"^Dot \((\d+), (\d+)\)$");

            if (!match.Success)
            {
                Debug.LogError($"Invalid dot name: {child.name}");
                return;
            }

            Vector2Int coord = new(
                int.Parse(match.Groups[1].Value),
                int.Parse(match.Groups[2].Value));

            if (coord.x < 0 || coord.x >= 10 ||
                coord.y < 0 || coord.y >= 6 ||
                dots.ContainsKey(coord))
            {
                Debug.LogError($"Invalid or duplicate coordinates: {coord}");
                return;
            }

            Dot dot = child.GetComponent<Dot>();

            if (dot == null)
                dot = Undo.AddComponent<Dot>(child.gameObject);

            dot.coordinates = coord;
            dots.Add(coord, dot);
        }

        if (dots.Count != 60)
        {
            Debug.LogError($"Expected 60 dots, found {dots.Count}.");
            return;
        }

        // Check that every expected coordinate exists.
        for (int y = 0; y < 6; y++)
            for (int x = 0; x < 10; x++)
            {
                if (!dots.ContainsKey(new Vector2Int(x, y)))
                {
                    Debug.LogError($"Missing dot: ({x}, {y})");
                    return;
                }
            }

        // Don't accidentally generate duplicates.
        if (trajectoriesParent.childCount > 0)
        {
            Debug.LogError(
                "Trajectories parent isn't empty. Clear it before generating.");
            return;
        }

        Vector2Int[] directions =
        {
            new(1, 0),   // Right
            new(0, 1),   // Up
            new(1, 1),   // Upper right
            new(-1, 1)   // Upper left
        };

        int count = 0;

        foreach (var pair in dots)
        {
            Vector2Int position = pair.Key;
            Dot dotA = pair.Value;

            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighborPosition = position + direction;

                if (!dots.TryGetValue(neighborPosition, out Dot dotB))
                    continue;

                Vector3 start = dotA.transform.position;
                Vector3 end = dotB.transform.position;

                Vector3 difference = end - start;
                float distance = difference.magnitude;

                Trajectory trajectory = (Trajectory)
                    PrefabUtility.InstantiatePrefab(
                        prefab, trajectoriesParent);

                trajectory.name =
                    $"Traj({position.x},{position.y})-({neighborPosition.x},{neighborPosition.y})";

                trajectory.transform.position = (start + end) / 2f;
                trajectory.transform.rotation =
                    Quaternion.FromToRotation(Vector3.up, difference.normalized);

                // Standard Unity capsule has a default height of 2.
                trajectory.transform.localScale = new Vector3(
                    25f, distance / 2.5f, 25f);

                trajectory.Initialize(dotA, dotB);
                trajectory.gameObject.SetActive(false);

                Undo.RegisterCreatedObjectUndo(
                    trajectory.gameObject, "Generate Trajectory");

                count++;
            }
        }

        EditorUtility.SetDirty(trajectoriesParent);
        Debug.Log($"Successfully generated {count} trajectories.");
    }
}