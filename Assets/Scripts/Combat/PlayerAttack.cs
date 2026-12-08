using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// On the Player root. Attack button = a 3-hit combo: left punch -> right punch -> hurricane kick.
//
// How the combo flows:
//   - Press Attack: step 1 starts. Each step has its own timings (seconds from the step's start):
//       hitTime   -> damage lands (hit sphere checked once)
//       chainTime -> earliest moment the NEXT step can start (a press before this is remembered)
//       endTime   -> the step is over; the frog can walk again
//   - Press again before the step ends (or within comboResetTime after) -> next step.
//   - Wait too long -> the combo resets to step 1.
//   - After the kick (last step) -> short comboCooldown before a new combo can start.
// Animations are played by STATE NAME (CrossFade), so the Animator needs no transitions INTO them,
// only a transition from each attack state back to Idle.
public class PlayerAttack : MonoBehaviour
{
    [System.Serializable]
    public class ComboStep
    {
        public string stateName = "PunchLeft"; // Animator state to play
        public int damage = 3;
        public float range = 1f;               // how far in front the hit sphere sits; 0 = centred on the frog (spin)
        public float radius = 1.5f;            // size of the hit sphere
        public float hitTime = 0.25f;          // seconds after the step starts that damage lands
        public float chainTime = 0.35f;        // earliest time the next step can start
        public float endTime = 0.55f;          // step over: movement comes back
        public float knockback = 0.75f;        // metres enemies slide when this step hits
    }

    [Header("Combo (tune in Inspector)")]
    public ComboStep[] combo =
    {
        new ComboStep { stateName = "PunchLeft",     damage = 3, range = 1f, radius = 1.5f, hitTime = 0.25f, chainTime = 0.5f, endTime = 0.55f, knockback = 0.75f },
        new ComboStep { stateName = "PunchRight",    damage = 3, range = 1f, radius = 1.5f, hitTime = 0.25f, chainTime = 0.5f, endTime = 0.55f, knockback = 0.75f },
        new ComboStep { stateName = "HurricaneKick", damage = 6, range = 0f, radius = 2.5f, hitTime = 0.35f, chainTime = 0.75f, endTime = 0.75f, knockback = 2.5f },
    };
    public float comboResetTime = 0.4f;   // after a step ends, a press within this long still continues the combo
    public float comboCooldown = 0.4f;    // after the last step, wait this long before starting a new combo
    public float inputBuffer = 0.4f;      // a press this early (before chainTime) is remembered, not lost
    public float crossFade = 0.05f;       // seconds of blend into each attack animation

    [Header("Frog vs frog")]
    public bool friendlyKnockback = true;   // punches shove the other frog (no damage)
    public float friendlyKnockbackScale = 1f;

    [Header("Aiming")]
    public float autoFaceRange = 2.5f;    // no stick/keys held: turn toward the nearest enemy this close (0 = off)

    [Header("References")]
    public Transform facing;              // the frog MODEL (it rotates; the Player root doesn't)
    public Animator animator;             // the frog model's Animator

    // Used by PlayerMovement to plant the frog's feet during a swing.
    public bool IsAttacking => attacking;

    PlayerMovement movement;
    int step = -1;               // current/last combo step (-1 = none yet)
    bool attacking;
    bool hitDone;
    float stepStart;
    float lastStepEnd = -999f;
    float nextComboAllowed;
    float bufferedUntil = -1f;   // a remembered press expires at this time

