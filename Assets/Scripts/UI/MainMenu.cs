using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: reads the save to set up the UI (the "load" side for settings + progress).
// Drag the UI objects into these slots in the Inspector.
public class MainMenu : MonoBehaviour
{
    public Button continueButton;
    public Button newGameButton;
    public Button[] levelButtons;      // element 0 = build index 1 (the tutorial), element 1 = build index 2 ...
    // Labels for every playable scene in build order (index 1 up to the scene before Ending).
    // If there are more levels than buttons, the last button is copied for the missing ones.
    public string[] levelNames = { "Tutorial", "1  Forest", "2  Cave", "3  Mountain", "4  Castle" };
    public float levelFontSize = 18f;  // level button text size (small enough that "3  Mountain" fits)
    public Slider volumeSlider;        // min 0, max 1
    public Toggle fullscreenToggle;

    void Start()
    {
        var save = SaveManager.Instance;
        var d = save.Data;

        // Settings: show saved values without firing the change events.
        if (volumeSlider)
        {
            volumeSlider.SetValueWithoutNotify(d.settings.masterVolume);
            volumeSlider.onValueChanged.AddListener(save.SetVolume);
        }
        if (fullscreenToggle)
        {
            fullscreenToggle.SetIsOnWithoutNotify(d.settings.fullscreen);
            fullscreenToggle.onValueChanged.AddListener(save.SetFullscreen);
        }

        // Progress: Continue only if there is something to continue.
        if (continueButton)
        {
            continueButton.interactable = d.progress.completedLevels.Count > 0 || d.progress.hasCheckpoint;
            continueButton.onClick.AddListener(() => LoadLevel(ContinueLevel()));
        }
        if (newGameButton)
            newGameButton.onClick.AddListener(NewGame);

        // Level select: one button per playable scene, locked until the player unlocks it.
        AddMissingLevelButtons();
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int level = i + 1;   // copy for the lambda
            levelButtons[i].interactable = level <= d.progress.highestLevelUnlocked;
            levelButtons[i].onClick.AddListener(() => LoadLevel(level));
        }

        // Controllers navigate from whatever is selected; with nothing selected the stick and A do nothing.
        // Start on Continue if it's usable, otherwise New Game. The mouse ignores this.
        GameObject first = continueButton && continueButton.interactable ? continueButton.gameObject
                         : newGameButton ? newGameButton.gameObject : null;
        if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first);
    }

    // Playable scenes = everything between the main menu (0) and the Ending (last)
    static int LevelCount => Mathf.Max(0, SceneManager.sceneCountInBuildSettings - 2);

    void AddMissingLevelButtons()
    {
        if (levelButtons == null || levelButtons.Length == 0) return;
        var list = new System.Collections.Generic.List<Button>(levelButtons);
        var last = (RectTransform)list[list.Count - 1].transform;
        // Spacing between buttons (used only if the parent has no layout group to arrange them)
        Vector2 step = list.Count >= 2 ? last.anchoredPosition - ((RectTransform)list[list.Count - 2].transform).anchoredPosition
                                       : new Vector2(0f, -last.rect.height - 10f);

        while (list.Count < LevelCount)
        {
            var copy = Instantiate(last.gameObject, last.parent);
            copy.transform.SetSiblingIndex(last.GetSiblingIndex() + 1);
            var rt = (RectTransform)copy.transform;
            rt.anchoredPosition = last.anchoredPosition + step;
            var b = copy.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();     // drop the copied button's click
            list.Add(b);
            last = rt;
        }
        levelButtons = list.ToArray();

        for (int i = 0; i < levelButtons.Length; i++)
        {
            levelButtons[i].name = "Level Button " + (i + 1);
            var label = levelButtons[i].GetComponentInChildren<TMPro.TMP_Text>();
            if (label)
            {
                if (i < levelNames.Length) label.text = levelNames[i];
                label.enableAutoSizing = false;
                label.fontSize = levelFontSize;
            }
            levelButtons[i].gameObject.SetActive(i < LevelCount);   // hide buttons for levels that aren't in the build
        }
    }

    int ContinueLevel()
    {
        var p = SaveManager.Instance.Data.progress;
        int lastScene = SceneManager.sceneCountInBuildSettings - 2;   // the last scene is Ending, not a level
        // Never try to load a level that doesn't exist or isn't unlocked.
        return Mathf.Clamp(Mathf.Min(p.lastLevelPlayed, p.highestLevelUnlocked), 1, lastScene);
    }

    void NewGame()
    {
        SaveManager.Instance.ResetProgress();
        PlayerPrefs.DeleteKey(IntroStory.SeenKey);   // a new game shows the story intro again
        LoadLevel(1);
    }

    void LoadLevel(int level)
    {
        SaveManager.Instance.Save();   // also writes any settings changed in the menu
        SceneManager.LoadScene(level);
    }
}
