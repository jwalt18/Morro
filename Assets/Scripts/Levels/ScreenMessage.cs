using TMPro;
using UnityEngine;

// One line of text across the top-middle of the whole window for a few seconds ("The gate is open").
// Call ScreenMessage.Show("text", seconds) from anywhere; it builds itself the first time.
public class ScreenMessage : MonoBehaviour
{
    static ScreenMessage instance;
    TextMeshProUGUI text;
    float hideAt;

    public static void Show(string message, float seconds = 3f)
    {
        if (!instance) instance = Create();
        instance.text.text = message;
        instance.text.enabled = true;
        instance.hideAt = Time.unscaledTime + seconds;
    }

    static ScreenMessage Create()
    {
        var go = new GameObject("ScreenMessage", typeof(Canvas));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var m = go.AddComponent<ScreenMessage>();
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(go.transform, false);
        t.font = Resources.Load<TMP_FontAsset>("Kenney Future SDF") ?? t.font;
        t.fontSize = 36;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color32(250, 243, 222, 255);          // art bible cream
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(30, 30, 30, 255);
        var r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 0.72f); r.anchorMax = new Vector2(1f, 0.82f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        m.text = t;
        return m;
    }

    void Update()
    {
        if (text.enabled && Time.unscaledTime > hideAt) text.enabled = false;
    }
}
