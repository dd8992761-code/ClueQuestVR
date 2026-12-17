using System.Collections;
using UnityEngine;
using static ProcBuilder;

/// <summary>Chapter 1: builds the whole museum procedurally, places the 3 clues and runs the investigation flow.</summary>
public class MuseumScene : MonoBehaviour
{
    Transform S, D;           // static decor root / dynamic root (interactables, text, lights)
    GameManager G;
    PlayerController player;
    UIManager ui;
    bool finishing;

    Material mGold, mWood, mDark, mMarbleW, mStone, mBone, mGlass, mBlack, mSteel, mLeaf, mRed, mYellow, mSand, mBronze, mCream, mPot;

    // ------------------------------------------------------------------ small helpers
    GameObject Box(string n, Vector3 p, Vector3 s, Material m, bool col = false, float yaw = 0f, Transform par = null) { return Prim(PrimitiveType.Cube, n, par ?? S, p, s, m, col, new Vector3(0, yaw, 0)); }
    GameObject Cyl(string n, Vector3 p, float d, float h, Material m, bool col = false, Transform par = null, Vector3? e = null) { return Prim(PrimitiveType.Cylinder, n, par ?? S, p, new Vector3(d, h * 0.5f, d), m, col, e); }
    GameObject Sph(string n, Vector3 p, Vector3 s, Material m, Transform par = null) { return Prim(PrimitiveType.Sphere, n, par ?? S, p, s, m, false); }

    Material WallMat(float len, float h) { return Mat(Color.white, 0.1f, 0f, TexFactory.Noise(H("#d9d0bd"), H("#c9bfa8")), len / 6f, h / 6f); }

    GameObject Wall(float x1, float z1, float x2, float z2, float h, float y0 = 0f, Material m = null)
    {
        const float T = 0.4f;
        float sx = Mathf.Abs(x2 - x1) + (Mathf.Approximately(x1, x2) ? T : 0f);
        float sz = Mathf.Abs(z2 - z1) + (Mathf.Approximately(z1, z2) ? T : 0f);
        return Box("Wall", new Vector3((x1 + x2) / 2f, y0 + h / 2f, (z1 + z2) / 2f), new Vector3(sx, h, sz), m ?? WallMat(Mathf.Max(sx, sz), h), true);
    }

    // ------------------------------------------------------------------ lifecycle
    void Start()
    {
        G = GameManager.Ensure();
        G.BeginScene(true);
        ClearCaches();
        QualitySettings.pixelLightCount = 6;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.76f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.47f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.23f, 0.21f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.05f, 0.05f, 0.08f);
        RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.002f;

        S = new GameObject("Museum_Static").transform;
        D = new GameObject("Museum_Dynamic").transform;
        MakeMaterials();
        BuildShell(); BuildLighting(); BuildDiamondCase(); BuildClues();
        BuildArtifacts(); BuildDino(); BuildWeapons(); BuildStatues(); BuildPaintings();
        BuildSecurityDesk(); BuildDecor(); BuildBoards(); BuildGrabbables();
        try { StaticBatchingUtility.Combine(S.gameObject); } catch { }

        player = PlayerController.Create(new Vector3(0, 0, -7f), 0f, G.IsVR, true);
        player.gameObject.AddComponent<PlayerInteraction>().player = player;
        ui = UIManager.Create(player.cam, G.IsVR, true);
        G.Fader.Attach(player.cam);
        G.Audio.PlayMusic(); G.Audio.PlayAmbience();
        G.Evidence.OnCollected += OnClue;
        UpdateObjective();
        VoiceGuidanceManager.Instance.Play("C1_Welcome");
        VoiceGuidanceManager.Instance.Enqueue("C1_Investigate");

