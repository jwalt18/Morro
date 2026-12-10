using UnityEngine;
using UnityEngine.InputSystem;

// Goes on the same object as the PlayerInputManager (Notification Behavior = Send Messages).
// PlayerInputManager spawns a Player prefab when someone presses a button on an unused device
// (keyboard -> player 1, gamepad -> player 2, or either order) and splits the screen itself.
// This script handles what it doesn't: where each player spawns, the extra audio listener,
// and hiding the "press to join" camera once someone joins.
public class SplitScreenJoin : MonoBehaviour
{
    public Transform[] spawnPoints;        // one empty object per player
    public GameObject lobbyCamera;         // overview camera (+ "Press any button to join" canvas as a child)

    // Called by PlayerInputManager when a player joins.
    void OnPlayerJoined(PlayerInput player)
    {
        int i = player.playerIndex;        // 0 = first to join, 1 = second

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Vector3 spawn = spawnPoints[i % spawnPoints.Length].position;
            player.GetComponent<PlayerMovement>().Teleport(spawn);
            var respawn = player.GetComponent<PlayerRespawn>();
            if (respawn) respawn.SetRespawn(spawn);
            
            
        }

        // Unity allows only one AudioListener; every Player prefab has one on its camera.
        if (i > 0)
        {
            var listener = player.GetComponentInChildren<AudioListener>();
            if (listener) listener.enabled = false;
        }

        if (lobbyCamera) lobbyCamera.SetActive(false);

        Debug.Log($"Player {i + 1} joined using {player.currentControlScheme}");
    }

    [Header("Split screen")]
    [Tooltip("If side-by-side halves would be narrower than this (width / height), stack the views top and bottom instead.")]
    public float minHalfAspect = 1.0f;     // 16:9 side by side = 0.89 per half (too skinny), so 16:9 gets top/bottom

    // PlayerInputManager lays out the cameras side by side; with 2 players on a not-wide-enough screen we
    // re-place them every frame (it also handles window resizes): player 1 on top, player 2 below.
    void LateUpdate()
    {
        if (PlayerInput.all.Count != 2) return;
        float halfAspect = (Screen.width * 0.5f) / Mathf.Max(1, Screen.height);
        if (halfAspect >= minHalfAspect) return;
        foreach (var p in PlayerInput.all)
        {
            var cam = p.camera ? p.camera : p.GetComponentInChildren<Camera>();
            if (cam) cam.rect = p.playerIndex == 0 ? new Rect(0f, 0.5f, 1f, 0.5f) : new Rect(0f, 0f, 1f, 0.5f);
        }
    }

    // Called by PlayerInputManager when a player leaves (e.g. controller unplugged).
    void OnPlayerLeft(PlayerInput player)
    {
        Debug.Log($"Player {player.playerIndex + 1} left");
    }
}
