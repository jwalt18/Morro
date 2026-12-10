using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The giant axe over the snake boss: a pendulum. It hangs from a pivot high above the snake,
// pulled back to one side and held there by ropes. Each BossLever cuts one rope (the axe slips a little).
// When the last rope goes, the axe SWINGS down and the blade (not the handle) hits the snake's head,
// the snake dies, and after `nextLevelDelay` seconds the next scene (the Ending) loads.
//
// Set-up (the level builder does this): `pivot` sits straight above the snake's head. The axe model is a
// child of the pivot, handle pointing up to the pivot, blade at the bottom, so at angle 0 the blade
// touches the head. The pivot starts rotated by `heldAngle` around its local Z, which lifts the axe aside.
public class AxeDrop : MonoBehaviour
{
    public Transform pivot;
    public GameObject[] ropes;              // one per lever
    public SnakeBoss boss;
    public EnemySpawner bossSummons;        // optional: switched on after the first rope (snakes join the fight)
    public float heldAngle = 75f;
    public float slipPerRope = 6f;          // degrees the axe drops each time a rope is cut
    public float swingTime = 0.55f;
    public float nextLevelDelay = 3.5f;
    public TMP_FontAsset font;

    int cut;
    bool dropped;
    float angle;
    TextMeshProUGUI counter;

    public int RopesLeft => ropes.Length - cut;

    void Start()
    {
        angle = heldAngle;
        ApplyAngle();
        counter = MakeCounter();
        ShowCount();
    }

    void ApplyAngle() { if (pivot) pivot.localRotation = Quaternion.Euler(0f, 0f, angle); }

    void ShowCount() => counter.text = dropped ? "The axe falls!" : $"Ropes holding the axe:  {RopesLeft}   (pull the levers)";

    public void CutRope(int index)
    {
        if (dropped || index < 0 || index >= ropes.Length || !ropes[index] || !ropes[index].activeSelf) return;
        ropes[index].SetActive(false);
        cut++;
        Sfx.Play("impactPlank_medium", ropes[index].transform.position, 1f);
        if (cut == 1 && bossSummons) bossSummons.enabled = true;        // the snake calls for help
        if (cut >= ropes.Length) StartCoroutine(Swing());
        else StartCoroutine(Slip());
        ShowCount();
    }

    IEnumerator Slip()
    {
        float from = angle, to = angle - slipPerRope;
        for (float t = 0; t < 0.15f; t += Time.deltaTime) { angle = Mathf.Lerp(from, to, t / 0.15f); ApplyAngle(); yield return null; }
        angle = to; ApplyAngle();
    }

    IEnumerator Swing()
    {
        dropped = true;
        ShowCount();
        float from = angle;
        for (float t = 0; t < swingTime; t += Time.deltaTime)
        {
            float k = t / swingTime;
            angle = Mathf.Lerp(from, 0f, k * k);            // speeds up like a real swing
            ApplyAngle();
            yield return null;
        }
        angle = 0f; ApplyAngle();
        Sfx.Play("impactPunch_heavy", boss ? boss.transform.position : transform.position, 1f);
        if (boss) boss.Kill();
        // a small bounce back after the hit
        for (float t = 0; t < 0.25f; t += Time.deltaTime) { angle = Mathf.Sin(t / 0.25f * Mathf.PI) * -6f; ApplyAngle(); yield return null; }
        angle = 0f; ApplyAngle();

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
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(canvasGo.transform, false);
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
