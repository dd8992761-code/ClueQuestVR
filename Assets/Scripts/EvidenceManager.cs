using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ClueInfo
{
    public string id, title, description, insight, collectLabel;
}

/// <summary>Owns the evidence inventory (3 clues). Prevents duplicates and persists via SaveManager.</summary>
public class EvidenceManager : MonoBehaviour
{
    public const int Total = 3;
    public const string GlassId = "glass", FootprintId = "footprint", CardId = "card";
    public const string Password = "DIAMOND123";

    public static readonly ClueInfo[] All =
    {
        new ClueInfo {
            id = GlassId, title = "Broken Glass Fragment", collectLabel = "COLLECT FRAGMENT",
            description = "A curved shard of display glass lying beside the empty case. The case was smashed from OUTSIDE after the alarm had been silenced. A piece of the engraved exhibit label survives on the shard: the word DIAMOND.",
            insight = "Password clue: the EXHIBIT WORD is DIAMOND."
        },
        new ClueInfo {
            id = FootprintId, title = "Suspicious Footprint", collectLabel = "DOCUMENT PRINT",
            description = "A fresh muddy boot print, size 10, on the polished floor. Stamped into the tread is a staff shift tag: 1-2-3. Only museum staff boots carry these tags - whoever walked here was no ordinary visitor.",
            insight = "Password clue: the SHIFT CODE is 123."
        },
        new ClueInfo {
            id = CardId, title = "Security Access Card", collectLabel = "TAKE CARD",
            description = "Staff card SG-0417, left behind on the security desk. The back is printed: 'TERMINAL LOGIN = EXHIBIT WORD + SHIFT CODE'. The security computer cannot be unlocked without this card.",
            insight = "Combine the word and the number from your other clues to log in to the security computer."
        }
    };

    readonly HashSet<string> collected = new HashSet<string>();
    SaveManager saves;
    public event Action<ClueInfo> OnCollected;
    public event Action OnChanged;

    public int Count { get { return collected.Count; } }
    public bool HasAll { get { return collected.Count >= Total; } }
    public bool Has(string id) { return collected.Contains(id); }

    public static ClueInfo Get(string id)
    {
        for (int i = 0; i < All.Length; i++) if (All[i].id == id) return All[i];
        return null;
    }

    public void Init(SaveManager s) { saves = s; ReloadFromSave(); }

    public void ReloadFromSave()
    {
        collected.Clear();
        foreach (var id in saves.Data.clues) if (Get(id) != null) collected.Add(id);
        if (OnChanged != null) OnChanged();
    }

    /// <summary>Returns false for unknown ids or duplicates.</summary>
    public bool Collect(string id)
    {
        var info = Get(id);
        if (info == null || collected.Contains(id)) return false;
        collected.Add(id);
        saves.Data.clues = new List<string>(collected);
        if (collected.Count >= Total) saves.Data.chapter1Complete = true;
        saves.Save();
        if (OnChanged != null) OnChanged();
        if (OnCollected != null) OnCollected(info);
        return true;
    }

    public IEnumerable<ClueInfo> CollectedClues()
    {
        foreach (var c in All) if (collected.Contains(c.id)) yield return c;
    }
}
