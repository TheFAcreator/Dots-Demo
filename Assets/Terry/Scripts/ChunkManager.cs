using System.Collections.Generic;
using UnityEngine;

[AddComponentMenu("Terrain/Chunk Manager")]
[DisallowMultipleComponent]
public class Core : MonoBehaviour
{
    public Transform player;
    public string terrainTag = "Terry Terrain";
    [ReadOnlyIf("player", null, true)]
    public Vector3 playerPosition = new(300, 200, 300);

    [Space(15)]
    [ReadOnlyIf("player", null, true)]
    [ReadOnlyIf("terrainTag", "Terry Terrain", false)]
    public Settings terrainSettings;

    [Header("Procedural Generation")]
    [ReadOnlyIf("player", null, true)]
    [ReadOnlyIf("terrainTag", "Terry Terrain", false)]
    public ChunkingSettings chunkingSettings;
    [Header("Water Placement")]
    [ReadOnlyIf("terrainTag", "Terry Terrain", false)]
    public WaterSettings waterSettings;

    private readonly Dictionary<Vector2Int, GameObject> cachedChunks = new();
    private readonly Dictionary<Vector2Int, GameObject> activeChunks = new();
    private Vector2Int currentPlayerChunk;
    private Vector3 playerPos = new();

    void Start()
    {
        if (!RunChecks())
            return;

        playerPos.x = player.position.x - playerPosition.x;
        playerPos.y = player.position.y - playerPosition.y;
        playerPos.z = player.position.z - playerPosition.z;

        terrainSettings.offset.x = terrainSettings.randomSeed ? Random.Range(0, 10_000) : terrainSettings.offset.x;
        terrainSettings.offset.y = terrainSettings.randomSeed ? Random.Range(0, 10_000) : terrainSettings.offset.y;

        GameObject existingTerrain = GameObject.FindWithTag(terrainTag);

        if (chunkingSettings.useChunkedGeneration)
        {
            if (chunkingSettings.chunkPrefab == null)
            {
                Debug.LogError("Chunk Prefab is not assigned in Chunking Settings.");
                return;
            }

            if (existingTerrain != null)
                Destroy(existingTerrain);

            currentPlayerChunk = GetChunkCoordinates(player.position);
            UpdateChunks(true);
            PositionWater(false);
        }
        else
        {
            if (existingTerrain != null)
            {
                Engine existingGenerator = existingTerrain.GetComponent<Engine>();
                existingGenerator.Initialize(0, 0, terrainSettings, true, chunkingSettings.bufferSize, false);
                PositionWater(true);
            }
            else
            {
                if (chunkingSettings.chunkPrefab == null)
                {
                    Debug.LogError("Chunk Prefab is not assigned in Chunking Settings.");
                    return;
                }

                GameObject chunkObj = Instantiate(chunkingSettings.chunkPrefab, new Vector3(playerPos.x, playerPos.y, playerPos.z), Quaternion.identity, transform);
                Engine generator = chunkObj.GetComponent<Engine>();
                generator.Initialize(0, 0, terrainSettings, true, chunkingSettings.bufferSize, false);
                PositionWater(false);
            }
        }
    }

    void Update()
    {
        if (!chunkingSettings.useChunkedGeneration)
            return;

        Vector2Int playerChunk = GetChunkCoordinates(player.position);

        if (playerChunk != currentPlayerChunk)
        {
            currentPlayerChunk = playerChunk;
            UpdateChunks(false);
            PositionWater(false);
        }
    }

    Vector2Int GetChunkCoordinates(Vector3 worldPosition)
    {
        int chunkX = Mathf.FloorToInt((worldPosition.x - playerPos.x) / terrainSettings.terrainSize);
        int chunkZ = Mathf.FloorToInt((worldPosition.z - playerPos.z) / terrainSettings.terrainSize); // Convert world position to chunk coordinates
        return new Vector2Int(chunkX, chunkZ);
    }

