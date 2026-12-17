using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chapter 4 suspect investigation. Builds its own room and uses the existing PlayerController,
/// custom OpenXR VRRig, PlayerInteraction raycast, UIManager, GameManager and SaveManager.
/// </summary>
public sealed class Chapter4Manager : MonoBehaviour
{
    public const string SceneName = "Chapter4_IdentifySuspect";

    static readonly string[] SuspectNames = { "ELIAS REED", "NOAH BELL", "MARA VALE" };
    static readonly string[] SuspectRoles = { "GUARD 1 — MAIN HALL", "GUARD 2 — LOBBY", "GUARD 3 — CONTROL ROOM" };
    static readonly string[] SuspectDescriptions =
    {
        "Elias Reed was assigned to the Main Hall. He had a clear view of the exhibit but his access record places him in the public gallery and shows no entry to the restricted security area.",
        "Noah Bell was assigned to the Lobby. He moved service carts through the museum, but his shift record shows he clocked out before the security terminal was accessed.",
        "Mara Vale was Guard 3, assigned to the Control Room. She says she never used the terminal and claims she had left before the restricted door opened. Her badge is listed on the access log."
    };
    static readonly string[] EvidenceNames =
    {
        "SECURITY TERMINAL LOG",
        "CONTROL ROOM FINGERPRINT LIFT",
        "NIGHT SHIFT ROSTER",
        "RESTRICTED DOOR CCTV REPORT"
    };
    static readonly string[] EvidenceDescriptions =
    {
        "At 01:23 the security terminal accepted badge G3-CTRL. The access system lists that badge to Mara Vale, Guard 3 in the Control Room; the session also changed the diamond gallery camera schedule.",
        "The forensic lift from the terminal badge reader matches Mara Vale's personnel fingerprint card. No matching print from Elias Reed or Noah Bell was found on the reader.",
        "The signed roster assigns Mara Vale as Guard 3 in the Control Room until 02:00. Elias Reed was assigned to the Main Hall and Noah Bell clocked out from the Lobby at 00:50.",
        "The restricted door opened from the security side at 01:23, seconds after the terminal session. The figure entered without forcing the lock and avoided the camera's blind spot."
    };
    static readonly Color[] SuspectColors =
    {
        new Color(0.48f, 0.24f, 0.18f),
        new Color(0.16f, 0.32f, 0.48f),
        new Color(0.27f, 0.40f, 0.29f)
    };

    GameManager game;
    PlayerController player;
    UIManager ui;
    Material floorMaterial, wallMaterial, darkMaterial, woodMaterial, boardMaterial, brassMaterial;
    Text progressText;
    bool comparisonUnlocked;
    GameObject successFX;
    readonly List<Material> ownedMaterials = new List<Material>();

    SaveData Data { get { return game != null && game.Saves != null ? game.Saves.Data : null; } }

    void Start()
    {
        game = GameManager.Ensure();
        game.BeginScene(true);
        player = PlayerController.Create(new Vector3(0f, 0f, -5.2f), 0f, game.IsVR, true);
        player.gameObject.AddComponent<PlayerInteraction>().player = player;
        ui = UIManager.Create(player.cam, game.IsVR, true);
        game.Fader.Attach(player.cam);

        if (Data.chapter3Complete && !Data.chapter4Unlocked)
        {
            Data.chapter4Unlocked = true;
            game.Saves.Save();
        }

        BuildRoom();
        BuildProgress();
        game.Fader.Fade(0f, 0f).MoveNext();

        if (Data.chapter4Complete)
        {
            ui.SetObjective("Case identified — Chapter 4 complete");
            ShowCompletion();
            return;
        }

        RefreshProgress();
        ui.SetObjective("Review all three suspects and four evidence records");
        ui.ShowDialog(
            "CHAPTER 4 — IDENTIFY THE SUSPECT",
            "Welcome back, Detective. Three suspects remain under investigation. Examine each profile, review the evidence files, and compare their statements before identifying the person responsible for the missing diamond.\n\nUse the controller ray and trigger to inspect objects. Left stick moves; right stick turns.",
            UIKit.Cyan, false,
            new DialogButton("BEGIN CASE REVIEW", BeginReview, true));
        // Chapter 4 uses visible text guidance; no Chapter 4 voice recording is installed.
        // Chapter 4 uses visible text guidance; no Chapter 4 voice recording is installed.
    }

