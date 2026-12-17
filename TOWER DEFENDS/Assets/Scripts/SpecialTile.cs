using System.Collections.Generic;
using UnityEngine;

public enum TileBonusType
{
    Normal,
    PowerDamage,    // Merah: +35% Damage (Ikon Pedang)
    SwiftCooldown,  // Biru: -25% Cooldown (Ikon Petir)
    VantageRange,   // Hijau: +1 Range (Ikon Bidikan)
    FortressHP      // Emas: +50% Max HP (Ikon Perisai - Khusus Knight)
}

public class SpecialTile : MonoBehaviour
{
    [Header("Status Bonus Petak")]
    public TileBonusType bonusType = TileBonusType.Normal;

    [Header("Besaran Buff")]
    public float damageBonusPercent = 0.35f;   // +35% DMG
    public float cooldownReduction = 0.25f;    // -25% CD
    public float extraRangeAmount = 1f;        // +1 Range
    public float hpBonusPercent = 0.50f;       // +50% Max HP

    [Header("Animasi Halus")]
    public float pulseSpeed = 2.6f;

    private static readonly Dictionary<TileBonusType, Sprite> cachedSprites = new Dictionary<TileBonusType, Sprite>();

    private GameObject overlayObj;
    private SpriteRenderer overlayRenderer;
    private Vector3 baseOverlayScale = Vector3.one;
    private float pulseOffset;

    public float DamageMultiplier => bonusType == TileBonusType.PowerDamage ? (1f + damageBonusPercent) : 1f;
    public float CooldownMultiplier => bonusType == TileBonusType.SwiftCooldown ? (1f - cooldownReduction) : 1f;
    public float ExtraRange => bonusType == TileBonusType.VantageRange ? extraRangeAmount : 0f;
    public float MaxHpMultiplier => bonusType == TileBonusType.FortressHP ? (1f + hpBonusPercent) : 1f;

    private void Awake()
    {
        pulseOffset = Random.Range(0f, 6.28f);
    }

    public void SetBonus(TileBonusType newType, int defaultSortingOrder = 3)
    {
        bonusType = newType;

        if (bonusType == TileBonusType.Normal)
        {
            if (overlayObj != null) overlayObj.SetActive(false);
            return;
        }

        EnsureOverlay(defaultSortingOrder);
        overlayRenderer.sprite = GetOrCreatePixelSprite(bonusType);
        overlayRenderer.color = Color.white;
        overlayObj.SetActive(true);
    }

    public void ClearBonus()
    {
        SetBonus(TileBonusType.Normal);
    }

    private void EnsureOverlay(int defaultSortingOrder)
    {
        if (overlayObj != null) return;

        overlayObj = new GameObject("TileRuneOverlay");
        overlayObj.transform.SetParent(transform, false);
        overlayObj.transform.localPosition = Vector3.zero;

        Collider2D col = GetComponent<Collider2D>();
        Vector3 parentScale = transform.lossyScale;
        float sizeX = col != null ? col.bounds.size.x * 0.92f : 0.92f;
        float sizeY = col != null ? col.bounds.size.y * 0.92f : 0.92f;

        float sx = parentScale.x != 0f ? sizeX / Mathf.Abs(parentScale.x) : 0.92f;
        float sy = parentScale.y != 0f ? sizeY / Mathf.Abs(parentScale.y) : 0.92f;
        baseOverlayScale = new Vector3(sx, sy, 1f);
        overlayObj.transform.localScale = baseOverlayScale;

        overlayRenderer = overlayObj.AddComponent<SpriteRenderer>();

        // Taruh persis 1 tingkat di atas sprite lapak aslinya (tanpa merusak warna lapak)
        SpriteRenderer baseRenderer = GetComponent<SpriteRenderer>();
        if (baseRenderer != null)
        {
            overlayRenderer.sortingLayerID = baseRenderer.sortingLayerID;
            overlayRenderer.sortingOrder = baseRenderer.sortingOrder + 1;
        }
        else
        {
            overlayRenderer.sortingOrder = defaultSortingOrder;
        }
    }

    private void Update()
    {
        if (bonusType == TileBonusType.Normal || overlayObj == null || !overlayObj.activeSelf) return;

        // Efek napas halus pada bingkai & ikon (tetap tajam, tidak kusam)
        float wave = (Mathf.Sin(Time.time * pulseSpeed + pulseOffset) + 1f) * 0.5f;
        float scaleFactor = Mathf.Lerp(0.95f, 1.03f, wave);
        overlayObj.transform.localScale = baseOverlayScale * scaleFactor;

        if (overlayRenderer != null)
        {
            Color c = Color.white;
            c.a = Mathf.Lerp(0.78f, 1f, wave);
            overlayRenderer.color = c;
        }
    }

