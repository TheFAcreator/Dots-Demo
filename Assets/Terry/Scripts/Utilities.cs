using UnityEngine;

[System.Serializable]
public class Octaves
{
    public Layer baseShape;
    public Layer hills;
    public DetailsLayer details;
    public Ridges ridges;
    public Dunes dunes;

    public Octaves(Layer baseShape, Layer hills, DetailsLayer details, Ridges ridges, Dunes dunes)
    {
        this.baseShape = baseShape;
        this.hills = hills;
        this.details = details;
        this.ridges = ridges;
        this.dunes = dunes;
    }
}

[System.Serializable]
public class Layer
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public float scale1;
    [ReadOnlyIf("enable", false, true)]
    public float scale2;
    [ReadOnlyIf("enable", false, true)]
    public float weight;

    public Layer(bool enable, float scale1, float scale2, float weight)
    {
        this.enable = enable;
        this.scale1 = scale1;
        this.scale2 = scale2;
        this.weight = weight;
    }
}

[System.Serializable]
public class DetailsLayer
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public float scale1;
    [ReadOnlyIf("enable", false, true)]
    public float scale2;
    [ReadOnlyIf("enable", false, true)]
    public bool useDynamicWeight;
    [HideIf("useDynamicWeight", true)]
    [ReadOnlyIf("enable", false, true)]
    public float weight;
    [ReadOnlyIf("enable", false, true)]
    public bool spiraledDetails;

    public DetailsLayer(bool enable, float scale1, float scale2, bool useDynamicWeight, float weight, bool spiraledDetails)
    {
        this.enable = enable;
        this.scale1 = scale1;
        this.scale2 = scale2;
        this.useDynamicWeight = useDynamicWeight;
        this.weight = weight;
        this.spiraledDetails = spiraledDetails;
    }
}

[System.Serializable]
public class Dunes
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public float width;
    [ReadOnlyIf("enable", false, true)]
    public float length;
    [ReadOnlyIf("enable", false, true)]
    public float duneRidgeSharpness;

    public Dunes(bool enable, float width, float length, float duneRidgeSharpness)
    {
        this.enable = enable;
        this.width = width;
        this.length = length;
        this.duneRidgeSharpness = duneRidgeSharpness;
    }
}

[System.Serializable]
public class Ridges
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public RidgeLayer primaryRidges;
    [ReadOnlyIf("enable", false, true)]
    public RidgeLayer secondaryRidges;
    [ReadOnlyIf("enable", false, true)]
    [Range(0, 1)]
    public float minHeight;
    [ReadOnlyIf("enable", false, true)]
    [Range(0, 1)]
    public float peakHeight;
    [ReadOnlyIf("enable", false, true)]
    public float ridgeIntensity;
    [ReadOnlyIf("enable", false, true)]
    public float diversityScale;

    public Ridges(bool enable, RidgeLayer primaryRidges, RidgeLayer secondaryRidges, float minHeight, float peakHeight, float ridgeIntensity, float diversityScale)
    {
        this.enable = enable;
        this.primaryRidges = primaryRidges;
        this.secondaryRidges = secondaryRidges;
        this.minHeight = minHeight;
        this.peakHeight = peakHeight;
        this.ridgeIntensity = ridgeIntensity;
        this.diversityScale = diversityScale;
    }
}

[System.Serializable]
public class RidgeLayer
{
    public float scale;
    public float sharpness;
    public float dominance;

    public RidgeLayer(float scale, float sharpness, float dominance)
    {
        this.scale = scale;
        this.sharpness = sharpness;
        this.dominance = dominance;
    }
}

[System.Serializable]
public class TexturingSettings
{
    public float snowMinHeightMin;
    public float snowMinHeightMax;
    public float snowMaxHeightMin;
    public float snowMaxHeightMax;
    public float rockMinSlope;
    public float rockMaxSlope;
    public float sandMinHeight;
    public float sandMaxHeight;

