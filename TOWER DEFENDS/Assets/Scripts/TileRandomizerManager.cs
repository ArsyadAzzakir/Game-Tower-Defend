using System.Collections.Generic;
using UnityEngine;

public class TileRandomizerManager : MonoBehaviour
{
    public static TileRandomizerManager main;

    [Header("Wadah Lapak (Tarik dari Hierarchy)")]
    [Tooltip("Tarik objek SemuaLapak (lapak rumput Archer, Lancer, Monk)")]
    public Transform normalLapakContainer;
    [Tooltip("Tarik objek PathKnight (lapak jalan khusus Knight)")]
    public Transform pathLapakContainer;

    [Header("Peluang Random Event Jumlah Petak Per Wave")]
    public float weight0Tiles = 20f;
    public float weight1Tile = 35f;
    public float weight2Tiles = 30f;
    public float weight3Tiles = 15f;

    [Header("Aturan Petak Jalanan Knight")]
    [Range(0f, 1f)]
    public float pathTileChance = 0.35f;
    public int maxPathTilesPerWave = 1;

    [Header("Layer Visual Overlay")]
    public int overlaySortingOrder = 3;

    private List<SpecialTile> normalTiles = new List<SpecialTile>();
    private List<SpecialTile> pathTiles = new List<SpecialTile>();

    // Daftar unit yang sedang mendapat buff petak sementara di wave ini
    private List<GameObject> buffedUnitsThisWave = new List<GameObject>();

    private void Awake()
    {
        main = this;
    }

    private void Start()
    {
        RandomizeTilesForNewWave();
    }

    public void RegisterBuffedUnit(GameObject unit)
    {
        if (unit != null && !buffedUnitsThisWave.Contains(unit))
        {
            buffedUnitsThisWave.Add(unit);
        }
    }

    private void ResetAllTemporaryTileBuffs()
    {
        foreach (GameObject unit in buffedUnitsThisWave)
        {
            if (unit == null) continue; // Skip jika sudah mati atau dijual

            Turret archer = unit.GetComponent<Turret>();
            if (archer != null) archer.ApplyTileBonus(1f, 1f, 0f);

            LancerTurret lancer = unit.GetComponent<LancerTurret>();
            if (lancer != null) lancer.ApplyTileBonus(1f, 1f, 0f);

            MonkTower monk = unit.GetComponent<MonkTower>();
            if (monk != null) monk.ApplyTileBonus(1f, 1f, 0f);

            KnightHealth knightHp = unit.GetComponent<KnightHealth>();
            if (knightHp != null) knightHp.ApplyTileHPBonus(1f);

            KnightAutoCombat knightCombat = unit.GetComponent<KnightAutoCombat>();
            if (knightCombat != null) knightCombat.ApplyTileBonus(1f, 1f, 0f);
        }

        buffedUnitsThisWave.Clear();
    }

    public void RandomizeTilesForRun()
    {
        RandomizeTilesForNewWave();
    }

    public void RandomizeTilesForNewWave()
    {
        // 0. Cabut semua buff temporer dari wave sebelumnya
        ResetAllTemporaryTileBuffs();

        normalTiles.Clear();
        pathTiles.Clear();

        if (normalLapakContainer != null)
            CollectTilesFromContainer(normalLapakContainer, normalTiles);

        if (pathLapakContainer != null)
            CollectTilesFromContainer(pathLapakContainer, pathTiles);

        if ((normalTiles.Count == 0 || pathTiles.Count == 0) && BuildManager.main != null)
            CollectFallbackByLayer();

        // 1. Bersihkan semua visual petak buff dari wave sebelumnya
        foreach (SpecialTile t in normalTiles) t.ClearBonus();
        foreach (SpecialTile t in pathTiles) t.ClearBonus();

        // 2. Undi jumlah petak event untuk wave ini (0, 1, 2, atau 3)
        int totalToSpawn = RollTileCount();
        if (totalToSpawn <= 0) return;

        // 3. Saring hanya petak yang masih KOSONG
        List<SpecialTile> emptyGrass = GetEmptyTiles(normalTiles, isPath: false);
        List<SpecialTile> emptyPath = GetEmptyTiles(pathTiles, isPath: true);

        ShuffleList(emptyGrass);
        ShuffleList(emptyPath);

        int remainingQuota = totalToSpawn;

        // 4. Undi secara acak apakah ada jatah untuk jalur PathKnight
        int pathToSpawn = 0;
        if (emptyPath.Count > 0 && maxPathTilesPerWave > 0 && Random.value <= pathTileChance)
        {
            pathToSpawn = Mathf.Min(maxPathTilesPerWave, emptyPath.Count, remainingQuota);
        }

        for (int i = 0; i < pathToSpawn; i++)
        {
            TileBonusType pathBonus = Random.value < 0.65f ? TileBonusType.FortressHP : TileBonusType.PowerDamage;
            emptyPath[i].SetBonus(pathBonus, overlaySortingOrder);
            remainingQuota--;
        }

        // 5. Sisanya muncul di petak rumput dengan jenis buff acak & tidak kembar
        List<TileBonusType> grassBonusPool = new List<TileBonusType>
        {
            TileBonusType.PowerDamage,
            TileBonusType.SwiftCooldown,
            TileBonusType.VantageRange
        };
        ShuffleBonusTypes(grassBonusPool);

        int grassToSpawn = Mathf.Min(remainingQuota, emptyGrass.Count);
        for (int i = 0; i < grassToSpawn; i++)
        {
            TileBonusType bonus = grassBonusPool[i % grassBonusPool.Count];
            emptyGrass[i].SetBonus(bonus, overlaySortingOrder);
        }
    }

