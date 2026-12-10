using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// The enemy state machine. One script for all three enemies; which states get used
// comes from the EnemyStats asset:
//   Gecko : Idle -> Patrol -> Chase -> Attack            (idleToPatrolDelay > 0)
//   Spider: Idle(ambush) -> Chase -> Attack -> Return    (returnToSpawn = true)
//   Snake : Idle -> Chase -> Hiss -> Attack              (hissDuration > 0)
//   All   : any state -> Dead when health reaches 0
// Rules from the spec: targets the NEAREST living player; detection is by distance only.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class EnemyBrain : MonoBehaviour
{
    public enum State { Idle, Patrol, Chase, Hiss, Attack, Return, Dead }

    [Header("Data")]
    public EnemyStats stats;

    [Header("Optional")]
    public Transform[] patrolPoints;           // Gecko route; empty = wander near spawn
    public Animator animator;                  // auto-found on a child if left empty
    public UnityEngine.Events.UnityEvent onHiss;   // warning cue without an animation (sound, particles)

    [Header("Debug (read only)")]
    [SerializeField] State state = State.Idle; // visible in the Inspector while playing

    NavMeshAgent agent;
    Health health;
    Knockback knockback;
    Transform target;                          // nearest player this frame (or null)
    Vector3 spawnPoint;
    float stateTimer;                          // seconds spent in the current state
    float lastAttackTime = -999f;
    bool damageDealt;                          // so one attack hits only once
    int patrolIndex;
    HashSet<string> animParams;

    // ---------------- setup ----------------

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        knockback = GetComponent<Knockback>();
        if (!animator) animator = GetComponentInChildren<Animator>();

        // Data -> components
        health.SetMaxHealth(stats.maxHealth);
        agent.speed = stats.moveSpeed;
        agent.stoppingDistance = stats.attackRange * 0.8f;   // stop just inside attack range

        spawnPoint = transform.position;
        CacheAnimatorParameters();
    }

    void OnEnable()  => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    void OnDied() => ChangeState(State.Dead);

    // ---------------- main loop ----------------

    void Update()
    {
        if (state == State.Dead) return;
        if (knockback && knockback.Active) return;   // let the push finish before chasing again

        stateTimer += Time.deltaTime;
        target = FindNearestPlayer();
        SetAnimFloat("Speed", agent.velocity.magnitude);

        switch (state)
        {
            case State.Idle:   UpdateIdle();   break;
            case State.Patrol: UpdatePatrol(); break;
            case State.Chase:  UpdateChase();  break;
            case State.Hiss:   UpdateHiss();   break;
            case State.Attack: UpdateAttack(); break;
            case State.Return: UpdateReturn(); break;
        }
    }

    // ---------------- states ----------------

    void UpdateIdle()
    {
        agent.isStopped = true;

        if (CanStartAttack())                 ChangeState(AttackOrHiss());   // player enters attack range
        else if (InRange(stats.detectRange))  ChangeState(State.Chase);      // player enters detect range
        else if (stats.idleToPatrolDelay > 0f && stateTimer >= stats.idleToPatrolDelay)
                                              ChangeState(State.Patrol);     // Gecko: 3 sec
    }

    void UpdatePatrol()
    {
        if (InRange(stats.detectRange)) { ChangeState(State.Chase); return; }

        agent.isStopped = false;
        if (!agent.pathPending && agent.remainingDistance <= 0.5f)
            agent.SetDestination(NextPatrolPoint());
    }

    void UpdateChase()
    {
        if (!InRange(stats.detectRange))      // player leaves detect range
        {
            ChangeState(stats.returnToSpawn ? State.Return : State.Idle);
            return;
        }

        if (InRange(stats.attackRange))
        {
            if (CanStartAttack()) { ChangeState(AttackOrHiss()); return; }
            // In range but on cooldown: hold position and keep facing the player.
            agent.isStopped = true;
            FaceTarget();
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(target.position);
    }

    void UpdateHiss()                         // Snake's telegraph: stand still, face, then strike
    {
        agent.isStopped = true;
        FaceTarget();
        if (stateTimer >= stats.hissDuration) ChangeState(State.Attack);
    }

    void UpdateAttack()
    {
        agent.isStopped = true;
        FaceTarget();

        // Damage lands once, partway through the animation, only if the player is still close.
        if (!damageDealt && stateTimer >= stats.attackWindup)
        {
            damageDealt = true;
            if (target && InRange(stats.attackRange * 1.25f))   // small grace margin
            {
                var h = target.GetComponent<Health>();
                if (h)
                {
                    int before = h.Current;
                    h.TakeDamage(stats.damage);
                    if (h.Current < before)
                    {
                        { if (target.TryGetComponent(out Knockback c_)) c_.Push(transform.position, stats.knockback); }
                        Sfx.Play("impactSoft_heavy", target.position);   // the frog getting hit
                    }
                }
            }
        }

        if (stateTimer >= stats.attackDuration) ChangeState(State.Chase);   // after attack ends
    }

    void UpdateReturn()                       // Spider walks back to its ambush spot
    {
        if (InRange(stats.detectRange)) { ChangeState(State.Chase); return; }

        agent.isStopped = false;
        agent.SetDestination(spawnPoint);
        if (!agent.pathPending && agent.remainingDistance <= 0.3f)
            ChangeState(State.Idle);          // reached spot -> back in ambush
    }

    // ---------------- transitions ----------------

    // EVERY state change goes through here, so entry actions live in one place.
    void ChangeState(State next)
    {
        state = next;
        stateTimer = 0f;

        switch (next)
        {
            case State.Hiss:
                SetAnimTrigger("Hiss");
                if (stats.hissSound) PlayHiss();
                onHiss.Invoke();
                break;

            case State.Attack:
                lastAttackTime = Time.time;   // cooldown starts when the attack starts
                damageDealt = false;
                SetAnimTrigger("Attack");
                break;

            case State.Patrol:
                agent.SetDestination(NextPatrolPoint());
                break;

            case State.Dead:
                agent.isStopped = true;
                agent.enabled = false;        // stop all movement
                foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
                SetAnimTrigger("Die");
                break;
        }
    }

    // Mostly 2D (heard clearly by both frogs), a little 3D so it still comes from the snake's side.
    // Two layered copies = about twice as loud as one; the clip itself is quiet.
    void PlayHiss()
    {
        var go = new GameObject("Hiss");
        go.transform.position = transform.position;
        var src = go.AddComponent<AudioSource>();
        src.spatialBlend = 0.25f;
        src.minDistance = 20f;
        src.volume = stats.hissVolume;
        src.PlayOneShot(stats.hissSound, 1f);
        src.PlayOneShot(stats.hissSound, 1f);
        Destroy(go, stats.hissSound.length + 0.1f);
    }

    State AttackOrHiss() => stats.hissDuration > 0f ? State.Hiss : State.Attack;

    // ---------------- helpers ----------------

    bool CanStartAttack() =>
        InRange(stats.attackRange) && Time.time >= lastAttackTime + stats.attackCooldown;

    bool InRange(float range) =>
        target && Vector3.Distance(transform.position, target.position) <= range;

    // Nearest living player (spec: "nearest player first", distance-only detection).
    Transform FindNearestPlayer()
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (PlayerInput p in PlayerInput.all)
        {
            var h = p.GetComponent<Health>();
            if (h && h.IsDead) continue;
            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d < bestDist) { bestDist = d; best = p.transform; }
        }
        return best;
    }

    Vector3 NextPatrolPoint()
    {
        // Waypoints, skipping empty slots: a prefab can't keep links to objects in a scene, so an enemy
        // placed from a prefab (or copied to another scene) has a list of empty patrol points.
        if (patrolPoints != null)
            for (int tries = 0; tries < patrolPoints.Length; tries++)
            {
                Transform point = patrolPoints[patrolIndex];
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;   // loop the route
                if (point) return point.position;
            }
        // No waypoints: random reachable point near spawn.
        Vector3 random = spawnPoint + Random.insideUnitSphere * stats.wanderRadius;
        return NavMesh.SamplePosition(random, out NavMeshHit hit, stats.wanderRadius, NavMesh.AllAreas)
            ? hit.position : spawnPoint;
    }

    void FaceTarget()
    {
        if (!target) return;
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
    }

    // Animator calls are skipped if the parameter doesn't exist, so a model
    // without (say) a Hiss animation doesn't spam warnings.
    void CacheAnimatorParameters()
    {
        animParams = new HashSet<string>();
        if (!animator) return;
        foreach (var p in animator.parameters) animParams.Add(p.name);
    }
    void SetAnimTrigger(string name) { if (animParams.Contains(name)) animator.SetTrigger(name); }
    void SetAnimFloat(string name, float v) { if (animParams.Contains(name)) animator.SetFloat(name, v); }

    // Yellow = detect range, red = attack range (select the enemy in the Scene view).
    void OnDrawGizmosSelected()
    {
        if (!stats) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stats.detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stats.attackRange);
    }
}