    void BeginReview()
    {
        RefreshProgress();
        ui.Toast("Examine each suspect, then review all four evidence records.", UIKit.Cyan, 5f);
    }

    void BuildRoom()
    {
        floorMaterial = MakeMaterial(new Color(0.10f, 0.12f, 0.15f), 0.08f, 0.7f);
        wallMaterial = MakeMaterial(new Color(0.15f, 0.18f, 0.22f), 0.04f, 0.15f);
        darkMaterial = MakeMaterial(new Color(0.025f, 0.035f, 0.05f), 0.15f, 0.5f);
        woodMaterial = MakeMaterial(new Color(0.25f, 0.15f, 0.09f), 0.3f, 0.24f);
        boardMaterial = MakeMaterial(new Color(0.19f, 0.16f, 0.12f), 0.05f, 0.35f);
        brassMaterial = MakeMaterial(new Color(0.65f, 0.43f, 0.15f), 0.7f, 0.6f);

        Box("Investigation Room Floor", new Vector3(0f, -0.12f, 1f), new Vector3(18f, 0.24f, 20f), floorMaterial, true);
        Box("Rear Wall", new Vector3(0f, 2.5f, 10.8f), new Vector3(18f, 5f, 0.25f), wallMaterial, true);
        Box("Left Wall", new Vector3(-8.8f, 2.5f, 1f), new Vector3(0.25f, 5f, 20f), wallMaterial, true);
        Box("Right Wall", new Vector3(8.8f, 2.5f, 1f), new Vector3(0.25f, 5f, 20f), wallMaterial, true);
        Box("Ceiling", new Vector3(0f, 5.05f, 1f), new Vector3(18f, 0.2f, 20f), wallMaterial, true);

        Box("Investigation Desk Top", new Vector3(0f, 0.93f, 2.5f), new Vector3(12f, 0.18f, 2.3f), woodMaterial, true);
        Box("Investigation Desk Front", new Vector3(0f, 0.47f, 3.38f), new Vector3(11.2f, 0.86f, 0.2f), darkMaterial, true);
        for (int x = -5; x <= 5; x += 10)
            Box("Desk Support", new Vector3(x, 0.44f, 2.5f), new Vector3(0.3f, 0.9f, 1.7f), darkMaterial, true);

        Box("CASE BOARD HEADER", new Vector3(0f, 4.55f, 10.62f), new Vector3(8.5f, 0.58f, 0.12f), darkMaterial, false);
        Label("CLUEQUEST  •  MISSING DIAMOND CASE FILE", new Vector3(0f, 4.55f, 10.53f), 0.065f, UIKit.Cyan);
        Box("Evidence Wall Board", new Vector3(0f, 2.15f, 10.60f), new Vector3(8.5f, 3.8f, 0.12f), boardMaterial, false);
        Label("EVIDENCE REVIEW  •  ACCESS  •  FORENSICS  •  TIMELINE", new Vector3(0f, 3.72f, 10.50f), 0.04f, UIKit.Gold);
        for (int i = 0; i < EvidenceNames.Length; i++)
        {
            float x = -3.15f + i * 2.1f;
            Box("Evidence Pin " + (i + 1), new Vector3(x, 2.48f, 10.48f), new Vector3(1.68f, 1.55f, 0.16f),
                i % 2 == 0 ? new Color(0.48f, 0.38f, 0.22f) : new Color(0.34f, 0.39f, 0.43f), false);
            Box("Evidence Card " + (i + 1), new Vector3(x, 2.47f, 10.33f), new Vector3(1.53f, 1.38f, 0.06f),
                new Color(0.78f, 0.73f, 0.59f), false);
            Label("FILE 0" + (i + 1), new Vector3(x, 2.79f, 10.27f), 0.035f, Color.black);
            Label(EvidenceNames[i], new Vector3(x, 2.38f, 10.26f), 0.021f, Color.black);
            MakeEvidence(i, new Vector3(x, 1.22f, 2.35f));
        }

        float[] suspectX = { -5.1f, 0f, 5.1f };
        for (int i = 0; i < SuspectNames.Length; i++) BuildSuspectDisplay(i, suspectX[i]);

        Box("Computer Terminal Desk", new Vector3(-6.7f, 1.06f, 5.25f), new Vector3(2.5f, 0.16f, 1.35f), darkMaterial, true);
        Box("Computer Monitor", new Vector3(-6.7f, 2.05f, 5.72f), new Vector3(2.05f, 1.2f, 0.16f), darkMaterial, false);
        Box("Monitor Screen", new Vector3(-6.7f, 2.05f, 5.62f), new Vector3(1.84f, 0.98f, 0.04f),
            MakeMaterial(new Color(0.04f, 0.28f, 0.34f), 0f, 0f), false);
        Label("SECURE ACCESS  •  G3-CTRL  •  01:23", new Vector3(-6.7f, 2.12f, 5.58f), 0.025f, UIKit.Cyan);
        Box("Fingerprint Evidence Case", new Vector3(6.7f, 1.12f, 5.2f), new Vector3(2.5f, 0.12f, 1.4f), woodMaterial, true);
        Box("Fingerprint Display", new Vector3(6.7f, 1.28f, 5.2f), new Vector3(1.15f, 0.06f, 0.78f), brassMaterial, false);
        Label("FORENSIC LIFT", new Vector3(6.7f, 1.52f, 5.2f), 0.025f, UIKit.Gold);

        Box("Comparison Board", new Vector3(6.8f, 1.95f, 6.4f), new Vector3(2.8f, 2.3f, 0.18f), darkMaterial, false);
        Label("COMPARE THE EVIDENCE", new Vector3(6.8f, 2.75f, 6.27f), 0.043f, UIKit.Cyan);
        Label("Who had access at 01:23?", new Vector3(6.8f, 2.0f, 6.27f), 0.034f, UIKit.Cream);
        MakeInteractable("Evidence Comparison Board", new Vector3(6.8f, 1.95f, 6.4f),
            new Vector3(2.8f, 2.3f, 0.18f), new Color(0.65f, 0.43f, 0.15f), "compare", "Compare the evidence", true);

        Box("Room Security Notice", new Vector3(7.7f, 2.7f, 9.95f), new Vector3(1.4f, 1.8f, 0.12f), darkMaterial, false);
        Label("AUTHORIZED\nINVESTIGATION\nONLY", new Vector3(7.7f, 2.7f, 9.84f), 0.03f, UIKit.Gold);

        Light key = new GameObject("Investigation Key Light").AddComponent<Light>();
        key.transform.SetParent(transform, false);
        key.type = LightType.Point; key.color = new Color(0.70f, 0.83f, 1f); key.intensity = 2.8f; key.range = 18f;
        key.transform.localPosition = new Vector3(0f, 4.4f, 2.5f);
        Light warm = new GameObject("Evidence Desk Light").AddComponent<Light>();
        warm.transform.SetParent(transform, false);
        warm.type = LightType.Point; warm.color = new Color(1f, 0.66f, 0.35f); warm.intensity = 1.5f; warm.range = 10f;
        warm.transform.localPosition = new Vector3(0f, 3.2f, 3.1f);
    }

