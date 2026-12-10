using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Spawns an enemy prefab every few seconds, keeping at most `maxAlive` of them alive.
// Two uses:
//   - a nest: placed in the level, starts when a frog comes within `activateRadius`
//   - a boss's summons: put on the boss (`owner` = its Health); stops for good when the boss dies
public class EnemySpawner : MonoBehaviour
{
    public GameObject prefab;
    public float interval = 15f;
    public int maxAlive = 3;
    public float spawnRadius = 6f;          // random spot this far around the spawner (on the NavMesh)
    public float activateRadius = 30f;      // 0 = always active
    public Health owner;                    // optional: stop when this dies (a boss)
    public bool startEnabled = true;        // a boss can turn its summons on later (e.g. phase 2)

    readonly List<Health> alive = new List<Health>();
    float next;

    void Start()
    {
        enabled = startEnabled;
        next = Time.time + interval * 0.5f;
    }

    void Update()
    {
        if (!prefab || (owner && owner.IsDead)) return;
        alive.RemoveAll(h => !h || h.IsDead);
        if (activateRadius > 0f && !FrogWithin(activateRadius)) return;
        if (Time.time < next || alive.Count >= maxAlive) return;
        next = Time.time + interval;
        Spawn();
    }

    void Spawn()
    {
        Vector3 p = transform.position + Random.insideUnitSphere * spawnRadius;
        if (!NavMesh.SamplePosition(p, out NavMeshHit hit, spawnRadius + 2f, NavMesh.AllAreas)) return;
        var go = Instantiate(prefab, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
        if (go.TryGetComponent(out Health h)) alive.Add(h);
        Sfx.Play("impactSoft_medium", hit.position, 0.6f);
    }

    bool FrogWithin(float r)
    {
        foreach (var p in UnityEngine.InputSystem.PlayerInput.all)
            if ((p.transform.position - transform.position).sqrMagnitude < r * r) return true;
        return false;
    }
}
