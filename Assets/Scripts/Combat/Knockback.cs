using UnityEngine;
using UnityEngine.AI;

// On the Player root AND each enemy root (same object as Health).
// Push() slides this character away from a point for a short time.
// Uses the CharacterController (players) or NavMeshAgent (enemies), so it can't go through walls.
public class Knockback : MonoBehaviour
{
    public float resistance = 1f;     // 2 = heavy (half the distance), 0.5 = light (double)
    public float duration = 0.15f;    // seconds the slide lasts

    CharacterController cc;
    NavMeshAgent agent;
    Vector3 velocity;
    float timeLeft;

    public bool Active => timeLeft > 0f;   // EnemyBrain waits while this is true

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
    }

    // from = where the hit came from; distance = how far (in metres) to slide
    public void Push(Vector3 from, float distance)
    {
        Vector3 dir = transform.position - from;
        dir.y = 0f;                                        // never push up or down
        if (dir.sqrMagnitude < 0.0001f) dir = -transform.forward;
        velocity = dir.normalized * (distance / Mathf.Max(0.01f, resistance) / duration);
        timeLeft = duration;
    }

    void Update()
    {
        if (timeLeft <= 0f) return;
        float dt = Mathf.Min(Time.deltaTime, timeLeft);    // paused game: deltaTime is 0, so it waits
        timeLeft -= dt;
        Vector3 step = velocity * dt;

        if (cc && cc.enabled) cc.Move(step);
        else if (agent && agent.enabled && agent.isOnNavMesh) agent.Move(step);
    }
}
