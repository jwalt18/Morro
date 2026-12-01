using UnityEngine;

// On the Player root, next to Health and PlayerRespawn.
// When this player's health hits 0: back to their last checkpoint with full health.
[RequireComponent(typeof(Health), typeof(PlayerRespawn))]
public class PlayerDeath : MonoBehaviour
{
    Health health;
    PlayerRespawn respawn;

    void Awake()
    {
        health = GetComponent<Health>();
        respawn = GetComponent<PlayerRespawn>();
    }

    void OnEnable()  => health.Died += HandleDeath;
    void OnDisable() => health.Died -= HandleDeath;   // always unsubscribe to avoid calls on destroyed objects

    void HandleDeath()
    {
        respawn.Respawn();
        health.ResetHealth();
    }
}
