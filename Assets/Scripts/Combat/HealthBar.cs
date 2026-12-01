using UnityEngine;
using UnityEngine.UI;

// Put on a UI Slider. Drag the Health it should show into "target".
// Updates only when health changes (no work every frame).
public class HealthBar : MonoBehaviour
{
    public Health target;
    public Slider slider;

    void OnEnable()
    {
        if (!slider) slider = GetComponent<Slider>();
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
    }
}
