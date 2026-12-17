using UnityEngine;

/// <summary>Generates all textures procedurally (no external art required).</summary>
public static class TexFactory
{
    static Texture2D Make(int w, int h, System.Func<int, int, Color> f, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels32(px);
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 4;
        t.Apply(mip);
        return t;
    }

    static float Hash(int x, int y) { float h = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f; return h - Mathf.Floor(h); }

    static float PN(int x, int y, int size, int f1, int f2)
    {
        float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
        return 0.5f + 0.25f * Mathf.Sin(u * f1 + Mathf.Sin(v * f2)) + 0.25f * Mathf.Sin(v * f1 + Mathf.Sin(u * f2));
    }

    public static Texture2D Marble(int s = 256)
    {
        int half = s / 2;
        return Make(s, s, (x, y) =>
        {
            bool alt = ((x / half) + (y / half)) % 2 == 0;
            Color a = alt ? new Color(0.88f, 0.86f, 0.82f) : new Color(0.28f, 0.28f, 0.32f);
            float n = PN(x, y, s, 3, 2);
            float vein = Mathf.Abs(Mathf.Sin(PN(x, y, s, 2, 3) * 18f));
            vein = Mathf.Pow(1f - vein, 14f) * 0.16f;
            a = a * (0.9f + n * 0.14f) - new Color(vein, vein, vein, 0);
            a *= 0.97f + Hash(x, y) * 0.05f;
            if (x % half < 2 || y % half < 2) a *= 0.55f;
            a.a = 1f;
            return a;
        });
    }

    public static Texture2D Noise(Color a, Color b, int size = 128, int f1 = 3, int f2 = 2, float grain = 0.06f)
    {
        return Make(size, size, (x, y) =>
        {
            float n = PN(x, y, size, f1, f2);
            Color c = Color.Lerp(a, b, n) * (1f - grain + Hash(x, y) * grain * 2f);
            c.a = 1f; return c;
        });
    }

    public static Texture2D Wood(int size = 128)
    {
        return Make(size, size, (x, y) =>
        {
            float n = PN(x, y, size, 2, 3);
            float g = 0.5f + 0.5f * Mathf.Sin(y * 0.35f + n * 8f);
            Color c = Color.Lerp(new Color(0.28f, 0.16f, 0.08f), new Color(0.45f, 0.27f, 0.13f), g);
            if (x % (size / 2) < 2) c *= 0.6f;
            c.a = 1f; return c;
        });
    }

    public static Texture2D Carpet(int size = 128)
    {
        return Make(size, size, (x, y) =>
        {
            Color c = new Color(0.45f, 0.06f, 0.08f) * (0.92f + Hash(x, y) * 0.14f);
            int d = Mathf.Abs((x % 32) - 16) + Mathf.Abs((y % 32) - 16);
            if (d < 6) c = Color.Lerp(c, new Color(0.8f, 0.6f, 0.2f), 0.5f);
            c.a = 1f; return c;
        });
    }

    static Color Rand(System.Random r)
    {
        return Color.HSVToRGB((float)r.NextDouble(), 0.35f + 0.4f * (float)r.NextDouble(), 0.35f + 0.5f * (float)r.NextDouble());
    }

    public static Texture2D Painting(int seed, int w = 160, int h = 112)
    {
        var r = new System.Random(seed);
        Color sky1 = Rand(r), sky2 = Rand(r), g1 = Rand(r), g2 = Rand(r), sun = Color.Lerp(Rand(r), Color.white, 0.5f);
        float sx = (float)r.NextDouble() * w * 0.8f + w * 0.1f, sy = h * (0.55f + (float)r.NextDouble() * 0.3f), sr = h * (0.07f + (float)r.NextDouble() * 0.08f);
        float p1 = (float)r.NextDouble() * 6f, p2 = (float)r.NextDouble() * 6f;
        return Make(w, h, (x, y) =>
        {
            float v = y / (float)h;
            Color c = Color.Lerp(sky2, sky1, v);
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(sx, sy));
            if (d < sr) c = sun; else if (d < sr * 1.8f) c = Color.Lerp(c, sun, 0.35f * (1f - (d - sr) / (sr * 0.8f)));
            float hill1 = h * 0.38f + Mathf.Sin(x * 0.05f + p1) * h * 0.08f + Mathf.Sin(x * 0.13f + p2) * h * 0.03f;
            float hill2 = h * 0.2f + Mathf.Sin(x * 0.04f + p2) * h * 0.06f;
            if (y < hill1) c = Color.Lerp(g1, c, 0.2f);
            if (y < hill2) c = g2;
            c *= 0.92f + Hash(x, y) * 0.14f;
            c.a = 1f; return c;
        }, false, TextureWrapMode.Clamp);
    }

    public static Texture2D Footprint()
    {
        return Make(128, 256, (x, y) =>
        {
            float nx = (x - 64f) / 64f, ny = (y - 128f) / 128f;
            float sole = Mathf.Pow(nx / 0.62f, 2) + Mathf.Pow((ny - 0.30f) / 0.62f, 2);
            float heel = Mathf.Pow(nx / 0.48f, 2) + Mathf.Pow((ny + 0.68f) / 0.25f, 2);
            float jitter = (Hash(x, y) - 0.5f) * 0.18f;
            bool inside = (sole + jitter < 1f && ny > -0.3f) || (heel + jitter < 1f);
            if (!inside) return new Color(0, 0, 0, 0);
            Color c = new Color(0.20f, 0.13f, 0.08f);
            if ((y / 9) % 2 == 0 && ny > -0.3f) c *= 0.55f;
            if (ny <= -0.3f && ((x / 12) + (y / 12)) % 2 == 0) c *= 0.6f;
            c.a = 0.9f; return c;
        }, false, TextureWrapMode.Clamp);
    }

    public static Texture2D CCTV(int seed, bool offline = false)
    {
        int w = 128, h = 72;
        return Make(w, h, (x, y) =>
        {
            float g;
            if (offline) g = 0.12f + Hash(x + seed, y) * 0.35f;
            else
            {
                float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f);
                float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                g = 0.18f + 0.35f * (1f - d) + (Mathf.Abs(dx) < 0.18f + (1f - Mathf.Abs(dy)) * 0.05f && Mathf.Abs(dy) < 0.8f ? 0.18f : 0f);
                if ((x * 7 + seed * 13) % 41 == 0) g += 0.1f;
                g += (Hash(x + seed, y) - 0.5f) * 0.08f;
                if (y % 3 == 0) g *= 0.85f;
            }
            return new Color(g * 0.7f, g, g * 0.8f, 1f);
        }, false, TextureWrapMode.Clamp);
    }
}
