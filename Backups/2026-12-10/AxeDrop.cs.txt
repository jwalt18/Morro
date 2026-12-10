using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The giant axe hanging over the boss, held up by ropes. Each BossLever cuts one rope.
// When the last rope is cut the axe drops onto the boss's head, the boss dies,
// and after `nextLevelDelay` seconds the game loads the next scene (the Ending).
public class AxeDrop : MonoBehaviour
{
    public Transform axe;
    public GameObject[] ropes;              // one per lever
    public SnakeBoss boss;
    public float fallTime = 0.7f;
    public float nextLevelDelay = 3.5f;

    public TMP_FontAsset font;              // optional

    int cut;
    bool dropped;
    TextMeshProUGUI counter;

    public int RopesLeft => ropes.Length - cut;

    void Start()
    {
        counter = MakeCounter();
        ShowCount();
    }

    void ShowCount() => counter.text = dropped ? "The axe falls!" : $"Ropes holding the axe:  {RopesLeft}   (pull the levers)";

    public void CutRope(int index)
    {
        if (dropped || index < 0 || index >= ropes.Length || !ropes[index] || !ropes[index].activeSelf) return;
        ropes[index].SetActive(false);
        cut++;
        Sfx.Play("impactPlank_medium", ropes[index].transform.position, 1f);
        if (cut >= ropes.Length) StartCoroutine(Fall());
        else StartCoroutine(Jolt());
        ShowCount();
    }

    // The axe slips a little with each cut rope: a visible "almost..." for the players
    IEnumerator Jolt()
    {
        Vector3 a = axe.position, b = a + Vector3.down * 0.8f;
        for (float t = 0; t < 0.15f; t += Time.deltaTime) { axe.position = Vector3.Lerp(a, b, t / 0.15f); yield return null; }
        axe.position = b;
    }

    IEnumerator Fall()
    {
        dropped = true;
        ShowCount();
        Vector3 start = axe.position;
        Vector3 end = boss ? new Vector3(start.x, boss.transform.position.y + boss.headHeight, start.z) : start + Vector3.down * 10f;
        for (float t = 0; t < fallTime; t += Time.deltaTime)
        {
            float k = t / fallTime;
            axe.position = Vector3.Lerp(start, end, k * k);     // k squared = speeds up like a real fall
            yield return null;
        }
        axe.position = end;
        Sfx.Play("impactPunch_heavy", end, 1f);
        if (boss) boss.Kill();

        yield return new WaitForSeconds(nextLevelDelay);
        int level = SceneManager.GetActiveScene().buildIndex;
        if (SaveManager.Instance) SaveManager.Instance.CompleteLevel(level);
        int next = level + 1;
        SceneManager.LoadScene(next < SceneManager.sceneCountInBuildSettings ? next : 0);
    }

    // One overlay line at the top of the window (above both split-screen halves)
    TextMeshProUGUI MakeCounter()
    {
        var canvasGo = new GameObject("AxeCounter", typeof(Canvas));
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
