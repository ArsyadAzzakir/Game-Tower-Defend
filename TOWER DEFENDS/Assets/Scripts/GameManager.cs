using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager main; // Agar mudah diakses oleh skrip lain

    [Header("Player Stats")]
    public int gold = 50;
    public int maxGold = 150; // Batas maksimal koin
    public int baseHealth = 20;
    public int maxBaseHealth = 20;

    [Header("UI References")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI goldTextShadow;
    public Image healthBarFill;
    public TextMeshProUGUI healthText; // Tarik teks angka HP (misal "20/20") ke sini

    private Color defaultHealthColor;
    private Vector3 defaultBarScale;
    private Coroutine hpPulseRoutine;

    private void Awake()
    {
        if (main == null) main = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        gold = Mathf.Clamp(gold, 0, maxGold);

        if (healthBarFill != null)
        {
            defaultHealthColor = healthBarFill.color;
            defaultBarScale = healthBarFill.transform.localScale;
        }

        UpdateGoldUI();
        UpdateHealthUI();
    }

    public void AddGold(int amount)
    {
        gold = Mathf.Clamp(gold + amount, 0, maxGold);
        Debug.Log($"Dapat Gold: {amount} | Total Saldo: {gold}/{maxGold}");
        UpdateGoldUI();
    }

    // Dipanggil oleh BuffManager saat mengambil kartu Fortified Walls
    public void AddMaxAndHealHP(int amount)
    {
        maxBaseHealth += amount;
        baseHealth = Mathf.Min(maxBaseHealth, baseHealth + amount);
        Debug.Log($"Fortified Walls aktif! HP Markas: {baseHealth}/{maxBaseHealth}");
        UpdateHealthUI();

        if (healthBarFill != null)
        {
            if (hpPulseRoutine != null) StopCoroutine(hpPulseRoutine);
            hpPulseRoutine = StartCoroutine(PulseHealthBarRoutine());
        }
    }

    public void BaseTakeDamage(int damage)
    {
        // Cek kartu Emergency Shield: blokir serangan jika masih punya perisai di wave ini
        if (BuffManager.main != null && BuffManager.main.TryConsumeEmergencyShield())
        {
            Debug.Log($"Emergency Shield memblokir {damage} damage! Sisa perisai wave ini: {BuffManager.main.currentWaveShields}");
            AudioManager.main?.PlayPlaceUnit();
            return;
        }

        baseHealth = Mathf.Max(0, baseHealth - damage);
        Debug.Log("Markas Diserang! Sisa Nyawa: " + baseHealth);
        UpdateHealthUI();

        AudioManager.main?.PlayBaseHit();
        if (CameraShake.main != null)
        {
            CameraShake.main.Shake(0.15f, 0.1f);
        }

        if (baseHealth <= 0)
        {
            Debug.Log("GAME OVER!");
            if (GameOverScreen.main != null)
            {
                GameOverScreen.main.MunculkanGameOver();
            }
        }
    }

    private void UpdateGoldUI()
    {
        string displayGold = $"{gold}/{maxGold}";

        if (goldText != null)
            goldText.text = displayGold;

        if (goldTextShadow != null)
            goldTextShadow.text = displayGold;
    }

    private void UpdateHealthUI()
    {
        if (healthBarFill != null && maxBaseHealth > 0)
        {
            healthBarFill.fillAmount = (float)baseHealth / maxBaseHealth;
        }

        if (healthText != null)
        {
            healthText.text = $"{baseHealth}/{maxBaseHealth}";
        }
    }

    private IEnumerator PulseHealthBarRoutine()
    {
        float duration = 0.35f;
        float elapsed = 0f;
        Color highlightColor = new Color(0.4f, 1f, 0.5f, 1f); // Hijau terang sesaat

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // Tetap jalan meski draft mem-pause Time.timeScale
            float t = Mathf.Sin((elapsed / duration) * Mathf.PI);

            healthBarFill.transform.localScale = defaultBarScale * (1f + 0.12f * t);
            healthBarFill.color = Color.Lerp(defaultHealthColor, highlightColor, t);
            yield return null;
        }

        healthBarFill.transform.localScale = defaultBarScale;
        healthBarFill.color = defaultHealthColor;
        hpPulseRoutine = null;
    }
}