    void UpdateChunks(bool isFirstInstantiation)
    {
        // Determine which chunks should exist
        HashSet<Vector2Int> requiredChunks = new();
        for (int xOffset = -chunkingSettings.viewDistance; xOffset <= chunkingSettings.viewDistance; xOffset++)
        {
            for (int zOffset = -chunkingSettings.viewDistance; zOffset <= chunkingSettings.viewDistance; zOffset++)
            {
                Vector2Int chunkCoord = new(currentPlayerChunk.x + xOffset, currentPlayerChunk.y + zOffset);
                requiredChunks.Add(chunkCoord);
            }
        }

        // Destroy chunks that are out of range
        List<Vector2Int> toRemove = new();
        foreach (var kvp in activeChunks)
        {
            if (!requiredChunks.Contains(kvp.Key))
                toRemove.Add(kvp.Key);
        }

        foreach (var key in toRemove)
        {
            GameObject obj = activeChunks[key];
            obj.SetActive(false);
            activeChunks.Remove(key);

            if (cachedChunks.Count >= chunkingSettings.maxCachedChunks && chunkingSettings.maxCachedChunks > 0)
                RemoveFarthestChunk();

            if (chunkingSettings.maxCachedChunks > 0)
                cachedChunks[key] = obj;
        }

        // Create new chunks that are in range but don't exist yet
        foreach (var chunkCoord in requiredChunks)
        {
            if (!activeChunks.ContainsKey(chunkCoord))
            {
                CreateChunk(chunkCoord.x, chunkCoord.y, isFirstInstantiation);
            }
        }
        ConnectNeighbors();
    }

    void RemoveFarthestChunk()
    {
        Vector2Int farthest = GetFarthestCachedChunk();
        GameObject evicted = cachedChunks[farthest];
        Destroy(evicted);
        cachedChunks.Remove(farthest);

        Vector2Int GetFarthestCachedChunk()
        {
            Vector2Int farthest = Vector2Int.zero;
            float maxDist = 0;
            foreach (var coord in cachedChunks.Keys)
            {
                float dist = Vector2Int.Distance(coord, currentPlayerChunk);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    farthest = coord;
                }
            }
            return farthest;
        }
    }

    void CreateChunk(int chunkX, int chunkZ, bool isFirstInstantiation)
    {
        Vector2Int coords = new(chunkX, chunkZ);
        GameObject chunkObj;
        bool fromCache = false;

        if (chunkingSettings.maxCachedChunks > 0 && cachedChunks.TryGetValue(coords, out GameObject cachedChunk))
        {
            chunkObj = cachedChunk;
            cachedChunks.Remove(coords);
            chunkObj.SetActive(true);
            fromCache = true;
        }
        else
        {
            chunkObj = Instantiate(chunkingSettings.chunkPrefab, transform);

            Terrain terrain = chunkObj.GetComponent<Terrain>();
            TerrainData terrainData = Instantiate(terrain.terrainData);
            terrain.terrainData = terrainData;
            chunkObj.GetComponent<TerrainCollider>().terrainData = terrainData; // create unique TerrainData for this chunk to allow independent modification
        }

        if (!fromCache)
        {
            chunkObj.transform.position = new Vector3(playerPos.x + chunkX * terrainSettings.terrainSize, playerPos.y, playerPos.z + chunkZ * terrainSettings.terrainSize);
            chunkObj.name = $"Chunk ({chunkX}, {chunkZ})";
        }

        Engine chunk = chunkObj.GetComponent<Engine>();
        if (!fromCache || !chunk.isGenerated)
            chunk.Initialize(chunkX, chunkZ, terrainSettings, isFirstInstantiation, chunkingSettings.bufferSize, true);

        activeChunks[new Vector2Int(chunkX, chunkZ)] = chunkObj;
    }

    void ConnectNeighbors()
    {
        foreach (var kvp in activeChunks)
        {
            Vector2Int coord = kvp.Key;
            Terrain terrain = kvp.Value.GetComponent<Terrain>();

            Terrain left = GetTerrain(coord + Vector2Int.left);
            Terrain right = GetTerrain(coord + Vector2Int.right);
            Terrain top = GetTerrain(coord + Vector2Int.up);
            Terrain bottom = GetTerrain(coord + Vector2Int.down);

            terrain.SetNeighbors(left, top, right, bottom);
        }
    }

    Terrain GetTerrain(Vector2Int coord)
    {
        if (activeChunks.TryGetValue(coord, out GameObject chunk))
            return chunk.GetComponent<Terrain>();

        return null;
    }

    void PositionWater(bool doesChunkAlreadyExist)
    {
        if(!waterSettings.addWater || waterSettings.waterPrefab == null)
            return;

        float x = currentPlayerChunk.x * terrainSettings.terrainSize + terrainSettings.terrainSize / 2f;
        float y = waterSettings.waterHeight * terrainSettings.terrainHeight;
        float z = currentPlayerChunk.y * terrainSettings.terrainSize + terrainSettings.terrainSize / 2f; // position water object at the center of the chunk the player is currently onto

        if (!doesChunkAlreadyExist)
        {
            x += playerPos.x;
            y += playerPos.y;
            z += playerPos.z;
        }

        GameObject waterObj = GameObject.FindWithTag("Terry Water");
        if (waterObj == null)
        {
            if (waterSettings.waterPrefab == null)
            {
                Debug.LogError("Water Prefab is not assigned in Water Settings.");
                return;
            }

            waterObj = Instantiate(waterSettings.waterPrefab, new Vector3(x, y, z), Quaternion.identity);
            waterObj.tag = "Terry Water";
            waterObj.SetActive(true);
        }
        else
        {
            waterObj.transform.position = new Vector3(x, y, z);
        }
    }

    bool RunChecks()
    {
        if (terrainSettings.terrainSize == 0)
        {
            Debug.LogError("Terrain Size is set to 0. Please set a valid terrain size (0>) in the Terrain Settings.");
            return false;
        }

        if (terrainSettings.terrainHeight == 0)
        {
            Debug.LogError("Terrain Height is set to 0. Please set a valid terrain height (0>) in the Terrain Settings.");
            return false;
        }

        if (terrainSettings.heightConstraint == 0)
        {
            Debug.LogError("Height Constraint is set to 0. Please set a valid height constraint (0>) in the Terrain Settings.");
            return false;
        }

        return true;
    }
}

