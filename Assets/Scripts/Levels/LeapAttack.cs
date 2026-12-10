using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// The wasp boss's special move, added next to EnemyBrain:
//   1. STOP and crouch for `windup` seconds while a red circle marks where it will land  <- the players' cue
//   2. LEAP in an arc to that spot
//   3. LAND: everyone inside the circle takes damage and is knocked back
// EnemyBrain is switched off during the leap and switched back on after.
[RequireComponent(typeof(EnemyBrain), typeof(NavMeshAgent), typeof(Health))]
public class LeapAttack : MonoBehaviour
{
    public float cooldown = 7f;
    public float minDistance = 7f, maxDistance = 22f;   // only leaps at frogs in this distance band
    public float windup = 1.1f;
    public float airTime = 0.7f;
    public float arcHeight = 6f;
    public float radius = 4f;
    public int damage = 6;
    public float knockback = 5f;
    public Transform model;                              // squashed during the crouch

    EnemyBrain brain;
    NavMeshAgent agent;
    Health health;
    float next;
    bool leaping;
    GameObject marker;

    void Awake()
    {
        brain = GetComponent<EnemyBrain>();
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        next = Time.time + cooldown;
        marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(marker.GetComponent<Collider>());
        marker.name = "Leap Marker";
        marker.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
        marker.GetComponent<Renderer>().material.color = new Color(0.85f, 0.15f, 0.1f);
        marker.SetActive(false);
    }

    void OnDestroy() { if (marker) Destroy(marker); }

    void Update()
    {
        if (leaping || health.IsDead || Time.time < next) return;
        Transform target = Nearest(out float d);
        if (!target || d < minDistance || d > maxDistance) return;
        StartCoroutine(Leap(target.position));
    }

    IEnumerator Leap(Vector3 landing)
    {
        leaping = true;
        brain.enabled = false;
        agent.isStopped = true;

        // 1. Crouch + marker
        if (NavMesh.SamplePosition(landing, out NavMeshHit hit, 4f, NavMesh.AllAreas)) landing = hit.position;
        marker.transform.position = landing + Vector3.up * 0.05f;
        marker.SetActive(true);
        Vector3 scale = model ? model.localScale : Vector3.one;
        Vector3 dir = landing - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
        for (float t = 0; t < windup; t += Time.deltaTime)
        {
            if (model) model.localScale = Vector3.Scale(scale, new Vector3(1.1f, 1f - 0.25f * (t / windup), 1.1f));
            yield return null;
        }
        if (model) model.localScale = scale;

        // 2. Arc
        agent.enabled = false;
        Vector3 start = transform.position;
        for (float t = 0; t < airTime; t += Time.deltaTime)
        {
            float k = t / airTime;
            transform.position = Vector3.Lerp(start, landing, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arcHeight;
            yield return null;
        }
        transform.position = landing;

        // 3. Land
        marker.SetActive(false);
        Sfx.Play("impactPunch_heavy", landing, 1f);
        foreach (var p in PlayerInput.all)
            if ((p.transform.position - landing).sqrMagnitude < radius * radius)
            {
                if (p.TryGetComponent(out Health h)) h.TakeDamage(damage);
                if (p.TryGetComponent(out Knockback kb)) kb.Push(landing, knockback);
            }
        agent.enabled = true;
        agent.Warp(landing);
        if (!health.IsDead) brain.enabled = true;
        next = Time.time + cooldown;
        leaping = false;
    }

    Transform Nearest(out float dist)
    {
        Transform best = null; dist = float.MaxValue;
        foreach (var p in PlayerInput.all)
        {
            if (p.TryGetComponent(out Health h) && h.IsDead) continue;
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d < dist) { dist = d; best = p.transform; }
        }
        return best;
    }
}
