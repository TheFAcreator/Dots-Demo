
using UnityEngine;

public class Trajectory : MonoBehaviour
{
    public Dot dotA;
    public Dot dotB;

    public bool isOccupied;
    public int ownerID = -1;

    private Renderer trajectoryRenderer;
    private MaterialPropertyBlock propertyBlock;
    private static readonly int PlayerID = Shader.PropertyToID("_PlayerID");
    private static readonly int Reveal = Shader.PropertyToID("_Reveal");
    private static readonly int Reverse = Shader.PropertyToID("_Reverse");

    private void Awake()
    {
        InitializeVisuals();
    }

    private void InitializeVisuals()
    {
        trajectoryRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
    }

    public void Initialize(Dot a, Dot b)
    {
        dotA = a;
        dotB = b;
        isOccupied = false;
        ownerID = -1;
    }

    public void SetVisuals(int playerID, float reveal, bool reverse)
    {
        if (trajectoryRenderer == null)
            InitializeVisuals();

        trajectoryRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat(PlayerID, playerID);
        propertyBlock.SetFloat(Reveal, reveal);
        propertyBlock.SetFloat(Reverse, reverse ? 1f : 0f);

        trajectoryRenderer.SetPropertyBlock(propertyBlock);
    }

    public void SetReveal(float reveal)
    {
        if (trajectoryRenderer == null)
            InitializeVisuals();

        trajectoryRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetFloat(Reveal, reveal);
        trajectoryRenderer.SetPropertyBlock(propertyBlock);
    }
}