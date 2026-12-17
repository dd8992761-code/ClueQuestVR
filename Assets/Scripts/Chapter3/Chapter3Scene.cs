using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chapter 3 CCTV investigation. Builds the security room and simulated surveillance monitors,
/// then uses the project's existing player, raycast interaction, and modal UI systems.
/// </summary>
public class Chapter3Scene : MonoBehaviour
{
    public const string SceneName = "Chapter3_CCTV";

    static readonly string[] CameraNames =
    {
        "CCTV 01 - MUSEUM ENTRANCE",
        "CCTV 02 - DIAMOND EXHIBITION HALL",
        "CCTV 03 - MUSEUM CORRIDOR",
        "CCTV 04 - SECURITY RESTRICTED AREA"
    };

    static readonly string[] MonitorLabels =
    {
        "01  •  ENTRANCE",
        "02  •  DIAMOND",
        "03  •  CORRIDOR",
        "04  •  RESTRICTED"
    };

    
static readonly string[] CameraDescriptions =
    {
        "A hooded visitor enters shortly before closing and pauses to check the lobby camera.",
        "A staff member crosses the diamond gallery after hours and looks toward the empty display case.",
        "The corridor recording shows a service trolley moving toward the staff-only wing.",
        "A restricted door opens from the inside. A figure leaves carrying a small case."
    };

    static readonly string[] EvidenceNames =
    {
        "Entrance Visitor",
        "Exhibition Hall Sighting",
        "Restricted Area Access"
    };

    static readonly string[] EvidenceDescriptions =
    {
        "At 01:08, an unidentified person enters through the main doors and avoids looking directly at the entrance camera.",
        "At 01:19, a person pauses beside the diamond display case, then heads toward the staff corridor.",
        "At 01:23, the restricted security door opens from the inside. The figure exits with a small case."
    };

    static readonly int[] EvidenceCamera = { 0, 1, 3 };

    GameManager game;
    PlayerController player;
    UIManager ui;
    EvidenceCollectionManager evidence;
    Text counterText;
    RectTransform activeViewer;
    RectTransform suspectPanel;
    Texture2D[] footage;
    Material floorMat, wallMat, darkMat, metalMat, deskMat, screenMat, signMat;

void Start()
    {
        game = GameManager.Ensure();
        game.BeginScene(true);

        player = PlayerController.Create(new Vector3(0f, 0f, -1.4f), 0f, game.IsVR, true);
        player.gameObject.AddComponent<PlayerInteraction>().player = player;
        ui = UIManager.Create(player.cam, game.IsVR, true);
        game.Fader.Attach(player.cam);

        if (!game.Saves.Data.chapter2Complete)
        {
            ui.SetObjective("Chapter 3 locked");
            ui.ShowDialog(
                "CHAPTER 3 LOCKED",
                "Complete the Chapter 2 security computer investigation before entering the CCTV room.",
                UIKit.Bad, false,
                new DialogButton("RETURN TO CHAPTER 2", () => game.Chapters.Load(ChapterManager.Chapter2Scene), false),
                new DialogButton("MAIN MENU", () => game.Chapters.ReturnToMenu(), false));
            return;
        }

        CreateFootage();
        BuildRoom();
        game.Fader.Fade(0f, 0f).MoveNext();

        if (game.Saves.Data.chapter3Complete)
        {
            BuildCounter();
            ShowFinalReveal();
            return;
        }

        if (VoiceGuidanceManager.Instance != null)
        {
            VoiceGuidanceManager.Instance.Play("C3_Welcome");
            VoiceGuidanceManager.Instance.Enqueue("C3_Monitors");
        }
        evidence = gameObject.AddComponent<EvidenceCollectionManager>();
        BuildEvidenceObjects();
        BuildCounter();
        ui.SetObjective("Inspect all four CCTV recordings and collect 3 evidence items");
        ui.ShowDialog(
            "CHAPTER 3 - THE CCTV INVESTIGATION",
            "\"COMPUTER ACCESS GRANTED\"\n\n\"The museum security system has been unlocked. Four CCTV recordings contain important evidence. Investigate each camera carefully and discover who entered the diamond exhibition area.\"",
            UIKit.Cyan, false,
            new DialogButton("BEGIN INVESTIGATION", null, true));
    }