    public TexturingSettings(float snowMinHeightMin, float snowMinHeightMax, float snowMaxHeightMin, float snowMaxHeightMax, float rockMinSlope, float rockMaxSlope, float sandMinHeight, float sandMaxHeight)
    {
        this.snowMinHeightMin = snowMinHeightMin;
        this.snowMinHeightMax = snowMinHeightMax;
        this.snowMaxHeightMin = snowMaxHeightMin;
        this.snowMaxHeightMax = snowMaxHeightMax;
        this.rockMinSlope = rockMinSlope;
        this.rockMaxSlope = rockMaxSlope;
        this.sandMinHeight = sandMinHeight;
        this.sandMaxHeight = sandMaxHeight;
    }
}

[System.Serializable]
public class TreesSettings
{
    public bool enableTrees;
    [ReadOnlyIf("enableTrees", false, true)]
    [Range(0, 1)]
    public float density;
    [ReadOnlyIf("enableTrees", false, true)]
    public int prototypeCount;
    [ReadOnlyIf("enableTrees", false, true)]
    public Conditions conditions;

    public TreesSettings(bool enableTrees, float density, int prototypeCount, Conditions conditions)
    {
        this.enableTrees = enableTrees;
        this.density = density;
        this.prototypeCount = prototypeCount;
        this.conditions = conditions;
    }
}

[System.Serializable]
public class GrassSettings
{
    public bool enableGrass;
    [ReadOnlyIf("enableGrass", false, true)]
    public GrassLayer grassLayer1;
    [ReadOnlyIf("enableGrass", false, true)]
    public GrassLayer grassLayer2;
    [ReadOnlyIf("enableGrass", false, true)]
    public GrassLayer grassLayer3;

    public GrassSettings(bool enableGrass, GrassLayer grassLayer1, GrassLayer grassLayer2, GrassLayer grassLayer3)
    {
        this.enableGrass = enableGrass;
        this.grassLayer1 = grassLayer1;
        this.grassLayer2 = grassLayer2;
        this.grassLayer3 = grassLayer3;
    }

}

[System.Serializable]
public class GrassLayer
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public bool useDynamicDensity;
    [ReadOnlyIf("enable", false, true)]
    [Range(0, 100)]
    public int densityMin;
    [ReadOnlyIf("enable", false, true)]
    [Range(0, 100)]
    public int densityMax;
    [ReadOnlyIf("enable", false, true)]
    public Conditions conditions;

    public GrassLayer(bool enable, bool useDynamicDensity, int densityMin, int densityMax, Conditions conditions)
    {
        this.enable = enable;
        this.useDynamicDensity = useDynamicDensity;
        this.densityMin = densityMin;
        this.densityMax = densityMax;
        this.conditions = conditions;
    }
}

[System.Serializable]
public class Conditions
{
    public int slopeThreshold;
    [Range(0, 1)]
    public float minHeight;
    [Range(0, 1)]
    public float maxHeight;

    public Conditions(int slopeThreshold, float minHeight, float maxHeight)
    {
        this.slopeThreshold = slopeThreshold;
        this.minHeight = minHeight;
        this.maxHeight = maxHeight;
    }
}

[System.Serializable]
public class Biome
{
    public bool enable;
    [ReadOnlyIf("enable", false, true)]
    public Octaves layers;
    [ReadOnlyIf("enable", false, true)]
    public TexturingSettings texturingSettings;
    [ReadOnlyIf("enable", false, true)]
    public TreesSettings treesSettings;
    [ReadOnlyIf("enable", false, true)]
    public GrassSettings grassSettings;

    public Biome(bool enable, Octaves layers, TexturingSettings texturingSettings, TreesSettings treesSettings, GrassSettings grassSettings)
    {
        this.enable = enable;
        this.layers = layers;
        this.texturingSettings = texturingSettings;
        this.treesSettings = treesSettings;
        this.grassSettings = grassSettings;
    }
}

[System.Serializable]
public class ThermalErosionSettings
{
    public bool useThermalErosion;
    [ReadOnlyIf("useThermalErosion", false, true)]
    public ThermalErosionMode thermalErosionMode;
    [ReadOnlyIf("useThermalErosion", false, true)]
    public int erosionIterations;
    [ReadOnlyIf("useThermalErosion", false, true)]
    public float reposeThreshold;
    [ReadOnlyIf("useThermalErosion", false, true)]
    public float erosionStrength;

