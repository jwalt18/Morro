using UnityEngine;

// Per-level camera settings. Put one in a scene (the maze uses it for a wider, higher view);
// PlayerLook reads it when a frog joins. Levels without one keep the Player prefab's settings.
public class LevelCamera : MonoBehaviour
{
    public static LevelCamera Active { get; private set; }

    public float distance = 9f;         // metres behind the frog (prefab default: 6)
    public float minPitch = 10f;        // how far up you can look (higher number = camera stays higher)
    public float maxPitch = 70f;

    void Awake() => Active = this;
    void OnDestroy() { if (Active == this) Active = null; }
}
