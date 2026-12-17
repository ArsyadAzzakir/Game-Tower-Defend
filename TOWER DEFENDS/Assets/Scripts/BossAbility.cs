using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BossType
{
    Red,    // Menghancurkan beberapa tower secara acak
    Green,  // HP tebal + heal berkala
    Blue,   // Aura slow untuk unit/tower di sekitar
    Yellow  // Lari sangat kencang
}

public class BossAbility : MonoBehaviour
{
    [Header("Pengaturan Varian Otomatis")]
    public bool randomizeOnSpawn = true;
    public BossType bossType = BossType.Red;

    [Header("Warna Vertex Sprite Tiap Varian")]
    public Color redColor = new Color(1f, 0.35f, 0.35f, 1f);
    public Color greenColor = new Color(0.4f, 1f, 0.45f, 1f);
    public Color blueColor = new Color(0.4f, 0.75f, 1f, 1f);
    public Color yellowColor = new Color(1f, 0.92f, 0.3f, 1f);

    [Header("Red Boss — Hancurkan Tower Acak")]
    public float destroyInterval = 10f;
    public int towersPerCast = 1;
    public int maxTotalDestroys = 3;
    public float warningDuration = 1.8f;
    public GameObject destroyEffectPrefab;

    [Header("Green Boss — Tank & Regen")]
    public float greenHpMultiplier = 1.5f;
    public float healInterval = 3f;
    [Range(0.01f, 0.2f)] public float healPercentPerTick = 0.03f;

    [Header("Blue Boss — Frost Aura (Slow Tower)")]
    public float slowRadius = 1.7f;
    [Range(0.2f, 0.8f)] public float towerSlowFactor = 0.6f;
    public LayerMask towerLayers;

    [Header("Yellow Boss — Sprinter")]
    public float yellowSpeedMultiplier = 1.8f;

    private EnemyHealth enemyHealth;
    private float abilityTimer = 0f;
    private bool isCastingRed = false;
    private int destroyCount = 0;


    private void Awake()
    {
        if (randomizeOnSpawn)
        {
            bossType = (BossType)Random.Range(0, 4);
        }

        // Ubah warna vertex di Awake agar EnemyHealth.Start() merekam warna ini sebagai warnaAsli
        ApplyBossVertexColor();
    }

