using UnityEngine;

// Put on a wall (needs a BoxCollider) to make it wall-walkable. Frogs with WallWalker can walk along it.
// It gets bright orange spots on both big faces so players know (same signal as the low-code prototype).
// The level builders add the spots in the editor; a wall you mark by hand gets them when Play starts.
[RequireComponent(typeof(BoxCollider))]
public class WallWalkSurface : MonoBehaviour
{
    public Color spotColor = new Color(1f, 0.5f, 0.05f);
    public float spacing = 2.2f;        // metres between spots
    public float spotSize = 0.7f;
    public GameObject spots;            // filled in by BuildSpots; empty = build at Play

    void Start()
    {
        if (!spots) BuildSpots(null);
    }

    // mat = a saved material (editor builders pass one so the scene can store it); null = make one now.
    public GameObject BuildSpots(Material mat)
    {
        if (spots) DestroyImmediate(spots);
        var box = GetComponent<BoxCollider>();
        if (!mat) mat = MakeSpotMaterial(spotColor);

        // The wall's three directions and its real size along each (scale included)
        Vector3[] axis = { transform.right, transform.up, transform.forward };
        Vector3 size = Vector3.Scale(box.size, transform.lossyScale);
        float[] len = { Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z) };
        int thin = len[0] <= len[1] && len[0] <= len[2] ? 0 : (len[2] <= len[1] ? 2 : 1);   // the thickness direction
        int a = thin == 0 ? 2 : 0;      // along the wall
        int b = 1;                       // up the wall
        if (thin == 1) { a = 0; b = 2; } // a flat slab: spots on top and bottom

        // Spots live in their own object (not a child), so the wall's stretched scale doesn't squash them
        spots = new GameObject(name + " (wall-walk spots)");
        spots.transform.SetParent(transform.parent, true);
        Vector3 center = transform.TransformPoint(box.center);
        var rng = new System.Random(name.GetHashCode());

        foreach (int side in new[] { 1, -1 })
        {
            Vector3 n = axis[thin] * side;
            int row = 0;
            for (float v = -len[b] / 2f + spacing / 2f; v < len[b] / 2f; v += spacing, row++)
                for (float u = -len[a] / 2f + spacing / 2f + (row % 2) * spacing / 2f; u < len[a] / 2f; u += spacing)
                {
                    float jitter = spacing * 0.2f;
                    float uu = u + (float)(rng.NextDouble() - 0.5) * jitter, vv = v + (float)(rng.NextDouble() - 0.5) * jitter;
                    var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    DestroyImmediate(s.GetComponent<Collider>());   // looks only
                    s.name = "Spot";
                    s.transform.SetParent(spots.transform, false);
                    s.transform.position = center + axis[a] * uu + axis[b] * vv + n * (len[thin] / 2f + 0.03f);
                    s.transform.rotation = Quaternion.LookRotation(n, axis[b]);
                    float k = spotSize * (0.75f + (float)rng.NextDouble() * 0.5f);
                    s.transform.localScale = new Vector3(k, k, 0.08f);
                    s.GetComponent<Renderer>().sharedMaterial = mat;
                }
        }
        spots.AddComponent<SpotPulse>();
        return spots;
    }

    public static Material MakeSpotMaterial(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.EnableKeyword("_EMISSION");                 // glows a little, so it reads in dark levels too
        m.SetColor("_EmissionColor", c * 3f);   // strong glow (testers missed the spots)
        return m;
    }
}
