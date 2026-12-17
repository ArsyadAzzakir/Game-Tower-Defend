using UnityEngine;
using TMPro;

public class OptionsMenuController : MonoBehaviour
{
    [Header("Referensi Teks Tombol di OptionsPanel")]
    public TextMeshProUGUI volumeText;
    public TextMeshProUGUI fullscreenText;

    private const string VOLUME_KEY = "TR_MasterVolume";
    private const string FULLSCREEN_KEY = "TR_Fullscreen";

    private float currentVolume = 1f;
    private bool isFullscreen = true;

    private void Awake()
    {
        // Muat pengaturan terakhir yang tersimpan saat game mulai
        currentVolume = PlayerPrefs.GetFloat(VOLUME_KEY, 1f);
        isFullscreen = PlayerPrefs.GetInt(FULLSCREEN_KEY, Screen.fullScreen ? 1 : 0) == 1;

        ApplySettings();
    }

    private void OnEnable()
    {
        RefreshLabels();
    }

    /// <summary>
    /// Pasang ke OnClick tombol VOLUME: klik berulang 100% -> 80% -> 60% -> 40% -> 20% -> 0% -> 100%
    /// </summary>
    public void CycleVolume()
    {
        int step = Mathf.RoundToInt(currentVolume * 5f);
        step = (step - 1 + 6) % 6; // Turun 20% tiap klik, kembali ke 100% setelah 0%
        currentVolume = step / 5f;

        PlayerPrefs.SetFloat(VOLUME_KEY, currentVolume);
        PlayerPrefs.Save();

        ApplySettings();
        RefreshLabels();
    }

    /// <summary>
    /// Pasang ke OnClick tombol FULLSCREEN
    /// </summary>
    public void ToggleFullscreen()
    {
        isFullscreen = !isFullscreen;

        PlayerPrefs.SetInt(FULLSCREEN_KEY, isFullscreen ? 1 : 0);
        PlayerPrefs.Save();

        ApplySettings();
        RefreshLabels();
    }

    private void ApplySettings()
    {
        AudioListener.volume = currentVolume;
        Screen.fullScreen = isFullscreen;
    }

    private void RefreshLabels()
    {
        if (volumeText != null)
        {
            int pct = Mathf.RoundToInt(currentVolume * 100f);
            volumeText.text = pct == 0 ? "VOLUME : MUTE" : $"VOLUME : {pct}%";
        }

        if (fullscreenText != null)
        {
            fullscreenText.text = isFullscreen ? "FULLSCREEN : ON" : "FULLSCREEN : OFF";
        }
    }
}