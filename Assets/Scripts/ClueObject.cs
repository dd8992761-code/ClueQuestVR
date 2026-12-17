using UnityEngine;

/// <summary>
/// One of the three clues. Interact to inspect (spinning preview + description panel), then collect.
/// Expects a child object called "Visual" (the model) and optionally a child Light (the glow).
/// </summary>
public class ClueObject : Interactable
{
    public string clueId;
    public float previewScale = 1f;
    public bool flatPreview;

    ClueInfo info;
    bool collected, inspecting, discovered;
    Transform visual;
    GameObject preview;
    Light glow;

    public bool Collected { get { return collected; } }
    public override string Prompt { get { return "Inspect " + (info != null ? info.title : "clue"); } }
    public override bool CanInteract { get { return !collected && !inspecting; } }

    void Start()
    {
        info = EvidenceManager.Get(clueId);
        visual = transform.Find("Visual");
        glow = GetComponentInChildren<Light>();
        var g = GameManager.Instance;
        if (g != null && g.Evidence.Has(clueId)) MarkCollected();
    }

    public override void Interact(PlayerInteraction who)
    {
        if (collected || inspecting || info == null) return;
        var g = GameManager.Instance; var ui = UIManager.Current;
        if (ui == null) return;
        if (!discovered)
        {
            discovered = true;
            ui.Toast("Clue discovered: " + info.title, UIKit.Gold);
            g.Audio.Play("Notify");
        }
        else g.Audio.Play("Interact");
        inspecting = true;
        BuildPreview();
        ui.ShowInspect(info.title, info.description + "\n\n<color=#7fdcff>" + info.insight + "</color>", info.collectLabel, Collect, EndInspect);
    }

    void BuildPreview()
    {
        if (visual == null) return;
        preview = Instantiate(visual.gameObject);
        preview.name = "Preview";
        preview.SetActive(true);
        foreach (var c in preview.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var l in preview.GetComponentsInChildren<Light>()) Destroy(l);
    }

    void Update()
    {
        if (!collected && !discovered && PlayerController.Current != null && GameManager.Instance != null && !GameManager.Instance.UIBlocking && Vector3.Distance(PlayerController.Current.transform.position, transform.position) <= 2.5f)
        {
            discovered = true;
            if (VoiceGuidanceManager.Instance != null) VoiceGuidanceManager.Instance.Enqueue("C1_ClueNearby");
        }
        if (!inspecting || preview == null || PlayerController.Current == null) return;
        var cam = PlayerController.Current.cam.transform;
        preview.transform.position = cam.position + cam.forward * 0.6f - cam.right * 0.13f;
        preview.transform.localScale = Vector3.one * previewScale;
        if (flatPreview) preview.transform.rotation = Quaternion.LookRotation(cam.forward, cam.up) * Quaternion.Euler(-90f, 0, 0);
        else preview.transform.rotation = Quaternion.AngleAxis(Time.unscaledTime * 45f, Vector3.up) * Quaternion.Euler(25f, 0, 0);
    }

    void Collect()
    {
        var g = GameManager.Instance;
        if (!g.Evidence.Collect(clueId)) return;   // duplicate protection
        g.Audio.Play("Pickup");
        UIManager.Current.Toast("Evidence added: " + info.title + "   (" + g.Evidence.Count + "/" + EvidenceManager.Total + ")", UIKit.Good);
        MarkCollected();
    }

    void EndInspect()
    {
        inspecting = false;
        if (preview != null) Destroy(preview);
        preview = null;
    }

    void MarkCollected()
    {
        collected = true;
        EndInspect();
        if (glow != null) glow.enabled = false;
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        if (clueId != EvidenceManager.FootprintId && visual != null) visual.gameObject.SetActive(false);
    }
}