    void BuildSuspectDisplay(int index, float x)
    {
        Box("Suspect Profile Board " + (index + 1), new Vector3(x, 2.62f, 9.95f),
            new Vector3(3.7f, 3.75f, 0.2f), darkMaterial, false);
        Box("Suspect Photo " + (index + 1), new Vector3(x, 3.05f, 9.79f),
            new Vector3(2.2f, 1.8f, 0.08f), boardMaterial, false);

        // Stylized low-cost 3D busts make the profiles distinct without introducing external assets.
        Material coat = MakeMaterial(SuspectColors[index], 0.08f, 0.25f);
        Sphere("Suspect Head " + (index + 1), new Vector3(x, 3.35f, 9.68f), new Vector3(0.53f, 0.65f, 0.28f), coat);
        Capsule("Suspect Bust " + (index + 1), new Vector3(x, 2.73f, 9.70f), new Vector3(1.1f, 0.72f, 0.33f), coat);
        if (index == 2) Box("Mara Security Cap", new Vector3(x, 3.72f, 9.65f), new Vector3(0.72f, 0.18f, 0.34f), brassMaterial, false);
        if (index == 0) Box("Elias Collar", new Vector3(x, 2.98f, 9.48f), new Vector3(0.64f, 0.18f, 0.1f), UIKit.Cyan, false);
        if (index == 1) Box("Noah Work Badge", new Vector3(x + 0.26f, 2.72f, 9.48f), new Vector3(0.2f, 0.25f, 0.08f), UIKit.Gold, false);

        Label(SuspectNames[index], new Vector3(x, 2.10f, 9.77f), 0.043f, UIKit.Cream);
        Label(SuspectRoles[index], new Vector3(x, 1.77f, 9.77f), 0.026f, UIKit.Cyan);
        MakeInteractable("Suspect Profile " + SuspectNames[index], new Vector3(x, 2.62f, 9.95f),
            new Vector3(3.7f, 3.75f, 0.2f), SuspectColors[index], "suspect:" + index,
            "Examine " + SuspectNames[index], true);
    }