    void Awake()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        movement = GetComponent<PlayerMovement>();
    }

    // Called by PlayerInput (Send Messages) for the "Attack" action.
    void OnAttack(InputValue value)
    {
        if (PauseMenu.IsPaused || !value.isPressed) return;
        if (TorchItem.HeldBy(gameObject)) return;   // hands full: drop the torch (Interact) to fight
        bufferedUntil = Time.time + inputBuffer;
        TryStartNext();
    }

    void Update()
    {
        if (bufferedUntil >= Time.time) TryStartNext();   // a remembered press waiting for chainTime
        if (!attacking) return;

        ComboStep s = combo[step];
        float t = Time.time - stepStart;

        if (!hitDone && t >= s.hitTime)
        {
            hitDone = true;
            DealDamage(s);
        }
        if (t >= s.endTime)
        {
            attacking = false;
            lastStepEnd = Time.time;
        }
    }

    void TryStartNext()
    {
        if (combo == null || combo.Length == 0) return;
        int next;

        if (attacking)
        {
            if (Time.time - stepStart < combo[step].chainTime) return;   // too early: keep the press buffered
            next = step + 1;
            if (next >= combo.Length) return;                            // already on the last step
        }
        else
        {
            bool continuing = step >= 0 && step + 1 < combo.Length && Time.time - lastStepEnd <= comboResetTime;
            if (continuing) next = step + 1;
            else
            {
                if (Time.time < nextComboAllowed) return;                // cooling down after the kick
                next = 0;
            }
        }
        StartStep(next);
    }

    void StartStep(int index)
    {
        if (attacking && !hitDone) DealDamage(combo[step]);   // never skip a hit when chaining early

        step = index;
        attacking = true;
        hitDone = false;
        stepStart = Time.time;
        bufferedUntil = -1f;                                 // press used up
        FaceAttackDirection();                               // aim BEFORE the hit, so it lands where you meant

        ComboStep s = combo[step];
        if (animator) animator.CrossFadeInFixedTime(s.stateName, crossFade, 0, 0f);   // restart the state from its first frame

        if (step == combo.Length - 1) nextComboAllowed = Time.time + s.endTime + comboCooldown;
    }

    // Each swing turns the frog instantly: toward the direction being held, or, with nothing held,
    // toward the nearest living enemy within autoFaceRange. Fixes swings going the wrong way
    // after being knocked back (the model had turned to face the push).
    void FaceAttackDirection()
    {
        if (!facing) return;
        Vector3 dir = movement ? movement.MoveDirection : Vector3.zero;

        if (dir.sqrMagnitude < 0.01f && autoFaceRange > 0f)
        {
            float best = autoFaceRange;
            foreach (Collider col in Physics.OverlapSphere(transform.position, autoFaceRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = col.GetComponentInParent<EnemyBrain>();
                if (!enemy) continue;
                var h = enemy.GetComponent<Health>();
                if (h && h.IsDead) continue;
                Vector3 to = enemy.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude < best) { best = to.magnitude; dir = to; }
            }
        }

        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) facing.rotation = Quaternion.LookRotation(dir.normalized);
    }

    void DealDamage(ComboStep s)
    {
        Vector3 center = HitCenter(s);
        var alreadyHit = new HashSet<Health>();   // one enemy with several colliders still only gets hit once
        var frogsHit = new HashSet<PlayerAttack>();
        bool hitEnemy = false, hitWood = false, hitFrog = false;

        foreach (Collider col in Physics.OverlapSphere(center, s.radius))
        {
            if (col.CompareTag("Player"))
            {
                // The other frog: shove only, never damage
                var other = col.GetComponentInParent<PlayerAttack>();
                if (!friendlyKnockback || other == null || other == this || !frogsHit.Add(other)) continue;
                { if (other.TryGetComponent(out Knockback c_)) c_.Push(transform.position, s.knockback * friendlyKnockbackScale); }
                hitFrog = true;
                continue;
            }

            Health target = col.GetComponentInParent<Health>();
            if (target == null || !alreadyHit.Add(target)) continue;
            int before = target.Current;
            target.TakeDamage(s.damage);
            if (target.Current < before)   // only if the hit landed (not during invulnerability)
            {
                { if (target.TryGetComponent(out Knockback c_)) c_.Push(transform.position, s.knockback); }
                if (target.GetComponent<TrainingDummy>()) hitWood = true; else hitEnemy = true;
            }
        }

        // One sound per swing, picked by what it hit. The kick (last step) gets the heavy punch.
        bool heavy = step == combo.Length - 1;
        if (hitEnemy) Sfx.Play(heavy ? "impactPunch_heavy" : "impactPunch_medium", center);
        if (hitWood)  Sfx.Play("impactPlank_medium", center);
        if (hitFrog)  Sfx.Play("impactSoft_medium", center);
    }

    Vector3 HitCenter(ComboStep s)
    {
        Transform t = facing ? facing : transform;
        return transform.position + Vector3.up * 1f + t.forward * s.range;   // chest height, in front
    }

    // Select the Player in the Scene view: red = punch hit area, orange = kick hit area.
    void OnDrawGizmosSelected()
    {
        if (combo == null) return;
        for (int i = 0; i < combo.Length; i++)
        {
            Gizmos.color = i == combo.Length - 1 ? new Color(1f, 0.5f, 0f) : Color.red;
            Gizmos.DrawWireSphere(HitCenter(combo[i]), combo[i].radius);
        }
    }
}
