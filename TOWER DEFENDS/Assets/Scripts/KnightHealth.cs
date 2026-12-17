using System.Collections;
using UnityEngine;

public class KnightHealth : MonoBehaviour
{
    [Header("Status Nyawa Knight")]
    public int baseMaxHealth = 4000;
    private int currentMaxHealth;
    private int currentHealth;

    [Header("Ketahanan Tank (Armor, Regen & Shield)")]
    [Tooltip("Pengurangan damage masuk (0.30 = kurangi 30% damage)")]
    [Range(0f, 0.75f)] public float armorDamageReduction = 0.30f;
    [Tooltip("Heal saat selesai wave (0.20 = pulih 20% Max HP, 0 = tidak auto-heal)")]
    [Range(0f, 1f)] public float waveClearHealPercent = 0.20f;
    [Tooltip("Regenerasi pasif per detik saat wave aktif (0.008 = 0.8%/detik)")]
    [Range(0f, 0.05f)] public float passiveRegenPercentPerSec = 0.008f;
    [Tooltip("Jika dicentang, regen pasif hanya jalan saat wave aktif (tidak gratis saat jeda 15 detik)")]
    public bool regenOnlyDuringWave = true;
    [Tooltip("Batas HP untuk memicu Last Stand Shield (0.30 = saat HP <= 30%)")]
    [Range(0.1f, 0.5f)] public float lastStandThreshold = 0.30f;
    [Tooltip("Besar perisai Last Stand dari Max HP (0.30 = 30% Max HP, 1x per wave)")]
    [Range(0f, 1f)] public float lastStandShieldPercent = 0.30f;

    [Header("Pengaturan Thorns (Deflect Damage)")]
    public LayerMask enemyLayer;
    public float deflectRadius = 1.5f;

    [Header("Efek Kematian")]
    public GameObject smokeEffectPrefab;

    private float currentHPMultiplier = 1f;
    private float tileHPMultiplier = 1f;
    private bool isInitialized = false;

    private int currentShield = 0;
    private bool hasUsedLastStandThisWave = false;
    private float regenBuffer = 0f;
    private bool wasWaveActive = false;

    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;
    private Coroutine flashRoutine;

    public bool NeedsHealing => currentHealth > 0 && currentHealth < currentMaxHealth;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => currentMaxHealth;
    public int CurrentShield => currentShield;

    public void ApplyTileHPBonus(float hpMult)
    {
        tileHPMultiplier = hpMult;
        if (isInitialized)
        {
            CheckForHPBuff();
        }
    }

    private void Start()
    {
        currentMaxHealth = baseMaxHealth;
        currentHealth = currentMaxHealth;
        isInitialized = true;
        CheckForHPBuff();

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;

        if (EnemySpawner.main != null)
            wasWaveActive = EnemySpawner.main.IsWaveActive;
    }

    private void Update()
    {
        CheckForHPBuff();
        HandlePassiveRegen();
        HandleWaveEndReset();
    }

    private void HandlePassiveRegen()
    {
        if (currentHealth <= 0 || currentHealth >= currentMaxHealth || passiveRegenPercentPerSec <= 0f) return;

        if (regenOnlyDuringWave && EnemySpawner.main != null && !EnemySpawner.main.IsWaveActive)
            return;

        regenBuffer += currentMaxHealth * passiveRegenPercentPerSec * Time.deltaTime;
        if (regenBuffer >= 1f)
        {
            int healTick = Mathf.FloorToInt(regenBuffer);
            regenBuffer -= healTick;
            currentHealth = Mathf.Min(currentMaxHealth, currentHealth + healTick);
        }
    }

    private void HandleWaveEndReset()
    {
        if (EnemySpawner.main == null) return;

        bool waveNowActive = EnemySpawner.main.IsWaveActive;
        if (wasWaveActive && !waveNowActive && currentHealth > 0)
        {
            ResetForNewWave();
        }
        wasWaveActive = waveNowActive;
    }

    public void ResetForNewWave()
    {
        currentShield = 0;
        regenBuffer = 0f;
        hasUsedLastStandThisWave = false;

        if (waveClearHealPercent > 0f && currentHealth < currentMaxHealth)
        {
            int healAmount = Mathf.Max(1, Mathf.RoundToInt(currentMaxHealth * waveClearHealPercent));
            currentHealth = Mathf.Min(currentMaxHealth, currentHealth + healAmount);
            TriggerFlash(new Color(0.55f, 1f, 0.55f, 1f), 0.22f);
        }
    }

    private void CheckForHPBuff()
    {
        float buffHPMult = BuffManager.main != null ? BuffManager.main.knightBaseHPMultiplier : 1f;
        float totalMult = buffHPMult * tileHPMultiplier;

        if (!Mathf.Approximately(totalMult, currentHPMultiplier))
        {
            int newMax = Mathf.RoundToInt(baseMaxHealth * totalMult);

            if (newMax > currentMaxHealth)
            {
                currentHealth += (newMax - currentMaxHealth);
            }
            else if (currentHealth > newMax)
            {
                currentHealth = newMax;
            }

            currentMaxHealth = newMax;
            currentHPMultiplier = totalMult;
        }
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 || damage <= 0) return;

        // 1. Thorns memantulkan damage mentah (sebelum dipotong Armor)
        float deflectMult = BuffManager.main != null ? BuffManager.main.knightDeflectMultiplier : 0f;
        if (deflectMult > 0f)
        {
            int deflectDamage = Mathf.RoundToInt(damage * deflectMult);
            if (deflectDamage > 0)
            {
                Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, deflectRadius, enemyLayer);
                foreach (Collider2D enemy in hitEnemies)
                {
                    EnemyHealth eh = enemy.GetComponent<EnemyHealth>();
                    if (eh != null) eh.TakeDamage(deflectDamage, false);
                }
            }
        }

        // 2. Potong damage masuk dengan Armor Knight
        int reducedDamage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - armorDamageReduction)));

        // 3. Serap lebih dulu lewat Shield jika aktif
        if (currentShield > 0)
        {
            int absorbed = Mathf.Min(currentShield, reducedDamage);
            currentShield -= absorbed;
            reducedDamage -= absorbed;
        }

        currentHealth -= reducedDamage;

        // 4. Picu Last Stand Shield 1x per wave saat HP menipis
        if (!hasUsedLastStandThisWave && currentHealth > 0 && lastStandShieldPercent > 0f)
        {
            int thresholdHP = Mathf.RoundToInt(currentMaxHealth * lastStandThreshold);
            if (currentHealth <= thresholdHP)
            {
                hasUsedLastStandThisWave = true;
                currentShield += Mathf.RoundToInt(currentMaxHealth * lastStandShieldPercent);
                TriggerFlash(new Color(0.45f, 0.85f, 1f, 1f), 0.28f);
            }
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void HealByPercent(float percent)
    {
        if (percent <= 0f || currentHealth <= 0) return;

        int healAmount = Mathf.Max(1, Mathf.RoundToInt(currentMaxHealth * percent));
        currentHealth = Mathf.Min(currentMaxHealth, currentHealth + healAmount);

        TriggerFlash(new Color(0.55f, 1f, 0.55f, 1f), 0.18f);
    }

    private void TriggerFlash(Color flashColor, float duration)
    {
        if (spriteRenderer == null || !gameObject.activeInHierarchy) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(flashColor, duration));
    }

    private IEnumerator FlashRoutine(Color flashColor, float duration)
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(duration);
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
        flashRoutine = null;
    }

    private void Die()
    {
        if (smokeEffectPrefab != null)
        {
            Instantiate(smokeEffectPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, deflectRadius);
    }
}