using TMPro;
using UnityEngine;

// "Light every lantern": shows "Lanterns 2 / 5" at the top of the screen and opens the gates when all are lit.
// Leave `targets` empty to count every Ignitable in the scene.
public class IgniteGoal : MonoBehaviour
{
    public Ignitable[] targets;
    public Gate[] gates;
    public string label = "Lanterns lit";
    public TMP_FontAsset font;          // optional

    TextMeshProUGUI counter;
    bool done;

    void Start()
    {
        if (targets == null || targets.Length == 0) targets = FindObjectsByType<Ignitable>(FindObjectsSortMode.None);
        counter = MakeCounter();
    }

    void Update()
    {
        int lit = 0;
        foreach (var t in targets) if (t && t.IsLit) lit++;
        counter.text = $"{label}  {lit} / {targets.Length}";

        if (done || lit < targets.Length) return;
        done = true;
        foreach (var g in gates) if (g) g.SetOpen(true);
        counter.text = "All lanterns lit. The summit gate is open.";
        Sfx.Play("impactPlank_medium", transform.position, 1f);
    }

    // One overlay text across the whole window (above both split-screen halves)
    TextMeshProUGUI MakeCounter()
    {
        var canvasGo = new GameObject("LanternCounter", typeof(Canvas));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        var t = textGo.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.fontSize = 34;
        t.alignment = TextAlignmentOptions.Top;
        t.color = new Color32(250, 243, 222, 255);
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(30, 30, 30, 255);
        var r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, -16f);
        r.sizeDelta = new Vector2(0f, 60f);
        return t;
    }
}
