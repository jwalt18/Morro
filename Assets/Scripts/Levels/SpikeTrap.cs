using System.Collections.Generic;
using UnityEngine;

// Floor spikes on a loop:  down (safe) -> warning poke -> UP (hurts) -> down ...
// Needs a BoxCollider covering the tile (it's used as the hurt area). `spikes` is the part that rises.
// While the spikes are UP, any frog standing on the tile gets hurt, again every `rehitDelay` seconds,
// not only at the moment they shoot up.
[RequireComponent(typeof(BoxCollider))]
public class SpikeTrap : MonoBehaviour
{
    public Transform spikes;            // the spike model (child); moves up and down
    public float downTime = 2f;
    public float warnTime = 0.6f;       // spikes poke up a little: get off!
    public float upTime = 1.2f;
    public float phase = 0f;            // seconds; give neighbouring traps different values so they don't all fire at once
    public float hiddenDepth = 1f;      // how far below its up position the spike model sits when down
    public float warnRise = 0.3f;
    public int damage = 3;
    public float knockback = 2.5f;
    public float rehitDelay = 0.6f;     // standing on raised spikes hurts again after this long

    readonly Dictionary<GameObject, float> nextHit = new Dictionary<GameObject, float>();
    readonly Collider[] hits = new Collider[8];
    BoxCollider area;
    Vector3 upPos;
    bool wasUp;

    float Cycle => downTime + warnTime + upTime;

    void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
        if (spikes) upPos = spikes.localPosition;
    }

    bool IsUp(out float target)
    {
        float t = (Time.time + phase) % Cycle;
        if (t < downTime) { target = -hiddenDepth; return false; }
        if (t < downTime + warnTime) { target = -hiddenDepth + warnRise; return false; }
        target = 0f;
        return true;
    }

    void Update()
    {
        bool up = IsUp(out float target);
        if (spikes)
        {
            // Fast up (a snap), slower down
            float speed = target > spikes.localPosition.y - upPos.y ? 20f : 3f;
            spikes.localPosition = Vector3.MoveTowards(spikes.localPosition, upPos + Vector3.up * target, speed * Time.deltaTime);
        }
        if (up && !wasUp) Sfx.Play("impactPlank_medium", transform.position, 0.6f);
        wasUp = up;
        if (up) HurtFrogsOnTile();
    }

    // Checked every frame with an overlap test (not trigger messages), so a frog standing still is still hit.
    void HurtFrogsOnTile()
    {
        Vector3 center = transform.TransformPoint(area.center);
        Vector3 halfSize = Vector3.Scale(area.size, transform.lossyScale) / 2f;
        int n = Physics.OverlapBoxNonAlloc(center, halfSize, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var frog = hits[i].gameObject;
            if (!frog.CompareTag("Player")) continue;
            if (nextHit.TryGetValue(frog, out float t) && Time.time < t) continue;
            nextHit[frog] = Time.time + rehitDelay;

            if (frog.TryGetComponent(out Health health)) health.TakeDamage(damage);
            if (frog.TryGetComponent(out Knockback kb)) kb.Push(transform.position, knockback);
        }
    }
}
