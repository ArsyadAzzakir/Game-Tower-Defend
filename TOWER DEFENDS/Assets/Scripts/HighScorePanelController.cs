using UnityEngine;
using TMPro;

public class HighScorePanelController : MonoBehaviour
{
    public const string BEST_WAVE_KEY = "TR_BestWave";

    [Header("Referensi Teks Rekor")]
    public TextMeshProUGUI bestWaveText;

    private void OnEnable()
    {
        RefreshDisplay();
    }

    public static int GetBestWave()
    {
        return PlayerPrefs.GetInt(BEST_WAVE_KEY, 0);
    }

    public static bool TryRecordWave(int waveReached)
    {
        int currentBest = GetBestWave();
        if (waveReached > currentBest)
        {
            PlayerPrefs.SetInt(BEST_WAVE_KEY, waveReached);
            PlayerPrefs.Save();
            return true; // Rekor baru!
        }
        return false;
    }

    public void RefreshDisplay()
    {
        if (bestWaveText != null)
        {
            int best = GetBestWave();
            bestWaveText.text = best > 0 ? $"BEST WAVE : {best}" : "BEST WAVE : -";
        }
    }

    /// <summary>
    /// Pasang ke OnClick tombol RESET RECORD (opsional)
    /// </summary>
    public void ResetHighScore()
    {
        PlayerPrefs.DeleteKey(BEST_WAVE_KEY);
        PlayerPrefs.Save();
        RefreshDisplay();
    }
}