using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

[System.Serializable]
public class HandState
{
    public Transform t;
    public LineRenderer line;
    public GameObject model;
    public XRNode node;
    public bool connected, trigger, triggerDown, grip, gripDown, primary, primaryDown, secondary, secondaryDown, menu, menuDown;
    public Vector2 stick;
    public UnityEngine.UI.Selectable uiHover;
    public UnityEngine.UI.Slider uiDrag;

    public void SetVisible(bool v)
    {
        if (line != null) line.enabled = v;
        if (model != null) model.SetActive(v);
    }
}

/// <summary>
/// OpenXR rig: head tracking, two tracked controllers with laser rays, thumb-stick locomotion/snap turn.
/// Uses UnityEngine.XR.InputDevices directly (works with any OpenXR runtime / controller profile).
/// </summary>
public class VRRig : MonoBehaviour
{
    public Transform tracking, cameraT;
    public HandState left = new HandState(), right = new HandState();
    /// <summary>Tilts the ray down from the controller grip pose (adjust if rays feel off for your headset).</summary>
    public float rayPitch = 15f;
    int originTries;
    bool floorOrigin;

    public void Init(Transform trackingRoot, Transform cam)
    {
        tracking = trackingRoot; cameraT = cam;
        MakeHand(left, "LeftController", XRNode.LeftHand);
        MakeHand(right, "RightController", XRNode.RightHand);
        TryFloorOrigin();
    }

    void MakeHand(HandState h, string name, XRNode node)
    {
        h.node = node;
        var go = new GameObject(name);
        go.transform.SetParent(tracking, false);
        h.t = go.transform;
        var model = ProcBuilder.Prim(PrimitiveType.Cube, "Model", h.t, new Vector3(0, 0, 0.02f), new Vector3(0.04f, 0.035f, 0.13f), ProcBuilder.Mat(new Color(0.12f, 0.12f, 0.14f), 0.5f));
        ProcBuilder.Prim(PrimitiveType.Sphere, "Tip", model.transform, new Vector3(0, 0, 0.55f), new Vector3(0.6f, 0.6f, 0.2f), ProcBuilder.Mat(UIKit.Cyan, 0.2f, 0, null, 1, 1, UIKit.Cyan));
        h.model = model;
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true; lr.positionCount = 2;
        lr.startWidth = 0.006f; lr.endWidth = 0.002f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = UIKit.Cyan; lr.endColor = new Color(0.35f, 0.85f, 0.95f, 0.2f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        h.line = lr;
    }

    void TryFloorOrigin()
    {
        originTries++;
        var subs = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subs);
        foreach (var s in subs) if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) floorOrigin = true;
        tracking.localPosition = new Vector3(0, floorOrigin ? 0f : 1.5f, 0);
    }

    void OnEnable() { Application.onBeforeRender += ApplyPoses; }
    void OnDisable() { Application.onBeforeRender -= ApplyPoses; }

    void Update()
    {
        if (!floorOrigin && originTries < 300) TryFloorOrigin();
        Poll(left); Poll(right);
        ApplyPoses();
    }

    void ApplyPoses()
    {
        if (cameraT == null) return;
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        Vector3 p; Quaternion q;
        if (head.isValid)
        {
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out p)) cameraT.localPosition = p;
            if (head.TryGetFeatureValue(CommonUsages.deviceRotation, out q)) cameraT.localRotation = q;
        }
        PoseHand(left); PoseHand(right);
    }

    void PoseHand(HandState h)
    {
        var d = InputDevices.GetDeviceAtXRNode(h.node);
        Vector3 p; Quaternion q;
        if (!d.isValid) return;
        if (d.TryGetFeatureValue(CommonUsages.devicePosition, out p)) h.t.localPosition = p;
        if (d.TryGetFeatureValue(CommonUsages.deviceRotation, out q)) h.t.localRotation = q;
    }

    void Poll(HandState h)
    {
        var d = InputDevices.GetDeviceAtXRNode(h.node);
        h.connected = d.isValid;
        bool trig = false, grp = false, pri = false, sec = false, mnu = false;
        Vector2 st = Vector2.zero;
        if (d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.triggerButton, out trig);
            d.TryGetFeatureValue(CommonUsages.gripButton, out grp);
            d.TryGetFeatureValue(CommonUsages.primaryButton, out pri);
            d.TryGetFeatureValue(CommonUsages.secondaryButton, out sec);
            d.TryGetFeatureValue(CommonUsages.menuButton, out mnu);
            if (!d.TryGetFeatureValue(CommonUsages.primary2DAxis, out st))
                d.TryGetFeatureValue(CommonUsages.secondary2DAxis, out st);
            Vector2 actionStick;
            if (XRIInteractionIntegration.TryReadStick(h.node == XRNode.LeftHand, out actionStick))
                st = actionStick;
        }
        h.triggerDown = trig && !h.trigger; h.trigger = trig;
        h.gripDown = grp && !h.grip; h.grip = grp;
        h.primaryDown = pri && !h.primary; h.primary = pri;
        h.secondaryDown = sec && !h.secondary; h.secondary = sec;
        h.menuDown = mnu && !h.menu; h.menu = mnu;
        h.stick = st;
    }

    public Ray GetRay(HandState h)
    {
        return new Ray(h.t.position, h.t.rotation * Quaternion.Euler(rayPitch, 0, 0) * Vector3.forward);
    }

    public void SetLine(HandState h, Vector3 end, Color c)
    {
        if (h.line == null) return;
        h.line.SetPosition(0, h.t.position);
        h.line.SetPosition(1, end);
        h.line.startColor = c; h.line.endColor = new Color(c.r, c.g, c.b, 0.2f);
    }
}
