using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Put on a UI Slider. Drag the Health it should show into "target".
// Updates only when health changes (no work every frame).
// Responsive look: the fill shifts green -> yellow -> red as health drops,
// and flashes white for a moment whenever damage is taken.
public class HealthBar : MonoBehaviour
{
    public Health target;
    public Slider slider;

    [Header("Look (palette from the art bible)")]
    public Color fullColor = new Color(0.75f, 0.85f, 0.67f);   // sage green
    public Color midColor  = new Color(0.95f, 0.84f, 0.46f);   // yellow, at half health
    public Color lowColor  = new Color(0.78f, 0.42f, 0.40f);   // red, near zero
    public Color flashColor = Color.white;
    public float flashTime = 0.15f;
    public bool fillToEdges = true;   // remove Unity's default gaps so a full bar is completely filled

    Image fill;              // the slider's Fill image, found automatically
    int lastValue = -1;      // to tell damage (flash) from healing (no flash)
    Coroutine flashing;

    void OnEnable()
    {
        if (!slider) slider = GetComponent<Slider>();
        if (slider && slider.fillRect) fill = slider.fillRect.GetComponent<Image>();
        if (fillToEdges && slider && slider.fillRect) RemoveFillGaps(slider.fillRect);
        if (target) target.HealthChanged += UpdateBar;
    }

    void OnDisable()
    {
        if (target) target.HealthChanged -= UpdateBar;
    }

    void Start()
    {
        if (target) UpdateBar(target.Current, target.maxHealth);
    }

    void UpdateBar(int current, int max)
    {
        slider.maxValue = max;
        slider.value = current;

        if (fill)
        {
            Color c = ColorFor(max > 0 ? (float)current / max : 0f);
            bool tookDamage = lastValue >= 0 && current < lastValue;

            if (flashing != null) StopCoroutine(flashing);
            if (tookDamage && isActiveAndEnabled) flashing = StartCoroutine(Flash(c));
            else fill.color = c;
        }
        lastValue = current;
    }

    // Unity's default Slider insets the Fill Area (5 px left, 15 px right) and pads the Fill by 10 px,
    // so at full health a strip of the Background shows at the right end. Zero those out.
    static void RemoveFillGaps(RectTransform fillRect)
    {
        if (fillRect.parent is RectTransform area)
        {
            area.offsetMin = new Vector2(0f, area.offsetMin.y);
            area.offsetMax = new Vector2(0f, area.offsetMax.y);
        }
        fillRect.sizeDelta = new Vector2(0f, fillRect.sizeDelta.y);
    }

    // 1 = full, 0 = empty. Top half blends yellow->green, bottom half red->yellow.
    Color ColorFor(float t) =>
        t > 0.5f ? Color.Lerp(midColor, fullColor, (t - 0.5f) * 2f)
                 : Color.Lerp(lowColor, midColor, t * 2f);

    IEnumerator Flash(Color end)
    {
        fill.color = flashColor;
        yield return new WaitForSecondsRealtime(flashTime);   // real time: still finishes if paused mid-hit
        fill.color = end;
        flashing = null;
    }
}
