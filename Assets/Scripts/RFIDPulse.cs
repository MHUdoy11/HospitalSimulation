using UnityEngine;

public class RFIDPulse : MonoBehaviour
{
    // ===== SETTINGS =====
    public float maxRadius = 12f;
    public float pulseSpeed = 4f;
    public float startRadius = 0.1f;

    // ===== PRIVATE =====
    private float currentRadius;
    private Renderer pulseRenderer;
    private Color pulseColor;

    // ===== START =====
    void Start()
    {
        pulseRenderer = GetComponent<Renderer>();
        currentRadius = startRadius;

        // Cyan color like MATLAB!
        pulseColor = new Color(0f, 1f, 1f, 0.8f);

        if (pulseRenderer != null)
        {
            pulseRenderer.material.color =
                pulseColor;
        }
    }

    // ===== UPDATE =====
    void Update()
    {
        // Expand ring outward
        currentRadius += pulseSpeed
            * Time.deltaTime;

        // Apply scale
        // X and Z expand, Y stays flat
        transform.localScale = new Vector3(
            currentRadius,
            0.01f,
            currentRadius);

        // Fade out as it expands
        // Like MATLAB's pulse fading!
        float alpha = 1f - (currentRadius
            / maxRadius);
        alpha = Mathf.Clamp01(alpha);

        if (pulseRenderer != null)
        {
            Color c = pulseColor;
            c.a = alpha * 0.8f;
            pulseRenderer.material.color = c;
        }

        // Reset when fully expanded
        if (currentRadius >= maxRadius)
        {
            currentRadius = startRadius;
        }
    }
}