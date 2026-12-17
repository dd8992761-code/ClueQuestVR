using UnityEngine;

/// <summary>Ray-selectable Chapter 4 investigation object.</summary>
public sealed class Chapter4Interactable : Interactable
{
    Chapter4Manager owner;
    string actionId;

    public void Initialize(Chapter4Manager manager, string id, string prompt)
    {
        owner = manager;
        actionId = id;
        promptText = prompt;
    }

    public override void Interact(PlayerInteraction who)
    {
        if (owner != null) owner.Interact(actionId);
    }
}