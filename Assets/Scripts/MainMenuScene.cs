using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static ProcBuilder;

/// <summary>Builds the 3D main menu (museum hall + glowing diamond) and its UI at runtime.</summary>
public class MainMenuScene : MonoBehaviour
{
    Transform S, D;
    GameManager G;
    UIManager ui;
    PlayerController player;
    RectTransform howTo;
    readonly List<CanvasGroup> intro = new List<CanvasGroup>();

    IEnumerator Start()
    {
        G = GameManager.Ensure();

        // OpenXR can finish activating the Quest display just after the first scene's
        // Start callbacks. Wait briefly before choosing the PC overlay or VR world canvas.
        float xrStartupDeadline = Time.realtimeSinceStartup + 3f;
        while (!UnityEngine.XR.XRSettings.isDeviceActive &&
               Time.realtimeSinceStartup < xrStartupDeadline)
            yield return null;

        G.BeginScene(false);
        ClearCaches();
        S = new GameObject("Menu_Static").transform;
        D = new GameObject("Menu_Dynamic").transform;
        BuildWorld();

        player = PlayerController.Create(new Vector3(0, 0, -6.5f), 0, G.IsVR, false);
        if (!G.IsVR) { player.cam.gameObject.AddComponent<CameraSway>(); player.cam.transform.localRotation = Quaternion.Euler(4f, 0, 0); }
        player.gameObject.AddComponent<PlayerInteraction>().player = player;
        ui = UIManager.Create(player.cam, G.IsVR, false);
        BuildMenuUI();

        G.Fader.Attach(player.cam);
        G.Audio.PlayMusic();
        G.Audio.PlayAmbience();
        G.Fader.FadeIn(1.2f);
        StartCoroutine(IntroAnim());
    }

    GameObject Box(string n, Vector3 p, Vector3 s, Material m, bool col = false, Transform par = null) { return Prim(PrimitiveType.Cube, n, par ?? S, p, s, m, col); }
    GameObject Cyl(string n, Vector3 p, float d, float h, Material m, bool col = false, Transform par = null) { return Prim(PrimitiveType.Cylinder, n, par ?? S, p, new Vector3(d, h * 0.5f, d), m, col); }

