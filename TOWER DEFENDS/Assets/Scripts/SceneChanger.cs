using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneChanger : MonoBehaviour
{
    [Header("UI Referensi")]
    public GameObject swordCursor;
    public CanvasGroup loadingPanelGroup; // Sekarang pakai Canvas Group
    public GameObject pawnAnimObject;     // Tarik objek "PawnAnim" ke sini

    private void Start()
    {
        Time.timeScale = 1f; 
        if (swordCursor != null) swordCursor.SetActive(false);
        
        if (loadingPanelGroup != null) 
        {
            loadingPanelGroup.alpha = 0f; // Mulai dari transparan
            loadingPanelGroup.gameObject.SetActive(false);
        }
        if (pawnAnimObject != null) pawnAnimObject.SetActive(false);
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
        StartCoroutine(LoadLevelAsync("SampleScene")); 
    }

    private IEnumerator LoadLevelAsync(string sceneName)
    {
        if (loadingPanelGroup != null) 
        {
            loadingPanelGroup.gameObject.SetActive(true);
            while (loadingPanelGroup.alpha < 1f)
            {
                loadingPanelGroup.alpha += Time.unscaledDeltaTime * 2f; 
                yield return null;
            }
        }

        if (pawnAnimObject != null) pawnAnimObject.SetActive(true);

        // Biarkan animasi jalan 2 detik
        yield return new WaitForSecondsRealtime(2f);

        // MATIKAN KARAKTER tepat sebelum proses berat dimulai agar tidak terlihat macet
        if (pawnAnimObject != null) pawnAnimObject.SetActive(false);

        // Proses berat memuat memori dimulai di sini saat layar sudah hitam polos
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            yield return null;
        }
    }
}