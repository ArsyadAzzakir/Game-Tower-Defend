using System.Collections;
using UnityEngine;
using TMPro;

public class EnemyHealth : MonoBehaviour
{
    [Header("Attributes")]
    [SerializeField] private int hitPoints = 400;
    private int maxHitPoints;

    [Header("Scaling HP Bertahap (Wave 1-20+)")]
    [Tooltip("Kenaikan linear Wave 1-10 (0.18 = +18% base HP per wave)")]
    [SerializeField] private float earlyGrowthPerWave = 0.18f;
    [Tooltip("Kenaikan linear Wave 11-20 (0.28 = +28% base HP per wave)")]
    [SerializeField] private float midGrowthPerWave = 0.28f;
    [Tooltip("Pengali eksponensial halus mulai Wave 21+ (1.12 = +12% lipat/wave)")]
    [SerializeField] private float lateEndlessMultiplier = 1.12f;

    [Header("Pengaturan Loot (Rampasan)")]
    [Tooltip("1 = 100% pasti drop, 0.5 = 50% peluang drop")]
    public float peluangDrop = 1f;
    public int minKoin = 1;
    public int maxKoin = 1;
    [Tooltip("Centang jika musuh ini adalah Sheep yang bisa drop daging untuk kartu BBQ Time")]
    public bool isSheep = false;

    [Header("Audio Kematian")]
    public AudioClip suaraAsapMati;
    private static float waktuBolehBunyiMati = 0f;

    public GameObject efekAsap;
    public GameObject prefabAngkaDamage;

    [Header("Efek Visual Kedip (Hit Flash)")]
    public Color warnaLuka = Color.red;
    public float durasiKedip = 0.1f;

    private SpriteRenderer[] semuaSprite;
    private Color[] warnaAsli;

    [Header("Status Efek: Slow")]
    public Color warnaSlow = new Color(0.5f, 0.8f, 1f, 1f);
    private bool isImmuneToSlow = false;
    private bool isSlowed = false;
    private bool isDead = false;

    private EnemyMovement scriptGerak;

    private void Start()
    {
        if (maxHitPoints <= 0) maxHitPoints = hitPoints;

        semuaSprite = GetComponentsInChildren<SpriteRenderer>();

        warnaAsli = new Color[semuaSprite.Length];
        for (int i = 0; i < semuaSprite.Length; i++)
        {
            warnaAsli[i] = semuaSprite[i].color;
        }

        scriptGerak = GetComponent<EnemyMovement>();
    }

