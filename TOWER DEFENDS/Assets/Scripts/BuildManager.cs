using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BuildManager : MonoBehaviour
{
    public static BuildManager main;

    [Header("Referensi Pabrik Archer")]
    public GameObject archerPrefab;
    public Sprite archerSprite;

    [Header("Referensi Pabrik Monk")]
    public GameObject monkPrefab;
    public Sprite monkSprite;

    [Header("Referensi Pabrik Lancer")]
    public GameObject lancerPrefab;
    public Sprite lancerSprite;

    [Header("Referensi Pabrik Knight")]
    public GameObject knightPrefab;
    public Sprite knightSprite;

    [Header("Referensi Pabrik Pawn Miner")]
    public GameObject pawnPrefab;
    public Sprite pawnSprite;

    [Header("Sensor Lapak & Tower")]
    public LayerMask towerLayer;
    public LayerMask defenderLayer;
    public LayerMask normalLapakLayer;
    public LayerMask pathLapakLayer;
    public float checkRadius = 0.5f;

    [Header("Efek Bongkar Tower")]
    public Sprite[] sellExplosionSprites;

    [Header("Gambar Kursor")]
    public Texture2D cursorDefault;
    public Texture2D cursorValid;
    public Texture2D cursorInvalid;

    private GameObject towerToBuild;
    private int currentPrice;
    private SpriteRenderer hologramRenderer;
    private bool isBuildingKnight = false;

    // Mencatat unit yang sedang menempati tiap petak (otomatis kosong lagi jika unit Destroy/dijual)
    private Dictionary<Transform, GameObject> occupiedLapaks = new Dictionary<Transform, GameObject>();

    [HideInInspector] public bool isCanBuild = false;
    [HideInInspector] public Transform validLapak;

    private void Awake()
    {
        main = this;
        hologramRenderer = GetComponent<SpriteRenderer>();
        Cursor.SetCursor(cursorDefault, Vector2.zero, CursorMode.Auto);
    }

    public void SelectUnitFromCard(UnitType type, int price)
    {
        int finalPrice = BuffManager.main != null
            ? BuffManager.main.GetDiscountedPrice(price)
            : price;

        switch (type)
        {
            case UnitType.Archer: SelectArcher(finalPrice); break;
            case UnitType.Monk:   SelectMonk(finalPrice);   break;
            case UnitType.Lancer: SelectLancer(finalPrice); break;
            case UnitType.Knight: SelectKnight(finalPrice); break;
            case UnitType.Pawn:   SelectPawn(finalPrice);   break;
        }

        if (TowerRangeIndicator.main != null)
        {
            if (type == UnitType.Pawn)
                TowerRangeIndicator.main.Hide();
            else
                TowerRangeIndicator.main.ShowForTower(towerToBuild, type);
        }
    }

    public void SelectArcher(int price)
    {
        towerToBuild = archerPrefab;
        currentPrice = price;
        hologramRenderer.sprite = archerSprite;
        isBuildingKnight = false;
    }

    public void SelectMonk(int price)
    {
        towerToBuild = monkPrefab;
        currentPrice = price;
        hologramRenderer.sprite = monkSprite;
        isBuildingKnight = false;
    }

    public void SelectLancer(int price)
    {
        towerToBuild = lancerPrefab;
        currentPrice = price;
        hologramRenderer.sprite = lancerSprite;
        isBuildingKnight = false;
    }

    public void SelectKnight(int price)
    {
        towerToBuild = knightPrefab;
        currentPrice = price;
        hologramRenderer.sprite = knightSprite;
        isBuildingKnight = true;
    }

    public void SelectPawn(int price)
    {
        towerToBuild = pawnPrefab;
        currentPrice = price;
        hologramRenderer.sprite = pawnSprite;
        isBuildingKnight = false;
    }

    private void Update()
    {
        if (towerToBuild != null)
        {
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            transform.position = mousePos;

            LayerMask activeLapakLayer = isBuildingKnight ? pathLapakLayer : normalLapakLayer;
            LayerMask activeObstacleLayer = isBuildingKnight ? defenderLayer : towerLayer;

            Collider2D areaSah = Physics2D.OverlapCircle(mousePos, checkRadius, activeLapakLayer);
            bool isLapakValid = (areaSah != null);
            bool isGridEmpty = false;

            if (isLapakValid)
            {
                // 1. Cek physics tepat di pusat petak (radius kecil agar tidak kena petak sebelah)
                bool noPhysicsObstacle = Physics2D.OverlapCircle(areaSah.transform.position, 0.25f, activeObstacleLayer) == null;

                // 2. Cek catatan Dictionary (anti-timpa walaupun prefab tidak punya Collider/Layer)
                bool notTrackedOccupied = !occupiedLapaks.TryGetValue(areaSah.transform, out GameObject existingUnit) || existingUnit == null;

                isGridEmpty = noPhysicsObstacle && notTrackedOccupied;
            }

            bool isNotOverUI = !EventSystem.current.IsPointerOverGameObject();
            bool isUangCukup = (GameManager.main.gold >= currentPrice);
            bool isPawnLimitOk = (towerToBuild != pawnPrefab) || (PawnMiner.activePawnCount < PawnMiner.maxActivePawns);

            isCanBuild = isLapakValid && isGridEmpty && isNotOverUI && isUangCukup && isPawnLimitOk;
            validLapak = isCanBuild ? areaSah.transform : null;

            if (isCanBuild)
            {
                Cursor.SetCursor(cursorValid, new Vector2(cursorValid.width / 2, cursorValid.height / 2), CursorMode.Auto);
                hologramRenderer.color = new Color(1f, 1f, 1f, 0.7f);
            }
            else
            {
                Cursor.SetCursor(cursorInvalid, new Vector2(cursorInvalid.width / 2, cursorInvalid.height / 2), CursorMode.Auto);
                hologramRenderer.color = new Color(1f, 0f, 0f, 0.7f);
            }

            if (TowerRangeIndicator.main != null)
            {
                Vector3 previewPos = (isCanBuild && validLapak != null) ? validLapak.position : (Vector3)mousePos;
                TowerRangeIndicator.main.UpdatePositionAndState(previewPos, isCanBuild);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (isCanBuild)
                {
                    AttemptBuild();
                }
                else if (isNotOverUI)
                {
                    AudioManager.main?.PlayInvalidAction();
                    CancelBuilding();
                }
            }

            if (Input.GetMouseButtonDown(1))
            {
                CancelBuilding();
            }
        }
    }

    public bool IsBuilding() { return towerToBuild != null; }

    public bool AttemptBuild()
    {
        if (isCanBuild && validLapak != null)
        {
            // Pengaman ganda sebelum spawn
            if (occupiedLapaks.TryGetValue(validLapak, out GameObject existingUnit) && existingUnit != null)
            {
                AudioManager.main?.PlayInvalidAction();
                return false;
            }

            GameManager.main.AddGold(-currentPrice);

            GameObject builtUnit = Instantiate(towerToBuild, validLapak.position, Quaternion.identity);
            occupiedLapaks[validLapak] = builtUnit;
            AudioManager.main?.PlayPlaceUnit();

            // Terapkan buff petak spesial jika lapaknya berwarna
            SpecialTile specialTile = validLapak.GetComponent<SpecialTile>();
            bool isBonusTile = specialTile != null && specialTile.bonusType != TileBonusType.Normal;
            if (isBonusTile)
            {
                ApplyTileBonusToUnit(builtUnit, specialTile);
                if (TileRandomizerManager.main != null)
                {
                    TileRandomizerManager.main.RegisterBuffedUnit(builtUnit);
                }
            }

            // Kabari SimpleTutorialManager bahwa unit pertama sudah dipasang
            TutorialSpotlightManager.main?.NotifyUnitPlaced(builtUnit, isBonusTile);

            SellableTower sellScript = builtUnit.GetComponent<SellableTower>() ?? builtUnit.AddComponent<SellableTower>();
            sellScript.Setup(currentPrice);

            BalatroCard.ConsumeActiveCard();
            CancelBuilding();
            return true;
        }

        // Bunyi salah petak jika kartu dilepas (drag-drop) di area map yang tidak sah
        if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
        {
            AudioManager.main?.PlayInvalidAction();
        }
        return false;
    }

    private void ApplyTileBonusToUnit(GameObject unit, SpecialTile tile)
    {
        // Archer
        Turret archer = unit.GetComponent<Turret>();
        if (archer != null)
            archer.ApplyTileBonus(tile.DamageMultiplier, tile.CooldownMultiplier, tile.ExtraRange);

        // Lancer
        LancerTurret lancer = unit.GetComponent<LancerTurret>();
        if (lancer != null)
            lancer.ApplyTileBonus(tile.DamageMultiplier, tile.CooldownMultiplier, tile.ExtraRange);

        // Monk
        MonkTower monk = unit.GetComponent<MonkTower>();
        if (monk != null)
            monk.ApplyTileBonus(tile.DamageMultiplier, tile.CooldownMultiplier, tile.ExtraRange);

        // Knight (HP & Combat)
        KnightHealth knightHp = unit.GetComponent<KnightHealth>();
        if (knightHp != null)
            knightHp.ApplyTileHPBonus(tile.MaxHpMultiplier);

        KnightAutoCombat knightCombat = unit.GetComponent<KnightAutoCombat>();
        if (knightCombat != null)
            knightCombat.ApplyTileBonus(tile.DamageMultiplier, tile.CooldownMultiplier, tile.ExtraRange);
    }

    public void CancelBuilding()
    {
        towerToBuild = null;
        hologramRenderer.sprite = null;
        isBuildingKnight = false;
        Cursor.SetCursor(cursorDefault, Vector2.zero, CursorMode.Auto);

        if (TowerRangeIndicator.main != null)
        {
            TowerRangeIndicator.main.Hide();
        }

        BalatroCard.ResetActiveCard();
    }
}