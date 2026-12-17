using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public struct DialogButton
{
    public string label; public Action action; public bool closes;
    public DialogButton(string l, Action a, bool c = false) { label = l; action = a; closes = c; }
}

/// <summary>
/// Builds and runs all in-game UI from code: HUD, prompts, toasts, inspect panel, evidence inventory, pause menu, dialogs.
/// PC = screen-space overlay. VR = head-following world-space canvas pointed at with the controller rays.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Current { get; private set; }

    class ModalEntry { public RectTransform panel; public bool closable; public Action onClose, enterAction; public int frame; }

    public int lastCloseFrame = -10;
    public Canvas canvas;
    public RectTransform root;
    bool vrCanvas, gameplayScene, snapped;
    Transform head;
    readonly List<ModalEntry> stack = new List<ModalEntry>();
    readonly List<Selectable> sels = new List<Selectable>();

    Text counterText, objectiveText, promptText, toastText, chapterText, voiceInstructionText;
    Button voiceMuteButton;
    CanvasGroup toastGroup;
    float toastAge, toastLife;
    RectTransform pausePanel, inspectPanel, inventoryPanel, settingsPanel;
    Text inspTitle, inspBody, inspCollectLabel;
    Button inspCollect, inspClose;
    Action inspOnCollect, inspOnClose;
    Text invTitle;
    readonly Text[] invRows = new Text[EvidenceManager.Total];

    GameManager G { get { return GameManager.Instance; } }

    void Awake() { Current = this; }
    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (G != null && G.Evidence != null) G.Evidence.OnChanged -= RefreshCounter;
        VoiceGuidanceManager.InstructionChanged -= OnVoiceInstructionChanged;
    }

    public static UIManager Create(Camera cam, bool vr, bool gameplay)
    {
        var go = new GameObject("UI");
        var ui = go.AddComponent<UIManager>();
        ui.Build(cam, vr, gameplay);
        return ui;
    }

    void Build(Camera cam, bool vr, bool gameplay)
    {
        head = cam.transform; vrCanvas = vr; gameplayScene = gameplay;
        canvas = gameObject.AddComponent<Canvas>();
        if (vr)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            var crt = (RectTransform)transform;
            crt.sizeDelta = new Vector2(1280, 720);
            crt.localScale = Vector3.one * 0.0015f;
            crt.position = head.position + head.forward * 1.8f;
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;
        }
        gameObject.AddComponent<GraphicRaycaster>();
        root = UIKit.NewRect("Root", transform);
        UIKit.Stretch(root, 0, 0, 0, 0);
        var es = FindAnyObjectByType<EventSystem>();
        if (es == null) { es = new GameObject("EventSystem").AddComponent<EventSystem>(); }
        if (vr && XRIInteractionIntegration.IsReady)
        {
            XRIInteractionIntegration.ConfigureCanvas(canvas, es);
        }
        else
        {
            var xriModule = es.GetComponent<XRUIInputModule>();
            if (xriModule != null) { xriModule.enabled = false; Destroy(xriModule); }
            var oldModule = es.GetComponent<StandaloneInputModule>();
            if (oldModule != null) Destroy(oldModule);
            var inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null) inputModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
        if (gameplay) BuildHUD();
        if (G != null && G.Evidence != null) { G.Evidence.OnChanged += RefreshCounter; RefreshCounter(); }
    }

    void BuildHUD()
    {
        var box = UIKit.Panel(root, "CounterBox", new Vector2(-420, 305), new Vector2(420, 90), new Color(0.04f, 0.05f, 0.08f, 0.7f), false);
        counterText = UIKit.Label(box, "", 30, UIKit.Gold, TextAnchor.MiddleLeft, new Vector2(0, 20), new Vector2(390, 40), FontStyle.Bold);
        objectiveText = UIKit.Label(box, "", 20, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0, -20), new Vector2(390, 44));
        string chapter = SceneManager.GetActiveScene().name.Replace('_', ' ').ToUpperInvariant();
        chapterText = UIKit.Label(root, chapter, 25, UIKit.Cyan, TextAnchor.MiddleCenter, new Vector2(380, 305), new Vector2(520, 50), FontStyle.Bold);

        var toast = UIKit.Panel(root, "Toast", new Vector2(0, 230), new Vector2(860, 70), new Color(0.04f, 0.05f, 0.08f, 0.9f), false);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0f; toastGroup.blocksRaycasts = false;
        toastText = UIKit.Label(toast, "", 24, UIKit.Cream, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 66), FontStyle.Bold);

        promptText = UIKit.Label(root, "", 30, UIKit.Cream, TextAnchor.MiddleCenter, new Vector2(0, -240), new Vector2(960, 50), FontStyle.Bold);
        promptText.gameObject.AddComponent<Shadow>();
        voiceInstructionText = UIKit.Label(root, "Voice guidance ready. Replay or mute guidance here.", 18, UIKit.Cream,
            TextAnchor.MiddleCenter, new Vector2(0, -290), new Vector2(800, 44), FontStyle.Bold);
        UIKit.MakeButton(root, "REPLAY VOICE", new Vector2(-520, -290), new Vector2(170, 46), () =>
        {
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Replay();
        }, 17);
        voiceMuteButton = UIKit.MakeButton(root, "MUTE VOICE", new Vector2(520, -290), new Vector2(170, 46), () =>
        {
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.ToggleMute();
            RefreshVoiceMuteButton();
        }, 17);
        VoiceGuidanceManager.InstructionChanged += OnVoiceInstructionChanged;
        if (VoiceGuidanceManager.Instance != null) RefreshVoiceMuteButton();

        if (!vrCanvas)
        {
            var ch = UIKit.NewRect("Crosshair", root);
            ch.anchorMin = ch.anchorMax = new Vector2(0.5f, 0.5f); ch.sizeDelta = new Vector2(7, 7);
            var ci = ch.gameObject.AddComponent<Image>(); ci.color = new Color(1, 1, 1, 0.8f); ci.raycastTarget = false;
        }
        string hint = vrCanvas
            ? "Left stick: move   Right stick: turn   Trigger: select / interact   Y or X: evidence   Menu: pause"
            : "WASD: move   Mouse: look   E / Left click: interact   Tab: evidence   Esc: pause";
        var h = UIKit.Label(root, hint, 18, new Color(0.7f, 0.72f, 0.78f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0, -338), new Vector2(1200, 28));
    }

    // ---------------------------------------------------------------- HUD API
    public void SetObjective(string s) { if (objectiveText != null) objectiveText.text = s; }
    public void SetPrompt(string s) { if (promptText != null && promptText.text != s) promptText.text = s; }

    void OnVoiceInstructionChanged(string cue, string text)
    {
        if (voiceInstructionText != null) voiceInstructionText.text = string.IsNullOrEmpty(text) ? "Voice guidance ready." : text;
        RefreshVoiceMuteButton();
    }

    void RefreshVoiceMuteButton()
    {
        if (voiceMuteButton == null) return;
        bool muted = VoiceGuidanceManager.Instance != null && VoiceGuidanceManager.Instance.IsMuted;
        Text label = voiceMuteButton.GetComponentInChildren<Text>();
        if (label != null) label.text = muted ? "UNMUTE VOICE" : "MUTE VOICE";
    }

    void RefreshCounter()
    {
        if (counterText == null || G == null) return;
        counterText.text = "EVIDENCE  " + G.Evidence.Count + "/" + EvidenceManager.Total;
    }

    public void Toast(string msg, Color? col = null, float seconds = 3.5f)
    {
        if (toastText == null) return;
        toastText.text = msg; toastText.color = col ?? UIKit.Cream;
        toastAge = 0f; toastLife = seconds;
    }

    // ---------------------------------------------------------------- modal stack
    ModalEntry Top() { return stack.Count > 0 ? stack[stack.Count - 1] : null; }
    public bool AnyModal { get { return stack.Count > 0; } }

    public void OpenModal(RectTransform p, bool closable = true, Action onClose = null, Action enterAction = null)
    {
        p.gameObject.SetActive(true);
        p.SetAsLastSibling();
        stack.Add(new ModalEntry { panel = p, closable = closable, onClose = onClose, enterAction = enterAction, frame = Time.frameCount });
        G.PushModal();
        SetPrompt("");
    }

    public void CloseModal(RectTransform p)
    {
        int i = stack.FindIndex(m => m.panel == p);
        if (i < 0) return;
        var m = stack[i];
        stack.RemoveAt(i);
        if (m.panel != null) m.panel.gameObject.SetActive(false);
        G.PopModal();
        lastCloseFrame = Time.frameCount;
        if (m.onClose != null) m.onClose();
    }

    public void HandleBack()
    {
        var top = Top();
        if (top != null) { if (top.closable) CloseModal(top.panel); return; }
        if (gameplayScene) ShowPause();
    }

    void Update()
    {
        if (toastGroup != null)
        {
            toastAge += Time.unscaledDeltaTime;
            toastGroup.alpha = toastAge >= toastLife ? 0f : Mathf.Clamp01(Mathf.Min(toastAge / 0.15f, (toastLife - toastAge) / 0.4f));
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) HandleBack();
            if (gameplayScene && keyboard.tabKey.wasPressedThisFrame) ToggleInventory();
            var top = Top();
            if (top != null && top.frame != Time.frameCount)
            {
                if (top.enterAction != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) top.enterAction();
                else if (top.panel == inspectPanel && inspOnCollect != null && keyboard.eKey.wasPressedThisFrame) inspCollect.onClick.Invoke();
            }
        }

        var pc = PlayerController.Current;
        if (pc != null && pc.vr != null)
        {
            var vr = pc.vr;
            if (vr.left.menuDown || vr.right.menuDown) HandleBack();
            if (gameplayScene && (vr.left.primaryDown || vr.left.secondaryDown || vr.right.secondaryDown)) ToggleInventory();
        }
    }

    void LateUpdate()
    {
        if (!vrCanvas || head == null) return;
        Vector3 fwd = head.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
        fwd.Normalize();
        Vector3 target = head.position + fwd * 1.8f + Vector3.down * 0.05f;
        float k = snapped ? 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime) : 1f;
        snapped = true;
        transform.position = Vector3.Lerp(transform.position, target, k);
        Quaternion rot = Quaternion.LookRotation(transform.position - head.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
    }

    // ---------------------------------------------------------------- VR laser pointer vs. canvas
    public bool VRPointer(Ray ray, HandState h, out Vector3 hit)
    {
        hit = Vector3.zero;
        if (!vrCanvas || canvas == null) return false;
        Transform ct = canvas.transform;
        var plane = new Plane(-ct.forward, ct.position);
        float enter;
        if (!plane.Raycast(ray, out enter) || enter > 12f) { SetHover(h, null); return false; }
        hit = ray.GetPoint(enter);
        var cr = (RectTransform)ct;
        if (h.uiDrag == null && !cr.rect.Contains(ct.InverseTransformPoint(hit))) { SetHover(h, null); return false; }

        // XRI's tracked-device UI module owns hover and trigger events when available.
        if (XRIInteractionIntegration.IsXriUiActive) return true;

        if (h.uiDrag != null)
        {
            if (h.trigger) { DragSlider(h.uiDrag, hit); return true; }
            h.uiDrag = null;
        }

        Transform scope = stack.Count > 0 ? Top().panel : root;
        sels.Clear();
        scope.GetComponentsInChildren(false, sels);
        Selectable found = null;
        for (int i = sels.Count - 1; i >= 0; i--)
        {
            var s = sels[i];
            if (!s.interactable || !(s is Button || s is Slider)) continue;
            var r = s.transform as RectTransform;
            if (r != null && r.rect.Contains(r.InverseTransformPoint(hit))) { found = s; break; }
        }
        SetHover(h, found);
        if (found != null && h.triggerDown)
        {
            var b = found as Button;
            if (b != null) b.onClick.Invoke();
            else { var sl = found as Slider; if (sl != null) { h.uiDrag = sl; DragSlider(sl, hit); } }
        }
        if (gameplayScene && stack.Count == 0 && found == null) return false;
        return true;
    }

    void DragSlider(Slider sl, Vector3 hit)
    {
        var r = (RectTransform)sl.transform;
        Vector3 lp = r.InverseTransformPoint(hit);
        sl.normalizedValue = Mathf.InverseLerp(r.rect.xMin, r.rect.xMax, lp.x);
    }

    void SetHover(HandState h, Selectable s)
    {
        if (h.uiHover == s) return;
        var ped = new PointerEventData(EventSystem.current);
        if (h.uiHover != null) ExecuteEvents.Execute(h.uiHover.gameObject, ped, ExecuteEvents.pointerExitHandler);
        h.uiHover = s;
        if (s != null) ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.pointerEnterHandler);
    }

    // ---------------------------------------------------------------- panels
    public RectTransform GetSettings()
    {
        if (settingsPanel == null) { settingsPanel = SettingsUI.Build(this); settingsPanel.gameObject.SetActive(false); }
        return settingsPanel;
    }

    public void OpenSettings() { OpenModal(GetSettings(), true, () => G.Saves.Save()); }

    public void ShowPause()
    {
        if (pausePanel == null)
        {
            pausePanel = UIKit.Panel(root, "PausePanel", Vector2.zero, new Vector2(560, 580), UIKit.PanelDark);
            UIKit.Label(pausePanel, "PAUSED", 52, UIKit.Gold, TextAnchor.MiddleCenter, new Vector2(0, 230), new Vector2(500, 80), FontStyle.Bold);
            var size = new Vector2(380, 62);
            UIKit.MakeButton(pausePanel, "RESUME", new Vector2(0, 135), size, () => CloseModal(pausePanel));
            UIKit.MakeButton(pausePanel, "EVIDENCE", new Vector2(0, 58), size, () => { CloseModal(pausePanel); ShowInventory(); });
            UIKit.MakeButton(pausePanel, "SETTINGS", new Vector2(0, -19), size, OpenSettings);
            UIKit.MakeButton(pausePanel, "MAIN MENU", new Vector2(0, -96), size, () => { G.Saves.Save(); G.Chapters.ReturnToMenu(); });
            UIKit.MakeButton(pausePanel, "QUIT GAME", new Vector2(0, -173), size, QuitGame);
        }
        G.SetPaused(true);
        OpenModal(pausePanel, true, () => G.SetPaused(false));
    }

    public static void QuitGame()
    {
        if (GameManager.Instance != null) GameManager.Instance.Saves.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowInspect(string title, string body, string collectLabel, Action onCollect, Action onClose)
    {
        if (inspectPanel == null)
        {
            inspectPanel = UIKit.Panel(root, "InspectPanel", new Vector2(270, 0), new Vector2(620, 540), UIKit.PanelDark);
            inspTitle = UIKit.Label(inspectPanel, "", 34, UIKit.Gold, TextAnchor.MiddleCenter, new Vector2(0, 215), new Vector2(570, 70), FontStyle.Bold);
            inspBody = UIKit.Label(inspectPanel, "", 24, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0, 10), new Vector2(560, 360));
            inspCollect = UIKit.MakeButton(inspectPanel, "COLLECT", new Vector2(-150, -220), new Vector2(260, 60), () =>
            {
                var a = inspOnCollect; CloseModal(inspectPanel); if (a != null) a();
            }, 24, new Color(0.45f, 0.33f, 0.08f, 0.97f));
            inspCollectLabel = inspCollect.GetComponentInChildren<Text>();
            inspClose = UIKit.MakeButton(inspectPanel, "CLOSE", new Vector2(150, -220), new Vector2(220, 60), () => CloseModal(inspectPanel), 24);
        }
        inspTitle.text = title; inspBody.text = body;
        inspOnCollect = onCollect; inspOnClose = onClose;
        bool canCollect = onCollect != null && !string.IsNullOrEmpty(collectLabel);
        inspCollect.gameObject.SetActive(canCollect);
        if (canCollect) inspCollectLabel.text = collectLabel + "  [E]";
        ((RectTransform)inspClose.transform).anchoredPosition = new Vector2(canCollect ? 150 : 0, -220);
        OpenModal(inspectPanel, true, () => { var a = inspOnClose; inspOnClose = null; inspOnCollect = null; if (a != null) a(); });
    }

    public void ToggleInventory()
    {
        var top = Top();
        if (top != null && top.panel == inventoryPanel) CloseModal(inventoryPanel);
        else if (top == null) ShowInventory();
    }

    public void ShowInventory()
    {
        if (inventoryPanel == null)
        {
            inventoryPanel = UIKit.Panel(root, "InventoryPanel", Vector2.zero, new Vector2(920, 600), UIKit.PanelDark);
            invTitle = UIKit.Label(inventoryPanel, "", 40, UIKit.Gold, TextAnchor.MiddleCenter, new Vector2(0, 255), new Vector2(800, 60), FontStyle.Bold);
            for (int i = 0; i < invRows.Length; i++)
            {
                var row = UIKit.Panel(inventoryPanel, "Row" + i, new Vector2(0, 135 - i * 135), new Vector2(840, 120), new Color(0.12f, 0.14f, 0.2f, 0.9f), false, false);
                invRows[i] = UIKit.Label(row, "", 22, UIKit.Cream, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(800, 112));
            }
            UIKit.MakeButton(inventoryPanel, "CLOSE  [TAB]", new Vector2(0, -262), new Vector2(300, 52), () => CloseModal(inventoryPanel), 24);
        }
        invTitle.text = "EVIDENCE INVENTORY   " + G.Evidence.Count + "/" + EvidenceManager.Total;
        for (int i = 0; i < EvidenceManager.All.Length; i++)
        {
            var c = EvidenceManager.All[i];
            invRows[i].text = G.Evidence.Has(c.id)
                ? "<b><color=#f5c75c>" + c.title + "</color></b>\n" + c.description
                : "<color=#6b7280>??? Undiscovered clue - keep investigating</color>";
        }
        OpenModal(inventoryPanel, true);
    }

    /// <summary>Generic message box (chapter intro, chapter complete, warnings).</summary>
    public RectTransform ShowDialog(string title, string body, Color titleColor, bool closable, params DialogButton[] buttons)
    {
        var p = UIKit.Panel(root, "Dialog", Vector2.zero, new Vector2(980, 600), UIKit.PanelDark);
        UIKit.Label(p, title, 44, titleColor, TextAnchor.MiddleCenter, new Vector2(0, 240), new Vector2(920, 80), FontStyle.Bold);
        UIKit.Label(p, body, 25, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0, 30), new Vector2(880, 380));
        float w = 340f, gap = 24f;
        float total = buttons.Length * w + (buttons.Length - 1) * gap;
        Action enter = null;
        for (int i = 0; i < buttons.Length; i++)
        {
            var bd = buttons[i];
            float x = -total / 2f + w / 2f + i * (w + gap);
            UIKit.MakeButton(p, bd.label, new Vector2(x, -245), new Vector2(w, 64), () =>
            {
                if (bd.closes) CloseModal(p);
                if (bd.action != null) bd.action();
            }, 24, i == 0 ? new Color(0.45f, 0.33f, 0.08f, 0.97f) : (Color?)null);
            if (i == 0) { var cap = bd; enter = () => { if (cap.closes) CloseModal(p); if (cap.action != null) cap.action(); }; }
        }
        OpenModal(p, closable, () => Destroy(p.gameObject), enter);
        return p;
    }
}
