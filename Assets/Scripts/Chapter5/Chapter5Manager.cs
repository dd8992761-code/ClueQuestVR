using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Final diamond recovery chapter. Reuses the existing PlayerController/VRRig, raycast
/// interaction, world-space UI, GameManager, AudioManager, ChapterManager and SaveManager.
/// </summary>
public sealed class Chapter5Manager : MonoBehaviour
{
    public const string SceneName = "Chapter5_FinalReveal";

    static readonly string[] EvidenceNames =
    {
        "Security terminal access log",
        "Control-room fingerprint lift",
        "Night shift roster",
        "Restricted-door CCTV report"
    };
    static readonly string[] EvidenceDescriptions =
    {
        "At 01:23 badge G3-CTRL opened the terminal and changed the diamond gallery camera schedule.",
        "The terminal reader fingerprint matched Mara Vale's personnel print; the other two guards did not match.",
        "The roster assigned Mara Vale, Guard 3, to the Control Room until 02:00. Guard 1 was in the Main Hall; Guard 2 clocked out at 00:50.",
        "The restricted door opened from inside at 01:23, immediately after the terminal session. The person knew the camera blind spot."
    };

    GameManager game;
    PlayerController player;
    PlayerInteraction interaction;
    UIManager ui;
    Text progressText;
    Transform suspectRoot;
    Transform suspectHead;
    GameObject lockerDoor;
    Chapter5Interactable lockerTarget;
    GameObject diamond;
    Mesh diamondMesh;
    Grabbable diamondGrabbable;
    Rigidbody diamondBody;
    Vector3 diamondHiddenPosition;
    Vector3 caseDropPosition;
    readonly List<Material> ownedMaterials = new List<Material>();
    float suspectIdleTime;
    bool diamondPickupSaved;

    SaveData Data { get { return game != null && game.Saves != null ? game.Saves.Data : null; } }
    string SuspectName
    {
        get
        {
            if (Data != null && !string.IsNullOrEmpty(Data.chapter4IdentifiedSuspect))
                return Data.chapter4IdentifiedSuspect;
            if (Data != null && !string.IsNullOrEmpty(Data.identifiedSuspect))
                return Data.identifiedSuspect;
            return "Guard 3 - Control Room";
        }
    }

    void Start()
    {
        game = GameManager.Ensure();
        game.BeginScene(true);
        player = PlayerController.Create(new Vector3(0f, 0f, -5.5f), 0f, game.IsVR, true);
        interaction = player.gameObject.AddComponent<PlayerInteraction>();
        interaction.player = player;
        ui = UIManager.Create(player.cam, game.IsVR, true);
        game.Fader.Attach(player.cam);

        BuildEnvironment();
        progressText = UIKit.Label(ui.root, "", 20, UIKit.Gold, TextAnchor.MiddleLeft,
            new Vector2(-400f, 245f), new Vector2(520f, 46f), FontStyle.Bold);
        progressText.gameObject.AddComponent<Shadow>();
        game.Audio.PlayMusic("Music");
        game.Audio.PlayAmbience("Ambience");
        game.Fader.Fade(0f, 0f).MoveNext();

        if (!Data.chapter4Complete || !Data.chapter5Unlocked)
        {
            ui.SetObjective("Chapter 5 locked — complete Chapter 4 first");
            ui.ShowDialog("FINAL REVEAL LOCKED",
                "Identify the suspect and complete the investigation in Chapter 4 before beginning the final reveal.",
                UIKit.Bad, false,
                new DialogButton("RETURN TO CHAPTER 4", () => game.Chapters.Load(Chapter4Manager.SceneName), false),
                new DialogButton("MAIN MENU", () => game.Chapters.ReturnToMenu(), false));
            return;
        }

        if (!Data.chapter5Entered)
        {
            Data.chapter5Entered = true;
            Data.currentChapter = SceneName;
            game.Saves.Save();
        }

        RefreshProgress();
        if (Data.gameComplete || Data.chapter5Complete)
        {
            ShowEnding();
            return;
        }

        ui.ShowDialog("CHAPTER 5 — THE FINAL REVEAL",
            "Welcome to the final stage of your investigation. Meet " + SuspectName +
            ", present the evidence you collected, and listen for the location of the missing diamond. " +
            "Then search the security equipment locker, pick up the diamond with the controller trigger, and return it to the secure display case.\n\n" +
            "Left stick moves. Right stick turns. Point and use the controller trigger to interact; grip or trigger picks up the diamond.",
            UIKit.Cyan, false,
            new DialogButton("ENTER FINAL INVESTIGATION", () =>
            {
                RefreshProgress();
                // Chapter 5 instructions are displayed as readable text; no Chapter 5 narration clip is installed.
            }, true));
    }

