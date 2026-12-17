using UnityEngine;

/// <summary>Small museum artifacts that can be picked up, examined and dropped (PC: E, VR: trigger/grip).</summary>
[RequireComponent(typeof(Rigidbody))]
public class Grabbable : Interactable
{
    public string itemName = "Artifact";
    [TextArea] public string description = "";
    public bool IsHeld { get; private set; }
    Rigidbody rb;
    Collider[] cols;

    protected override void Awake() { base.Awake(); rb = GetComponent<Rigidbody>(); cols = GetComponentsInChildren<Collider>(); }

    public override string Prompt { get { return "Pick up " + itemName; } }

    public override void Interact(PlayerInteraction who) { who.Grab(this); }

    public void OnGrabbed()
    {
        IsHeld = true; rb.isKinematic = true; rb.useGravity = false;
        foreach (var c in cols) if (c != null) c.enabled = false;
        if (!string.IsNullOrEmpty(description) && UIManager.Current != null)
            UIManager.Current.Toast(itemName + ": " + description, UIKit.Cream, 6f);
    }

    public void OnDropped()
    {
        IsHeld = false;
        foreach (var c in cols) if (c != null) c.enabled = true;
        rb.isKinematic = false; rb.useGravity = true;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
    }
}
