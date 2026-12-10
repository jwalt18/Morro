using UnityEngine;

// Gates that open when ALL of their levers are pulled (two frogs, one lever each, in different places).
// With only one player joined, ANY one lever is enough. The levers themselves should control no gates.
public class MultiLeverGate : MonoBehaviour
{
    public Lever[] levers;
    public Gate[] gates;
    public string message = "The bars slide open!";

    bool open;

    void Update()
    {
        int on = 0;
        foreach (var l in levers) if (l && l.IsOn) on++;
        bool shouldOpen = CoopMode.Solo ? on > 0 : on >= levers.Length;
        if (shouldOpen == open) return;
        open = shouldOpen;
        foreach (var g in gates) if (g) g.SetOpen(open);
        if (open && !string.IsNullOrEmpty(message)) ScreenMessage.Show(message, 3f);
    }
}
