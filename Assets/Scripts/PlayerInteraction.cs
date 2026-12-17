using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Raycast interaction. PC uses a crosshair; tracked VR uses controller rays; controllerless mobile VR uses gaze + touch select.</summary>
public class PlayerInteraction : MonoBehaviour
{
    public PlayerController player;
    public float pcRange = 3.2f, vrRange = 7f;
    Interactable hovered;
    Grabbable held;
    HandState heldBy, activeHand;
    readonly HandState gazePointer = new HandState();
    bool gazeMode;

    GameManager G { get { return GameManager.Instance; } }

    void Update()
    {
        if (G == null || player == null) return;
        if (player.vr == null) UpdatePC(); else UpdateVR();
        UpdateHeld();
    }

    void SetHover(Interactable it)
    {
        if (it != null && !it.CanInteract) it = null;
        if (hovered != it)
        {
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = it;
            if (hovered != null) hovered.SetHighlighted(true);
        }
        var ui = UIManager.Current;
        if (ui == null) return;
        string k = gazeMode ? "[SELECT] " : (G.IsVR ? "[Trigger] " : "[E] ");
        if (held != null) ui.SetPrompt(k + "Drop " + held.itemName);
        else if (it != null) ui.SetPrompt(k + it.Prompt);
        else ui.SetPrompt(gazeMode ? "Look at an object and tap SELECT" : "");
    }

    void UpdatePC()
    {
        gazeMode = false;
        if (G.UIBlocking) { SetHover(null); return; }
        Ray ray = player.cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Interactable it = null;
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, pcRange, ~0, QueryTriggerInteraction.Ignore))
            it = hit.collider.GetComponentInParent<Interactable>();
        SetHover(it);
        var ui = UIManager.Current;
        bool justClosed = ui != null && Time.frameCount - ui.lastCloseFrame <= 1;
        if (!justClosed && ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)))
        {
            if (held != null) Drop();
            else if (hovered != null) { activeHand = null; hovered.Interact(this); }
        }
    }

    void UpdateVR()
    {
        var vr = player.vr;
        if (!vr.left.connected && !vr.right.connected)
        {
            UpdateGaze();
            return;
        }

        gazeMode = false;
        var ui = UIManager.Current;
        Interactable best = null;
        HandState[] hands = { vr.right, vr.left };
        for (int i = 0; i < hands.Length; i++)
        {
            var h = hands[i];
            if (!h.connected) { h.SetVisible(false); continue; }
            h.SetVisible(true);
            Ray ray = vr.GetRay(h);
            Vector3 uiHit;
            if (ui != null && ui.VRPointer(ray, h, out uiHit)) { vr.SetLine(h, uiHit, UIKit.Cyan); continue; }
            float dist = 3f;
            Interactable it = null;
            if (!G.UIBlocking)
            {
                RaycastHit rh;
                if (Physics.Raycast(ray, out rh, vrRange, ~0, QueryTriggerInteraction.Ignore))
                {
                    dist = rh.distance;
                    it = rh.collider.GetComponentInParent<Interactable>();
                    if (it != null) XRIInteractionIntegration.EnsureInteractable(it);
                    if (it != null && !it.CanInteract) it = null;
                }
            }
            vr.SetLine(h, ray.origin + ray.direction * dist, it != null ? UIKit.Gold : UIKit.Cyan);
            if (G.UIBlocking) continue;
            if (held != null && heldBy == h && h.triggerDown && !XRIInteractionIntegration.IsInteractableRegistered(held)) { Drop(); continue; }
            if (it != null)
            {
                if (best == null) best = it;
                if (held == null && !XRIInteractionIntegration.IsInteractableRegistered(it) && (h.triggerDown || (h.gripDown && it is Grabbable))) { activeHand = h; it.Interact(this); }
            }
        }
        SetHover(best);
    }

    void UpdateGaze()
    {
        gazeMode = true;
        var ui = UIManager.Current;
        Ray ray = new Ray(player.cam.transform.position, player.cam.transform.forward);
        bool selectPressed = (player.mobileControls != null && player.mobileControls.SelectPressed) ||
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        gazePointer.triggerDown = selectPressed;
        gazePointer.trigger = selectPressed;
        Vector3 uiHit;
        if (ui != null && ui.VRPointer(ray, gazePointer, out uiHit))
        {
            SetHover(null);
            return;
        }

        Interactable it = null;
        RaycastHit hit;
        if (!G.UIBlocking && Physics.Raycast(ray, out hit, vrRange, ~0, QueryTriggerInteraction.Ignore))
        {
            it = hit.collider.GetComponentInParent<Interactable>();
            if (it != null && !it.CanInteract) it = null;

        }
        SetHover(it);
        if (!G.UIBlocking && selectPressed)
        {
            if (held != null) Drop();
            else if (hovered != null) { activeHand = null; hovered.Interact(this); }
        }
    }

    public void InteractFromXRI(Interactable it, Transform interactorTransform)
    {
        if (G == null || G.UIBlocking || player == null || player.vr == null || it == null || !it.CanInteract) return;
        if (held != null) return;
        activeHand = player.vr.left.t == interactorTransform ? player.vr.left :
            (player.vr.right.t == interactorTransform ? player.vr.right : null);
        if (activeHand != null) it.Interact(this);
    }

    public void ReleaseFromXRI(Transform interactorTransform)
    {
        if (held == null || heldBy == null || interactorTransform == null) return;
        if (heldBy.t == interactorTransform) Drop();
    }

public void Grab(Grabbable g)
    {
        if (held != null) return;
        held = g; heldBy = activeHand;
        g.OnGrabbed();
        G.Audio.Play("Interact");
    }

    void Drop()
    {
        if (held == null) return;
        held.OnDropped();
        held = null; heldBy = null;
    }

    void UpdateHeld()
    {
        if (held == null) return;
        Vector3 target;
        if (heldBy != null && player.vr != null) { Ray r = player.vr.GetRay(heldBy); target = r.origin + r.direction * 0.45f; }
        else { var c = player.cam.transform; target = c.position + c.forward * 0.9f - c.up * 0.12f; }
        held.transform.position = Vector3.Lerp(held.transform.position, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        held.transform.Rotate(0, 30f * Time.deltaTime, 0, Space.World);
    }

    void OnDisable()
    {
        if (hovered != null) hovered.SetHighlighted(false);
        hovered = null;
    }
}