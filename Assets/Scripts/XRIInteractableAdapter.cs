using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Routes XRI select events into the existing chapter interaction and evidence logic.</summary>
public sealed class XRIInteractableAdapter : MonoBehaviour
{
    Interactable target;
    XRSimpleInteractable xri;

    public void Bind(Interactable owner, XRSimpleInteractable xriInteractable)
    {
        if (target == owner && xri == xriInteractable) return;
        if (xri != null)
        {
            xri.selectEntered.RemoveListener(OnSelectEntered);
            xri.selectExited.RemoveListener(OnSelectExited);
        }

        target = owner;
        xri = xriInteractable;
        if (xri == null) return;
        xri.selectEntered.AddListener(OnSelectEntered);
        xri.selectExited.AddListener(OnSelectExited);
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        var player = PlayerController.Current;
        var interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
        if (interaction != null && target != null)
            interaction.InteractFromXRI(target, args.interactorObject.transform);
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        var player = PlayerController.Current;
        var interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
        if (interaction != null)
            interaction.ReleaseFromXRI(args.interactorObject.transform);
    }

    void OnDestroy()
    {
        if (xri != null)
        {
            xri.selectEntered.RemoveListener(OnSelectEntered);
            xri.selectExited.RemoveListener(OnSelectExited);
        }
    }
}