using UnityEngine;

// A lever the player interacts with. Each use flips it and opens/closes its gates.
// Needs a collider (trigger or not) so PlayerInteractor can find it.
public class Lever : MonoBehaviour, IInteractable
{
    public Gate[] gates;                   // drag the gate(s) this lever controls
    public Gate[] soloGates;               // optional: what it opens instead when only ONE player has joined (see CoopMode)
    public Transform handle;               // optional: the part that tilts
    public float onAngle = -45f;
    public float offAngle = 45f;
    public AudioSource sfx;                // optional click sound

    bool on;
    public bool IsOn => on;                // read by MultiLeverGate

    void Start() => ApplyHandle();

    public void Interact(GameObject user)
    {
        on = !on;
        Gate[] targets = CoopMode.Solo && soloGates != null && soloGates.Length > 0 ? soloGates : gates;
        foreach (Gate g in targets)
            if (g) g.SetOpen(on);
        ApplyHandle();
        if (sfx) sfx.Play();
    }

    void ApplyHandle()
    {
        if (handle) handle.localRotation = Quaternion.Euler(on ? onAngle : offAngle, 0f, 0f);
    }
}