[System.Serializable]
public class Settings
{
    [Header("General")]
    public int terrainSize = 1000;
    public int terrainHeight = 500; // size
    public Resolution terrainResolution = Resolution.Medium; // resolution
    public float heightConstraint = 0.3f; // height constraint
    public bool randomSeed = false;
    [HideIf("randomSeed", true)]
    public Vector2 offset = new Vector2(0, 0); // offset
    
    [Header("Layers (Octaves)")]
    public Octaves layers = new(
        new(true, 0.005f, 0.005f, 0.4f), new(true, 0.002f, 0.002f, 1.8f), new(true, 0.03f, 0.07f, false, 0.05f, false), // octave defaults
        new(false, new(0.015f, 2, 0.7f), new(0.03f, 1.5f, 0.3f), 0.1f, 0.3f, 0.6f, 0.01f), // ridges defaults
        new(false, 0.01f, 0.0005f, 5)); // dunes defaults;
    
    [Header("Suppression")]
    public SuppressionMode suppressionMode = SuppressionMode.Linear;
    [Range(0, 1)] public float suppressionThreshold = 0.2f;
    public float suppressionStrength = 2f;
    
    [Header("Erosion")]
    public ThermalErosionSettings thermalErosion = new(false, ThermalErosionMode.Classic, 40, 0.001f, 0.3f);
    public HydraulicErosionSettings hydraulicErosion = new(false, 250000, 30, 0.3f, 0.3f, 0.3f); // erosion defaults
    
    [Header("Textures (Splatmaps)")]
    public TexturingSettings texturingSettings = new(0.3f, 0.4f, 0.45f, 0.45f, 7.5f, 20f, 0f, 0.21f); // texturing defaults
    
    [Header("Trees & Grass (Vegetation)")]
    public TreesSettings treesSettings = new(true, 0.6f, 4, new(30, 0.21f, 0.3f));
    public GrassSettings grassSettings = new(true, new(true, false, 30, 60, new(10, 0.2f, 0.25f)), new(true, false, 20, 60, new(10, 0, 0.18f)), new(true, true, 0, 50, new(5, 0.21f, 0.25f))); // vegetation defaults
    
    [Header("Extras (Realism)")]
    public HousesSettings housesSettings = new(false, null, null, 0.6f, new(5, 0.9f, 0.22f, 0.25f, 120, 140, 0.1f), 3, true);
    public RoadsSettings roadsSettings = new(false, 0.1f, 0.21f, 0.25f, 3, 4, 0.0015f, 1);
    public ClustersSettings clustersSettings = new(false, null, 10, 30, 3, 10, 10, new(0.2f, 0.3f, 50, 80, 0.0001f)); 
    public FogSettings fogSettings = new(false, false, false, false, false, null, FogMode.Horizontal, new(0.205f, 0.3f, 100, 0.3f)); // extras defaults
    