    private int RollTileCount()
    {
        float w0 = Mathf.Max(0f, weight0Tiles);
        float w1 = Mathf.Max(0f, weight1Tile);
        float w2 = Mathf.Max(0f, weight2Tiles);
        float w3 = Mathf.Max(0f, weight3Tiles);
        float total = w0 + w1 + w2 + w3;

        if (total <= 0f) return Random.Range(0, 4);

        float roll = Random.Range(0f, total);
        if (roll < w0) return 0;
        if (roll < w0 + w1) return 1;
        if (roll < w0 + w1 + w2) return 2;
        return 3;
    }

    private List<SpecialTile> GetEmptyTiles(List<SpecialTile> source, bool isPath)
    {
        List<SpecialTile> result = new List<SpecialTile>();
        LayerMask obstacleMask = 0;
        float radius = 0.4f;

        if (BuildManager.main != null)
        {
            obstacleMask = isPath ? BuildManager.main.defenderLayer : BuildManager.main.towerLayer;
            radius = BuildManager.main.checkRadius;
        }

        foreach (SpecialTile tile in source)
        {
            if (tile == null || !tile.gameObject.activeInHierarchy) continue;

            bool occupied = obstacleMask.value != 0 &&
                            Physics2D.OverlapCircle(tile.transform.position, radius, obstacleMask) != null;

            if (!occupied) result.Add(tile);
        }

        return result;
    }

    private void CollectTilesFromContainer(Transform container, List<SpecialTile> targetList)
    {
        Collider2D[] colliders = container.GetComponentsInChildren<Collider2D>(false);
        foreach (Collider2D col in colliders)
        {
            if (col.transform == container) continue;

            SpecialTile tile = col.GetComponent<SpecialTile>();
            if (tile == null) tile = col.gameObject.AddComponent<SpecialTile>();

            if (!targetList.Contains(tile))
                targetList.Add(tile);
        }
    }

    private void CollectFallbackByLayer()
    {
        LayerMask normalMask = BuildManager.main.normalLapakLayer;
        LayerMask pathMask = BuildManager.main.pathLapakLayer;
        Collider2D[] allColliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);

        foreach (Collider2D col in allColliders)
        {
            if (!col.gameObject.activeInHierarchy) continue;

            int objLayerBit = 1 << col.gameObject.layer;
            bool isNormal = (normalMask.value & objLayerBit) != 0;
            bool isPath = (pathMask.value & objLayerBit) != 0;

            if (isNormal && normalLapakContainer == null)
            {
                SpecialTile tile = col.GetComponent<SpecialTile>() ?? col.gameObject.AddComponent<SpecialTile>();
                if (!normalTiles.Contains(tile)) normalTiles.Add(tile);
            }
            else if (isPath && pathLapakContainer == null)
            {
                SpecialTile tile = col.GetComponent<SpecialTile>() ?? col.gameObject.AddComponent<SpecialTile>();
                if (!pathTiles.Contains(tile)) pathTiles.Add(tile);
            }
        }
    }

    private void ShuffleList(List<SpecialTile> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rand = Random.Range(0, i + 1);
            SpecialTile temp = list[i];
            list[i] = list[rand];
            list[rand] = temp;
        }
    }

    private void ShuffleBonusTypes(List<TileBonusType> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rand = Random.Range(0, i + 1);
            TileBonusType temp = list[i];
            list[i] = list[rand];
            list[rand] = temp;
        }
    }
}