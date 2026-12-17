using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DraftManager : MonoBehaviour
{
    public static DraftManager main;

    [Header("UI References")]
    public GameObject draftPanel; // Panel UI yang menutupi layar
    public Transform cardContainer; // Tempat kartu akan di-spawn (biasanya pakai Horizontal Layout Group)
    public GameObject draftCardPrefab; // Prefab UI Kartu
    public Button rerollButton;

    [Header("Drafting Settings")]
    public List<CardData> allAvailableCards;
    public int rerollCost = 50;

    private int rerollCount = 1;

    private void Awake()
    {
        main = this;
        draftPanel.SetActive(false);
    }

    // Dipanggil oleh sistem Wave setiap 3 round sekali saat musuh habis
    public void StartDraftPhase()
    {
        if (BuildManager.main != null && BuildManager.main.IsBuilding())
        {
            BuildManager.main.CancelBuilding();
        }

        Time.timeScale = 0f;
        draftPanel.SetActive(true);
        AudioManager.main?.PlayDraftOpen();

        rerollCount = 1;
        UpdateRerollUI();
        RollCards();

        // Munculkan banner tutorial penjelasan kartu buff saat Draft pertama kali terbuka
        TutorialSpotlightManager.main?.NotifyFirstDraftOpened(cardContainer as RectTransform);
    }

    public void RollCards()
    {
        foreach (Transform child in cardContainer)
        {
            Destroy(child.gameObject);
        }

        List<CardData> cardPool = new List<CardData>(allAvailableCards);

        // Ambil 3 kartu acak berbobot (Common 70, Rare 25, VeryRare 8) tanpa duplikat
        for (int i = 0; i < 3; i++)
        {
            if (cardPool.Count == 0) break;

            CardData selectedCard = PickWeightedCard(cardPool);
            if (selectedCard == null) break;

            cardPool.Remove(selectedCard);

            GameObject newCard = Instantiate(draftCardPrefab, cardContainer);
            newCard.GetComponent<UICardDisplay>().SetupCard(selectedCard);
        }
    }

    private CardData PickWeightedCard(List<CardData> pool)
    {
        float totalWeight = 0f;
        foreach (CardData card in pool)
        {
            totalWeight += (card != null) ? card.GetDropWeight() : 0f;
        }

        if (totalWeight <= 0f) return pool[Random.Range(0, pool.Count)];

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (CardData card in pool)
        {
            cumulative += (card != null) ? card.GetDropWeight() : 0f;
            if (roll <= cumulative)
            {
                return card;
            }
        }

        return pool[pool.Count - 1];
    }

    public void OnRerollClicked()
    {
        if (rerollCount > 0 && GameManager.main.gold >= rerollCost)
        {
            GameManager.main.AddGold(-rerollCost);
            AudioManager.main?.PlayCardShuffle();
            rerollCount = 0;
            UpdateRerollUI();
            RollCards();
        }
        else
        {
            AudioManager.main?.PlayInvalidAction();
        }
    }

    private void UpdateRerollUI()
    {
        bool canReroll = (rerollCount > 0 && GameManager.main.gold >= rerollCost);
        rerollButton.interactable = canReroll;
    }

    public void OnCardChosen(CardData chosenCard)
    {
        AudioManager.main?.PlayCardFlip();

        BuffManager.main.ApplyBuff(chosenCard);

        // Selesaikan tutorial setelah pemain memilih kartu buff pertamanya
        TutorialSpotlightManager.main?.NotifyFirstDraftPicked();

        draftPanel.SetActive(false);
        Time.timeScale = 1f;

        EnemySpawner.main.LanjutSetelahDraft();
    }
}