    void MakeEvidence(int index, Vector3 p)
    {
        Color c = index == 0 ? new Color(0.20f, 0.52f, 0.60f) :
            index == 1 ? new Color(0.68f, 0.58f, 0.30f) :
            index == 2 ? new Color(0.55f, 0.33f, 0.24f) : new Color(0.25f, 0.42f, 0.50f);
        GameObject file = Box("Evidence File " + (index + 1), p, new Vector3(1.25f, 0.12f, 0.85f), c, true);
        var item = file.AddComponent<Chapter4Interactable>();
        item.Initialize(this, "evidence:" + index, "Review " + EvidenceNames[index]);
        Label("FILE 0" + (index + 1), p + new Vector3(0f, 0.18f, 0f), 0.025f, UIKit.Cream);
    }

    void BuildProgress()
    {
        progressText = UIKit.Label(ui.root, "", 20, UIKit.Gold, TextAnchor.MiddleLeft,
            new Vector2(-400f, 245f), new Vector2(470f, 48f), FontStyle.Bold);
        progressText.gameObject.AddComponent<Shadow>();
    }

    public void Interact(string actionId)
    {
        if (string.IsNullOrEmpty(actionId) || Data == null || Data.chapter4Complete) return;
        if (actionId.StartsWith("suspect:"))
        {
            int index = ParseIndex(actionId);
            if (index < 0 || index >= SuspectNames.Length) return;
            if (comparisonUnlocked || Data.chapter4ComparedEvidence) ShowAccusation(index);
            else ShowSuspect(index);
            return;
        }
        if (actionId.StartsWith("evidence:"))
        {
            int index = ParseIndex(actionId);
            if (index >= 0 && index < EvidenceNames.Length) ShowEvidence(index);
            return;
        }
        if (actionId == "compare") ShowComparison();
    }

    int ParseIndex(string id)
    {
        int split = id.IndexOf(':');
        int value;
        return split >= 0 && int.TryParse(id.Substring(split + 1), out value) ? value : -1;
    }

    void ShowSuspect(int index)
    {
        ui.ShowDialog(SuspectNames[index] + "  •  " + SuspectRoles[index],
            "PROFILE\n" + SuspectDescriptions[index] + "\n\nSuspicion: " +
             (index == 2 ? "terminal badge access and an inconsistent alibi." :
              index == 0 ? "no restricted-area access and an unverified motive." :
              "a service trolley near the corridor, but an earlier clock-out."),
            UIKit.Cyan, true,
            new DialogButton("RECORD PROFILE", () => MarkSuspect(index), true),
            new DialogButton("BACK", null, true));
    }

    void MarkSuspect(int index)
    {
        string key = "suspect-" + index;
        if (!Data.chapter4InvestigatedSuspects.Contains(key)) Data.chapter4InvestigatedSuspects.Add(key);
        game.Saves.Save();
        RefreshProgress();
        ui.Toast("Profile reviewed: " + SuspectNames[index], UIKit.Good);
    }

    void ShowEvidence(int index)
    {
        bool reviewed = Data.chapter4ReviewedEvidence.Contains("evidence-" + index);
        ui.ShowDialog(EvidenceNames[index],
            "CASE FILE 0" + (index + 1) + "\n\n" + EvidenceDescriptions[index] +
            "\n\nCompare this record with the suspect statements and the other evidence.",
            UIKit.Gold, true,
            new DialogButton(reviewed ? "REVIEWED" : "ADD TO CASE BOARD",
                reviewed ? (System.Action)null : () => MarkEvidence(index), true),
            new DialogButton("BACK", null, true));
    }

