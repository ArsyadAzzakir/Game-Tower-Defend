using System.Collections;
using UnityEngine;

public class MeatPickup : MonoBehaviour
{
    [Header("Animasi Jatuh (Bounce)")]
    public float popDuration = 0.35f;
    public float popHeight = 0.55f;
    public float scatterRadius = 0.45f;
    public float pauseBeforeFly = 0.15f;

    [Header("Animasi Terbang ke Knight")]
    public float flyDuration = 0.4f;
    public float flyArcHeight = 0.6f;

    [Header("Audio (Opsional)")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float soundVolume = 0.5f;

    private float healPercent = 0.05f;
    private KnightHealth targetKnight;
    private Vector3 initialScale;

    private void Awake()
    {
        initialScale = transform.localScale;
    }

    public void Setup(float healPct, KnightHealth preferredKnight = null)
    {
        healPercent = healPct;
        targetKnight = preferredKnight;
        StartCoroutine(PickupSequenceRoutine());
    }

    private IEnumerator PickupSequenceRoutine()
    {
        // --- FASE 1: TERLONTAR MEMANTUL DARI TUBUH SHEEP ---
        Vector3 startPos = transform.position;
        Vector2 randomOffset = Random.insideUnitCircle * scatterRadius;
        Vector3 landPos = startPos + new Vector3(randomOffset.x, randomOffset.y, 0f);

        float elapsed = 0f;
        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popDuration);

            // Gerak parabola naik lalu jatuh
            Vector3 pos = Vector3.Lerp(startPos, landPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * popHeight;
            transform.position = pos;

            // Efek muncul membesar (pop-in)
            float scaleT = Mathf.Clamp01(t * 2.2f);
            transform.localScale = initialScale * scaleT;

            yield return null;
        }

        transform.position = landPos;
        transform.localScale = initialScale;

        // Jeda singkat di tanah biar pemain melihat dagingnya jatuh
        yield return new WaitForSeconds(pauseBeforeFly);

        // --- FASE 2: CARI KNIGHT & MELESAT MENGHISAP KE KNIGHT ---
        if (targetKnight == null)
        {
            targetKnight = FindBestKnightTarget();
        }

        // Jika tidak ada Knight sama sekali di map, daging perlahan menghilang
        if (targetKnight == null)
        {
            yield return StartCoroutine(FadeOutAndDestroy());
            yield break;
        }

        Vector3 flyStartPos = transform.position;
        elapsed = 0f;

        while (elapsed < flyDuration)
        {
            // Kalau Knight target keburu mati di tengah jalan, cari Knight lain
            if (targetKnight == null)
            {
                targetKnight = FindBestKnightTarget();
                if (targetKnight == null)
                {
                    yield return StartCoroutine(FadeOutAndDestroy());
                    yield break;
                }
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flyDuration);
            // Ease-in agar semakin mendekati Knight gerakannya makin cepat (efek magnet)
            float easedT = t * t;

            Vector3 targetPos = targetKnight.transform.position + new Vector3(0f, 0.25f, 0f);
            Vector3 pos = Vector3.Lerp(flyStartPos, targetPos, easedT);
            pos.y += Mathf.Sin(t * Mathf.PI) * flyArcHeight;
            transform.position = pos;

            // Sedikit mengecil di akhir seolah dimakan / diserap Knight
            if (t > 0.7f)
            {
                float shrinkT = (t - 0.7f) / 0.3f;
                transform.localScale = Vector3.Lerp(initialScale, initialScale * 0.25f, shrinkT);
            }

            yield return null;
        }

        // --- FASE 3: HEAL KNIGHT & SUARA PICKUP ---
        if (targetKnight != null)
        {
            targetKnight.HealByPercent(healPercent);

            if (pickupSound != null && Camera.main != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position, soundVolume);
            }
        }

        Destroy(gameObject);
    }

    private KnightHealth FindBestKnightTarget()
    {
        KnightHealth[] allKnights = FindObjectsByType<KnightHealth>(FindObjectsSortMode.None);
        if (allKnights.Length == 0) return null;

        KnightHealth bestWounded = null;
        float closestWoundedDist = Mathf.Infinity;

        KnightHealth closestAny = null;
        float closestAnyDist = Mathf.Infinity;

        foreach (KnightHealth knight in allKnights)
        {
            if (knight == null || !knight.gameObject.activeInHierarchy) continue;

            float dist = Vector2.Distance(transform.position, knight.transform.position);

            if (knight.NeedsHealing && dist < closestWoundedDist)
            {
                closestWoundedDist = dist;
                bestWounded = knight;
            }

            if (dist < closestAnyDist)
            {
                closestAnyDist = dist;
                closestAny = knight;
            }
        }

        // Prioritaskan Knight yang darahnya berkurang; jika semua penuh, pilih yang terdekat
        return bestWounded != null ? bestWounded : closestAny;
    }

    private IEnumerator FadeOutAndDestroy()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            if (sr != null)
            {
                Color c = sr.color;
                c.a = Mathf.Lerp(1f, 0f, t / 0.3f);
                sr.color = c;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}