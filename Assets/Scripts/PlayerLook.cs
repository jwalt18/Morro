using UnityEngine;
using UnityEngine.InputSystem;

// Third-person orbit camera, one per player (works with split screen).
// Hierarchy:
//   Player        (PlayerInput, PlayerMovement, PlayerLook)
//     CameraPivot (empty at about head height; this script rotates it)
//       Camera    (local rotation 0,0,0; this script sets its distance)
//
// Mouse and stick need different math:
//   mouse delta = pixels moved THIS frame       -> already per frame, no deltaTime
//   stick       = how far it is tilted (-1..1)  -> a turning speed, so multiply by deltaTime
[RequireComponent(typeof(PlayerInput))]
public class PlayerLook : MonoBehaviour
{
    [Header("References")]
    public Transform cameraPivot;
    public Transform cam;

    [Header("Sensitivity")]
    public float mouseSensitivity = 0.15f;   // degrees per pixel of mouse movement
    public float stickSensitivity = 180f;    // degrees per second at full tilt
    public bool invertY = false;
    public float minPitch = -20f;            // how far up you can look
    public float maxPitch = 60f;             // how far down you can look

    [Header("Camera clipping")]
    public float distance = 6f;              // normal distance behind the pivot
    public float radius = 0.3f;              // camera "thickness" for wall checks
    public LayerMask obstacles = ~0;         // untick the Player layer here

    [Header("Near walls")]
    public float wallRise = 35f;             // squeezed against a wall: tilt up to this many extra degrees, so you see over the frog
    float rise;

    [Header("Control scheme name for mouse + keyboard")]
    public string mouseScheme = "Keyboard&Mouse";

    PlayerInput playerInput;
    CharacterController body;
    InputAction look, lookX, lookY;
    float yaw, pitch;

    void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        // FindAction returns null if the action doesn't exist, so LookX/LookY are optional.
        look  = playerInput.actions.FindAction("Look");
        lookX = playerInput.actions.FindAction("LookX");   // only for a controller whose stick shows up as two separate axes
        lookY = playerInput.actions.FindAction("LookY");
        yaw = cameraPivot.eulerAngles.y;
        body = GetComponent<CharacterController>();
        // A short near plane so a camera pressed close to a wall doesn't cut into it
        if (cam.TryGetComponent(out Camera c)) c.nearClipPlane = 0.05f;
    }

    void Start()
    {
        if (UsingMouse()) SetCursorLocked(true);
        // A level can ask for a different view (the maze: further back and higher)
        if (LevelCamera.Active)
        {
            distance = LevelCamera.Active.distance;
            minPitch = LevelCamera.Active.minPitch;
            maxPitch = LevelCamera.Active.maxPitch;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    bool UsingMouse() => playerInput.currentControlScheme == mouseScheme;

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // LateUpdate runs after movement, so the camera never lags a frame behind the frog.
    void LateUpdate()
    {
        // Paused: no turning. Mouse look isn't scaled by deltaTime, so timeScale = 0 alone wouldn't stop it.
        // (Esc now opens the pause menu, which frees and re-locks the cursor.)
        if (PauseMenu.IsPaused) return;

        // 1. Read input
        Vector2 input = look != null ? look.ReadValue<Vector2>() : Vector2.zero;
        if (lookX != null) input.x += lookX.ReadValue<float>();
        if (lookY != null) input.y += lookY.ReadValue<float>();

        Vector2 turn = UsingMouse() ? input * mouseSensitivity
                                    : input * stickSensitivity * Time.deltaTime;

        // 2. Rotate the pivot: yaw = left/right, pitch = up/down (clamped so it can't flip over)
        yaw   += turn.x;
        pitch += invertY ? turn.y : -turn.y;
        pitch  = Mathf.Clamp(pitch, minPitch, maxPitch);
        cameraPivot.rotation = Quaternion.Euler(Mathf.Min(pitch + rise, 85f), yaw, 0f);

        // 3. Clipping, in two casts. A cast that STARTS inside a wall can't see that wall, and when the frog
        //    presses against a wall (or walks on one) the pivot itself can end up inside it. So:
        //    a) frog's middle -> pivot: if a wall is in between, use the point just before it as the pivot
        //    b) that pivot -> backwards: the usual check behind the frog
        Vector3 origin = cameraPivot.position;
        if (body)
        {
            Vector3 mid = body.bounds.center;              // always inside the frog, never inside a wall
            Vector3 toPivot = origin - mid;
            if (toPivot.sqrMagnitude > 0.0001f &&
                Physics.SphereCast(mid, radius, toPivot.normalized, out RaycastHit near, toPivot.magnitude, obstacles, QueryTriggerInteraction.Ignore))
                origin = mid + toPivot.normalized * near.distance;
        }
        float d = distance;
        if (Physics.SphereCast(origin, radius, -cameraPivot.forward,
                               out RaycastHit hit, distance, obstacles, QueryTriggerInteraction.Ignore))
            d = hit.distance;
        cam.position = origin - cameraPivot.forward * d;

        // 4. Pushed in by a wall? Tilt up a little each frame instead of staring at the back of the frog's head.
        float squeeze = 1f - d / distance;               // 0 = free, 1 = camera on top of the frog
        rise = Mathf.MoveTowards(rise, squeeze > 0.3f ? wallRise * squeeze : 0f, 90f * Time.deltaTime);
    }
}