    void MarkEvidence(int index)
    {
        string key = "evidence-" + index;
        if (!Data.chapter4ReviewedEvidence.Contains(key)) Data.chapter4ReviewedEvidence.Add(key);
        game.Saves.Save();
        RefreshProgress();
        ui.Toast("Evidence added to the case board.", UIKit.Good);
    }

    void ShowComparison()
    {
        if (!AllSuspectsReviewed() || !AllEvidenceReviewed())
        {
            ui.Toast("Review all three suspect profiles and all four evidence files first.", UIKit.Gold, 4f);
            return;
        }
        ui.ShowDialog("COMPARE THE CASE FILES",
            "Mara Vale says she had left, but the roster kept her in the control room until 02:00. Her badge opened the terminal at 01:23, and the forensic lift matches her personnel print.\n\nElias Reed had a motive but no restricted access. Noah Bell's shift ended before the break-in. The terminal log and CCTV timeline point to one suspect.",
            UIKit.Cyan, false,
            new DialogButton("UNLOCK SUSPECT IDENTIFICATION", UnlockIdentification, true));
    }

    void UnlockIdentification()
    {
        comparisonUnlocked = true;
        Data.chapter4ComparedEvidence = true;
        game.Saves.Save();
        RefreshProgress();
        ui.SetObjective("Select the suspect whose access, fingerprint, and alibi contradict the evidence");
        ui.Toast("Identification unlocked. Select a suspect profile to make your accusation.", UIKit.Cyan, 5f);
    }

    void ShowAccusation(int index)
    {
        ui.ShowDialog("FINAL IDENTIFICATION  •  " + SuspectNames[index],
            "You are ready to identify the person responsible for stealing the diamond. Confirm your choice after comparing the access log, forensic lift, shift roster, and CCTV timeline.",
            UIKit.Gold, true,
            new DialogButton("ACCUSE " + SuspectNames[index], () => ChooseSuspect(index), true),
            new DialogButton("RECONSIDER", null, true));
    }

    void ChooseSuspect(int index)
    {
        if (index == 2) { CompleteChapter(); return; }
        game.Audio.Play("Error");
        ui.SetObjective("Re-check the access log, fingerprint and shift timeline");
        ui.ShowDialog("INVESTIGATION INCOMPLETE",
            "That suspect does not fit the combined evidence. The comparison points to Mara Vale: her badge opened the terminal, her print matches the reader, and the roster contradicts her alibi. Review the case board and try again.",
            UIKit.Bad, false,
            new DialogButton("RETRY IDENTIFICATION", () => ui.Toast("Select a suspect profile to try again.", UIKit.Cyan), true));
    }

void CompleteChapter()
    {
        if (Data.chapter4Complete) return;
        Data.chapter4Complete = true;
        Data.chapter4IdentifiedSuspect = "Mara Vale (Guard 3 - Control Room)";
        Data.chapter5Unlocked = true;
        Data.currentChapter = Chapter5Manager.SceneName;
        game.Saves.Save();
        RefreshProgress();
        ui.SetObjective("Chapter 4 complete — Chapter 5 unlocked");
        game.Audio.Play("Success");
        StartCoroutine(PlaySuccessEffect());
        ui.ShowDialog("SUSPECT IDENTIFIED — CASE SOLVED",
            "Mara Vale, the night security officer, stole the missing diamond. Her badge opened the security terminal, her fingerprint matched the reader, and her claimed early departure contradicted the shift roster. The CCTV timeline confirms the access window.\n\nCHAPTER 4 COMPLETED. Continue to the final reveal.",
            UIKit.Good, false,
            new DialogButton("CONTINUE TO CHAPTER 5", () => game.Chapters.Load(Chapter5Manager.SceneName), false));
    }

void ShowCompletion()
    {
        ui.ShowDialog("CHAPTER 4 COMPLETED — SUSPECT IDENTIFIED",
            "The evidence identifies Mara Vale. Chapter 5 is unlocked; continue to the final reveal.",
            UIKit.Good, false,
            new DialogButton("CONTINUE TO CHAPTER 5", () => game.Chapters.Load(Chapter5Manager.SceneName), false));
    }