    private void Start()
    {
        enemyHealth = GetComponent<EnemyHealth>();

        if (bossType == BossType.Green && enemyHealth != null)
        {
            enemyHealth.MultiplyMaxHP(greenHpMultiplier);
        }
        else if (bossType == BossType.Yellow)
        {
            SendMessage("MultiplySpeed", yellowSpeedMultiplier, SendMessageOptions.DontRequireReceiver);
        }
        else if (bossType == BossType.Blue)
        {
            CreateFrostAuraVisual();
        }
    }
    private void ApplyBossVertexColor()
    {
        Color tint = Color.white;
        switch (bossType)
        {
            case BossType.Red:    tint = redColor; break;
            case BossType.Green:  tint = greenColor; break;
            case BossType.Blue:   tint = blueColor; break;
            case BossType.Yellow: tint = yellowColor; break;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (SpriteRenderer sr in renderers)
        {
            if (sr != null) sr.color = tint;
        }
    }

    private void Update()
    {
        switch (bossType)
        {
            case BossType.Red:
                HandleRedBoss();
                break;
            case BossType.Green:
                HandleGreenBoss();
                break;
            case BossType.Blue:
                HandleBlueBoss();
                break;
        }
    }

    // =========================================================
    // 1. RED BOSS: HANCURKAN RANDOM TOWER DENGAN PERINGATAN
    // =========================================================
     private void HandleRedBoss()
    {
        if (isCastingRed) return;
        if (maxTotalDestroys > 0 && destroyCount >= maxTotalDestroys) return;

        abilityTimer += Time.deltaTime;
        if (abilityTimer >= destroyInterval)
        {
            abilityTimer = 0f;
            StartCoroutine(DestroyRandomTowersRoutine());
        }
    }

    private IEnumerator DestroyRandomTowersRoutine()
    {
        isCastingRed = true;

        SellableTower[] allTowers = FindObjectsByType<SellableTower>(FindObjectsSortMode.None);
        if (allTowers.Length == 0)
        {
            isCastingRed = false;
            yield break;
        }

        List<SellableTower> pool = new List<SellableTower>(allTowers);
        List<SellableTower> targets = new List<SellableTower>();

        int count = Mathf.Min(towersPerCast, pool.Count);
        for (int i = 0; i < count; i++)
        {
            int idx = Random.Range(0, pool.Count);
            targets.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        // Fase Peringatan: kedipkan target menjadi merah sebelum hancur
        float elapsed = 0f;
        while (elapsed < warningDuration)
        {
            elapsed += Time.deltaTime;
            float blink = Mathf.PingPong(elapsed * 12f, 1f);
            Color warnColor = Color.Lerp(Color.white, new Color(1f, 0.15f, 0.15f, 1f), blink);

            foreach (SellableTower t in targets)
            {
                if (t == null) continue;
                foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>())
                {
                    sr.color = warnColor;
                }
            }
            yield return null;
        }

        foreach (SellableTower t in targets)
        {
            if (t == null) continue;

            if (destroyEffectPrefab != null)
            {
                Instantiate(destroyEffectPrefab, t.transform.position, Quaternion.identity);
            }
            Destroy(t.gameObject);
            destroyCount++;
        }

        AudioManager.main?.PlayBaseHit();
        if (CameraShake.main != null)
        {
            CameraShake.main.Shake(0.2f, 0.15f);
        }

        isCastingRed = false;
    }

    // =========================================================
    // 2. GREEN BOSS: HEAL BERKALA
    // =========================================================
    private void HandleGreenBoss()
    {
        if (enemyHealth == null) return;

        abilityTimer += Time.deltaTime;
        if (abilityTimer >= healInterval)
        {
            abilityTimer = 0f;
            int healAmount = Mathf.Max(1, Mathf.RoundToInt(enemyHealth.GetMaxHP() * healPercentPerTick));
            enemyHealth.Heal(healAmount);
        }
    }
// =========================================================
    // 3. BLUE BOSS: AURA SLOW UNIT SEKITAR + BULATAN VISUAL
    // =========================================================
    private void HandleBlueBoss()
    {
        abilityTimer += Time.deltaTime;
        if (abilityTimer < 0.2f) return;
        abilityTimer = 0f;

        // Pakai jarak ke semua SellableTower agar pasti terdeteksi tanpa tergantung LayerMask
        SellableTower[] allTowers = FindObjectsByType<SellableTower>(FindObjectsSortMode.None);
        foreach (SellableTower tower in allTowers)
        {
            if (tower == null) continue;

            float dist = Vector2.Distance(transform.position, tower.transform.position);
            if (dist <= slowRadius)
            {
                BossSlowEffect slow = tower.GetComponent<BossSlowEffect>();
                if (slow == null) slow = tower.gameObject.AddComponent<BossSlowEffect>();
                slow.ApplySlow(towerSlowFactor, 0.35f);
            }
        }
    }

    private void CreateFrostAuraVisual()
    {
        GameObject auraObj = new GameObject("BlueBoss_FrostAura");
        auraObj.transform.SetParent(transform, false);
        auraObj.transform.localPosition = Vector3.zero;

        // Buat tekstur lingkaran dengan garis tepi biru es secara prosedural
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float outerR = size * 0.5f;
        float innerR = outerR - 4f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                if (d <= innerR)
                    tex.SetPixel(x, y, new Color(0.3f, 0.75f, 1f, 0.16f)); // Isi biru transparan
                else if (d <= outerR)
                    tex.SetPixel(x, y, new Color(0.45f, 0.88f, 1f, 0.75f)); // Garis tepi tegas
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();

        SpriteRenderer sr = auraObj.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sr.sortingOrder = 1; // Di atas rumput, di bawah unit

        // Sesuaikan skala bulatan agar persis dengan slowRadius
        float diameter = slowRadius * 2f;
        Vector3 parentScale = transform.localScale;
        auraObj.transform.localScale = new Vector3(
            diameter / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
            diameter / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)),
            1f
        );
    }
}

public class BossSlowEffect : MonoBehaviour
{
    public float SpeedMultiplier { get; private set; } = 1f;

    private float timer = 0f;
    private SpriteRenderer[] renderers;
    private Animator[] animators;
    private Color iceTint = new Color(0.55f, 0.85f, 1f, 1f);

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        animators = GetComponentsInChildren<Animator>();
    }

    public void ApplySlow(float factor, float duration)
    {
        SpeedMultiplier = Mathf.Clamp(factor, 0.2f, 1f);
        timer = duration;

        foreach (SpriteRenderer sr in renderers)
            if (sr != null) sr.color = iceTint;

        foreach (Animator anim in animators)
            if (anim != null) anim.speed = SpeedMultiplier;
    }

    private void Update()
    {
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                SpeedMultiplier = 1f;
                foreach (SpriteRenderer sr in renderers)
                    if (sr != null) sr.color = Color.white;

                foreach (Animator anim in animators)
                    if (anim != null) anim.speed = 1f;

                Destroy(this);
            }
        }
    }
}