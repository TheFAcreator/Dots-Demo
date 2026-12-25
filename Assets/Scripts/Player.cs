using UnityEngine;

public class Player : MonoBehaviour
{
    public int playerID;
    public Material defaultColor;
    public GameObject playerDestroyedPrefab;

    public Dot currentDot;
    public bool hasUsedSkip;
    public bool isEliminated;
    internal Renderer playerRenderer;
    private MaterialPropertyBlock materialPropertyBlock;
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    public void Initialize(Dot startingDot)
    {
        materialPropertyBlock = new MaterialPropertyBlock();
        playerRenderer = GetComponent<Renderer>();
        currentDot = startingDot;

        hasUsedSkip = false;
        isEliminated = false;

        if (playerRenderer != null)
            playerRenderer.enabled = true;

        if (playerDestroyedPrefab != null)
            playerDestroyedPrefab.SetActive(false);
    }

    public void RestoreDefaultColor()
    {
        playerRenderer.GetPropertyBlock(materialPropertyBlock);
        materialPropertyBlock.SetColor(ColorProperty, defaultColor.color);
        playerRenderer.SetPropertyBlock(materialPropertyBlock);
    }
}