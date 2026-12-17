using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class MuseumClueInteractable : MonoBehaviour
{
    public TextMesh revealText;
    private XRSimpleInteractable interactable;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        if (revealText != null)
            revealText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (interactable == null)
            interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null)
            interactable.selectEntered.AddListener(ToggleClue);
    }

    private void OnDisable()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveListener(ToggleClue);
    }

    private void ToggleClue(SelectEnterEventArgs args)
    {
        if (revealText != null)
            revealText.gameObject.SetActive(!revealText.gameObject.activeSelf);
    }
}