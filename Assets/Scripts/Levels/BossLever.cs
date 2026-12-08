using UnityEngine;

// One of the castle levers. Pull it once (Interact) to cut its rope on the AxeDrop. Can't be un-pulled.
// Needs a collider so PlayerInteractor can find it.
public class BossLever : MonoBehaviour, IInteractable
{
    public AxeDrop axeDrop;
    public int ropeIndex;
    public Transform handle;                // the part that tilts
    public Vector3 pulledRotation = new Vector3(-50f, 0f, 0f);
    public Light signal;                    // optional: turns green when pulled

    bool pulled;

    public void Interact(GameObject user)
    {
        if (pulled) return;
        pulled = true;
        if (handle) handle.localRotation = Quaternion.Euler(pulledRotation);
        if (signal) signal.color = new Color(0.3f, 1f, 0.3f);
        if (axeDrop) axeDrop.CutRope(ropeIndex);
    }
}