    // === GENERATOR SPRITE PIXEL ART 24x24 (0% ASET BARU) ===
    private static Sprite GetOrCreatePixelSprite(TileBonusType type)
    {
        if (cachedSprites.TryGetValue(type, out Sprite existing) && existing != null)
            return existing;

        const int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color mainColor;
        Color highlightColor;
        string[] iconPattern;

        switch (type)
        {
            case TileBonusType.PowerDamage:
                mainColor = new Color(0.98f, 0.28f, 0.30f, 1f);      // Merah cerah
                highlightColor = new Color(1f, 0.88f, 0.88f, 1f);
                iconPattern = new string[]
                {
                    ".....#.....",
                    "....#W#....",
                    "....#W#....",
                    "....#W#....",
                    "....#W#....",
                    "....###....",
                    "..#######..",
                    "....###....",
                    ".....#.....",
                    "....###....",
                    "..........."
                };
                break;

            case TileBonusType.SwiftCooldown:
                mainColor = new Color(0.18f, 0.80f, 1f, 1f);         // Biru cyan cerah
                highlightColor = new Color(0.88f, 0.98f, 1f, 1f);
                iconPattern = new string[]
                {
                    "......###..",
                    ".....#W#...",
                    "....#W#....",
                    "...#W#.....",
                    "..#######..",
                    ".....#W#...",
                    "....#W#....",
                    "...#W#.....",
                    "..###......",
                    "...........",
                    "..........."
                };
                break;

            case TileBonusType.VantageRange:
                mainColor = new Color(0.28f, 0.92f, 0.48f, 1f);      // Hijau terang
                highlightColor = new Color(0.90f, 1f, 0.92f, 1f);
                iconPattern = new string[]
                {
                    ".....#.....",
                    "...#####...",
                    "..#.....#..",
                    ".#.......#.",
                    ".#...W...#.",
                    "###.WWW.###",
                    ".#...W...#.",
                    ".#.......#.",
                    "..#.....#..",
                    "...#####...",
                    ".....#....."
                };
                break;

            default: // FortressHP (Perisai Emas)
                mainColor = new Color(1f, 0.78f, 0.16f, 1f);         // Emas cerah
                highlightColor = new Color(1f, 0.96f, 0.78f, 1f);
                iconPattern = new string[]
                {
                    "..#######..",
                    ".#########.",
                    ".#W##W##W#.",
                    ".###WWW###.",
                    ".####W####.",
                    ".####W####.",
                    "..#######..",
                    "...#####...",
                    "....###....",
                    ".....#.....",
                    "..........."
                };
                break;
        }

        Color outlineColor = new Color(0.10f, 0.08f, 0.07f, 0.92f);  // Outline gelap khas pixel art
        Color subtleWash = new Color(mainColor.r, mainColor.g, mainColor.b, 0.10f); // Tint super tipis

        Color[,] grid = new Color[size, size];
        bool[,] solidMask = new bool[size, size];

        // 1. Gambar 4 bingkai sudut (corner brackets)
        for (int i = 0; i < 5; i++)
        {
            MarkSolid(grid, solidMask, 2 + i, 2, mainColor);
            MarkSolid(grid, solidMask, 2, 2 + i, mainColor);

            MarkSolid(grid, solidMask, size - 3 - i, 2, mainColor);
            MarkSolid(grid, solidMask, size - 3, 2 + i, mainColor);

            MarkSolid(grid, solidMask, 2 + i, size - 3, mainColor);
            MarkSolid(grid, solidMask, 2, size - 3 - i, mainColor);

            MarkSolid(grid, solidMask, size - 3 - i, size - 3, mainColor);
            MarkSolid(grid, solidMask, size - 3, size - 3 - i, mainColor);
        }

        // Titik highlight kecil di ujung sudut
        grid[2, 2] = highlightColor;
        grid[size - 3, 2] = highlightColor;
        grid[2, size - 3] = highlightColor;
        grid[size - 3, size - 3] = highlightColor;

        // 2. Gambar ikon 11x11 tepat di tengah
        int iconH = iconPattern.Length;
        int iconW = iconPattern[0].Length;
        int startX = (size - iconW) / 2;
        int startY = (size - iconH) / 2;

        for (int r = 0; r < iconH; r++)
        {
            for (int c = 0; c < iconW; c++)
            {
                char ch = iconPattern[r][c];
                if (ch == '.') continue;

                int px = startX + c;
                int py = startY + (iconH - 1 - r);
                Color col = ch == 'W' ? highlightColor : mainColor;
                MarkSolid(grid, solidMask, px, py, col);
            }
        }

        // 3. Tambahkan outline hitam 1px di sekeliling ikon & sudut + tint tipis di dalam petak
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (solidMask[x, y]) continue;

                bool touchesSolid =
                    (x > 0 && solidMask[x - 1, y]) ||
                    (x < size - 1 && solidMask[x + 1, y]) ||
                    (y > 0 && solidMask[x, y - 1]) ||
                    (y < size - 1 && solidMask[x, y + 1]);

                if (touchesSolid)
                {
                    grid[x, y] = outlineColor;
                }
                else if (x >= 3 && x <= size - 4 && y >= 3 && y <= size - 4)
                {
                    grid[x, y] = subtleWash;
                }
                else
                {
                    grid[x, y] = Color.clear;
                }
            }
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, grid[x, y]);
            }
        }
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedSprites[type] = sprite;
        return sprite;
    }

    private static void MarkSolid(Color[,] grid, bool[,] mask, int x, int y, Color col)
    {
        grid[x, y] = col;
        mask[x, y] = true;
    }
}