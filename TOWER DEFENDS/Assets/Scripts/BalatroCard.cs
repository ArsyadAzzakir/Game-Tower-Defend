using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BalatroCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static BalatroCard activeCard;

    [Header("Data Kartu Saat Ini")]
    public CardDefinition cardData;
    public bool isSelected = false;
    public bool isSaved = false;      // Status apakah kartu sedang disimpan/dikunci
    public bool isDragging = false;

    [Header("Efek Mengambang & Juiciness")]
    public float floatSpeed = 2.5f;
    public float floatAmplitude = 6f;
    public float swayAngle = 2.5f;
    public float hoverScale = 1.22f;
    public float hoverYOffset = 25f;
    public float selectYOffset = 45f;
    public float savedYOffset = 12f;  // Sedikit naik saat disimpan
    public float tiltPower = 18f;
    public float smoothSpeed = 14f;

    private RectTransform rectTransform;
    private Image cardImage;
    private CardTooltipTrigger tooltipTrigger;
    private float targetX = 0f;
    private float baseY = 0f;
    private float randomPhase;
    private bool isHovered = false;
    private Vector2 pointerLocalPos;
    private float clickBounce = 0f;
    private bool isConsuming = false;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        cardImage = GetComponent<Image>();
        tooltipTrigger = GetComponent<CardTooltipTrigger>();
        randomPhase = Random.Range(0f, 100f);
        rectTransform.localScale = Vector3.zero;
    }

    public void SetupCard(CardDefinition data)
    {
        cardData = data;
        if (cardImage != null)
        {
            cardImage.sprite = data.cardSprite;
            cardImage.SetNativeSize();
        }
        clickBounce = 0.35f;

        UpdateCardTooltip(data);
    }

    private void UpdateCardTooltip(CardDefinition data)
    {
        if (tooltipTrigger == null) tooltipTrigger = GetComponent<CardTooltipTrigger>();
        if (tooltipTrigger == null || data == null) return;

        string unitKey = data.unitType.ToString().ToLower();
        int price = BuffManager.main != null
            ? BuffManager.main.GetDiscountedPrice(data.basePrice)
            : data.basePrice;

        if (unitKey.Contains("archer"))
        {
            tooltipTrigger.SetupTooltip(
                "Archer",
                "Backline ranged sniper.\n<color=#DC2626>100</color> DMG • <color=#1D4ED8>1s</color> CD • <color=#15803D>3</color> Range",
                price
            );
        }
        else if (unitKey.Contains("lancer"))
        {
            tooltipTrigger.SetupTooltip(
                "Lancer",
                "Single-target <color=#B45309>Cross (+)</color> strike.\n<color=#DC2626>200</color> DMG • <color=#1D4ED8>1.5s</color> CD • <color=#15803D>2</color> Range",
                price
            );
        }
        else if (unitKey.Contains("monk"))
        {
            tooltipTrigger.SetupTooltip(
                "Monk",
                "Explosive <color=#7E22CE>AoE</color> crowd sweeper.\n<color=#DC2626>300</color> DMG • <color=#1D4ED8>2s</color> CD • <color=#15803D>2</color> Range",
                price
            );
        }
        else if (unitKey.Contains("knight"))
        {
            tooltipTrigger.SetupTooltip(
                "Knight",
                "Path tank (<color=#15803D>4000 HP</color>), <color=#B45309>Piercing</color> slash.\n<color=#DC2626>250</color> DMG • <color=#1D4ED8>1.5s</color> CD • <color=#15803D>1</color> Range",
                price
            );
        }
        else if (unitKey.Contains("pawn"))
        {
            tooltipTrigger.SetupTooltip(
                "Pawn Miner",
                "Economy miner.\n<color=#B45309>+3 Gold</color> • <color=#1D4ED8>4s</color> CD • <color=#15803D>Grass</color> Tile",
                price
            );
        }
        else
        {
            tooltipTrigger.SetupTooltip(data.unitType.ToString(), "Unit pertahanan.", price);
        }
    }

    public void SetTargetX(float xPos)
    {
        targetX = xPos;
    }

    private void Update()
    {
        // Bekukan seluruh animasi kartu saat game di-Pause / Draft / Game Over
        if (isConsuming || Time.timeScale == 0f) return;

        float time = Time.time * floatSpeed + randomPhase;
        float idleY = Mathf.Sin(time) * floatAmplitude;
        float targetY = baseY + idleY;

        if (isSelected)
            targetY = baseY + selectYOffset;
        else if (isHovered)
            targetY = baseY + hoverYOffset;
        else if (isSaved)
            targetY = baseY + savedYOffset;

        if (!isDragging)
        {
            Vector2 targetPos = new Vector2(targetX, targetY);
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, Time.deltaTime * smoothSpeed);
        }

        clickBounce = Mathf.Lerp(clickBounce, 0f, Time.deltaTime * 15f);
        float targetScale = (isHovered || isSelected || isDragging ? hoverScale : 1f) + clickBounce;
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, Vector3.one * targetScale, Time.deltaTime * smoothSpeed);

        Quaternion targetRot;
        if (isHovered && !isDragging)
        {
            float normalizedX = Mathf.Clamp(pointerLocalPos.x / (rectTransform.rect.width * 0.5f), -1f, 1f);
            float normalizedY = Mathf.Clamp(pointerLocalPos.y / (rectTransform.rect.height * 0.5f), -1f, 1f);
            targetRot = Quaternion.Euler(-normalizedY * tiltPower, normalizedX * tiltPower, -normalizedX * (tiltPower * 0.4f));
        }
        else
        {
            float idleRotZ = Mathf.Cos(time * 0.8f) * swayAngle;
            targetRot = Quaternion.Euler(0f, 0f, idleRotZ);
        }

        rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, targetRot, Time.deltaTime * smoothSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cardData != null) UpdateCardTooltip(cardData);
        if (Time.timeScale == 0f) return;
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (Time.timeScale == 0f) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out pointerLocalPos);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isDragging || isConsuming || Time.timeScale == 0f) return;

        // KLIK KANAN PADA KARTU = SIMPAN / KUNCI KARTU (HOLD)
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            ToggleSaveCard();
            return;
        }

        // KLIK KIRI PADA KARTU = PILIH UNTUK DIBANGUN KE MAP
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (tooltipTrigger != null && tooltipTrigger.ConsumeLongPress())
            {
                return;
            }

            clickBounce = 0.25f;
            AudioManager.main?.PlayCardFlip();

            if (isSelected)
            {
                BuildManager.main.CancelBuilding();
                return;
            }

            if (activeCard != null && activeCard != this)
            {
                activeCard.isSelected = false;
            }

            isSelected = true;
            activeCard = this;
            BuildManager.main.SelectUnitFromCard(cardData.unitType, cardData.basePrice);
        }
    }

    public void ToggleSaveCard()
    {
        isSaved = !isSaved;
        clickBounce = 0.2f;
        AudioManager.main?.PlayUIClick();

        if (cardImage != null)
        {
            cardImage.color = isSaved ? new Color(1f, 0.92f, 0.65f, 1f) : Color.white;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isConsuming || Time.timeScale == 0f) return;
        isDragging = true;
        transform.SetAsLastSibling();
        AudioManager.main?.PlayCardFlip();

        if (cardImage != null) cardImage.raycastTarget = false;

        if (activeCard != null && activeCard != this)
            activeCard.isSelected = false;

        isSelected = true;
        activeCard = this;
        BuildManager.main.SelectUnitFromCard(cardData.unitType, cardData.basePrice);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isConsuming || !isDragging || Time.timeScale == 0f) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform.parent as RectTransform, eventData.position, eventData.pressEventCamera, out Vector2 localPoint);
        rectTransform.anchoredPosition = localPoint;

        if (Mathf.Abs(rectTransform.anchoredPosition.y - baseY) < 100f)
        {
            List<BalatroCard> list = BalatroDeckManager.main.spawnedCards;
            int myIndex = list.IndexOf(this);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == this) continue;
                if (rectTransform.anchoredPosition.x > list[i].rectTransform.anchoredPosition.x && myIndex < i ||
                    rectTransform.anchoredPosition.x < list[i].rectTransform.anchoredPosition.x && myIndex > i)
                {
                    list.RemoveAt(myIndex);
                    list.Insert(i, this);
                    AudioManager.main?.PlayCardFlip();
                    break;
                }
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isConsuming || !isDragging) return;
        isDragging = false;

        if (cardImage != null) cardImage.raycastTarget = true;

        bool success = BuildManager.main.AttemptBuild();

        if (!success)
        {
            BuildManager.main.CancelBuilding();
        }
    }

    public static void ResetActiveCard()
    {
        if (activeCard != null)
        {
            activeCard.isSelected = false;
            activeCard = null;
        }
    }

    public static void ConsumeActiveCard()
    {
        if (activeCard != null)
        {
            BalatroCard cardToDestroy = activeCard;
            activeCard = null;
            BalatroDeckManager.main.RemoveCardFromTable(cardToDestroy);
            cardToDestroy.StartCoroutine(cardToDestroy.DestroyCardRoutine());
        }
    }

    private IEnumerator DestroyCardRoutine()
    {
        isConsuming = true;
        rectTransform.localScale = Vector3.one * 1.4f;
        while (rectTransform.localScale.x > 0.05f)
        {
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, Vector3.zero, Time.deltaTime * 18f);
            rectTransform.Rotate(0f, 0f, 360f * Time.deltaTime);
            yield return null;
        }
        Destroy(gameObject);
    }
}