    void Update()
    {
        if (suspectRoot != null)
        {
            suspectIdleTime += Time.deltaTime;
            suspectRoot.localPosition = new Vector3(0f, Mathf.Sin(suspectIdleTime * 1.5f) * 0.012f, 6.3f);
            if (suspectHead != null)
                suspectHead.localRotation = Quaternion.Euler(0f, Mathf.Sin(suspectIdleTime * 0.55f) * 4f, 0f);
        }

        if (!diamondPickupSaved && diamondGrabbable != null && diamondGrabbable.IsHeld)
        {
            Data.chapter5DiamondPickedUp = true;
            diamondPickupSaved = true;
            game.Saves.Save();
            RefreshProgress();
            ui.Toast("Diamond secured in your hand. Return it to the lit display case.", UIKit.Good, 4f);
            game.Audio.Play("Pickup");
        }
    }

    public bool CanInteract(string id)
    {
        if (Data == null || !Data.chapter4Complete || !Data.chapter5Unlocked ||
            Data.chapter5Complete || Data.gameComplete) return false;
        if (id == "locker")
            return Data.chapter5FinalClueFound && !Data.chapter5DiamondRevealed;
        if (id == "case")
            return Data.chapter5DiamondRevealed && !Data.chapter5DiamondRecovered;
        if (id == "evidence")
            return Data.chapter5SuspectMet;
        return id == "suspect";
    }

    public void Interact(string id)
    {
        if (!CanInteract(id)) return;
        game.Audio.Play("Interact");
        if (id == "suspect") MeetSuspect();
        else if (id == "evidence") ReviewEvidence();
        else if (id == "locker") SearchLocker();
        else if (id == "case") CheckDisplayCase();
    }

    void MeetSuspect()
    {
        if (!Data.chapter5SuspectMet)
        {
            Data.chapter5SuspectMet = true;
            game.Saves.Save();
            RefreshProgress();
        }

        ui.ShowDialog("SUSPECT CONFRONTATION — " + SuspectName.ToUpperInvariant(),
            "The Control Room guard stands before you. Mara Vale denies taking the diamond, but admits that only Guard 3 could use badge G3-CTRL and alter the gallery camera schedule. The evidence is ready to be presented.",
            UIKit.Cyan, true,
            new DialogButton("REVIEW THE CASE EVIDENCE", ReviewEvidence, true),
            new DialogButton("CONTINUE CONFRONTATION", null, true));
    }

    void ReviewEvidence()
    {
        if (!Data.chapter5SuspectMet)
        {
            ui.Toast("Meet the identified suspect before presenting the case.", UIKit.Gold);
            return;
        }

        StringBuilder body = new StringBuilder();
        body.AppendLine("CHAPTER 1 CLUES");
        if (Data.clues != null && Data.clues.Count > 0)
        {
            for (int i = 0; i < Data.clues.Count; i++)
                body.AppendLine("• " + Data.clues[i]);
        }
        else body.AppendLine("The saved Chapter 1 record confirms the museum clue objective was completed.");

        body.AppendLine("\nCHAPTER 3 CCTV EVIDENCE");
        body.AppendLine("The entrance, exhibition, corridor and restricted-area recordings were investigated.");

        body.AppendLine("\nCHAPTER 4 CASE FILES REVIEWED");
        bool any = false;
        if (Data.chapter4ReviewedEvidence != null)
        {
            for (int i = 0; i < EvidenceNames.Length; i++)
            {
                if (Data.chapter4ReviewedEvidence.Contains("evidence-" + i))
                {
                    body.AppendLine("• " + EvidenceNames[i] + ": " + EvidenceDescriptions[i]);
                    any = true;
                }
            }
        }
        if (!any)
            body.AppendLine("Chapter 4 completion records that the full evidence set was reviewed and compared.");
        body.AppendLine("\nIdentified suspect: " + SuspectName);

        if (Data.chapter5EvidencePresented)
        {
            ui.ShowDialog("THE CASE FILE",
                body.ToString() + "\n\nThe evidence has already been formally presented.",
                UIKit.Gold, true,
                new DialogButton("BACK", null, true));
            return;
        }

        ui.ShowDialog("PRESENT THE COLLECTED EVIDENCE",
            body.ToString() + "\n\nPresent the complete case file to the suspect.",
            UIKit.Gold, true,
            new DialogButton("PRESENT EVIDENCE", PresentEvidence, true),
            new DialogButton("BACK", null, true));
    }

