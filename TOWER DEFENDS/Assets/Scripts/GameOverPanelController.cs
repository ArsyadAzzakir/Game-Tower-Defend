using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;

public class GameOverPanelController : MonoBehaviour
{
    [Header("Referensi Teks di GameOverPanel")]
    public TextMeshProUGUI waveReachedText;
    public TextMeshProUGUI bestWaveText;

    [Header("Sumber Angka Wave (Teks Wave di Pita Atas)")]
    [Tooltip("Tarik Text (TMP) yang menampilkan tulisan 'Wave 1', 'Wave 10', dst di WadahPita")]
    public TextMeshProUGUI hudWaveText;

    private void OnEnable()
    {
        int currentWave = ReadCurrentWaveFromHUD();
        UpdateWaveDisplay(currentWave);
    }

    public void UpdateWaveDisplay(int waveReached)
    {
        bool isNewBest = HighScorePanelController.TryRecordWave(waveReached);
        int bestWave = HighScorePanelController.GetBestWave();

        if (waveReachedText != null)
        {
            waveReachedText.text = $"WAVE REACHED : {waveReached}";
        }

        if (bestWaveText != null)
        {
            bestWaveText.text = isNewBest
                ? $"NEW BEST : {bestWave}"
                : $"BEST WAVE : {bestWave}";
        }
    }

    private int ReadCurrentWaveFromHUD()
    {
        if (hudWaveText == null)
        {
            Debug.LogWarning("Hud Wave Text belum diisi di GameOverPanelController!");
            return 1;
        }

        Match match = Regex.Match(hudWaveText.text, @"\d+");
        if (match.Success && int.TryParse(match.Value, out int parsedWave))
        {
            return Mathf.Max(1, parsedWave);
        }

        return 1;
    }
}