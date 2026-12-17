using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Existing first-person CharacterController. Input System desktop controls and the existing custom OpenXR rig.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Current { get; private set; }
    public Camera cam;
    public VRRig vr;
    public VRMobileControls mobileControls;
    public bool canMove = true, canLook = true;
    public float walkSpeed = 2.6f, sprintSpeed = 4.4f, gravity = -14f;

    CharacterController cc;
    float yaw, pitch, velY, stepAcc;
    bool turnLatch;

    GameManager G { get { return GameManager.Instance; } }
    float MoveSpeed { get { return G != null && G.Saves != null && G.Saves.Data.movementSpeed > 0.1f ? G.Saves.Data.movementSpeed : walkSpeed; } }

    void Awake() { Current = this; cc = GetComponent<CharacterController>(); }
    void OnDestroy() { if (Current == this) Current = null; }

    public static PlayerController Create(Vector3 pos, float yawDeg, bool vrMode, bool movement)
    {
        var root = new GameObject("Player");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.7f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.85f, 0); cc.stepOffset = 0.3f; cc.skinWidth = 0.03f;
        var pc = root.AddComponent<PlayerController>();
        pc.yaw = yawDeg; pc.canMove = movement; pc.canLook = movement;

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        camGO.AddComponent<AudioListener>();
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.02f, 0.04f);
        pc.cam = cam;

                if (vrMode)
        {
            var tracking = new GameObject("TrackingRoot").transform;
            tracking.SetParent(root.transform, false);
            camGO.transform.SetParent(tracking, false);
            pc.vr = tracking.gameObject.AddComponent<VRRig>();
            pc.vr.Init(tracking, camGO.transform);

            // Reuse the existing player, tracking root, camera, and tracked hand transforms.
            XRIInteractionIntegration.ConfigureOrigin(root.transform, tracking, cam);
            XRIInteractionIntegration.ConfigureHand(pc.vr.left.t.gameObject, true);
            XRIInteractionIntegration.ConfigureHand(pc.vr.right.t.gameObject, false);
            XRIInteractionIntegration.RegisterSceneInteractables();

            pc.mobileControls = root.AddComponent<VRMobileControls>();
            pc.mobileControls.Initialize(pc);
        }
        else
        {
            cam.fieldOfView = 72f;
            camGO.transform.SetParent(root.transform, false);
            camGO.transform.localPosition = new Vector3(0, 1.62f, 0);
        }
        return pc;
    }

    static bool Pressed(Key key) { return Keyboard.current != null && Keyboard.current[key].isPressed; }

    void Update()
    {
        if (G == null || G.Saves == null) return;
        bool blocked = G.UIBlocking;
        Vector3 move = Vector3.zero;
        Keyboard keyboard = Keyboard.current;

        if (vr == null)
        {
            if (!blocked && canLook && keyboard != null && Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                float sens = G.Saves.Data.sensitivity * 0.12f;
                Vector2 md = Mouse.current.delta.ReadValue();
                yaw += md.x * sens;
                float my = md.y * sens;
                pitch += G.Saves.Data.invertY ? my : -my;
                pitch = Mathf.Clamp(pitch, -80f, 80f);
            }
            if (canLook)
            {
                transform.rotation = Quaternion.Euler(0, yaw, 0);
                cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            if (!blocked && canMove && keyboard != null)
            {
                float x = (Pressed(Key.D) ? 1f : 0f) - (Pressed(Key.A) ? 1f : 0f);
                float z = (Pressed(Key.W) || Pressed(Key.UpArrow) ? 1f : 0f) - (Pressed(Key.S) || Pressed(Key.DownArrow) ? 1f : 0f);
                Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f);
                float speed = Pressed(Key.LeftShift) || Pressed(Key.RightShift) ? sprintSpeed : MoveSpeed;
                move = transform.TransformDirection(input) * speed;
                if (Pressed(Key.LeftArrow)) yaw -= 100f * Time.deltaTime;
                if (Pressed(Key.RightArrow)) yaw += 100f * Time.deltaTime;
            }
        }
        else
        {
            if (!blocked && canMove)
            {
                Vector2 st = vr.left.stick;
                bool hasController = vr.left.connected || vr.right.connected;
                if (!hasController && mobileControls != null && mobileControls.Visible) st = mobileControls.Move;
                if (st.magnitude < 0.15f) st = Vector2.zero;
                Vector3 f = cam.transform.forward; f.y = 0; f.Normalize();
                Vector3 r = cam.transform.right; r.y = 0; r.Normalize();
                move = (f * st.y + r * st.x) * MoveSpeed;

                float tx = hasController ? vr.right.stick.x : (mobileControls != null ? mobileControls.Turn : 0f);
                if (G.Saves.Data.snapTurn)
                {
                    if (Mathf.Abs(tx) > 0.7f && !turnLatch) { turnLatch = true; transform.RotateAround(cam.transform.position, Vector3.up, Mathf.Sign(tx) * 45f); }
                    else if (Mathf.Abs(tx) < 0.3f) turnLatch = false;
                }
                else if (Mathf.Abs(tx) > 0.2f) transform.RotateAround(cam.transform.position, Vector3.up, tx * 100f * Time.deltaTime);
            }
        }

        if (cc.isGrounded && velY < 0f) velY = -2f;
        velY += gravity * Time.deltaTime;
        cc.Move((move + Vector3.up * velY) * Time.deltaTime);

        Vector3 flat = new Vector3(move.x, 0, move.z);
        if (flat.sqrMagnitude > 0.01f && cc.isGrounded)
        {
            stepAcc += flat.magnitude * Time.deltaTime;
            if (stepAcc > 0.75f) { stepAcc = 0f; G.Audio.Step(); }
        }
    }
}