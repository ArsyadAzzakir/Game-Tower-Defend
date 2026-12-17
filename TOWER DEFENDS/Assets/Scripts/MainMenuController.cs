using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Panel Menu Diagonal")]
    public StylishOverlayMenu mainMenuPanel;
    public StylishOverlayMenu optionsPanel;
    public StylishOverlayMenu highScorePanel;

    [Header("Pengaturan Scene & Loading Screen")]
    public string gameplaySceneName = "SampleScene";
    public GameObject loadingPanel;
    [Tooltip("Opsional: tarik Slider jika di dalam Loading Panel ada Slider")]
    public Slider loadingSlider;
    [Tooltip("Opsional: tarik Image (Filled) jika bar pakai Image Fill")]
    public Image loadingFillImage;
    [Tooltip("Opsional: tarik TextMeshPro jika ada teks persentase (0% - 100%)")]
    public TextMeshProUGUI loadingPercentText;
    [Tooltip("Durasi minimal loading tampil biar tidak cuma berkedip sepersekian detik")]
    public float minLoadingDuration = 1.5f;

    [Header("Badge Best Wave (Opsional - Pojok Kanan Bawah)")]
    public TextMeshProUGUI bestWaveBadgeText;

    [Header("Parallax Kamera Halus (Opsional)")]
    public Transform mainCameraTransform;
    public float parallaxStrength = 0.22f;
    public float parallaxSmooth = 4f;

    private Vector3 cameraStartPos;
    private bool isLoading = false;

    private void Start()
    {
        Time.timeScale = 1f;

        if (mainCameraTransform == null && Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
        if (mainCameraTransform != null)
        {
            cameraStartPos = mainCameraTransform.position;
        }

        AudioManager.main?.PlayChillBGM();

        if (bestWaveBadgeText != null)
        {
            int best = HighScorePanelController.GetBestWave();
            bestWaveBadgeText.text = best > 0 ? $"BEST WAVE : {best}" : "BEST WAVE : 0";
        }

        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.gameObject.SetActive(false);
        if (highScorePanel != null) highScorePanel.gameObject.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.Open(false);
    }

    private void Update()
    {
        if (isLoading) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            BackToMainMenu();
        }

        if (mainCameraTransform != null && parallaxStrength > 0f)
        {
            float nx = Mathf.Clamp((Input.mousePosition.x / Screen.width) * 2f - 1f, -1f, 1f);
            float ny = Mathf.Clamp((Input.mousePosition.y / Screen.height) * 2f - 1f, -1f, 1f);
            Vector3 targetPos = cameraStartPos + new Vector3(nx * parallaxStrength, ny * parallaxStrength, 0f);
            mainCameraTransform.position = Vector3.Lerp(mainCameraTransform.position, targetPos, Time.deltaTime * parallaxSmooth);
        }
    }

    public void StartNewGame()
    {
        if (isLoading) return;
        isLoading = true;
        Time.timeScale = 1f;

        if (mainMenuPanel != null)
        {
            mainMenuPanel.Close(() => StartCoroutine(LoadSceneAsyncRoutine()));
        }
        else
        {
            StartCoroutine(LoadSceneAsyncRoutine());
        }
    }

    private IEnumerator LoadSceneAsyncRoutine()
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            loadingPanel.transform.SetAsLastSibling(); // Pastikan selalu paling depan menutupi semua UI
        }

        UpdateLoadingUI(0f);

        AsyncOperation op = SceneManager.LoadSceneAsync(gameplaySceneName);
        op.allowSceneActivation = false;

        float elapsed = 0f;
        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;

            float realProgress = Mathf.Clamp01(op.progress / 0.9f);
            float smoothProgress = minLoadingDuration > 0f ? Mathf.Clamp01(elapsed / minLoadingDuration) : 1f;
            float shownProgress = Mathf.Min(realProgress, smoothProgress);

            UpdateLoadingUI(shownProgress);

            if (realProgress >= 1f && smoothProgress >= 1f)
            {
                UpdateLoadingUI(1f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void UpdateLoadingUI(float progress)
    {
        if (loadingSlider != null) loadingSlider.value = progress;
        if (loadingFillImage != null) loadingFillImage.fillAmount = progress;
        if (loadingPercentText != null) loadingPercentText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
    }

    public void OpenHighScore()
    {
        if (isLoading || highScorePanel == null) return;
        if (mainMenuPanel != null) mainMenuPanel.SwitchTo(highScorePanel);
        else highScorePanel.Open();
    }

    public void OpenSettings()
    {
        if (isLoading || optionsPanel == null) return;
        if (mainMenuPanel != null) mainMenuPanel.SwitchTo(optionsPanel);
        else optionsPanel.Open();
    }

    public void BackToMainMenu()
    {
        if (isLoading) return;
        if (optionsPanel != null && optionsPanel.IsOpen)
        {
            optionsPanel.SwitchTo(mainMenuPanel);
        }
        else if (highScorePanel != null && highScorePanel.IsOpen)
        {
            highScorePanel.SwitchTo(mainMenuPanel);
        }
    }

    public void QuitGame()
    {
        if (isLoading) return;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}