    void PresentEvidence()
    {
        if (!Data.chapter5SuspectMet || !Data.chapter4Complete) return;
        Data.chapter5EvidencePresented = true;
        Data.chapter5ConfrontationComplete = true;
        Data.chapter5ConfessionHeard = true;
        Data.chapter5FinalClueFound = true;
        game.Saves.Save();
        RefreshProgress();
        if (suspectHead != null) suspectHead.localRotation = Quaternion.Euler(12f, -8f, 0f);
        game.Audio.Play("Success");
        ui.ShowDialog("CONFESSION — FINAL CLUE",
            SuspectName + " lowers her eyes as you lay out the terminal log, matching fingerprint, shift roster, and restricted-area recording. " +
            "She confesses: I hid the diamond inside the security equipment locker behind the archive workbench and planned to move it later.\n\n" +
            "The confession identifies the locker. Search it and recover the diamond.",
            UIKit.Good, false,
            new DialogButton("SEARCH THE SECURITY LOCKER", SearchLocker, true));
        ui.SetObjective("Search the equipment locker behind the archive workbench");
    }

    void SearchLocker()
    {
        ui.ShowDialog("SECURITY EQUIPMENT LOCKER",
            "The confession points to this locker. The lock is already open; a hidden compartment is visible inside.",
            UIKit.Gold, true,
            new DialogButton("OPEN THE HIDDEN COMPARTMENT", RevealDiamond, true),
            new DialogButton("BACK", null, true));
    }

    void RevealDiamond()
    {
        if (Data.chapter5DiamondRevealed) return;
        Data.chapter5DiamondRevealed = true;
        game.Saves.Save();
        if (lockerDoor != null) lockerDoor.SetActive(false);
        if (diamond != null) diamond.SetActive(true);
        RefreshProgress();
        game.Audio.Play("Success");
        StartCoroutine(DiamondRevealEffect());
        ui.ShowDialog("THE MISSING DIAMOND",
            "You found the stolen diamond inside the locker’s hidden compartment. Point at it and press the controller trigger or grip to pick it up. Carry it across the room to the secure display case.",
            UIKit.Cyan, false,
            new DialogButton("RECOVER THE DIAMOND", null, true));
        ui.SetObjective("Pick up the diamond and carry it to the secure display case");
    }

