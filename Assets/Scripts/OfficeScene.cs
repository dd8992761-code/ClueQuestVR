using UnityEngine;
using static ProcBuilder;

/// <summary>Chapter 2: the security office with the interactive computer, CCTV wall and documents.</summary>
public class OfficeScene : MonoBehaviour
{
    Transform S, D;
    GameManager G;
    PlayerController player;
    UIManager ui;
    ComputerPuzzle puzzle;
    Material mDark, mWood, mGold, mMetal, mBlack, mCream, mLeaf;

    GameObject Box(string n, Vector3 p, Vector3 s, Material m, bool col = false, float yaw = 0f, Transform par = null) { return Prim(PrimitiveType.Cube, n, par ?? S, p, s, m, col, new Vector3(0, yaw, 0)); }
    GameObject Cyl(string n, Vector3 p, float d, float h, Material m, bool col = false, Transform par = null) { return Prim(PrimitiveType.Cylinder, n, par ?? S, p, new Vector3(d, h * 0.5f, d), m, col); }

    void Start()
    {
        G = GameManager.Ensure();
        G.BeginScene(true);
        ClearCaches();
        QualitySettings.pixelLightCount = 6;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.33f, 0.35f, 0.4f);
        RenderSettings.fog = false;
        S = new GameObject("Office_Static").transform;
        D = new GameObject("Office_Dynamic").transform;
        mDark = Mat(H("#23262d"), 0.4f); mWood = Mat(Color.white, 0.4f, 0f, TexFactory.Wood(), 2, 1);
        mGold = Mat(H("#d4af37"), 0.8f, 0.9f); mMetal = Mat(H("#9aa3ad"), 0.7f, 0.8f);
        mBlack = Mat(H("#0c0c0e"), 0.5f); mCream = Mat(H("#efe9d8"), 0.2f); mLeaf = Mat(H("#2f6b3a"), 0.3f);

        BuildRoom(); BuildDesk(); BuildCCTV(); BuildProps();
        try { StaticBatchingUtility.Combine(S.gameObject); } catch { }

        player = PlayerController.Create(new Vector3(3.2f, 0, 1.4f), -22f, G.IsVR, true);
        player.gameObject.AddComponent<PlayerInteraction>().player = player;
        ui = UIManager.Create(player.cam, G.IsVR, true);
        G.Fader.Attach(player.cam);
        G.Audio.PlayMusic(); G.Audio.PlayAmbience();
        G.Fader.FadeIn();

        if (!G.Evidence.HasAll)
        {
            ui.SetObjective("Evidence missing");
            ui.ShowDialog("CHAPTER 2 LOCKED",
                "The security terminal will not open without the full evidence file.\n\nYou have collected " + G.Evidence.Count + "/3 clues. Return to the museum and find the rest.",
                UIKit.Bad, false,
                new DialogButton("RETURN TO MUSEUM", () => G.Chapters.Load(ChapterManager.Chapter1Scene), false),
                new DialogButton("MAIN MENU", () => G.Chapters.ReturnToMenu(), false));
            return;
        }
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Play("C2_Welcome");
        ui.SetObjective(G.Saves.Data.puzzleSolved ? "Read the report and complete the investigation" : "Log in to the security computer");
        if (G.Saves.Data.chapter2Complete) ShowFinal();
        else ui.ShowDialog("CHAPTER 2: THE SECURITY TERMINAL",
            "The trail leads to the museum's security office. The monitors show the empty halls, and the main terminal is locked behind a login.\n\nWalk to the desk and use the computer. The password is hidden in the clues you collected:\n  - the word on the glass fragment\n  - the code stamped in the footprint\n  - the card that opens the terminal\n\nCombine them to unlock the security report.",
            UIKit.Gold, false, new DialogButton("BEGIN", null, true));
    }

