using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One per level scene, on the PauseMenu Canvas (the Canvas itself stays active; "root" is what shows/hides).
// Any joined player's Pause button (Esc / Start / +) calls Toggle() through PlayerPause.
//
// How pausing works: Time.timeScale = 0 stops everything that uses scaled time:
// physics, animations, Invoke, enemy AI timers and movement (all multiply by Time.deltaTime).
// Button presses still arrive while paused, so gameplay scripts check PauseMenu.IsPaused
// before queueing a jump, attack or interaction.
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }
    public static bool IsPaused { get; private set; }

    [Header("Panels")]
    public GameObject root;            // dim background + both panels; hidden until paused
    public GameObject mainPanel;       // Resume / Settings / Main Menu / Quit
    public GameObject settingsPanel;   // Volume / Fullscreen / Back

    [Header("Main panel")]
    public Button resumeButton;
    public Button settingsButton;
    public Button mainMenuButton;
    public Button quitButton;          // optional

    [Header("Settings panel")]
    public Slider volumeSlider;        // min 0, max 1
    public Toggle fullscreenToggle;
    public Button backButton;

    [Header("Scenes")]
    public string mainMenuScene = "MainMenu";
    public string mouseScheme = "Keyboard&Mouse";

    bool joiningWasEnabled;

    void Awake()
    {
        Instance = this;
        IsPaused = false;
        root.SetActive(false);

        // The first player's PlayerInput uses the SAME actions asset as the UI module. When it joins,
        // it turns on only the Player map and limits the asset to that player's devices, which switches
        // the UI map (point, click, navigate, submit) off. Giving the UI module its own copy keeps
        // menus working for every device. Runs before anyone can join.
        var uiModule = FindAnyObjectByType<InputSystemUIInputModule>();
        if (uiModule && uiModule.actionsAsset) uiModule.actionsAsset = Instantiate(uiModule.actionsAsset);
    }

    void OnDestroy()
    {
        // Leaving the scene must never leave the game frozen.
        if (Instance != this) return;
        Instance = null;
        IsPaused = false;
        Time.timeScale = 1f;
    }

    void Start()
    {
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(() => ShowPanel(settingsPanel, FirstSetting()));
        backButton.onClick.AddListener(() => ShowPanel(mainPanel, settingsButton.gameObject));
        mainMenuButton.onClick.AddListener(GoToMainMenu);
        if (quitButton) quitButton.onClick.AddListener(QuitGame);

        // Same settings the main menu edits, read from and written to the save.
        var save = SaveManager.Instance;
        if (volumeSlider)
        {
            volumeSlider.SetValueWithoutNotify(save.Data.settings.masterVolume);
            volumeSlider.onValueChanged.AddListener(save.SetVolume);
        }
        if (fullscreenToggle)
        {
            fullscreenToggle.SetIsOnWithoutNotify(save.Data.settings.fullscreen);
            fullscreenToggle.onValueChanged.AddListener(save.SetFullscreen);
        }
    }

    // ---------- TEMPORARY DEBUG: remove once controller navigation works ----------
    [Header("Debug")]
    public bool logNavigation = true;
    InputSystemUIInputModule dbgModule;
    float dbgNext;

    void Update()
    {
        if (!logNavigation || !IsPaused) return;
        if (Time.unscaledTime < dbgNext) return;            // unscaled: Time.time is frozen while paused
        dbgNext = Time.unscaledTime + 0.5f;

        if (!dbgModule) dbgModule = FindAnyObjectByType<InputSystemUIInputModule>();
        var move = dbgModule && dbgModule.move != null ? dbgModule.move.action : null;
        string sel = EventSystem.current && EventSystem.current.currentSelectedGameObject
                     ? EventSystem.current.currentSelectedGameObject.name : "NOTHING";
        if (move == null) { Debug.Log($"[PauseNav] module move action is NULL. selected={sel}"); return; }

        string controls = string.Join(", ", System.Linq.Enumerable.Select(move.controls, c => c.path));
        Debug.Log($"[PauseNav] move={move.ReadValue<Vector2>()} enabled={move.enabled} " +
                  $"active={(move.activeControl != null ? move.activeControl.path : "none")} " +
                  $"selected={sel}\n  bound controls: {controls}");
    }
    // ---------- END TEMPORARY DEBUG ----------

    public void Toggle()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        Time.timeScale = 0f;

        root.SetActive(true);
        ShowPanel(mainPanel, resumeButton.gameObject);

        Cursor.lockState = CursorLockMode.None;   // mouse player needs a cursor to click buttons
        Cursor.visible = true;

        // Stop a controller press in the menu from joining a new player.
        var pim = PlayerInputManager.instance;
        if (pim)
        {
            joiningWasEnabled = pim.joiningEnabled;
            pim.DisableJoining();
        }
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;

        root.SetActive(false);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        SaveManager.Instance.Save();              // keep any settings changed while paused

        if (MousePlayerPresent())
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        var pim = PlayerInputManager.instance;
        if (pim && joiningWasEnabled) pim.EnableJoining();
    }

    // Shows one panel and selects its first control. Controllers navigate from
    // whatever is selected; the mouse ignores the selection.
    void ShowPanel(GameObject panel, GameObject firstSelected)
    {
        mainPanel.SetActive(panel == mainPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(firstSelected);
    }

    GameObject FirstSetting() =>
        volumeSlider ? volumeSlider.gameObject :
        fullscreenToggle ? fullscreenToggle.gameObject : backButton.gameObject;

    void GoToMainMenu()
    {
        SaveManager.Instance.Save();
        Time.timeScale = 1f;                      // unfreeze BEFORE leaving, or the menu scene starts frozen
        IsPaused = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
    }

    void QuitGame()
    {
        SaveManager.Instance.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Application.Quit does nothing in the editor
#else
        Application.Quit();
#endif
    }

    bool MousePlayerPresent()
    {
        foreach (PlayerInput p in PlayerInput.all)
            if (p.currentControlScheme == mouseScheme) return true;
        return false;
    }
}
