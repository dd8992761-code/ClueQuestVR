using UnityEngine;

/// <summary>Display boards and exhibits: interact to read a short description.</summary>
public class ExhibitInfo : Interactable
{
    public string title = "Exhibit";
    [TextArea] public string body = "";

    public override string Prompt { get { return "Read: " + title; } }

    public override void Interact(PlayerInteraction who)
    {
        var ui = UIManager.Current;
        if (ui == null) return;
        GameManager.Instance.Audio.Play("Interact");
        ui.ShowInspect(title, body, null, null, null);
    }

    public static ExhibitInfo Add(GameObject go, string title, string body)
    {
        var e = go.AddComponent<ExhibitInfo>();
        e.title = title; e.body = body;
        return e;
    }
}
