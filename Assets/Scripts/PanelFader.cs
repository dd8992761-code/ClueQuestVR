using UnityEngine;

/// <summary>Smooth fade/scale-in whenever a UI panel is enabled (uses unscaled time so it works while paused).</summary>
public class PanelFader : MonoBehaviour
{
    public float duration = 0.25f;
    CanvasGroup g;
    float t;

    void OnEnable()
    {
        t = 0f;
        if (g == null) g = GetComponent<CanvasGroup>();
        if (g != null) g.alpha = 0f;
    }

    void Update()
    {
        if (t >= duration) return;
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / duration);
        float e = 1f - (1f - k) * (1f - k);
        if (g != null) g.alpha = e;
        transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
    }
}
