using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Chapter 2 security computer: login screen with on-screen + physical keyboard, password validation (DIAMOND123),
/// then the unlockable security report.
/// </summary>
public class ComputerPuzzle : Interactable
{
    public System.Action onCompleted;
    const int MaxLen = 16;

    RectTransform panel, loginGroup, reportGroup;
    Text passText, statusText, notesText;
    string typed = "";
    int attempts;
    bool solved, locked;

    GameManager G { get { return GameManager.Instance; } }

    public override string Prompt { get { return G.Saves.Data.puzzleSolved ? "Read security report" : "Use security computer"; } }

    public override void Interact(PlayerInteraction who)
    {
        if (!G.Evidence.HasAll)
        {
            UIManager.Current.Toast("The terminal needs the evidence from Chapter 1.", UIKit.Bad);
            G.Audio.Play("Error");
            return;
        }
        G.Audio.Play("Interact");
        if (VoiceGuidanceManager.Instance != null)
        {
            VoiceGuidanceManager.Instance.Enqueue("C2_PuzzleInstruction");
            VoiceGuidanceManager.Instance.Enqueue("C2_UseKeyboard");
        }
        Build();
        solved = G.Saves.Data.puzzleSolved;
        loginGroup.gameObject.SetActive(!solved);
        reportGroup.gameObject.SetActive(solved);
        if (!solved) { typed = ""; RefreshPass(); SetStatus("ENTER PASSWORD", UIKit.Cyan); RefreshNotes(); }
        UIManager.Current.OpenModal(panel, true);
    }