    IEnumerator DiamondRevealEffect()
    {
        if (diamond == null) yield break;
        Light gemLight = diamond.GetComponent<Light>();
        if (gemLight == null) gemLight = diamond.AddComponent<Light>();
        gemLight.color = new Color(0.35f, 0.85f, 1f);
        gemLight.range = 2.5f;
        gemLight.intensity = 0f;
        float t = 0f;
        while (t < 1.1f)
        {
            if (gemLight == null) yield break;
            t += Time.deltaTime;
            gemLight.intensity = Mathf.Lerp(0f, 1.6f, t / 1.1f);
            diamond.transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
    }

    void CheckDisplayCase()
    {
        if (diamondGrabbable == null || !Data.chapter5DiamondPickedUp)
        {
            ui.Toast("Find and pick up the diamond before returning it.", UIKit.Gold);
            return;
        }
        if (diamondGrabbable.IsHeld)
        {
            ui.Toast("Release the diamond on the display platform, then use the case.", UIKit.Gold, 4f);
            return;
        }
        if (Vector3.Distance(diamond.transform.position, caseDropPosition) > 1.35f)
        {
            ui.Toast("The diamond is not on the display platform yet. Carry it to the case and release it.", UIKit.Gold, 4f);
            return;
        }

        ui.ShowDialog("SECURE DISPLAY CASE",
            "The missing diamond is resting on the display platform. Secure it to confirm recovery and close the case.",
            UIKit.Cyan, true,
            new DialogButton("SECURE THE DIAMOND", SecureDiamond, true),
            new DialogButton("NOT YET", null, true));
    }

    void SecureDiamond()
    {
        if (diamond == null || diamondGrabbable == null || diamondGrabbable.IsHeld ||
            Vector3.Distance(diamond.transform.position, caseDropPosition) > 1.35f)
        {
            ui.Toast("Place the diamond on the display platform before securing it.", UIKit.Gold);
            return;
        }

        Data.chapter5DiamondRecovered = true;
        Data.chapter5Complete = true;
        Data.gameComplete = true;
        Data.currentChapter = SceneName;
        diamond.transform.position = caseDropPosition;
        diamond.transform.rotation = Quaternion.identity;
        diamondBody.isKinematic = true;
        diamondBody.useGravity = false;
        diamond.GetComponent<Collider>().enabled = false;
        game.Saves.Save();
        RefreshProgress();
        game.Audio.Play("Success");
        ShowEnding();
    }

    void ShowEnding()
    {
        ui.SetObjective("CASE CLOSED — the diamond has been recovered");
        ui.Toast("CASE CLOSED! The Missing Diamond Has Been Recovered.", UIKit.Good, 6f);
        ui.ShowDialog("CASE CLOSED!",
            "CONGRATULATIONS, DETECTIVE!\n\nTHE MISSING DIAMOND HAS BEEN RECOVERED.\n\n" +
            "The thief was " + SuspectName + ". The badge access, fingerprint, roster and CCTV evidence exposed the theft. " +
            "After the confession, you recovered the diamond from the security equipment locker and returned it to the museum display case.\n\n" +
            "Thank you for playing CLUEQUEST VR.",
            UIKit.Good, false,
            new DialogButton("RESTART GAME", ConfirmRestart, false),
            new DialogButton("RETURN TO MAIN MENU", () => game.Chapters.ReturnToMenu(), false),
            new DialogButton("EXIT", ExitGame, false));
    }

    void ConfirmRestart()
    {
        ui.ShowDialog("START A NEW INVESTIGATION?",
            "Starting again clears the current story progress while keeping your audio and movement settings.",
            UIKit.Gold, false,
            new DialogButton("START NEW INVESTIGATION", () => game.Chapters.StartNewInvestigation(), false),
            new DialogButton("CANCEL", null, true));
    }

    void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void RefreshProgress()
    {
        int done = 1; // entering this scene completes the arrival objective
        if (Data.chapter5SuspectMet) done++;
        if (Data.chapter5EvidencePresented) done++;
        if (Data.chapter5FinalClueFound) done++;
        if (Data.chapter5DiamondRevealed) done++;
        if (Data.chapter5DiamondPickedUp) done++;
        if (Data.chapter5DiamondRecovered) done++;
        if (progressText != null) progressText.text = "FINAL INVESTIGATION  " + done + "/7";
        if (Data.chapter5DiamondRecovered)
            ui.SetObjective("Return the diamond complete — close the investigation");
        else if (Data.chapter5DiamondPickedUp)
            ui.SetObjective("Carry the diamond to the secure display case");
        else if (Data.chapter5DiamondRevealed)
            ui.SetObjective("Pick up the diamond in the security locker");
        else if (Data.chapter5FinalClueFound)
            ui.SetObjective("Search the security equipment locker");
        else if (Data.chapter5EvidencePresented)
            ui.SetObjective("Follow the suspect's confession to the locker");
        else if (Data.chapter5SuspectMet)
            ui.SetObjective("Present the saved evidence to the suspect");
        else
            ui.SetObjective("Meet " + SuspectName + " in the confrontation area");
    }

    void BuildEnvironment()
    {
        Material floor = MakeMaterial(new Color(0.10f, 0.12f, 0.15f), 0.08f, 0.65f);
        Material wall = MakeMaterial(new Color(0.15f, 0.18f, 0.21f), 0.04f, 0.18f);
        Material dark = MakeMaterial(new Color(0.025f, 0.035f, 0.05f), 0.15f, 0.55f);
        Material wood = MakeMaterial(new Color(0.25f, 0.15f, 0.09f), 0.28f, 0.3f);
        Material gold = MakeMaterial(new Color(0.66f, 0.48f, 0.18f), 0.78f, 0.72f);
        Material cyan = MakeMaterial(new Color(0.04f, 0.35f, 0.43f), 0.15f, 0.55f);
        Material paper = MakeMaterial(new Color(0.76f, 0.72f, 0.60f), 0.02f, 0.2f);

        Box("Final Security Room Floor", new Vector3(0f, -0.12f, 2f), new Vector3(18f, 0.24f, 24f), floor, true);
        Box("Final Rear Wall", new Vector3(0f, 2.6f, 13.7f), new Vector3(18f, 5.2f, 0.3f), wall, true);
        Box("Final Left Wall", new Vector3(-8.85f, 2.6f, 2f), new Vector3(0.3f, 5.2f, 23f), wall, true);
        Box("Final Right Wall", new Vector3(8.85f, 2.6f, 2f), new Vector3(0.3f, 5.2f, 23f), wall, true);
        Box("Final Ceiling", new Vector3(0f, 5.25f, 2f), new Vector3(18f, 0.2f, 23f), wall, true);

        Box("Investigation Desk", new Vector3(0f, 0.94f, 0.9f), new Vector3(9.5f, 0.18f, 2.2f), wood, true);
        Box("Desk Front", new Vector3(0f, 0.48f, 1.75f), new Vector3(9.1f, 0.86f, 0.2f), dark, true);
        for (int x = -4; x <= 4; x += 8)
            Box("Desk Pedestal", new Vector3(x, 0.45f, 0.9f), new Vector3(0.28f, 0.9f, 1.7f), dark, true);

        Box("Final Case Board", new Vector3(0f, 3.4f, 13.52f), new Vector3(8.6f, 1.8f, 0.12f), dark, false);
        Label("FINAL INVESTIGATION  •  CLUEQUEST VR", new Vector3(0f, 4.05f, 13.42f), 0.05f, UIKit.Cyan);
        Label("THE SECURITY RECORDS POINT TO " + SuspectName.ToUpperInvariant(),
            new Vector3(0f, 3.42f, 13.42f), 0.033f, UIKit.Cream);

        // Saved evidence is physically laid out on the desk; the interactable opens the full case file.
        for (int i = 0; i < 4; i++)
        {
            float x = -3.35f + i * 2.2f;
            Box("Final Evidence Card " + (i + 1), new Vector3(x, 1.08f, 0.75f),
                new Vector3(1.7f, 0.06f, 1.1f), paper, false);
            Label("FILE 0" + (i + 1), new Vector3(x, 1.18f, 0.55f), 0.025f, Color.black);
            Label(EvidenceNames[i], new Vector3(x, 1.18f, 0.88f), 0.018f, Color.black);
        }
        MakeInteractable("Evidence Presentation File", new Vector3(0f, 1.18f, 1.45f),
            new Vector3(3.2f, 0.16f, 0.48f), cyan, "evidence", "Present the collected evidence");

        BuildSuspect(dark, wood, gold);
        BuildLocker(dark, gold, paper);
        BuildDisplayCase(dark, gold, cyan);
        BuildDiamond();

        Light key = new GameObject("Final Investigation Key Light").AddComponent<Light>();
        key.transform.SetParent(transform, false);
        key.type = LightType.Point; key.color = new Color(0.68f, 0.82f, 1f); key.intensity = 2.8f; key.range = 17f;
        key.transform.localPosition = new Vector3(0f, 4.2f, 2.7f);
        Light confrontation = new GameObject("Confrontation Spot Light").AddComponent<Light>();
        confrontation.transform.SetParent(transform, false);
        confrontation.type = LightType.Spot; confrontation.color = new Color(1f, 0.68f, 0.32f);
        confrontation.intensity = 3.5f; confrontation.range = 10f; confrontation.spotAngle = 70f;
        confrontation.transform.localPosition = new Vector3(0f, 4.3f, 5.8f);
        confrontation.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        Light caseLight = new GameObject("Diamond Display Light").AddComponent<Light>();
        caseLight.transform.SetParent(transform, false);
        caseLight.type = LightType.Spot; caseLight.color = new Color(0.45f, 0.85f, 1f);
        caseLight.intensity = 2.5f; caseLight.range = 7f; caseLight.spotAngle = 55f;
        caseLight.transform.localPosition = new Vector3(-5.8f, 3.3f, 7.4f);
        caseLight.transform.localRotation = Quaternion.Euler(50f, -15f, 0f);
    }

    void BuildSuspect(Material dark, Material coat, Material gold)
    {
        GameObject root = new GameObject("Confrontation Suspect - " + SuspectName);
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, 6.3f);
        suspectRoot = root.transform;

        GameObject body = Primitive(PrimitiveType.Capsule, "Mara Vale - Security Uniform", suspectRoot,
            new Vector3(0f, 0.9f, 0f), new Vector3(0.78f, 0.92f, 0.54f), coat, false);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        GameObject head = Primitive(PrimitiveType.Sphere, "Mara Vale - Head", suspectRoot,
            new Vector3(0f, 1.88f, 0f), new Vector3(0.42f, 0.52f, 0.4f), MakeMaterial(new Color(0.67f, 0.49f, 0.37f), 0f, 0.15f), false);
        suspectHead = head.transform;
        Primitive(PrimitiveType.Cube, "Security Cap", suspectRoot, new Vector3(0f, 2.18f, 0f),
            new Vector3(0.62f, 0.14f, 0.48f), dark, false);
        Primitive(PrimitiveType.Cube, "Guard Badge", suspectRoot, new Vector3(0.2f, 1.25f, -0.28f),
            new Vector3(0.14f, 0.2f, 0.035f), gold, false);
        Primitive(PrimitiveType.Cube, "Suspect Footwear", suspectRoot, new Vector3(-0.2f, 0.08f, 0.02f),
            new Vector3(0.34f, 0.16f, 0.52f), dark, false);
        Primitive(PrimitiveType.Cube, "Suspect Footwear 2", suspectRoot, new Vector3(0.2f, 0.08f, 0.02f),
            new Vector3(0.34f, 0.16f, 0.52f), dark, false);

        BoxCollider target = root.AddComponent<BoxCollider>();
        target.center = new Vector3(0f, 1.15f, 0f);
        target.size = new Vector3(1.35f, 2.5f, 0.8f);
        var item = root.AddComponent<Chapter5Interactable>();
        item.Initialize(this, "suspect", "Confront " + SuspectName);
        Label("GUARD 3  •  CONTROL ROOM", new Vector3(0f, 2.55f, 6.0f), 0.034f, UIKit.Gold);
    }

