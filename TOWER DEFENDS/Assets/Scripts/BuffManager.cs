using UnityEngine;

public class BuffManager : MonoBehaviour
{
    public static BuffManager main;

    [Header("Global Stat Multipliers (Archer)")]
    public float archerDamageMultiplier = 1.0f;
    public float archerAttackSpeedMultiplier = 1.0f;
    public float archerCriticalRateBonus = 0f;
    public float archerAttackRangeMultiplier = 1.0f;

    [Header("Knight Buffs")]
    public float knightDeflectMultiplier = 0f;
    public float knightAttackSpeedMultiplier = 1.0f;
    public float knightDamageMultiplier = 1.0f;
    public float knightAttackRangeMultiplier = 1.0f;
    public float knightBaseHPMultiplier = 1.0f;
    public float knightKillHealPercent = 0f; // BBQ Time (0.05 = +5% Heal per kill)

    [Header("BBQ Time - Prefab Drop Daging")]
    public GameObject meatPickupPrefab;

    [Header("Lancer Buffs")]
    public float lancerBleedDuration = 0f;
    public float lancerAttackSpeedMultiplier = 1.0f;
    public float lancerDamageMultiplier = 1.0f;

    [Header("Monk Buffs")]
    public float monkAttackSpeedMultiplier = 1.0f;
    public float monkSlowDuration = 0f;
    public float monkDamageMultiplier = 1.0f;

    [Header("Global Utility Buffs")]
    [Range(0f, 0.5f)] public float unitCostDiscount = 0f; // Maksimal diskon 50%
    public float goldDropBonusPercent = 0f;               // Bonus drop koin musuh
    public int emergencyShieldPerWave = 0;                // Jumlah blokir serangan markas tiap wave
    public int currentWaveShields = 0;                    // Sisa perisai aktif di wave sekarang
    public int totalBonusBaseHP = 0;                      // Total tambahan Max HP markas (untuk info di Guide)

    private float goldBonusRemainder = 0f;                // Penampung pecahan +5% agar koin tidak hilang dibulatkan

    private void Awake()
    {
        if (main == null)
        {
            main = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ApplyBuff(CardData card)
    {
        switch (card.targetUnit)
        {
            // === ARCHER ===
            case BuffTarget.ArcherDamage:
                archerDamageMultiplier += card.buffAmount;
                break;
            case BuffTarget.ArcherAttackSpeed:
                archerAttackSpeedMultiplier += card.buffAmount;
                break;
            case BuffTarget.ArcherCriticalRate:
                archerCriticalRateBonus += card.buffAmount;
                break;
            case BuffTarget.ArcherAttackRange:
                archerAttackRangeMultiplier += card.buffAmount;
                break;

            // === KNIGHT ===
            case BuffTarget.KnightDeflectDamage:
                knightDeflectMultiplier += card.buffAmount;
                break;
            case BuffTarget.KnightAttackSpeed:
                knightAttackSpeedMultiplier += card.buffAmount;
                break;
            case BuffTarget.KnightDamage:
                knightDamageMultiplier += card.buffAmount;
                break;
            case BuffTarget.KnightAttackRange:
                knightAttackRangeMultiplier += card.buffAmount;
                break;
            case BuffTarget.KnightBaseHP:
                knightBaseHPMultiplier += card.buffAmount;
                break;
            case BuffTarget.KnightKillHeal:
                knightKillHealPercent += card.buffAmount;
                break;

            // === LANCER ===
            case BuffTarget.LancerBleedDuration:
                lancerBleedDuration += card.buffAmount;
                break;
            case BuffTarget.LancerAttackSpeed:
                lancerAttackSpeedMultiplier += card.buffAmount;
                break;
            case BuffTarget.LancerDamage:
                lancerDamageMultiplier += card.buffAmount;
                break;

            // === MONK ===
            case BuffTarget.MonkAttackSpeed:
                monkAttackSpeedMultiplier += card.buffAmount;
                break;
            case BuffTarget.MonkAoESlow:
                monkSlowDuration += card.buffAmount;
                break;
            case BuffTarget.MonkDamage:
                monkDamageMultiplier += card.buffAmount;
                break;

            // === GLOBAL UTILITY ===
            case BuffTarget.GlobalCostDiscount:
                unitCostDiscount = Mathf.Min(0.50f, unitCostDiscount + card.buffAmount);
                break;
            case BuffTarget.GlobalGoldDropBonus:
                goldDropBonusPercent += card.buffAmount;
                break;
            case BuffTarget.GlobalEmergencyShield:
                int shieldAdd = Mathf.Max(1, Mathf.RoundToInt(card.buffAmount));
                emergencyShieldPerWave += shieldAdd;
                currentWaveShields += shieldAdd;
                break;
            case BuffTarget.GlobalFortifiedWalls:
                int hpBonus = Mathf.Max(1, Mathf.RoundToInt(card.buffAmount));
                totalBonusBaseHP += hpBonus;
                if (GameManager.main != null)
                {
                    // Memanggil AddMaxAndHealHP(int) di GameManager tanpa memicu error kompilasi jika belum ditambahkan
                    GameManager.main.SendMessage("AddMaxAndHealHP", hpBonus, SendMessageOptions.DontRequireReceiver);
                }
                break;
        }

        Debug.Log($"Buff Diterapkan! {card.targetUnit} bertambah {card.buffAmount}");
    }

    // === Helper untuk Charismatic Leader ===
    public int GetDiscountedPrice(int basePrice)
    {
        if (unitCostDiscount <= 0f) return basePrice;
        int discounted = Mathf.RoundToInt(basePrice * (1f - unitCostDiscount));
        return Mathf.Max(1, discounted);
    }

    // === Helper untuk Bounty Contract ===
    public int CalculateGoldWithBonus(int baseGold)
    {
        if (goldDropBonusPercent <= 0f || baseGold <= 0) return baseGold;

        float exactBonus = baseGold * goldDropBonusPercent + goldBonusRemainder;
        int extraGold = Mathf.FloorToInt(exactBonus);
        goldBonusRemainder = exactBonus - extraGold;

        return baseGold + extraGold;
    }

    // === Helper untuk Emergency Shield ===
    public void ResetWaveShields()
    {
        currentWaveShields = emergencyShieldPerWave;
    }

    public bool TryConsumeEmergencyShield()
    {
        if (currentWaveShields > 0)
        {
            currentWaveShields--;
            return true;
        }
        return false;
    }
}