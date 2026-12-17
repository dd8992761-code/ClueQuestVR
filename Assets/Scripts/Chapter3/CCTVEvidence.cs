using UnityEngine;

/// <summary>Physical evidence marker that opens its related surveillance record.</summary>
public class CCTVEvidence : Interactable
{
    Chapter3Scene owner;
    int evidenceIndex;
    string evidenceName = "CCTV Evidence";

    public void Initialize(Chapter3Scene scene, int index, string label)
    {
        owner = scene;
        evidenceIndex = index;
        evidenceName = label;
    }

    public override string Prompt { get { return "Inspect " + evidenceName; } }

    public override void Interact(PlayerInteraction who)
    {
        if (owner != null) owner.OpenEvidence(evidenceIndex);
    }
}