    void Build()
    {
        if (panel != null) return;
        var ui = UIManager.Current;
        panel = UIKit.Panel(ui.root, "TerminalPanel", Vector2.zero, new Vector2(1140, 680), new Color(0.02f, 0.05f, 0.07f, 0.97f));
        UIKit.Label(panel, "NATIONAL MUSEUM  -  SECURITY TERMINAL v4.2", 30, UIKit.Cyan, TextAnchor.MiddleCenter, new Vector2(0, 310), new Vector2(1000, 44), FontStyle.Bold);
        loginGroup = UIKit.NewRect("Login", panel);
        loginGroup.anchorMin = Vector2.zero; loginGroup.anchorMax = Vector2.one; loginGroup.offsetMin = loginGroup.offsetMax = Vector2.zero;
        UIKit.Label(loginGroup, "<b><color=#f5c75c>CASE NOTES</color></b>", 24, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(-370, 245), new Vector2(380, 36));
        notesText = UIKit.Label(loginGroup, "", 19, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(-370, 90), new Vector2(390, 260));
        UIKit.Label(loginGroup,
            "<b><color=#f5c75c>INSTRUCTIONS</color></b>\nThe administrator password is hidden in your evidence. Rebuild it:\n<b>EXHIBIT WORD  +  SHIFT CODE</b>\nUse the clues from Chapter 1. Type with your keyboard or tap the keys.",
            19, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(-370, -160), new Vector2(390, 160));
        UIKit.Label(loginGroup, "<b><color=#7fdcff>ADMIN LOGIN</color></b>    ACCESS CARD: SG-0417 VERIFIED", 21, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(270, 245), new Vector2(560, 36));
        var field = UIKit.Panel(loginGroup, "Field", new Vector2(270, 185), new Vector2(480, 58), new Color(0.0f, 0.0f, 0.0f, 0.85f), false);
        passText = UIKit.Label(field, "", 34, UIKit.Good, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(460, 54), FontStyle.Bold);
        statusText = UIKit.Label(loginGroup, "", 22, UIKit.Cyan, TextAnchor.MiddleCenter, new Vector2(270, 130), new Vector2(560, 60), FontStyle.Bold);

        string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        for (int r = 0; r < rows.Length; r++)
        {
            string row = rows[r];
            float x0 = 270f - (row.Length - 1) * 23f;
            for (int i = 0; i < row.Length; i++)
            {
                char ch = row[i];
                UIKit.MakeButton(loginGroup, ch.ToString(), new Vector2(x0 + i * 46f, 62f - r * 50f), new Vector2(42, 42), () => Type(ch), 22);
            }
        }
        UIKit.MakeButton(loginGroup, "<-", new Vector2(480f, 62f - 3 * 50f), new Vector2(86, 42), Backspace, 22);
        UIKit.MakeButton(loginGroup, "CLEAR", new Vector2(130, -150), new Vector2(140, 48), () => { typed = ""; RefreshPass(); }, 22);
        UIKit.MakeButton(loginGroup, "SUBMIT", new Vector2(330, -150), new Vector2(240, 48), Submit, 24, new Color(0.45f, 0.33f, 0.08f, 0.97f));
        UIKit.MakeButton(loginGroup, "LOG OFF  [ESC]", new Vector2(270, -230), new Vector2(300, 48), () => UIManager.Current.CloseModal(panel), 22);

        reportGroup = UIKit.NewRect("Report", panel);
        reportGroup.anchorMin = Vector2.zero; reportGroup.anchorMax = Vector2.one; reportGroup.offsetMin = reportGroup.offsetMax = Vector2.zero;
        UIKit.Label(reportGroup, "<color=#6dff9a>ACCESS GRANTED</color>  -  SECURITY INCIDENT REPORT #MD-2217", 26, UIKit.Cream, TextAnchor.MiddleCenter, new Vector2(0, 262), new Vector2(1060, 40), FontStyle.Bold);
        UIKit.Label(reportGroup,
            "<b><color=#f5c75c>MISSING ITEM</color></b>\nThe Eternal Star - blue-white diamond, 87.4 carats, display case A-1, Grand Hall. Last confirmed in place at 23:58.\n\n" +
            "<b><color=#f5c75c>SECURITY ACCESS</color></b>\nAlarm disarmed at 01:23 with staff credential SG-0417 - the card found on the security desk. No external door was forced. Cameras 3 and 4 were offline for 11 minutes.\n\n" +
            "<b><color=#f5c75c>SUSPICIOUS ENTRY</color></b>\n01:23 - Service Corridor B opened from the INSIDE using shift code 123. Someone left through the staff door carrying a small case.\n\n" +
            "<b><color=#ff7b6b>CONCLUSION</color></b>\nThe investigation has uncovered evidence of an INSIDER's involvement. The thief knew the shift code, the camera blind spots and the alarm routine.",
            22, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0, 20), new Vector2(1040, 460));
        UIKit.MakeButton(reportGroup, "COMPLETE INVESTIGATION", new Vector2(-170, -300), new Vector2(420, 54), Finish, 24, new Color(0.45f, 0.33f, 0.08f, 0.97f));
        UIKit.MakeButton(reportGroup, "LOG OFF", new Vector2(170, -300), new Vector2(240, 54), () => UIManager.Current.CloseModal(panel), 24);
        panel.gameObject.SetActive(false);
    }

    void RefreshNotes()
    {
        var sb = new StringBuilder();
        foreach (var c in G.Evidence.CollectedClues())
            sb.Append("<b><color=#7fdcff>").Append(c.title).Append("</color></b>\n").Append(c.insight).Append("\n\n");
        notesText.text = sb.ToString();
    }

    void RefreshPass() { passText.text = typed.Length == 0 ? "_" : typed + "_"; }
    void SetStatus(string s, Color c) { statusText.text = s; statusText.color = c; }

    void Type(char c)
    {
        if (solved || locked || typed.Length >= MaxLen) return;
        typed += char.ToUpperInvariant(c);
        G.Audio.Play("Key", 0.6f);
        RefreshPass();
    }

    void Backspace()
    {
        if (solved || locked || typed.Length == 0) return;
        typed = typed.Substring(0, typed.Length - 1);
        G.Audio.Play("Key", 0.6f);
        RefreshPass();
    }

    void Submit()
    {
        if (solved || locked) return;
        if (typed == EvidenceManager.Password)
        {
            solved = true;
            G.Saves.Data.puzzleSolved = true; G.Saves.Save();
            SetStatus("ACCESS GRANTED - decrypting security report...", UIKit.Good);
            G.Audio.Play("Success");
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C2_Correct");
            UIManager.Current.Toast("Security report unlocked!", UIKit.Good);
            StartCoroutine(ShowReport());
        }
        else
        {
            attempts++;
            G.Audio.Play("Error");
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C2_Incorrect");
            string msg = "ACCESS DENIED - INCORRECT PASSWORD  (attempt " + attempts + ")";
            if (attempts >= 3) msg += "\nHint: exhibit word from the glass fragment + shift code from the footprint.";
            SetStatus(msg, UIKit.Bad);
            UIManager.Current.Toast("Incorrect password", UIKit.Bad, 2f);
            StartCoroutine(Shake());
        }
    }

    IEnumerator ShowReport()
    {
        locked = true;
        yield return new WaitForSecondsRealtime(1.4f);
        locked = false;
        loginGroup.gameObject.SetActive(false);
        reportGroup.gameObject.SetActive(true);
    }

    IEnumerator Shake()
    {
        var rt = (RectTransform)passText.transform.parent;
        Vector2 basePos = rt.anchoredPosition;
        for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * 12f * (1f - t / 0.35f), 0);
            yield return null;
        }
        rt.anchoredPosition = basePos;
        typed = ""; RefreshPass();
    }

    void Finish()
    {
        UIManager.Current.CloseModal(panel);
        if (onCompleted != null) onCompleted();
    }

    void Update()
    {
        if (panel == null || !panel.gameObject.activeInHierarchy || solved || locked || !loginGroup.gameObject.activeInHierarchy) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.backspaceKey.wasPressedThisFrame) Backspace();
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Submit();

        string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        Key[] letterKeys = {
            Key.A,Key.B,Key.C,Key.D,Key.E,Key.F,Key.G,Key.H,Key.I,Key.J,Key.K,Key.L,Key.M,
            Key.N,Key.O,Key.P,Key.Q,Key.R,Key.S,Key.T,Key.U,Key.V,Key.W,Key.X,Key.Y,Key.Z
        };
        for (int i = 0; i < letterKeys.Length; i++)
            if (keyboard[letterKeys[i]].wasPressedThisFrame) Type(letters[i]);

        Key[] digitKeys = { Key.Digit0,Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9 };
        for (int i = 0; i < digitKeys.Length; i++)
            if (keyboard[digitKeys[i]].wasPressedThisFrame) Type((char)('0' + i));
    }
}
