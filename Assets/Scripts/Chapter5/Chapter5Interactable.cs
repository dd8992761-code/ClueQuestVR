using UnityEngine;

/// <summary>Ray-selectable Chapter 5 final-investigation object.</summary>
public sealed class Chapter5Interactable : Interactable
{
    Chapter5Manager owner;
    string actionId;

    public void Initialize(Chapter5Manager manager, string id, string prompt)
    {
        owner = manager;
        actionId = id;
        promptText = prompt;
    }

    public override bool CanInteract
    {
        get { return owner != null && owner.CanInteract(actionId); }
    }

    public override void Interact(PlayerInteraction who)
    {
        if (owner != null) owner.Interact(actionId);
    }
}