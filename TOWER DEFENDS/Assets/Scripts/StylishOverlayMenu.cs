using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StylishOverlayMenu : MonoBehaviour
{
    [Header("Referensi Elemen Visual")]
    public Image backdropDim;
    public RectTransform diagonalStripe;
    public RectTransform highlightBar;
    public List<StylishMenuButton> menuButtons = new List<StylishMenuButton>();

    [Header("Pengaturan Warna & Transparansi")]
    [Range(0f, 1f)] public float targetBackdropAlpha = 0.58f;

    [Header("Pengaturan Animasi Masuk & Keluar")]
    public float openDuration = 0.32f;
    public float closeDuration = 0.20f;
    public float buttonStaggerDelay = 0.045f;
    public float stripeSlideOffset = 750f;
    public float buttonSlideOffset = 120f;

    [Header("Pengaturan Bar Penyorot")]
    public float highlightMoveSpeed = 18f;
    public float highlightExpandSpeed = 16f;
    [Tooltip("Geser halus posisi bar ke atas (+) atau bawah (-) jika perlu penyesuaian mikro")]
    public float highlightYOffset = 0f;
    public bool playSoundOnEnable = true;

    private bool initialized = false;
    private bool isOpen = false;
    private Vector2 stripeBasePos;
    private Vector2 stripeHiddenPos;
    private CanvasGroup highlightCanvasGroup;
    private Image highlightImage;

    private StylishMenuButton currentHoveredButton;
    private float targetHighlightY;
    private bool showHighlightBar = false;
    private Coroutine transitionRoutine;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        InitializeLayout();
    }

    private void OnEnable()
{
    if (!isOpen)
    {
        Open(playSoundOnEnable);
    }
}

    private void OnDisable()
    {
        isOpen = false;
        showHighlightBar = false;
        currentHoveredButton = null;
        transitionRoutine = null;
    }

    private void InitializeLayout()
    {
        if (initialized) return;
        initialized = true;

        if (diagonalStripe != null)
        {
            stripeBasePos = diagonalStripe.anchoredPosition;
            Vector2 slideDir = new Vector2(-0.85f, 0.5f).normalized;
            stripeHiddenPos = stripeBasePos + slideDir * stripeSlideOffset;
        }

        if (highlightBar != null)
        {
            highlightImage = highlightBar.GetComponent<Image>();
            if (highlightImage != null) highlightImage.raycastTarget = false;

            highlightCanvasGroup = highlightBar.GetComponent<CanvasGroup>();
            if (highlightCanvasGroup == null) highlightCanvasGroup = highlightBar.gameObject.AddComponent<CanvasGroup>();
            highlightCanvasGroup.blocksRaycasts = false;
            highlightCanvasGroup.interactable = false;
            highlightCanvasGroup.alpha = 0f;
            highlightBar.localScale = new Vector3(1f, 0f, 1f);
        }

        if (menuButtons.Count == 0)
        {
            menuButtons.AddRange(GetComponentsInChildren<StylishMenuButton>(true));
        }

        foreach (StylishMenuButton btn in menuButtons)
        {
            if (btn != null) btn.Initialize(this, buttonSlideOffset);
        }
    }

    private void Update()
    {
        if (!isOpen || highlightBar == null) return;

        // Pakai localPosition agar posisi Y selalu sinkron tanpa terpengaruh perbedaan Anchor
        Vector3 pos = highlightBar.localPosition;
        pos.y = Mathf.Lerp(pos.y, targetHighlightY, Time.unscaledDeltaTime * highlightMoveSpeed);
        highlightBar.localPosition = pos;

        float targetScaleY = showHighlightBar ? 1f : 0f;
        float targetAlpha = showHighlightBar ? 1f : 0f;

        Vector3 scale = highlightBar.localScale;
        scale.y = Mathf.Lerp(scale.y, targetScaleY, Time.unscaledDeltaTime * highlightExpandSpeed);
        highlightBar.localScale = scale;

        if (highlightCanvasGroup != null)
        {
            highlightCanvasGroup.alpha = Mathf.Lerp(highlightCanvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * highlightExpandSpeed);
        }
    }

    public void Open() => Open(true);

