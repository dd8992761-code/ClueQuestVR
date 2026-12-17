using System.Collections.Generic;
using UnityEngine;

/// <summary>Procedural meshes: the diamond and glass shards.</summary>
public static class MeshFactory
{
    static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        Vector3 cen = (a + b + c) / 3f;
        if (Vector3.Dot(n, cen) < 0f) { var tmp = b; b = c; c = tmp; }
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }

    static Mesh Finish(List<Vector3> v, List<int> t, string name)
    {
        var m = new Mesh();
        m.name = name;
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        var uv = new Vector2[v.Count];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(v[i].x + 0.5f, v[i].z + 0.5f);
        m.uv = uv;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    public static Mesh Diamond(float r = 0.5f, float crown = 0.28f, float pavilion = 0.5f, int n = 8)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        Vector3 top = new Vector3(0, crown, 0), culet = new Vector3(0, -pavilion, 0);
        float tr = r * 0.55f;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            float a0 = i * Mathf.PI * 2f / n, a1 = j * Mathf.PI * 2f / n;
            Vector3 g0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), g1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
            Vector3 t0 = new Vector3(Mathf.Cos(a0 + 0.2f) * tr, crown, Mathf.Sin(a0 + 0.2f) * tr), t1 = new Vector3(Mathf.Cos(a1 + 0.2f) * tr, crown, Mathf.Sin(a1 + 0.2f) * tr);
            Tri(v, t, top, t1, t0);
            Tri(v, t, t0, g0, g1);
            Tri(v, t, t0, g1, t1);
            Tri(v, t, g0, culet, g1);
        }
        return Finish(v, t, "ProceduralDiamond");
    }

    public static Mesh Shard(Vector2 p0, Vector2 p1, Vector2 p2, float thick)
    {
        var c = (p0 + p1 + p2) / 3f;
        p0 -= c; p1 -= c; p2 -= c;
        float h = thick * 0.5f;
        Vector3 a0 = new Vector3(p0.x, h, p0.y), a1 = new Vector3(p1.x, h, p1.y), a2 = new Vector3(p2.x, h, p2.y);
        Vector3 b0 = new Vector3(p0.x, -h, p0.y), b1 = new Vector3(p1.x, -h, p1.y), b2 = new Vector3(p2.x, -h, p2.y);
        var v = new List<Vector3>(); var t = new List<int>();
        Tri(v, t, a0, a1, a2); Tri(v, t, b0, b1, b2);
        Tri(v, t, a0, b0, b1); Tri(v, t, a0, b1, a1);
        Tri(v, t, a1, b1, b2); Tri(v, t, a1, b2, a2);
        Tri(v, t, a2, b2, b0); Tri(v, t, a2, b0, a0);
        return Finish(v, t, "ProceduralShard");
    }
}
