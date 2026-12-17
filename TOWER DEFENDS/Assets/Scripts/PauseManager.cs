using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager main;

    [Header("Panel Menu Bergaya Diagonal")]
    public StylishOverlayMenu pauseMenu;
    public StylishOverlayMenu optionsMenu;
    public StylishOverlayMenu highScoreMenu;
    public StylishOverlayMenu guideMenu;

    [Header("Pengaman Panel Lain (Opsional)")]
    public GameObject draftPanel;
    public GameObject gameOverPanel;

    [Header("Pengaturan Scene")]
    public string mainMenuSceneName = "MainMenu";

    private bool isPaused = false;
    private bool isClosing = false;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        main = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        isPaused = false;
        isClosing = false;

        if (pauseMenu != null) pauseMenu.gameObject.SetActive(false);
        if (optionsMenu != null) optionsMenu.gameObject.SetActive(false);
        if (highScoreMenu != null) highScoreMenu.gameObject.SetActive(false);
        if (guideMenu != null) guideMenu.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (TutorialSpotlightManager.main != null && TutorialSpotlightManager.main.IsOverlayVisible)
    return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
    }

    private void HandleEscapeKey()
    {
        if (isClosing) return;

        if (draftPanel != null && draftPanel.activeInHierarchy) return;
        if (gameOverPanel != null && gameOverPanel.activeInHierarchy) return;

        if (optionsMenu != null && optionsMenu.IsOpen)
        {
            BackToPauseFrom(optionsMenu);
            return;
        }

        if (highScoreMenu != null && highScoreMenu.IsOpen)
        {
            BackToPauseFrom(highScoreMenu);
            return;
        }

        if (guideMenu != null && guideMenu.IsOpen)
        {
            BackToPauseFrom(guideMenu);
            return;
        }

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused || isClosing) return;

        if (BuildManager.main != null && BuildManager.main.IsBuilding())
        {
            BuildManager.main.CancelBuilding();
        }

        isPaused = true;
        Time.timeScale = 0f;

        if (pauseMenu != null)
        {
            pauseMenu.Open();
        }
    }

    public void ResumeGame()
    {
        if (!isPaused || isClosing) return;

        isClosing = true;

        if (pauseMenu != null && pauseMenu.gameObject.activeInHierarchy)
        {
            pauseMenu.Close(() =>
            {
                Time.timeScale = 1f;
                isPaused = false;
                isClosing = false;
            });
        }
        else
        {
            Time.timeScale = 1f;
            isPaused = false;
            isClosing = false;
        }
    }

    public void OpenOptions()
    {
        if (optionsMenu == null) return;
        if (pauseMenu != null) pauseMenu.SwitchTo(optionsMenu);
        else optionsMenu.Open();
    }

    public void OpenHighScore()
    {
        if (highScoreMenu == null) return;
        if (pauseMenu != null) pauseMenu.SwitchTo(highScoreMenu);
        else highScoreMenu.Open();
    }

    public void OpenGuide()
    {
        if (guideMenu == null) return;
        if (pauseMenu != null) pauseMenu.SwitchTo(guideMenu);
        else guideMenu.Open();
    }

    public void BackToPauseMenu()
    {
        if (optionsMenu != null && optionsMenu.IsOpen)
        {
            BackToPauseFrom(optionsMenu);
        }
        else if (highScoreMenu != null && highScoreMenu.IsOpen)
        {
            BackToPauseFrom(highScoreMenu);
        }
        else if (guideMenu != null && guideMenu.IsOpen)
        {
            BackToPauseFrom(guideMenu);
        }
    }

    private void BackToPauseFrom(StylishOverlayMenu activeSubMenu)
    {
        if (activeSubMenu != null && pauseMenu != null)
        {
            activeSubMenu.SwitchTo(pauseMenu);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        isPaused = false;
        isClosing = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        isPaused = false;
        isClosing = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}