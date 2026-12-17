using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Settings panel (audio + controls), shared by the main menu and the pause menu.</summary>
public static class SettingsUI
{
public static RectTransform Build(UIManager ui)
    {
        var G = GameManager.Instance;
        var d = G.Saves.Data;
        var p = UIKit.Panel(ui.root, "SettingsPanel", Vector2.zero, new Vector2(860, 780), UIKit.PanelDark);
        UIKit.Label(p, "SETTINGS", 46, UIKit.Gold, TextAnchor.MiddleCenter, new Vector2(0, 315), new Vector2(600, 70), FontStyle.Bold);

        SliderRow(p, "Master Volume", 245, 0f, 1f, d.master, v => { d.master = v; G.Audio.ApplySettings(d); });
        SliderRow(p, "Music Volume", 190, 0f, 1f, d.music, v => { d.music = v; G.Audio.ApplySettings(d); });
        SliderRow(p, "Effects Volume", 135, 0f, 1f, d.sfx, v => { d.sfx = v; G.Audio.ApplySettings(d); });
        SliderRow(p, "Voice Volume", 80, 0f, 1f, d.voiceVolume, v =>
        {
            d.voiceVolume = v;
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.SetVolume(v);
        });
        SliderRow(p, "Movement Speed", 25, 0.8f, 5f, d.movementSpeed > 0.1f ? d.movementSpeed : 2.6f, v => d.movementSpeed = v);
        SliderRow(p, "Mouse Sensitivity", -30, 0.5f, 5f, d.sensitivity, v => d.sensitivity = v);
        ToggleRow(p, "Invert Mouse Y", -85, d.invertY, v => d.invertY = v);
        ToggleRow(p, "VR Snap Turn (off = smooth)", -140, d.snapTurn, v => d.snapTurn = v);
        ToggleRow(p, "Force PC Mode (next scene)", -195, d.forcePcMode, v => d.forcePcMode = v);
        ToggleRow(p, "Voice Muted", -250, d.voiceMuted, v =>
        {
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.SetMuted(v);
            else d.voiceMuted = v;
        });

        UIKit.MakeButton(p, "REPLAY LAST INSTRUCTION", new Vector2(0, -310), new Vector2(340, 48), () =>
        {
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Replay();
        }, 21);
        UIKit.MakeButton(p, "PAUSE / RESUME VOICE", new Vector2(0, -340), new Vector2(340, 48), () =>
        {
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.TogglePause();
        }, 21);
        UIKit.MakeButton(p, "BACK", new Vector2(0, -380), new Vector2(280, 48), () => ui.CloseModal(p));
        return p;
    }

    static void SliderRow(Transform parent, string label, float y, float min, float max, float val, UnityEngine.Events.UnityAction<float> cb)
    {
        UIKit.Label(parent, label, 26, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(-190, y), new Vector2(380, 44));
        UIKit.MakeSlider(parent, new Vector2(210, y), new Vector2(340, 36), min, max, val, cb);
    }

    static void ToggleRow(Transform parent, string label, float y, bool val, Action<bool> set)
    {
        UIKit.Label(parent, label, 26, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(-150, y), new Vector2(460, 44));
        Button b = null;
        bool state = val;
        b = UIKit.MakeButton(parent, state ? "ON" : "OFF", new Vector2(250, y), new Vector2(160, 46), () =>
        {
            state = !state; set(state);
            b.GetComponentInChildren<Text>().text = state ? "ON" : "OFF";
        }, 24);
    }
}
