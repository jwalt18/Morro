using UnityEngine;
using UnityEngine.InputSystem;

// REPLACES the old PlayerMovement. Same move/jump/gravity math, but input now comes
// from a PlayerInput component (Behavior = Send Messages), so each player reads only
// their own device: one on keyboard, one on a gamepad.
//
// PlayerInput calls OnMove / OnJump automatically, because the methods are named
// "On" + the action name in the Input Actions asset (Move, Jump).
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float gravity = -20f;
    public float jumpHeight = 3f;

    public Transform cameraPivot;   // drag the CameraPivot child here

    CharacterController cc;
    PlayerAttack attack;
    float verticalVelocity;
    Vector2 moveInput;
    bool jumpQueued;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        attack = GetComponent<PlayerAttack>();   // null on a player without PlayerAttack, which is fine
    }

    // Called by PlayerInput when the Move action changes (and with zero when released).
    void OnMove(InputValue value) => moveInput = value.Get<Vector2>();

    // Called by PlayerInput when Jump is pressed.
    void OnJump(InputValue value)
    {
        if (value.isPressed && !PauseMenu.IsPaused) jumpQueued = true;   // no jump queued from menu presses
    }

    void Update()
    {
        Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);
        if (cameraPivot)
        {
            // Flatten the camera's directions so looking down doesn't slow you down
            Vector3 fwd = cameraPivot.forward;  fwd.y = 0f;  fwd.Normalize();
            Vector3 right = cameraPivot.right;  right.y = 0f;  right.Normalize();
            move = fwd * moveInput.y + right * moveInput.x;
        }
        move = Vector3.ClampMagnitude(move, 1f);   // diagonals no faster than straight
        if (attack && attack.IsAttacking) move = Vector3.zero;   // plant feet during the swing

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;   // stick to ground
        if (jumpQueued && cc.isGrounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        jumpQueued = false;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;
        cc.Move(velocity * Time.deltaTime);
    }

    // Safe way to move a CharacterController instantly (spawns, respawns).
    public void Teleport(Vector3 position)
    {
        // May be called before Awake (PlayerInputManager announces the join from
        // PlayerInput's OnEnable, which can run before this script's Awake).
        if (cc == null) cc = GetComponent<CharacterController>();
        cc.enabled = false;            // CharacterController overrides transform.position while enabled
        transform.position = position;
        cc.enabled = true;
        verticalVelocity = 0f;
    }
}
