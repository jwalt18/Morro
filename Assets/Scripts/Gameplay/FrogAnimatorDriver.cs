using UnityEngine;

// Goes on the frog MODEL (the child object that has the Animator), not the Player root.
// Reads how the parent CharacterController is actually moving, passes that to the
// Animator (Speed, Grounded), and turns the model to face the direction it moves.
// Rotating only the model keeps the camera (also a child of Player) from spinning.
[RequireComponent(typeof(Animator))]
public class FrogAnimatorDriver : MonoBehaviour
{
    public float turnSpeed = 720f;       // degrees per second
    public float groundedGrace = 0.1f;   // seconds off the ground before we count as "in the air"

    Animator anim;
    CharacterController cc;
    Knockback knockback;
    PlayerAttack attack;
    WallWalker wall;
    float airTime;
    float lean;                 // 0 = upright, 1 = fully leaned onto a wall
    Vector3 homePosition;       // model's normal spot under the Player

    // Hashing the parameter names once is faster than passing strings every frame.
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");

    void Awake()
    {
        anim = GetComponent<Animator>();
        cc = GetComponentInParent<CharacterController>();
        knockback = GetComponentInParent<Knockback>();
        attack = GetComponentInParent<PlayerAttack>();
        wall = GetComponentInParent<WallWalker>();   // PlayerMovement adds it in Awake, which runs before our Update
        homePosition = transform.localPosition;
    }

    void Update()
    {
        // cc.velocity = how fast the controller really moved last frame
        Vector3 v = cc.velocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);   // ignore up/down for run speed

        anim.SetFloat(SpeedHash, flat.magnitude);

        // isGrounded flickers for a frame on bumps and slopes; the grace timer
        // stops the jump animation from firing on every tiny step.
        if (!wall) wall = GetComponentInParent<WallWalker>();
        bool onWall = wall && wall.Active;
        airTime = cc.isGrounded || onWall ? 0f : airTime + Time.deltaTime;   // walking on a wall counts as grounded (run animation)
        anim.SetBool(GroundedHash, airTime < groundedGrace);

        // Face the movement direction, turning smoothly.
        // Being pushed (knockback) or mid-swing: keep facing where we are, don't turn toward the push.
        bool hold = (knockback && knockback.Active) || (attack && attack.IsAttacking);
        // Heading = which way the frog faces, with any wall lean taken out (forward stays level while leaning)
        Vector3 f = transform.forward; f.y = 0f;
        Quaternion heading = f.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(f) : Quaternion.identity;
        if (!hold && flat.sqrMagnitude > 0.01f)
            heading = Quaternion.RotateTowards(heading, Quaternion.LookRotation(flat), turnSpeed * Time.deltaTime);

        // On a wall: lean the frog's back away from the wall so its feet are on it, and shift it onto the wall
        lean = Mathf.MoveTowards(lean, onWall ? 1f : 0f, 5f * Time.deltaTime);
        Vector3 normal = wall ? wall.WallNormal : Vector3.zero;
        Quaternion tilt = lean > 0f && wall
            ? Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, normal, wall.tilt / 90f * lean))
            : Quaternion.identity;
        transform.rotation = tilt * heading;
        Vector3 shift = (-normal * cc.radius + Vector3.up * cc.height * 0.3f) * lean;
        transform.localPosition = homePosition + (transform.parent ? transform.parent.InverseTransformVector(shift) : shift);
    }
}
