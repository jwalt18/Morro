using UnityEngine;

// Frog wall walking (from the low-code prototype): next to a wall marked with WallWalkSurface
// (the orange spots), a frog in the air stops falling and can walk along the wall to cross gaps.
//
// How it works, step by step (PlayerMovement calls UpdateWall once per frame):
//   1. On the ground -> not wall walking.
//   2. In the air, falling (past the top of a jump) and a marked wall is within reach -> grab it.
//   3. While grabbed, PlayerMovement keeps vertical speed at 0, so the frog stays at that height.
//   4. Let go by pressing Jump, or by pushing away from the wall.
// Grabbing only on the way DOWN stops frogs from climbing a wall by jumping again and again.
[RequireComponent(typeof(CharacterController))]
public class WallWalker : MonoBehaviour
{
    public float reach = 0.6f;          // how far past the frog's own radius a wall can be
    public float stick = 0.3f;          // small pull toward the wall (x move speed) so the frog does not drift off it
    public float regrabDelay = 0.4f;    // after letting go, can't grab again for this long
    [Range(0f, 90f)] public float tilt = 55f;   // how far the model leans onto the wall (read by FrogAnimatorDriver)

    public bool Active { get; private set; }
    public Vector3 WallNormal { get; private set; }   // points from the wall toward the frog (flat)

    CharacterController cc;
    float noGrabUntil;
    readonly Collider[] hits = new Collider[16];

    void Awake() => cc = GetComponent<CharacterController>();

    // Returns true while wall walking. push = extra movement toward the wall (add it to the frog's move).
    public bool UpdateWall(bool grounded, float verticalVelocity, Vector3 move, bool jumpPressed, out Vector3 push)
    {
        push = Vector3.zero;
        if (grounded || Time.time < noGrabUntil) return Active = false;

        if (Active && jumpPressed) { LetGo(); return false; }       // jump = drop off the wall
        if (!Active && verticalVelocity > 0f) return false;          // still going up: wait for the top of the jump

        if (!FindWall(out Vector3 normal)) return Active = false;
        if (Vector3.Dot(move, normal) > 0.6f) { LetGo(); return false; }   // pushing away from the wall

        WallNormal = normal;
        push = -normal * stick;
        return Active = true;
    }

    void LetGo()
    {
        Active = false;
        noGrabUntil = Time.time + regrabDelay;
    }

    // Closest marked wall around the frog's middle.
    bool FindWall(out Vector3 normal)
    {
        normal = Vector3.zero;
        Vector3 c = cc.bounds.center;
        int n = Physics.OverlapSphereNonAlloc(c, cc.radius + reach, hits, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (!hits[i].GetComponentInParent<WallWalkSurface>()) continue;
            Vector3 away = c - hits[i].ClosestPoint(c);
            away.y = 0f;                                   // walls only, not floors
            float d = away.sqrMagnitude;
            if (d < 0.0001f || d >= best) continue;
            best = d;
            normal = away.normalized;
        }
        return best < float.MaxValue;
    }
}
