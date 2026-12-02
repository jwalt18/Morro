using System;
using UnityEngine;
using UnityEngine.Events;

// Shared by players AND enemies. Holds current/max health and announces changes.
// It does NOT decide what death means; other scripts listen to onDeath / Died
// (players respawn, enemies drop loot). That keeps this script reusable.
public class Health : MonoBehaviour
{
    public int maxHealth = 30;
    public float invulnerableTime = 0.5f;     // brief immunity after a hit so one attack can't land 10 times

    public UnityEvent onDeath;                 // hook simple reactions in the Inspector (e.g. SetActive(false))
    public event Action Died;                  // for scripts (PlayerDeath, enemy brains)
    public event Action<int, int> HealthChanged; // (current, max): for health bars

    public int Current { get; private set; }
    public bool IsDead => Current <= 0;

    float invulnerableUntil;

    void Awake() => Current = maxHealth;

    // Enemies call this with their EnemyStats value so data stays out of this script.
    public void SetMaxHealth(int value, bool refill = true)
    {
        maxHealth = Mathf.Max(1, value);
        if (refill) Current = maxHealth;
        HealthChanged?.Invoke(Current, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        Debug.Log($"{name} hit for {amount}. Health before: {Current}/{maxHealth}");
        if (IsDead || amount <= 0 || Time.time < invulnerableUntil) return;

        Current = Mathf.Max(0, Current - amount);
        invulnerableUntil = Time.time + invulnerableTime;
        HealthChanged?.Invoke(Current, maxHealth);

        if (Current == 0)
        {
            Died?.Invoke();
            onDeath.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        HealthChanged?.Invoke(Current, maxHealth);
    }

    // Back to full (used after a player respawns).
    public void ResetHealth()
    {
        Current = maxHealth;
        invulnerableUntil = 0f;
        HealthChanged?.Invoke(Current, maxHealth);
    }
}