void FinishChapter2()
    {
        G.Chapters.CompleteChapter2();
        G.Audio.Play("Success");
        ui.SetObjective("Chapter 3: CCTV Investigation");
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C2_Complete");
        ui.ShowDialog("COMPUTER ACCESS GRANTED",
            "The security system is unlocked. Four CCTV recordings are ready to investigate.",
            UIKit.Good, false,
            new DialogButton("CONTINUE TO CHAPTER 3", () => G.Chapters.Load(Chapter3Scene.SceneName), false));
    }

    void ShowFinal()
    {
        string list = "";
        foreach (var c in G.Evidence.CollectedClues()) list += "   [x]  " + c.title + "\n";
        ui.ShowDialog("CHAPTER 2 COMPLETED",
            "<b><color=#f5c75c>INVESTIGATION PROGRESS</color></b>\n  Chapter 1 - Museum Investigation:  COMPLETE\n  Chapter 2 - Security Computer:  COMPLETE\n\n<b><color=#f5c75c>EVIDENCE COLLECTED  3/3</color></b>\n" + list +
            "\nThe security report shows an insider used the staff credentials. Who?\n\n<b><color=#7fdcff>NEXT CHAPTER: COMING SOON</color></b>",
            UIKit.Good, false, new DialogButton("RETURN TO MAIN MENU", () => G.Chapters.ReturnToMenu(), false));
    }

    void BuildRoom()
    {
        var floor = Mat(Color.white, 0.3f, 0f, TexFactory.Noise(H("#3a3d44"), H("#4a4e57")), 5, 4);
        var wall = Mat(Color.white, 0.1f, 0f, TexFactory.Noise(H("#cfd4d6"), H("#bfc6c9")), 2, 1);
        Box("Floor", new Vector3(0, -0.1f, 4), new Vector3(10.8f, 0.2f, 8.8f), floor, true);
        Box("Ceiling", new Vector3(0, 3.5f, 4), new Vector3(10.8f, 0.2f, 8.8f), Mat(H("#e6e8ea"), 0.1f));
        Box("WallN", new Vector3(0, 1.7f, 8.2f), new Vector3(10.8f, 3.4f, 0.4f), wall, true);
        Box("WallS", new Vector3(0, 1.7f, -0.2f), new Vector3(10.8f, 3.4f, 0.4f), wall, true);
        Box("WallW", new Vector3(-5.2f, 1.7f, 4), new Vector3(0.4f, 3.4f, 8.8f), wall, true);
        Box("WallE", new Vector3(5.2f, 1.7f, 4), new Vector3(0.4f, 3.4f, 8.8f), wall, true);
        Box("Baseboard", new Vector3(0, 0.1f, 7.95f), new Vector3(10, 0.2f, 0.06f), mDark);
        // door (south wall)
        Box("DoorFrame", new Vector3(3.4f, 1.1f, 0.02f), new Vector3(1.2f, 2.3f, 0.1f), mDark);
        Box("DoorSlab", new Vector3(3.4f, 1.05f, 0.06f), new Vector3(1.0f, 2.1f, 0.06f), mWood);
        Label(D, "SECURITY OFFICE", new Vector3(3.4f, 2.55f, 0.1f), 180f, 0.11f, UIKit.Cream);
        // window with night city (east wall)
        Box("WindowFrame", new Vector3(5.0f, 2.0f, 6.2f), new Vector3(0.1f, 1.5f, 2.2f), mDark);
        Box("WindowPane", new Vector3(4.96f, 2.0f, 6.2f), new Vector3(0.05f, 1.3f, 2.0f), Mat(H("#0a1830"), 0.9f, 0, null, 1, 1, new Color(0.05f, 0.1f, 0.25f)));
        for (int i = 0; i < 14; i++) Box("CityLight", new Vector3(4.92f, 1.55f + (i % 3) * 0.2f, 5.4f + i * 0.12f), new Vector3(0.02f, 0.05f, 0.06f), Mat(H("#ffd98a"), 0.1f, 0, null, 1, 1, new Color(1f, 0.8f, 0.4f) * 1.5f));
        Sph("Moon", new Vector3(4.92f, 2.5f, 6.9f), Vector3.one * 0.18f, Mat(H("#f2f2e6"), 0.1f, 0, null, 1, 1, Color.white));
        // lights
        var panelLight = Mat(Color.white, 0.2f, 0f, null, 1, 1, Color.white * 1.4f);
        foreach (float z in new[] { 2f, 6f })
        {
            Box("CeilingPanel", new Vector3(0, 3.38f, z), new Vector3(2.4f, 0.04f, 0.8f), panelLight);
            AddLight(D, new Vector3(0, 3.1f, z), LightType.Point, new Color(0.9f, 0.95f, 1f), 1.1f, 9f);
        }
        AddLight(D, new Vector3(0, 1.5f, 6.0f), LightType.Point, new Color(0.4f, 0.8f, 1f), 0.8f, 3.5f);
    }


    void Sph(string n, Vector3 p, Vector3 s, Material m) { Prim(PrimitiveType.Sphere, n, S, p, s, m); }

    void BuildDesk()
    {
        Box("DeskTop", new Vector3(0, 0.75f, 6.6f), new Vector3(3.4f, 0.06f, 1.3f), mWood, true);
        Box("DrawerL", new Vector3(-1.4f, 0.37f, 6.6f), new Vector3(0.5f, 0.74f, 1.2f), mDark, true);
        Box("DrawerR", new Vector3(1.4f, 0.37f, 6.6f), new Vector3(0.5f, 0.74f, 1.2f), mDark, true);
        Box("Modesty", new Vector3(0, 0.45f, 7.1f), new Vector3(2.3f, 0.6f, 0.04f), mDark);
        Box("Tower", new Vector3(0.9f, 0.22f, 6.9f), new Vector3(0.2f, 0.4f, 0.45f), mBlack);

        // monitor (interactive)
        var comp = new GameObject("Computer");
        comp.transform.SetParent(D, false);
        comp.transform.position = new Vector3(0, 1.2f, 6.8f);
        var bc = comp.AddComponent<BoxCollider>(); bc.size = new Vector3(1.3f, 0.9f, 0.9f);
        puzzle = comp.AddComponent<ComputerPuzzle>();
        puzzle.onCompleted = FinishChapter2;
        Box("MonitorBezel", new Vector3(0, 1.2f, 6.88f), new Vector3(0.95f, 0.58f, 0.05f), mBlack, false, 0f, comp.transform);
        Box("MonitorScreen", new Vector3(0, 1.2f, 6.85f), new Vector3(0.88f, 0.5f, 0.01f), Mat(H("#06202e"), 0.6f, 0, null, 1, 1, new Color(0.05f, 0.35f, 0.5f) * 1.3f), false, 0f, comp.transform);
        Box("MonitorNeck", new Vector3(0, 0.95f, 6.9f), new Vector3(0.08f, 0.3f, 0.06f), mBlack, false, 0f, comp.transform);
        Box("MonitorBase", new Vector3(0, 0.79f, 6.85f), new Vector3(0.4f, 0.02f, 0.25f), mBlack, false, 0f, comp.transform);
        Label(comp.transform, "SECURITY TERMINAL\nLOGIN REQUIRED", new Vector3(0, 1.22f, 6.83f), 0f, 0.07f, new Color(0.5f, 0.95f, 1f));
        Label(comp.transform, "Press [E] to use", new Vector3(0, 1.05f, 6.83f), 0f, 0.04f, new Color(0.7f, 0.8f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Normal);
        // keyboard
        Box("Keyboard", new Vector3(0, 0.79f, 6.25f), new Vector3(0.5f, 0.02f, 0.17f), mBlack);
        for (int r = 0; r < 4; r++) for (int c = 0; c < 12; c++)
                Box("Key", new Vector3(-0.22f + c * 0.04f, 0.806f, 6.2f + r * 0.035f), new Vector3(0.03f, 0.01f, 0.026f), mMetal);
        Prim(PrimitiveType.Sphere, "Mouse", S, new Vector3(0.45f, 0.795f, 6.3f), new Vector3(0.06f, 0.03f, 0.1f), mBlack);
        // paperwork
        Box("Papers", new Vector3(-1.1f, 0.785f, 6.4f), new Vector3(0.3f, 0.02f, 0.4f), mCream, false, 12f);
        var cb = Box("Clipboard", new Vector3(-1.45f, 0.79f, 6.3f), new Vector3(0.26f, 0.02f, 0.36f), mWood, true, -18f, D);
        ExhibitInfo.Add(cb, "Guard Duty Roster", "NIGHT SHIFT - Shift code 123.\nGuard 1: Main Hall    Guard 2: Lobby\nGuard 3: Control Room (terminal admin)\nNote: Cameras 3 and 4 scheduled for maintenance 01:10 - 01:21.");
        Cyl("Mug", new Vector3(1.3f, 0.84f, 6.4f), 0.08f, 0.12f, Mat(H("#b53a2e"), 0.5f), false, D);
        // chair
        var ch = Group("Chair", D, new Vector3(0.1f, 0, 5.4f), 200f);
        Cyl("Seat", new Vector3(0, 0.5f, 0), 0.5f, 0.08f, mBlack, false, ch);
        Box("Back", new Vector3(0, 0.85f, 0.23f), new Vector3(0.48f, 0.55f, 0.07f), mBlack, false, 0f, ch);
        Cyl("Pole", new Vector3(0, 0.26f, 0), 0.06f, 0.46f, mMetal, false, ch);
        Box("Base1", new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.04f, 0.07f), mBlack, false, 0f, ch);
        Box("Base2", new Vector3(0, 0.05f, 0), new Vector3(0.07f, 0.04f, 0.6f), mBlack, false, 0f, ch);
        Box("Base3", new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.04f, 0.07f), mBlack, false, 45f, ch);
        AddLight(D, new Vector3(-1.3f, 1.3f, 6.2f), LightType.Point, new Color(1f, 0.85f, 0.6f), 0.8f, 3f);
        Cyl("LampStem", new Vector3(-1.3f, 0.95f, 6.5f), 0.03f, 0.35f, mMetal, false, D);
        Prim(PrimitiveType.Sphere, "LampHead", D, new Vector3(-1.3f, 1.2f, 6.4f), new Vector3(0.2f, 0.12f, 0.2f), Mat(H("#f2e3b8"), 0.3f, 0, null, 1, 1, new Color(1f, 0.85f, 0.5f)));
    }

    void BuildCCTV()
    {
        string[] names = { "CAM 01  LOBBY", "CAM 02  MAIN HALL", "CAM 03  EAST WING", "CAM 04  CASE A-1", "CAM 05  STAFF DOOR", "CAM 06  LOADING" };
        bool[] off = { false, false, true, true, false, false };
        Box("CCTVBoard", new Vector3(-5.0f, 1.9f, 4.2f), new Vector3(0.08f, 2.1f, 4.6f), mBlack, false, 0f, S);
        for (int i = 0; i < 6; i++)
        {
            int col = i % 3, row = i / 3;
            float z = 2.9f + col * 1.45f, y = 2.4f - row * 0.95f;
            var tex = TexFactory.CCTV(i + 4, off[i]);
            Prim(PrimitiveType.Quad, "CCTVScreen", S, new Vector3(-4.94f, y, z), new Vector3(1.3f, 0.78f, 1f), Mat(Color.white, 0.4f, 0, tex, 1, 1, Color.white * 1.2f), false, new Vector3(0, -90f, 0));
            var tm = Label(D, names[i], new Vector3(-4.92f, y - 0.31f, z), -90f, 0.045f, off[i] ? new Color(1f, 0.4f, 0.35f) : new Color(0.6f, 1f, 0.7f), TextAnchor.MiddleCenter);
            if (off[i]) tm.text = names[i] + "\nOFFLINE"; else tm.gameObject.AddComponent<TimeLabel>().prefix = names[i].Substring(0, 6);
        }
        Label(D, "CCTV CONTROL", new Vector3(-4.92f, 3.2f, 4.2f), -90f, 0.14f, UIKit.Cream);
    }

    void BuildProps()
    {
        // pinboard with case notes (east wall)
        var pb = Box("Pinboard", new Vector3(5.0f, 1.8f, 2.6f), new Vector3(0.08f, 1.5f, 2.2f), Mat(H("#9b7a4c"), 0.1f), true, 0f, D);
        ExhibitInfo.Add(pb, "Case Board", "THE ETERNAL STAR - 87.4 ct.\nLast seen 23:58. Case smashed, alarm silent.\nBoot prints in the exhibition hall. Staff access card found on the desk.\nQuestion: who had the shift code?");
        for (int i = 0; i < 6; i++)
            Box("Note", new Vector3(4.94f, 1.5f + (i % 3) * 0.35f, 1.8f + (i / 3) * 1.1f), new Vector3(0.02f, 0.28f, 0.34f), Mat(i % 2 == 0 ? H("#f4e89a") : H("#bfe3f5"), 0.1f), false, 0f, D);
        Label(D, "THE MISSING DIAMOND", new Vector3(4.93f, 2.45f, 2.6f), 90f, 0.09f, new Color(0.3f, 0.05f, 0.05f));
        var rs = Box("RedString", new Vector3(4.93f, 1.85f, 2.2f), new Vector3(0.01f, 0.01f, 1.2f), Mat(Color.red, 0.1f), false, 0f, D);
        // filing cabinets + shelf
        for (int i = 0; i < 2; i++)
        {
            Box("Cabinet", new Vector3(-3.6f + i * 0.7f, 0.65f, 7.6f), new Vector3(0.6f, 1.3f, 0.6f), mMetal, true);
            for (int d = 0; d < 3; d++) Box("DrawerLine", new Vector3(-3.6f + i * 0.7f, 0.3f + d * 0.4f, 7.29f), new Vector3(0.5f, 0.02f, 0.01f), mBlack);
        }
        Box("Shelf", new Vector3(3.6f, 1.0f, 7.8f), new Vector3(1.6f, 2.0f, 0.4f), mWood, true);
        for (int r = 0; r < 4; r++) for (int b = 0; b < 8; b++)
                Box("Book", new Vector3(2.95f + b * 0.2f, 0.3f + r * 0.5f, 7.58f), new Vector3(0.12f, 0.3f + (b % 3) * 0.04f, 0.2f), Mat(Color.HSVToRGB((b * 0.13f + r * 0.2f) % 1f, 0.5f, 0.55f), 0.3f), false, 0f, S);
        // water cooler + plant
        Cyl("Cooler", new Vector3(-4.5f, 0.55f, 0.8f), 0.4f, 1.1f, mMetal, true);
        Cyl("Bottle", new Vector3(-4.5f, 1.3f, 0.8f), 0.3f, 0.45f, Glass(new Color(0.6f, 0.8f, 1f, 0.4f)));
        Cyl("Pot", new Vector3(4.5f, 0.3f, 7.5f), 0.5f, 0.6f, Mat(H("#7b4a2d"), 0.3f), true);
        for (int i = 0; i < 5; i++) Prim(PrimitiveType.Sphere, "Leaf", S, new Vector3(4.5f + Mathf.Cos(i * 1.25f) * 0.2f, 0.9f + (i % 3) * 0.2f, 7.5f + Mathf.Sin(i * 1.25f) * 0.2f), new Vector3(0.4f, 0.55f, 0.4f), mLeaf);
        // framed notice
        Box("NoticeFrame", new Vector3(-1.8f, 2.3f, 7.95f), new Vector3(1.0f, 0.7f, 0.04f), mDark);
        Label(D, "SECURITY POLICY\nNever share your shift code", new Vector3(-1.8f, 2.3f, 7.92f), 0f, 0.06f, UIKit.Cream);
    }
}
