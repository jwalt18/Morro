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
    public float maxFallSpeed = 30f;   // terminal velocity, so long falls don't get absurdly fast

    [Header("Sound")]
    public AudioClip jumpSound;        // empty = Resources/SFX/frog-croak
    [Range(0f, 1f)] public float jumpVolume = 0.5f;

    public Transform cameraPivot;   // drag the CameraPivot child here

    // Direction the player is pushing the stick/keys this frame (world space, flat). Read by PlayerAttack.
    public Vector3 MoveDirection { get; private set; }

    CharacterController cc;
    AudioSource voice;
    PlayerAttack attack;
    WallWalker wallWalk;
    float verticalVelocity;
    Vector2 moveInput;
    bool jumpQueued;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        attack = GetComponent<PlayerAttack>();   // null on a player without PlayerAttack, which is fine
        // Every frog can wall walk; add the component if the prefab doesn't have it yet
        if (!TryGetComponent(out wallWalk)) wallWalk = gameObject.AddComponent<WallWalker>();

        if (!jumpSound) jumpSound = Resources.Load<AudioClip>("SFX/frog-croak");
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0.5f;   // half 3D: your own croak stays clear, the other frog's sounds a bit off to the side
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
        MoveDirection = move;
        // Plant the feet during a swing, but only on the ground: stopping dead in mid-air made jump attacks
        // look glitchy (the frog hung still, then dropped). In the air the frog keeps 70% of its movement.
        if (attack && attack.IsAttacking) move = cc.isGrounded ? Vector3.zero : move * 0.7f;

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;   // stick to ground

        // Wall walking: next to an orange-spotted wall in the air -> no falling, a small pull onto the wall.
        // Jump while on the wall = let go (handled inside WallWalker), so the jump isn't used here.
        bool onWall = wallWalk.UpdateWall(cc.isGrounded, verticalVelocity, move, jumpQueued, out Vector3 wallPush);
        if (onWall)
        {
            verticalVelocity = 0f;
            jumpQueued = false;
            move += wallPush;
        }
        if (jumpQueued && cc.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (jumpSound)
            {
                voice.pitch = Random.Range(0.9f, 1.15f);   // small variation so repeated croaks don't sound robotic
                voice.PlayOneShot(jumpSound, jumpVolume);
            }
        }
        jumpQueued = false;

        if (!onWall) verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, -maxFallSpeed);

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
