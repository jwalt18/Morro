using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Corner map of the maze that only shows what the frogs have already seen.
// At the start it samples the NavMesh on a grid (walkable floor vs wall). Each frame, cells within
// `revealRadius` of a frog become visible on the map. Frogs are coloured dots; north is up.
// Set `bounds` (the maze's area, world space) and `floorY` from the level builder.
public class MazeMinimap : MonoBehaviour
{
    public Bounds bounds;
    public float floorY;
    public float cellSize = 2f;
    public float revealRadius = 10f;
    public float mapSize = 260f;                 // pixels on a 1080p screen
    public Transform[] landmarks;                // e.g. the exit; shown as yellow squares once revealed
    public TMP_FontAsset font;

    static readonly Color Hidden = new Color(0, 0, 0, 0);
    static readonly Color Floor = new Color32(191, 216, 171, 235);   // sage green (art bible button colour)
    static readonly Color Wall = new Color32(47, 74, 58, 235);       // dark panel green
    static readonly Color[] FrogColours = { new Color32(242, 214, 117, 255), new Color32(120, 200, 255, 255) };

    Texture2D tex;
    bool[,] walkable, seen;
    int w, h;
    RectTransform mapRect;
    readonly List<RectTransform> dots = new List<RectTransform>();
    readonly List<(Transform t, RectTransform r)> marks = new List<(Transform, RectTransform)>();

    void Start()
    {
        w = Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / cellSize));
        h = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / cellSize));
        walkable = new bool[w, h];
        seen = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int z = 0; z < h; z++)
            {
                Vector3 p = CellCentre(x, z);
                walkable[x, z] = NavMesh.SamplePosition(p, out NavMeshHit hit, cellSize * 0.6f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - floorY) < 1.5f;
            }
        tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var clear = new Color[w * h];
        tex.SetPixels(clear);
        tex.Apply();
        BuildUI();
    }

    Vector3 CellCentre(int x, int z) => new Vector3(bounds.min.x + (x + 0.5f) * cellSize, floorY, bounds.min.z + (z + 0.5f) * cellSize);

    void Update()
    {
        bool changed = false;
        int r = Mathf.CeilToInt(revealRadius / cellSize);
        int i = 0;
        foreach (var p in PlayerInput.all)
        {
            Vector3 pos = p.transform.position;
            int cx = Mathf.FloorToInt((pos.x - bounds.min.x) / cellSize), cz = Mathf.FloorToInt((pos.z - bounds.min.z) / cellSize);
            for (int x = cx - r; x <= cx + r; x++)
                for (int z = cz - r; z <= cz + r; z++)
                {
                    if (x < 0 || z < 0 || x >= w || z >= h || seen[x, z]) continue;
                    if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > r * r) continue;
                    seen[x, z] = true;
                    tex.SetPixel(x, z, walkable[x, z] ? Floor : Wall);
                    changed = true;
                }
            // the frog's dot
            while (dots.Count <= i) dots.Add(Dot(FrogColours[dots.Count % FrogColours.Length], 12f));
            dots[i].gameObject.SetActive(true);
            dots[i].anchoredPosition = ToMap(pos);
            i++;
        }
        for (; i < dots.Count; i++) dots[i].gameObject.SetActive(false);
        foreach (var (t, rect) in marks)
        {
            if (!t) { rect.gameObject.SetActive(false); continue; }
            int x = Mathf.FloorToInt((t.position.x - bounds.min.x) / cellSize), z = Mathf.FloorToInt((t.position.z - bounds.min.z) / cellSize);
            rect.gameObject.SetActive(x >= 0 && z >= 0 && x < w && z < h && seen[x, z]);
            rect.anchoredPosition = ToMap(t.position);
        }
        if (changed) tex.Apply();
    }

    Vector2 ToMap(Vector3 world)
    {
        float u = (world.x - bounds.min.x) / bounds.size.x, v = (world.z - bounds.min.z) / bounds.size.z;
        return new Vector2((u - 0.5f) * mapRect.sizeDelta.x, (v - 0.5f) * mapRect.sizeDelta.y);
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("Minimap", typeof(Canvas), typeof(CanvasScaler));
        var c = canvasGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 12;
        var s = canvasGo.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080);

        float aspect = bounds.size.x / Mathf.Max(0.01f, bounds.size.z);
        Vector2 size = aspect >= 1f ? new Vector2(mapSize, mapSize / aspect) : new Vector2(mapSize * aspect, mapSize);

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(canvasGo.transform, false);
        frame.GetComponent<Image>().color = new Color32(30, 30, 30, 200);
        var fr = frame.GetComponent<RectTransform>();
        fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(1f, 1f);
        fr.anchoredPosition = new Vector2(-24f, -24f);
        fr.sizeDelta = size + new Vector2(16f, 16f);

        var map = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        map.transform.SetParent(frame.transform, false);
        map.GetComponent<RawImage>().texture = tex;
        mapRect = map.GetComponent<RectTransform>();
        mapRect.sizeDelta = size;

        var north = new GameObject("North", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        north.transform.SetParent(frame.transform, false);
        if (font) north.font = font;
        north.text = "N"; north.fontSize = 26; north.alignment = TextAlignmentOptions.Center;
        north.color = new Color32(242, 214, 117, 255); north.outlineWidth = 0.25f; north.outlineColor = new Color32(30, 30, 30, 255);
        var nr = north.rectTransform; nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 1f); nr.anchoredPosition = new Vector2(0, 14); nr.sizeDelta = new Vector2(40, 30);

        if (landmarks != null)
            foreach (var t in landmarks) if (t) marks.Add((t, Dot(new Color32(212, 149, 74, 255), 14f)));
    }

    RectTransform Dot(Color colour, float size)
    {
        var d = new GameObject("Dot", typeof(RectTransform), typeof(Image));
        d.transform.SetParent(mapRect, false);
        d.GetComponent<Image>().color = colour;
        var r = d.GetComponent<RectTransform>();
        r.sizeDelta = new Vector2(size, size);
        return r;
    }
}
