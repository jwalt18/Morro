using UnityEngine;

// DATA ONLY. One asset per enemy type (Gecko, Spider, Snake).
// Create: right-click in Project > Create > Morro > Enemy Stats.
// The EnemyBrain reads these numbers; no stat is hard-coded in logic.
[CreateAssetMenu(menuName = "Morro/Enemy Stats", fileName = "NewEnemyStats")]
public class EnemyStats : ScriptableObject
{
    [Header("Core stats (from the design spec)")]
    public int maxHealth = 12;
    public int damage = 4;
    public float moveSpeed = 12f;
    public float detectRange = 50f;
    public float attackRange = 2f;
    public float attackCooldown = 0.75f;      // seconds between the START of two attacks
    public float knockback = 2f;              // how far this enemy's hit pushes a player (metres)

    [Header("Sounds (optional)")]
    public AudioClip hissSound;               // Snake: plays when the Hiss warning starts
    [Range(0f, 1f)] public float hissVolume = 1f;

    [Header("Attack timing")]
    public float attackWindup = 0.3f;         // seconds into the attack before damage lands (match the animation)
    public float attackDuration = 0.8f;       // how long the Attack state lasts before going back to Chase

    [Header("Optional behaviors (turn on per enemy)")]
    public float idleToPatrolDelay = 3f;      // Gecko: Idle -> Patrol after this many seconds. 0 = never patrols
    public float hissDuration = 0f;           // Snake: warning before attacking (0.5). 0 = no Hiss state
    public bool returnToSpawn = false;        // Spider: go back to the ambush spot when it loses the player

    [Header("Patrol (only used if the enemy patrols)")]
    public float wanderRadius = 8f;           // used when no patrol waypoints are assigned
}
