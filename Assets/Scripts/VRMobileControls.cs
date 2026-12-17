using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Android touch controls shown when OpenXR is active but no tracked controllers are connected.
/// Supplies movement, turning, gaze-select input, and keeps the project's existing CharacterController.
/// </summary>
public sealed class VRMobileControls : MonoBehaviour
{
    PlayerController player;
    Canvas canvas;
    RectTransform joystick, knob, turnLeftRect, turnRightRect, selectRect;
    Image turnLeftImage, turnRightImage;
    Vector2 move;
    float turn;
    float startupTime;
    bool visible, selectPressed;

    public Vector2 Move { get { return visible ? move : Vector2.zero; } }
    public float Turn { get { return visible ? turn : 0f; } }
    public bool Visible { get { return visible; } }
    public bool SelectPressed { get { return visible && selectPressed; } }

    public void Initialize(PlayerController owner)
    {
        player = owner;
        startupTime = Time.unscaledTime;
        if (Application.isMobilePlatform && player != null && player.vr != null) BuildControls();
    }

    void BuildControls()
    {
        GameObject canvasObject = new GameObject("Android VR Touch Controls");
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = player.cam;
        canvas.planeDistance = 0.8f;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform root = (RectTransform)canvas.transform;
        root.sizeDelta = new Vector2(1280f, 720f);

        joystick = MakeCircle(root, "Movement Joystick", new Vector2(0.16f, 0.19f), new Vector2(190f, 190f),
            new Color(0.04f, 0.08f, 0.13f, 0.52f));
        knob = MakeCircle(joystick, "Joystick Knob", new Vector2(0.5f, 0.5f), new Vector2(76f, 76f),
            new Color(0.25f, 0.72f, 0.85f, 0.82f));
        UIKit.Label(joystick, "MOVE", 18, UIKit.Cream, TextAnchor.MiddleCenter, Vector2.zero,
            new Vector2(100f, 30f), FontStyle.Bold).raycastTarget = false;

        turnLeftRect = MakeButton(root, "Turn Left", new Vector2(0.75f, 0.19f), "TURN  ◀", out turnLeftImage);
        turnRightRect = MakeButton(root, "Turn Right", new Vector2(0.91f, 0.19f), "TURN  ▶", out turnRightImage);
        selectRect = MakeButton(root, "Gaze Select", new Vector2(0.50f, 0.19f), "SELECT", out _);
        UIKit.Label(root, "LOOK AT AN OBJECT, THEN TAP SELECT", 18, UIKit.Cream, TextAnchor.MiddleCenter,
            new Vector2(0f, -306f), new Vector2(440f, 32f), FontStyle.Bold).raycastTarget = false;
    }

    void Update()
    {
        if (player == null || player.vr == null || !Application.isMobilePlatform || canvas == null) return;

        bool controllerConnected = player.vr.left.connected || player.vr.right.connected;
        visible = !controllerConnected && Time.unscaledTime - startupTime > 0.7f;
        canvas.enabled = visible;
        if (!visible) { move = Vector2.zero; turn = 0f; selectPressed = false; return; }

        move = Vector2.zero;
        turn = 0f;
        selectPressed = false;
        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (!touch.press.isPressed) continue;
                Vector2 screenPosition = touch.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(joystick, screenPosition, player.cam))
                {
                    Vector2 local;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystick, screenPosition, player.cam, out local))
                    {
                        Vector2 radius = joystick.rect.size * 0.5f;
                        move = new Vector2(local.x / Mathf.Max(1f, radius.x), local.y / Mathf.Max(1f, radius.y));
                        move = Vector2.ClampMagnitude(move, 1f);
                    }
                }
                if (RectTransformUtility.RectangleContainsScreenPoint(turnLeftRect, screenPosition, player.cam)) turn -= 1f;
                if (RectTransformUtility.RectangleContainsScreenPoint(turnRightRect, screenPosition, player.cam)) turn += 1f;
                if (touch.press.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(selectRect, screenPosition, player.cam))
                    selectPressed = true;
            }
        }

        knob.anchoredPosition = move * 46f;
        turn = Mathf.Clamp(turn, -1f, 1f);
        if (turnLeftImage != null) turnLeftImage.color = turn < 0f ? new Color(0.15f, 0.68f, 0.78f, 0.9f) : new Color(0.08f, 0.12f, 0.18f, 0.62f);
        if (turnRightImage != null) turnRightImage.color = turn > 0f ? new Color(0.15f, 0.68f, 0.78f, 0.9f) : new Color(0.08f, 0.12f, 0.18f, 0.62f);
    }

    static RectTransform MakeCircle(Transform parent, string objectName, Vector2 anchor, Vector2 size, Color color)
    {
        RectTransform rect = UIKit.NewRect(objectName, parent);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static RectTransform MakeButton(Transform parent, string objectName, Vector2 anchor, string text, out Image image)
    {
        RectTransform rect = UIKit.NewRect(objectName, parent);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(128f, 92f);
        rect.anchoredPosition = Vector2.zero;
        image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.12f, 0.18f, 0.62f);
        image.raycastTarget = false;
        UIKit.Label(rect, text, 18, UIKit.Cream, TextAnchor.MiddleCenter, Vector2.zero,
            new Vector2(124f, 88f), FontStyle.Bold).raycastTarget = false;
        return rect;
    }
}