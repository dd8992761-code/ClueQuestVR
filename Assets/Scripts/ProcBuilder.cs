using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Helpers that build the whole 3D world from primitives, procedural meshes and textures.</summary>
public static class ProcBuilder
{
    static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
    static readonly Dictionary<PrimitiveType, Mesh> meshCache = new Dictionary<PrimitiveType, Mesh>();
    static Shader std;
    /// <summary>Global multiplier for 3D text size (tweak if TextMesh text looks too big/small).</summary>
    public static float TextScale = 1f;

    public static Shader Std
    {
        get
        {
            if (std == null)
            {
                // Procedural museum materials must use the active render pipeline's shader.
                if (GraphicsSettings.currentRenderPipeline != null)
                {
                    std = Shader.Find("Universal Render Pipeline/Lit");
                    if (std == null) std = Shader.Find("Universal Render Pipeline/Simple Lit");
                }
                if (std == null) std = Shader.Find("Standard");
                if (std == null) std = Shader.Find("Legacy Shaders/Diffuse");
                if (std == null) std = Shader.Find("Sprites/Default");
            }
            return std;
        }
    }

    public static void ClearCaches() { matCache.Clear(); meshCache.Clear(); }

    public static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
    }

    public static Color H(string hex)
    {
        Color c;
        if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
        return c;
    }

    public static Mesh MeshFor(PrimitiveType t)
    {
        Mesh m;
        if (meshCache.TryGetValue(t, out m) && m != null) return m;
        var tmp = GameObject.CreatePrimitive(t);
        m = tmp.GetComponent<MeshFilter>().sharedMesh;
        Kill(tmp);
        meshCache[t] = m;
        return m;
    }

    public static void AddCollider(GameObject go, PrimitiveType t)
    {
        switch (t)
        {
            case PrimitiveType.Sphere: go.AddComponent<SphereCollider>(); break;
            case PrimitiveType.Capsule:
            case PrimitiveType.Cylinder:
                {
                    var c = go.AddComponent<CapsuleCollider>(); c.radius = 0.5f; c.height = 2f; c.direction = 1; break;
                }
            case PrimitiveType.Quad:
                {
                    var b = go.AddComponent<BoxCollider>(); b.size = new Vector3(1, 1, 0.05f); break;
                }
            default: go.AddComponent<BoxCollider>(); break;
        }
    }

    public static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collide = false, Vector3? euler = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.AddComponent<MeshFilter>().sharedMesh = MeshFor(t);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        if (collide) AddCollider(go, t);
        return go;
    }

    public static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return go.transform;
    }

    static string Key(string k, Color c, float s, float m, Texture t, float tx, float ty, Color? e)
    {
        return k + c.ToString("F3") + s.ToString("F2") + m.ToString("F2") + (t != null ? t.GetEntityId().ToString() : "0") + "|" + tx + "," + ty + (e.HasValue ? e.Value.ToString("F2") : "");
    }

public static Material Mat(Color c, float smooth = 0.25f, float metal = 0f, Texture tex = null, float tx = 1f, float ty = 1f, Color? emis = null)
    {
        tx = Mathf.Max(0.5f, Mathf.Round(tx * 2f) / 2f);
        ty = Mathf.Max(0.5f, Mathf.Round(ty * 2f) / 2f);
        string key = Key("M", c, smooth, metal, tex, tx, ty, emis);
        Material m;
        if (matCache.TryGetValue(key, out m) && m != null) return m;
        m = new Material(Std);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (tex != null)
        {
            string mapProperty = m.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            if (m.HasProperty(mapProperty))
            {
                m.SetTexture(mapProperty, tex);
                m.SetTextureScale(mapProperty, new Vector2(tx, ty));
            }
        }
        if (emis.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emis.Value);
            if (tex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        m.enableInstancing = true;
        matCache[key] = m;
        return m;
    }

public static void SetTransparent(Material m)
    {
        if (m.HasProperty("_Surface"))
        {
            // URP Lit transparency setup.
            m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.DisableKeyword("_SURFACE_TYPE_OPAQUE");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            return;
        }
        m.SetFloat("_Mode", 3);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
    }

public static Material Glass(Color c, float smooth = 0.92f, Texture tex = null, Color? emis = null)
    {
        string key = Key("G", c, smooth, 0f, tex, 1, 1, emis);
        Material m;
        if (matCache.TryGetValue(key, out m) && m != null) return m;
        m = new Material(Std);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (tex != null)
        {
            string mapProperty = m.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            if (m.HasProperty(mapProperty)) m.SetTexture(mapProperty, tex);
        }
        SetTransparent(m);
        if (emis.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emis.Value);
        }
        matCache[key] = m;
        return m;
    }

    public static Light AddLight(Transform parent, Vector3 pos, LightType type, Color col, float intensity, float range, float spotAngle = 0f, LightShadows shadows = LightShadows.None)
    {
        var go = new GameObject(type + "Light");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = type; l.color = col; l.intensity = intensity; l.range = range; l.shadows = shadows;
        if (type == LightType.Spot) { l.spotAngle = spotAngle; go.transform.localRotation = Quaternion.Euler(90, 0, 0); }
        return l;
    }

    public static TextMesh Label(Transform parent, string text, Vector3 pos, float yaw, float size, Color col, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, float pitch = 0f)
    {
        var go = new GameObject("Label");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIKit.Font;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = size / 6.4f * TextScale;
        tm.anchor = anchor;
        tm.alignment = TextAlignment.Center;
        tm.color = col;
        tm.fontStyle = style;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return tm;
    }
}
