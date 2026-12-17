using UnityEngine;

/// <summary>Interactable monitor in the Chapter 3 security room.</summary>
public class CCTVMonitorController : Interactable
{
    Chapter3Scene owner;
    int monitorIndex;
    string monitorName = "CCTV Monitor";

    public void Initialize(Chapter3Scene scene, int index, string label)
    {
        owner = scene;
        monitorIndex = index;
        monitorName = label;
    }

    public override string Prompt { get { return "View " + monitorName; } }

    public override void Interact(PlayerInteraction who)
    {
        if (owner != null) owner.OpenMonitor(monitorIndex);
    }
}