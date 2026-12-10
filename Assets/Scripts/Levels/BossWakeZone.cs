using UnityEngine;

// Trigger box at the castle arena's doorway: the snake stays still until a frog walks in.
[RequireComponent(typeof(Collider))]
public class BossWakeZone : MonoBehaviour
{
    public SnakeBoss boss;
    void Awake() => GetComponent<Collider>().isTrigger = true;
    void OnTriggerEnter(Collider other)
    {
        if (boss && other.CompareTag("Player")) boss.Wake();
    }
}
