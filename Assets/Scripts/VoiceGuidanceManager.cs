using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Single, persistent, offline voice-over channel shared by all investigation chapters.</summary>
public sealed class VoiceGuidanceManager : MonoBehaviour
{
    public static VoiceGuidanceManager Instance { get; private set; }
    public static event Action<string, string> InstructionChanged;

    readonly Queue<string> queuedCues = new Queue<string>();
    AudioSource voice;
    AudioManager audioManager;
    string lastCue = "";
    bool paused;

    static readonly Dictionary<string, string> Copy = new Dictionary<string, string>
    {
        { "C1_Welcome", "Welcome, Detective. A valuable diamond has disappeared from this museum. Your mission is to investigate the museum and discover clues that will help identify the thief." },
        { "C1_Investigate", "Look around the museum carefully. Explore the exhibition areas and inspect objects that may contain important evidence." },
        { "C1_ClueNearby", "Detective, there may be something important here. Move closer and investigate this object." },
        { "C1_ClueCollected", "Excellent work! You have discovered an important piece of evidence. Continue searching for more clues." },
        { "C1_Complete", "Well done, Detective. You have gathered important museum evidence. Continue to the computer investigation." },
        { "C2_Welcome", "Welcome to the computer investigation. You must access the museum security system to uncover additional information about the missing diamond." },
        { "C2_PuzzleInstruction", "Look carefully at the computer screen. Use the virtual keyboard to enter the correct answer." },
        { "C2_UseKeyboard", "Use the keyboard to enter letters into the computer input field." },
        { "C2_Incorrect", "That answer is incorrect. Check the clues carefully and try again." },
        { "C2_Correct", "Excellent! Computer access granted. You have unlocked the museum security recordings." },
        { "C2_Complete", "Your next task is to investigate the museum CCTV recordings. Proceed to the security investigation." },
        { "C3_Welcome", "Welcome to the museum security room, Detective. Four CCTV monitors contain important information about the night the diamond disappeared." },
        { "C3_Monitors", "Investigate all four CCTV monitors. Look carefully for suspicious activity." },
        { "C3_InspectEvidence", "Pay close attention to the recordings. Look for unusual movements and suspicious individuals." },
        { "C3_EvidenceCollected", "Evidence successfully collected. Keep investigating the remaining recordings." },
        { "C3_AllEvidence", "Excellent work! You have collected all the important CCTV evidence." },
        { "C3_Complete", "Chapter 3 completed. You are getting closer to identifying the person responsible for the missing diamond." }
    };

    SaveData Data { get { return GameManager.Instance != null && GameManager.Instance.Saves != null ? GameManager.Instance.Saves.Data : null; } }
    public bool IsMuted { get { return Data != null && Data.voiceMuted; } }
    public bool IsPaused { get { return paused; } }
    public bool IsSpeaking { get { return voice != null && (voice.isPlaying || paused); } }
    public float Volume { get { return Data != null ? Data.voiceVolume : 1f; } }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = false;
        voice.spatialBlend = 0f;
        voice.priority = 0;
        voice.volume = Volume;
        voice.bypassEffects = true;
        voice.bypassReverbZones = true;
        voice.ignoreListenerPause = false;
        audioManager = GameManager.Instance != null ? GameManager.Instance.Audio : null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (audioManager != null) audioManager.SetVoiceDucking(false);
    }

    void Update()
    {
        if (voice == null || paused || voice.isPlaying) return;
        if (queuedCues.Count > 0)
        {
            string cue = queuedCues.Dequeue();
            StartCue(cue);
        }
        else if (audioManager != null) audioManager.SetVoiceDucking(false);
    }

    public void Play(string cue)
    {
        queuedCues.Clear();
        paused = false;
        if (voice != null) voice.Stop();
        StartCue(cue);
    }

    public void Enqueue(string cue)
    {
        if (string.IsNullOrEmpty(cue)) return;
        if (IsSpeaking || queuedCues.Count > 0) queuedCues.Enqueue(cue);
        else StartCue(cue);
    }

    void StartCue(string cue)
    {
        if (string.IsNullOrEmpty(cue)) return;
        string line;
        if (!Copy.TryGetValue(cue, out line)) { Debug.LogError("[Voice Guidance] Unknown cue: " + cue); return; }
        AudioClip clip = Resources.Load<AudioClip>("Voice/" + cue);
        if (clip == null)
        {
            Debug.LogError("[Voice Guidance] Missing offline voice clip: Resources/Voice/" + cue + ".wav");
            InstructionChanged?.Invoke("", line);
            return;
        }

        lastCue = cue;
        InstructionChanged?.Invoke(cue, line);
        if (audioManager != null) { audioManager.SetVoiceDucking(true); audioManager.PlayVoiceConfirmation(); }
        voice.Stop();
        voice.clip = clip;
        voice.volume = Volume;
        voice.mute = IsMuted;
        paused = false;
        voice.Play();
    }

    public void Replay()
    {
        if (!string.IsNullOrEmpty(lastCue)) Play(lastCue);
    }

    public void TogglePause()
    {
        if (voice == null || voice.clip == null) return;
        if (paused) { paused = false; voice.UnPause(); }
        else if (voice.isPlaying) { paused = true; voice.Pause(); }
        else Replay();
    }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
    }

    public void SetMuted(bool muted)
    {
        if (Data == null) return;
        Data.voiceMuted = muted;
        if (voice != null) voice.mute = muted;
        GameManager.Instance.Saves.Save();
    }

    public void SetVolume(float value)
    {
        if (Data == null) return;
        Data.voiceVolume = Mathf.Clamp01(value);
        if (voice != null) voice.volume = Data.voiceVolume;
    }

    public static string GetText(string cue)
    {
        string line;
        return Copy.TryGetValue(cue, out line) ? line : "";
    }
}
