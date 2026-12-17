using UnityEngine;
using UnityEngine.EventSystems;

public class CardTooltipTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler
{
    [Header("Isi Data Kartu")]
    public string cardTitle = "Archer";
    [TextArea(2, 4)]
    public string cardDescription = "Backline ranged sniper.\n<color=#DC2626>100</color> DMG • <color=#1D4ED8>1s</color> CD • <color=#15803D>3</color> Range";
    [Tooltip("Isi 0 jika ini Kartu Buff gratis agar kotak harga otomatis tersembunyi")]
    public int cardPrice = 10;

    [Header("Pengaturan Pemicu Tooltip")]
    [Tooltip("Durasi tekan tahan (detik) di tray sebelum tooltip muncul")]
    public float holdTimeToShow = 0.35f;
    [Tooltip("Biarkan MATI untuk kartu di tray (tekan tahan). Centang jika ingin pakai hover biasa (misal di kartu Draft)")]
    public bool showOnHoverInstead = false;

    private RectTransform rectTransform;
    private bool isHolding = false;
    private float holdTimer = 0f;
    private bool longPressTriggered = false;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        if (showOnHoverInstead || !isHolding || longPressTriggered) return;

        holdTimer += Time.unscaledDeltaTime;
        if (holdTimer >= holdTimeToShow)
        {
            longPressTriggered = true;
            ShowNow();
        }
    }

    public void SetupTooltip(string title, string desc, int price = 0)
    {
        cardTitle = title;
        cardDescription = desc;
        cardPrice = price;
    }

    // Dipanggil oleh BalatroCard agar lepas klik setelah tahan lama tidak ikut membangun tower
    public bool ConsumeLongPress()
    {
        if (longPressTriggered)
        {
            longPressTriggered = false;
            return true;
        }
        return false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (showOnHoverInstead || eventData.button != PointerEventData.InputButton.Left) return;

        isHolding = true;
        holdTimer = 0f;
        longPressTriggered = false;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (showOnHoverInstead) return;

        isHolding = false;
        holdTimer = 0f;

        if (longPressTriggered)
        {
            HideNow();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (showOnHoverInstead)
        {
            ShowNow();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHolding = false;
        holdTimer = 0f;
        HideNow();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Kalau pemain langsung menyeret kartu ke map, batalkan timer & sembunyikan tooltip
        isHolding = false;
        holdTimer = 0f;
        longPressTriggered = false;
        HideNow();
    }

    private void OnDisable()
    {
        isHolding = false;
        holdTimer = 0f;
        longPressTriggered = false;
        HideNow();
    }

    private void ShowNow()
    {
        if (TooltipManager.main != null)
        {
            TooltipManager.main.Show(cardTitle, cardDescription, cardPrice, rectTransform);
        }
    }

    private void HideNow()
    {
        if (TooltipManager.main != null)
        {
            TooltipManager.main.Hide();
        }
    }
}