    public ThermalErosionSettings(bool useThermalErosion, ThermalErosionMode thermalErosionMode, int erosionIterations, float reposeThreshold, float erosionStrength)
    {
        this.useThermalErosion = useThermalErosion;
        this.thermalErosionMode = thermalErosionMode;
        this.erosionIterations = erosionIterations;
        this.reposeThreshold = reposeThreshold;
        this.erosionStrength = erosionStrength;
    }
}

[System.Serializable]
public class HydraulicErosionSettings
{
    public bool useHydraulicErosion;
    [ReadOnlyIf("useHydraulicErosion", false, true)]
    public int erosionIterations;
    [ReadOnlyIf("useHydraulicErosion", false, true)]
    public int maxLifetime;
    [ReadOnlyIf("useHydraulicErosion", false, true)]
    public float inertia;
    [ReadOnlyIf("useHydraulicErosion", false, true)]
    public float depositSpeed;
    [ReadOnlyIf("useHydraulicErosion", false, true)]
    public float erodeSpeed;

    public HydraulicErosionSettings(bool useHydraulicErosion, int erosionIterations, int maxLifetime, float inertia, float depositSpeed, float erodeSpeed)
    {
        this.useHydraulicErosion = useHydraulicErosion;
        this.erosionIterations = erosionIterations;
        this.maxLifetime = maxLifetime;
        this.inertia = inertia;
        this.depositSpeed = depositSpeed;
        this.erodeSpeed = erodeSpeed;
    }
}

[System.Serializable]
public class HousesSettings
{
    public bool addHouses;
    public GameObject[] housePrefabs;
    public int[] housesRadii;
    [ReadOnlyIf("addHouses", false, true)]
    [Range(0, 1)]
    public float carvingStrength;
    [ReadOnlyIf("addHouses", false, true)]
    public HousesConditions placementConditions;
    [ReadOnlyIf("addHouses", false, true)]
    [Range(-1, 3)]
    public int textureIndex;
    [ReadOnlyIf("addHouses", false, true)]
    public bool blendHouseTexture;

    public HousesSettings(bool addHouses, GameObject[] housePrefabs, int[] housesRadii, float carvingStrength, HousesConditions placementConditions, int textureIndex, bool blendHouseTexture)
    {
        this.addHouses = addHouses;
        this.housePrefabs = housePrefabs;
        this.housesRadii = housesRadii;
        this.carvingStrength = carvingStrength;
        this.placementConditions = placementConditions;
        this.textureIndex = textureIndex;
        this.blendHouseTexture = blendHouseTexture;
    }
}

[System.Serializable]
public class HousesConditions
{
    [Range(1, 10)]
    public int flatnessDetectionStrictness;
    [Range(0, 1)]
    public float minimumFlatness;
    [Range(0, 1)]
    public float minHeight;
    [Range(0, 1)]
    public float maxHeight;
    public int minDistance;
    public int maxDistance;
    [Range(0, 1)]
    public float density;

    public HousesConditions(int flatnessDetectionStrictness, float minimumFlatness, float minHeight, float maxHeight, int minDistance, int maxDistance, float density)
    {
        this.flatnessDetectionStrictness = flatnessDetectionStrictness;
        this.minimumFlatness = minimumFlatness;
        this.minHeight = minHeight;
        this.maxHeight = maxHeight;
        this.minDistance = minDistance;
        this.maxDistance = maxDistance;
        this.density = density;
    }
}

[System.Serializable]
public class RoadsSettings
{
    public bool addRoads;
    [ReadOnlyIf("addRoads", false, true)]
    [Range(0, 1)]
    public float density;
    [ReadOnlyIf("addRoads", false, true)]
    [Range(0, 1)]
    public float minHeight;
    [ReadOnlyIf("addRoads", false, true)]
    [Range(0, 1)]
    public float maxHeight;
    [ReadOnlyIf("addRoads", false, true)]
    public int smoothingPasses;
    [ReadOnlyIf("addRoads", false, true)]
    public int carvingRadius;
    [ReadOnlyIf("addRoads", false, true)]
    public float carvingStrength;
    [ReadOnlyIf("addRoads", false, true)]
    [Range(-1, 3)]
    public int textureIndex;

