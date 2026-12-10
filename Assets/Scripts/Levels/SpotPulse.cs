using UnityEngine;

// Slow glow pulse on the wall-walk spots (added by WallWalkSurface). Pulses the spots' shared material,
// one material per spotted wall, so it costs one material update per wall per frame.
public class SpotPulse : MonoBehaviour
{
    public float speed = 2.2f;
    public float min = 1.5f, max = 4f;     // emission strength

    Material mat;
    Color baseColour;

    void Start()
    {
        var r = GetComponentInChildren<Renderer>();
        if (!r) { enabled = false; return; }
        mat = new Material(r.sharedMaterial);     // a runtime copy, so play mode never edits the saved material
        foreach (var sr in GetComponentsInChildren<Renderer>()) sr.sharedMaterial = mat;
        baseColour = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
    }

    void Update()
    {
        float k = Mathf.Lerp(min, max, (Mathf.Sin(Time.time * speed) + 1f) * 0.5f);
        mat.SetColor("_EmissionColor", baseColour * k);
    }
}
