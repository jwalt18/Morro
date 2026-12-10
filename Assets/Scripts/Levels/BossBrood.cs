using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The Spider Queen's weakness (made easier after playtest III):
//   - she calls a wave of `waveSize` spiders when none of hers are alive (every `interval` seconds at most)
//   - each time one of them dies she is STUNNED for `stunTime` seconds: free hits
//   - when the whole wave is dead she loses `waveDamage` (30%) of her max health
[RequireComponent(typeof(Health))]
public class BossBrood : MonoBehaviour
{
    public GameObject minion;
    public int waveSize = 3;
    public float interval = 12f;
    public float spawnRadius = 7f;
    public float stunTime = 1.5f;
    [Range(0f, 1f)] public float waveDamage = 0.3f;

    Health health;
    EnemyBrain brain;
    NavMeshAgent agent;
    readonly List<Health> wave = new List<Health>();
    float nextWave;
    int deadThisWave;
    Coroutine stun;

    void Awake()
    {
        health = GetComponent<Health>();
        brain = GetComponent<EnemyBrain>();
        agent = GetComponent<NavMeshAgent>();
    }

    void OnEnable() => nextWave = Time.time + 3f;

    void Update()
    {
        if (health.IsDead || !minion) return;
        // count newly dead minions
        for (int i = wave.Count - 1; i >= 0; i--)
        {
            if (wave[i] && !wave[i].IsDead) continue;
            wave.RemoveAt(i);
            deadThisWave++;
            if (stun != null) StopCoroutine(stun);
            stun = StartCoroutine(Stun());
            if (deadThisWave >= waveSize)
            {
                deadThisWave = 0;
                int hit = Mathf.CeilToInt(health.maxHealth * waveDamage);
                health.TakeDamage(hit);
                ScreenMessage.Show("The Spider Queen shrieks! Her brood is gone.", 3f);
                Sfx.Play("impactPunch_heavy", transform.position, 1f);
            }
        }
        if (wave.Count == 0 && deadThisWave == 0 && Time.time >= nextWave) SpawnWave();
    }

    void SpawnWave()
    {
        nextWave = Time.time + interval;
        for (int i = 0; i < waveSize; i++)
        {
            Vector3 p = transform.position + Random.insideUnitSphere * spawnRadius;
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, spawnRadius, NavMesh.AllAreas)) continue;
            var go = Instantiate(minion, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            if (go.TryGetComponent(out Health h)) wave.Add(h);
        }
        if (wave.Count > 0) ScreenMessage.Show("The Spider Queen calls her brood!", 2.5f);
    }

    IEnumerator Stun()
    {
        if (brain) brain.enabled = false;
        if (agent && agent.isOnNavMesh) agent.isStopped = true;
        Sfx.Play("impactSoft_heavy", transform.position, 0.8f);
        yield return new WaitForSeconds(stunTime);
        if (!health.IsDead)
        {
            if (brain) brain.enabled = true;
            if (agent && agent.isOnNavMesh) agent.isStopped = false;
        }
        stun = null;
    }
}
