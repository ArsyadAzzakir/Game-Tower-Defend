using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager main;

    [Header("Referensi UI")]
    public RectTransform panelRect;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descText;
    public GameObject priceBox;
    public Image priceBoxImage;
    public TextMeshProUGUI priceText;

    [Header("Warna Kotak Harga")]
    public Color affordableColor = new Color(0.85f, 0.56f, 0.08f, 1f);
    public Color cantAffordColor = new Color(0.82f, 0.18f, 0.18f, 1f);

    [Header("Posisi & Animasi Pop-Up")]
    public Vector2 offsetFromCard = new Vector2(0f, 130f);
    public float popSpeed = 18f;

    private bool isShowing = false;
    private int activePrice = 0;
    private Vector3 targetScale = Vector3.zero;

    private void Awake()
    {
        main = this;
        if (panelRect == null) panelRect = GetComponent<RectTransform>();
        panelRect.localScale = Vector3.zero;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!isShowing) return;

        panelRect.localScale = Vector3.Lerp(panelRect.localScale, targetScale, Time.unscaledDeltaTime * popSpeed);

        if (activePrice > 0)
        {
            UpdatePriceColor();
        }
    }

    public void Show(string title, string description, int price, RectTransform anchorTarget)
    {
        gameObject.SetActive(true);
        isShowing = true;
        activePrice = price;

        titleText.text = title;
        descText.text = description;

        if (price > 0)
        {
            if (priceBox != null) priceBox.SetActive(true);
            if (priceText != null) priceText.text = price + "G";
            UpdatePriceColor();
        }
        else
        {
            if (priceBox != null) priceBox.SetActive(false);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);

        if (anchorTarget != null)
        {
            panelRect.position = anchorTarget.position + (Vector3)offsetFromCard;
        }

        panelRect.localScale = new Vector3(0.8f, 0.8f, 1f);
        targetScale = Vector3.one;
    }

    private void UpdatePriceColor()
    {
        if (priceBoxImage == null) return;

        bool canAfford = true;
        priceBoxImage.color = canAfford ? affordableColor : cantAffordColor;
    }

    public void Hide()
    {
        isShowing = false;
        activePrice = 0;
        targetScale = Vector3.zero;
        gameObject.SetActive(false);
    }
}