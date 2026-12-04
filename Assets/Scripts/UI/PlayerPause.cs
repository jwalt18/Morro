using UnityEngine;
using UnityEngine.InputSystem;

// On the Player prefab. PlayerInput (Behavior = Send Messages) calls OnPause when THIS
// player presses the Pause action, so either player can open the shared pause menu.
public class PlayerPause : MonoBehaviour
{
    void OnPause(InputValue value)
    {
        if (value.isPressed && PauseMenu.Instance) PauseMenu.Instance.Toggle();
    }
}
