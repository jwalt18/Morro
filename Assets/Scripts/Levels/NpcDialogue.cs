using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A friendly character who talks. Walk up (a "Talk" prompt appears over their head),
// press Interact (E / Y) to open the dialogue box, press it again for the next line.
// Lines are typed in the Inspector. The box is shared by both players (bottom of the window).
public class NpcDialogue : MonoBehaviour, IInteractable
{
    public string npcName = "Abuelo Coqui";
    [TextArea(2, 5)] public string[] lines;
    public TMP_FontAsset font;                 // optional (Kenney Future)
    public float promptRadius = 4f;
    public string promptText = "Talk  [E / Y]";
    public float promptHeight = 2.6f;
    public float lettersPerSecond = 45f;       // typewriter speed
    public bool autoStart = true;              // the first line opens by itself the first time a frog walks up

    TextMeshPro prompt;
    GameObject box;
    TextMeshProUGUI nameText, bodyText, hintText;
    int index = -1;                            // -1 = not talking
    float lineStart;
    bool autoStarted;

    void Start()
    {
        prompt = MakePrompt();
        box = MakeBox();
        box.SetActive(false);
    }

    public void Interact(GameObject user)
    {
        FaceTowards(user.transform.position);
        if (index >= 0 && bodyText.maxVisibleCharacters < bodyText.text.Length)
        {
            bodyText.maxVisibleCharacters = bodyText.text.Length;   // still typing: show the whole line first
            return;
        }
        index++;
        if (lines == null || index >= lines.Length) { Close(); return; }
        ShowLine();
    }

    void ShowLine()
    {
        box.SetActive(true);
        nameText.text = npcName;
        bodyText.text = lines[index];
        bodyText.maxVisibleCharacters = 0;
        hintText.text = (index < lines.Length - 1 ? "[E / Y]  next" : "[E / Y]  close") + "     walk away to stop talking";
        lineStart = Time.time;
    }

    void Close()
    {
        index = -1;
        box.SetActive(false);
    }

    void Update()
    {
        // Nearest player decides the prompt and when the talk ends
        float nearest = float.MaxValue;
        Vector3 nearestPos = transform.position;
        foreach (var p in PlayerInput.all)
        {
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d < nearest) { nearest = d; nearestPos = p.transform.position; }
        }

        bool close = nearest < promptRadius;
        if (close && autoStart && !autoStarted && index < 0 && lines != null && lines.Length > 0)
        {
            autoStarted = true;
            FaceTowards(nearestPos);
            index = 0;
            ShowLine();
        }
        prompt.gameObject.SetActive(close && index < 0);
        if (close) prompt.transform.rotation = Quaternion.LookRotation(prompt.transform.position - CameraFor(nearestPos));

        if (index >= 0)
        {
            if (nearest > promptRadius * 2.5f) Close();                     // everyone walked away
            else bodyText.maxVisibleCharacters = Mathf.Min(bodyText.text.Length, (int)((Time.time - lineStart) * lettersPerSecond));
        }
    }

    // Position of the camera that belongs to the player at `playerPos` (for turning the prompt toward it)
    static Vector3 CameraFor(Vector3 playerPos)
    {
        Camera best = null;
        float bestD = float.MaxValue;
        foreach (var c in Camera.allCameras)
        {
            float d = (c.transform.position - playerPos).sqrMagnitude;
            if (d < bestD) { bestD = d; best = c; }
        }
        return best ? best.transform.position : playerPos + Vector3.back * 5f;
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
    }

    // ---------- UI built in code, so the NPC is one self-contained object ----------

    TextMeshPro MakePrompt()
    {
        var go = new GameObject("TalkPrompt");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * promptHeight;
        var t = go.AddComponent<TextMeshPro>();
        if (font) t.font = font;
        t.text = promptText;
        t.fontSize = 3f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color32(242, 214, 117, 255);               // UITheme highlight yellow
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(30, 30, 30, 255);
        t.rectTransform.sizeDelta = new Vector2(6f, 1f);
        return t;
    }

    GameObject MakeBox()
    {
        var canvasGo = new GameObject("DialogueCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var panel = new GameObject("DialoguePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGo.transform, false);
        panel.GetComponent<Image>().color = new Color32(47, 74, 58, 235);   // UITheme panel green
        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.15f, 0.03f); pr.anchorMax = new Vector2(0.85f, 0.27f);
        pr.offsetMin = pr.offsetMax = Vector2.zero;

        nameText = Text(panel.transform, "Name", 40, new Color32(242, 214, 117, 255), new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.96f), TextAlignmentOptions.Left);
        bodyText = Text(panel.transform, "Body", 34, new Color32(250, 243, 222, 255), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.72f), TextAlignmentOptions.TopLeft);
        hintText = Text(panel.transform, "Hint", 24, new Color32(191, 216, 171, 255), new Vector2(0.5f, 0.02f), new Vector2(0.97f, 0.18f), TextAlignmentOptions.Right);
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        return canvasGo;
    }

    TextMeshProUGUI Text(Transform parent, string name, float size, Color color, Vector2 min, Vector2 max, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        var r = t.rectTransform;
        r.anchorMin = min; r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return t;
    }
}
