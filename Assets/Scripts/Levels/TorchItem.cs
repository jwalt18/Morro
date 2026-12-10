using System.Collections.Generic;
using UnityEngine;

// A torch a frog can carry. Interact (E / Y) next to it to pick it up; Interact again to drop it.
// While holding it the frog CAN'T attack (PlayerAttack checks HeldBy), so in a fight one frog
// carries the light and the other fights, or you drop the torch first.
// Lanterns (Ignitable) light when a torch flame comes close.
public class TorchItem : MonoBehaviour, IInteractable
{
    public Transform flame;             // tip of the torch (flame + light live here)
    public Light flameLight;
    public Vector3 holdOffset = new Vector3(0.35f, 0.9f, 0.35f);   // relative to the frog model: right hand, chest height
    public Vector3 holdRotation = new Vector3(15f, 0f, 0f);

    public static readonly List<TorchItem> All = new List<TorchItem>();
    public GameObject Holder { get; private set; }
    public Vector3 FlamePosition => flame ? flame.position : transform.position + Vector3.up;

    Collider pickupCollider;
    float baseIntensity;
    Vector3 baseScale;                  // the torch's own size; restored on every drop

    void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        baseScale = transform.localScale;
        if (flameLight) baseIntensity = flameLight.intensity;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // The torch this player is holding, or null.
    public static TorchItem HeldBy(GameObject player)
    {
        foreach (var t in All)
            if (t.Holder == player) return t;
        return null;
    }

    public void Interact(GameObject user)
    {
        if (Holder || HeldBy(user)) return;     // someone has it / one torch per frog
        Holder = user;

        // Hold it on the frog MODEL (it turns to face where the frog walks; the Player root doesn't)
        // Parent while KEEPING world size: the frog model is scaled, and parenting without that made the
        // torch take on the model's scale (it shrank a bit with every pick-up/drop until it vanished).
        var model = user.GetComponentInChildren<FrogAnimatorDriver>();
        Transform hand = model ? model.transform : user.transform;
        transform.SetParent(hand, true);
        transform.SetPositionAndRotation(hand.position + hand.rotation * holdOffset, hand.rotation * Quaternion.Euler(holdRotation));
        if (pickupCollider) pickupCollider.enabled = false;   // so Interact doesn't find it while carried
        Sfx.Play("impactSoft_medium", transform.position, 0.5f);
    }

    public void Drop()
    {
        if (!Holder) return;
        Vector3 front = Holder.transform.position + FacingOf(Holder) * 0.9f;
        Holder = null;
        transform.SetParent(null, true);
        transform.localScale = baseScale;

        // Stand it on the ground in front of the frog
        Vector3 pos = front;
        if (Physics.Raycast(front + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            pos = hit.point;
        transform.SetPositionAndRotation(pos, Quaternion.identity);
        if (pickupCollider) pickupCollider.enabled = true;
        Sfx.Play("impactSoft_medium", pos, 0.5f);
    }

    static Vector3 FacingOf(GameObject player)
    {
        var model = player.GetComponentInChildren<FrogAnimatorDriver>();
        Vector3 f = model ? model.transform.forward : player.transform.forward;
        f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }

    void Update()
    {
        // Flicker: two sine waves at odd speeds look less mechanical than one
        if (flameLight)
            flameLight.intensity = baseIntensity * (0.85f + 0.1f * Mathf.Sin(Time.time * 11f) + 0.05f * Mathf.Sin(Time.time * 23f));
    }
}