    bool AllSuspectsReviewed()
    {
        if (Data.chapter4InvestigatedSuspects == null) return false;
        for (int i = 0; i < SuspectNames.Length; i++)
            if (!Data.chapter4InvestigatedSuspects.Contains("suspect-" + i)) return false;
        return true;
    }

    bool AllEvidenceReviewed()
    {
        if (Data.chapter4ReviewedEvidence == null) return false;
        for (int i = 0; i < EvidenceNames.Length; i++)
            if (!Data.chapter4ReviewedEvidence.Contains("evidence-" + i)) return false;
        return true;
    }

    void RefreshProgress()
    {
        int suspects = Data.chapter4InvestigatedSuspects == null ? 0 : Data.chapter4InvestigatedSuspects.Count;
        int evidence = Data.chapter4ReviewedEvidence == null ? 0 : Data.chapter4ReviewedEvidence.Count;
        if (progressText != null) progressText.text = "SUSPECTS " + suspects + "/3   EVIDENCE " + evidence + "/4";
        if (suspects < 3) ui.SetObjective("Examine suspect profiles (" + suspects + "/3)");
        else if (evidence < 4) ui.SetObjective("Review case evidence (" + evidence + "/4)");
        else if (!Data.chapter4ComparedEvidence) ui.SetObjective("Compare evidence to unlock final identification");
        else ui.SetObjective("Identify Mara Vale using the complete case evidence");
    }

    GameObject MakeInteractable(string objectName, Vector3 p, Vector3 size, Color color, string id, string prompt, bool solid)
    {
        GameObject obj = Box(objectName, p, size, MakeMaterial(color, 0.08f, 0.3f), solid);
        var item = obj.AddComponent<Chapter4Interactable>();
        item.Initialize(this, id, prompt);
        return obj;
    }

    GameObject Box(string objectName, Vector3 p, Vector3 size, Color color, bool collider)
    {
        return Box(objectName, p, size, MakeMaterial(color, 0.05f, 0.25f), collider);
    }

    GameObject Box(string objectName, Vector3 p, Vector3 size, Material material, bool collider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = objectName;
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = size;
        var r = obj.GetComponent<Renderer>();
        if (r != null && material != null) r.sharedMaterial = material;
        if (!collider)
        {
            var c = obj.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        return obj;
    }

    void Sphere(string name, Vector3 p, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name; obj.transform.SetParent(transform, false);
        obj.transform.localPosition = p; obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        Collider c = obj.GetComponent<Collider>(); if (c != null) Destroy(c);
    }

    void Capsule(string name, Vector3 p, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        obj.name = name; obj.transform.SetParent(transform, false);
        obj.transform.localPosition = p; obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        Collider c = obj.GetComponent<Collider>(); if (c != null) Destroy(c);
    }

    void Label(string value, Vector3 p, float size, Color color)
    {
        GameObject go = new GameObject("Case Label - " + value.Replace("\n", " "));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = p;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = new Vector3(-1f, 1f, 1f);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = value; text.font = UIKit.Font; text.fontSize = 42; text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = color;
    }

    Material MakeMaterial(Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material material = new Material(shader);
        ownedMaterials.Add(material);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    IEnumerator PlaySuccessEffect()
    {
        successFX = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        successFX.name = "Chapter 4 Success Effect";
        successFX.transform.position = new Vector3(0f, 2.2f, 4.2f);
        successFX.transform.localScale = Vector3.one * 0.15f;
        Material glow = MakeMaterial(new Color(1f, 0.78f, 0.18f), 0f, 0f);
        if (glow.HasProperty("_EmissionColor"))
        {
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(1f, 0.56f, 0.05f) * 2f);
        }
        successFX.GetComponent<Renderer>().sharedMaterial = glow;
        Light fxLight = successFX.AddComponent<Light>();
        fxLight.color = new Color(1f, 0.72f, 0.25f); fxLight.intensity = 2.5f; fxLight.range = 4f;
        Collider c = successFX.GetComponent<Collider>(); if (c != null) Destroy(c);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float scale = Mathf.Lerp(0.15f, 1.1f, t / 0.8f);
            successFX.transform.localScale = Vector3.one * scale;
            yield return null;
        }
        Destroy(successFX, 0.35f);
    }

    void OnDestroy()
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
        ownedMaterials.Clear();
    }

}