    public void TakeDamage(int damage, bool isCrit = false)
    {
        if (isDead) return;

        hitPoints -= damage;

        GameObject teksDamage = Instantiate(prefabAngkaDamage, transform.position, Quaternion.identity);
        if (teksDamage != null)
        {
            teksDamage.GetComponent<FlyingText>().SetAngka(damage, isCrit);
        }

        StartCoroutine(EfekKedipLuka());

        if (hitPoints <= 0)
        {
            isDead = true;

            // === 1. MATIKAN FISIK SECARA INSTAN ===
            Collider2D fisik = GetComponent<Collider2D>();
            if (fisik != null) fisik.enabled = false;

            // === 2. SISTEM LOOT DINAMIS (+ BOUNTY CONTRACT) ===
            if (Random.value <= peluangDrop)
            {
                int goldDrop = Random.Range(minKoin, maxKoin + 1);
                int finalGold = BuffManager.main != null
                    ? BuffManager.main.CalculateGoldWithBonus(goldDrop)
                    : goldDrop;

                if (GameManager.main != null)
                {
                    GameManager.main.AddGold(finalGold);
                }
            }

            // === 3. DROP DAGING BBQ TIME (HEAL KNIGHT) ===
            if (isSheep && BuffManager.main != null && BuffManager.main.knightKillHealPercent > 0f && BuffManager.main.meatPickupPrefab != null)
            {
                GameObject meatObj = Instantiate(BuffManager.main.meatPickupPrefab, transform.position, Quaternion.identity);
                MeatPickup meatScript = meatObj.GetComponent<MeatPickup>();
                if (meatScript != null)
                {
                    meatScript.Setup(BuffManager.main.knightKillHealPercent);
                }
            }

            if (suaraAsapMati != null)
            {
                MainkanSuaraKematian(suaraAsapMati, Camera.main.transform.position, 0.2f);
            }

            EnemySpawner.OnEnemyDestroy.Invoke();
            Instantiate(efekAsap, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }

    public void BoostHealt(int waveNumber)
    {
        float multiplier;

        if (waveNumber <= 10)
        {
            // Wave 1-10: Linear landai (Wave 1 = 1x, Wave 10 = 2.62x)
            multiplier = 1f + (waveNumber - 1) * earlyGrowthPerWave;
        }
        else if (waveNumber <= 20)
        {
            // Wave 11-20: Naik bertahap (Wave 15 = 4.02x, Wave 20 = 5.42x)
            float wave10Mult = 1f + 9f * earlyGrowthPerWave;
            multiplier = wave10Mult + (waveNumber - 10) * midGrowthPerWave;
        }
        else
        {
            // Wave 21+: Endless scaling halus
            float wave20Mult = 1f + 9f * earlyGrowthPerWave + 10f * midGrowthPerWave;
            multiplier = wave20Mult * Mathf.Pow(lateEndlessMultiplier, waveNumber - 20);
        }

        hitPoints = Mathf.RoundToInt(hitPoints * multiplier);
        maxHitPoints = hitPoints;
    }

    // === SISTEM BOSS (GREEN BOSS: HP TEBAL & HEAL) ===
    public int GetMaxHP() => maxHitPoints > 0 ? maxHitPoints : hitPoints;

    public void MultiplyMaxHP(float multiplier)
    {
        hitPoints = Mathf.RoundToInt(hitPoints * multiplier);
        maxHitPoints = hitPoints;
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        int maxHp = GetMaxHP();
        int actualHeal = Mathf.Min(amount, maxHp - hitPoints);
        if (actualHeal <= 0) return;

        hitPoints += actualHeal;

        MonoBehaviour runner = GameManager.main != null ? (MonoBehaviour)GameManager.main : this;
        runner.StartCoroutine(SpawnHealTextRoutine(transform.position + Vector3.up * 0.4f, actualHeal));
    }

    private static IEnumerator SpawnHealTextRoutine(Vector3 startPos, int healAmount)
    {
        GameObject textObj = new GameObject("BossHealText");
        textObj.transform.position = startPos;
        Destroy(textObj, 0.9f);

        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        tmp.text = $"+{healAmount} HP";
        tmp.fontSize = 3.6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.25f, 1f, 0.35f, 1f);
        tmp.sortingOrder = 30;

        if (BalatroDeckManager.main != null && BalatroDeckManager.main.rerollButtonText != null)
        {
            tmp.font = BalatroDeckManager.main.rerollButtonText.font;
        }

        float duration = 0.8f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (textObj == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            textObj.transform.position = startPos + new Vector3(0f, t * 0.7f, 0f);

            if (t > 0.5f)
            {
                tmp.alpha = Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
            }
            yield return null;
        }

        if (textObj != null) Destroy(textObj);
    }

    private IEnumerator EfekKedipLuka()
    {
        for (int i = 0; i < semuaSprite.Length; i++)
        {
            if (semuaSprite[i] != null) semuaSprite[i].color = warnaLuka;
        }

        yield return new WaitForSeconds(durasiKedip);

        for (int i = 0; i < semuaSprite.Length; i++)
        {
            if (semuaSprite[i] != null)
            {
                semuaSprite[i].color = isSlowed ? warnaSlow : warnaAsli[i];
            }
        }
    }

    private void MainkanSuaraKematian(AudioClip clip, Vector3 posisi, float volume)
    {
        if (Time.time < waktuBolehBunyiMati) return;
        waktuBolehBunyiMati = Time.time + 0.05f;

        GameObject speakerTemp = new GameObject("TempAudio_EnemyDeath");
        speakerTemp.transform.position = posisi;

        AudioSource sumberSuara = speakerTemp.AddComponent<AudioSource>();
        sumberSuara.clip = clip;
        sumberSuara.volume = volume;
        sumberSuara.pitch = Random.Range(0.8f, 1.2f);
        sumberSuara.Play();

        Destroy(speakerTemp, clip.length);
    }

    // === SISTEM FROST AURA (SLOW) ===
    public void ApplySlow(float duration)
    {
        if (isImmuneToSlow || scriptGerak == null) return;

        StartCoroutine(SlowRoutine(duration));
    }

    private IEnumerator SlowRoutine(float duration)
    {
        isImmuneToSlow = true;
        isSlowed = true;

        for (int i = 0; i < semuaSprite.Length; i++)
        {
            if (semuaSprite[i] != null) semuaSprite[i].color = warnaSlow;
        }

        scriptGerak.ApplySlowEffect(0.7f);

        yield return new WaitForSeconds(duration);

        isSlowed = false;
        for (int i = 0; i < semuaSprite.Length; i++)
        {
            if (semuaSprite[i] != null) semuaSprite[i].color = warnaAsli[i];
        }

        scriptGerak.RemoveSlowEffect();

        yield return new WaitForSeconds(2f);

        isImmuneToSlow = false;
    }

    // === SISTEM BLEEDING EDGE (LANCER) ===
    private bool isBleeding = false;

    public void ApplyBleed(float duration, int damagePerTick)
    {
        StartCoroutine(BleedRoutine(duration, damagePerTick));
    }

    private IEnumerator BleedRoutine(float duration, int damagePerTick)
    {
        isBleeding = true;
        float tickRate = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            yield return new WaitForSeconds(tickRate);
            if (isDead) yield break;
            TakeDamage(damagePerTick);
            elapsed += tickRate;
        }

        isBleeding = false;
    }
}