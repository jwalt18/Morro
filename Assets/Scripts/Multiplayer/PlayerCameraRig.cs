using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCameraRig : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform followTarget;     // e.g. Player root or character mesh
    [SerializeField] private Transform cameraTransform;    // Child Camera transform under CameraPivot

    [Header("Orbit Settings")]
    [SerializeField] private float followDistance = 5f;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float stickSensitivity = 180f;
    [SerializeField] private float minPitch = -75f;
    [SerializeField] private float maxPitch = 75f;
    [SerializeField] private bool invertY = false;

    private Vector2 lookInput;
    private bool isPointerDelta;
    private float yaw;
    private float pitch = 15f;

    private void Awake()
    {
        if (followTarget == null)
            followTarget = transform.root;

        if (cameraTransform == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }

        AlignToTarget();
    }

    // Call this from a script on the Player root if PlayerInput uses Send Messages.
    public void SetLookInput(Vector2 input, bool fromPointer = false)
    {
        lookInput = input;
        isPointerDelta = fromPointer;
    }

    // Called automatically by PlayerInput when Behavior = Broadcast Messages (or Send Messages on same object).
    private void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
        isPointerDelta = Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.0001f;
    }

    public void AlignToTarget()
    {
        if (followTarget == null) return;
        yaw = followTarget.eulerAngles.y;
        transform.position = followTarget.position + targetOffset;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        UpdateCameraOffset();
    }

    private void LateUpdate()
    {
        if (followTarget == null) return;

        float ySign = invertY ? 1f : -1f;
        float scale = isPointerDelta ? mouseSensitivity : stickSensitivity * Time.deltaTime;

        yaw += lookInput.x * scale;
        pitch = Mathf.Clamp(pitch + lookInput.y * ySign * scale, minPitch, maxPitch);

        transform.position = followTarget.position + targetOffset;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        UpdateCameraOffset();
    }

    private void UpdateCameraOffset()
    {
        if (cameraTransform == null) return;
        cameraTransform.localPosition = new Vector3(0f, 0f, -followDistance);
        cameraTransform.localRotation = Quaternion.identity;
    }
}