    void BuildWorld()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.23f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.06f);
        RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.03f;
        QualitySettings.pixelLightCount = 6;

        var gold = Mat(H("#d4af37"), 0.8f, 0.9f);
        var wood = Mat(Color.white, 0.4f, 0f, TexFactory.Wood(), 2, 2);
        Box("Floor", new Vector3(0, -0.1f, 4), new Vector3(30, 0.2f, 40), Mat(new Color(0.8f, 0.8f, 0.85f), 0.85f, 0.1f, TexFactory.Marble(), 8, 10), true);
        Box("Ceiling", new Vector3(0, 8.1f, 4), new Vector3(30, 0.2f, 40), Mat(H("#15151c"), 0.1f));
        var wall = Mat(Color.white, 0.1f, 0f, TexFactory.Noise(H("#4a1c24"), H("#6a2a34")), 6, 2);
        Box("WallBack", new Vector3(0, 4, 20), new Vector3(30, 8, 0.4f), wall, true);
        Box("WallL", new Vector3(-15, 4, 4), new Vector3(0.4f, 8, 40), wall, true);
        Box("WallR", new Vector3(15, 4, 4), new Vector3(0.4f, 8, 40), wall, true);
        Box("WallFront", new Vector3(0, 4, -16), new Vector3(30, 8, 0.4f), wall, true);

        for (int i = 0; i < 5; i++)
            foreach (float x in new[] { -8f, 8f })
            {
                float z = -4f + i * 5f;
                Cyl("Column", new Vector3(x, 3.8f, z), 1f, 7.6f, Mat(H("#cfc8b8"), 0.5f));
                Cyl("ColBase", new Vector3(x, 0.15f, z), 1.5f, 0.3f, gold);
                Cyl("ColCap", new Vector3(x, 7.5f, z), 1.5f, 0.3f, gold);
            }

        // framed paintings on the back wall
        for (int i = 0; i < 5; i++)
        {
            float x = -10f + i * 5f;
            Box("Frame", new Vector3(x, 4.2f, 19.75f), new Vector3(3.2f, 2.4f, 0.1f), gold);
            Prim(PrimitiveType.Quad, "Canvas", S, new Vector3(x, 4.2f, 19.68f), new Vector3(2.9f, 2.1f, 1f), Mat(Color.white, 0.2f, 0f, TexFactory.Painting(30 + i)));
        }

        // central pedestal, case and diamond
        Cyl("PedestalBase", new Vector3(0, 0.1f, 6), 2.2f, 0.2f, Mat(H("#2a2a32"), 0.7f), true);
        Box("Pedestal", new Vector3(0, 0.75f, 6), new Vector3(1.3f, 1.3f, 1.3f), Mat(H("#e8e6df"), 0.6f), true);
        Box("Cushion", new Vector3(0, 1.43f, 6), new Vector3(0.6f, 0.08f, 0.6f), Mat(H("#7a0f1c"), 0.2f));
        var glass = Glass(new Color(0.8f, 0.92f, 1f, 0.12f));
        Box("CaseGlass", new Vector3(0, 2.05f, 6), new Vector3(1.2f, 1.2f, 1.2f), glass);

        var dia = new GameObject("Diamond");
        dia.transform.SetParent(D, false);
        dia.transform.position = new Vector3(0, 1.95f, 6);
        dia.transform.localScale = Vector3.one * 0.65f;
        dia.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Diamond();
        dia.AddComponent<MeshRenderer>().sharedMaterial = Glass(new Color(0.55f, 0.85f, 1f, 0.75f), 0.98f, null, new Color(0.15f, 0.45f, 0.7f));
        dia.AddComponent<Spin>().degreesPerSecond = 35f;
        dia.AddComponent<Bob>().amplitude = 0.04f;

        var glow = AddLight(D, new Vector3(0, 2.1f, 6), LightType.Point, new Color(0.45f, 0.8f, 1f), 1.6f, 8f);
        glow.gameObject.AddComponent<LightPulse>();
        AddLight(D, new Vector3(0, 7.5f, 6), LightType.Spot, new Color(1f, 0.95f, 0.85f), 4f, 12f, 40f, LightShadows.Soft);
        AddLight(D, new Vector3(-6, 5f, -3), LightType.Point, new Color(1f, 0.8f, 0.55f), 0.8f, 12f);
        AddLight(D, new Vector3(6, 5f, -3), LightType.Point, new Color(1f, 0.8f, 0.55f), 0.8f, 12f);

        // floating dust
        var dust = new GameObject("Dust");
        dust.transform.SetParent(D, false);
        dust.transform.position = new Vector3(0, 3.5f, 4);
        var ps = dust.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.startLifetime = 9f; main.startSpeed = 0.05f; main.startSize = 0.035f;
        main.maxParticles = 250; main.startColor = new Color(1f, 0.95f, 0.8f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 28f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8, 6, 14);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.2f;
        var pr = dust.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    void BuildMenuUI()
    {
        var bar = UIKit.Panel(ui.root, "SideBar", new Vector2(-300, 0), new Vector2(680, 720), new Color(0.02f, 0.03f, 0.05f, 0.72f), false, false);
        var title = UIKit.Label(ui.root, "CLUEQUEST VR", 80, UIKit.Gold, TextAnchor.MiddleLeft, new Vector2(-250, 220), new Vector2(760, 110), FontStyle.Bold);
        title.gameObject.AddComponent<Shadow>();
        var line = UIKit.NewRect("Line", ui.root);
        line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f); line.sizeDelta = new Vector2(560, 3); line.anchoredPosition = new Vector2(-340, 160);
        line.gameObject.AddComponent<Image>().color = UIKit.Gold;
        var sub = UIKit.Label(ui.root, "THE MISSING DIAMOND", 36, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(-250, 118), new Vector2(760, 50), FontStyle.Bold);
        Reg(title.gameObject); Reg(sub.gameObject); Reg(line.gameObject);
        StartCoroutine(TitlePulse(title));

        float y = 40f;
        var size = new Vector2(430, 64);
        if (G.Saves.HasProgress)
        {
            Reg(UIKit.MakeButton(ui.root, "CONTINUE GAME", new Vector2(-340, y), size, () => G.Chapters.ContinueInvestigation(), 26, new Color(0.3f, 0.24f, 0.07f, 0.97f)).gameObject);
            y -= 76;
        }
        Reg(UIKit.MakeButton(ui.root, "PLAY GAME", new Vector2(-340, y), size, OnStart, 26).gameObject); y -= 76;
        Reg(UIKit.MakeButton(ui.root, "HOW TO PLAY", new Vector2(-340, y), size, ShowHowTo, 26).gameObject); y -= 76;
        Reg(UIKit.MakeButton(ui.root, "SETTINGS", new Vector2(-340, y), size, () => ui.OpenSettings(), 26).gameObject); y -= 76;
        Reg(UIKit.MakeButton(ui.root, "QUIT", new Vector2(-340, y), size, () => ui.ShowDialog("QUIT GAME?", "Are you sure you want to exit ClueQuest VR?", UIKit.Gold, true, new DialogButton("QUIT", UIManager.QuitGame, false), new DialogButton("CANCEL", null, true)), 26).gameObject);

        UIKit.Label(ui.root, "Chapters 1 - 5   |   " + (G.IsVR ? "VR mode" : "PC mode"), 18, new Color(0.7f, 0.72f, 0.78f, 0.8f), TextAnchor.MiddleLeft, new Vector2(-340, -335), new Vector2(560, 28));
    }

    void Reg(GameObject go)
    {
        var cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        intro.Add(cg);
    }

    IEnumerator IntroAnim()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        foreach (var cg in intro)
        {
            float t = 0;
            while (t < 0.35f) { t += Time.unscaledDeltaTime; if (cg != null) cg.alpha = t / 0.35f; yield return null; }
            if (cg != null) cg.alpha = 1f;
        }
    }

    IEnumerator TitlePulse(Text t)
    {
        while (t != null)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.6f);
            t.color = Color.Lerp(UIKit.Gold, new Color(1f, 0.93f, 0.7f), k * 0.6f);
            yield return null;
        }
    }

    void OnStart()
    {
        if (!G.Saves.HasProgress) { G.Chapters.StartNewInvestigation(); return; }
        ui.ShowDialog("START NEW INVESTIGATION?", "You already have saved progress.\n\nStarting a new investigation will erase your collected evidence and chapter progress (audio and control settings are kept).",
            UIKit.Gold, true,
            new DialogButton("YES, START NEW", () => G.Chapters.StartNewInvestigation(), false),
            new DialogButton("CANCEL", null, true));
    }

    void ShowHowTo()
    {
        if (howTo == null)
        {
            howTo = UIKit.Panel(ui.root, "HowTo", Vector2.zero, new Vector2(1000, 640), UIKit.PanelDark);
            UIKit.Label(howTo, "HOW TO PLAY", 46, UIKit.Gold, TextAnchor.MiddleCenter, new Vector2(0, 285), new Vector2(800, 70), FontStyle.Bold);
            UIKit.Label(howTo,
                "<b><color=#f5c75c>OBJECTIVE</color></b>\nA priceless diamond has vanished from the museum. Search the halls, find and collect all 3 clues, then use them to crack the security computer.\n\n" +
                "<b><color=#f5c75c>PC CONTROLS</color></b>\nWASD move  |  Mouse look  |  Shift sprint  |  E or Left Click interact\nTab evidence inventory  |  Esc pause\n\n" +
                "<b><color=#f5c75c>VR CONTROLS</color></b>\nLeft stick move  |  Right stick snap turn  |  Point controller + Trigger to select / interact\nGrip or Trigger picks up artifacts  |  Y / X evidence  |  Menu button pause\n\n" +
                "<b><color=#f5c75c>TIPS</color></b>\nGlowing objects are clues - inspect them, then collect. Read display boards and pick up artifacts for hints. Progress is saved automatically.",
                23, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0, 10), new Vector2(900, 480));
            UIKit.MakeButton(howTo, "BACK", new Vector2(0, -280), new Vector2(260, 54), () => ui.CloseModal(howTo), 24);
            howTo.gameObject.SetActive(false);
        }
        ui.OpenModal(howTo);
    }
}