    public RoadsSettings(bool addRoads, float density, float minHeight, float maxHeight, int smoothingPasses, int carvingRadius, float carvingStrength, int textureIndex    )
    {
        this.addRoads = addRoads;
        this.density = density;
        this.minHeight = minHeight;
        this.maxHeight = maxHeight;
        this.smoothingPasses = smoothingPasses;
        this.carvingRadius = carvingRadius;
        this.carvingStrength = carvingStrength;
        this.textureIndex = textureIndex;
    }
}

[System.Serializable]
public class ClustersSettings
{
    public bool addClusters;
    public GameObject[] clusterObjects;
    [ReadOnlyIf("addClusters", false, true)]
    public int minClusterRadius;
    [ReadOnlyIf("addClusters", false, true)]
    public int maxClusterRadius;
    [ReadOnlyIf("addClusters", false, true)]
    public int minObjectCount;
    [ReadOnlyIf("addClusters", false, true)]
    public int maxObjectCount;
    [ReadOnlyIf("addClusters", false, true)]
    public int clusterObjectsRadii;
    [ReadOnlyIf("addClusters", false, true)]
    public ClustersConditions placementConditions;

    public ClustersSettings(bool addClusters, GameObject[] clusterObjects, int minClusterRadius, int maxClusterRadius, int minObjectCount, int maxObjectCount, int clusterObjectsRadii, ClustersConditions placementConditions)
    {
        this.addClusters = addClusters;
        this.clusterObjects = clusterObjects;
        this.minClusterRadius = minClusterRadius;
        this.maxClusterRadius = maxClusterRadius;
        this.minObjectCount = minObjectCount;
        this.maxObjectCount = maxObjectCount;
        this.clusterObjectsRadii = clusterObjectsRadii;
        this.placementConditions = placementConditions;
    }
}

[System.Serializable]
public class ClustersConditions
{
    [Range(0, 1)]
    public float minHeight;
    [Range(0, 1)]
    public float maxHeight;
    public int minDistance;
    public int maxDistance;
    [Range(0, 1)]
    public float density;

    public ClustersConditions(float minHeight, float maxHeight, int minDistance, int maxDistance, float density)
    {
        this.minHeight = minHeight;
        this.maxHeight = maxHeight;
        this.minDistance = minDistance;
        this.maxDistance = maxDistance;
        this.density = density;
    }
}

[System.Serializable]
public class FogSettings
{
    public bool addFog;
    [ReadOnlyIf("addFog", false, true)]
    public bool plains;
    [ReadOnlyIf("addFog", false, true)]
    public bool tundra;
    [ReadOnlyIf("addFog", false, true)]
    public bool forest;
    [ReadOnlyIf("addFog", false, true)]
    public bool desert;
    public GameObject[] fogPrefabs;
    [ReadOnlyIf("addFog", false, true)]
    public FogMode fogMode;
    [ReadOnlyIf("addFog", false, true)]
    public FogConditions placementConditions;

    public FogSettings(bool addFog, bool plains, bool tundra, bool forest, bool desert, GameObject[] fogPrefabs, FogMode fogMode, FogConditions placementConditions)
    {
        this.addFog = addFog;
        this.plains = plains;
        this.tundra = tundra;
        this.forest = forest;
        this.desert = desert;
        this.fogPrefabs = fogPrefabs;
        this.fogMode = fogMode;
        this.placementConditions = placementConditions;
    }   
}

[System.Serializable]
public class FogConditions
{
    [Range(0, 1)]
    public float minHeight;
    [Range(0, 1)]
    public float maxHeight;
    public int minDistance;
    [Range(0, 1)]
    public float density;

    public FogConditions(float minHeight, float maxHeight, int minDistance, float density)
    {
        this.minHeight = minHeight;
        this.maxHeight = maxHeight;
        this.minDistance = minDistance;
        this.density = density;
    }
}

public enum FogMode { Horizontal, Vertical }
public enum SuppressionMode { Off, Natural, Linear, Terraced }
public enum ThermalErosionMode { Classic, Rocky }
internal enum CurrentBiome { Plain, Desert, Forest, Tundra }