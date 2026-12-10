using UnityEngine;
using UnityEngine.Events;

// "Beat everything here to move on": opens its gates once every listed enemy (or boss) is dead.
// Used for the mountain's combat gates and the boss gates in front of the finish flags.
public class ArenaGate : MonoBehaviour
{
    public Health[] enemies;
    public Gate[] gates;
    public string message = "The way ahead is open.";
    public UnityEvent onCleared = new UnityEvent();

    bool done;

    void Update()
    {
        if (done) return;
        foreach (var e in enemies) if (e && !e.IsDead) return;   // a destroyed enemy counts as dead
        done = true;
        foreach (var g in gates) if (g) g.SetOpen(true);
        if (!string.IsNullOrEmpty(message)) ScreenMessage.Show(message, 4f);
        onCleared.Invoke();
    }
}
