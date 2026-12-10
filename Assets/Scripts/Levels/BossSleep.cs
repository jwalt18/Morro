using UnityEngine;

// Keeps a boss completely still (no chasing, no attacks, no summons) until Wake() is called,
// usually by a ZoneTrigger at its arena entrance. Enemy detection is distance-only and goes through walls,
// so without this the Giant Wasp started fighting before its gate was even open.
public class BossSleep : MonoBehaviour
{
    public Behaviour[] keepOffUntilAwake;     // e.g. EnemyBrain, LeapAttack, BossBrood (filled in by the builder)
    public bool IsAwake { get; private set; }

    void Start()
    {
        foreach (var b in keepOffUntilAwake) if (b) b.enabled = false;
        if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) && agent.isOnNavMesh) agent.isStopped = true;
    }

    public void Wake()
    {
        if (IsAwake) return;
        IsAwake = true;
        foreach (var b in keepOffUntilAwake) if (b) b.enabled = true;
        if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) && agent.isOnNavMesh) agent.isStopped = false;
    }
}
