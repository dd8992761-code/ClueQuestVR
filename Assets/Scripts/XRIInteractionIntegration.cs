using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>Attaches XRI to the project's existing tracked player and hand transforms.</summary>
public static class XRIInteractionIntegration
{
    static InputActionAsset actions;
    static XRInteractionManager manager;
    static readonly Dictionary<string, InputActionReference> references = new Dictionary<string, InputActionReference>();

    public static bool IsReady { get { return actions != null && manager != null; } }
    public static XRInteractionManager Manager { get { return manager; } }

    public static void Initialize(GameObject persistentRoot)
    {
        if (persistentRoot == null) return;
        if (manager == null) manager = Object.FindAnyObjectByType<XRInteractionManager>();
        if (manager == null) manager = persistentRoot.GetComponent<XRInteractionManager>();
        if (manager == null) manager = persistentRoot.AddComponent<XRInteractionManager>();

        if (actions == null) actions = Resources.Load<InputActionAsset>("ClueQuest XRI Default Input Actions");
        if (actions == null)
        {
            Debug.LogError("ClueQuest XRI Input Actions asset is missing from Resources.");
            return;
        }

        var inputManager = persistentRoot.GetComponent<InputActionManager>();
        if (inputManager == null) inputManager = persistentRoot.AddComponent<InputActionManager>();
        var assets = inputManager.actionAssets;
        if (assets == null) assets = new List<InputActionAsset>();
        if (!assets.Contains(actions)) assets.Add(actions);
        inputManager.actionAssets = assets;
        inputManager.EnableInput();
    }

    static InputActionReference ActionReference(string mapName, string actionName)
    {
        string key = mapName + "/" + actionName;
        InputActionReference cached;
        if (references.TryGetValue(key, out cached) && cached != null) return cached;
        if (actions == null) return null;
        var action = actions.FindAction(key, false);
        if (action == null) return null;
        cached = InputActionReference.Create(action);
        references[key] = cached;
        return cached;
    }



    static void SetButtonInput(XRBaseInputInteractor interactor, InputActionReference action)
    {
        var reader = interactor.selectInput;
        reader.inputSourceMode = XRInputButtonReader.InputSourceMode.InputActionReference;
        reader.inputActionReferencePerformed = action;
        interactor.selectInput = reader;
    }

    public static void ConfigureOrigin(Transform playerRoot, Transform trackingRoot, Camera camera)
    {
        if (playerRoot == null || trackingRoot == null || camera == null) return;
        var origin = playerRoot.GetComponent<XROrigin>();
        if (origin == null) origin = playerRoot.gameObject.AddComponent<XROrigin>();
        origin.Origin = playerRoot.gameObject;
        origin.Camera = camera;
        origin.CameraFloorOffsetObject = trackingRoot.gameObject;
        origin.CameraYOffset = 0f;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
    }

    public static void ConfigureHand(GameObject hand, bool isLeft)
    {
        if (hand == null || !IsReady) return;
        string interactionMap = "XRI " + (isLeft ? "Left" : "Right") + " Interaction";
        var select = ActionReference(interactionMap, "UI Press");
        var uiPress = ActionReference(interactionMap, "UI Press");

        var ray = hand.GetComponent<XRRayInteractor>();
        if (ray == null) ray = hand.AddComponent<XRRayInteractor>();
        ray.interactionManager = manager;
        ray.rayOriginTransform = hand.transform;
        ray.maxRaycastDistance = 8f;
        ray.enableUIInteraction = true;
        SetButtonInput(ray, select);
        var uiReader = ray.uiPressInput;
        uiReader.inputSourceMode = XRInputButtonReader.InputSourceMode.InputActionReference;
        uiReader.inputActionReferencePerformed = uiPress;
        ray.uiPressInput = uiReader;

        // The project already polls these poses and displays the tracked hand models.
        // XRI's direct interactor adds close-range selection without adding another rig.
        var body = hand.GetComponent<Rigidbody>();
        if (body == null) body = hand.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var overlap = hand.GetComponent<SphereCollider>();
        if (overlap == null) overlap = hand.AddComponent<SphereCollider>();
        overlap.isTrigger = true;
        overlap.radius = 0.11f;
        overlap.center = new Vector3(0f, 0f, 0.05f);

        var direct = hand.GetComponent<XRDirectInteractor>();
        if (direct == null) direct = hand.AddComponent<XRDirectInteractor>();
        direct.interactionManager = manager;
        direct.physicsLayerMask = ~0;
        SetButtonInput(direct, ActionReference(interactionMap, "Select"));

        if (ActionReference("XRI Left Locomotion", "Move") == null ||
            ActionReference("XRI Right Locomotion", "Turn") == null)
            Debug.LogWarning("XRI locomotion actions are missing; existing tracked-stick fallback remains active.");
    }

    public static bool TryReadStick(bool leftHand, out Vector2 value)
    {
        value = Vector2.zero;
        if (actions == null) return false;
        var action = actions.FindAction(leftHand ? "XRI Left Locomotion/Move" : "XRI Right Locomotion/Turn", false);
        if (action == null || !action.enabled) return false;
        value = action.ReadValue<Vector2>();
        return true;
    }

    public static void ConfigureCanvas(Canvas canvas, EventSystem eventSystem)
    {
        if (canvas == null || eventSystem == null || !IsReady) return;
        var graphic = canvas.GetComponent<GraphicRaycaster>();
        if (graphic != null) Object.Destroy(graphic);
        if (canvas.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        var oldModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (oldModule != null)
        {
            oldModule.enabled = false;
            Object.Destroy(oldModule);
        }
        var module = eventSystem.GetComponent<XRUIInputModule>();
        if (module == null) module = eventSystem.gameObject.AddComponent<XRUIInputModule>();
        module.enableXRInput = true;
        module.enableMouseInput = false;
    }

    public static void RegisterSceneInteractables()
    {
        if (!IsReady) return;
        foreach (var target in Object.FindObjectsByType<Interactable>())
            EnsureInteractable(target);
    }

    public static void EnsureInteractable(Interactable target)
    {
        if (!IsReady || target == null || target.GetComponent<Collider>() == null &&
            target.GetComponentInChildren<Collider>(true) == null) return;
        var interactable = target.GetComponent<XRSimpleInteractable>();
        if (interactable == null) interactable = target.gameObject.AddComponent<XRSimpleInteractable>();
        interactable.interactionManager = manager;
        foreach (var collider in target.GetComponentsInChildren<Collider>(true))
            if (collider != null && !collider.isTrigger && !interactable.colliders.Contains(collider))
                interactable.colliders.Add(collider);

        var adapter = target.GetComponent<XRIInteractableAdapter>();
        if (adapter == null) adapter = target.gameObject.AddComponent<XRIInteractableAdapter>();
        adapter.Bind(target, interactable);
    }

    public static bool IsInteractableRegistered(Interactable target)
    {
        return target != null && target.GetComponent<XRIInteractableAdapter>() != null;
    }

    public static bool IsXriUiActive
    {
        get
        {
            var current = EventSystem.current;
            var module = current != null ? current.GetComponent<XRUIInputModule>() : null;
            return module != null && module.isActiveAndEnabled;
        }
    }
}