    void BuildLocker(Material dark, Material gold, Material paper)
    {
        Vector3 center = new Vector3(6.15f, 1.45f, 7.7f);
        Box("Security Equipment Locker", center, new Vector3(2.2f, 2.9f, 1.8f), dark, true);
        Box("Archive Locker Interior", new Vector3(6.15f, 1.45f, 6.76f),
            new Vector3(1.8f, 2.55f, 0.05f), paper, false);
        lockerDoor = Box("Locker Door - Search", new Vector3(6.15f, 1.45f, 6.72f),
            new Vector3(2f, 2.72f, 0.12f), gold, true);
        lockerTarget = lockerDoor.AddComponent<Chapter5Interactable>();
        lockerTarget.Initialize(this, "locker", "Search the equipment locker");
        if (Data.chapter5DiamondRevealed || Data.chapter5DiamondRecovered) lockerDoor.SetActive(false);
        Label("ARCHIVE EQUIPMENT", new Vector3(6.15f, 2.75f, 6.64f), 0.032f, UIKit.Cream);
        for (int i = 0; i < 3; i++)
            Box("Locker Shelf", new Vector3(6.15f, 0.7f + i * 0.7f, 7.2f),
                new Vector3(1.8f, 0.07f, 1.0f), dark, false);

        diamondHiddenPosition = new Vector3(6.15f, 1.85f, 7.2f);
        Label("ARCHIVE WORKBENCH", new Vector3(6.15f, 0.75f, 6.53f), 0.028f, UIKit.Cyan);
    }

