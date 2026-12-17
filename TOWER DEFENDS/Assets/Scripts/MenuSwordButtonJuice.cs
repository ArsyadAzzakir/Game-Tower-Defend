using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MenuSwordButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerClickHandler
{
    [Header("Referensi Indikator Pedang")]
    public RectTransform swordIcon;
    public float extraSwordGap = 45f;

    [Header("Pengaturan Timing Kemunculan")]
    public float initialStartDelay = 0.2f;
    public float staggerDelay = 0.08f;

    [Header("Pengaturan Juice Tombol")]
    public float hoverScale = 1.12f;
    public float tiltPower = 12f;

    private RectTransform rectTransform;
    private Vector2 pointerLocalPos;
    private int myIndex;
    private bool isHovered = false;
    private bool isIntroPlaying = true;

    private static RectTransform activeSword;
    private static RectTransform currentTargetButton;
    private static float currentSwordGap = 45f;
    private static bool isSwordSlashing = false;
    private static MenuSwordButtonJuice masterUpdater;

    private static RectTransform autoLogoRect;
    private static Vector2 logoBasePos;
    private static Vector3 logoBaseScale; // Menyimpan ukuran Scale asli Logo dari Inspector

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        myIndex = transform.GetSiblingIndex();
        rectTransform.pivot = new Vector2(0.5f, 0.5f);

        if (transform.parent != null)
        {
            VerticalLayoutGroup vlg = transform.parent.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) vlg.enabled = true;
        }

        if (masterUpdater == null)
        {
            masterUpdater = this;

            if (swordIcon != null)
            {
                activeSword = swordIcon;
                activeSword.gameObject.SetActive(false);
            }

            GameObject foundLogo = GameObject.Find("Logo");
            if (foundLogo != null)
            {
                autoLogoRect = foundLogo.GetComponent<RectTransform>();
                if (autoLogoRect != null)
                {
                    logoBasePos = autoLogoRect.anchoredPosition;
                    logoBaseScale = autoLogoRect.localScale; // Kunci skala asli Logo
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (masterUpdater == this)
        {
            masterUpdater = null;
            activeSword = null;
            autoLogoRect = null;
        }
    }

    private void OnEnable()
    {
        isHovered = false;
        StartCoroutine(PlayStaggeredIntro());
    }

    private IEnumerator PlayStaggeredIntro()
    {
        isIntroPlaying = true;
        yield return null;

        rectTransform.localScale = Vector3.zero;

        float totalWait = initialStartDelay + (myIndex * staggerDelay);
        if (totalWait > 0f)
        {
            yield return new WaitForSecondsRealtime(totalWait);
        }

        if (myIndex == 0 && activeSword != null)
        {
            currentTargetButton = rectTransform;
            currentSwordGap = extraSwordGap;
            activeSword.gameObject.SetActive(true);
            activeSword.position = CalculateSwordWorldPos(rectTransform, extraSwordGap, 0f);
        }

        float duration = 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scale = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            rectTransform.localScale = Vector3.one * scale;
            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        isIntroPlaying = false;
    }

    private void Update()
    {
        if (!isIntroPlaying)
        {
            float targetScale = isHovered ? hoverScale : 1f;
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 14f);

            Quaternion targetRot = Quaternion.identity;
            if (isHovered)
            {
                float normX = Mathf.Clamp(pointerLocalPos.x / (rectTransform.rect.width * 0.5f), -1f, 1f);
                float normY = Mathf.Clamp(pointerLocalPos.y / (rectTransform.rect.height * 0.5f), -1f, 1f);
                targetRot = Quaternion.Euler(-normY * tiltPower, normX * tiltPower, -normX * 3f);
            }
            rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, targetRot, Time.unscaledDeltaTime * 14f);
        }

        if (masterUpdater == this)
        {
            // 1. ANIMASI LOGO DENGAN SKALA ASLI
            if (autoLogoRect != null)
            {
                float floatY = Mathf.Sin(Time.unscaledTime * 2.2f) * 8f;
                float breathMultiplier = 1f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.035f;
                float tiltZ = Mathf.Cos(Time.unscaledTime * 1.4f) * 2f;

                autoLogoRect.anchoredPosition = logoBasePos + new Vector2(0f, floatY);
                autoLogoRect.localScale = logoBaseScale * breathMultiplier; // Kalikan dengan skala asli
                autoLogoRect.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            }

            // 2. ANIMASI PEDANG
            if (activeSword != null && currentTargetButton != null && !isSwordSlashing)
            {
                float bobOffset = Mathf.Sin(Time.unscaledTime * 6f) * 8f;
                Vector3 targetWorldPos = CalculateSwordWorldPos(currentTargetButton, currentSwordGap, bobOffset);
                activeSword.position = Vector3.Lerp(activeSword.position, targetWorldPos, Time.unscaledDeltaTime * 16f);

                float swordTilt = Mathf.Cos(Time.unscaledTime * 6f) * 6f;
                activeSword.localRotation = Quaternion.Lerp(activeSword.localRotation, Quaternion.Euler(0f, 0f, swordTilt), Time.unscaledDeltaTime * 12f);
            }
        }
    }

    private Vector3 CalculateSwordWorldPos(RectTransform btn, float gap, float bob)
    {
        float lossyX = btn.lossyScale.x != 0 ? btn.lossyScale.x : 1f;
        float halfButtonWidth = (btn.rect.width > 0 ? btn.rect.width : 283f) * 0.5f;
        float totalLeftOffset = -(halfButtonWidth + gap) + bob;

        return btn.position + new Vector3(totalLeftOffset * lossyX, 0f, 0f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        rectTransform.localScale = Vector3.one * (hoverScale + 0.08f);

        currentTargetButton = rectTransform;
        currentSwordGap = extraSwordGap;

        if (activeSword != null && !activeSword.gameObject.activeSelf)
        {
            activeSword.gameObject.SetActive(true);
        }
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

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        StartCoroutine(SwordSlashAndPunch());
    }

    private IEnumerator SwordSlashAndPunch()
    {
        isSwordSlashing = true;
        rectTransform.localScale = Vector3.one * 0.9f;

        if (activeSword != null)
        {
            Vector3 startPos = activeSword.position;
            float lossyScaleX = transform.lossyScale.x != 0 ? transform.lossyScale.x : 1f;
            Vector3 thrustPos = startPos + new Vector3(35f * lossyScaleX, 0f, 0f);

            float elapsed = 0f;
            while (elapsed < 0.12f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / 0.12f;
                activeSword.position = Vector3.Lerp(startPos, thrustPos, t);
                activeSword.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.3f, t);
                yield return null;
            }

            activeSword.localScale = Vector3.one;
        }

        isSwordSlashing = false;
    }
}