using System.Collections;
using UnityEngine;
using TMPro;

public class SellableTower : MonoBehaviour
{
    private int buildPrice;
    private float refundPercentage = 0.5f; // Kembali uang 50%
    private float holdDuration = 0.5f;     // Waktu tahan klik kanan (detik)
    private float currentHoldTime = 0f;
    private bool isSelling = false;
    private bool isInitialized = false;

    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private Vector3 baseScale;
    private Collider2D myCollider;

    private void Awake()
    {
        baseScale = transform.localScale;
        myCollider = GetComponent<Collider2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].color;
        }
    }

    public void Setup(int price)
    {
        buildPrice = price;
        baseScale = transform.localScale;
        myCollider = GetComponent<Collider2D>();

        renderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].color;
        }
        isInitialized = true;
    }

    private void Update()
    {
        if (isSelling || !isInitialized) return;

        if (BuildManager.main != null && BuildManager.main.IsBuilding())
        {
            ResetCharge();
            return;
        }

        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        bool isHovering = (myCollider != null) ? myCollider.OverlapPoint(mousePos) : (Vector2.Distance(mousePos, transform.position) < 0.6f);

        if (isHovering && Input.GetMouseButton(1))
        {
            currentHoldTime += Time.deltaTime;
            float progress = Mathf.Clamp01(currentHoldTime / holdDuration);

            // Efek membengkak & bergetar saat menahan klik kanan
            float shakeOffset = Mathf.Sin(Time.time * 70f) * (0.06f * progress);
            transform.localScale = baseScale * (1f + (0.25f * progress)) + new Vector3(shakeOffset, -shakeOffset, 0f);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].color = Color.Lerp(originalColors[i], new Color(1f, 0.25f, 0.25f, 1f), progress);
            }

            if (progress >= 1f)
            {
                StartCoroutine(ExecuteSellRoutine());
            }
        }
        else if (currentHoldTime > 0f)
        {
            ResetCharge();
        }
    }

    private void ResetCharge()
    {
        currentHoldTime = 0f;
        transform.localScale = baseScale;
        if (renderers == null || originalColors == null) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && i < originalColors.Length)
                renderers[i].color = originalColors[i];
        }
    }

    private IEnumerator ExecuteSellRoutine()
    {
        isSelling = true;

        if (myCollider != null) myCollider.enabled = false;
        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.enabled = false;

        int refundAmount = Mathf.Max(5, Mathf.RoundToInt(buildPrice * refundPercentage));
        if (GameManager.main != null)
        {
            GameManager.main.AddGold(refundAmount);
            AudioManager.main?.PlayCoin();
        }

        // 1. Munculkan efek ledakan Explosion_02 & Teks +Gold
        SpawnExplosionEffect();
        SpawnFloatingGoldText(refundAmount);

        // 2. Animasi menciut cepat saat tertutup ledakan awal
        float duration = 0.15f;
        float elapsed = 0f;
        Vector3 startScale = transform.localScale * 1.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }

        TutorialSpotlightManager.main?.NotifyUnitSold();
        Destroy(gameObject);
    }

    private void SpawnExplosionEffect()
    {
        if (BuildManager.main == null || BuildManager.main.sellExplosionSprites == null || BuildManager.main.sellExplosionSprites.Length == 0)
            return;

        GameObject expObj = new GameObject("SellExplosionFX");
        expObj.transform.position = transform.position;
        expObj.transform.localScale = Vector3.one * 1.3f;

        SpriteRenderer sr = expObj.AddComponent<SpriteRenderer>();

        // Pastikan ledakan digambar di depan tower
        if (renderers.Length > 0 && renderers[0] != null)
        {
            sr.sortingLayerID = renderers[0].sortingLayerID;
            sr.sortingOrder = renderers[0].sortingOrder + 10;
        }
        else
        {
            sr.sortingOrder = 50;
        }

        BuildManager.main.StartCoroutine(PlayExplosionFlipbook(sr, BuildManager.main.sellExplosionSprites));
    }

    private IEnumerator PlayExplosionFlipbook(SpriteRenderer sr, Sprite[] frames)
    {
        float frameRate = 24f;
        float waitTime = 1f / frameRate;

        for (int i = 0; i < frames.Length; i++)
        {
            if (sr == null) yield break;
            sr.sprite = frames[i];
            yield return new WaitForSeconds(waitTime);
        }

        if (sr != null) Destroy(sr.gameObject);
    }

    private void SpawnFloatingGoldText(int refundAmount)
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        Vector2 screenPos = Camera.main.WorldToScreenPoint(transform.position);

        GameObject textObj = new GameObject("SellRefundText");
        textObj.transform.SetParent(mainCanvas.transform, false);
        textObj.transform.position = screenPos;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "+" + refundAmount + "G";
        tmp.fontSize = 32;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.85f, 0.15f, 1f);
        tmp.raycastTarget = false;

        if (BalatroDeckManager.main != null && BalatroDeckManager.main.rerollButtonText != null)
        {
            tmp.font = BalatroDeckManager.main.rerollButtonText.font;
        }

        if (BuildManager.main != null)
        {
            BuildManager.main.StartCoroutine(AnimateFloatingText(textObj.GetComponent<RectTransform>(), tmp));
        }
    }

    private IEnumerator AnimateFloatingText(RectTransform rect, TextMeshProUGUI tmp)
    {
        float duration = 0.85f;
        float elapsed = 0f;
        Vector3 startPos = rect.position;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            rect.position = startPos + new Vector3(0f, t * 85f, 0f);
            float scale = (t < 0.2f) ? Mathf.Lerp(0.5f, 1.25f, t / 0.2f) : Mathf.Lerp(1.25f, 1f, (t - 0.2f) / 0.8f);
            rect.localScale = Vector3.one * scale;

            if (t > 0.5f)
            {
                Color c = tmp.color;
                c.a = 1f - ((t - 0.5f) / 0.5f);
                tmp.color = c;
            }
            yield return null;
        }

        Destroy(rect.gameObject);
    }
}