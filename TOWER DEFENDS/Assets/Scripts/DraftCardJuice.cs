using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class DraftCardJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerDownHandler
{
    [Header("Pengaturan Kemunculan (Pop-In)")]
    public float delayPerCard = 0.12f; // Jeda muncul berurutan antar kartu

    [Header("Pengaturan Juiciness Balatro")]
    public float hoverScale = 1.15f;
    public float tiltPower = 15f;
    public float floatSpeed = 2.5f;
    public float floatAmplitude = 8f;
    public float smoothSpeed = 14f;

    private RectTransform rectTransform;
    private float baseY;
    private bool isIntroPlaying = true;
    private bool isHovered = false;
    private Vector2 pointerLocalPos;
    private float randomPhase;
    private float clickBounce = 0f;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        randomPhase = Random.Range(0f, 100f);
    }

    private void OnEnable()
    {
        isHovered = false;
        clickBounce = 0f;
        StartCoroutine(PlayStaggeredIntro());
    }

    private IEnumerator PlayStaggeredIntro()
    {
        isIntroPlaying = true;

        // Sembunyikan skala kartu ke 0 terlebih dahulu
        rectTransform.localScale = Vector3.zero;

        // Tunggu 1 frame agar Horizontal Layout Group di CardContainer selesai mengatur posisi X dan Y kartu
        yield return null;

        // Simpan posisi Y dasar setelah ditata oleh Layout Group
        baseY = rectTransform.anchoredPosition.y;

        // Deteksi urutan kartu secara otomatis (0 = kiri, 1 = tengah, 2 = kanan)
        int cardIndex = transform.GetSiblingIndex();

        // Turunkan posisi Y awal untuk efek melompat dari bawah
        rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, baseY - 120f);
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));

        // Tunggu giliran muncul sesuai urutan kartu (tetap jalan meski game di-pause)
        yield return new WaitForSecondsRealtime(cardIndex * delayPerCard);

        float duration = 0.38f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Efek membal elastis (EaseOutBack)
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scaleT = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            rectTransform.localScale = Vector3.one * scaleT;
            
            float currentY = Mathf.Lerp(baseY - 120f, baseY, scaleT);
            rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, currentY);
            rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, Quaternion.identity, t);

            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, baseY);
        isIntroPlaying = false;
    }

    private void Update()
    {
        if (isIntroPlaying) return;

        float time = Time.unscaledTime * floatSpeed + randomPhase;

        // 1. Efek Mengambang Vertikal (hanya mengubah sumbu Y agar posisi X dari Layout Group aman)
        float idleY = Mathf.Sin(time) * floatAmplitude;
        float hoverOffsetY = isHovered ? 20f : 0f;
        float targetY = Mathf.Lerp(rectTransform.anchoredPosition.y, baseY + idleY + hoverOffsetY, Time.unscaledDeltaTime * smoothSpeed);
        rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, targetY);

        // 2. Efek Membesar & Pantulan Klik
        clickBounce = Mathf.Lerp(clickBounce, 0f, Time.unscaledDeltaTime * 15f);
        float targetScale = (isHovered ? hoverScale : 1f) + clickBounce;
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * smoothSpeed);

        // 3. Efek Miring 3D (Tilt) mengikuti kursor
        Quaternion targetRot;
        if (isHovered)
        {
            float normX = Mathf.Clamp(pointerLocalPos.x / (rectTransform.rect.width * 0.5f), -1f, 1f);
            float normY = Mathf.Clamp(pointerLocalPos.y / (rectTransform.rect.height * 0.5f), -1f, 1f);
            targetRot = Quaternion.Euler(-normY * tiltPower, normX * tiltPower, -normX * (tiltPower * 0.35f));
        }
        else
        {
            float idleRotZ = Mathf.Cos(time * 0.8f) * 2f;
            targetRot = Quaternion.Euler(0f, 0f, idleRotZ);
        }

        rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, targetRot, Time.unscaledDeltaTime * smoothSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        clickBounce = 0.08f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out pointerLocalPos);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        clickBounce = -0.15f;
    }
}