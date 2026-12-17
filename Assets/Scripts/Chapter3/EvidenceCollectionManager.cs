using UnityEngine;

/// <summary>Tracks the three unique CCTV clues for one Chapter 3 run.</summary>
public class EvidenceCollectionManager : MonoBehaviour
{
    readonly bool[] collected = new bool[3];

    public int Count
    {
        get
        {
            int count = 0;
            for (int i = 0; i < collected.Length; i++)
                if (collected[i]) count++;
            return count;
        }
    }

    public bool IsCollected(int index)
    {
        return index >= 0 && index < collected.Length && collected[index];
    }

    public bool TryCollect(int index)
    {
        if (index < 0 || index >= collected.Length || collected[index]) return false;
        collected[index] = true;
        return true;
    }
}