    void BuildRoom()
    {
        floorMat = MakeMaterial(new Color(0.12f, 0.14f, 0.17f), 0.1f, 0.65f);
        wallMat = MakeMaterial(new Color(0.17f, 0.20f, 0.24f), 0.05f, 0.1f);
        darkMat = MakeMaterial(new Color(0.025f, 0.035f, 0.05f), 0.2f, 0.75f);
        metalMat = MakeMaterial(new Color(0.30f, 0.36f, 0.41f), 0.75f, 0.65f);
        deskMat = MakeMaterial(new Color(0.22f, 0.14f, 0.09f), 0.25f, 0.2f);
        signMat = MakeMaterial(new Color(0.04f, 0.22f, 0.30f), 0.1f, 0.1f);
        screenMat = MakeMaterial(Color.white, 0f, 0f);

        Box("Security Room Floor", new Vector3(0, -0.12f, 0), new Vector3(18f, 0.24f, 18f), floorMat, true);
        Box("Rear Wall", new Vector3(0, 2.35f, 8.9f), new Vector3(18f, 4.7f, 0.3f), wallMat, true);
        Box("Left Wall", new Vector3(-8.9f, 2.35f, 0), new Vector3(0.3f, 4.7f, 18f), wallMat, true);
        Box("Right Wall", new Vector3(8.9f, 2.35f, 0), new Vector3(0.3f, 4.7f, 18f), wallMat, true);
        Box("Ceiling", new Vector3(0, 4.75f, 0), new Vector3(18f, 0.2f, 18f), wallMat, true);

        Box("Control Desk Top", new Vector3(0, 0.95f, 3.55f), new Vector3(15f, 0.18f, 2.2f), deskMat, true);
        Box("Control Desk Front", new Vector3(0, 0.48f, 4.35f), new Vector3(13.8f, 0.9f, 0.22f), darkMat, true);
        for (int x = -6; x <= 6; x += 12)
            Box("Desk Support", new Vector3(x, 0.45f, 3.55f), new Vector3(0.35f, 0.9f, 1.7f), darkMat, true);

        // Four distinct simulated surveillance stills, shown on real textured monitor surfaces.
        float[] monitorX = { -5.7f, -1.9f, 1.9f, 5.7f };
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            GameObject monitor = Box(CameraNames[i], new Vector3(monitorX[i], 2.85f, 8.35f),
                new Vector3(3.35f, 1.95f, 0.28f), darkMat, true);
            CCTVMonitorController controller = monitor.AddComponent<CCTVMonitorController>();
            controller.Initialize(this, index, CameraNames[index]);

            GameObject display = GameObject.CreatePrimitive(PrimitiveType.Quad);
            display.name = "Surveillance Footage " + (i + 1);
            display.transform.SetParent(transform, false);
            display.transform.localPosition = new Vector3(monitorX[i], 2.85f, 8.19f);
            display.transform.localRotation = Quaternion.identity;
            display.transform.localScale = new Vector3(3.08f, 1.66f, 1f);
            Collider displayCollider = display.GetComponent<Collider>();
            if (displayCollider != null) Destroy(displayCollider);
            Shader displayShader = Shader.Find("Unlit/Texture");
            if (displayShader == null) displayShader = screenMat.shader;
            Material displayMaterial = new Material(displayShader);
            displayMaterial.mainTexture = footage[i];
            display.GetComponent<Renderer>().sharedMaterial = displayMaterial;

            AddWorldLabel(MonitorLabels[i], new Vector3(monitorX[i], 3.92f, 8.13f), 0.05f, UIKit.Cyan);
            AddWorldLabel("REC  •  01:2" + (i + 1) + ":14", new Vector3(monitorX[i], 1.73f, 8.12f), 0.026f, new Color(1f, 0.40f, 0.32f));
            Box("Monitor Stand", new Vector3(monitorX[i], 1.76f, 8.32f), new Vector3(0.2f, 0.38f, 0.32f), metalMat, false);
        }

