using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A big health bar with the boss's name at the bottom-middle of the whole window.
// Shows once a frog is within `showRadius`, hides when the boss dies. Put it on the boss (next to Health).
[RequireComponent(typeof(Health))]
public class BossHealthBar : MonoBehaviour
{
    public string bossName = "Boss";
    public float showRadius = 28f;
    public TMP_FontAsset font;

    Health health;
    GameObject root;
    Image fill;
    bool seen;

    void Start()
    {
        health = GetComponent<Health>();
        root = Build();
        root.SetActive(false);
    }

    void Update()
    {
        if (!seen)
            foreach (var p in PlayerInput.all)
                if ((p.transform.position - transform.position).sqrMagnitude < showRadius * showRadius) seen = true;
        root.SetActive(seen && !health.IsDead);
        fill.fillAmount = Mathf.Clamp01((float)health.Current / health.maxHealth);
    }

    void OnDestroy() { if (root) Destroy(root); }

    GameObject Build()
    {
        var canvasGo = new GameObject(bossName + " Bar", typeof(Canvas), typeof(CanvasScaler));
        var c = canvasGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 15;
        var s = canvasGo.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080);

        var back = new GameObject("Back", typeof(RectTransform), typeof(Image));
        back.transform.SetParent(canvasGo.transform, false);
        back.GetComponent<Image>().color = new Color32(47, 74, 58, 235);          // art bible panel green
        var br = back.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.06f); br.sizeDelta = new Vector2(820, 46);

        var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(back.transform, false);
        fill = f.GetComponent<Image>();
        fill.color = new Color32(199, 107, 102, 255);                              // health-bar red
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        var fr = f.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(6, 6); fr.offsetMax = new Vector2(-6, -6);

        var label = new GameObject("Name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(back.transform, false);
        if (font) label.font = font;
        label.text = bossName; label.fontSize = 30; label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(250, 243, 222, 255); label.outlineWidth = 0.25f; label.outlineColor = new Color32(30, 30, 30, 255);
        var lr = label.rectTransform; lr.anchorMin = new Vector2(0, 1); lr.anchorMax = new Vector2(1, 1); lr.pivot = new Vector2(0.5f, 0); lr.sizeDelta = new Vector2(0, 44);
        return canvasGo;
    }
}
