using UnityEngine;
using TMPro;
using System.Collections; 

public class WaveNotifier : MonoBehaviour
{
    public static WaveNotifier main;

    [Header("UI Referensi")]
    public GameObject bannerObject;   
    public TextMeshProUGUI waveText;  
    
    [Header("Pengaturan Animasi")]
    public float tampilBerapaDetik = 2.5f; 
    public float kecepatanSlide = 2f;      

    private RectTransform bannerRect;
    private CanvasGroup canvasGroup;
    private Vector2 posisiTengah;
    private Vector2 posisiAtas;

    private void Awake()
    {
        main = this;
        
        bannerRect = bannerObject.GetComponent<RectTransform>();
        
        canvasGroup = bannerObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = bannerObject.AddComponent<CanvasGroup>();

        posisiTengah = bannerRect.anchoredPosition;
        posisiAtas = new Vector2(posisiTengah.x, posisiTengah.y + 800f);
        
        bannerRect.anchoredPosition = posisiAtas;
        canvasGroup.alpha = 0f; 
        bannerObject.SetActive(false); 
    }

    // Parameter isEliteWave tetap dibiarkan agar EnemySpawner tidak error, tapi efek teksnya dihapus
    public void TampilkanNotif(int angkaWave, bool isEliteWave = false)
    {
        StopAllCoroutines(); 
        StartCoroutine(MainkanAnimasi(angkaWave));
    }

    private IEnumerator MainkanAnimasi(int angkaWave)
    {
        waveText.text = "WAVE " + angkaWave;
        
        bannerRect.anchoredPosition = posisiAtas;
        canvasGroup.alpha = 0f;
        bannerObject.SetActive(true);

        float progress = 0;
        while (progress < 1)
        {
            progress += Time.deltaTime * kecepatanSlide;
            float kurva = Mathf.SmoothStep(0, 1, progress);
            
            bannerRect.anchoredPosition = Vector2.Lerp(posisiAtas, posisiTengah, kurva);
            canvasGroup.alpha = kurva; 
            
            yield return null; 
        }
        
        bannerRect.anchoredPosition = posisiTengah;
        canvasGroup.alpha = 1f;

        yield return new WaitForSeconds(tampilBerapaDetik);

        progress = 0;
        while (progress < 1)
        {
            progress += Time.deltaTime * kecepatanSlide;
            float kurva = Mathf.SmoothStep(0, 1, progress);
            
            bannerRect.anchoredPosition = Vector2.Lerp(posisiTengah, posisiAtas, kurva);
            canvasGroup.alpha = 1f - kurva; 
            
            yield return null;
        }

        bannerRect.anchoredPosition = posisiAtas;
        canvasGroup.alpha = 0f;
        bannerObject.SetActive(false);
    }
}