        // Desk equipment.
        Box("Control Console", new Vector3(0, 1.10f, 3.2f), new Vector3(5.1f, 0.12f, 0.72f), darkMat, false);
        for (int i = 0; i < 4; i++)
            Box("CCTV Control Button", new Vector3(-1.7f + i * 1.1f, 1.19f, 3.0f),
                new Vector3(0.42f, 0.08f, 0.28f), i % 2 == 0 ? signMat : metalMat, false);
        Box("Keyboard", new Vector3(0, 1.105f, 2.55f), new Vector3(1.45f, 0.08f, 0.48f), metalMat, false);
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 10; col++)
                Box("Keyboard Key", new Vector3(-0.63f + col * 0.14f, 1.155f, 2.42f + row * 0.12f),
                    new Vector3(0.105f, 0.035f, 0.075f), darkMat, false);
        Box("Mouse", new Vector3(1.1f, 1.14f, 2.5f), new Vector3(0.2f, 0.12f, 0.3f), darkMat, false);

        // Museum security signage and wall equipment.
        Box("Security Sign Panel", new Vector3(0, 4.38f, 8.69f), new Vector3(4.2f, 0.62f, 0.08f), signMat, false);
        AddWorldLabel("MUSEUM SECURITY  •  CCTV CONTROL ROOM", new Vector3(0, 4.38f, 8.63f), 0.055f, UIKit.Cream);
        Box("CCTV Rack", new Vector3(-7.7f, 1.8f, 5.4f), new Vector3(1.35f, 3.2f, 1.1f), darkMat, true);
        for (int i = 0; i < 4; i++)
        {
            Box("Rack Equipment", new Vector3(-7.7f, 0.65f + i * 0.72f, 4.81f),
                new Vector3(1.05f, 0.48f, 0.08f), metalMat, false);
            Box("Rack Status Light", new Vector3(-8.02f, 0.65f + i * 0.72f, 4.74f),
                new Vector3(0.08f, 0.08f, 0.04f), MakeMaterial(i == 2 ? new Color(0.85f, 0.12f, 0.08f) : new Color(0.1f, 0.8f, 0.5f), 0f, 0f), false);
        }
        Box("Evidence Collection Sign", new Vector3(0, 0.65f, 4.20f), new Vector3(6.0f, 0.38f, 0.06f), signMat, false);
        AddWorldLabel("EVIDENCE REVIEW DESK  •  INSPECT THE THREE RECORDS", new Vector3(0, 0.65f, 4.14f), 0.045f, UIKit.Cream);

        Light key = new GameObject("Security Room Key Light").AddComponent<Light>();
        key.transform.SetParent(transform, false);
        key.type = LightType.Point;
        key.color = new Color(0.66f, 0.82f, 1f);
        key.intensity = 2.4f;
        key.range = 15f;
        key.transform.localPosition = new Vector3(0, 4.1f, 2f);

        Light fill = new GameObject("Desk Fill Light").AddComponent<Light>();
        fill.transform.SetParent(transform, false);
        fill.type = LightType.Point;
        fill.color = new Color(1f, 0.72f, 0.42f);
        fill.intensity = 1.2f;
        fill.range = 9f;
        fill.transform.localPosition = new Vector3(0, 3.0f, 4f);
    }

    void CreateFootage()
    {
        footage = new Texture2D[4];
        for (int i = 0; i < footage.Length; i++)
            footage[i] = BuildSurveillanceFrame(i);
    }

    Texture2D BuildSurveillanceFrame(int cameraIndex)
    {
        const int width = 320;
        const int height = 180;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Simulated CCTV Recording " + (cameraIndex + 1);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color wall = new Color(0.25f + cameraIndex * 0.015f, 0.39f, 0.30f, 1f);
        Color floor = new Color(0.52f, 0.62f, 0.44f, 1f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int grain = (x * 17 + y * 31 + cameraIndex * 53) % 13;
                Color c = y < 62 ? floor : wall;
                float noise = grain < 2 ? 0.10f : 0f;
                c += new Color(noise, noise, noise, 0f);
                if (y % 4 == 0) c *= 0.88f;
                texture.SetPixel(x, y, c);
            }
        }

        Color line = new Color(0.19f, 0.28f, 0.23f, 1f);
        DrawRect(texture, 0, 61, width, 2, line);
        for (int x = 25; x < width; x += 48)
            DrawRect(texture, x, 63, 2, 72, new Color(0.11f, 0.18f, 0.16f, 1f));
        DrawRect(texture, 0, 0, width, 5, new Color(0.015f, 0.025f, 0.03f, 1f));
        DrawRect(texture, 0, height - 7, width, 7, new Color(0.015f, 0.025f, 0.03f, 1f));
        DrawRect(texture, 12, height - 19, 26, 8, new Color(0.72f, 0.12f, 0.09f, 1f));
        DrawRect(texture, 45, height - 19, 75, 3, new Color(0.52f, 0.60f, 0.54f, 1f));

        // Different scene cues: lobby desk, exhibit case, corridor doorway, restricted door.
        if (cameraIndex == 0)
        {
            DrawRect(texture, 218, 48, 72, 30, new Color(0.22f, 0.25f, 0.22f, 1f));
            DrawRect(texture, 235, 78, 38, 42, new Color(0.20f, 0.25f, 0.22f, 1f));
        }
        else if (cameraIndex == 1)
        {
            DrawRect(texture, 215, 43, 58, 42, new Color(0.23f, 0.25f, 0.20f, 1f));
            DrawRect(texture, 225, 85, 38, 20, new Color(0.14f, 0.34f, 0.36f, 1f));
        }
        else if (cameraIndex == 2)
        {
            DrawRect(texture, 128, 65, 5, 68, new Color(0.15f, 0.20f, 0.18f, 1f));
            DrawRect(texture, 138, 65, 5, 68, new Color(0.15f, 0.20f, 0.18f, 1f));
            DrawRect(texture, 198, 37, 44, 20, new Color(0.25f, 0.28f, 0.24f, 1f));
        }
        else
        {
            DrawRect(texture, 244, 49, 42, 75, new Color(0.18f, 0.24f, 0.24f, 1f));
            DrawRect(texture, 250, 78, 28, 3, new Color(0.82f, 0.54f, 0.18f, 1f));
        }

        // A simple human silhouette in each recording, placed differently per camera.
        int personX = cameraIndex == 0 ? 88 : cameraIndex == 1 ? 231 : cameraIndex == 2 ? 153 : 266;
        DrawRect(texture, personX - 7, 34, 15, 36, new Color(0.035f, 0.045f, 0.04f, 1f));
        DrawCircle(texture, personX, 77, 9, new Color(0.035f, 0.045f, 0.04f, 1f));
        DrawRect(texture, personX - 10, 10, 8, 26, new Color(0.035f, 0.045f, 0.04f, 1f));
        DrawRect(texture, personX + 2, 10, 8, 26, new Color(0.035f, 0.045f, 0.04f, 1f));
        texture.Apply(false, false);
        return texture;
    }

    void BuildEvidenceObjects()
    {
        Vector3[] positions =
        {
            new Vector3(-4.4f, 1.17f, 2.6f),
            new Vector3(0f, 1.17f, 2.6f),
            new Vector3(4.4f, 1.17f, 2.6f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject item = Box("Evidence Record " + (i + 1), positions[i],
                new Vector3(0.9f, 0.16f, 0.58f), i == 1 ? signMat : metalMat, true);
            CCTVEvidence interactable = item.AddComponent<CCTVEvidence>();
            interactable.Initialize(this, i, EvidenceNames[i]);
            AddWorldLabel("EVIDENCE 0" + (i + 1), positions[i] + new Vector3(0f, 0.45f, -0.18f), 0.03f, UIKit.Gold);
        }
    }

void BuildCounter()
    {
        string count = game.Saves.Data.chapter3Complete ? "3/3" : "0/3";
        counterText = UIKit.Label(ui.root, "EVIDENCE COLLECTED: " + count, 24, UIKit.Gold,
            TextAnchor.MiddleRight, new Vector2(330f, 315f), new Vector2(600f, 42f), FontStyle.Bold);
        counterText.gameObject.AddComponent<Shadow>();
    }

    public void OpenMonitor(int index)
    {
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C3_InspectEvidence");
        int evidenceIndex = EvidenceForCamera(index);
        OpenViewer(index, evidenceIndex);
    }

    public void OpenEvidence(int index)
    {
        if (index < 0 || index >= EvidenceNames.Length) return;
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C3_InspectEvidence");
        OpenViewer(EvidenceCamera[index], index);
    }

    void OpenViewer(int cameraIndex, int evidenceIndex)
    {
        if (cameraIndex < 0 || cameraIndex >= footage.Length) return;
        if (activeViewer != null)
        {
            ui.CloseModal(activeViewer);
            activeViewer = null;
        }

        activeViewer = UIKit.Panel(ui.root, "CCTVViewer", Vector2.zero, new Vector2(1120f, 760f),
            new Color(0.025f, 0.04f, 0.055f, 0.98f));
        UIKit.Label(activeViewer, CameraNames[cameraIndex], 28, UIKit.Cyan, TextAnchor.MiddleCenter,
            new Vector2(0f, 330f), new Vector2(1020f, 50f), FontStyle.Bold);

        RectTransform imageRect = UIKit.NewRect("CCTVFootageImage", activeViewer);
        imageRect.anchorMin = imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.anchoredPosition = new Vector2(0f, 28f);
        imageRect.sizeDelta = new Vector2(820f, 462f);
        RawImage image = imageRect.gameObject.AddComponent<RawImage>();
        image.texture = footage[cameraIndex];
        image.raycastTarget = false;

        string description = evidenceIndex >= 0
            ? EvidenceDescriptions[evidenceIndex]
            : CameraDescriptions[cameraIndex];
        UIKit.Label(activeViewer, description, 21, UIKit.Cream, TextAnchor.MiddleCenter,
            new Vector2(0f, -230f), new Vector2(990f, 64f));

        if (evidenceIndex >= 0)
        {
            bool alreadyCollected = evidence.IsCollected(evidenceIndex);
            Button collect = UIKit.MakeButton(activeViewer,
                alreadyCollected ? "EVIDENCE COLLECTED" : "COLLECT EVIDENCE",
                new Vector2(-220f, -320f), new Vector2(360f, 58f),
                () => CollectEvidence(evidenceIndex), 22, new Color(0.28f, 0.34f, 0.14f, 0.98f));
            collect.interactable = !alreadyCollected;
            UIKit.MakeButton(activeViewer, "BACK", new Vector2(240f, -320f),
                new Vector2(240f, 58f), CloseViewer, 22);
        }
        else
        {
            UIKit.MakeButton(activeViewer, "BACK", new Vector2(0f, -320f),
                new Vector2(260f, 58f), CloseViewer, 22);
        }

        ui.OpenModal(activeViewer, true);
    }

    int EvidenceForCamera(int cameraIndex)
    {
        for (int i = 0; i < EvidenceCamera.Length; i++)
            if (EvidenceCamera[i] == cameraIndex) return i;
        return -1;
    }

    void CloseViewer()
    {
        if (activeViewer == null) return;
        ui.CloseModal(activeViewer);
        activeViewer = null;
    }

    void CollectEvidence(int index)
    {
        if (!evidence.TryCollect(index))
        {
            if (ui != null) ui.Toast("That CCTV evidence has already been collected.", UIKit.Gold);
            return;
        }

        counterText.text = "EVIDENCE COLLECTED: " + evidence.Count + "/3";
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C3_EvidenceCollected");
        if (ui != null) ui.Toast("Evidence collected: " + EvidenceNames[index], UIKit.Good);
        CloseViewer();
        if (evidence.Count >= 3 && VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C3_AllEvidence");
        if (evidence.Count >= 3) CompleteChapter();
    }

void CompleteChapter()
    {
        ui.SetObjective("Evidence reviewed — identify the insider");
        ShowSuspectSelection();
    }

    void ShowSuspectSelection()
    {
        if (suspectPanel != null) ui.CloseModal(suspectPanel);
        suspectPanel = UIKit.Panel(ui.root, "SuspectSelection", Vector2.zero,
            new Vector2(1120f, 700f), UIKit.PanelDark);
        UIKit.Label(suspectPanel, "IDENTIFY THE INSIDER", 36, UIKit.Cyan,
            TextAnchor.MiddleCenter, new Vector2(0f, 255f), new Vector2(1000f, 60f), FontStyle.Bold);
        UIKit.Label(suspectPanel,
            "The computer clues show the thief knew the staff shift code, alarm routine, and camera blind spots. " +
            "The restricted-area footage shows the door opened from inside. Which night guard had access to the security control room?",
            23, UIKit.Cream, TextAnchor.MiddleCenter, new Vector2(0f, 55f),
            new Vector2(980f, 210f));
        UIKit.MakeButton(suspectPanel, "GUARD 1\nMAIN HALL", new Vector2(-340f, -220f),
            new Vector2(300f, 82f), () => SelectSuspect(0), 20);
        UIKit.MakeButton(suspectPanel, "GUARD 2\nLOBBY", new Vector2(0f, -220f),
            new Vector2(300f, 82f), () => SelectSuspect(1), 20);
        UIKit.MakeButton(suspectPanel, "GUARD 3\nCONTROL ROOM", new Vector2(340f, -220f),
            new Vector2(300f, 82f), () => SelectSuspect(2), 20, new Color(0.32f, 0.27f, 0.10f, 0.98f));
        ui.OpenModal(suspectPanel, false);
    }

void SelectSuspect(int index)
    {
        if (suspectPanel != null)
        {
            ui.CloseModal(suspectPanel);
            suspectPanel = null;
        }

        if (index == 2)
        {
            game.Saves.Data.chapter3Complete = true;
            game.Saves.Data.identifiedSuspect = "Guard 3 - Control Room";
            game.Saves.Data.currentChapter = SceneName;
            game.Saves.Save();
            ShowFinalReveal();
            return;
        }

        game.Audio.Play("Error");
        ui.SetObjective("Reconsider the CCTV and security access evidence");
        ui.ShowDialog(
            "THAT SUSPECT DOES NOT FIT",
            "The evidence points to someone with access to the security control room, the staff shift code, and the camera schedule. Review the guard duty roster and try again.",
            UIKit.Bad, false,
            new DialogButton("TRY AGAIN", ShowSuspectSelection, true));
    }

void ShowFinalReveal()
    {
        game.Audio.Play("Success");
        if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C3_Complete");
        ui.SetObjective("Case solved — Guard 3, Control Room");
        ui.ShowDialog(
            "CHAPTER 3 COMPLETED — CASE SOLVED",
            "FINAL REVEAL\n\nThe thief was Guard 3, assigned to the Control Room. The staff card and shift code opened the terminal; the roster placed this guard at the security system; and the CCTV showed an insider entering the restricted area and leaving with the case. The evidence points to the person who could control the cameras and knew the alarm routine.",
            UIKit.Good, false,
            new DialogButton("FINISH INVESTIGATION", () => game.Chapters.ReturnToMenu(), false));
    }


    GameObject Box(string objectName, Vector3 position, Vector3 size, Material material, bool solid)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = objectName;
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        if (!solid)
        {
            Collider collider = obj.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }
        return obj;
    }

    Material MakeMaterial(Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    void AddWorldLabel(string value, Vector3 position, float characterSize, Color color)
    {
        GameObject label = new GameObject("Label - " + value);
        label.transform.SetParent(transform, false);
        label.transform.localPosition = position;
        
        label.transform.localScale = new Vector3(-1f, 1f, 1f);
label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh text = label.AddComponent<TextMesh>();
        text.text = value;
        text.font = UIKit.Font;
        text.fontSize = 48;
        text.characterSize = characterSize;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
    }

    static void DrawRect(Texture2D texture, int x, int y, int width, int height, Color color)
    {
        int xMax = Mathf.Min(texture.width, x + width);
        int yMax = Mathf.Min(texture.height, y + height);
        for (int px = Mathf.Max(0, x); px < xMax; px++)
            for (int py = Mathf.Max(0, y); py < yMax; py++)
                texture.SetPixel(px, py, color);
    }

    static void DrawCircle(Texture2D texture, int cx, int cy, int radius, Color color)
    {
        int r2 = radius * radius;
        for (int x = -radius; x <= radius; x++)
            for (int y = -radius; y <= radius; y++)
                if (x * x + y * y <= r2)
                {
                    int px = cx + x;
                    int py = cy + y;
                    if (px >= 0 && py >= 0 && px < texture.width && py < texture.height)
                        texture.SetPixel(px, py, color);
                }
    }

    void OnDestroy()
    {
        if (footage == null) return;
        for (int i = 0; i < footage.Length; i++)
            if (footage[i] != null) Destroy(footage[i]);
    }
}