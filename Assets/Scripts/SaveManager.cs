using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int saveVersion = 1;
    public string currentChapter = "Chapter1";
    public bool chapter1Complete;
    public bool puzzleSolved;
    public bool chapter2Complete;

    public bool chapter4Unlocked;
    public List<string> chapter4InvestigatedSuspects = new List<string>();
    public List<string> chapter4ReviewedEvidence = new List<string>();

    public string chapter4IdentifiedSuspect = "";
    public bool chapter4ComparedEvidence;
    public bool chapter4Complete;

    public bool chapter5Entered;
    public bool chapter5SuspectMet;
    public bool chapter5EvidencePresented;
    public bool chapter5ConfrontationComplete;
    public bool chapter5ConfessionHeard;
    public bool chapter5FinalClueFound;
    public bool chapter5DiamondRevealed;
    public bool chapter5DiamondPickedUp;
    public bool chapter5DiamondRecovered;
    public bool chapter5Complete;
    public bool gameComplete;
    public bool chapter5Unlocked;
    public bool chapter3Complete;
    public string identifiedSuspect = "";
    public List<string> clues = new List<string>();
    public float master = 1f, music = 0.6f, sfx = 0.9f, sensitivity = 2f;
    public float movementSpeed = 2.6f;
    public bool invertY;
    public bool snapTurn = true;
    public bool forcePcMode;
    public bool voiceMuted = false;
    public float voiceVolume = 0.85f;
    public string lastSaved = "";
}

/// <summary>Saves/loads progress and settings as JSON in Application.persistentDataPath.</summary>
public class SaveManager : MonoBehaviour
{
    public SaveData Data = new SaveData();
    string FilePath { get { return Path.Combine(Application.persistentDataPath, "cluequest_save.json"); } }

    public bool HasProgress { get { return Data.clues.Count > 0 || Data.chapter1Complete || Data.chapter2Complete || Data.chapter3Complete || Data.chapter4Unlocked || Data.chapter4Complete || Data.chapter5Unlocked || Data.gameComplete; } }

public void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (d != null) Data = d;
            }
            if (Data.clues == null) Data.clues = new List<string>();
            if (Data.chapter4InvestigatedSuspects == null) Data.chapter4InvestigatedSuspects = new List<string>();
            if (Data.chapter4ReviewedEvidence == null) Data.chapter4ReviewedEvidence = new List<string>();
        }
        catch (Exception e) { Debug.LogWarning("[ClueQuest] Could not load save: " + e.Message); Data = new SaveData(); }
    }

    public void Save()
    {
        try
        {
            Data.lastSaved = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e) { Debug.LogWarning("[ClueQuest] Could not save: " + e.Message); }
    }

    /// <summary>Wipes story progress but keeps audio/control settings.</summary>
public void NewInvestigation()
    {
        Data.clues.Clear();
        Data.chapter1Complete = false;
        Data.puzzleSolved = false;
        Data.chapter2Complete = false;
        Data.chapter3Complete = false;
        Data.identifiedSuspect = "";
        Data.chapter4Unlocked = false;
        Data.chapter4InvestigatedSuspects.Clear();
        Data.chapter4ReviewedEvidence.Clear();
        Data.chapter4IdentifiedSuspect = "";
        Data.chapter4ComparedEvidence = false;
        Data.chapter4Complete = false;
        Data.chapter5Unlocked = false;
        Data.chapter5Entered = false;
        Data.chapter5SuspectMet = false;
        Data.chapter5EvidencePresented = false;
        Data.chapter5ConfrontationComplete = false;
        Data.chapter5ConfessionHeard = false;
        Data.chapter5FinalClueFound = false;
        Data.chapter5DiamondRevealed = false;
        Data.chapter5DiamondPickedUp = false;
        Data.chapter5DiamondRecovered = false;
        Data.chapter5Complete = false;
        Data.gameComplete = false;
        Data.currentChapter = "Chapter1";
        Save();
    }
}
