using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On the Ending scene's Canvas. Shown when the last level is cleared.
public class EndingScreen : MonoBehaviour
{
    public Button mainMenuButton;
    public Button quitButton;         // optional
    public string mainMenuScene = "MainMenu";

    void Start()
    {
        Time.timeScale = 1f;                           // in case a pause carried over
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        mainMenuButton.onClick.AddListener(() => SceneManager.LoadScene(mainMenuScene));
        if (quitButton) quitButton.onClick.AddListener(Quit);

        // Controllers need a starting selection (same fix as the main menu)
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(mainMenuButton.gameObject);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
