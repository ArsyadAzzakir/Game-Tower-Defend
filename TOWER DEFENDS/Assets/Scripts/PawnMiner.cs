using System.Collections;
using UnityEngine;
using TMPro;

public class PawnMiner : MonoBehaviour
{
    public static int activePawnCount = 0;
    public static int maxActivePawns = 2;

    [Header("Pengaturan Tambang & Balancing")]
    public int goldPerMine = 3;
    public float mineInterval = 5.0f;
    [Tooltip("Jumlah maksimal cangkul sebelum batu habis (0 = tak terbatas)")]
    public int maxHarvests = 10;
    public GameObject depleteSmokePrefab; // Opsional: tarik prefab efekAsap ke sini

    [Header("Referensi Visual (Anak Prefab)")]
    public Animator pawnAnimator;
    public Transform goldOreTransform;
    public Sprite goldResourceSprite;

    [Header("Efek Pop-Up Emas")]
    public float popHeight = 0.65f;
    public float popDuration = 0.65f;
    public TMP_FontAsset popupFont;

    private static readonly int IsMiningHash = Animator.StringToHash("IsMining");

    private float mineTimer = 0f;
    private int harvestCount = 0;
    private Vector3 oreBaseLocalPos;
    private Vector3 oreBaseLocalScale;
    private bool isShakingOre = false;

    private void OnEnable()
    {
        activePawnCount++;
    }

    private void OnDisable()
    {
        activePawnCount = Mathf.Max(0, activePawnCount - 1);
    }

    private void Start()
    {
        if (goldOreTransform != null)
        {
            oreBaseLocalPos = goldOreTransform.localPosition;
            oreBaseLocalScale = goldOreTransform.localScale;
        }
    }

    private void Update()
    {
        bool waveRunning = EnemySpawner.main != null && EnemySpawner.main.IsWaveActive;

        if (pawnAnimator != null)
        {
            pawnAnimator.SetBool(IsMiningHash, waveRunning);
        }

        if (!waveRunning) return;

        mineTimer += Time.deltaTime;
        if (mineTimer >= mineInterval)
        {
            mineTimer = 0f;
            HarvestGold();
        }
    }

private void HarvestGold()
    {
        int finalGold = BuffManager.main != null
            ? BuffManager.main.CalculateGoldWithBonus(goldPerMine)
            : goldPerMine;

        if (GameManager.main != null)
        {
            GameManager.main.AddGold(finalGold);
        }

        AudioManager.main?.PlayCoin();

        if (goldOreTransform != null && !isShakingOre)
        {
            StartCoroutine(ShakeOreRoutine());
        }

        Vector3 spawnPos = goldOreTransform != null
            ? goldOreTransform.position + Vector3.up * 0.25f
            : transform.position + Vector3.up * 0.3f;

        // Titipkan Coroutine ke GameManager agar tetap selesai walau Pawn langsung Destroy / dijual
        MonoBehaviour runner = GameManager.main != null ? (MonoBehaviour)GameManager.main : this;
        runner.StartCoroutine(SpawnGoldPopRoutine(
            spawnPos, finalGold, goldResourceSprite, popupFont, popHeight, popDuration
        ));

        // Cek apakah cadangan Gold Ore sudah habis
        harvestCount++;
        if (maxHarvests > 0 && harvestCount >= maxHarvests)
        {
            if (depleteSmokePrefab != null)
            {
                Instantiate(depleteSmokePrefab, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }

    private IEnumerator ShakeOreRoutine()
    {
        isShakingOre = true;
        float duration = 0.18f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float offsetX = Random.Range(-0.04f, 0.04f);
            goldOreTransform.localPosition = oreBaseLocalPos + new Vector3(offsetX, 0f, 0f);
            goldOreTransform.localScale = oreBaseLocalScale * 1.08f;
            yield return null;
        }

        goldOreTransform.localPosition = oreBaseLocalPos;
        goldOreTransform.localScale = oreBaseLocalScale;
        isShakingOre = false;
    }

    private static IEnumerator SpawnGoldPopRoutine(
        Vector3 startPos, int goldAmount, Sprite iconSprite, TMP_FontAsset font, float height, float duration)
    {
        GameObject popObj = new GameObject("GoldOrePop");
        popObj.transform.position = startPos;
        Destroy(popObj, duration + 0.1f); // Pengaman agar tidak pernah tertinggal di map

        SpriteRenderer sr = null;
        if (iconSprite != null)
        {
            sr = popObj.AddComponent<SpriteRenderer>();
            sr.sprite = iconSprite;
            sr.sortingOrder = 25;
        }

        GameObject textObj = new GameObject("GoldAmountText");
        textObj.transform.SetParent(popObj.transform);
        textObj.transform.localPosition = new Vector3(0.28f, 0.05f, 0f);

        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        tmp.text = $"+{goldAmount}";
        tmp.fontSize = 3.2f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(1f, 0.85f, 0.2f, 1f);
        tmp.sortingOrder = 26;
        if (font != null) tmp.font = font;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (popObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            float yOffset = Mathf.Sin(t * Mathf.PI * 0.75f) * height;
            popObj.transform.position = startPos + new Vector3(0f, yOffset, 0f);

            float alpha = t > 0.6f ? Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f) : 1f;
            if (sr != null)
            {
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
            tmp.alpha = alpha;

            yield return null;
        }

        if (popObj != null) Destroy(popObj);
    }
}