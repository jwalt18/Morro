using UnityEngine;

// Gentle up-and-down float for flying models (the wasp). Moves only the model child.
public class HoverBob : MonoBehaviour
{
    public float height = 0.4f;
    public float speed = 2.5f;
    Vector3 home;

    void Awake() => home = transform.localPosition;
    void Update() => transform.localPosition = home + Vector3.up * Mathf.Sin(Time.time * speed) * height;
}
