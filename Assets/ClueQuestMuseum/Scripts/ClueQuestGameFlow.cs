using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class ClueQuestGameFlow : MonoBehaviour
{
    private enum Screen { Menu, HowTo, Story, Explore, Password, Cctv, Suspects, Reveal, Settings, Pause }
    private const string Password = "1842";
    private const string Culprit = "Daniel Carter";
    private const string PasswordKey = "CQ_SecurityCodeSolved";
    private const string CctvKey = "CQ_CCTVCollected";
    private readonly List<UnityEngine.Events.UnityAction<SelectEnterEventArgs>> clueHandlers = new List<UnityEngine.Events.UnityAction<SelectEnterEventArgs>>();
    private readonly List<XRSimpleInteractable> clueTargets = new List<XRSimpleInteractable>();

    private Screen current = Screen.Menu;
    private Canvas canvas;
    private RectTransform panel;
    private TMP_Text title;
    private TMP_Text body;
    private string enteredCode = "";
    private bool cctvCollected;
    private readonly bool[] cctvViewed = new bool[5];
    private int selectedCctvFeed;
    
    private Camera[] cctvCameras = new Camera[5];
    private RawImage cctvPreview;
private Camera viewCamera;
    private GameObject recoveredDiamond;
    public AudioClip buttonClickClip;
    public AudioClip clueCollectClip;
    public AudioClip ambienceClip;
    public AudioClip victoryClip;
    private AudioSource uiAudioSource;
    private AudioSource ambienceSource;
    private Screen previousScreen = Screen.Menu;
    private bool victoryPlayed;

    private PointerEventData pcPointerData;
    private GameObject pcPointerPress;
    private GameObject pcPointerClick;

    private bool pcMode;
    private Transform xrRigRoot;
    private CharacterController xrCharacter;
    private float cameraPitch;
    private float verticalSpeed;
    private readonly Dictionary<Behaviour, bool> xrBehaviourStates = new Dictionary<Behaviour, bool>();


private void Awake()
    {
        viewCamera = Camera.main;
        if (viewCamera == null) viewCamera = FindFirstObjectByType<Camera>();
        SetupCctvCameras();
        cctvCollected = PlayerPrefs.GetInt(CctvKey, 0) == 1;
        for (int i = 1; i <= 4; i++) cctvViewed[i] = PlayerPrefs.GetInt("CQ_CCTVFeed_" + i, 0) == 1;
        FindDiamond();
        InitializeControlMode();
        SetupAudio();
        BuildCanvas();
        RegisterClues();
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Main Menu") Show(Screen.Menu);
        else if (scene == "Mission Briefing") Show(Screen.Story);
        else if (scene == "Computer Puzzle") Show(Screen.Password);
        else if (scene == "CCTV Investigation") Show(Screen.Cctv);
        else if (scene == "Suspect Selection") Show(Screen.Suspects);
        else if (scene == "Final Reveal") Show(Screen.Reveal);
        else Show(Screen.Explore);
    }

private void Update()
    {
        if (!pcMode) return;
        HandlePcPointer();
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && current != Screen.Menu)
        {
            if (current == Screen.Pause) Show(previousScreen);
            else { previousScreen = current; Show(Screen.Pause); }
        }
        if (current == Screen.Explore) UpdatePcControls();
    }


    private void LateUpdate()
    {
        if (canvas == null || viewCamera == null) return;
        Transform t = canvas.transform;
        t.position = viewCamera.transform.position + viewCamera.transform.forward * 1.25f;
        t.rotation = Quaternion.LookRotation(t.position - viewCamera.transform.position, viewCamera.transform.up);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < clueTargets.Count; i++)
            if (clueTargets[i] != null && clueHandlers[i] != null)
                clueTargets[i].selectEntered.RemoveListener(clueHandlers[i]);
    }

