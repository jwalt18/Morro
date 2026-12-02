using UnityEngine;

// Keeps a world-space UI element at the rotation it started with,
// so an enemy's health bar doesn't spin when the enemy turns to face a player.
public class FixedWorldRotation : MonoBehaviour
{
    Quaternion startRotation;

    void Awake() => startRotation = transform.rotation;
    void LateUpdate() => transform.rotation = startRotation;   // runs after the enemy has turned
}