        if (G.Evidence.HasAll) { ShowCompletion(); G.Fader.FadeIn(); }
        else
        {
            G.Fader.FadeIn();
            ui.ShowDialog("CHAPTER 1: THE EMPTY CASE",
                "Last night, the Eternal Star - an 87-carat diamond worth a fortune - vanished from the Grand Hall. No forced entry. No alarm.\n\nYou are the detective. Search the museum and recover <b><color=#f5c75c>3 clues</color></b>:\n  - near the empty display case\n  - in the exhibition area\n  - at the security desk\n\nInspect each clue, then collect it. When all three are in your evidence inventory, the investigation moves to the security office.",
                UIKit.Gold, false, new DialogButton("BEGIN INVESTIGATION", null, true));
        }
    }

    void OnDestroy() { if (G != null && G.Evidence != null) G.Evidence.OnCollected -= OnClue; }

    void UpdateObjective()
    {
        ui.SetObjective(G.Evidence.HasAll ? "All clues found!" : "Find the 3 clues (" + G.Evidence.Count + "/3)");
    }

    void OnClue(ClueInfo c)
    {
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C1_ClueCollected");
        UpdateObjective();
        if (G.Evidence.HasAll && VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C1_Complete");
        if (G.Evidence.HasAll && !finishing) StartCoroutine(FinishRoutine());
    }

    IEnumerator FinishRoutine()
    {
        finishing = true;
        G.Chapters.CompleteChapter1();
        yield return new WaitForSecondsRealtime(2.4f);
        G.Audio.Play("Success");
        ShowCompletion();
    }

    void ShowCompletion()
    {
        string list = "";
        foreach (var c in G.Evidence.CollectedClues()) list += "  [x]  " + c.title + "\n";
        ui.ShowDialog("INVESTIGATION COMPLETED",
            "Evidence collected  3/3\n\n" + list + "\nThe case was opened with the alarm silenced, and the thief's boots carried a staff shift tag. This was not a break-in from the street. The answer is waiting on the security computer.\n\nProgress saved.",
            UIKit.Good, false, new DialogButton("CONTINUE TO CHAPTER 2", () => G.Chapters.TryStartChapter2(), false));
    }

    // ------------------------------------------------------------------ materials
    void MakeMaterials()
    {
        mGold = Mat(H("#d4af37"), 0.8f, 0.9f);
        mBronze = Mat(H("#8c5a2b"), 0.6f, 0.8f);
        mWood = Mat(Color.white, 0.4f, 0f, TexFactory.Wood(), 2, 2);
        mDark = Mat(H("#1d1a1f"), 0.5f);
        mMarbleW = Mat(H("#ece9e1"), 0.55f);
        mStone = Mat(H("#8a8579"), 0.2f);
        mBone = Mat(H("#e6dcc3"), 0.3f);
        mGlass = Glass(new Color(0.8f, 0.92f, 1f, 0.16f));
        mBlack = Mat(H("#0c0c0e"), 0.5f);
        mSteel = Mat(H("#b9c0c8"), 0.85f, 0.9f);
        mLeaf = Mat(H("#2f6b3a"), 0.3f);
        mRed = Mat(H("#7a0f1c"), 0.25f);
        mYellow = Mat(H("#f2c200"), 0.3f);
        mSand = Mat(Color.white, 0.1f, 0f, TexFactory.Noise(H("#b49a6a"), H("#8f7a50")), 4, 4);
        mCream = Mat(H("#efe6d2"), 0.3f);
        mPot = Mat(H("#7b4a2d"), 0.3f);
    }

    // ------------------------------------------------------------------ shell: floors, walls, ceilings, entrance
    void BuildShell()
    {
        Box("HallFloor", new Vector3(0, -0.1f, 16), new Vector3(32.8f, 0.2f, 34f), Mat(Color.white, 0.8f, 0.05f, TexFactory.Marble(), 8, 8.5f), true);
        Box("LobbyFloor", new Vector3(0, -0.1f, -5), new Vector3(12.8f, 0.2f, 10.4f), Mat(Color.white, 0.8f, 0.05f, TexFactory.Marble(), 3, 2.5f), true);
        var ceil = Mat(H("#26232b"), 0.2f);
        Box("HallCeiling", new Vector3(0, 7.15f, 16), new Vector3(32.8f, 0.3f, 33.8f), ceil);
        Box("LobbyCeiling", new Vector3(0, 5.15f, -5), new Vector3(12.8f, 0.3f, 10.8f), ceil);
        for (float z = 4f; z <= 28f; z += 6f) Box("Beam", new Vector3(0, 6.75f, z), new Vector3(32f, 0.45f, 0.7f), mWood);

        // hall walls
        Wall(-16, 0, -16, 32, 7); Wall(16, 0, 16, 32, 7); Wall(-16, 32, 16, 32, 7);
        Wall(-16, 0, -6, 0, 7); Wall(6, 0, 16, 0, 7);
        Box("ArchHeader", new Vector3(0, 6f, 0), new Vector3(12f, 2f, 0.4f), WallMat(12, 2), true);
        // lobby walls
        Wall(-6, -10, -6, 0, 5); Wall(6, -10, 6, 0, 5);
        Wall(-6, -10, -3, -10, 5); Wall(3, -10, 6, -10, 5);
        Box("DoorHeader", new Vector3(0, 4.3f, -10), new Vector3(6f, 1.4f, 0.4f), WallMat(6, 1.4f), true);
        // entrance glass doors
        var frame = mGold;
        Box("DoorPostL", new Vector3(-3f, 1.8f, -10), new Vector3(0.14f, 3.6f, 0.3f), frame);
        Box("DoorPostM", new Vector3(0f, 1.8f, -10), new Vector3(0.14f, 3.6f, 0.3f), frame);
        Box("DoorPostR", new Vector3(3f, 1.8f, -10), new Vector3(0.14f, 3.6f, 0.3f), frame);
        Box("DoorGlassL", new Vector3(-1.5f, 1.8f, -10), new Vector3(2.8f, 3.6f, 0.05f), Glass(new Color(0.5f, 0.7f, 0.9f, 0.22f)), true);
        Box("DoorGlassR", new Vector3(1.5f, 1.8f, -10), new Vector3(2.8f, 3.6f, 0.05f), Glass(new Color(0.5f, 0.7f, 0.9f, 0.22f)), true);
        Box("DoorHandleL", new Vector3(-0.3f, 1.2f, -10.05f), new Vector3(0.04f, 0.8f, 0.04f), mGold);
        Box("DoorHandleR", new Vector3(0.3f, 1.2f, -10.05f), new Vector3(0.04f, 0.8f, 0.04f), mGold);
        // steps outside
        Box("Step1", new Vector3(0, -0.04f, -11f), new Vector3(7f, 0.12f, 2f), mStone, true);
        Box("Step2", new Vector3(0, -0.1f, -12.5f), new Vector3(8f, 0.12f, 1.5f), mStone, true);
        Box("OutsideGround", new Vector3(0, -0.3f, -20f), new Vector3(60f, 0.2f, 20f), Mat(H("#1b1d22"), 0.3f), true);

        // wainscot + gold molding along hall walls
        Box("WainscotW", new Vector3(-15.78f, 0.6f, 16), new Vector3(0.06f, 1.2f, 32), mWood);
        Box("WainscotE", new Vector3(15.78f, 0.6f, 16), new Vector3(0.06f, 1.2f, 32), mWood);
        Box("WainscotN", new Vector3(0, 0.6f, 31.78f), new Vector3(32, 1.2f, 0.06f), mWood);
        Box("MoldW", new Vector3(-15.76f, 1.22f, 16), new Vector3(0.08f, 0.05f, 32), mGold);
        Box("MoldE", new Vector3(15.76f, 1.22f, 16), new Vector3(0.08f, 0.05f, 32), mGold);
        Box("MoldN", new Vector3(0, 1.22f, 31.76f), new Vector3(32, 0.05f, 0.08f), mGold);

        // red carpet runner and gold emblem
        var carpet = Mat(Color.white, 0.1f, 0f, TexFactory.Carpet(), 1, 14);
        Box("Carpet", new Vector3(0, 0.01f, 6.25f), new Vector3(2.4f, 0.02f, 31.5f), carpet);
        Box("CarpetEdgeL", new Vector3(-1.25f, 0.015f, 6.25f), new Vector3(0.07f, 0.02f, 31.5f), mGold);
        Box("CarpetEdgeR", new Vector3(1.25f, 0.015f, 6.25f), new Vector3(0.07f, 0.02f, 31.5f), mGold);
        Cyl("Emblem", new Vector3(0, 0.012f, -5.5f), 3.2f, 0.02f, mGold);
        Cyl("EmblemInner", new Vector3(0, 0.02f, -5.5f), 2.7f, 0.02f, Mat(H("#1c1f3a"), 0.6f));

        // columns
        foreach (float x in new[] { -8f, 8f })
            for (float z = 4f; z <= 28f; z += 8f)
            {
                Cyl("Column", new Vector3(x, 3.5f, z), 0.9f, 7f, mMarbleW, true);
                Box("ColBase", new Vector3(x, 0.15f, z), new Vector3(1.3f, 0.3f, 1.3f), mGold);
                Box("ColCap", new Vector3(x, 6.85f, z), new Vector3(1.3f, 0.3f, 1.3f), mGold);
            }
        foreach (float x in new[] { -4.5f, 4.5f })
            foreach (float z in new[] { -3f, -8f })
            {
                Cyl("LobbyColumn", new Vector3(x, 2.5f, z), 0.7f, 5f, mMarbleW, true);
                Box("LBase", new Vector3(x, 0.12f, z), new Vector3(1.0f, 0.24f, 1.0f), mGold);
                Box("LCap", new Vector3(x, 4.88f, z), new Vector3(1.0f, 0.24f, 1.0f), mGold);
            }

        // signage
        Label(D, "NATIONAL MUSEUM OF HISTORY", new Vector3(0, 5.9f, -0.24f), 0f, 0.5f, H("#f0cf6a"));
        Label(D, "WELCOME  -  GRAND HALL OF DISCOVERY", new Vector3(0, 5.25f, -0.24f), 0f, 0.25f, UIKit.Cream);
        Label(D, "ANCIENT ARTIFACTS", new Vector3(-15.7f, 5.4f, 9f), -90f, 0.4f, H("#f0cf6a"));
        Label(D, "DINOSAUR HALL", new Vector3(-15.7f, 5.6f, 23f), -90f, 0.45f, H("#f0cf6a"));
        Label(D, "WEAPONS OF THE ANCIENT WORLD", new Vector3(15.7f, 5.4f, 20f), 90f, 0.4f, H("#f0cf6a"));
        Label(D, "MASTERPIECE GALLERY", new Vector3(0, 6.2f, 31.7f), 0f, 0.45f, H("#f0cf6a"));
        Label(D, "THIS WAY TO THE EXHIBITIONS", new Vector3(0, 4.4f, -9.78f), 0f, 0.18f, UIKit.Cream);
        // reception desk in lobby
        Box("ReceptionDesk", new Vector3(-3.4f, 0.55f, -6.5f), new Vector3(1.0f, 1.1f, 3.2f), mWood, true);
        Box("ReceptionTop", new Vector3(-3.4f, 1.12f, -6.5f), new Vector3(1.2f, 0.06f, 3.4f), mMarbleW);
        Label(D, "INFORMATION", new Vector3(-2.88f, 0.7f, -6.5f), 90f, 0.14f, mGold.color);
        Box("Brochures", new Vector3(-3.4f, 1.17f, -5.6f), new Vector3(0.3f, 0.04f, 0.2f), mCream);
        Cyl("DeskLamp", new Vector3(-3.4f, 1.3f, -7.5f), 0.12f, 0.35f, mGold);
    }

    // ------------------------------------------------------------------ lighting
    void BuildLighting()
    {
        Color warm = new Color(1f, 0.92f, 0.78f);
        var lampMat = Mat(warm, 0.5f, 0f, null, 1, 1, warm * 1.6f);
        foreach (float z in new[] { 5f, 13f, 21f, 29f })
            foreach (float x in new[] { -8f, 0f, 8f })
            {
                Cyl("LampRod", new Vector3(x, 6.4f, z), 0.04f, 1.0f, mGold, false, D);
                Sph("Lamp", new Vector3(x, 5.8f, z), new Vector3(0.45f, 0.3f, 0.45f), lampMat, D);
            }

        // URP point and spot lights use lumen based intensities; sub-4 values
        // were too dim for the enclosed museum.
        foreach (float z in new[] { 6f, 16f, 26f })
            foreach (float x in new[] { -8f, 8f })
                AddLight(D, new Vector3(x, 5.6f, z), LightType.Point, warm, 700f, 13f);
        AddLight(D, new Vector3(0, 5.6f, 11f), LightType.Point, warm, 550f, 12f);
        AddLight(D, new Vector3(0, 5.6f, 20f), LightType.Point, warm, 550f, 12f);
        AddLight(D, new Vector3(0, 6.7f, 26f), LightType.Spot, new Color(1f, 0.96f, 0.88f), 900f, 10f, 38f, LightShadows.Soft);
        AddLight(D, new Vector3(-3f, 4.2f, -5f), LightType.Point, warm, 450f, 9f);
        AddLight(D, new Vector3(3f, 4.2f, -5f), LightType.Point, warm, 450f, 9f);
    }

    // ------------------------------------------------------------------ the empty diamond case (crime scene)
    void BuildDiamondCase()
    {
        Vector3 c = new Vector3(0, 0, 26f);
        Box("CaseBase", c + new Vector3(0, 0.075f, 0), new Vector3(1.7f, 0.15f, 1.7f), mDark, true);
        Box("CasePedestal", c + new Vector3(0, 0.575f, 0), new Vector3(1.2f, 0.85f, 1.2f), mMarbleW, true);
        Box("Cushion", c + new Vector3(0, 1.03f, 0), new Vector3(0.6f, 0.06f, 0.6f), mRed);
        Cyl("Dent", c + new Vector3(0, 1.065f, 0), 0.24f, 0.01f, Mat(H("#3a0610"), 0.1f));
        // three glass panes remain, FRONT pane smashed
        Box("PaneL", c + new Vector3(-0.55f, 1.5f, 0), new Vector3(0.02f, 0.9f, 1.1f), mGlass, true);
        Box("PaneR", c + new Vector3(0.55f, 1.5f, 0), new Vector3(0.02f, 0.9f, 1.1f), mGlass, true);
        Box("PaneBack", c + new Vector3(0, 1.5f, 0.55f), new Vector3(1.1f, 0.9f, 0.02f), mGlass, true);
        Box("PaneTop", c + new Vector3(0, 1.96f, 0), new Vector3(1.12f, 0.02f, 1.12f), mGlass);
        foreach (float x in new[] { -0.55f, 0.55f }) foreach (float z in new[] { -0.55f, 0.55f })
                Box("Post", c + new Vector3(x, 1.5f, z), new Vector3(0.04f, 0.92f, 0.04f), mGold);
        Box("FrameTop", c + new Vector3(0, 1.97f, 0), new Vector3(1.16f, 0.04f, 1.16f), mGold);
        // jagged leftovers at the bottom front
        var shardMat = Glass(new Color(0.85f, 0.95f, 1f, 0.4f), 0.95f);
        for (int i = 0; i < 5; i++)
        {
            float x = -0.45f + i * 0.22f;
            var s = Prim(PrimitiveType.Cube, "Jag", D, c + new Vector3(x, 1.12f, -0.55f), Vector3.one, shardMat, false, new Vector3(0, 0, i * 7f - 14f));
            s.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Shard(new Vector2(-0.07f, 0f), new Vector2(0.07f, 0f), new Vector2(0, 0.2f + 0.08f * (i % 2)), 0.01f);
            s.transform.localEulerAngles = new Vector3(90f, 0, i * 7f - 14f);
        }
        // scattered small shards on the floor
        var rnd = new System.Random(7);
        for (int i = 0; i < 22; i++)
        {
            float x = (float)(rnd.NextDouble() * 2.6 - 1.3), z = 24.4f - (float)rnd.NextDouble() * 1.9f;
            float sz = 0.04f + (float)rnd.NextDouble() * 0.06f;
            var s = Prim(PrimitiveType.Cube, "Glint", D, new Vector3(x, 0.012f, z), Vector3.one, shardMat, false, new Vector3(0, (float)rnd.NextDouble() * 360f, 0));
            s.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Shard(new Vector2(-sz, -sz * 0.5f), new Vector2(sz, 0), new Vector2(0, sz * 1.2f), 0.006f);
        }
        // plaque
        Box("Plaque", c + new Vector3(0, 0.62f, -0.62f), new Vector3(0.7f, 0.22f, 0.02f), mGold);
        Label(D, "THE ETERNAL STAR\n87.4 carats - ON LOAN", c + new Vector3(0, 0.62f, -0.64f), 0f, 0.07f, new Color(0.12f, 0.08f, 0.02f));
        Label(D, "EXHIBIT:  DIAMOND", c + new Vector3(0, 0.46f, -0.64f), 0f, 0.05f, new Color(0.25f, 0.2f, 0.1f), TextAnchor.MiddleCenter, FontStyle.Normal);
        // crime-scene tape and posts
        foreach (float x in new[] { -1.7f, 1.7f }) foreach (float z in new[] { 24.1f, 27.9f })
                Cyl("TapePost", new Vector3(x, 0.5f, z), 0.06f, 1f, mSteel, false, D);
        Box("TapeFront", new Vector3(0, 0.9f, 24.1f), new Vector3(3.4f, 0.07f, 0.01f), mYellow, false, 0f, D);
        Box("TapeBack", new Vector3(0, 0.9f, 27.9f), new Vector3(3.4f, 0.07f, 0.01f), mYellow, false, 0f, D);
        Box("TapeL", new Vector3(-1.7f, 0.9f, 26f), new Vector3(0.01f, 0.07f, 3.8f), mYellow, false, 0f, D);
        Box("TapeR", new Vector3(1.7f, 0.9f, 26f), new Vector3(0.01f, 0.07f, 3.8f), mYellow, false, 0f, D);
        Label(D, "POLICE LINE  -  DO NOT CROSS", new Vector3(0, 0.9f, 24.09f), 0f, 0.05f, Color.black);
    }

    // ------------------------------------------------------------------ the three clues
    void BuildClues()
    {
        // 1) glass fragment next to the empty case
        ClueFactory.Create(EvidenceManager.GlassId, D, new Vector3(1.0f, 0f, 23.4f), 20f);
        ClueFactory.Marker(D, new Vector3(1.45f, 0f, 23.4f), "1", -20f);
        // 2) footprint trail in the exhibition area (only the first print is interactable)
        var print = TexFactory.Footprint();
        var pm = ClueFactory.MatT(print);
        float[,] trail = { { -1.3f, 19.2f }, { -2.6f, 16.3f }, { -3.9f, 13.4f } };
        for (int i = 0; i < 3; i++)
        {
            var q = Prim(PrimitiveType.Quad, "TrailPrint", D, new Vector3(trail[i, 0], 0.014f, trail[i, 1]), new Vector3(0.3f * (i % 2 == 0 ? 1f : -1f), 0.5f, 1f), pm, false, new Vector3(90f, 205f, 0));
        }
        ClueFactory.Create(EvidenceManager.FootprintId, D, new Vector3(-5.2f, 0f, 10.5f), 205f);
        ClueFactory.Marker(D, new Vector3(-4.7f, 0f, 10.9f), "2", 30f);
        // 3) security card on the desk
        var card = ClueFactory.Create(EvidenceManager.CardId, D, new Vector3(13.35f, 0.99f, 3.1f), 20f);
        ClueFactory.Marker(D, new Vector3(13.35f, 0.98f, 2.55f), "3", 90f);
    }

    // ------------------------------------------------------------------ ancient artifacts (west side)
    void GlassTable(Vector3 p, float yaw, string title, string body)
    {
        var g = Group("ArtifactCase", D, p, yaw);
        Box("Base", new Vector3(0, 0.45f, 0), new Vector3(1.5f, 0.9f, 1.5f), mWood, true, 0f, g);
        Box("Top", new Vector3(0, 0.92f, 0), new Vector3(1.6f, 0.04f, 1.6f), mGold, false, 0f, g);
        var glass = Box("Glass", new Vector3(0, 1.33f, 0), new Vector3(1.5f, 0.76f, 1.5f), mGlass, true, 0f, g);
        ExhibitInfo.Add(glass, title, body);
        Box("Cloth", new Vector3(0, 0.95f, 0), new Vector3(1.4f, 0.01f, 1.4f), mRed, false, 0f, g);
    }

    void BuildArtifacts()
    {
        // table 1: pottery
        GlassTable(new Vector3(-12.5f, 0, 6f), 90f, "Greek Pottery", "Red-figure vases painted around 450 BC. They carried wine, oil and water, and often show scenes from myths.");
        var g1 = Group("Pottery", D, new Vector3(-12.5f, 0.97f, 6f));
        Cyl("Vase", new Vector3(0, 0.22f, 0), 0.32f, 0.44f, mBronze, false, g1); Cyl("VaseNeck", new Vector3(0, 0.5f, 0), 0.14f, 0.16f, mBronze, false, g1);
        Cyl("Handle", new Vector3(0.2f, 0.4f, 0), 0.05f, 0.2f, mBronze, false, g1);
        Cyl("Bowl", new Vector3(0.45f, 0.08f, 0.3f), 0.3f, 0.16f, mSand, false, g1);
        // table 2: Egyptian gold mask
        GlassTable(new Vector3(-12.5f, 0, 9f), 90f, "Golden Funerary Mask", "A replica of a royal burial mask. Egyptian craftsmen believed the golden face let the spirit recognise its body.");
        var g2 = Group("Mask", D, new Vector3(-12.5f, 0.97f, 9f));
        Cyl("Stand", new Vector3(0, 0.1f, 0), 0.2f, 0.2f, mDark, false, g2);
        Sph("Face", new Vector3(0, 0.38f, 0), new Vector3(0.3f, 0.38f, 0.2f), mGold, g2);
        Box("Nemes", new Vector3(0, 0.32f, 0.06f), new Vector3(0.44f, 0.5f, 0.1f), Mat(H("#1f4e8c"), 0.5f, 0.3f), false, 0f, g2);
        Box("StripeL", new Vector3(-0.07f, 0.4f, -0.1f), new Vector3(0.05f, 0.03f, 0.02f), mBlack, false, 0f, g2);
        Box("StripeR", new Vector3(0.07f, 0.4f, -0.1f), new Vector3(0.05f, 0.03f, 0.02f), mBlack, false, 0f, g2);
        // table 3: tablets and scrolls
        GlassTable(new Vector3(-12.5f, 0, 12f), 90f, "Clay Tablets & Scrolls", "Mesopotamian cuneiform tablets are some of the oldest writing in the world - mostly receipts, laws and letters.");
        var g3 = Group("Tablets", D, new Vector3(-12.5f, 0.97f, 12f));
        Box("Tablet1", new Vector3(-0.2f, 0.04f, 0), new Vector3(0.28f, 0.06f, 0.36f), mSand, false, 15f, g3);
        Box("Tablet2", new Vector3(0.15f, 0.04f, 0.2f), new Vector3(0.22f, 0.05f, 0.3f), mSand, false, -20f, g3);
        Cyl("Scroll", new Vector3(0.1f, 0.1f, -0.3f), 0.1f, 0.5f, mCream, false, g3, new Vector3(0, 0, 90f));
        // sarcophagus
        var sa = Group("Sarcophagus", D, new Vector3(-14.4f, 0, 3.4f), 90f);
        Box("Body", new Vector3(0, 1.0f, 0), new Vector3(0.9f, 2.0f, 0.55f), mGold, true, 0f, sa);
        Sph("Head", new Vector3(0, 2.1f, 0), new Vector3(0.55f, 0.6f, 0.5f), mGold, sa);
        Box("Collar", new Vector3(0, 1.6f, -0.28f), new Vector3(0.7f, 0.3f, 0.02f), Mat(H("#1f4e8c"), 0.5f, 0.3f), false, 0f, sa);
        ExhibitInfo.Add(sa.GetChild(0).gameObject, "Sarcophagus (replica)", "Nested coffins protected the mummy. The painted face on the lid was meant to look young and divine forever.");
        // small stone steles along the west wall
        for (int i = 0; i < 2; i++)
        {
            float z = 14.4f + i * 1.0f;
            Box("Stele", new Vector3(-14.9f, 0.9f, z), new Vector3(0.25f, 1.8f, 0.7f), mStone, true);
            Label(D, "HIEROGLYPHS", new Vector3(-14.76f, 1.2f, z), -90f, 0.07f, new Color(0.2f, 0.18f, 0.15f));
        }
        // amphorae + coin case on the east side
        foreach (float z in new[] { 10.5f, 12.5f })
        {
            var a = Group("Amphora", D, new Vector3(14.7f, 0, z));
            Cyl("Body", new Vector3(0, 0.5f, 0), 0.5f, 1.0f, mBronze, true, a);
            Cyl("Neck", new Vector3(0, 1.15f, 0), 0.2f, 0.35f, mBronze, false, a);
            Cyl("Handle", new Vector3(0.14f, 1.1f, 0), 0.04f, 0.3f, mBronze, false, a);
        }
        GlassTable(new Vector3(11.5f, 0, 11f), 0f, "Ancient Coins", "Silver drachmas, gold solidi and bronze asses - small coins that tell big stories about trade and empire.");
        for (int i = 0; i < 8; i++) Cyl("Coin", new Vector3(11.1f + (i % 4) * 0.24f, 0.97f, 10.7f + (i / 4) * 0.35f), 0.12f, 0.015f, mGold, false, D);
    }

    // ------------------------------------------------------------------ dinosaur fossil exhibition (west side, far)
    void BuildDino()
    {
        var root = Group("Dino", D, new Vector3(-11.5f, 0, 24f));
        Box("Dais", new Vector3(0, 0.15f, 0), new Vector3(5.5f, 0.3f, 14.5f), mSand, true, 0f, root);
        var bone = mBone;
        float len = 11f;
        // spine, tail tapering to -z, head toward +z
        for (int i = 0; i < 16; i++)
        {
            float t = i / 15f;
            float z = -5.2f + t * len;
            float y = 2.1f + Mathf.Sin(t * Mathf.PI * 0.9f) * 0.6f - (t < 0.3f ? (0.3f - t) * 1.4f : 0f);
            float s = t < 0.3f ? Mathf.Lerp(0.1f, 0.3f, t / 0.3f) : 0.3f - (t - 0.3f) * 0.12f;
            Sph("Vert", new Vector3(0, y, z), new Vector3(s, s, s * 1.1f), bone, root);
            if (t > 0.3f && t < 0.85f && i % 2 == 0)
            {
                foreach (float side in new[] { -1f, 1f })
                    Cyl("Rib", new Vector3(side * 0.42f, y - 0.5f, z), 0.07f, 1.2f, bone, false, root, new Vector3(0, 0, side * 28f));
            }
        }
        // legs
        foreach (float side in new[] { -1f, 1f })
        {
            Cyl("Thigh", new Vector3(side * 0.7f, 1.6f, -0.2f), 0.28f, 1.3f, bone, false, root, new Vector3(25f, 0, side * -6f));
            Cyl("Shin", new Vector3(side * 0.7f, 0.75f, 0.3f), 0.16f, 1.4f, bone, false, root, new Vector3(-20f, 0, 0));
            Box("Foot", new Vector3(side * 0.7f, 0.35f, 0.7f), new Vector3(0.35f, 0.1f, 0.8f), bone, false, 0f, root);
            Cyl("Arm", new Vector3(side * 0.4f, 1.9f, 2.6f), 0.07f, 0.55f, bone, false, root, new Vector3(30f, 0, 0));
        }
        // skull
        Box("Skull", new Vector3(0, 2.7f, 6.1f), new Vector3(0.55f, 0.5f, 1.2f), bone, false, 0f, root);
        Box("Jaw", new Vector3(0, 2.4f, 6.1f), new Vector3(0.45f, 0.14f, 1.1f), bone, false, 0f, root);
        for (int i = 0; i < 7; i++)
            foreach (float side in new[] { -1f, 1f })
                Box("Tooth", new Vector3(side * 0.2f, 2.48f, 5.6f + i * 0.15f), new Vector3(0.04f, 0.1f, 0.04f), mCream, false, 0f, root);
        Sph("EyeSocket", new Vector3(0.28f, 2.8f, 5.8f), new Vector3(0.15f, 0.15f, 0.15f), mBlack, root);
        Sph("EyeSocket", new Vector3(-0.28f, 2.8f, 5.8f), new Vector3(0.15f, 0.15f, 0.15f), mBlack, root);
        ExhibitInfo.Add(root.GetChild(0).gameObject, "Tyrannosaurus rex (replica)", "About 12 metres long and 66 million years old. Its bite was strong enough to crush bone, and its skull is the largest of any land predator.");
        // fossil wall plates
        for (int i = 0; i < 3; i++)
        {
            var f = Cyl("Ammonite", new Vector3(-15.65f, 2.2f + (i % 2) * 0.6f, 18f + i * 2.2f), 1.1f, 0.12f, mStone, false, D, new Vector3(0, 0, 90f));
            Cyl("Ammonite2", new Vector3(-15.58f, 2.2f + (i % 2) * 0.6f, 18f + i * 2.2f), 0.6f, 0.12f, mBone, false, D, new Vector3(0, 0, 90f));
        }
        // ropes
        Rope(new Vector3(-8.7f, 0, 16.3f), new Vector3(-8.7f, 0, 31f));
        Rope(new Vector3(-8.7f, 0, 16.3f), new Vector3(-14f, 0, 16.3f));
        Label(D, "TYRANNOSAURUS REX\nCretaceous Period", new Vector3(-8.65f, 1.3f, 17.5f), -90f, 0.1f, UIKit.Cream);
    }

    void Rope(Vector3 a, Vector3 b)
    {
        foreach (var p in new[] { a, b }) { Cyl("RopePost", p + Vector3.up * 0.45f, 0.07f, 0.9f, mGold, false, D); Sph("RopeKnob", p + Vector3.up * 0.92f, Vector3.one * 0.1f, mGold, D); }
        Vector3 mid = (a + b) / 2f + Vector3.up * 0.8f;
        var dir = b - a;
        Prim(PrimitiveType.Cube, "Rope", D, mid, new Vector3(0.035f, 0.035f, dir.magnitude), mRed, false, Quaternion.LookRotation(dir).eulerAngles);
    }

    // ------------------------------------------------------------------ weapons (east side)
    void Sword(Transform g, Vector3 pos, float roll, float len)
    {
        var s = Group("Sword", g, pos);
        s.localEulerAngles = new Vector3(roll, 0, 0);
        Box("Blade", new Vector3(0, len / 2f + 0.12f, 0), new Vector3(0.02f, len, 0.07f), mSteel, false, 0f, s);
        Box("Guard", new Vector3(0, 0.12f, 0), new Vector3(0.05f, 0.04f, 0.3f), mGold, false, 0f, s);
        Cyl("Grip", new Vector3(0, -0.02f, 0), 0.04f, 0.24f, mDark, false, s);
        Sph("Pommel", new Vector3(0, -0.15f, 0), Vector3.one * 0.07f, mGold, s);
    }

    void Knight(Vector3 pos, float yaw)
    {
        var g = Group("Armor", D, pos, yaw);
        Cyl("Plinth", new Vector3(0, 0.15f, 0), 1.0f, 0.3f, mDark, true, g);
        Cyl("LegL", new Vector3(-0.13f, 0.75f, 0), 0.2f, 0.9f, mSteel, false, g); Cyl("LegR", new Vector3(0.13f, 0.75f, 0), 0.2f, 0.9f, mSteel, false, g);
        Box("Torso", new Vector3(0, 1.5f, 0), new Vector3(0.5f, 0.6f, 0.3f), mSteel, true, 0f, g);
        Sph("Helmet", new Vector3(0, 2.0f, 0), new Vector3(0.28f, 0.34f, 0.3f), mSteel, g);
        Box("Visor", new Vector3(0, 2.0f, -0.14f), new Vector3(0.2f, 0.03f, 0.02f), mBlack, false, 0f, g);
        Cyl("ArmL", new Vector3(-0.36f, 1.5f, 0), 0.14f, 0.6f, mSteel, false, g, new Vector3(0, 0, 8f)); Cyl("ArmR", new Vector3(0.36f, 1.5f, 0), 0.14f, 0.6f, mSteel, false, g, new Vector3(0, 0, -8f));
        Cyl("Spear", new Vector3(0.5f, 1.3f, -0.05f), 0.035f, 2.4f, mWood, false, g);
        Prim(PrimitiveType.Cube, "SpearTip", g, new Vector3(0.5f, 2.6f, -0.05f), new Vector3(0.08f, 0.22f, 0.02f), mSteel, false, new Vector3(0, 0, 0));
        Sph("Plume", new Vector3(0, 2.3f, 0), new Vector3(0.1f, 0.2f, 0.3f), mRed, g);
    }

    void BuildWeapons()
    {
        // wall rack
        var rack = Group("WeaponWall", D, new Vector3(15.75f, 0, 20f));
        Box("Board", new Vector3(0.0f, 2.2f, 0), new Vector3(0.1f, 2.4f, 7f), mWood, true, 0f, rack);
        for (int i = 0; i < 4; i++)
        {
            Sword(rack, new Vector3(-0.1f, 1.7f, -2.6f + i * 1.7f), (i % 2 == 0 ? 1 : -1) * 12f, 1.0f);
        }
        for (int i = 0; i < 3; i++)
        {
            float z = -2.2f + i * 2.2f;
            Cyl("Shield", new Vector3(-0.1f, 3.0f, z), 0.9f, 0.08f, i % 2 == 0 ? mBronze : mRed, false, rack, new Vector3(0, 0, 90f));
            Sph("Boss", new Vector3(-0.17f, 3.0f, z), Vector3.one * 0.22f, mGold, rack);
        }
        ExhibitInfo.Add(rack.GetChild(0).gameObject, "Weapons of the Ancient World", "Bronze and iron swords, round shields and spears used by soldiers across the Mediterranean from 1200 BC to 400 AD.");
        // armour
        Knight(new Vector3(13.2f, 0, 15f), 90f);
        Knight(new Vector3(13.2f, 0, 25.5f), 90f);
        // glass case with swords
        GlassTable(new Vector3(11f, 0, 20f), 0f, "Royal Swords", "Ceremonial swords made for kings and generals. Many were more art than weapon - the jewels were meant to impress.");
        var sg = Group("SwordsInCase", D, new Vector3(11f, 0.97f, 20f));
        for (int i = 0; i < 2; i++)
        {
            var s = Group("Sword", sg, new Vector3(-0.35f + i * 0.55f, 0.05f, 0));
            s.localEulerAngles = new Vector3(90f, 0, 0);
            Box("Blade", new Vector3(0, 0.55f, 0), new Vector3(0.02f, 0.9f, 0.07f), mSteel, false, 0f, s);
            Box("Guard", new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.04f, 0.3f), mGold, false, 0f, s);
            Cyl("Grip", new Vector3(0, -0.1f, 0), 0.04f, 0.24f, mDark, false, s);
        }
        // spear + shield stands
        for (int i = 0; i < 2; i++)
        {
            var st = Group("SpearStand", D, new Vector3(14.6f, 0, 28f + i * 1.2f - 0.6f));
            Box("Stand", new Vector3(0, 0.1f, 0), new Vector3(0.6f, 0.2f, 0.6f), mWood, true, 0f, st);
            Cyl("Spear", new Vector3(0, 1.3f, 0), 0.035f, 2.4f, mWood, false, st);
            Box("Tip", new Vector3(0, 2.6f, 0), new Vector3(0.08f, 0.22f, 0.02f), mSteel, false, 0f, st);
        }
        Label(D, "BRONZE & IRON AGE ARMS", new Vector3(15.74f, 1.3f, 14f), 90f, 0.09f, UIKit.Cream);
    }

    // ------------------------------------------------------------------ sculptures
    void Humanoid(Transform g, Material m, float s, bool armsUp)
    {
        Cyl("LegL", new Vector3(-0.12f * s, 0.45f * s, 0), 0.18f * s, 0.9f * s, m, false, g);
        Cyl("LegR", new Vector3(0.12f * s, 0.45f * s, 0), 0.18f * s, 0.9f * s, m, false, g);
        Box("Hips", new Vector3(0, 0.95f * s, 0), new Vector3(0.4f * s, 0.2f * s, 0.22f * s), m, false, 0f, g);
        Box("Torso", new Vector3(0, 1.28f * s, 0), new Vector3(0.46f * s, 0.5f * s, 0.24f * s), m, false, 0f, g);
        Cyl("Neck", new Vector3(0, 1.58f * s, 0), 0.1f * s, 0.12f * s, m, false, g);
        Sph("Head", new Vector3(0, 1.72f * s, 0), new Vector3(0.22f * s, 0.27f * s, 0.24f * s), m, g);
        float ang = armsUp ? 150f : 6f;
        Cyl("ArmL", new Vector3(-0.32f * s, armsUp ? 1.6f * s : 1.1f * s, 0), 0.12f * s, 0.62f * s, m, false, g, new Vector3(0, 0, -ang));
        Cyl("ArmR", new Vector3(0.32f * s, armsUp ? 1.6f * s : 1.1f * s, 0), 0.12f * s, 0.62f * s, m, false, g, new Vector3(0, 0, ang));
    }

    void Bust(Vector3 p, float yaw, string title, string body)
    {
        var g = Group("Bust", D, p, yaw);
        Box("Pedestal", new Vector3(0, 0.5f, 0), new Vector3(0.7f, 1.0f, 0.7f), mMarbleW, true, 0f, g);
        Box("Cap", new Vector3(0, 1.02f, 0), new Vector3(0.78f, 0.04f, 0.78f), mGold, false, 0f, g);
        Box("Shoulders", new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.22f, 0.26f), mMarbleW, false, 0f, g);
        Cyl("Neck", new Vector3(0, 1.32f, 0), 0.14f, 0.15f, mMarbleW, false, g);
        Sph("Head", new Vector3(0, 1.5f, 0), new Vector3(0.25f, 0.31f, 0.27f), mMarbleW, g);
        Box("Nose", new Vector3(0, 1.49f, -0.14f), new Vector3(0.04f, 0.09f, 0.05f), mMarbleW, false, 0f, g);
        ExhibitInfo.Add(g.GetChild(0).gameObject, title, body);
    }

    void BuildStatues()
    {
        Bust(new Vector3(-5f, 0, 7f), 20f, "Bust of a Roman Emperor", "Carved from white marble around 100 AD. Emperors used portrait busts to spread their image across the empire.");
        Bust(new Vector3(5f, 0, 7f), -20f, "Bust of a Greek Philosopher", "Greek thinkers were remembered with statues long after their deaths. Their ideas still shape how we reason today.");
        Bust(new Vector3(-5f, 0, 16f), 10f, "Bust of a Queen", "A queen of the ancient Nile, shown with a tall crown. Her reign brought peace and great temples.");
        Bust(new Vector3(5f, 0, 16f), -10f, "Bust of a Poet", "The laurel wreath marks a poet honoured by his city.");
        // large standing statues
        foreach (float x in new[] { -4.8f, 4.8f })
        {
            var g = Group("Statue", D, new Vector3(x, 0, 22.5f), x < 0 ? 15f : -15f);
            Box("Plinth", new Vector3(0, 0.35f, 0), new Vector3(1.3f, 0.7f, 1.3f), mMarbleW, true, 0f, g);
            var h = Group("Figure", g, new Vector3(0, 0.7f, 0));
            Humanoid(h, mMarbleW, 1.35f, x > 0);
            ExhibitInfo.Add(g.GetChild(0).gameObject, x < 0 ? "Statue of a Hero" : "Statue of a Victor", "Life-size marble figures like this once stood in temples and public squares. Many were originally painted in bright colours.");
        }
        // lobby statue
        var lg = Group("LobbyStatue", D, new Vector3(3.4f, 0, -6.5f), -90f);
        Cyl("Plinth", new Vector3(0, 0.3f, 0), 1.1f, 0.6f, mMarbleW, true, lg);
        var lh = Group("Figure", lg, new Vector3(0, 0.6f, 0));
        Humanoid(lh, mBronze, 1.2f, false);
    }

    // ------------------------------------------------------------------ paintings
    void Painting(Vector3 wallPoint, float yaw, float w, float h, int seed, string title = null)
    {
        Vector3 n = Quaternion.Euler(0, yaw, 0) * Vector3.back;
        Box("Frame", wallPoint + n * 0.04f, new Vector3(w + 0.22f, h + 0.22f, 0.08f), mGold, false, yaw, S);
        Prim(PrimitiveType.Quad, "Canvas", S, wallPoint + n * 0.085f, new Vector3(w, h, 1f), Mat(Color.white, 0.25f, 0f, TexFactory.Painting(seed)), false, new Vector3(0, yaw, 0));
        Box("PicLight", wallPoint + n * 0.2f + Vector3.up * (h / 2f + 0.25f), new Vector3(0.5f, 0.05f, 0.1f), Mat(mGold.color, 0.7f, 0.5f, null, 1, 1, new Color(1f, 0.9f, 0.6f) * 0.8f), false, yaw, S);
        if (title != null) Label(D, title, wallPoint + n * 0.07f + Vector3.down * (h / 2f + 0.3f), yaw, 0.07f, UIKit.Cream, TextAnchor.MiddleCenter, FontStyle.Italic);
    }

    void BuildPaintings()
    {
        Painting(new Vector3(0, 3.6f, 31.8f), 0f, 4.2f, 2.8f, 101, "\"Sunrise over the Valley\"  -  oil on canvas");
        Painting(new Vector3(-9f, 3.6f, 31.8f), 0f, 2.6f, 1.9f, 102);
        Painting(new Vector3(9f, 3.6f, 31.8f), 0f, 2.6f, 1.9f, 103);
        Painting(new Vector3(-15.8f, 4.2f, 19.5f), -90f, 2.2f, 1.6f, 104);
        Painting(new Vector3(-15.8f, 4.2f, 29f), -90f, 2.2f, 1.6f, 105);
        Painting(new Vector3(15.8f, 3.4f, 9f), 90f, 2.4f, 1.8f, 106, "\"The Harbour at Dusk\"");
        Painting(new Vector3(15.8f, 3.4f, 30f), 90f, 2.0f, 1.5f, 107);
        Painting(new Vector3(-15.8f, 3.4f, 3f), -90f, 1.8f, 1.4f, 108);
        Painting(new Vector3(-5.9f, 2.8f, -4f), 90f, 1.8f, 1.3f, 109);
        Painting(new Vector3(5.9f, 2.8f, -4f), -90f, 1.8f, 1.3f, 110);
        Painting(new Vector3(-10.5f, 3.6f, 0.22f), 180f, 2.2f, 1.6f, 111);
        Painting(new Vector3(10.5f, 3.6f, 0.22f), 180f, 2.2f, 1.6f, 112);
    }

    // ------------------------------------------------------------------ security desk (clue 3 lives here)
    void BuildSecurityDesk()
    {
        var cctv = new Texture2D[] { TexFactory.CCTV(1), TexFactory.CCTV(2), TexFactory.CCTV(3, true) };
        Box("DeskBody", new Vector3(13.7f, 0.45f, 4f), new Vector3(1.1f, 0.9f, 3.8f), mDark, true);
        Box("DeskTop", new Vector3(13.5f, 0.95f, 4f), new Vector3(1.4f, 0.06f, 4.0f), mWood, true);
        Label(D, "SECURITY DESK", new Vector3(12.78f, 0.5f, 4f), 90f, 0.14f, mGold.color);
        string[] cams = { "CAM 01  LOBBY", "CAM 02  MAIN HALL", "CAM 03  OFFLINE" };
        for (int i = 0; i < 3; i++)
        {
            float z = 2.9f + i * 1.1f;
            Box("MonitorBody", new Vector3(13.85f, 1.35f, z), new Vector3(0.06f, 0.44f, 0.7f), mBlack);
            Prim(PrimitiveType.Quad, "Screen", S, new Vector3(13.81f, 1.35f, z), new Vector3(0.64f, 0.38f, 1f), Mat(Color.white, 0.4f, 0f, cctv[i], 1, 1, Color.white * 1.1f), false, new Vector3(0, 90f, 0));
            Box("MonitorStand", new Vector3(13.9f, 1.1f, z), new Vector3(0.05f, 0.2f, 0.08f), mBlack);
            var tm = Label(D, cams[i], new Vector3(13.8f, 1.2f, z - 0.0f), 90f, 0.03f, new Color(0.6f, 1f, 0.7f));
            tm.gameObject.AddComponent<TimeLabel>().prefix = cams[i].Substring(0, 6);
        }
        Box("Keyboard", new Vector3(13.2f, 0.99f, 4.0f), new Vector3(0.18f, 0.02f, 0.5f), mBlack);
        Sph("Mouse", new Vector3(13.2f, 0.995f, 4.6f), new Vector3(0.06f, 0.03f, 0.1f), mBlack);
        // paperwork and mug
        Box("Papers", new Vector3(13.25f, 0.985f, 3.4f), new Vector3(0.22f, 0.01f, 0.3f), mCream, false, 10f);
        Box("Clipboard", new Vector3(13.3f, 0.99f, 5.2f), new Vector3(0.24f, 0.015f, 0.34f), mWood, false, -15f);
        Cyl("Mug", new Vector3(13.1f, 1.04f, 5.5f), 0.08f, 0.12f, Mat(H("#b53a2e"), 0.5f), false, D);
        // chair
        var ch = Group("Chair", D, new Vector3(12.3f, 0, 4.1f), 20f);
        Cyl("Seat", new Vector3(0, 0.52f, 0), 0.5f, 0.08f, mBlack, false, ch);
        Box("Back", new Vector3(-0.22f, 0.85f, 0), new Vector3(0.07f, 0.55f, 0.5f), mBlack, false, 0f, ch);
        Cyl("Pole", new Vector3(0, 0.27f, 0), 0.06f, 0.5f, mSteel, false, ch);
        Box("Base1", new Vector3(0, 0.04f, 0), new Vector3(0.55f, 0.04f, 0.07f), mBlack, false, 0f, ch);
        Box("Base2", new Vector3(0, 0.04f, 0), new Vector3(0.07f, 0.04f, 0.55f), mBlack, false, 0f, ch);
        // desk lamp light
        AddLight(D, new Vector3(13.2f, 1.7f, 3.3f), LightType.Point, new Color(1f, 0.85f, 0.6f), 1.0f, 4f);
        // staff door
        Box("StaffDoorFrame", new Vector3(15.8f, 1.2f, 9.5f), new Vector3(0.12f, 2.5f, 1.5f), mGold);
        Box("StaffDoor", new Vector3(15.72f, 1.15f, 9.5f), new Vector3(0.1f, 2.3f, 1.3f), Mat(H("#3a3f48"), 0.5f, 0.6f), true);
        Sph("DoorLED", new Vector3(15.63f, 1.5f, 8.7f), Vector3.one * 0.08f, Mat(Color.red, 0.5f, 0, null, 1, 1, Color.red * 2f), D);
        Label(D, "SECURITY OFFICE\nSTAFF ONLY", new Vector3(15.65f, 2.7f, 9.5f), 90f, 0.14f, new Color(1f, 0.8f, 0.7f));
    }

    // ------------------------------------------------------------------ decoration
    void Plant(Vector3 p)
    {
        var g = Group("Plant", D, p);
        Cyl("Pot", new Vector3(0, 0.3f, 0), 0.5f, 0.6f, mPot, true, g);
        Cyl("Soil", new Vector3(0, 0.6f, 0), 0.44f, 0.04f, Mat(H("#2a1a10"), 0.1f), false, g);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Sph("Leaf", new Vector3(Mathf.Cos(a) * 0.25f, 1.0f + (i % 3) * 0.2f, Mathf.Sin(a) * 0.25f), new Vector3(0.45f, 0.6f, 0.45f), mLeaf, g);
        }
    }

    void Bench(Vector3 p, float yaw)
    {
        var g = Group("Bench", D, p, yaw);
        Box("Seat", new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.08f, 0.5f), mWood, true, 0f, g);
        Box("LegL", new Vector3(-0.7f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.4f), mDark, false, 0f, g);
        Box("LegR", new Vector3(0.7f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.4f), mDark, false, 0f, g);
    }

    void BuildDecor()
    {
        foreach (var p in new[] { new Vector3(-14.4f, 0, 0.9f), new Vector3(14.4f, 0, 0.9f), new Vector3(-14.4f, 0, 31f), new Vector3(14.4f, 0, 31f), new Vector3(-5.2f, 0, -9f), new Vector3(5.2f, 0, -9f), new Vector3(-14.3f, 0, 15.8f) })
            Plant(p);
        Bench(new Vector3(-2.9f, 0, 9f), 90f);
        Bench(new Vector3(2.9f, 0, 9f), 90f);
        Bench(new Vector3(-2.9f, 0, 23f), 90f);
        Bench(new Vector3(2.9f, 0, 23f), 90f);
        Rope(new Vector3(-5.7f, 0, -1.5f), new Vector3(-5.7f, 0, -9f));
        // fire extinguisher + exit sign
        Cyl("Extinguisher", new Vector3(15.5f, 0.8f, 6.5f), 0.18f, 0.5f, Mat(H("#b11b1b"), 0.5f), false, D);
        Box("ExitSign", new Vector3(0, 4.55f, 0.22f), new Vector3(0.8f, 0.25f, 0.05f), Mat(H("#0b6b2a"), 0.4f, 0, null, 1, 1, new Color(0.1f, 0.9f, 0.3f) * 1.5f), false, 0f, D);
        Label(D, "EXIT", new Vector3(0, 4.55f, 0.18f), 0f, 0.14f, Color.white);
    }

    void Board(Vector3 p, float yaw, string title, string shortText, string body)
    {
        var g = Group("Board", D, p, yaw);
        Box("Frame", new Vector3(0, 1.1f, 0), new Vector3(1.3f, 1.0f, 0.06f), mDark, true, 0f, g);
        Box("Panel", new Vector3(0, 1.1f, -0.035f), new Vector3(1.2f, 0.9f, 0.01f), mCream, false, 0f, g);
        Box("LegL", new Vector3(-0.5f, 0.3f, 0), new Vector3(0.05f, 0.6f, 0.2f), mDark, false, 0f, g);
        Box("LegR", new Vector3(0.5f, 0.3f, 0), new Vector3(0.05f, 0.6f, 0.2f), mDark, false, 0f, g);
        Label(g, title, new Vector3(0, 1.4f, -0.045f), 0f, 0.09f, new Color(0.35f, 0.1f, 0.12f));
        Label(g, shortText, new Vector3(0, 1.1f, -0.045f), 0f, 0.055f, new Color(0.15f, 0.15f, 0.18f), TextAnchor.MiddleCenter, FontStyle.Normal);
        ExhibitInfo.Add(g.GetChild(0).gameObject, title, body);
    }

    void BuildBoards()
    {
        Board(new Vector3(-2.2f, 0, -8.5f), 0f, "WELCOME", "Open daily 9am - 6pm\nPlease do not touch\nthe glass cases", "Welcome to the National Museum of History. Tonight the Eternal Star diamond vanished from the Grand Hall. Detective: search the halls for clues.");
        Board(new Vector3(7f, 0, 12f), 90f, "HOW DIAMONDS FORM", "Carbon + heat + pressure\n150 km underground\nover a billion years", "Diamonds form in the Earth's mantle at crushing pressure and are carried to the surface by volcanic eruptions. The Eternal Star is a rare blue-white stone of 87.4 carats.");
        Board(new Vector3(-7f, 0, 28f), -90f, "SECURITY AT THE MUSEUM", "Alarm system  |  CCTV\nStaff shift codes\nNight guard rounds", "Every staff member has a shift code printed on their boot tags and a staff access card for the security terminal. The terminal login is the exhibit word plus the shift code.");
    }

    // ------------------------------------------------------------------ grabbable artifacts on open pedestals
    GameObject Grab(string name, string desc, Vector3 pedestalPos, System.Action<Transform> build)
    {
        var ped = Group("OpenPedestal", D, pedestalPos);
        Box("Col", new Vector3(0, 0.5f, 0), new Vector3(0.6f, 1.0f, 0.6f), mMarbleW, true, 0f, ped);
        Box("Cap", new Vector3(0, 1.02f, 0), new Vector3(0.7f, 0.04f, 0.7f), mGold, false, 0f, ped);
        var go = new GameObject("Grab_" + name);
        go.transform.SetParent(D, false);
        go.transform.position = pedestalPos + new Vector3(0, 1.04f, 0);
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 1f;
        var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(0.3f, 0.3f, 0.3f); bc.center = new Vector3(0, 0.15f, 0);
        var gb = go.AddComponent<Grabbable>(); gb.itemName = name; gb.description = desc;
        build(go.transform);
        return go;
    }

    void BuildGrabbables()
    {
        Grab("Clay Vase", "Painted pottery. Touching is a rare treat - please handle gently.", new Vector3(-3f, 0, 4.5f), t =>
        { Cyl("Body", new Vector3(0, 0.12f, 0), 0.22f, 0.24f, mBronze, false, t); Cyl("Neck", new Vector3(0, 0.28f, 0), 0.1f, 0.12f, mBronze, false, t); });
        Grab("Bronze Helmet", "A replica Corinthian helmet. The crest marked the wearer's rank.", new Vector3(3f, 0, 4.5f), t =>
        { Sph("Dome", new Vector3(0, 0.14f, 0), new Vector3(0.24f, 0.26f, 0.28f), mBronze, t); Box("Crest", new Vector3(0, 0.3f, 0), new Vector3(0.03f, 0.12f, 0.26f), mRed, false, 0f, t); });
        Grab("Stone Tablet", "A carved tablet. The symbols are too worn to read.", new Vector3(-3f, 0, 19f), t =>
        { Box("Slab", new Vector3(0, 0.15f, 0), new Vector3(0.26f, 0.3f, 0.05f), mStone, false, 0f, t); });
        Grab("Golden Idol", "A small idol said to bring good fortune to whoever holds it.", new Vector3(3f, 0, 19f), t =>
        { Sph("Head", new Vector3(0, 0.26f, 0), Vector3.one * 0.12f, mGold, t); Cyl("Body", new Vector3(0, 0.1f, 0), 0.14f, 0.2f, mGold, false, t); });
    }
}
