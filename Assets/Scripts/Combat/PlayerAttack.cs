using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// On the Player root. Press Attack -> after a short wind-up, every enemy Health inside a
// sphere in front of the frog takes damage. Cooldown stops button-mashing.
// Players never hit each other (anything tagged "Player" is skipped).
public class PlayerAttack : MonoBehaviour
{
    [Header("Data (tune in Inspector)")]
    public int damage = 4;
    public float range = 1.5f;          // how far in front of the frog the hit sphere sits
    public float radius = 1.2f;         // size of the hit sphere
    public float windup = 0.1f;         // delay before the hit lands (lets the swing animation play)
    public float cooldown = 0.5f;
    public float moveLockTime = 0.5f;   // seconds the frog can't walk after swinging (about the attack animation length)

    float attackEndTime;
    public bool IsAttacking => Time.time < attackEndTime;

    [Header("References")]
    public Transform facing;            // the frog MODEL (it rotates; the Player root doesn't)
    public Animator animator;           // optional: plays an "Attack" trigger

    float nextAttackTime;

    // Called by PlayerInput (Send Messages) for the "Attack" action.
    void OnAttack(InputValue value)
    {
        if (PauseMenu.IsPaused || !value.isPressed || Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + cooldown;
        attackEndTime = Time.time + moveLockTime;

        if (animator) animator.SetTrigger("Attack");
        Invoke(nameof(DealDamage), windup);
    }

    void DealDamage()
    {
        Vector3 center = HitCenter();
        var alreadyHit = new HashSet<Health>();   // one enemy with several colliders still only gets hit once

        foreach (Collider col in Physics.OverlapSphere(center, radius))
        {
            if (col.CompareTag("Player")) continue;                 // no friendly fire
            Health target = col.GetComponentInParent<Health>();
            if (target == null || !alreadyHit.Add(target)) continue;
            target.TakeDamage(damage);
        }
    }

    Vector3 HitCenter()
    {
        Transform t = facing ? facing : transform;
        return transform.position + Vector3.up * 1f + t.forward * range;   // chest height, in front
    }

    // Red sphere in the Scene view = where the attack hits. Select the Player to see it.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(HitCenter(), radius);
    }
}
