using System.Collections;
using UnityEngine;

// A practice target. Takes hits like an enemy (the player's attack finds its Health),
// wobbles when hit, and never stays dead: it refills a moment after "dying".
[RequireComponent(typeof(Health))]
public class TrainingDummy : MonoBehaviour
{
    public Transform visual;            // the model to wobble (a child); empty = this object
    public float wobbleAngle = 15f;
    public float wobbleTime = 0.25f;
    public float refillDelay = 1f;

    Health health;
    int lastHealth;
    Coroutine wobbling;

    void Awake()
    {
        health = GetComponent<Health>();
        if (!visual) visual = transform;
    }

    void OnEnable()
    {
        health.HealthChanged += OnHealthChanged;
        health.Died += OnDied;
    }

    void OnDisable()
    {
        health.HealthChanged -= OnHealthChanged;
        health.Died -= OnDied;
    }

    void Start() => lastHealth = health.Current;

    void OnHealthChanged(int current, int max)
    {
        if (current < lastHealth)
        {
            if (wobbling != null) StopCoroutine(wobbling);
            wobbling = StartCoroutine(Wobble());
        }
        lastHealth = current;
    }

    void OnDied() => Invoke(nameof(Refill), refillDelay);
    void Refill() => health.ResetHealth();

    IEnumerator Wobble()
    {
        Quaternion start = visual.localRotation;
        float t = 0f;
        while (t < wobbleTime)
        {
            t += Time.deltaTime;
            float a = Mathf.Sin(t / wobbleTime * Mathf.PI * 3f) * wobbleAngle * (1f - t / wobbleTime);
            visual.localRotation = start * Quaternion.Euler(-a, 0f, 0f);   // tips backward, rocks back
            yield return null;
        }
        visual.localRotation = start;
    }
}
