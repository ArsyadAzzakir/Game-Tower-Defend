using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BalatroDeckManager : MonoBehaviour
{
    public static BalatroDeckManager main;

    [Header("Pengaturan Deck & Prefab")]
    public GameObject cardPrefab;
    public RectTransform cardContainer;
    public List<CardDefinition> unitPool;

    [Header("Aturan Meja Kartu")]
    public int maxCardsOnTable = 5;
    public float cardSpacing = 130f;

    [Header("Status Wave (Otomatis Naik Tiap Wave Baru)")]
    public int currentWave = 1;

    [Header("Sistem Harga Reroll")]
    public int baseRerollCost = 5;             // Harga awal
    public int costIncrement = 5;              // Kenaikan harga tiap klik
    private int currentRerollCost;             // Harga saat ini
    public TextMeshProUGUI rerollButtonText;   // Referensi teks di tombol Reroll

    [HideInInspector]
    public List<BalatroCard> spawnedCards = new List<BalatroCard>();
    [HideInInspector] public BalatroCard tutorialArcherCard;

    private void Awake()
    {
        main = this;
    }

    private void Start()
    {
        currentWave = 1;
        currentRerollCost = baseRerollCost;
        UpdateRerollUI();
        FillTableWithRandomCards();
    }

    private void Update()
    {
        UpdateCardHorizontalPositions();

        if (Input.GetKeyDown(KeyCode.R))
        {
            RerollHand();
        }
    }

    public void FillTableWithRandomCards()
    {
        int cardsNeeded = maxCardsOnTable - spawnedCards.Count;
        for (int i = 0; i < cardsNeeded; i++)
        {
            DrawSingleRandomCard();
        }
    }

    public void DrawSingleRandomCard()
{
    if (spawnedCards.Count >= maxCardsOnTable || unitPool.Count == 0) return;

    CardDefinition randomData = null;

    // Pastikan minimal ada 1 kartu Archer di awal Wave 1 untuk tutorial
    bool needTutorialArcher = currentWave == 1 && tutorialArcherCard == null
        && (TutorialSpotlightManager.main == null || TutorialSpotlightManager.main.IsTutorialActive);

    if (needTutorialArcher)
    {
        randomData = unitPool.Find(c => c.unitType == UnitType.Archer);
    }

    if (randomData == null)
        randomData = GetWeightedRandomCard();

    if (randomData == null) return;

    GameObject newCardObj = Instantiate(cardPrefab, cardContainer);
    BalatroCard cardScript = newCardObj.GetComponent<BalatroCard>();

    cardScript.SetupCard(randomData);
    spawnedCards.Add(cardScript);

    if (randomData.unitType == UnitType.Archer && tutorialArcherCard == null)
        tutorialArcherCard = cardScript;
}

    private CardDefinition GetWeightedRandomCard()
    {
        float totalWeight = 0f;
        float[] weights = new float[unitPool.Count];

        for (int i = 0; i < unitPool.Count; i++)
        {
            weights[i] = GetUnitWeightByWave(unitPool[i].unitType, currentWave);
            totalWeight += weights[i];
        }

        if (totalWeight <= 0f)
        {
            return unitPool[Random.Range(0, unitPool.Count)];
        }

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < unitPool.Count; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative)
            {
                return unitPool[i];
            }
        }

        return unitPool[unitPool.Count - 1];
    }

    private float GetUnitWeightByWave(UnitType unitType, int wave)
    {
        // Wave 7 ke atas: unit tempur dominan dan rata, Pawn sedikit lebih jarang
        if (wave >= 7)
        {
            return unitType == UnitType.Pawn ? 15f : 25f;
        }

        // Wave 4 - 6: seimbang, Monk & Knight mulai naik, Pawn tetap stabil untuk ekonomi
        if (wave >= 4)
        {
            switch (unitType)
            {
                case UnitType.Archer: return 30f;
                case UnitType.Lancer: return 25f;
                case UnitType.Monk:   return 20f;
                case UnitType.Knight: return 15f;
                case UnitType.Pawn:   return 15f;
                default:              return 20f;
            }
        }

        // Wave 1 - 3: unit murah dominan, Pawn cukup sering muncul untuk investasi awal
        switch (unitType)
        {
            case UnitType.Archer: return 45f;
            case UnitType.Lancer: return 30f;
            case UnitType.Pawn:   return 15f;
            case UnitType.Monk:   return 10f;
            case UnitType.Knight: return 5f;
            default:              return 10f;
        }
    }

    public void RerollHand()
    {
        if (GameManager.main.gold < currentRerollCost) return;

        GameManager.main.AddGold(-currentRerollCost);
        AudioManager.main?.PlayCardShuffle();

        currentRerollCost += costIncrement;
        UpdateRerollUI();

        for (int i = spawnedCards.Count - 1; i >= 0; i--)
        {
            if (!spawnedCards[i].isSaved)
            {
                if (BalatroCard.activeCard == spawnedCards[i])
                    BuildManager.main.CancelBuilding();

                Destroy(spawnedCards[i].gameObject);
                spawnedCards.RemoveAt(i);
            }
        }
        FillTableWithRandomCards();
    }

    // Dipanggil oleh EnemySpawner / WaveManager saat gelombang baru muncul
    public void ResetRerollCostForNewWave()
    {
        // Cegah wave loncat jadi 2 jika script spawner ikut memanggil ini tepat di awal frame Wave 1
        if (Time.timeSinceLevelLoad > 1f)
        {
            currentWave++;

            // Acak ulang maksimal 3 petak spesial untuk wave baru
            if (TileRandomizerManager.main != null)
            {
                TileRandomizerManager.main.RandomizeTilesForNewWave();
            }
        }

        // 1. Reset harga kembali ke harga dasar (misal 5G)
        currentRerollCost = baseRerollCost;
        UpdateRerollUI();

        // 2. OTOMATIS REROLL GRATIS: Buang semua kartu kecuali yang DISIMPAN/DIKUNCI
        for (int i = spawnedCards.Count - 1; i >= 0; i--)
        {
            if (!spawnedCards[i].isSaved)
            {
                if (BalatroCard.activeCard == spawnedCards[i])
                    BuildManager.main.CancelBuilding();

                Destroy(spawnedCards[i].gameObject);
                spawnedCards.RemoveAt(i);
            }
        }

        // 3. Tarik kartu acak baru dari Deck untuk mengisi slot yang kosong
        FillTableWithRandomCards();
    }

    private void UpdateRerollUI()
    {
        if (rerollButtonText != null)
        {
            rerollButtonText.text = currentRerollCost + "G";
        }
    }

    public void RemoveCardFromTable(BalatroCard card)
    {
        if (spawnedCards.Contains(card)) spawnedCards.Remove(card);
    }

    private void UpdateCardHorizontalPositions()
    {
        int count = spawnedCards.Count;
        if (count == 0) return;

        float startX = -((count - 1) * cardSpacing) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            if (spawnedCards[i] != null && !spawnedCards[i].isDragging)
            {
                float targetX = startX + (i * cardSpacing);
                spawnedCards[i].SetTargetX(targetX);
            }
        }
    }
}

public enum UnitType { Knight, Archer, Lancer, Monk, Pawn }

[System.Serializable]
public class CardDefinition
{
    public string cardName;
    public UnitType unitType;
    public Sprite cardSprite;
    public int basePrice = 50;
}