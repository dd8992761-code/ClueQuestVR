using UnityEngine;

/// <summary>Base class for anything the player can point at and use. Includes a reversible tint highlight.</summary>
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] protected string promptText = "Interact";
    [SerializeField] Color highlightColor = new Color(1f, 0.78f, 0.22f, 1f);
    public virtual string Prompt { get { return promptText; } }
    public virtual bool CanInteract { get { return true; } }

    Renderer[] highlightRenderers;
    MaterialPropertyBlock[][] originalBlocks;
    bool highlighted;

    protected virtual void Awake() { CacheHighlightRenderers(); }

    void CacheHighlightRenderers()
    {
        highlightRenderers = GetComponentsInChildren<Renderer>(true);
        originalBlocks = new MaterialPropertyBlock[highlightRenderers.Length][];
        for (int r = 0; r < highlightRenderers.Length; r++)
        {
            var materials = highlightRenderers[r].sharedMaterials;
            originalBlocks[r] = new MaterialPropertyBlock[materials.Length];
            for (int m = 0; m < materials.Length; m++)
            {
                originalBlocks[r][m] = new MaterialPropertyBlock();
                highlightRenderers[r].GetPropertyBlock(originalBlocks[r][m], m);
            }
        }
    }

    public void SetHighlighted(bool value)
    {
        if (highlightRenderers == null) CacheHighlightRenderers();
        if (highlighted == value) return;
        highlighted = value;
        for (int r = 0; r < highlightRenderers.Length; r++)
        {
            var renderer = highlightRenderers[r];
            if (renderer == null) continue;
            var materials = renderer.sharedMaterials;
            for (int m = 0; m < materials.Length; m++)
            {
                if (!value)
                {
                    renderer.SetPropertyBlock(originalBlocks[r][m], m);
                    continue;
                }
                var material = materials[m];
                if (material == null) continue;
                int colorId = material.HasProperty("_BaseColor") ? Shader.PropertyToID("_BaseColor") :
                    (material.HasProperty("_Color") ? Shader.PropertyToID("_Color") : -1);
                if (colorId < 0) continue;
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block, m);
                Color baseColor = material.GetColor(colorId);
                block.SetColor(colorId, Color.Lerp(baseColor, highlightColor, 0.48f));
                renderer.SetPropertyBlock(block, m);
            }
        }
    }

    protected virtual void OnDisable() { SetHighlighted(false); }

    public abstract void Interact(PlayerInteraction who);
}