using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardEditionEffect : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
{
    public enum Edition { Foil, Polychrome, RandomizeOnSpawn }

    [Header("Pengaturan Edisi Kilau")]
    public Edition cardEdition = Edition.Polychrome;
    [Range(0.1f, 0.8f)] public float shineOpacity = 0.35f;

    [Header("Referensi UI")]
    public RectTransform shineBar;          // Tarik objek ShineBar ke sini
    public Image cardBaseImage;             // (Opsional) Tarik Image background kartu ke sini

    [Header("Kecepatan Animasi")]
    public float sweepSpeed = 1.8f;         // Kecepatan kilau melintas otomatis
    public float sweepRange = 220f;         // Jarak tempuh kilau dari kiri ke kanan
    public float rainbowSpeed = 0.6f;       // Kecepatan perubahan warna Polychrome

    private Image shineImage;
    private Edition activeEdition;
    private Color originalBaseColor;
    private bool isHovered = false;
    private float hoverTargetX = 0f;
    private float timeOffset;

    private void Awake()
    {
        if (shineBar != null)
            shineImage = shineBar.GetComponent<Image>();

        if (cardBaseImage != null)
            originalBaseColor = cardBaseImage.color;

        timeOffset = Random.Range(0f, 10f);
    }

    private void OnEnable()
    {
        if (cardEdition == Edition.RandomizeOnSpawn)
            activeEdition = (Random.value > 0.5f) ? Edition.Polychrome : Edition.Foil;
        else
            activeEdition = cardEdition;
    }

    private void Update()
    {
        if (shineBar == null || shineImage == null) return;

        float time = Time.unscaledTime + timeOffset;

        // 1. Pergerakan Garis Kilau (Mengikuti kursor saat di-hover, atau melintas otomatis saat diam)
        float targetX;
        if (isHovered)
        {
            targetX = hoverTargetX;
        }
        else
        {
            // Gelombang melintas dari ujung kiri ke kanan kartu
            targetX = Mathf.Sin(time * sweepSpeed) * sweepRange;
        }

        Vector2 currentPos = shineBar.anchoredPosition;
        currentPos.x = Mathf.Lerp(currentPos.x, targetX, Time.unscaledDeltaTime * 12f);
        shineBar.anchoredPosition = currentPos;

        // 2. Pewarnaan Berdasarkan Edisi (Foil vs Polychrome)
        if (activeEdition == Edition.Polychrome)
        {
            // Putar nilai Hue (0 sampai 1) untuk menghasilkan warna pelangi mulus
            float hue = Mathf.Repeat(time * rainbowSpeed, 1f);
            Color polyColor = Color.HSVToRGB(hue, 0.65f, 1f);
            polyColor.a = shineOpacity;
            shineImage.color = polyColor;

            // Beri bias pelangi tipis pada dasar kartu
            if (cardBaseImage != null)
            {
                Color baseTint = Color.HSVToRGB(hue, 0.25f, 1f);
                cardBaseImage.color = Color.Lerp(originalBaseColor, baseTint, 0.5f);
            }
        }
        else if (activeEdition == Edition.Foil)
        {
            // Warna biru es metalik khas Foil
            shineImage.color = new Color(0.55f, 0.9f, 1f, shineOpacity);

            if (cardBaseImage != null)
            {
                cardBaseImage.color = Color.Lerp(originalBaseColor, new Color(0.8f, 0.95f, 1f, 1f), 0.35f);
            }
        }
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        isHovered = true;
        RectTransform cardRect = transform as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            cardRect, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
        {
            // Pantulkan posisi cahaya berlawanan dengan kemiringan kursor agar terasa seperti pantulan kaca
            hoverTargetX = -localPos.x * 1.4f;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }
}