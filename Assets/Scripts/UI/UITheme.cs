using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put on a menu Canvas (Main Menu, Pause Menu, Ending). Recolours everything under it in the
// Morro palette: buttons/toggles/sliders, panels, and all TextMeshPro text (+ optional font).
// Runs on Awake, and you can also preview it in the editor: right-click the component > Apply Theme Now.
// Don't put it on the HUD canvas: it would recolour the health bar.
public class UITheme : MonoBehaviour
{
    [Header("Font (optional)")]
    public TMP_FontAsset font;               // e.g. a TMP font asset made from UI/Font/Kenney Future.ttf

    [Header("Palette (art bible)")]
    public Color panelColor      = new Color32(47, 74, 58, 235);    // dark swamp green
    public Color buttonColor     = new Color32(191, 216, 171, 255); // sage green
    public Color highlightColor  = new Color32(242, 214, 117, 255); // yellow: hover / controller selection
    public Color pressedColor    = new Color32(212, 149, 74, 255);  // orange
    public Color disabledColor   = new Color32(140, 140, 130, 160);
    public Color buttonTextColor = new Color32(43, 43, 43, 255);    // dark text on buttons
    public Color textColor       = new Color32(250, 243, 222, 255); // cream text on panels
    public Color outlineColor    = new Color32(30, 30, 30, 255);

    [Header("Text")]
    [Range(0f, 0.5f)] public float titleOutline = 0.2f;   // thick outline on big text (the art bible's high-contrast look)
    public float titleSize = 50f;                          // text at least this big counts as a title

    [Header("Which images are panels")]
    public string panelNameContains = "Panel";             // Images whose name contains this get panelColor

    void Awake() => Apply();

    [ContextMenu("Apply Theme Now")]
    public void Apply()
    {
        // Buttons, toggles, sliders: same colour states everywhere, so the controller highlight is always visible
        foreach (Selectable sel in GetComponentsInChildren<Selectable>(true))
        {
            var c = sel.colors;
            c.normalColor = Color.white;            // tint multiplies the image colour set below
            c.highlightedColor = highlightColor;
            c.selectedColor = highlightColor;
            c.pressedColor = pressedColor;
            c.disabledColor = disabledColor;
            c.colorMultiplier = 1f;
            sel.colors = c;
            if (sel.targetGraphic) sel.targetGraphic.color = buttonColor;
        }

        foreach (Image img in GetComponentsInChildren<Image>(true))
            if (img.name.Contains(panelNameContains)) img.color = panelColor;

        foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(true))
        {
            if (font) t.font = font;
            bool onControl = t.GetComponentInParent<Selectable>(true) != null;
            t.color = onControl ? buttonTextColor : textColor;

            if (!onControl && t.fontSize >= titleSize && titleOutline > 0f)
            {
                t.outlineWidth = titleOutline;      // creates a material instance for this text
                t.outlineColor = outlineColor;
            }
        }

#if UNITY_EDITOR
        // Applied from the right-click menu outside Play mode: mark the scene changed so Ctrl+S keeps it.
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
}
