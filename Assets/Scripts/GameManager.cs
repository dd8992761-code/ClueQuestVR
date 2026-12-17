using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Persistent root object. Auto-created before the first scene loads, so any scene can be played directly.
/// Owns save, audio, evidence, chapter flow, scene fading, pause state and the cursor.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public SaveManager Saves { get; private set; }
    public AudioManager Audio { get; private set; }
    public EvidenceManager Evidence { get; private set; }
    public ChapterManager Chapters { get; private set; }
    public SceneFader Fader { get; private set; }

    public bool IsVR { get; private set; }
    public bool IsPaused { get; private set; }
    public bool GameplayScene { get; private set; }
    int modalCount;
    public bool UIBlocking { get { return modalCount > 0 || IsPaused; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoCreate() { Ensure(); }

    public static GameManager Ensure()
    {
        if (Instance == null)
        {
            var go = new GameObject("[GameManager]");
            go.AddComponent<GameManager>();
        }
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Saves = gameObject.AddComponent<SaveManager>();
        Saves.Load();
        Audio = gameObject.AddComponent<AudioManager>();
        Audio.ApplySettings(Saves.Data);
        Evidence = gameObject.AddComponent<EvidenceManager>();
        Evidence.Init(Saves);
        Chapters = gameObject.AddComponent<ChapterManager>();
        Fader = gameObject.AddComponent<SceneFader>();
        gameObject.AddComponent<VoiceGuidanceManager>();

        // Keep one persistent XRI manager and action asset for every chapter scene.
        XRIInteractionIntegration.Initialize(gameObject);
    }

    /// <summary>Called by every scene script at start.</summary>
    public void BeginScene(bool gameplay)
    {
        modalCount = 0; IsPaused = false; Time.timeScale = 1f;
        GameplayScene = gameplay;
        bool xr = false;
        try { xr = XRSettings.isDeviceActive; } catch { }
        IsVR = xr && !Saves.Data.forcePcMode;
    }

    public void PushModal() { modalCount++; }
    public void PopModal() { modalCount = Mathf.Max(0, modalCount - 1); }

    public void SetPaused(bool p)
    {
        IsPaused = p;
        Time.timeScale = p ? 0f : 1f;
    }

    void Update()
    {
        if (IsVR) return;
        bool lockCursor = GameplayScene && !UIBlocking;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;
    }

    void OnApplicationPause(bool paused) { if (paused && Saves != null) Saves.Save(); }
    void OnApplicationQuit() { if (Saves != null) Saves.Save(); }
}
