using UnityEngine;
using UnityEngine.Events;

// A trigger box that opens gates (and fires an event) the first time a frog walks into it.
// Needs a Collider with "Is Trigger" ticked.
[RequireComponent(typeof(Collider))]
public class ZoneTrigger : MonoBehaviour
{
    public Gate[] openGates;
    public UnityEvent onEnter = new UnityEvent();
    public bool once = true;
    public string message;
    public BossSleep[] wakeBosses;      // optional: bosses that start fighting when a frog walks in              // optional on-screen line, e.g. "A gate rumbles open somewhere..."

    bool done;

    void Awake() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if ((done && once) || !other.CompareTag("Player")) return;
        done = true;
        foreach (var g in openGates) if (g) g.SetOpen(true);
        if (wakeBosses != null) foreach (var b in wakeBosses) if (b) b.Wake();
        if (!string.IsNullOrEmpty(message)) ScreenMessage.Show(message, 4f);
        Sfx.Play("impactPlank_medium", transform.position, 1f);
        onEnter.Invoke();
    }
}
