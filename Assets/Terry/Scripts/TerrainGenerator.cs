using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Terrain/Terrain Generator")]
[RequireComponent(typeof(Terrain))]
public class Engine : MonoBehaviour
{
    private TerrainData terrainData;
    private float[,] heights;
    private readonly List<HouseData> housesSoFar = new();
    private readonly HashSet<Vector2Int> roads = new();
    private readonly HashSet<Vector2Int> roadCoords = new();
    private readonly HashSet<Vector2Int> clusterObjectsCoords = new(); // local data
    
    private int terrainSize;
    private int terrainHeight;
    private int terrainResolution;
    private float heightConstraint;
    private Vector2 offset;
    private Octaves octaves;
    private SuppressionMode suppressionMode;
    private float suppressionThreshold;
    private float suppressionStrength;
    private ThermalErosionSettings thermalErosion;
    private HydraulicErosionSettings hydraulicErosion;
    private TexturingSettings texturingSettings;
    private TreesSettings treesSettings;
    private GrassSettings grassSettings;
    private HousesSettings housesSettings;
    private RoadsSettings roadsSettings;
    private ClustersSettings clustersSettings;
    private FogSettings fogSettings;
    private bool useBiomes;
    private int borderSharpness;
    private float diversityScale;
    private Biome forest;
    private Biome tundra;
    private Biome desert;
    private float worldX;
    private float worldZ; // recieved data

    internal bool isGenerated = false;

    public void Initialize(int chunkX, int chunkZ, Settings settings, bool isFirstInstantiation, int bufferSize, bool isChunking)
    {
        terrainSize = settings.terrainSize;
        terrainHeight = settings.terrainHeight;
        terrainResolution = (int)settings.terrainResolution;
        heightConstraint = settings.heightConstraint;
        offset = settings.offset;
        octaves = settings.layers;
        suppressionMode = settings.suppressionMode;
        suppressionThreshold = settings.suppressionThreshold;
        suppressionStrength = settings.suppressionStrength;
        thermalErosion = settings.thermalErosion;
        hydraulicErosion = settings.hydraulicErosion;
        texturingSettings = settings.texturingSettings;
        treesSettings = settings.treesSettings;
        grassSettings = settings.grassSettings;
        housesSettings = settings.housesSettings;
        roadsSettings = settings.roadsSettings;
        clustersSettings = settings.clustersSettings;
        fogSettings = settings.fogSettings;
        useBiomes = settings.useBiomes;
        borderSharpness = settings.borderSharpness;
        diversityScale = settings.diversityScale;
        forest = settings.forest;
        tundra = settings.tundra;
        desert = settings.desert; // copy settings

        const float PERLIN_OFFSET = 10_000f;
        worldX = chunkX * (terrainResolution - 1) + PERLIN_OFFSET + offset.x;
        worldZ = chunkZ * (terrainResolution - 1) + PERLIN_OFFSET + offset.y; // calculate world coordinates for this chunk's origin

        heights = new float[terrainResolution, terrainResolution];

        terrainData = GetComponent<Terrain>().terrainData;
        terrainData.heightmapResolution = terrainResolution;
        terrainData.alphamapResolution = terrainResolution;
        terrainData.size = new Vector3(terrainSize, terrainHeight, terrainSize); // terrain data setup

        StartCoroutine(GenerateTerrainCoroutine(isFirstInstantiation, bufferSize, isChunking));
    }

    IEnumerator GenerateTerrainCoroutine(bool isFirstInstantiation, int bufferSize, bool isChunking)
    {
        if (!isFirstInstantiation)
        {
            yield return StartCoroutine(GenerateHeightmapAsync(bufferSize)); // generate heightmap in chunks to avoid freezing
            yield return StartCoroutine(GenerateSplatmapAsync(bufferSize)); // the first few seconds might have a slightly lower FPS due to the generation,
            if (useBiomes || treesSettings.enableTrees) yield return StartCoroutine(PlaceTreesAsync(bufferSize)); // but the player won't see pop-in of terrain forming around them,
            if (useBiomes || grassSettings.enableGrass) yield return StartCoroutine(PlaceGrassAsync(bufferSize)); // which is more important for experience and performance in the long run
        }
        else
        {
            GenerateHeightMapInstant(isChunking); // this will cause the game to freeze until all operations are done,
            GenerateSplatmapInstant(); // but ensures the first chunk is fully ready immediately
            PlaceTreesInstant(); // which is important for player experience at game start (otherwise, the terrain would generate over several frames
            PlaceGrassInstant(); // and the player might see it forming around them, which causes problems and lowers FPS)
            isGenerated = true;
        }
    }

    public void ApplyThermalErosion(ThermalErosionMode erosionMode, int iterations, float talus, float erosionRate)
    {
        int size = heights.GetLength(0);
        float[,] nextHeights = heights;

        for (int iter = 0; iter < iterations; iter++)
        {
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    if (useBiomes && GetDominantBiome(GetBiomeWeights(worldX + x, worldZ + z)) != CurrentBiome.Plain)
                        continue;

                    float h = heights[x, z];
                    int lowerNeighborCount = 0;
                    float maxDiff = 0;
                    int targetX = x, targetZ = z;

                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            if (x + dx < 0 || x + dx >= size || z + dz < 0 || z + dz >= size)
                                continue;

                            float neighborHeight = heights[x + dx, z + dz];
                            float diff = h - neighborHeight;

                            if (diff > maxDiff)
                            {
                                maxDiff = diff;
                                targetX = x + dx;
                                targetZ = z + dz;
                            }

                            if (diff > talus)
                            {
                                lowerNeighborCount++;
                            }
                        }
                    }

                    if (maxDiff > talus && erosionMode == ThermalErosionMode.Classic)
                    {
                        float amountToMove = (maxDiff - talus) * erosionRate * 0.5f; // move half the excess because transferring 1 unit reduces the height difference by 2

                        nextHeights[x, z] -= amountToMove;
                        nextHeights[targetX, targetZ] += amountToMove;
                    }

