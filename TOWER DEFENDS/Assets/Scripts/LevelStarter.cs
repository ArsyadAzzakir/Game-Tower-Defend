using UnityEngine;
using System.Collections;

public class LevelStarter : MonoBehaviour
{
    public CanvasGroup fadePanel;
    public float fadeSpeed = 1.0f; // Sedikit diperlambat agar lebih anggun

    private void Awake()
    {
        // Kunci layar tertutup rapat bahkan sebelum frame pertama digambar
        if (fadePanel != null)
        {
            fadePanel.alpha = 1f;
        }
    }

    private void Start()
    {
        if (fadePanel != null)
        {
            StartCoroutine(FadeToClear());
        }
    }

    private IEnumerator FadeToClear()
    {
        // 1. Tunggu 1 frame & beri jeda 0.2 detik agar lonjakan lag pindah scene lewat dulu
        yield return null;
        yield return new WaitForSecondsRealtime(0.2f);

        // 2. Memudar perlahan (Mathf.Min mencegah lonjakan waktu memotong animasi)
        while (fadePanel.alpha > 0f)
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * fadeSpeed;
            fadePanel.alpha -= step;
            yield return null;
        }
        
        fadePanel.gameObject.SetActive(false); 
    }
}