using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ToweringMenuController : MonoBehaviour
{
    [Header("Panel High Score")]
    public GameObject highScorePanel;
    public TextMeshProUGUI highScoreText;

    [Header("Panel Settings")]
    public GameObject settingsPanel;
    public Slider volumeSlider;
    public TextMeshProUGUI volumeValueText; // Opsional: Menampilkan angka "100%"
    public Toggle fullscreenToggle;

    private Coroutine activePanelRoutine;

    private void Start()
    {
        Time.timeScale = 1f;

        if (highScorePanel != null) highScorePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        // Muat pengaturan Volume yang tersimpan
        float savedVol = PlayerPrefs.GetFloat("MasterVolume", 1f);
        AudioListener.volume = savedVol;
        if (volumeSlider != null)
        {
            volumeSlider.value = savedVol;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
        UpdateVolumeLabel(savedVol);

        // Muat pengaturan Fullscreen
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
    }

    // --- FUNGSI TOMBOL HIGH SCORE ---
    public void ToggleHighScore()
    {
        if (highScorePanel == null) return;

        // Tutup panel Settings jika sedang terbuka
        if (settingsPanel != null && settingsPanel.activeSelf)
            settingsPanel.SetActive(false);

        if (!highScorePanel.activeSelf)
        {
            highScorePanel.SetActive(true);
            highScorePanel.transform.SetAsLastSibling();
            if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
            activePanelRoutine = StartCoroutine(OpenHighScoreRoutine());
        }
        else
        {
            if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
            activePanelRoutine = StartCoroutine(PopOutWindow(highScorePanel));
        }
    }

    public void ResetHighScore()
    {
        PlayerPrefs.SetInt("HighestWave", 1);
        PlayerPrefs.SetInt("TotalEnemiesDefeated", 0);
        PlayerPrefs.Save();

        if (highScorePanel != null && highScorePanel.activeSelf)
        {
            if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
            activePanelRoutine = StartCoroutine(OpenHighScoreRoutine());
        }
    }

    // --- FUNGSI TOMBOL SETTINGS ---
    public void ToggleSettings()
    {
        if (settingsPanel == null) return;

        // Tutup panel High Score jika sedang terbuka
        if (highScorePanel != null && highScorePanel.activeSelf)
            highScorePanel.SetActive(false);

        if (!settingsPanel.activeSelf)
        {
            settingsPanel.SetActive(true);
            settingsPanel.transform.SetAsLastSibling();
            if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
            activePanelRoutine = StartCoroutine(PopInWindow(settingsPanel.transform));
        }
        else
        {
            if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
            activePanelRoutine = StartCoroutine(PopOutWindow(settingsPanel));
        }
    }

    public void SetVolume(float val)
    {
        AudioListener.volume = val;
        PlayerPrefs.SetFloat("MasterVolume", val);
        UpdateVolumeLabel(val);
    }

    private void UpdateVolumeLabel(float val)
    {
        if (volumeValueText != null)
        {
            volumeValueText.text = Mathf.RoundToInt(val * 100f) + "%";
        }
    }

    public void SetFullscreen(bool isFull)
    {
        Screen.fullScreen = isFull;
    }

    // --- FUNGSI TOMBOL EXIT GAME ---
    public void QuitGame()
    {
        Debug.Log("Keluar dari Towering Rogue...");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // --- COROUTINE ANIMASI JUICY ---
    private IEnumerator OpenHighScoreRoutine()
    {
        yield return StartCoroutine(PopInWindow(highScorePanel.transform));

        int targetWave = PlayerPrefs.GetInt("HighestWave", 1);
        int targetKills = PlayerPrefs.GetInt("TotalEnemiesDefeated", 0);

        float duration = 0.45f;
        float elapsed = 0f;

        // Efek angka berputar naik (Rolling Counter)
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            int currentWave = Mathf.RoundToInt(Mathf.Lerp(0, targetWave, t));
            int currentKills = Mathf.RoundToInt(Mathf.Lerp(0, targetKills, t));

            if (highScoreText != null)
            {
                highScoreText.text = $"<size=120%>REKOR BERTAHAN</size>\n\n" +
                                     $"<color=#FFD700>WAVE TERTINGGI : {currentWave}</color>\n" +
                                     $"MUSUH DIKALAHKAN : {currentKills}";
            }
            yield return null;
        }

        if (highScoreText != null)
        {
            highScoreText.text = $"<size=120%>REKOR BERTAHAN</size>\n\n" +
                                 $"<color=#FFD700>WAVE TERTINGGI : {targetWave}</color>\n" +
                                 $"MUSUH DIKALAHKAN : {targetKills}";
        }
    }

    private IEnumerator PopInWindow(Transform window)
    {
        float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scale = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            window.localScale = Vector3.one * scale;
            yield return null;
        }
        window.localScale = Vector3.one;
    }

    private IEnumerator PopOutWindow(GameObject windowObj)
    {
        Transform window = windowObj.transform;
        float duration = 0.18f;
        float elapsed = 0f;
        Vector3 startScale = window.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            window.localScale = Vector3.Lerp(startScale, Vector3.zero, t * t);
            yield return null;
        }

        window.localScale = Vector3.one;
        windowObj.SetActive(false);
    }
}