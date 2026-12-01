using UnityEngine;

// A drop that heals the first player who touches it. Needs a collider with "Is Trigger" ticked.
// Use as EnemyDeath's dropPrefab.
public class HealthPickup : MonoBehaviour
{
    public int healAmount = 5;
    public float spinSpeed = 90f;              // degrees/sec, just so it's noticeable

    void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f);

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var health = other.GetComponent<Health>();
        if (health == null || health.Current >= health.maxHealth) return;   // full players leave it for a teammate
        health.Heal(healAmount);
        Destroy(gameObject);
    }
}
