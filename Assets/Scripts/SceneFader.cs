using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Fade-to-black that works in both PC and VR: a black quad parented to the camera.</summary>
public class SceneFader : MonoBehaviour
{
    float alpha = 1f;
    Material mat;
    GameObject quad;

    void Awake()
    {
        mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(0, 0, 0, 1);
        mat.renderQueue = 4000;
    }

    public void Attach(Camera cam)
    {
        if (cam == null) return;
        if (quad != null) Destroy(quad);
        quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "FadeQuad";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0, 0, 0.25f);
        quad.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        Apply();
    }

    void Apply()
    {
        if (mat != null) mat.color = new Color(0, 0, 0, alpha);
        if (quad != null) quad.SetActive(alpha > 0.001f);
    }

    public IEnumerator Fade(float to, float duration)
    {
        float from = alpha, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / duration));
            Apply();
            yield return null;
        }
        alpha = to; Apply();
    }

    public void FadeIn(float duration = 0.9f) { StartCoroutine(Fade(0f, duration)); }
}
