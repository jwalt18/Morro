using UnityEngine;
using UnityEngine.Events;
using System.Collections;

// What happens AFTER an enemy dies. Separate from EnemyBrain so death effects can change
// without touching the state machine.
//   1. Optional drop (e.g. a HealthPickup prefab) spawns where it died.
//   2. Optional trigger (onDeathTrigger) fires: hook a Gate, a counter, a sound in the Inspector.
//   3. The body despawns after a short delay so the death animation can play.
[RequireComponent(typeof(Health))]
public class EnemyDeath : MonoBehaviour
{
    public GameObject dropPrefab;              // leave empty for no drop
    public Vector3 dropOffset = new Vector3(0f, 0.5f, 0f);
    public float despawnDelay = 1.5f;          // seconds; roughly the death animation length
    public UnityEvent onDeathTrigger;          // e.g. Gate.SetOpen(true)
    public bool shrinkOnDeath = false;         // tick for models with no death animation

    Health health;

    void Awake() => health = GetComponent<Health>();
    void OnEnable()  => health.Died += HandleDeath;
    void OnDisable() => health.Died -= HandleDeath;

    void HandleDeath()
    {
        if (dropPrefab) Instantiate(dropPrefab, transform.position + dropOffset, Quaternion.identity);
        onDeathTrigger.Invoke();
        if (shrinkOnDeath) StartCoroutine(Shrink());
        Destroy(gameObject, despawnDelay);
    }

    // Stand-in for a death animation: shrink to nothing over despawnDelay.
    IEnumerator Shrink()
    {
        Vector3 start = transform.localScale;
        float t = 0f;
        while (t < despawnDelay)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(start, Vector3.zero, t / despawnDelay);
            yield return null;   // wait one frame
        }
    }
}