    [Header("Biomes (Diversity)")]
    public bool useBiomes = false;
    [ReadOnlyIf("useBiomes", false, true)]
    public int borderSharpness = 10;
    [ReadOnlyIf("useBiomes", false, true)]
    public float diversityScale = 0.0002f;
    [ReadOnlyIf("useBiomes", false, true)]
    public Biome tundra = new(true,
        new(
            new(true, 0.004f, 0.004f, 0.5f), new(true, 0.003f, 0.003f, 1f), new(false, 0.08f, 0.08f, false, 0.05f, false), // octave defaults
            new(true, new(0.015f, 2, 0.7f), new(0.03f, 1.5f, 0.3f), 0.05f, 0.3f, 0.6f, 0.01f), // ridges defaults
            new(false, 0, 0, 0)), // no dunes
        new(0f, 0.25f, 0.35f, 0.35f, 25f, 40f, 0f, 0f), // texturing defaults
        new(false, 0.4f, 2, new(20, 0.21f, 0.5f)), // trees defaults
        new(true, new(true, true, 0, 30, new(15, 0.2f, 0.23f)), new(true, false, 10, 50, new(15, 0, 0.18f)), new(true, false, 20, 40, new(10, 0.22f, 0.24f)))); // grass defaults
    [ReadOnlyIf("useBiomes", false, true)]
    public Biome forest = new(true,
        new(
            new(true, 0.005f, 0.005f, 0.7f), new(true, 0.002f, 0.002f, 1f), new(true, 0.08f, 0.08f, true, 1f, false), // octave defaults
            new(false, new(0.2f, 1.5f, 0.7f), new(0.4f, 1f, 0.3f), 0.1f, 0.4f, 0.4f, 0.03f), // ridges defaults
            new(false, 0, 0, 0)), // no dunes
        new(0.25f, 0.35f, 0.45f, 0.45f, 15f, 25f, 0f, 0.21f), // texturing defaults
        new(true, 0.85f, 2, new(40, 0.21f, 1f)), // trees defaults
        new(true, new(true, true, 20, 60, new(10, 0.2f, 0.5f)), new(true, false, 20, 40, new(10, 0, 0.18f)), new(true, false, 0, 30, new(20, 0.22f, 0.25f)))); // grass defaults
    [ReadOnlyIf("useBiomes", false, true)]
    public Biome desert = new(true,
        new(
            new(true, 0.004f, 0.004f, 0.8f), new(false, 0, 0, 0), new(true, 0.01f, 0.05f, false, 0.04f, false), // octave defaults
            new(false, new(0, 0, 0), new(0, 0, 0), 0, 0, 0, 0), // no ridges
            new(true, 0.005f, 0.0005f, 3)), // dunes defaults
        new(0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f), // texturing defaults
        new(true, 0.01f, 1, new(40, 0.21f, 1f)), // trees defaults
        new(false, new(false, false, 0, 10, new(10, 0.2f, 0.23f)), new(false, false, 0, 10, new(10, 0, 0.18f)), new(true, false, 0, 5, new(0, 0.2f, 0.4f)))); // grass defaults
}

[System.Serializable]
public class ChunkingSettings
{
    public bool useChunkedGeneration = false;
    [ReadOnlyIf("useChunkedGeneration", false, true)]
    public GameObject chunkPrefab;
    [ReadOnlyIf("useChunkedGeneration", false, true)]
    public int viewDistance = 1;
    [ReadOnlyIf("useChunkedGeneration", false, true)]
    public int bufferSize = 16;
    [ReadOnlyIf("useChunkedGeneration", false, true)]
    public int maxCachedChunks = 20;
}

[System.Serializable]
public class WaterSettings
{
    public bool addWater = true;
    [ReadOnlyIf("addWater", false, true)]
    [Range(0f, 1f)]
    public float waterHeight = 0.19f;
    [ReadOnlyIf("addWater", false, true)]
    public GameObject waterPrefab = null;
}

[System.Serializable]
public enum Resolution
{
    Low = 513,
    Medium = 1025,
    High = 2049,
}