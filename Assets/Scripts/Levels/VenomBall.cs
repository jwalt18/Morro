using UnityEngine;

// The boss's spit: a green ball that flies straight, hurts the first frog it touches,
// and splats on walls. Made in code (no prefab needed).
//
// Hits are found by sweeping a sphere along the path the ball moved this frame (SphereCast),
// not by trigger messages: a CharacterController doesn't reliably get trigger messages from
// a moving trigger, and a fast ball can skip past a frog between two frames.
public class VenomBall : MonoBehaviour
{
    const float Radius = 0.5f;          // a bit bigger than it looks, so near misses still count

    Vector3 velocity;
    int damage;
    float dieAt;

    public static void Fire(Vector3 position, Vector3 velocity, int damage)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Venom";
        Destroy(go.GetComponent<Collider>());          // looks only; hits come from the sweep below
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.8f;
        go.GetComponent<Renderer>().material.color = new Color(0.45f, 0.9f, 0.2f);
        var ball = go.AddComponent<VenomBall>();
        ball.velocity = velocity;
        ball.damage = damage;
        ball.dieAt = Time.time + 5f;
    }

    void Update()
    {
        Vector3 step = velocity * Time.deltaTime;
        if (step.sqrMagnitude < 1e-8f) return;                                  // paused (timeScale 0): don't move or hit
        var hits = Physics.SphereCastAll(transform.position, Radius, step.normalized, step.magnitude, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));   // nearest first

        foreach (var hit in hits)
        {
            if (hit.collider.GetComponentInParent<SnakeBoss>()) continue;         // flies out of the boss's own body
            if (hit.collider.CompareTag("Player"))
            {
                if (hit.collider.TryGetComponent(out Health h)) h.TakeDamage(damage);
                if (hit.collider.TryGetComponent(out Knockback kb)) kb.Push(transform.position, 1.5f);
            }
            Splat(hit.distance > 0f ? transform.position + step.normalized * hit.distance : transform.position);
            return;
        }

        transform.position += step;
        if (Time.time > dieAt) Destroy(gameObject);
    }

    void Splat(Vector3 at)
    {
        Sfx.Play("impactSoft_medium", at, 0.7f);
        Destroy(gameObject);
    }
}
