using UnityEngine;

public enum CardRarity
{
    Common,    // Bobot 70 (sering muncul)
    Rare,      // Bobot 25 (jarang muncul)
    VeryRare   // Bobot 8  (sangat langka)
}

[CreateAssetMenu(fileName = "New Buff Card", menuName = "Drafting/Card")]
public class CardData : ScriptableObject
{
    public string cardName;
    public Sprite cardIcon;

    [Header("Rarity Kartu")]
    public CardRarity rarity = CardRarity.Common;

    public BuffTarget targetUnit;
    public float buffAmount;

    public float GetDropWeight()
    {
        switch (rarity)
        {
            case CardRarity.VeryRare: return 8f;
            case CardRarity.Rare:     return 25f;
            default:                  return 70f;
        }
    }
}

public enum BuffTarget
{
    ArcherDamage,
    ArcherAttackSpeed,
    ArcherCriticalRate,
    ArcherAttackRange,

    // === KNIGHT ===
    KnightDeflectDamage,
    KnightAttackSpeed,
    KnightDamage,
    KnightAttackRange,
    KnightBaseHP,

    // === LANCER ===
    LancerBleedDuration,
    LancerAttackSpeed,
    LancerDamage,

    // === MONK ===
    MonkAoESlow,
    MonkDamage,
    MonkAttackSpeed,

    // === TAMBAHAN BARU (Wajib di paling bawah agar kartu lama tidak bergeser) ===
    KnightKillHeal,

    // === GLOBAL UTILITY (RARE) ===
    GlobalCostDiscount,     // Charismatic Leader (buffAmount = 0.1)
    GlobalGoldDropBonus,    // Bounty Contract (buffAmount = 0.05)
    GlobalEmergencyShield,  // Emergency Shield (buffAmount = 1)
    GlobalFortifiedWalls    // Fortified Walls (buffAmount = 10)
}