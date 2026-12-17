using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Controls chapter flow, locking Chapter 2 until all 3 clues are collected.</summary>
public class ChapterManager : MonoBehaviour
{
    public const string MenuScene = "MainMenu";
    public const string Chapter1Scene = "Chapter1_Museum";

    public const string Chapter4Scene = Chapter4Manager.SceneName;
    public const string Chapter2Scene = "Chapter2_SecurityOffice";
    bool loading;

    GameManager G { get { return GameManager.Instance; } }

    public bool CanStartChapter2 { get { return G.Evidence.HasAll; } }

    public void StartNewInvestigation()
    {
        G.Saves.NewInvestigation();
        G.Evidence.ReloadFromSave();
        Load(Chapter1Scene);
    }

public void ContinueInvestigation()
    {
        if (G.Saves.Data.gameComplete || G.Saves.Data.chapter5Unlocked)
        {
            Load(Chapter5Manager.SceneName);
            return;
        }

        if (G.Saves.Data.chapter4Unlocked || G.Saves.Data.chapter4Complete)
        {
            Load(Chapter4Manager.SceneName);
            return;
        }

        if (G.Saves.Data.chapter3Complete || G.Saves.Data.chapter2Complete)
        {
            Load(Chapter3Scene.SceneName);
            return;
        }

        bool toCh2 = G.Saves.Data.chapter1Complete && G.Evidence.HasAll;
        Load(toCh2 ? Chapter2Scene : Chapter1Scene);
    }

    public void CompleteChapter1()
    {
        if (!G.Evidence.HasAll) return;
        G.Saves.Data.chapter1Complete = true;
        G.Saves.Data.currentChapter = "Chapter2";
        G.Saves.Save();
    }

    /// <summary>Loads Chapter 2 only if all three clues are collected.</summary>
    public bool TryStartChapter2()
    {
        if (!CanStartChapter2)
        {
            if (UIManager.Current != null) UIManager.Current.Toast("Chapter 2 is locked - collect all 3 clues first (" + G.Evidence.Count + "/" + EvidenceManager.Total + ")", UIKit.Bad);
            G.Audio.Play("Error");
            return false;
        }
        CompleteChapter1();
        Load(Chapter2Scene);
        return true;
    }

    public void CompleteChapter2()
    {
        G.Saves.Data.puzzleSolved = true;
        G.Saves.Data.chapter2Complete = true;
        G.Saves.Data.currentChapter = "Chapter2Done";
        G.Saves.Save();
    }

public void ReturnToMenu()
    {
        // Preserve the Chapter 3 ending screen; its existing finish action advances to Chapter 4.
        if (SceneManager.GetActiveScene().name == Chapter3Scene.SceneName && G.Saves.Data.chapter3Complete)
        {
            G.Saves.Data.chapter4Unlocked = true;
            G.Saves.Data.currentChapter = Chapter4Scene;
            G.Saves.Save();
            Load(Chapter4Scene);
            return;
        }
        Load(MenuScene);
    }

    public void Load(string scene)
    {
        if (loading) return;
        StartCoroutine(LoadRoutine(scene));
    }

    IEnumerator LoadRoutine(string scene)
    {
        loading = true;
        G.SetPaused(false);
        yield return StartCoroutine(G.Fader.Fade(1f, 0.6f));
        var op = SceneManager.LoadSceneAsync(scene);
        while (op != null && !op.isDone) yield return null;
        loading = false;
    }
}
