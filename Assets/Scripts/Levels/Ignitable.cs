using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// A lantern (or brazier, candle...) that lights when a torch flame comes within igniteRadius.
// `litVisual` (flame + light) is hidden until then. Once lit it stays lit.
public class Ignitable : MonoBehaviour
{
    public float igniteRadius = 2.5f;
    public GameObject litVisual;
    public UnityEvent onLit = new UnityEvent();

    public static readonly List<Ignitable> All = new List<Ignitable>();
    public bool IsLit { get; private set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        if (litVisual) litVisual.SetActive(false);
    }

    void Update()
    {
        if (IsLit) return;
        foreach (var torch in TorchItem.All)
            if ((torch.FlamePosition - transform.position).sqrMagnitude < igniteRadius * igniteRadius)
            {
                Light();
                break;
            }
    }

    public void Light()
    {
        if (IsLit) return;
        IsLit = true;
        if (litVisual) litVisual.SetActive(true);
        Sfx.Play("impactSoft_heavy", transform.position, 0.7f);
        onLit.Invoke();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, igniteRadius);
    }
}
