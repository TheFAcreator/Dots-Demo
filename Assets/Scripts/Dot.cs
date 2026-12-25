using UnityEngine;

public class Dot : MonoBehaviour
{
    [Header("Coordinates")]
    public Vector2Int coordinates;

    [Header("Visuals")]
    public Color normalColor = Color.white;
    public Color availableColor = Color.blue;
    public Color hoverColor = Color.cyan;

    internal Renderer dotRenderer;
    internal Renderer dotRenderer2;
    private MaterialPropertyBlock propertyBlock;
    private Color initialNormalColor;
    private bool isAvailable;
    private bool isHovered;
    [Header("Occupancy")]
    public bool isOccupied;
    public bool isBlocked;
    public int occupyingPlayerID = -1;

    private void Awake()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        dotRenderer = renderers[0];
        dotRenderer2 = renderers[1];
        propertyBlock = new MaterialPropertyBlock();
        initialNormalColor = normalColor;
    }

    public void ResetForNewGame()
    {
        normalColor = initialNormalColor;
        isAvailable = false;
        isHovered = false;
        UpdateColor();
    }

    public void SetAvailable(bool available)
    {
        isAvailable = available;
        UpdateColor();
    }

    public void SetPlayerOnDot(bool occupied)
    {
        if (dotRenderer != null)
        {
            dotRenderer.enabled = !occupied;
            dotRenderer2.enabled = !occupied;
        }
    }

    private void UpdateColor()
    {
        if (dotRenderer == null)
            return;

        Color color = normalColor;

        if (isAvailable)
            color = availableColor;

        if (isAvailable && isHovered)
            color = hoverColor;

        dotRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor("_BaseColor", color);
        propertyBlock.SetColor("_Color", color);

        dotRenderer.SetPropertyBlock(propertyBlock);
    }

    private void OnMouseEnter()
    {
        isHovered = true;
        UpdateColor();
    }

    private void OnMouseExit()
    {
        isHovered = false;
        UpdateColor();
    }

    private void OnMouseDown()
    {
        if (isAvailable)
            GameManager.Instance.TryMoveTo(this);
    }
}