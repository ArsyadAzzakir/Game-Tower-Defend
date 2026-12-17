using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager main;

    [Header("BGM")]
    [Tooltip("Medieval Book - Untuk Main Menu & Wave santai")]
    public AudioClip chillBGM;
    [Tooltip("Tavern Brawl - Untuk Boss Wave (kelipatan 10)")]
    public AudioClip bossBGM;
    public bool persistAcrossScenes = true;

    [Range(0f, 1f)] public float bgmVolume = 0.45f;
    public float bgmFadeDuration = 0.8f;

    [Header("SFX Pertempuran")]
    public AudioClip knightSwordSFX;
    public AudioClip lancerSpearSFX;
    public AudioClip baseHitSFX;
    public AudioClip enemyDeathSFX;

    [Header("SFX Kartu & Ekonomi")]
    public AudioClip cardFlipSFX;
    public AudioClip cardShuffleSFX;
    public AudioClip coinSFX;

    [Header("SFX Pasang Unit")]
    public AudioClip placeUnitSFX;
    public AudioClip invalidActionSFX;

    [Header("SFX UI & Draft")]
    [Tooltip("Hard Tapping Sound - Untuk klik tombol UI & Lock kartu")]
    public AudioClip uiClickSFX;
    [Tooltip("Opsional: jika kosong otomatis pakai Card Flip bernada rendah saat menu diagonal terbuka")]
    public AudioClip menuOpenSFX;
    [Tooltip("Opsional: jika kosong otomatis pakai Card Shuffle saat panel Draft Buff muncul")]
    public AudioClip draftOpenSFX;

    [Header("Penguat Volume SFX (Bisa > 1 untuk File Rekaman Pelan)")]
    [Range(0f, 1.5f)] public float sfxVolume = 0.85f;
    [Range(0f, 3f)] public float knightSwordVolume = 1.8f;
    [Range(0f, 3f)] public float lancerSpearVolume = 1.15f;
    [Range(0f, 3f)] public float cardShuffleVolume = 2.2f;
    [Range(0f, 3f)] public float cardFlipVolume = 1.1f;

    [Header("Variasi Pitch Pertempuran (Biar Tidak Monoton)")]
    [Range(0.5f, 1.2f)] public float swordMinPitch = 0.78f;
    [Range(1.0f, 1.6f)] public float swordMaxPitch = 1.24f;
    [Range(0.5f, 1.2f)] public float spearMinPitch = 0.80f;
    [Range(1.0f, 1.6f)] public float spearMaxPitch = 1.28f;

    public int sfxPoolSize = 10;

    private AudioSource bgmSource;
    private AudioSource[] sfxPool;
    private int poolIndex = 0;
    private Coroutine bgmFadeRoutine;
    private float lastSwordPitch = 1f;
    private float lastSpearPitch = 1f;

    private void Awake()
    {
        if (main != null && main != this)
        {
            Destroy(gameObject);
            return;
        }
        main = this;

        if (persistAcrossScenes)
{
    DontDestroyOnLoad(gameObject);
}

        if (persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        sfxPool = new AudioSource[sfxPoolSize];
        for (int i = 0; i < sfxPoolSize; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            sfxPool[i] = src;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (main == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void Start()
    {
        if (chillBGM != null)
        {
            PlayBGM(chillBGM, false);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (chillBGM != null && bgmSource.clip != chillBGM)
        {
            PlayChillBGM();
        }
    }

    public void UpdateBGMForWave(int waveNumber)
    {
        if (waveNumber > 0 && waveNumber % 10 == 0)
        {
            PlayBossBGM();
        }
        else
        {
            PlayChillBGM();
        }
    }

    public void PlayChillBGM() => PlayBGM(chillBGM, true);
    public void PlayBossBGM() => PlayBGM(bossBGM, true);

    public void PlayBGM(AudioClip newClip, bool useFade = true)
    {
        if (newClip == null) return;
        if (bgmSource.clip == newClip && bgmSource.isPlaying) return;

        if (bgmFadeRoutine != null) StopCoroutine(bgmFadeRoutine);

        if (!useFade || !bgmSource.isPlaying || bgmFadeDuration <= 0f)
        {
            bgmSource.clip = newClip;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }
        else
        {
            bgmFadeRoutine = StartCoroutine(FadeSwitchBGM(newClip));
        }
    }

    private IEnumerator FadeSwitchBGM(AudioClip nextClip)
    {
        float halfDur = bgmFadeDuration * 0.5f;
        float startVol = bgmSource.volume;

        float elapsed = 0f;
        while (elapsed < halfDur)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(startVol, 0f, elapsed / halfDur);
            yield return null;
        }

        bgmSource.clip = nextClip;
        bgmSource.Play();

        elapsed = 0f;
        while (elapsed < halfDur)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(0f, bgmVolume, elapsed / halfDur);
            yield return null;
        }

        bgmSource.volume = bgmVolume;
        bgmFadeRoutine = null;
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f, bool randomPitch = false, float minPitch = 0.92f, float maxPitch = 1.08f)
    {
        float chosenPitch = randomPitch ? Random.Range(minPitch, maxPitch) : 1f;
        PlaySFXWithPitch(clip, volumeScale, chosenPitch);
    }

    private void PlaySFXWithPitch(AudioClip clip, float volumeScale, float pitch)
    {
        if (clip == null || sfxPool == null || sfxPool.Length == 0) return;

        AudioSource src = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % sfxPool.Length;

        src.pitch = pitch;
        src.volume = 1f; // Biarkan 1f agar PlayOneShot bisa menguatkan volume > 1.0 untuk rekaman yang pelan
        src.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    // Mencegah dua serangan berturut-turut jatuh di pitch yang hampir sama
    private float GetVariedPitch(float minPitch, float maxPitch, ref float lastPitch)
    {
        float p = Random.Range(minPitch, maxPitch);
        if (Mathf.Abs(p - lastPitch) < 0.09f)
        {
            p = Random.Range(minPitch, maxPitch);
        }
        lastPitch = p;
        return p;
    }

    // === Shortcut 1 Baris ===
    public void PlayKnightSword()
    {
        float p = GetVariedPitch(swordMinPitch, swordMaxPitch, ref lastSwordPitch);
        float volJitter = Random.Range(0.92f, 1.08f);
        PlaySFXWithPitch(knightSwordSFX, knightSwordVolume * volJitter, p);
    }

    public void PlayLancerSpear()
    {
        float p = GetVariedPitch(spearMinPitch, spearMaxPitch, ref lastSpearPitch);
        float volJitter = Random.Range(0.92f, 1.08f);
        PlaySFXWithPitch(lancerSpearSFX, lancerSpearVolume * volJitter, p);
    }

    public void PlayBaseHit()       => PlaySFX(baseHitSFX, 1.15f, true, 0.92f, 1.06f);
    public void PlayEnemyDeath()    => PlaySFX(enemyDeathSFX, 0.9f, true, 0.88f, 1.18f);

    public void PlayCardFlip()      => PlaySFX(cardFlipSFX, cardFlipVolume, true, 0.94f, 1.08f);
    public void PlayCardShuffle()   => PlaySFX(cardShuffleSFX, cardShuffleVolume, true, 0.96f, 1.05f);
    public void PlayCoin()          => PlaySFX(coinSFX, 0.95f, true, 0.92f, 1.15f);

    public void PlayPlaceUnit()     => PlaySFX(placeUnitSFX, 1.05f, true, 0.95f, 1.05f);
    public void PlayInvalidAction() => PlaySFX(invalidActionSFX, 1.0f, false);

    public void PlayUIClick()       => PlaySFX(uiClickSFX, 0.85f, true, 0.96f, 1.04f);

    public void PlayMenuOpen()
    {
        if (menuOpenSFX != null)
        {
            PlaySFX(menuOpenSFX, 1.0f, false);
        }
        else if (cardFlipSFX != null)
        {
            // Fallback tanpa aset baru: suara flip bernada sedikit lebih berat terasa seperti swoosh pita menu
            PlaySFXWithPitch(cardFlipSFX, cardFlipVolume * 1.15f, 0.82f);
        }
        else
        {
            PlayUIClick();
        }
    }

    public void PlayDraftOpen()
    {
        if (draftOpenSFX != null)
        {
            PlaySFX(draftOpenSFX, 1.1f, false);
        }
        else
        {
            // Fallback tanpa aset baru: bunyi kocokan kartu saat 3 kartu buff dibagikan
            PlayCardShuffle();
        }
    }
}