using UnityEngine;

// On the Player root. Touching an enemy (walking into it, or it walking into you)
// bumps the player away, so frogs and enemies never overlap or get stuck together.
[RequireComponent(typeof(Knockback), typeof(CharacterController))]
public class ContactPushback : MonoBehaviour
{
    public float distance = 0.8f;     // how far a bump moves the player
    public float cooldown = 0.3f;     // seconds between bumps
    public float extraReach = 0.15f;  // how close counts as touching

    CharacterController cc;
    Knockback knockback;
    float nextTime;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        knockback = GetComponent<Knockback>();
    }

    void Update()
    {
        if (Time.time < nextTime) return;

        // The player's capsule, slightly enlarged
        Vector3 center = transform.position + cc.center;
        float half = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
        Vector3 top = center + Vector3.up * half;
        Vector3 bottom = center - Vector3.up * half;

        foreach (Collider col in Physics.OverlapCapsule(bottom, top, cc.radius + extraReach, ~0, QueryTriggerInteraction.Ignore))
        {
            var enemy = col.GetComponentInParent<EnemyBrain>();
            if (!enemy) continue;   // not an enemy (ground, walls, the other frog, ourselves)

            knockback.Push(enemy.transform.position, distance);
            nextTime = Time.time + cooldown;
            break;
        }
    }
}
