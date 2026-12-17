using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SimpleMenuManager : MonoBehaviour
{
    [Header("Referensi UI")]
    public GameObject menuCanvas;
    public GameObject gameplayCanvas; 
    public CanvasGroup fadePanel;
    public GameObject swordCursor;

    [Header("Pengaturan")]
    public float fadeSpeed = 1.5f;

    private void Start()
    {
        // 1. KUNCI WAKTU SEPENUHNYA! Game akan membeku 100% di belakang menu
        Time.timeScale = 0f; 

        fadePanel.alpha = 0; 
        fadePanel.gameObject.SetActive(false);
        gameplayCanvas.SetActive(false);
        
        if (swordCursor != null) swordCursor.SetActive(false); 
    }

    public void OnHoverEnter(RectTransform buttonRect)
    {
        swordCursor.SetActive(true);
        swordCursor.transform.position = buttonRect.position - new Vector3(200f, 0, 0);
    }

    public void OnHoverExit()
    {
        swordCursor.SetActive(false);
    }

    public void PlayGame()
    {
        if (swordCursor != null) swordCursor.SetActive(false); 
        StartCoroutine(FadeTransition());
    }

    private IEnumerator FadeTransition()
    {
        fadePanel.gameObject.SetActive(true);
        
        // 2. KARENA WAKTU BEKU, KITA WAJIB PAKAI unscaledDeltaTime UNTUK ANIMASI FADE
        // Jika pakai deltaTime biasa, layarnya akan nyangkut warna hitam selamanya!
        while (fadePanel.alpha < 1f)
        {
            fadePanel.alpha += Time.unscaledDeltaTime * fadeSpeed;
            yield return null;
        }

        // --- SAAT LAYAR GELAP GULITA ---
        menuCanvas.SetActive(false);
        gameplayCanvas.SetActive(true);
        
        // 3. JALANKAN KEMBALI WAKTU GAME! Musuh dan siang/malam mulai berjalan
        Time.timeScale = 1f; 
        // -------------------------------

        // Layar mulai terang (sekarang bisa pakai deltaTime normal karena waktu sudah jalan)
        while (fadePanel.alpha > 0f)
        {
            fadePanel.alpha -= Time.deltaTime * fadeSpeed;
            yield return null;
        }

        fadePanel.gameObject.SetActive(false);
    }
}