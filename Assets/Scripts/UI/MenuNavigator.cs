using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

// On the EventSystem object, in the main menu and every level.
// Moves the menu highlight with the stick and arrow keys.
//
// Why this exists: the PauseNav log showed the UI module RECEIVING the stick (move = 0,-1)
// while the selection never changed. Rather than depend on that, this script does the one
// job itself: read the UI "Navigate" action, send a move event to the selected control,
// and repeat while held. Submit (A / Enter) and mouse clicks stay with the UI module.
[RequireComponent(typeof(InputSystemUIInputModule))]
public class MenuNavigator : MonoBehaviour
{
    public float threshold = 0.5f;     // how far the stick must be pushed to count
    public float repeatDelay = 0.4f;   // hold this long before it starts repeating
    public float repeatRate = 0.15f;   // then one step every this many seconds
    public bool logMoves = true;       // turn off once it works

    InputAction navigate;
    MoveDirection lastDir = MoveDirection.None;
    float nextMoveTime;

    // Start, not Awake: PauseMenu.Awake gives the module its own copy of the actions first,
    // and this must grab the action from that copy.
    void Start()
    {
        var module = GetComponent<InputSystemUIInputModule>();
        navigate = module.move != null ? module.move.action : null;
        module.move = null;            // the module no longer handles movement, so no double steps
        navigate?.Enable();            // clearing it above can switch the action off
        if (navigate == null) Debug.LogWarning("[MenuNav] No Move action on the UI module.");
    }

    void Update()
    {
        var es = EventSystem.current;
        if (navigate == null || es == null || es.currentSelectedGameObject == null) return;

        // 1. Turn the stick/keys into one of four directions
        Vector2 v = navigate.ReadValue<Vector2>();
        MoveDirection dir = MoveDirection.None;
        if (v.magnitude >= threshold)
            dir = Mathf.Abs(v.x) > Mathf.Abs(v.y)
                ? (v.x > 0 ? MoveDirection.Right : MoveDirection.Left)
                : (v.y > 0 ? MoveDirection.Up : MoveDirection.Down);

        if (dir == MoveDirection.None) { lastDir = MoveDirection.None; return; }

        // 2. First push moves at once; holding repeats. Unscaled time, because the pause menu sets timeScale to 0.
        float now = Time.unscaledTime;
        if (dir == lastDir && now < nextMoveTime) return;
        nextMoveTime = now + (dir == lastDir ? repeatRate : repeatDelay);
        lastDir = dir;

        // 3. Send the move to the selected control. Buttons pass the highlight on;
        //    a slider uses left/right to change its value.
        GameObject before = es.currentSelectedGameObject;
        var data = new AxisEventData(es) { moveVector = v, moveDir = dir };
        ExecuteEvents.Execute(before, data, ExecuteEvents.moveHandler);

        if (logMoves)
        {
            GameObject after = es.currentSelectedGameObject;
            Debug.Log($"[MenuNav] {dir}: {before.name} -> {(after ? after.name : "nothing")}");
        }
    }
}
