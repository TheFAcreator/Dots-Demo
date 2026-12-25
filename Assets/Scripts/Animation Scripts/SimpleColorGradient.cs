using UnityEngine;

public class SimpleColorGradient : MonoBehaviour
{
    public Gradient gradient;
    public float speed = 1f;
    public float offset = 0f;

    private MeshRenderer objectRenderer;
    private MaterialPropertyBlock propBlock;

    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        objectRenderer = GetComponent<MeshRenderer>();
        propBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        float t = (Mathf.Sin(Time.time * speed + offset) + 1f) * 0.5f;
        Color currentColor = gradient.Evaluate(t);

        objectRenderer.GetPropertyBlock(propBlock);
        propBlock.SetColor(ColorProperty, currentColor);
        objectRenderer.SetPropertyBlock(propBlock);
    }
}