                    else if (lowerNeighborCount > 0 && erosionMode == ThermalErosionMode.Rocky)
                    {
                        float totalAmountToMove = (maxDiff - talus) * erosionRate;
                        float amountPerNeighbor = totalAmountToMove / lowerNeighborCount;

                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dz = -1; dz <= 1; dz++)
                            {
                                if (dx == 0 && dz == 0) continue;
                                if (x + dx < 0 || x + dx >= size || z + dz < 0 || z + dz >= size)
                                    continue;

                                if (h - heights[x + dx, z + dz] > talus)
                                {
                                    nextHeights[x, z] -= amountPerNeighbor;
                                    nextHeights[x + dx, z + dz] += amountPerNeighbor;
                                }
                            }
                        }
                    }
                }
            }

            System.Array.Copy(nextHeights, heights, heights.Length); // Copy results back for the next iteration
        }
    }

    public void ApplyHydraulicErosion(int iterations, int maxLifetime, float inertia, float depositSpeed, float erodeSpeed)
    {
        int size = terrainResolution;
        float minSlope = 0.01f;
        float sedimentCapacity = 4f;
        float evaporateSpeed = 0.01f;
        float gravity = 4f;

        // brush
        List<Vector2Int> brushOffsets = new();
        List<float> brushWeights = new();

        int radius = 3;
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                int sqrDst = x * x + y * y; // in a circle (because it is a RADIUS)
                if (sqrDst <= radius * radius)
                {
                    float weight = 1 - Mathf.Sqrt(sqrDst) / radius;
                    brushOffsets.Add(new Vector2Int(x, y));
                    brushWeights.Add(weight);
                }
            }
        }

        // normalize weights
        float weightSum = 0;
        foreach (float w in brushWeights) weightSum += w;
        for (int i = 0; i < brushWeights.Count; i++)
            brushWeights[i] /= weightSum;

        for (int i = 0; i < iterations; i++) // main loop
        {
            float posX = Random.Range(0, size - 1);
            float posY = Random.Range(0, size - 1);

            if (useBiomes && GetDominantBiome(GetBiomeWeights(worldX + posX, worldZ + posY)) != CurrentBiome.Plain)
                continue;

            float dirX = 0, dirY = 0;
            float speed = 1, water = 1, sediment = 0;

            for (int lifetime = 0; lifetime < maxLifetime; lifetime++)
            {
                int nodeX = (int)posX;
                int nodeY = (int)posY;

                float x = posX - nodeX;
                float y = posY - nodeY;

                // bilinear interpolation
                float h00 = heights[nodeX, nodeY];
                float h10 = heights[nodeX + 1, nodeY];
                float h01 = heights[nodeX, nodeY + 1];
                float h11 = heights[nodeX + 1, nodeY + 1];

                float gradX = (h10 - h00) * (1 - y) + (h11 - h01) * y;
                float gradY = (h01 - h00) * (1 - x) + (h11 - h10) * x; // compute gradients

                float oldHeight = h00 * (1 - x) * (1 - y) +
                                  h10 * x * (1 - y) +
                                  h01 * (1 - x) * y +
                                  h11 * x * y;

                // old direction + slope (minus because movement is opposite the steeper slope)
                dirX = dirX * inertia - gradX * (1 - inertia);
                dirY = dirY * inertia - gradY * (1 - inertia);

                float len = Mathf.Sqrt(dirX * dirX + dirY * dirY);
                if (len != 0)
                {
                    dirX /= len;
                    dirY /= len;
                } // normalize
                else // if “stuck” pick a random direction
                {
                    dirX = (Random.value - 0.5f) * 2;
                    dirY = (Random.value - 0.5f) * 2; // (-1, 1) range
                }

                posX += dirX;
                posY += dirY;

                if (posX < 0 || posX >= size - 1 || posY < 0 || posY >= size - 1)
                    break;

                int newNodeX = (int)posX;
                int newNodeY = (int)posY;

                float newX = posX - newNodeX;
                float newY = posY - newNodeY;

                float newHeight =
                    heights[newNodeX, newNodeY] * (1 - newX) * (1 - newY) +
                    heights[newNodeX + 1, newNodeY] * newX * (1 - newY) +
                    heights[newNodeX, newNodeY + 1] * (1 - newX) * newY +
                    heights[newNodeX + 1, newNodeY + 1] * newX * newY;

                float deltaHeight = newHeight - oldHeight;
                float slope = Mathf.Sqrt(gradX * gradX + gradY * gradY);
                float capacity = (slope + minSlope) * speed * water * sedimentCapacity;

                if (sediment > capacity || deltaHeight > 0) // deposit
                {
                    float deposit = (deltaHeight > 0)
                        ? Mathf.Min(deltaHeight, sediment)
                        : (sediment - capacity) * depositSpeed;

                    sediment -= deposit;

                    for (int b = 0; b < brushOffsets.Count; b++)
                    {
                        int bx = nodeX + brushOffsets[b].x;
                        int by = nodeY + brushOffsets[b].y;

                        if (bx >= 0 && bx < size && by >= 0 && by < size)
                            heights[bx, by] += deposit * brushWeights[b];
                    }
                }
                else // erode
                {
                    float erodeAmount = (capacity - sediment) * erodeSpeed;

                    float maxErode = -deltaHeight;
                    if (erodeAmount > maxErode) erodeAmount = maxErode; // clamp so we don’t dig unrealistic pits

                    sediment += erodeAmount;

                    for (int b = 0; b < brushOffsets.Count; b++)
                    {
                        int bx = nodeX + brushOffsets[b].x;
                        int by = nodeY + brushOffsets[b].y;

                        if (bx >= 0 && bx < size && by >= 0 && by < size)
                            heights[bx, by] -= erodeAmount * brushWeights[b];
                    }
                }

                speed = Mathf.Sqrt(speed * speed + (-deltaHeight) * gravity);
                water *= 1 - evaporateSpeed;
            }
        }
    }

    float[,] GenerateFlatnessMap()
    {
        int size = heights.GetLength(0);
        float[,] flatnessMap = new float[size, size];

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float centerHeight = heights[x, y];
                float totalDifference = 0f;
                int sampleCount = 0;

                int radius = housesSettings.placementConditions.flatnessDetectionStrictness;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                            continue;

                        float neighborHeight = heights[nx, ny];
                        totalDifference += Mathf.Abs(centerHeight - neighborHeight);
                        sampleCount++;
                    }
                }

                float averageDifference = totalDifference / sampleCount;
                flatnessMap[x, y] = averageDifference;
            }
        }

        return flatnessMap;
    }

    void PlaceHouses()
    {
        int size = heights.GetLength(0);
        float[,] flatnessMap = GenerateFlatnessMap();

        // Find max value for normalization
        float maxValue = 0f;
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                if (flatnessMap[x, y] > maxValue)
                    maxValue = flatnessMap[x, y];
            }
        }

        // Normalize and find suitable house locations
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                flatnessMap[x, z] /= maxValue;
                flatnessMap[x, z] = 1f - flatnessMap[x, z];

                if (flatnessMap[x, z] > housesSettings.placementConditions.minimumFlatness && heights[z, x] > housesSettings.placementConditions.minHeight && heights[z, x] < housesSettings.placementConditions.maxHeight)
                {
                    bool tooClose = false;
                    foreach (var house in housesSoFar)
                    {
                        int distance = Random.Range(housesSettings.placementConditions.minDistance, housesSettings.placementConditions.maxDistance);
                        if (Vector2Int.Distance(new Vector2Int(z, x), house.Center) < distance)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose && Random.value <= housesSettings.placementConditions.density)
                    {
                        if (useBiomes && GetDominantBiome(GetBiomeWeights(worldX + x, worldZ + z)) != CurrentBiome.Plain)
                            continue;

                        // Instantiate
                        int randomIndex = Random.Range(0, housesSettings.housePrefabs.Length);
                        int radius = housesSettings.housesRadii[randomIndex];
                        if (x <= radius || z <= radius || x >= size - radius || z >= size - radius) // if too close to the edge of the terrain, seams appear visible when chunking
                            continue;

                        GameObject prefabToSpawn = housesSettings.housePrefabs[randomIndex];

                        float worldX2 = x * (terrainData.size.x / terrainResolution);
                        float worldZ2 = z * (terrainData.size.z / terrainResolution); // convert terrain coordinates to world coordinates (pixel*(world/pixel))

                        Vector3 spawnPosition = transform.position + new Vector3(worldX2, heights[z, x] * terrainHeight, worldZ2);
                        Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                        Instantiate(prefabToSpawn, spawnPosition, randomRotation, transform);

                        housesSoFar.Add(new HouseData { Center = new Vector2Int(z, x), Radius = radius });
                    }
                }
            }
        }

        // Carve out space for houses
        foreach (var house in housesSoFar)
        {
            float targetHeight = heights[house.Center.x, house.Center.y];

            for (int i = -house.Radius; i <= house.Radius; i++)
            {
                for (int j = -house.Radius; j <= house.Radius; j++)
                {
                    int nx = house.Center.x + i;
                    int ny = house.Center.y + j;
                    if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                        continue;

                    float dist = Vector2Int.Distance(new Vector2Int(nx, ny), house.Center);

                    if (dist < house.Radius)
                    {
                        float t = dist / house.Radius;
                        float influence = Mathf.Pow(1f - t, 1f - housesSettings.carvingStrength);
                        heights[nx, ny] = Mathf.Lerp(heights[nx, ny], targetHeight, influence);
                    }
                }
            }
        }
        if (roadsSettings.addRoads && housesSoFar.Count >= 2)
            GenerateRoads();
    }

    void GenerateRoads()
    {
        for (int i = 0; i < housesSoFar.Count - 1; i++)
        {
            if (Random.value >= roadsSettings.density)
                continue;

            HouseData from = housesSoFar[i];
            HouseData to = housesSoFar[Random.Range(i + 1, housesSoFar.Count)]; // random road network

            List<Vector2Int> road = FindRoad(GetRoadExit(from, to), GetRoadExit(to, from)); // run A*
            if (road == null)
                continue;

            List<Vector2> smoothRoad = SmoothRoad(road); // smooth turns
            CarveRoad(smoothRoad); // carve the road path
        }


        static Vector2Int GetRoadExit(HouseData from, HouseData to)
        {
            Vector2 dir = ((Vector2)(to.Center - from.Center)).normalized;

            return new Vector2Int(Mathf.RoundToInt(from.Center.x + dir.x * from.Radius), Mathf.RoundToInt(from.Center.y + dir.y * from.Radius));
        }

        List<Vector2Int> FindRoad(Vector2Int start, Vector2Int target)
        {
            Vector2Int[] dirs =
            {
                new(-1,-1),
                new( 0,-1),
                new( 1,-1),

                new(-1, 0),
                new( 1, 0),

                new(-1, 1),
                new( 0, 1),
                new( 1, 1)
            };
            List<RoadNode> open = new();
            HashSet<Vector2Int> closed = new();
            RoadNode startNode = new()
            {
                Position = start,
                GCost = 0,
                HCost = Vector2Int.Distance(start, target),
                direction = ((Vector2)(target - start)).normalized
            };

            open.Add(startNode);

            while (open.Count > 0)
            {
                RoadNode current = open[0];

                foreach (var node in open)
                {
                    if (node.FCost < current.FCost)
                        current = node;
                }

                if (current.Position == target)
                {
                    List<Vector2Int> road = new();

                    while (current != null)
                    {
                        road.Add(current.Position);
                        current = current.Parent;
                    }

                    road.Reverse();
                    return road;
                }

                open.Remove(current);
                closed.Add(current.Position);

                foreach (var dir in dirs)
                {
                    Vector2Int neighborPos = current.Position + dir;
                    if (neighborPos.x <= 10 || neighborPos.y <= 10 || neighborPos.x >= terrainResolution - 10 || neighborPos.y >= terrainResolution - 10)
                        continue;

                    if (closed.Contains(neighborPos))
                        continue;

                    float moveCost = current.GCost + GetRoadCost(neighborPos.x, neighborPos.y, (int)(Vector2.Angle(current.direction, neighborPos - current.Position) * 0.025f));

                    RoadNode neighbor = open.Find(n => n.Position == neighborPos);
                    if (neighbor == null)
                    {
                        neighbor = new RoadNode
                        {
                            Position = neighborPos,
                            GCost = moveCost,
                            HCost = Vector2Int.Distance(neighborPos, target),
                            Parent = current,
                            direction = ((Vector2)target - neighborPos).normalized
                        };

                        open.Add(neighbor);
                    }
                    else if (moveCost < neighbor.GCost)
                    {
                        neighbor.GCost = moveCost;
                        neighbor.Parent = current;
                    }
                }
            }

            Debug.Log("Road failed");
            return null;

            float GetRoadCost(int x, int z, int turnCost)
            {
                float cost = 1f;
                float slope = GetAveragedSlope(z, x);

                if (heights[z, x] < roadsSettings.minHeight)
                    cost += 1000f;
                if (heights[z, x] > roadsSettings.maxHeight)
                    cost += 100f;
                if (useBiomes && GetDominantBiome(GetBiomeWeights(worldX + x, worldZ + z)) != CurrentBiome.Plain)
                    cost += 1000f;
                if (roads.Contains(new Vector2Int(x, z)))
                    cost -= 50f;

                return cost + slope * 25f + GetSettlementInfluence(x, z) * 1000f + turnCost;
            }
        }

        List<Vector2> SmoothRoad(List<Vector2Int> road)
        {
            List<Vector2> smoothRoad = new();
            foreach (var p in road)
                smoothRoad.Add(p);

            for (int pass = 0; pass < roadsSettings.smoothingPasses; pass++)
            {
                for (int i = 1; i < smoothRoad.Count - 1; i++)
                {
                    Vector2 candidate = (smoothRoad[i - 1] + smoothRoad[i] + smoothRoad[i + 1]) / 3f;

                    if (GetSettlementInfluence(Mathf.RoundToInt(candidate.x), Mathf.RoundToInt(candidate.y)) > 0f)
                        continue;

                    if (heights[(int)candidate.y, (int)candidate.x] <= roadsSettings.minHeight)
                        continue;

                    smoothRoad[i] = candidate;
                }
            }

            return smoothRoad;
        }

        void CarveRoad(List<Vector2> road)
        {
            foreach (var point in road)
            {
                int x = Mathf.RoundToInt(point.x);
                int z = Mathf.RoundToInt(point.y);

                if (roads.Contains(new Vector2Int(x, z))) // don't recarve if merged with another road
                    continue;

                roads.Add(new Vector2Int(x, z));

                int roadRadius = roadsSettings.carvingRadius;
                for (int dx = -roadRadius; dx <= roadRadius; dx++)
                {
                    for (int dz = -roadRadius; dz <= roadRadius; dz++)
                    {
                        int nx = x + dz;
                        int nz = z + dx;

                        if (nx < 0 || nz < 0 || nx >= terrainResolution || nz >= terrainResolution)
                            continue;

                        float dist = Mathf.Sqrt(dz * dz + dx * dx);
                        if (dist > roadRadius)
                            continue;

                        roadCoords.Add(new Vector2Int(nx, nz));

                        float carveAmount = roadsSettings.carvingStrength;
                        float t = 1f - dist / roadRadius;
                        heights[nx, nz] -= carveAmount * t;
                    }
                }
            }
        }
    }

    void PlaceClusters()
    {
        int size = heights.GetLength(0);

        List<Vector2Int> clusters = new();
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                if (Random.value < clustersSettings.placementConditions.density && heights[z, x] > clustersSettings.placementConditions.minHeight 
                    && heights[z, x] < clustersSettings.placementConditions.maxHeight && GetSettlementInfluence(x, z) == 0f)
                {
                    if (useBiomes && GetDominantBiome(GetBiomeWeights(worldX + x, worldZ + z)) != CurrentBiome.Plain)
                        continue;

                    bool tooClose = false;
                    foreach (var cluster in clusters)
                    {
                        int distance = Random.Range(clustersSettings.placementConditions.minDistance, clustersSettings.placementConditions.maxDistance);
                        if (Vector2Int.Distance(new Vector2Int(x, z), cluster) < distance)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose)
                        continue;

                    clusters.Add(new Vector2Int(x, z));

                    int clusterRadius = Random.Range(clustersSettings.minClusterRadius, clustersSettings.maxClusterRadius);
                    int objectCount = Random.Range(clustersSettings.minObjectCount, clustersSettings.maxObjectCount);

                    List<Vector2Int> objects = new();
                    for (int i = 0; i < objectCount; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(0f, clusterRadius);

                        int x2 = Mathf.RoundToInt(x + Mathf.Cos(angle) * dist);
                        int z2 = Mathf.RoundToInt(z + Mathf.Sin(angle) * dist);

                        if (x2 < 0 || z2 < 0 || x2 >= size || z2 >= size)
                            continue;

                        if (GetSettlementInfluence(z2, x2) > 0.1f || roadCoords.Contains(new Vector2Int(z2, x2)) || objects.Contains(new Vector2Int(x2, z2)))
                            continue;

                        objects.Add(new Vector2Int(x2, z2));

                        int radius = clustersSettings.clusterObjectsRadii;
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            for (int dz = -radius; dz <= radius; dz++)
                            {
                                if (Vector2Int.Distance(new Vector2Int(x2, z2), new Vector2Int(x2 + dx, z2 + dz)) <= radius)
                                {
                                    if (x2 + dx < 0 || z2 + dz < 0 || x2 + dx >= size || z2 + dz >= size)
                                        continue;

                                    clusterObjectsCoords.Add(new Vector2Int(x2 + dx, z2 + dz));
                                }
                            }
                        }

                        // Instantiate
                        int randomIndex = Random.Range(0, clustersSettings.clusterObjects.Length);
                        GameObject prefabToSpawn = clustersSettings.clusterObjects[randomIndex];

                        float worldX2 = x2 * (terrainData.size.x / terrainResolution);
                        float worldZ2 = z2 * (terrainData.size.z / terrainResolution); // convert terrain coordinates to world coordinates (pixel*(world/pixel))

                        Vector3 spawnPosition = transform.position + new Vector3(worldX2, heights[z2, x2] * terrainHeight, worldZ2);
                        Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                        Instantiate(prefabToSpawn, spawnPosition, randomRotation, transform);
                    }
                }
            }
        }
    }

    void PlaceFog()
    {
        int size = heights.GetLength(0);
        List<Vector2Int> fog = new();

        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                if (Random.value < fogSettings.placementConditions.density && heights[z, x] > fogSettings.placementConditions.minHeight && heights[z, x] < fogSettings.placementConditions.maxHeight && x > 20 && z > 20 && x < size - 20 && z < size - 20)
                {
                    if (useBiomes)
                    {
                        CurrentBiome dominantBiome = GetDominantBiome(GetBiomeWeights(worldX + x, worldZ + z));
                        if (dominantBiome == CurrentBiome.Plain && !fogSettings.plains)
                            continue;
                        if (dominantBiome == CurrentBiome.Desert && !fogSettings.desert)
                            continue;
                        if (dominantBiome == CurrentBiome.Forest && !fogSettings.forest)
                            continue;
                        if (dominantBiome == CurrentBiome.Tundra && !fogSettings.tundra)
                            continue;
                    } // fog supports biomes too

                    bool tooClose = false;
                    foreach (var f in fog)
                    {
                        if (Vector2Int.Distance(new Vector2Int(x, z), f) < fogSettings.placementConditions.minDistance)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose)
                        continue;

                    fog.Add(new Vector2Int(x, z));

                    // Instantiate
                    int randomIndex = Random.Range(0, fogSettings.fogPrefabs.Length);
                    GameObject prefabToSpawn = fogSettings.fogPrefabs[randomIndex];
                    float worldX2 = x * (terrainData.size.x / terrainResolution);
                    float worldZ2 = z * (terrainData.size.z / terrainResolution); // convert terrain coordinates to world coordinates (pixel*(world/pixel))
                    Vector3 spawnPosition = transform.position + new Vector3(worldX2, heights[z, x] * terrainHeight, worldZ2);
                    Quaternion randomRotation = Quaternion.Euler(fogSettings.fogMode == FogMode.Horizontal ? 90 : 0, Random.Range(0f, 360f), 0);
                    Instantiate(prefabToSpawn, spawnPosition, randomRotation, transform);
                }
            }
        }
    }

    void GenerateHeightMapInstant(bool isChunking)
    {
        for (int x = 0; x < terrainResolution; x++)
            for (int z = 0; z < terrainResolution; z++)
                heights[z, x] = GetHeight(worldX + x, worldZ + z);

        if (!isChunking && thermalErosion.useThermalErosion && !hydraulicErosion.useHydraulicErosion)
            ApplyThermalErosion(thermalErosion.thermalErosionMode, thermalErosion.erosionIterations, thermalErosion.reposeThreshold, thermalErosion.erosionStrength);
        if (!isChunking && hydraulicErosion.useHydraulicErosion && !thermalErosion.useThermalErosion)
            ApplyHydraulicErosion(hydraulicErosion.erosionIterations, hydraulicErosion.maxLifetime, hydraulicErosion.inertia, hydraulicErosion.depositSpeed, hydraulicErosion.erodeSpeed);

        if (housesSettings.addHouses && housesSettings.housePrefabs.Length == housesSettings.housesRadii.Length && housesSettings.housePrefabs.Length != 0)
            PlaceHouses();
        if (clustersSettings.addClusters && clustersSettings.clusterObjects.Length != 0)
            PlaceClusters();
        if (fogSettings.addFog && fogSettings.fogPrefabs.Length != 0)
            PlaceFog();

        terrainData.SetHeights(0, 0, heights);
    }

    void GenerateSplatmapInstant()
    {
        float[,,] splatmap = new float[terrainResolution, terrainResolution, 4];

        for (int x = 0; x < terrainResolution; x++)
            for (int z = 0; z < terrainResolution; z++)
                GetTexture(ref splatmap, x, z);

        terrainData.SetAlphamaps(0, 0, splatmap);
    }

    void PlaceTreesInstant()
    {
        List<TreeInstance> trees = new();

        for (int x = 0; x < terrainResolution; x += 15)
        {
            for (int z = 0; z < terrainResolution; z += 15)
            {
                TreeInstance? tree = GetTree(x + Random.Range(0, 10), z + Random.Range(0, 10));
                if (tree != null)
                    trees.Add(tree.Value);
            }
        }
        terrainData.treeInstances = trees.ToArray();
    }

    void PlaceGrassInstant()
    {
        int res = terrainData.detailResolution;

        int[,] grassMap = new int[res, res];
        int[,] grassMap2 = new int[res, res];
        int[,] grassMap3 = new int[res, res];

        for (int x = 0; x < res; x++)
        {
            for (int z = 0; z < res; z++)
            {
                Vector3 grassData = GetGrass(x, z);
                grassMap[z, x] = (int)grassData.x;
                grassMap2[z, x] = (int)grassData.y;
                grassMap3[z, x] = (int)grassData.z;
            }
        }
        terrainData.SetDetailLayer(0, 0, 0, grassMap);
        terrainData.SetDetailLayer(0, 0, 1, grassMap2);
        terrainData.SetDetailLayer(0, 0, 2, grassMap3);
    }

    private IEnumerator GenerateHeightmapAsync(int bufferSize)
    {
        int chunkSize = bufferSize;
        for (int startX = 0; startX < terrainResolution; startX += chunkSize)
        {
            int endX = Mathf.Min(startX + chunkSize, terrainResolution); // handle last chunk which may be smaller than chunkSize
            for (int x = startX; x < endX; x++)
                for (int z = 0; z < terrainResolution; z++)
                    heights[z, x] = GetHeight(worldX + x, worldZ + z);

            yield return null;
        }

        if (housesSettings.addHouses && housesSettings.housePrefabs.Length == housesSettings.housesRadii.Length && housesSettings.housePrefabs.Length != 0)
            PlaceHouses();

        for (int slice = 0; slice < terrainResolution; slice += chunkSize)
        {
            int endRow = Mathf.Min(chunkSize, terrainResolution - slice); // handle last slice which may be smaller than chunkSize
            float[,] sliceArray = new float[endRow, terrainResolution];

            for (int row = 0; row < endRow; row++) // current slice
                for (int col = 0; col < terrainResolution; col++) // each column in slice
                    sliceArray[row, col] = heights[slice + row, col]; // map from full heightmap to slice (note the slice + rowInSlice for rows, vs col for columns)

            terrainData.SetHeights(0, slice, sliceArray);
            yield return null;
        }

        if (clustersSettings.addClusters && clustersSettings.clusterObjects.Length != 0)
            PlaceClusters();
        if (fogSettings.addFog && fogSettings.fogPrefabs.Length != 0)
            PlaceFog();
    }

    private IEnumerator GenerateSplatmapAsync(int bufferSize)
    {
        float[,,] splatmap = new float[terrainResolution, terrainResolution, 4];

        int chunkSize = bufferSize;
        for (int startX = 0; startX < terrainResolution; startX += chunkSize)
        {
            int endX = Mathf.Min(startX + chunkSize, terrainResolution); // handle last chunk which may be smaller than chunkSize
            for (int x = startX; x < endX; x++)
                for (int z = 0; z < terrainResolution; z++)
                    GetTexture(ref splatmap, x, z);

            yield return null;
        }

        for (int slice = 0; slice < terrainResolution; slice += chunkSize)
        {
            int endRow = Mathf.Min(chunkSize, terrainResolution - slice); // handle last slice which may be smaller than chunkSize
            float[,,] sliceArray = new float[endRow, terrainResolution, 4];

            for (int row = 0; row < endRow; row++) // current slice
                for (int col = 0; col < terrainResolution; col++) // each column in slice
                    for (int l = 0; l < 4; l++) // each layer
                        sliceArray[row, col, l] = splatmap[slice + row, col, l]; // map from full splatmap to slice

            terrainData.SetAlphamaps(0, slice, sliceArray);
            yield return null;
        }

        if (!treesSettings.enableTrees && !grassSettings.enableGrass)
            isGenerated = true; // if no trees or grass, we are done after this step
    }

    IEnumerator PlaceTreesAsync(int bufferSize)
    {
        List<TreeInstance> trees = new();

        int chunkSize = bufferSize;
        for (int startX = 0; startX < terrainResolution; startX += chunkSize)
        {
            int endX = Mathf.Min(startX + chunkSize, terrainResolution); // handle last chunk which may be smaller than chunkSize
            for (int x = startX; x < endX; x += 15)
            {
                for (int z = 0; z < terrainResolution; z += 15)
                {
                    TreeInstance? tree = GetTree(x + Random.Range(0, 10), z + Random.Range(0, 10));
                    if (tree != null)
                        trees.Add(tree.Value);
                }
            }
            yield return null;
        }
        terrainData.treeInstances = trees.ToArray();

        if (!grassSettings.enableGrass)
            isGenerated = true; // if no grass, we are done after this step
    }

    IEnumerator PlaceGrassAsync(int bufferSize)
    {
        int detailResolution = terrainData.detailResolution;

        int[,] grassMap = new int[detailResolution, detailResolution];
        int[,] grassMap2 = new int[detailResolution, detailResolution];
        int[,] grassMap3 = new int[detailResolution, detailResolution];

        int chunkSize = bufferSize;
        for (int startX = 0; startX < detailResolution; startX += chunkSize)
        {
            int endX = Mathf.Min(startX + chunkSize, detailResolution); // handle last chunk which may be smaller than chunkSize
            for (int x = startX; x < endX; x++)
            {
                for (int z = 0; z < detailResolution; z++)
                {
                    Vector3 grassData = GetGrass(x, z);
                    grassMap[z, x] = (int)grassData.x;
                    grassMap2[z, x] = (int)grassData.y;
                    grassMap3[z, x] = (int)grassData.z;
                }
            }
            yield return null;
        }

        terrainData.SetDetailLayer(0, 0, 0, grassMap);
        yield return null;
        terrainData.SetDetailLayer(0, 0, 1, grassMap2);
        yield return null;
        terrainData.SetDetailLayer(0, 0, 2, grassMap3);

        isGenerated = true; // we are done after this step
    }

    float GetHeight(float worldX, float worldZ)
    {
        if (!useBiomes)
        {
            float height = GetPlainHeight(); // get height based on combined layers
            return Mathf.Clamp01(height); // clamp
        }
        else
        {
            BiomeWeights bw = GetBiomeWeights(worldX, worldZ);
            float plainsH = 0f, desertH = 0f, forestH = 0f, tundraH = 0f;

            if (bw.plains > 0.01f)
            {
                plainsH = GetPlainHeight();
            }

            if (bw.forest > 0.01f)
            {
                float baseShape = 0f;
                float hills = 0f;

                if (forest.layers.baseShape.enable)
                    baseShape = Mathf.PerlinNoise(worldX * forest.layers.baseShape.scale1, worldZ * forest.layers.baseShape.scale2) * forest.layers.baseShape.weight;
                if (forest.layers.hills.enable)
                    hills = Mathf.PerlinNoise(worldX * forest.layers.hills.scale1, worldZ * forest.layers.hills.scale2) * forest.layers.hills.weight;

                float details = GetDetails((baseShape + hills) * heightConstraint, forest, true);

                forestH = (baseShape + hills + details) * heightConstraint;
                forestH = ApplySuppression(forestH, suppressionThreshold, suppressionStrength);
            }

            if (bw.tundra > 0.01f)
            {
                float baseShape = 0f;
                float hills = 0f;

                if (tundra.layers.baseShape.enable)
                    baseShape = Mathf.PerlinNoise(worldX * tundra.layers.baseShape.scale1, worldZ * tundra.layers.baseShape.scale2) * tundra.layers.baseShape.weight;
                if (tundra.layers.hills.enable)
                    hills = Mathf.PerlinNoise(worldX * tundra.layers.hills.scale1, worldZ * tundra.layers.hills.scale2) * tundra.layers.hills.weight;

                float details = GetDetails((baseShape + hills) * heightConstraint, tundra, false);

                tundraH = (baseShape + hills + details) * heightConstraint;
                tundraH = ApplySuppression(tundraH, suppressionThreshold, suppressionStrength);
            }

            if (bw.desert > 0.01f)
            {
                float baseShape = 0f;
                float hills = 0f;

                if (desert.layers.baseShape.enable)
                    baseShape = Mathf.PerlinNoise(worldX * desert.layers.baseShape.scale1, worldZ * desert.layers.baseShape.scale2) * desert.layers.baseShape.weight + 0.25f; // reduce random lakes (desert specific)
                if (desert.layers.hills.enable)
                    hills = Mathf.PerlinNoise(worldX * desert.layers.hills.scale1, worldZ * desert.layers.hills.scale2) * desert.layers.hills.weight;

                float details = GetDetails((baseShape + hills) * heightConstraint, desert, true);

                desertH = (baseShape + hills + details) * heightConstraint;
                desertH = ApplySuppression(desertH, suppressionThreshold, suppressionStrength);
            }

            float finalHeight = Mathf.Max(plainsH, 0f) * bw.plains + Mathf.Max(tundraH, 0f) * bw.tundra + Mathf.Max(forestH, 0f) * bw.forest + Mathf.Max(desertH, 0f) * bw.desert;
            return Mathf.Clamp01(finalHeight);
        }

        float GetPlainHeight()
        {
            float currentBaseShape = 0f;
            float currentHills = 0f;

            // perlin(x*scale, z*scale)*weight
            // weights generally add up to 1.0f - exceeding 1.0f is fine, unless the final height (* heightConstraint)
            // is > 1.0f which is clamped and leads to flattening
            if (octaves.baseShape.enable) currentBaseShape = Mathf.PerlinNoise(worldX * octaves.baseShape.scale1, worldZ * octaves.baseShape.scale2) * octaves.baseShape.weight;
            if (octaves.hills.enable) currentHills = Mathf.PerlinNoise(worldX * octaves.hills.scale1, worldZ * octaves.hills.scale2) * octaves.hills.weight;

            float currentDetails = GetDetails((currentBaseShape + currentHills) * heightConstraint, null, true);

            float height = (currentBaseShape + currentHills + currentDetails) * heightConstraint; // combine layers and apply constraint
            return ApplySuppression(height, suppressionThreshold, suppressionStrength);
        }

        float GetDetails(float heightSoFar, Biome biome, bool useMask)
        {
            Octaves octaves1;
            if (biome != null)
                octaves1 = biome.layers;
            else
                octaves1 = octaves;

            float ridges1 = 0f;
            float details1 = 0f;

            if (octaves1.details.enable)
            {
                details1 = Mathf.PerlinNoise(worldX * octaves1.details.scale1, worldZ * octaves1.details.scale2);

                float weight;
                if (octaves1.details.useDynamicWeight)
                    weight = Mathf.InverseLerp(0f, heightConstraint, heightSoFar) / 15;
                else
                    weight = octaves1.details.weight;

                details1 *= weight;

                if (octaves1.details.spiraledDetails)
                {
                    float scale = Mathf.InverseLerp(0f, 0.5f, heightSoFar) / 60;
                    details1 = Mathf.PerlinNoise(worldX * scale, worldZ * scale) * octaves1.details.weight;
                }
            }

            if (octaves1.ridges.enable)
                ridges1 = GetRidgedNoise(worldX, worldZ, heightSoFar, octaves1.ridges);

            if (octaves1.details.enable && octaves1.ridges.enable && useMask) // apply a mask to ridges so they only appear in some areas to create more variety
            {
                float ridgeMask = Mathf.PerlinNoise(worldX * 0.006f, worldZ * 0.006f); // Very slow variation
                ridgeMask = Mathf.Pow(ridgeMask, 2.5f);
                ridgeMask = Mathf.InverseLerp(0.1f, 0.5f, ridgeMask);
                ridges1 *= ridgeMask; // Apply mask
            }
            ridges1 = Mathf.Max(ridges1, 0f); // Prevent negative ridge values which can cause "black hole"-like formations

            float dunes1 = 0f;
            Dunes dunesSettings = octaves1.dunes;
            if (dunesSettings.enable)
            {
                Vector2 windDir = new Vector2(1f, 0.3f).normalized;
                Vector2 perpDir = new(-windDir.y, windDir.x);
                float u = worldX * windDir.x + worldZ * windDir.y;
                float v = worldX * perpDir.x + worldZ * perpDir.y;
                float baseShape1 = Mathf.PerlinNoise(u * dunesSettings.length, v * dunesSettings.width);
                float ridge = 1f - Mathf.Abs(baseShape1 * 2f - 1f);
                ridge = Mathf.Pow(ridge, dunesSettings.duneRidgeSharpness);
                ridge *= baseShape1;

                dunes1 = Mathf.Clamp01(baseShape1 * 0.6f + ridge * 0.4f);
            }

            return details1 + ridges1 + dunes1;
        }
    }

    void GetTexture(ref float[,,] splatmap, int x, int z)
    {
        float h = heights[z, x];
        float slope = GetAveragedSlope(x, z);

        // Plains
        float plainsSnow;
        if (texturingSettings.snowMinHeightMin == texturingSettings.snowMaxHeightMin && texturingSettings.snowMinHeightMax == texturingSettings.snowMaxHeightMax)
            plainsSnow = 0f;
        else
            plainsSnow = Mathf.InverseLerp(Random.Range(texturingSettings.snowMinHeightMin, texturingSettings.snowMinHeightMax),
                Random.Range(texturingSettings.snowMaxHeightMin, texturingSettings.snowMaxHeightMax), h);
        float plainsRock = Mathf.InverseLerp(texturingSettings.rockMinSlope, texturingSettings.rockMaxSlope, slope);
        float plainsSand = Mathf.Pow(Mathf.InverseLerp(texturingSettings.sandMaxHeight, texturingSettings.sandMinHeight, h), 0.15f);
        float plainsGrass = Mathf.Clamp01(1f - plainsSnow - plainsRock - plainsSand);

        // Forest
        float forestSnow;
        if (forest.texturingSettings.snowMinHeightMin == forest.texturingSettings.snowMaxHeightMin && forest.texturingSettings.snowMinHeightMax == forest.texturingSettings.snowMaxHeightMax)
            forestSnow = 0f;
        else
            forestSnow = Mathf.InverseLerp(Random.Range(forest.texturingSettings.snowMinHeightMin, forest.texturingSettings.snowMinHeightMax),
                Random.Range(forest.texturingSettings.snowMaxHeightMin, forest.texturingSettings.snowMaxHeightMax), h);
        float forestRock = Mathf.InverseLerp(forest.texturingSettings.rockMinSlope, forest.texturingSettings.rockMaxSlope, slope);
        float forestSand = Mathf.Pow(Mathf.InverseLerp(forest.texturingSettings.sandMaxHeight, forest.texturingSettings.sandMinHeight, h), 0.15f);
        float forestGrass = Mathf.Clamp01(1f - forestSnow - forestRock - forestSand);
        
        // Tundra
        float tundraRock = Mathf.InverseLerp(tundra.texturingSettings.rockMinSlope, tundra.texturingSettings.rockMaxSlope, slope);
        float tundraSnow;
        if (tundra.texturingSettings.snowMinHeightMin == tundra.texturingSettings.snowMaxHeightMin && tundra.texturingSettings.snowMinHeightMax == tundra.texturingSettings.snowMaxHeightMax)
            tundraSnow = 0f;
        else
            tundraSnow = Mathf.Clamp01(Mathf.InverseLerp(Random.Range(tundra.texturingSettings.snowMinHeightMin, tundra.texturingSettings.snowMinHeightMax),
                Random.Range(tundra.texturingSettings.snowMaxHeightMin, tundra.texturingSettings.snowMaxHeightMax), h) - tundraRock); // expose rock on very steep slopes (tundra specific)
        float tundraSand = Mathf.Pow(Mathf.InverseLerp(tundra.texturingSettings.sandMaxHeight, tundra.texturingSettings.sandMinHeight, h), 0.15f);
        float tundraGrass = Mathf.Clamp01(1f - tundraSnow - tundraRock - tundraSand);

        // Desert
        float desertSnow;
        if (desert.texturingSettings.snowMinHeightMin == desert.texturingSettings.snowMaxHeightMin && desert.texturingSettings.snowMinHeightMax == desert.texturingSettings.snowMaxHeightMax)
            desertSnow = 0f;
        else
            desertSnow = Mathf.InverseLerp(Random.Range(desert.texturingSettings.snowMinHeightMin, desert.texturingSettings.snowMinHeightMax),
                Random.Range(desert.texturingSettings.snowMaxHeightMin, desert.texturingSettings.snowMaxHeightMax), h);
        float desertRock = Mathf.InverseLerp(desert.texturingSettings.rockMinSlope, desert.texturingSettings.rockMaxSlope, slope);
        float desertSand = Mathf.Pow(Mathf.InverseLerp(desert.texturingSettings.sandMaxHeight, desert.texturingSettings.sandMinHeight, h), 0.15f);
        float desertGrass = Mathf.Clamp01(1f - desertSnow - desertRock - desertSand);

        BiomeWeights bw;
        if (!useBiomes)
            bw = new BiomeWeights { plains = 1f };
        else
            bw = GetBiomeWeights(worldX + x, worldZ + z);

        float grass = plainsGrass * bw.plains + forestGrass * bw.forest + tundraGrass * bw.tundra + desertGrass * bw.desert;
        float rock = plainsRock * bw.plains + forestRock * bw.forest + tundraRock * bw.tundra + desertRock * bw.desert;
        float snow = plainsSnow * bw.plains + forestSnow * bw.forest + tundraSnow * bw.tundra + desertSnow * bw.desert;
        float sand = plainsSand * bw.plains + forestSand * bw.forest + tundraSand * bw.tundra + desertSand * bw.desert; // blend

        if (housesSettings.addHouses && housesSettings.textureIndex >= 0)
        {
            float influence = GetSettlementInfluence(z, x);
            if (influence > 0)
            {
                influence = Mathf.Clamp01(GetSettlementInfluence(z, x));
                if (!housesSettings.blendHouseTexture)
                    influence = 1f;

                switch (housesSettings.textureIndex)
                {
                    case 0:
                        grass = influence;
                        rock *= 1f - grass;
                        snow *= 1f - grass;
                        sand *= 1f - grass;
                        break;
                    case 1:
                        rock = influence;
                        grass *= 1f - rock;
                        snow *= 1f - rock;
                        sand *= 1f - rock;
                        break;
                    case 2:
                        snow = influence;
                        grass *= 1f - snow;
                        rock *= 1f - snow;
                        sand *= 1f - snow;
                        break;
                    case 3:
                        sand = influence;
                        grass *= 1f - sand;
                        rock *= 1f - sand;
                        snow *= 1f - sand;
                        break;
                }
            }
        }

        if (roadsSettings.addRoads && housesSettings.addHouses && roadsSettings.textureIndex >= 0 && roadCoords.Contains(new Vector2Int(z, x)))
        {
            grass = 0f; rock = 0f; snow = 0f; sand = 0f;
            if (roadsSettings.textureIndex == 0) grass = 1f;
            else if (roadsSettings.textureIndex == 1) rock = 1f;
            else if (roadsSettings.textureIndex == 2) snow = 1f;
            else if (roadsSettings.textureIndex == 3) sand = 1f;
        }

        float sum = snow + rock + grass + sand;
        if (sum > 0f) { snow /= sum; rock /= sum; grass /= sum; sand /= sum; } // normalize

        splatmap[z, x, 0] = grass;
        splatmap[z, x, 1] = rock;
        splatmap[z, x, 2] = snow;
        splatmap[z, x, 3] = sand;
    }

    TreeInstance? GetTree(int x, int z)
    {
        float normX = x / (float)(terrainResolution - 1);
        float normZ = z / (float)(terrainResolution - 1);
        float h = terrainData.GetInterpolatedHeight(normX, normZ) / terrainData.size.y;
        float slope = terrainData.GetSteepness(normX, normZ);

        TreesSettings pickedTrees;
        float densityMultiplier = 1f;
        int prototypeStart = 0, prototypeCount = treesSettings.prototypeCount;

        if (!useBiomes)
        {
            pickedTrees = treesSettings;
        }
        else
        {
            BiomeWeights bw = GetBiomeWeights(worldX + x, worldZ + z);
            CurrentBiome dominant = GetDominantBiome(bw);

            pickedTrees = dominant switch
            {
                CurrentBiome.Forest => forest.treesSettings,
                CurrentBiome.Tundra => tundra.treesSettings,
                CurrentBiome.Desert => desert.treesSettings,
                _ => treesSettings // plains
            };

            (prototypeStart, prototypeCount) = dominant switch
            {
                CurrentBiome.Forest => (0, forest.treesSettings.prototypeCount),
                CurrentBiome.Tundra => (forest.treesSettings.prototypeCount, tundra.treesSettings.prototypeCount),
                CurrentBiome.Desert => (forest.treesSettings.prototypeCount + tundra.treesSettings.prototypeCount, desert.treesSettings.prototypeCount),
                _ => (0, treesSettings.prototypeCount) // plains
            };

            float dominantWeight = dominant switch
            {
                CurrentBiome.Forest => bw.forest,
                CurrentBiome.Tundra => bw.tundra,
                CurrentBiome.Desert => bw.desert,
                _ => bw.plains // plains
            };

            densityMultiplier = Mathf.InverseLerp(0.7f, 1f, dominantWeight); // trees become more dense gradually
        }

        float settlementInfluence = GetSettlementInfluence(z, x);
        if (settlementInfluence > 0f)
            densityMultiplier = 0f; // no trees in settlements
        if (roadCoords.Contains(new Vector2Int(z, x)))
            densityMultiplier = 0f; // no trees on roads
        if (clusterObjectsCoords.Contains(new Vector2Int(x, z)))
            densityMultiplier = 0f; // no trees on cluster objects

        Conditions c = pickedTrees.conditions;
        if (!pickedTrees.enableTrees || h < c.minHeight || h > c.maxHeight || slope > c.slopeThreshold)
            return null;
        if (Random.value >= pickedTrees.density * densityMultiplier)
            return null;

        return new TreeInstance
        {
            prototypeIndex = Random.Range(prototypeStart, prototypeStart + prototypeCount),
            position = new Vector3(normX, h, normZ),
            widthScale = Random.Range(0.8f, 1.2f),
            heightScale = Random.Range(0.8f, 1.2f)
        }; // tree setup
    }

    Vector3 GetGrass(int x, int z)
    {
        int detailResolution = terrainData.detailResolution;
        float normX = x / (float)(detailResolution - 1);
        float normZ = z / (float)(detailResolution - 1);

        // Map detail pixel → heightmap pixel
        int hx = Mathf.Clamp(Mathf.RoundToInt(normX * (terrainResolution - 1)), 0, terrainResolution - 1);
        int hz = Mathf.Clamp(Mathf.RoundToInt(normZ * (terrainResolution - 1)), 0, terrainResolution - 1);
        float h = heights[hz, hx];
        float slope = GetAveragedSlope(hx, hz);

        int grass1 = 0, grass2 = 0, grass3 = 0;

        CurrentBiome dominant = CurrentBiome.Plain;
        if (useBiomes)
        {
            BiomeWeights bw = GetBiomeWeights(worldX + x, worldZ + z);
            dominant = GetDominantBiome(bw);
        }

        switch (dominant)
        {
            case CurrentBiome.Plain:
                if (!grassSettings.enableGrass)
                    break;
                grass1 = CheckForGrass(grassSettings.grassLayer1);
                grass2 = CheckForGrass(grassSettings.grassLayer2);
                grass3 = CheckForGrass(grassSettings.grassLayer3);
                break;
            case CurrentBiome.Forest:
                if (!forest.grassSettings.enableGrass)
                    break;
                grass1 = CheckForGrass(forest.grassSettings.grassLayer1);
                grass2 = CheckForGrass(forest.grassSettings.grassLayer2);
                grass3 = CheckForGrass(forest.grassSettings.grassLayer3);
                break;
            case CurrentBiome.Tundra:
                if (!tundra.grassSettings.enableGrass)
                    break;
                grass1 = CheckForGrass(tundra.grassSettings.grassLayer1);
                grass2 = CheckForGrass(tundra.grassSettings.grassLayer2);
                grass3 = CheckForGrass(tundra.grassSettings.grassLayer3);
                break;
            case CurrentBiome.Desert: // usually no grass
                if (!desert.grassSettings.enableGrass)
                    break;
                grass1 = CheckForGrass(desert.grassSettings.grassLayer1);
                grass2 = CheckForGrass(desert.grassSettings.grassLayer2);
                grass3 = CheckForGrass(desert.grassSettings.grassLayer3);
                break;
        }

        return new Vector3(grass1, grass2, grass3);

        int CheckForGrass(GrassLayer layer)
        {
            if (!layer.enable || h < layer.conditions.minHeight || h > layer.conditions.maxHeight || slope > layer.conditions.slopeThreshold)
                return 0;

            float densityModifier;
            float settlementInfluence = GetSettlementInfluence(hz, hx);
            if (settlementInfluence > 0.3f)
                return 0;
            else
                densityModifier = Mathf.Pow(1f - settlementInfluence, 2); // no grass deep inside settlement radii

            if (roadCoords.Contains(new Vector2Int(hz, hx)))
                return 0; // no grass on roads

            if (clusterObjectsCoords.Contains(new Vector2Int(hx, hz)))
                return 0; // no grass in cluster object radii

            if (layer.useDynamicDensity)
                return (int)((1f - Mathf.InverseLerp(layer.conditions.minHeight, layer.conditions.maxHeight, h)) * layer.densityMax * densityModifier);

            return (int)(Random.Range(layer.densityMin, layer.densityMax) * densityModifier);
        }
    }

    float GetAveragedSlope(int x, int z)
    {
        float hC = GetSmoothedHeight(x, z);
        float hX = GetSmoothedHeight(x + 1, z);
        float hZ = GetSmoothedHeight(x, z + 1);

        return (Mathf.Abs(hC - hX) + Mathf.Abs(hC - hZ)) * terrainHeight * 10f; // Convert deltas to world units by multiplying with terrain height and scaling factor


        float GetSmoothedHeight(int x, int z)
        {
            float sum = 0f;
            int count = 0;

            // 3x3 neighborhood
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    int nx = x + dx;
                    int nz = z + dz;

                    if (nx < 0 || nx >= terrainResolution || nz < 0 || nz >= terrainResolution)
                        continue;

                    sum += heights[nz, nx];
                    count++;
                }
            }
            return sum / count; // get average
        }
    }

    float ApplySuppression(float height, float threshold, float strength)
    {
        if (height >= threshold || suppressionMode == SuppressionMode.Off)
            return height;

        float belowAmount = 1f - (height / threshold); // (0 = at threshold, 1 = at zero)
        float suppressionFactor = Mathf.Pow(belowAmount, GetExponent()) * strength;
        float normalizedHeight = height / threshold;
        float suppressed = normalizedHeight * threshold * Mathf.Clamp01(1f - suppressionFactor);

        return suppressed;


        float GetExponent()
        {
            return suppressionMode switch
            {
                SuppressionMode.Natural => 2.0f, // ease-out (smooth curve - suppression is gentler near threshold)
                SuppressionMode.Linear => 1.0f, // neutral (slight smooth terracing)
                SuppressionMode.Terraced => 0.5f, // ease-in (terracing - suppression is more aggressive near threshold)
                _ => 2.0f,
            };
        }
    }

    float GetRidgedNoise(float worldX, float worldZ, float heightSoFar, Ridges ridges)
    {
        float ridgeNoise1 = Mathf.PerlinNoise(worldX * ridges.primaryRidges.scale, worldZ * ridges.primaryRidges.scale);
        ridgeNoise1 = 1f - Mathf.Abs(ridgeNoise1 * 2f - 1f); // Invert and create ridge
        ridgeNoise1 = Mathf.Pow(ridgeNoise1, ridges.primaryRidges.sharpness); // Sharpen the ridge

        float ridgeNoise2 = Mathf.PerlinNoise(worldX * ridges.secondaryRidges.scale, worldZ * ridges.secondaryRidges.scale);
        ridgeNoise2 = 1f - Mathf.Abs(ridgeNoise2 * 2f - 1f); // Invert and create ridge
        ridgeNoise2 = Mathf.Pow(ridgeNoise2, ridges.secondaryRidges.sharpness); // Sharpen the ridge

        ridgeNoise1 = Mathf.Max(ridgeNoise1, 0f);
        ridgeNoise2 = Mathf.Max(ridgeNoise2, 0f); // Prevent "black hole"-like formations caused by negative values

        float finalRidges = ridgeNoise1 * ridges.primaryRidges.dominance + ridgeNoise2 * ridges.secondaryRidges.dominance;

        float ridgeWeight = Mathf.InverseLerp(ridges.minHeight, ridges.peakHeight, heightSoFar); // Ridges appear on slopes/peaks
        finalRidges *= ridgeWeight * ridges.ridgeIntensity; // Scale ridge intensity
        finalRidges *= Mathf.PerlinNoise(worldX * ridges.diversityScale, worldZ * ridges.diversityScale); // diversity (some places clusters of ridges, some places none)
        return finalRidges;
    }

    float GetSettlementInfluence(int x, int y)
    {
        if (!housesSettings.addHouses)
            return 0f;

        float maxInfluence = 0f;
        foreach (var house in housesSoFar)
        {
            float dist = Vector2Int.Distance(
                new Vector2Int(x, y),
                house.Center);

            if (dist >= house.Radius)
                continue;

            float t = dist / house.Radius;
            float influence = 1f - t;

            maxInfluence = Mathf.Max(maxInfluence, influence);
        }

        return maxInfluence;
    }

    BiomeWeights GetBiomeWeights(float worldX, float worldZ)
    {
        Vector2 climate = SampleClimate(worldX, worldZ);
        Vector2 point = new(climate.x, climate.y);

        Vector2 plainsCenter = new(0.4f, 0.4f); // cold + dry
        Vector2 tundraCenter = new(0.4f, 0.6f); // cold + wet
        Vector2 forestCenter = new(0.6f, 0.6f); // hot + wet
        Vector2 desertCenter = new(0.6f, 0.4f); // hot + dry

        BiomeWeights w;
        w.plains = Mathf.Clamp01(1f - Vector2.Distance(point, plainsCenter));
        w.tundra = tundra.enable ? Mathf.Clamp01(1f - Vector2.Distance(point, tundraCenter)) : 0f;
        w.forest = forest.enable ? Mathf.Clamp01(1f - Vector2.Distance(point, forestCenter)) : 0f;
        w.desert = desert.enable ? Mathf.Clamp01(1f - Vector2.Distance(point, desertCenter)) : 0f;

        float sharpness = borderSharpness; // raise for harder borders, lower for softer blending
        w.plains = Mathf.Pow(w.plains, sharpness);
        w.tundra = Mathf.Pow(w.tundra, sharpness);
        w.forest = Mathf.Pow(w.forest, sharpness);
        w.desert = Mathf.Pow(w.desert, sharpness);

        float sum = w.desert + w.forest + w.tundra + w.plains;
        if (sum > 0f) { w.desert /= sum; w.forest /= sum; w.tundra /= sum; w.plains /= sum; } // normalize

        return w;

        Vector2 SampleClimate(float worldX, float worldZ)
        {
            // Very large scale → slow variation across world
            float temperature = Mathf.PerlinNoise(worldX * diversityScale, worldZ * diversityScale);

            float moisture = Mathf.PerlinNoise(
                (worldX + 5000f) * diversityScale,
                (worldZ + 5000f) * diversityScale
            );

            return new Vector2(temperature, moisture);
        }
    }

    CurrentBiome GetDominantBiome(BiomeWeights bw)
    {
        if (bw.desert >= bw.forest && bw.desert >= bw.tundra && bw.desert >= bw.plains)
            return CurrentBiome.Desert;
        if (bw.forest >= bw.desert && bw.forest >= bw.tundra && bw.forest >= bw.plains)
            return CurrentBiome.Forest;
        if (bw.tundra >= bw.desert && bw.tundra >= bw.forest && bw.tundra >= bw.plains)
            return CurrentBiome.Tundra;
        return CurrentBiome.Plain;
    }

    struct BiomeWeights
    {
        internal float plains;
        internal float tundra;
        internal float forest;
        internal float desert;
    }

    class HouseData
    {
        public Vector2Int Center;
        public int Radius;
    }

    class RoadNode
    {
        public Vector2Int Position;
        public float GCost;
        public float HCost;
        public RoadNode Parent;
        public Vector2 direction;

        public float FCost => GCost + HCost;
    }
}