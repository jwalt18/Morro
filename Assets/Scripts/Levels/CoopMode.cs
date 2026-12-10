using UnityEngine.InputSystem;

// One place that answers "is this a solo game right now?".
// Puzzles that need two frogs check it so a single player can still finish every level.
// It's checked at the moment of use, so if a second player joins mid-level the 2-player rules take over.
public static class CoopMode
{
    public static bool Solo => PlayerInput.all.Count <= 1;
}
