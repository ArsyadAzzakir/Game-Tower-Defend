using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class StylishMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Mode Elemen")]
    [Tooltip("Matikan centang ini untuk Judul Panel atau teks skor statis agar ikut meluncur masuk tapi tidak bisa di-hover")]
    public bool allowHover = true;

    [Header("Referensi Teks (Opsional)")]
    public TextMeshProUGUI labelText;

    [Header("Warna Teks")]
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(0.45f, 0.90f, 1f, 1f);

    [Header("Efek Gerak Hover & Klik")]
    public float hoverShiftX = 18f;
    public float hoverScale = 1.07f;
    public float pressScale = 0.94f;
    public float animSpeed = 16f;

    private StylishOverlayMenu ownerMenu;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    private Vector2 baseAnchoredPos;
    private Vector3 baseScale = Vector3.one;
    private float slideOffset = 120f;

    private bool isInitialized = false;
    private bool isEntering = false;
    private bool isHovered = false;
    private bool isPressed = false;

    public void Initialize(StylishOverlayMenu menu, float enterOffset)
    {
        ownerMenu = menu;
        slideOffset = enterOffset;

        if (isInitialized) return;
        isInitialized = true;

        rectTransform = GetComponent<RectTransform>();
        baseAnchoredPos = rectTransform.anchoredPosition;
        baseScale = rectTransform.localScale;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (labelText == null) labelText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void SetHiddenState()
    {
        isEntering = true;
        isHovered = false;
        isPressed = false;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = baseAnchoredPos + new Vector2(-slideOffset, 0f);
            rectTransform.localScale = baseScale;
        }
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (labelText != null && allowHover) labelText.color = normalColor;
    }

    public IEnumerator AnimateIn(float duration, float delay)
    {
        isEntering = true;

        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        Vector2 startPos = baseAnchoredPos + new Vector2(-slideOffset, 0f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float c1 = 1.4f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPos, baseAnchoredPos, easeBack);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Clamp01(t * 1.5f);
            }

            yield return null;
        }

        if (rectTransform != null) rectTransform.anchoredPosition = baseAnchoredPos;
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        isEntering = false;
    }

    public void SetFadeOutProgress(float t)
    {
        isEntering = true;
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = Vector2.Lerp(baseAnchoredPos, baseAnchoredPos + new Vector2(-slideOffset * 0.6f, 0f), t);
        }
        if (canvasGroup != null)
        {
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
        }
    }

    public void ForceHoverVisual(bool active)
    {
        if (!allowHover) return;

        isHovered = active;
        isPressed = false;

        if (active && ownerMenu != null)
        {
            ownerMenu.OnButtonHovered(this);
        }
    }

    private void Update()
    {
        if (!isInitialized || isEntering || !allowHover) return;

        Vector2 targetPos = baseAnchoredPos + (isHovered ? new Vector2(hoverShiftX, 0f) : Vector2.zero);
        rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, Time.unscaledDeltaTime * animSpeed);

        float scaleMult = isPressed ? pressScale : (isHovered ? hoverScale : 1f);
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, baseScale * scaleMult, Time.unscaledDeltaTime * animSpeed);

        if (labelText != null)
        {
            Color targetCol = isHovered ? hoverColor : normalColor;
            labelText.color = Color.Lerp(labelText.color, targetCol, Time.unscaledDeltaTime * animSpeed);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!allowHover) return;
        isHovered = true;
        if (ownerMenu != null) ownerMenu.OnButtonHovered(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!allowHover) return;
        isHovered = false;
        isPressed = false;
        if (ownerMenu != null) ownerMenu.OnButtonUnhovered(this);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!allowHover) return;
        isPressed = true;
        AudioManager.main?.PlayUIClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!allowHover) return;
        isPressed = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!allowHover) return;
        isHovered = true;
        if (ownerMenu != null) ownerMenu.OnButtonHovered(this);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (!allowHover) return;
        isHovered = false;
        if (ownerMenu != null) ownerMenu.OnButtonUnhovered(this);
    }
}