public void Open(bool playSound)
{
    if (isOpen) return; // Cegah dipanggil dobel dalam frame yang sama

    isOpen = true;
    if (!gameObject.activeSelf)
    {
        gameObject.SetActive(true);
    }
    InitializeLayout();

    if (playSound)
    {
        AudioManager.main?.PlayMenuOpen();
    }

    showHighlightBar = false;
    currentHoveredButton = null;

    if (transitionRoutine != null) StopCoroutine(transitionRoutine);
    transitionRoutine = StartCoroutine(OpenRoutine());
}

    public void Close(Action onComplete = null)
    {
        if (!gameObject.activeInHierarchy)
        {
            isOpen = false;
            onComplete?.Invoke();
            return;
        }

        isOpen = false;
        showHighlightBar = false;

        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(CloseRoutine(onComplete));
    }

    public void SwitchTo(StylishOverlayMenu nextMenu)
    {
        Close(() =>
        {
            if (nextMenu != null) nextMenu.Open();
        });
    }

    public void OnButtonHovered(StylishMenuButton button)
    {
        if (!isOpen || button == null) return;

        currentHoveredButton = button;
        showHighlightBar = true;

        if (highlightBar != null && highlightBar.parent is RectTransform parentRect)
        {
            // Kunci ke titik tengah visual huruf yang tampil (textBounds), bukan kotak kosong tombol
            Vector3 worldCenter = button.transform.position;
            if (button.labelText != null)
            {
                if (button.labelText.textBounds.size.y <= 0.001f)
                {
                    button.labelText.ForceMeshUpdate();
                }

                if (button.labelText.textBounds.size.y > 0.001f)
                {
                    worldCenter = button.labelText.transform.TransformPoint(button.labelText.textBounds.center);
                }
            }

            Vector3 localPos = parentRect.InverseTransformPoint(worldCenter);
            float pivotCorrection = (highlightBar.pivot.y - 0.5f) * highlightBar.rect.height;
            targetHighlightY = localPos.y + pivotCorrection + highlightYOffset;

            if (highlightCanvasGroup != null && highlightCanvasGroup.alpha < 0.05f)
            {
                Vector3 p = highlightBar.localPosition;
                p.y = targetHighlightY;
                highlightBar.localPosition = p;
            }
        }
    }

    public void OnButtonUnhovered(StylishMenuButton button)
    {
        if (currentHoveredButton == button)
        {
            currentHoveredButton = null;
            showHighlightBar = false;
        }
    }

    private IEnumerator OpenRoutine()
    {
        SetBackdropAlpha(0f);
        if (diagonalStripe != null) diagonalStripe.anchoredPosition = stripeHiddenPos;

        if (highlightBar != null)
        {
            highlightBar.localScale = new Vector3(1f, 0f, 1f);
            if (highlightCanvasGroup != null) highlightCanvasGroup.alpha = 0f;
        }

        foreach (StylishMenuButton btn in menuButtons)
        {
            if (btn != null) btn.SetHiddenState();
        }

        for (int i = 0; i < menuButtons.Count; i++)
        {
            if (menuButtons[i] != null)
            {
                StartCoroutine(menuButtons[i].AnimateIn(0.26f, i * buttonStaggerDelay));
            }
        }

        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);
            float easeExpo = 1f - Mathf.Pow(2f, -10f * t);

            SetBackdropAlpha(Mathf.Lerp(0f, targetBackdropAlpha, t));

            if (diagonalStripe != null)
            {
                diagonalStripe.anchoredPosition = Vector2.LerpUnclamped(stripeHiddenPos, stripeBasePos, easeExpo);
            }

            yield return null;
        }

        SetBackdropAlpha(targetBackdropAlpha);
        if (diagonalStripe != null) diagonalStripe.anchoredPosition = stripeBasePos;

        foreach (StylishMenuButton btn in menuButtons)
        {
            if (btn != null && btn.allowHover)
            {
                btn.ForceHoverVisual(true);
                break;
            }
        }

        transitionRoutine = null;
    }

    private IEnumerator CloseRoutine(Action onComplete)
    {
        foreach (StylishMenuButton btn in menuButtons)
        {
            if (btn != null) btn.ForceHoverVisual(false);
        }

        float startAlpha = backdropDim != null ? backdropDim.color.a : 0f;
        Vector2 startStripePos = diagonalStripe != null ? diagonalStripe.anchoredPosition : Vector2.zero;

        float elapsed = 0f;
        while (elapsed < closeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / closeDuration);
            float easeIn = t * t * t;

            SetBackdropAlpha(Mathf.Lerp(startAlpha, 0f, t));

            if (diagonalStripe != null)
            {
                diagonalStripe.anchoredPosition = Vector2.Lerp(startStripePos, stripeHiddenPos, easeIn);
            }

            if (highlightCanvasGroup != null)
            {
                highlightCanvasGroup.alpha = Mathf.Lerp(highlightCanvasGroup.alpha, 0f, t * 2f);
            }

            foreach (StylishMenuButton btn in menuButtons)
            {
                if (btn != null) btn.SetFadeOutProgress(easeIn);
            }

            yield return null;
        }

        gameObject.SetActive(false);
        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private void SetBackdropAlpha(float a)
    {
        if (backdropDim == null) return;
        Color c = backdropDim.color;
        c.a = a;
        backdropDim.color = c;
    }
}