private void FindDiamond()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include);
        Transform selected = null;
        float selectedScale = float.MaxValue;

        foreach (Transform t in all)
        {
            if (t.name != "diamond") continue;
            float scale = t.lossyScale.magnitude;
            if (scale > 0.001f && scale < selectedScale)
            {
                selected = t;
                selectedScale = scale;
            }
        }

        foreach (Transform t in all)
            if (t.name == "diamond" && t != selected)
                t.gameObject.SetActive(false);

        recoveredDiamond = selected != null ? selected.gameObject : null;
        if (recoveredDiamond != null)
            recoveredDiamond.SetActive(PlayerPrefs.GetInt("CQ_DiamondRecovered", 0) == 1);
    }

    private void RegisterClues()
    {
        MuseumClueInteractable[] clues = FindObjectsByType<MuseumClueInteractable>(FindObjectsSortMode.None);
        foreach (MuseumClueInteractable clue in clues)
        {
            XRSimpleInteractable target = clue.GetComponent<XRSimpleInteractable>();
            if (target == null) continue;
            UnityEngine.Events.UnityAction<SelectEnterEventArgs> handler = args => OnClueFound(clue.gameObject.name);
            target.selectEntered.AddListener(handler);
            clueTargets.Add(target);
            clueHandlers.Add(handler);
        }
    }

    private int CluesFound()
    {
        int count = 0;
        MuseumClueInteractable[] clues = FindObjectsByType<MuseumClueInteractable>(FindObjectsSortMode.None);
        foreach (MuseumClueInteractable clue in clues)
            if (PlayerPrefs.GetInt(ClueKey(clue.gameObject.name), 0) == 1) count++;
        return count;
    }

    private static string ClueKey(string clueName) { return "CQ_Clue_" + clueName; }

    private void OnClueFound(string clueName)
    {
        if (PlayerPrefs.GetInt(ClueKey(clueName), 0) == 1) return;
        PlayerPrefs.SetInt(ClueKey(clueName), 1);
        PlayerPrefs.Save();
        if (current == Screen.Explore) Show(Screen.Explore);
    }

    private void BuildCanvas()
    {
        GameObject root = new GameObject("ClueQuest Investigation Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster), typeof(ClueQuestScaledGraphicRaycaster));
        canvas = root.GetComponent<Canvas>();
        root.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = !pcMode;
        root.GetComponent<ClueQuestScaledGraphicRaycaster>().enabled = pcMode;


        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 36f;
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(900, 650);
        root.transform.localScale = Vector3.one * 0.0023f;

        GameObject panelObject = new GameObject("Investigation Panel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(root.transform, false);
        panel = panelObject.GetComponent<RectTransform>();
        panel.sizeDelta = new Vector2(900, 650);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.08f, 0.96f);

        title = MakeText("Chapter Title", new Vector2(0, 260), new Vector2(820, 70), 60, TextAnchor.MiddleCenter);
        body = MakeText("Chapter Briefing", new Vector2(0, 145), new Vector2(820, 170), 32, TextAnchor.UpperCenter);
    }

    private TMP_Text MakeText(string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(panel, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        TMP_Text text = go.GetComponent<TextMeshProUGUI>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = fontSize;
        text.alignment = alignment == TextAnchor.MiddleCenter ? TextAlignmentOptions.Center : TextAlignmentOptions.Top;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private void ClearControls()
    {
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            Transform child = panel.GetChild(i);
            if (child != title.transform && child != body.transform) Destroy(child.gameObject);
        }
    }

    private void AddButton(string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action, bool enabled = true)
    {
        GameObject go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(panel, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = enabled ? new Color(0.55f, 0.36f, 0.12f, 1f) : new Color(0.22f, 0.25f, 0.28f, 1f);
        Button button = go.GetComponent<Button>();
        button.interactable = enabled;
        button.onClick.AddListener(PlayButtonSound);
        button.onClick.AddListener(action);
        TMP_Text labelText = MakeChildText(go.transform, label);
        labelText.fontSize = 40;
    }

    private TMP_Text MakeChildText(Transform parent, string label)
    {
        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform r = textObject.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(10, 5);
        r.offsetMax = new Vector2(-10, -5);
        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = 40;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.text = label;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private void Show(Screen screen)
    {
        current = screen;
        ClearControls();
        cctvPreview = null;
        if (screen != Screen.Cctv) SetCctvCamera(0);
        body.rectTransform.anchoredPosition = new Vector2(0, 145);
        body.rectTransform.sizeDelta = new Vector2(780, 150);
        body.fontSize = 36;
        title.text = "";
        body.text = "";
        switch (screen)
        {
            case Screen.Menu:
                title.text = "CLUEQUEST VR";
                body.text = "THE MISSING DIAMOND\nA museum mystery awaits.";
                AddButton("START INVESTIGATION", new Vector2(0, 35), new Vector2(430, 65), StartInvestigation);
                AddButton("HOW TO PLAY", new Vector2(0, -40), new Vector2(300, 58), () => Show(Screen.HowTo));
                AddButton("SETTINGS", new Vector2(0, -110), new Vector2(300, 55), OpenSettings);
                AddButton("QUIT", new Vector2(0, -180), new Vector2(220, 52), Quit);
                AddButton(ControlModeLabel(), new Vector2(0, -250), new Vector2(500, 48), ToggleControlMode);

                break;
            case Screen.HowTo:
                title.text = "WELCOME, DETECTIVE!";
                body.rectTransform.anchoredPosition = new Vector2(0, 110);
                body.rectTransform.sizeDelta = new Vector2(820, 300);
                body.fontSize = 26;
                body.text = "Your mission: investigate the missing museum diamond.\n\nDESKTOP  WASD move  •  Hold right mouse and move to look  •  E inspect  •  Left click select  •  Esc pause\nVR  Left stick move  •  Right stick turn  •  Trigger select/interact  •  Ray pointer select UI  •  Grip pick up supported objects\n\nExplore and collect all 4 clues, solve the archive code, review CCTV, identify the thief, and recover the diamond.";
                AddButton("CONTINUE TO CASE BRIEFING", new Vector2(0, -220), new Vector2(500, 64), () => Show(Screen.Story));
                AddButton("BACK TO MENU", new Vector2(0, -290), new Vector2(260, 48), () => Show(Screen.Menu));
                break;
            case Screen.Story:
                title.text = "CHAPTER 1  •  THE EMPTY CASE";
                body.text = "A precious diamond has mysteriously disappeared from the museum. The security team discovered suspicious activity. Your mission is to investigate the museum, collect evidence and identify the person responsible.";
                AddButton("ENTER THE MUSEUM", new Vector2(0, -35), new Vector2(390, 70), () => SceneManager.LoadScene("Museum Scene"));
                AddButton("MAIN MENU", new Vector2(0, -130), new Vector2(250, 55), () => SceneManager.LoadScene("Main Menu"));
                break;
            case Screen.Explore:
                title.text = "CHAPTER 1  •  THE MUSEUM MYSTERY";
                body.text = "Select exhibit clues with your controller. Evidence collected: " + CluesFound() + " / 4 required.\n" + CollectedClueList() + "\nInspect gallery labels and displays.";
                AddButton("OPEN SECURITY TERMINAL", new Vector2(0, -20), new Vector2(420, 70), () => { enteredCode = ""; SceneManager.LoadScene("Computer Puzzle"); }, CluesFound() >= 4);
                AddButton("MAIN MENU", new Vector2(0, -120), new Vector2(250, 55), () => Show(Screen.Menu));
                AddButton("PAUSE INVESTIGATION", new Vector2(0, -200), new Vector2(350, 55), () => { previousScreen = current; Show(Screen.Pause); });

                break;
            case Screen.Password:
                title.text = "CHAPTER 2  •  SECURITY COMPUTER";
                body.text = "Enter the four-digit archive access code.\n" + (enteredCode.Length == 0 ? "Code:  — — — —" : "Code:  " + enteredCode);
                for (int i = 1; i <= 9; i++)
                {
                    int digit = i;
                    AddButton(i.ToString(), new Vector2(-250 + ((i - 1) % 3) * 250, 0 - ((i - 1) / 3) * 75), new Vector2(115, 58), () => EnterDigit(digit));
                }
                AddButton("0", new Vector2(0, -225), new Vector2(115, 58), () => EnterDigit(0));
                AddButton("CLEAR", new Vector2(-200, -225), new Vector2(150, 58), () => { enteredCode = ""; Show(Screen.Password); });
                AddButton("SUBMIT", new Vector2(210, -225), new Vector2(180, 58), SubmitCode);
                AddButton("HINT", new Vector2(330, 180), new Vector2(125, 55), () => { body.text = "Hint: the museum's founding year is printed on the archive plaque."; });
                break;
            case Screen.Cctv:
                body.rectTransform.anchoredPosition = new Vector2(0, 145);
                body.rectTransform.sizeDelta = new Vector2(820, 105);
                body.fontSize = 22;
                title.text = "CHAPTER 3  •  CCTV EVIDENCE";
                CreateCctvPreview();
                body.text = selectedCctvFeed == 0 ? "Review all four feeds. Select Camera 02 to identify the access-card entry." :
                    selectedCctvFeed == 1 ? "CAMERA 01  •  MAIN ENTRANCE  •  20:58\nVisitors leave and the museum closes. No one enters the gallery." :
                    selectedCctvFeed == 2 ? "CAMERA 02  •  EAST GALLERY  •  21:14\nA maintenance card opens the diamond wing. The figure carries an electronics case; the badge reads D. CARTER." :
                    selectedCctvFeed == 3 ? "CAMERA 03  •  CONSERVATION LAB  •  21:19\nThe lab is empty. A technician bypass lead is missing from the locked console drawer." :
                    "CAMERA 04  •  SERVICE CORRIDOR  •  21:32\nDaniel Carter exits carrying the same electronics case. The service-door log matches his technician badge.";
                AddButton("CAMERA 01  •  ENTRANCE", new Vector2(-210, -140), new Vector2(370, 48), () => SelectCctvFeed(1));
                AddButton("CAMERA 02  •  EAST GALLERY", new Vector2(210, -140), new Vector2(370, 48), () => SelectCctvFeed(2));
                AddButton("CAMERA 03  •  CONSERVATION", new Vector2(-210, -200), new Vector2(370, 48), () => SelectCctvFeed(3));
                AddButton("CAMERA 04  •  SERVICE", new Vector2(210, -200), new Vector2(370, 48), () => SelectCctvFeed(4));
                AddButton("SUBMIT CCTV CASE FILE (" + ViewedCctvCount() + "/4 FEEDS)", new Vector2(0, -270), new Vector2(470, 50), () => { cctvCollected = true; PlayerPrefs.SetInt(CctvKey, 1); PlayerPrefs.Save(); SceneManager.LoadScene("Suspect Selection"); }, AllCctvFeedsViewed());
                break;
            case Screen.Suspects:
                title.text = "CHAPTER 4  •  IDENTIFY THE SUSPECT";
                body.rectTransform.anchoredPosition = new Vector2(0, 180); body.rectTransform.sizeDelta = new Vector2(850, 180); body.fontSize = 20; body.text = "ALEX MORGAN — Security guard; patrol access, no after-hours entry. SOPHIA WILLIAMS — Curator; collection access, archive log excludes her. DANIEL CARTER — Technician; alarm/service access, badge and electronics case appear on cameras 02 and 04.";
                AddButton("ALEX MORGAN  •  MUSEUM SECURITY GUARD", new Vector2(0, 10), new Vector2(620, 62), () => ChooseSuspect("Alex Morgan"));
                AddButton("SOPHIA WILLIAMS  •  MUSEUM CURATOR", new Vector2(0, -70), new Vector2(620, 62), () => ChooseSuspect("Sophia Williams"));
                AddButton("DANIEL CARTER  •  MUSEUM TECHNICIAN", new Vector2(0, -150), new Vector2(620, 62), () => ChooseSuspect("Daniel Carter"));
                body.text += cctvCollected ? "\nCCTV evidence added to your case file." : "";
                break;
            case Screen.Reveal:
                body.rectTransform.anchoredPosition = new Vector2(0, 75);
                body.rectTransform.sizeDelta = new Vector2(840, 270);
                body.fontSize = 24;
                title.text = "CASE CLOSED – THE MISSING DIAMOND HAS BEEN FOUND!";
                body.text = "Daniel Carter, the museum technician, stole the diamond. He used the founding-year archive code, a maintenance bypass lead and his service badge to disable the display alarm. Cameras 02 and 04 place him at the case and leaving with the electronics case.\nInvestigation complete.\n\nCASE STATISTICS\nClues collected: " + CluesFound() + "/4\nCCTV feeds reviewed: " + ViewedCctvCount() + "/4\nCorrect suspect: " + PlayerPrefs.GetString("CQ_SelectedSuspect", "Daniel Carter") + ".";
                if (recoveredDiamond != null) recoveredDiamond.SetActive(true);
                PlayerPrefs.SetInt("CQ_DiamondRecovered", 1);
                PlayerPrefs.Save();
                AddButton("RESTART INVESTIGATION", new Vector2(0, -100), new Vector2(430, 62), Restart);
                AddButton("MAIN MENU", new Vector2(0, -175), new Vector2(280, 54), () => SceneManager.LoadScene("Main Menu"));
                AddButton("EXIT", new Vector2(0, -238), new Vector2(220, 48), Quit);
                break;
                        case Screen.Pause:
                title.text = "INVESTIGATION PAUSED";
                body.text = "Your collected evidence is saved. Resume when ready.";
                AddButton("RESUME", new Vector2(0, 20), new Vector2(300, 65), () => Show(previousScreen));
                AddButton("SETTINGS", new Vector2(0, -65), new Vector2(300, 58), OpenSettings);
                AddButton("RESTART CASE", new Vector2(0, -140), new Vector2(300, 58), Restart);
                AddButton("MAIN MENU", new Vector2(0, -215), new Vector2(300, 58), () => SceneManager.LoadScene("Main Menu"));
                break;
case Screen.Settings:
                title.text = "SETTINGS";
                body.text = "Adjust master volume.";
                Slider slider = CreateSlider(new Vector2(0, 20));
                slider.value = AudioListener.volume;
                slider.onValueChanged.AddListener(value => AudioListener.volume = value);
                AddButton("BACK", new Vector2(0, -110), new Vector2(220, 60), () => Show(previousScreen));
                break;
        }
    }

    private Slider CreateSlider(Vector2 pos)
    {
        GameObject go = new GameObject("Master Volume", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(panel, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(420, 40);
        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0;
        slider.maxValue = 1;
        GameObject track = new GameObject("Track", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(go.transform, false);
        RectTransform tr = track.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0, 0.35f);
        tr.anchorMax = new Vector2(1, 0.65f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform fr = fill.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        slider.fillRect = fr;
        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(go.transform, false);
        RectTransform hr = handle.GetComponent<RectTransform>();
        hr.sizeDelta = new Vector2(34, 54);
        slider.handleRect = hr;
        slider.targetGraphic = handle.GetComponent<Image>();
        return slider;
    }

    private void EnterDigit(int digit)
    {
        if (enteredCode.Length < 4) enteredCode += digit.ToString();
        Show(Screen.Password);
    }

private void SubmitCode()
    {
        if (enteredCode == Password)
        {
            PlayerPrefs.SetInt(PasswordKey, 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene("CCTV Investigation");
        }
        else
        {
            body.text = "Access denied. Recheck the founding-year clue.";
            enteredCode = "";
        }
    }

private void SelectCctvFeed(int feedIndex)
    {
        selectedCctvFeed = Mathf.Clamp(feedIndex, 1, 4);
        cctvViewed[selectedCctvFeed] = true;
        PlayerPrefs.SetInt("CQ_CCTVFeed_" + selectedCctvFeed, 1);
        PlayerPrefs.Save();
        Show(Screen.Cctv);
    }

private void SetupCctvCameras()
    {
        for (int i = 1; i <= 4; i++)
        {
            Camera found = null;
            foreach (Camera candidate in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (candidate.name.StartsWith("CCTV Camera 0" + i)) { found = candidate; break; }
            cctvCameras[i] = found;
            if (found != null) found.enabled = false;
        }
    }

    private void SetCctvCamera(int feed)
    {
        for (int i = 1; i <= 4; i++)
        {
            if (cctvCameras[i] == null) continue;
            cctvCameras[i].enabled = i == feed;
            if (i == feed && cctvPreview != null)
                cctvPreview.texture = cctvCameras[i].targetTexture;
        }
    }

    private void CreateCctvPreview()
    {
        GameObject imageObject = new GameObject("Live CCTV Render Feed", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        imageObject.transform.SetParent(panel, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0, -10);
        rect.sizeDelta = new Vector2(360, 202);
        cctvPreview = imageObject.GetComponent<RawImage>();
        cctvPreview.color = Color.white;
        cctvPreview.raycastTarget = false;
        int feed = selectedCctvFeed == 0 ? 1 : selectedCctvFeed;
        SetCctvCamera(feed);
    }


private void ChooseSuspect(string name)
    {
        if (name != Culprit)
        {
            body.text = name + " is not the thief. Compare the badge evidence, service-door log and CCTV timeline before accusing someone.";
            return;
        }
        if (PlayerPrefs.GetInt(PasswordKey, 0) != 1 || !cctvCollected || !AllCctvFeedsViewed())
        {
            body.text = "Complete the archive computer and review all four CCTV feeds before making your final accusation.";
            return;
        }
        PlayerPrefs.SetString("CQ_SelectedSuspect", name);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Final Reveal");
    }

private void Restart()
    {
        PlayerPrefs.DeleteKey(PasswordKey);
        PlayerPrefs.DeleteKey(CctvKey);
        PlayerPrefs.DeleteKey("CQ_DiamondRecovered");
        PlayerPrefs.DeleteKey("CQ_SelectedSuspect");
        PlayerPrefs.DeleteKey("CQ_InvestigationStarted");
        for (int i = 1; i <= 4; i++) PlayerPrefs.DeleteKey("CQ_CCTVFeed_" + i);
        MuseumClueInteractable[] clues = FindObjectsByType<MuseumClueInteractable>(FindObjectsSortMode.None);
        foreach (MuseumClueInteractable clue in clues) PlayerPrefs.DeleteKey(ClueKey(clue.gameObject.name));
        PlayerPrefs.Save();
        SceneManager.LoadScene("Main Menu");
    }

public void StartInvestigation()
    {
        PlayerPrefs.SetInt("CQ_InvestigationStarted", 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Mission Briefing");
    }

    private string ControlModeLabel()
    {
        return pcMode ? "CONTROLS: PC (WASD + MOUSE) • CLICK TO SWITCH" : "CONTROLS: VR (HEADSET + CONTROLLERS) • CLICK TO SWITCH";
    }

    private void ToggleControlMode()
    {
        ApplyControlMode(!pcMode);
        Show(Screen.Menu);
    }

private void InitializeControlMode()
    {
        int defaultMode = XRSettings.isDeviceActive ? 1 : 0;
#if UNITY_EDITOR
        defaultMode = 0;
#endif
        int savedMode = PlayerPrefs.GetInt("CQ_ControlMode", defaultMode);
#if UNITY_EDITOR
        savedMode = 0;
#endif
        ApplyControlMode(savedMode == 0);
    }

private void ApplyControlMode(bool usePc)
    {
        pcMode = usePc;
        PlayerPrefs.SetInt("CQ_ControlMode", pcMode ? 0 : 1);
        PlayerPrefs.Save();
        if (xrRigRoot == null)
        {
            CharacterController[] controllers = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
            foreach (CharacterController candidate in controllers)
                if (candidate.gameObject.name.Contains("XR Origin")) { xrCharacter = candidate; xrRigRoot = candidate.transform; break; }
        }
        if (xrRigRoot != null)
        {
            if (xrBehaviourStates.Count == 0)
                foreach (Behaviour behaviour in xrRigRoot.GetComponentsInChildren<Behaviour>(true))
                    xrBehaviourStates[behaviour] = behaviour.enabled;
            foreach (KeyValuePair<Behaviour, bool> pair in xrBehaviourStates)
            {
                if (pair.Key == null) continue;
                string typeName = pair.Key.GetType().Name;
                bool xrInputDriver = typeName.Contains("TrackedPoseDriver") || typeName.Contains("InputActionManager") || typeName.Contains("XRInputModalityManager") || typeName.Contains("XRGazeAssistance") || typeName.Contains("MoveProvider") || typeName.Contains("TurnProvider") || typeName.Contains("TeleportationProvider") || typeName.Contains("XRRayInteractor") || typeName.Contains("XRDirectInteractor") || typeName.Contains("XRInteractorLineVisual") || typeName.Contains("ActionBasedController");
                if (xrInputDriver) pair.Key.enabled = pcMode ? false : pair.Value;
            }
            if (viewCamera != null)
            {
                cameraPitch = viewCamera.transform.localEulerAngles.x;
                if (cameraPitch > 180f) cameraPitch -= 360f;
            }
        }
        if (canvas != null)
        {
            TrackedDeviceGraphicRaycaster trackedRaycaster = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (trackedRaycaster != null) trackedRaycaster.enabled = !pcMode;
            ClueQuestScaledGraphicRaycaster mouseRaycaster = canvas.GetComponent<ClueQuestScaledGraphicRaycaster>();
            if (mouseRaycaster != null) mouseRaycaster.enabled = pcMode;
        }
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
            foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
            {
                string moduleName = module.GetType().Name;
                if (moduleName == "XRUIInputModule") module.enabled = !pcMode;
                else if (moduleName == "InputSystemUIInputModule") module.enabled = false;
            }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void UpdatePcControls()
    {
        if (Keyboard.current == null || Mouse.current == null || xrRigRoot == null || viewCamera == null) return;
        if (Keyboard.current.eKey.wasPressedThisFrame) TryInspectWorldObject(new Vector2(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.5f));
        if (Keyboard.current.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Mouse.current.rightButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (Mouse.current.rightButton.wasReleasedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Mouse.current.rightButton.isPressed)
        {
            Vector2 look = Mouse.current.delta.ReadValue() * 0.12f;
            xrRigRoot.Rotate(0f, look.x, 0f);
            cameraPitch = Mathf.Clamp(cameraPitch - look.y, -80f, 80f);
            viewCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
        Vector3 direction = Vector3.zero;
        if (Keyboard.current.wKey.isPressed) direction += viewCamera.transform.forward;
        if (Keyboard.current.sKey.isPressed) direction -= viewCamera.transform.forward;
        if (Keyboard.current.dKey.isPressed) direction += viewCamera.transform.right;
        if (Keyboard.current.aKey.isPressed) direction -= viewCamera.transform.right;
        direction.y = 0f;
        if (direction.sqrMagnitude > 1f) direction.Normalize();
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        Vector3 motion = direction * 3f + Vector3.up * verticalSpeed;
        if (xrCharacter != null) { if (xrCharacter.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f; xrCharacter.Move(motion * Time.deltaTime); }
        else xrRigRoot.position += motion * Time.deltaTime;
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }


private void HandlePcPointer()
    {
        Mouse mouse = Mouse.current;
        EventSystem eventSystem = EventSystem.current;
        if (mouse == null || eventSystem == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 position = mouse.position.ReadValue();
            pcPointerData = new PointerEventData(eventSystem) { position = position, pressPosition = position, button = PointerEventData.InputButton.Left };
            List<RaycastResult> hits = new List<RaycastResult>();
            eventSystem.RaycastAll(pcPointerData, hits);
            GameObject hitObject = hits.Count > 0 ? hits[0].gameObject : null;
            GameObject clickHandler = hitObject != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hitObject) : null;
            GameObject dragHandler = hitObject != null ? ExecuteEvents.GetEventHandler<IDragHandler>(hitObject) : null;
            if (clickHandler == null && dragHandler == null)
            {
                TryInspectWorldObject(position);
                pcPointerData = null;
                return;
            }
            if (hits.Count > 0)
            {
                pcPointerData.pointerPressRaycast = hits[0];
                pcPointerData.pointerCurrentRaycast = hits[0];
                pcPointerData.rawPointerPress = hitObject;
                pcPointerClick = clickHandler;
                pcPointerData.pointerClick = pcPointerClick;
                pcPointerData.pointerDrag = dragHandler;
                pcPointerPress = ExecuteEvents.ExecuteHierarchy(hitObject, pcPointerData, ExecuteEvents.pointerDownHandler);
                if (pcPointerPress == null) pcPointerPress = pcPointerClick;
                pcPointerData.pointerPress = pcPointerPress;
                if (pcPointerData.pointerDrag != null)
                    ExecuteEvents.Execute(pcPointerData.pointerDrag, pcPointerData, ExecuteEvents.initializePotentialDrag);
            }
        }

        if (mouse.leftButton.isPressed && pcPointerData != null && pcPointerData.pointerDrag != null)
        {
            pcPointerData.position = mouse.position.ReadValue();
            ExecuteEvents.Execute(pcPointerData.pointerDrag, pcPointerData, ExecuteEvents.dragHandler);
        }

        if (mouse.leftButton.wasReleasedThisFrame && pcPointerData != null)
        {
            pcPointerData.position = mouse.position.ReadValue();
            List<RaycastResult> hits = new List<RaycastResult>();
            eventSystem.RaycastAll(pcPointerData, hits);
            GameObject releaseClick = hits.Count > 0 ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) : null;
            if (pcPointerPress != null) ExecuteEvents.Execute(pcPointerPress, pcPointerData, ExecuteEvents.pointerUpHandler);
            if (pcPointerClick != null && pcPointerClick == releaseClick)
                ExecuteEvents.Execute(pcPointerClick, pcPointerData, ExecuteEvents.pointerClickHandler);
            pcPointerData = null;
            pcPointerPress = null;
            pcPointerClick = null;
        }
    }


private void TryInspectWorldObject(Vector2 screenPosition)
    {
        if (viewCamera == null || UnityEngine.Screen.width <= 0 || UnityEngine.Screen.height <= 0) return;
        Rect pixelRect = viewCamera.pixelRect;
        Vector2 cameraPosition = new Vector2(pixelRect.x + screenPosition.x * pixelRect.width / UnityEngine.Screen.width, pixelRect.y + screenPosition.y * pixelRect.height / UnityEngine.Screen.height);
        Ray ray = viewCamera.ScreenPointToRay(cameraPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 8f)) return;
        MuseumClueInteractable clue = hit.collider.GetComponentInParent<MuseumClueInteractable>();
        if (clue == null) return;
        if (clue.revealText != null) clue.revealText.gameObject.SetActive(!clue.revealText.gameObject.activeSelf);
        OnClueFound(clue.gameObject.name);
    }


private void SetupAudio()
    {
        uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.spatialBlend = 0f;
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.loop = true;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.volume = 0.2f;
        if (ambienceClip != null) { ambienceSource.clip = ambienceClip; ambienceSource.Play(); }
        AudioListener.volume = PlayerPrefs.GetFloat("CQ_MasterVolume", AudioListener.volume);
    }

    private void PlayButtonSound()
    {
        if (uiAudioSource != null && buttonClickClip != null) uiAudioSource.PlayOneShot(buttonClickClip, 0.8f);
    }

    private void OpenSettings()
    {
        previousScreen = current;
        Show(Screen.Settings);
    }

    private string CollectedClueList()
    {
        List<string> names = new List<string>();
        MuseumClueInteractable[] clues = FindObjectsByType<MuseumClueInteractable>(FindObjectsSortMode.None);
        foreach (MuseumClueInteractable clue in clues)
            if (PlayerPrefs.GetInt(ClueKey(clue.gameObject.name), 0) == 1)
                names.Add("• " + clue.gameObject.name.Replace(" Gallery Information Board", ""));
        return names.Count == 0 ? "No clues collected yet." : "Collected:\\n" + string.Join("\\n", names.ToArray());
    }


private bool AllCctvFeedsViewed()
    {
        for (int i = 1; i <= 4; i++)
            if (!cctvViewed[i]) return false;
        return true;
    }

    private int ViewedCctvCount()
    {
        int count = 0;
        for (int i = 1; i <= 4; i++)
            if (cctvViewed[i]) count++;
        return count;
    }
}