using UnityEngine;
using System.Collections;
using UnityEngine.Events;

public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner main;

    [Header("Waktu Persiapan (Setup Phase)")]
    public float setupTime = 15f;           // Hanya delay, tanpa teks di layar

    [Header("Pengaturan Wave")]
    [SerializeField] private int currentWave = 1;
    public int baseEnemiesPerWave = 8;
    public int maxNormalEnemiesPerWave = 24;
    public int maxRedWarriorsPerWave = 6;
    public float spawnDelay = 1.5f;
    public float minSpawnDelay = 0.55f;
    public float spawnDelayReductionPerWave = 0.03f;

    [Header("Hadiah Selesai Wave (Ekonomi)")]
    public int baseWaveClearGold = 15;
    public int bonusGoldPerWave = 3;

    [Header("Musuh Normal")]
    [SerializeField] private GameObject[] enemyPrefabs;

    [Header("Musuh Elit (Wave 11+)")]
    [SerializeField] private GameObject redWarriorPrefab;

    [Header("Meat Shield (Pasif)")]
    [SerializeField] private GameObject sheepPrefab;

    [Header("Boss (Kelipatan Wave 10)")]
    [SerializeField] private GameObject[] bossPrefabs;

    public static UnityEvent OnEnemyDestroy = new UnityEvent();

    private int enemiesAlive = 0;
    private int enemiesLeftToSpawn = 0;
    private int redWarriorsLeftToSpawn = 0;
    private int bossesLeftToSpawn = 0;
    private bool isSpawning = false;
    private float timeSinceLastSpawn = 0f;
    public bool IsWaveActive => isSpawning || enemiesAlive > 0;

    private void Awake()
    {
        main = this;
    }

    private void Start()
    {
        OnEnemyDestroy.AddListener(EnemyDestroyed);

        // Memulai delay setup di awal game
        StartCoroutine(StartSetupPhase());
    }

    private void OnDestroy()
    {
        // Mencegah listener menumpuk saat scene di-restart
        OnEnemyDestroy.RemoveListener(EnemyDestroyed);
    }

    // --- DELAY SEBELUM WAVE MULAI (TERHUBUNG DENGAN TUTORIAL) ---
    private IEnumerator StartSetupPhase()
    {
        isSpawning = false;

        // Tunggu 1 frame agar Start() milik TutorialSpotlightManager pasti sudah aktif lebih dulu
        yield return null;

        // Reset Harga Reroll ke murah (5G) di latar belakang
        if (BalatroDeckManager.main != null)
        {
            BalatroDeckManager.main.ResetRerollCostForNewWave();
        }

        // Tampilkan notifikasi wave dari sistemmu (opsional)
        if (WaveNotifier.main != null)
        {
            bool isElite = currentWave > 10;
            WaveNotifier.main.TampilkanNotif(currentWave, isElite);
        }

        // Jika masih di Wave 1 dan tutorial aktif, tunggu pemain menaruh unit pertama
        if (currentWave == 1 && TutorialSpotlightManager.main != null && TutorialSpotlightManager.main.IsWaitingForWave1Start)
        {
            yield return new WaitUntil(() => !TutorialSpotlightManager.main.IsWaitingForWave1Start);
        }
        else
        {
            if (currentWave == 2 && TutorialSpotlightManager.main != null)
            {
                TutorialSpotlightManager.main.NotifyWave2Started();
                yield return new WaitUntil(() => !TutorialSpotlightManager.main.IsWaitingForWave2Tutorial);
            }

            yield return new WaitForSeconds(setupTime);
        }

        // Setelah waktu habis atau syarat tutorial terpenuhi, langsung mulai wave
        StartCoroutine(StartWave());
    }

    private IEnumerator StartWave()
    {
        bool isBossWave = (currentWave % 10 == 0);
        bool isEliteWave = currentWave > 10;

        // Isi ulang jatah perisai Emergency Shield untuk wave baru
        BuffManager.main?.ResetWaveShields();
        AudioManager.main?.UpdateBGMForWave(currentWave);

        // Batasi jumlah musuh normal agar tidak menumpuk ekstrem di atas Wave 15
        int cappedNormalEnemies = Mathf.Min(maxNormalEnemiesPerWave, baseEnemiesPerWave + currentWave);

        if (isBossWave)
        {
            // Kurangi sedikit pengawal di Wave Boss agar pertarungan tetap terbaca
            enemiesLeftToSpawn = Mathf.Max(8, cappedNormalEnemies - 4);
            redWarriorsLeftToSpawn = currentWave >= 20 ? 2 : 0;
            bossesLeftToSpawn = 1;
        }
        else
        {
            bossesLeftToSpawn = 0;

            if (isEliteWave)
            {
                // Masuk bertahap: Wave 11-12 = 1, Wave 13-14 = 2, Wave 15-16 = 3, dst.
                redWarriorsLeftToSpawn = Mathf.Min(maxRedWarriorsPerWave, 1 + ((currentWave - 11) / 2));

                // Setiap 1 Red Warrior mengurangi 1 musuh normal agar tidak langsung keroyokan
                enemiesLeftToSpawn = Mathf.Max(8, cappedNormalEnemies - redWarriorsLeftToSpawn);
            }
            else
            {
                redWarriorsLeftToSpawn = 0;
                enemiesLeftToSpawn = cappedNormalEnemies;
            }
        }

        yield return new WaitForSeconds(3f);
        isSpawning = true;
    }

    private void Update()
    {
        if (!isSpawning) return;

        timeSinceLastSpawn += Time.deltaTime;

        float dynamicDelay = Mathf.Max(minSpawnDelay, spawnDelay - (currentWave * spawnDelayReductionPerWave));

        if (timeSinceLastSpawn >= dynamicDelay && (enemiesLeftToSpawn > 0 || redWarriorsLeftToSpawn > 0 || bossesLeftToSpawn > 0))
        {
            SpawnEnemy();
            timeSinceLastSpawn = 0f;
        }

        if (enemiesAlive == 0 && enemiesLeftToSpawn == 0 && redWarriorsLeftToSpawn == 0 && bossesLeftToSpawn == 0)
        {
            EndWave();
        }
    }

    private void SpawnEnemy()
    {
        GameObject prefabToSpawn = null;

        if (bossesLeftToSpawn > 0 && bossPrefabs.Length > 0 && (enemiesLeftToSpawn <= 2 || Random.value > 0.8f))
        {
            int randomIndex = Random.Range(0, bossPrefabs.Length);
            prefabToSpawn = bossPrefabs[randomIndex];
            bossesLeftToSpawn--;
        }
        else if (redWarriorsLeftToSpawn > 0 && (Random.value > 0.7f || enemiesLeftToSpawn <= redWarriorsLeftToSpawn))
        {
            prefabToSpawn = redWarriorPrefab;
            redWarriorsLeftToSpawn--;
        }
        else if (sheepPrefab != null && Random.value <= 0.15f)
        {
            prefabToSpawn = sheepPrefab;
            if (enemiesLeftToSpawn > 0) enemiesLeftToSpawn--;
        }
        else
        {
            prefabToSpawn = enemyPrefabs[0];
            if (enemiesLeftToSpawn > 0) enemiesLeftToSpawn--;
        }

        GameObject spawnedEnemy = Instantiate(prefabToSpawn, LevelManager.main.startPoint.position, Quaternion.identity);

        EnemyHealth healthComponent = spawnedEnemy.GetComponent<EnemyHealth>();
        if (healthComponent != null)
        {
            healthComponent.BoostHealt(currentWave);
        }

        EnemyMovement moveComponent = spawnedEnemy.GetComponent<EnemyMovement>();
        if (moveComponent != null)
        {
            moveComponent.BoostSpeed(currentWave);
        }

        enemiesAlive++;
    }

    private void EnemyDestroyed()
    {
        enemiesAlive--;
        PlayerPrefs.SetInt("TotalEnemiesDefeated", PlayerPrefs.GetInt("TotalEnemiesDefeated", 0) + 1);
    }

    private void EndWave()
    {
        isSpawning = false;
        timeSinceLastSpawn = 0f;

        // 0. Berikan bonus koin selesai wave agar ekonomi pemain tidak kering
        if (GameManager.main != null)
        {
            int waveReward = baseWaveClearGold + (currentWave * bonusGoldPerWave);
            GameManager.main.AddGold(waveReward);
        }

        // 1. Naikkan wave terlebih dahulu di luar if-else
        currentWave++;

        // 2. Simpan rekor HighestWave di SETIAP wave
        if (currentWave > PlayerPrefs.GetInt("HighestWave", 1))
        {
            PlayerPrefs.SetInt("HighestWave", currentWave);
        }
        PlayerPrefs.Save();

        // 3. Cek apakah wave yang baru saja selesai adalah kelipatan 3
        if ((currentWave - 1) % 3 == 0)
        {
            DraftManager.main.StartDraftPhase();
        }
        else
        {
            StartCoroutine(StartSetupPhase());
        }
    }

    public void LanjutSetelahDraft()
    {
        StartCoroutine(StartSetupPhase());
    }
}