    void BuildDisplayCase(Material dark, Material gold, Material cyan)
    {
        Vector3 c = new Vector3(-5.8f, 0f, 7.4f);
        caseDropPosition = c + new Vector3(0f, 1.35f, 0f);
        Box("Secure Diamond Display Base", c + new Vector3(0f, 0.65f, 0f),
            new Vector3(2.6f, 1.3f, 2.2f), dark, true);
        Box("Secure Display Platform", caseDropPosition, new Vector3(1.55f, 0.12f, 1.35f), gold, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box("Display Case Corner", caseDropPosition + new Vector3(x * 0.78f, 0.65f, z * 0.68f),
                    new Vector3(0.08f, 1.3f, 0.08f), cyan, false);
        Box("Case Header", caseDropPosition + new Vector3(0f, 1.32f, 0f),
            new Vector3(1.7f, 0.12f, 1.45f), dark, false);
        Label("SECURE DISPLAY CASE", caseDropPosition + new Vector3(0f, 1.55f, -0.9f), 0.035f, UIKit.Gold);
        GameObject caseTarget = Box("Diamond Return Interaction", c + new Vector3(0f, 1.05f, -1.1f),
            new Vector3(1.5f, 0.9f, 0.12f), gold, true);
        var item = caseTarget.AddComponent<Chapter5Interactable>();
        item.Initialize(this, "case", "Return diamond to secure case");
    }

    void BuildDiamond()
    {
        diamond = new GameObject("The Missing Diamond");
        diamond.transform.SetParent(transform, false);
        bool alreadyRecovered = Data.chapter5DiamondRecovered;
        diamond.transform.localPosition = alreadyRecovered ? transform.InverseTransformPoint(caseDropPosition) : diamondHiddenPosition;
        diamond.transform.localScale = Vector3.one * 0.8f;
        diamondMesh = MakeDiamondMesh();
        diamond.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
        MeshRenderer renderer = diamond.AddComponent<MeshRenderer>();
        Material gem = MakeMaterial(new Color(0.23f, 0.85f, 1f), 0.72f, 0.92f);
        if (gem.HasProperty("_EmissionColor"))
        {
            gem.EnableKeyword("_EMISSION");
            gem.SetColor("_EmissionColor", new Color(0.12f, 0.55f, 1f) * 1.7f);
        }
        renderer.sharedMaterial = gem;
        MeshCollider collider = diamond.AddComponent<MeshCollider>();
        collider.sharedMesh = diamondMesh;
        collider.convex = true;
        diamondBody = diamond.AddComponent<Rigidbody>();
        diamondBody.mass = 0.28f;
        diamondBody.useGravity = true;
        diamondBody.interpolation = RigidbodyInterpolation.Interpolate;
        diamondGrabbable = diamond.AddComponent<Grabbable>();
        diamondGrabbable.itemName = "The Missing Diamond";
        diamondGrabbable.description = "The museum diamond recovered from the security locker. Return it to its display case.";
        diamondPickupSaved = Data.chapter5DiamondPickedUp;
        if (alreadyRecovered)
        {
            diamondBody.isKinematic = true;
            diamondBody.useGravity = false;
            diamond.GetComponent<Collider>().enabled = false;
        }
        diamond.SetActive(Data.chapter5DiamondRevealed || Data.chapter5DiamondRecovered);
    }

    Mesh MakeDiamondMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "Faceted Museum Diamond";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.38f, 0f),
            new Vector3(0f, -0.35f, 0f),
            new Vector3(-0.28f, 0f, -0.2f),
            new Vector3(0.28f, 0f, -0.2f),
            new Vector3(0.28f, 0f, 0.2f),
            new Vector3(-0.28f, 0f, 0.2f)
        };
        mesh.triangles = new[]
        {
            0,3,2, 0,4,3, 0,5,4, 0,2,5,
            1,2,3, 1,3,4, 1,4,5, 1,5,2
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    bool IsStoryAvailable()
    {
        return Data != null && Data.chapter4Complete && Data.chapter5Unlocked &&
            !Data.chapter5Complete && !Data.gameComplete;
    }

    GameObject MakeInteractable(string objectName, Vector3 p, Vector3 size, Material material, string id, string prompt)
    {
        GameObject obj = Box(objectName, p, size, material, true);
        var item = obj.AddComponent<Chapter5Interactable>();
        item.Initialize(this, id, prompt);
        return obj;
    }

    GameObject Box(string name, Vector3 p, Vector3 size, Material material, bool collider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = size;
        if (material != null) obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider)
        {
            Collider c = obj.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        return obj;
    }

    GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 p, Vector3 scale, Material material, bool hasCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = scale;
        if (material != null) obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!hasCollider)
        {
            Collider c = obj.GetComponent<Collider>();
            if (c != null) Destroy(c);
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
        ownedMaterials.Add(material);
        return material;
    }

    void Label(string value, Vector3 p, float size, Color color)
    {
        GameObject go = new GameObject("Final Case Label - " + value.Replace("\n", " "));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = p;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = new Vector3(-1f, 1f, 1f);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = value;
        text.font = UIKit.Font;
        text.fontSize = 42;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
    }

    void OnDestroy()
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
        ownedMaterials.Clear();
        if (diamondMesh != null) Destroy(diamondMesh);
    }
}