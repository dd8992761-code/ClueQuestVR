using UnityEngine;
using static ProcBuilder;

/// <summary>Builds the three interactive clues (and evidence markers). Used by the museum scene and the prefab generator.</summary>
public static class ClueFactory
{
    public static GameObject Create(string id, Transform parent, Vector3 pos, float yaw)
    {
        var go = new GameObject("Clue_" + id);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var vis = new GameObject("Visual");
        vis.transform.SetParent(go.transform, false);
        var col = go.AddComponent<BoxCollider>();
        var clue = go.AddComponent<ClueObject>();
        clue.clueId = id;
        Color glowCol = new Color(1f, 0.85f, 0.45f);

        switch (id)
        {
            case EvidenceManager.GlassId:
                {
                    var glass = Glass(new Color(0.8f, 0.95f, 1f, 0.55f), 0.95f);
                    var m1 = Prim(PrimitiveType.Cube, "Shard", vis.transform, new Vector3(0, 0.012f, 0), Vector3.one, glass, false, new Vector3(0, 25f, 4f));
                    m1.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Shard(new Vector2(-0.13f, -0.07f), new Vector2(0.15f, -0.02f), new Vector2(-0.02f, 0.16f), 0.012f);
                    var m2 = Prim(PrimitiveType.Cube, "ShardSmall", vis.transform, new Vector3(0.17f, 0.008f, 0.07f), Vector3.one, glass, false, new Vector3(0, -40f, 0));
                    m2.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Shard(new Vector2(-0.05f, -0.03f), new Vector2(0.06f, -0.02f), new Vector2(0.0f, 0.07f), 0.008f);
                    Prim(PrimitiveType.Cube, "LabelStrip", vis.transform, new Vector3(0.0f, 0.021f, -0.01f), new Vector3(0.16f, 0.003f, 0.04f), Mat(H("#caa24a"), 0.7f, 0.8f), false, new Vector3(0, 25f, 0));
                    Label(vis.transform, "DIAMOND", new Vector3(0, 0.0235f, -0.01f), 25f, 0.026f, new Color(0.1f, 0.07f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold, 90f);
                    col.size = new Vector3(0.5f, 0.4f, 0.5f); col.center = new Vector3(0, 0.17f, 0);
                    clue.previewScale = 2.2f;
                    glowCol = new Color(0.7f, 0.9f, 1f);
                    break;
                }
            case EvidenceManager.FootprintId:
                {
                    var q = Prim(PrimitiveType.Quad, "Print", vis.transform, new Vector3(0, 0.014f, 0), new Vector3(0.3f, 0.5f, 1f), MatT(TexFactory.Footprint()), false, new Vector3(90f, 0, 0));
                    Label(vis.transform, "1-2-3", new Vector3(0.0f, 0.016f, 0.02f), 0f, 0.045f, new Color(0.9f, 0.85f, 0.7f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold, 90f);
                    col.size = new Vector3(0.55f, 0.4f, 0.8f); col.center = new Vector3(0, 0.2f, 0);
                    clue.flatPreview = true; clue.previewScale = 1.5f;
                    glowCol = new Color(1f, 0.6f, 0.3f);
                    break;
                }
            default:
                {
                    var cardMat = Mat(H("#e9eef5"), 0.5f, 0.1f);
                    Prim(PrimitiveType.Cube, "Card", vis.transform, new Vector3(0, 0.008f, 0), new Vector3(0.17f, 0.012f, 0.11f), cardMat);
                    Prim(PrimitiveType.Cube, "Header", vis.transform, new Vector3(0, 0.0145f, 0.038f), new Vector3(0.17f, 0.002f, 0.032f), Mat(H("#1c3f7a"), 0.4f));
                    Prim(PrimitiveType.Cube, "Stripe", vis.transform, new Vector3(0, 0.0145f, -0.03f), new Vector3(0.17f, 0.002f, 0.014f), Mat(H("#101010"), 0.3f));
                    Prim(PrimitiveType.Cube, "Chip", vis.transform, new Vector3(-0.055f, 0.0145f, 0.0f), new Vector3(0.026f, 0.002f, 0.02f), Mat(H("#d4af37"), 0.8f, 0.9f));
                    Label(vis.transform, "SECURITY  SG-0417", new Vector3(0.012f, 0.016f, 0.038f), 0f, 0.012f, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 90f);
                    Label(vis.transform, "STAFF ACCESS", new Vector3(0.025f, 0.016f, 0.004f), 0f, 0.01f, new Color(0.1f, 0.2f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Bold, 90f);
                    col.size = new Vector3(0.32f, 0.25f, 0.25f); col.center = new Vector3(0, 0.1f, 0);
                    clue.previewScale = 3.2f;
                    glowCol = new Color(0.5f, 0.8f, 1f);
                    break;
                }
        }

        var l = AddLight(go.transform, new Vector3(0, 0.45f, 0), LightType.Point, glowCol, 1.2f, 2.4f);
        l.gameObject.AddComponent<LightPulse>();
        return go;
    }

    /// <summary>Transparent textured material (used for the footprint decal).</summary>
    public static Material MatT(Texture tex)
    {
        var m = new Material(Std);
        m.color = Color.white; m.mainTexture = tex;
        m.SetFloat("_Glossiness", 0.15f);
        SetTransparent(m);
        return m;
    }

    /// <summary>Yellow forensic evidence tent with a number.</summary>
    public static GameObject Marker(Transform parent, Vector3 pos, string number, float yaw)
    {
        var g = Group("EvidenceMarker_" + number, parent, pos, yaw);
        var y = Mat(H("#f2c200"), 0.3f);
        Prim(PrimitiveType.Cube, "Left", g, new Vector3(0, 0.07f, -0.03f), new Vector3(0.1f, 0.14f, 0.008f), y, false, new Vector3(-18f, 0, 0));
        Prim(PrimitiveType.Cube, "Right", g, new Vector3(0, 0.07f, 0.03f), new Vector3(0.1f, 0.14f, 0.008f), y, false, new Vector3(18f, 0, 0));
        Label(g, number, new Vector3(0, 0.075f, -0.036f), 0f, 0.07f, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, -18f);
        Label(g, number, new Vector3(0, 0.075f, 0.036f), 180f, 0.07f, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, -18f);
        return g.gameObject;
    }
}
