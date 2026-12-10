using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The story intro: full-screen text pages the player has to read before the tutorial starts.
// Each page fades in; the "continue" prompt only appears after `secondsPerCharacter` x the page length
// (at least `minSeconds`), so it can't be skipped through without reading. Shown once per New Game
// (MainMenu.NewGame clears the "seen" flag). The game is paused and joining is off while it shows.
public class IntroStory : MonoBehaviour
{
    public const string SeenKey = "Morro.IntroSeen";

    [TextArea(2, 6)] public string[] pages;
    public TMP_FontAsset font;
    public float secondsPerCharacter = 0.045f;
    public float minSeconds = 3f;

    GameObject root;
    TextMeshProUGUI body, prompt;
    int page = -1;
    float pageStart, canContinueAt;

    void Start()
    {
        if (PlayerPrefs.GetInt(SeenKey, 0) == 1 || pages == null || pages.Length == 0) { enabled = false; return; }
        root = Build();
        Time.timeScale = 0f;
        if (PlayerInputManager.instance) PlayerInputManager.instance.DisableJoining();   // keys pressed here shouldn't join a frog
        NextPage();
    }

    void Update()
    {
        if (page < 0) return;
        float t = Time.unscaledTime - pageStart;
        body.alpha = Mathf.Clamp01(t / 0.6f);
        bool ready = Time.unscaledTime >= canContinueAt;
        prompt.enabled = ready;
        if (ready && AnyPress()) NextPage();
    }

    void NextPage()
    {
        page++;
        if (page >= pages.Length) { Finish(); return; }
        body.text = pages[page];
        pageStart = Time.unscaledTime;
        canContinueAt = pageStart + Mathf.Max(minSeconds, pages[page].Length * secondsPerCharacter);
        prompt.text = page < pages.Length - 1 ? "Press any key or button to continue" : "Press any key or button to begin";
    }

    void Finish()
    {
        page = -1;
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        Destroy(root);
        Time.timeScale = 1f;
        if (PlayerInputManager.instance) PlayerInputManager.instance.EnableJoining();
        enabled = false;
    }

    static bool AnyPress()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        foreach (var g in Gamepad.all)
            if (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame) return true;
        foreach (var j in Joystick.all)
            foreach (var c in j.allControls)
                if (c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame) return true;
        return false;
    }

    GameObject Build()
    {
        var canvasGo = new GameObject("Intro", typeof(Canvas), typeof(CanvasScaler));
        var c = canvasGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100;
        var s = canvasGo.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        bg.GetComponent<Image>().color = new Color32(24, 38, 30, 255);           // very dark swamp green
        var br = bg.GetComponent<RectTransform>(); br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;

        body = Text(canvasGo.transform, 46, new Color32(250, 243, 222, 255), new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.8f));
        prompt = Text(canvasGo.transform, 28, new Color32(242, 214, 117, 255), new Vector2(0.2f, 0.08f), new Vector2(0.8f, 0.16f));
        return canvasGo;
    }

    TextMeshProUGUI Text(Transform parent, float size, Color colour, Vector2 min, Vector2 max)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (font) t.font = font;
        t.fontSize = size; t.color = colour; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        var r = t.rectTransform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        return t;
    }
}
