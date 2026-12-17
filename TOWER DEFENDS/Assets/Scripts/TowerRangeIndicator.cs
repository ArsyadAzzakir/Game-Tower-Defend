using System.Reflection;
using UnityEngine;

public class TowerRangeIndicator : MonoBehaviour
{
    public static TowerRangeIndicator main;

    [Header("Tampilan Garis Pixel Putih")]
    public Color lineColor = new Color(1f, 1f, 1f, 0.9f);
    [Range(8, 32)] public int pixelsPerUnit = 16;
    [Range(1, 3)] public int lineThickness = 1;

    [Header("Koreksi Titik Tengah (Opsional)")]
    public Vector2 centerOffset = Vector2.zero; // Geser X/Y jika ingin pas di kaki atau badan tower

    [Header("Ukuran Range Per Tower (Jika Tidak Terbaca Otomatis)")]
    public bool gunakanUkuranManualIni = false;
    public float archerRange = 4.5f;
    public float monkRange = 3.0f;
    public float lancerRange = 2.2f;
    public float knightRange = 1.2f;

    private GameObject indicatorObj;
    private SpriteRenderer sr;
    private SpriteRenderer hologramSr; // Referensi gambar hologram tower di BuildManager
    private Texture2D currentTex;

    private void Awake()
    {
        main = this;
        hologramSr = GetComponent<SpriteRenderer>();
        CreateIndicatorObject();
        Hide();
    }

    private void CreateIndicatorObject()
    {
        indicatorObj = new GameObject("PixelRangeLine");
        indicatorObj.transform.SetParent(transform);
        indicatorObj.transform.localPosition = Vector3.zero;

        sr = indicatorObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 45;
        sr.color = lineColor;
    }

    public void ShowForTower(GameObject towerPrefab, UnitType unitType = UnitType.Archer)
    {
        if (towerPrefab == null)
        {
            Hide();
            return;
        }

        float finalRange = GetFallbackRange(unitType);

        if (!gunakanUkuranManualIni)
        {
            float detected = ExtractRangeFromPrefab(towerPrefab);
            if (detected > 0f) finalRange = detected;
        }

        GeneratePixelCircleOutline(finalRange);
        indicatorObj.SetActive(true);
        LockToTowerCenter();
    }

    private void GeneratePixelCircleOutline(float radiusInUnits)
    {
        int radiusPx = Mathf.Max(4, Mathf.RoundToInt(radiusInUnits * pixelsPerUnit));
        int padding = 2;
        int size = (radiusPx + padding) * 2;

        if (currentTex != null) Destroy(currentTex);

        currentTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        currentTex.filterMode = FilterMode.Point;
        currentTex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

        float center = (size - 1) * 0.5f;
        float halfThickness = lineThickness * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));

                if (Mathf.Abs(dist - radiusPx) <= halfThickness)
                {
                    pixels[y * size + x] = Color.white;
                }
            }
        }

        currentTex.SetPixels(pixels);
        currentTex.Apply();

        sr.sprite = Sprite.Create(currentTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sr.color = lineColor;
        indicatorObj.transform.localScale = Vector3.one;
    }

    public void UpdatePositionAndState(Vector3 targetPos, bool canBuild)
    {
        if (indicatorObj == null || !indicatorObj.activeSelf) return;

        LockToTowerCenter();
        sr.color = lineColor;
    }

    // Mengunci posisi lingkaran persis di titik tengah gambar sprite tower saat digeser-geser
    private void LockToTowerCenter()
    {
        if (hologramSr != null && hologramSr.sprite != null)
        {
            Vector3 visualCenter = hologramSr.bounds.center;
            indicatorObj.transform.position = new Vector3(
                visualCenter.x + centerOffset.x,
                visualCenter.y + centerOffset.y,
                0f
            );
        }
        else
        {
            indicatorObj.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, 0f);
        }
    }

    public void Hide()
    {
        if (indicatorObj != null)
            indicatorObj.SetActive(false);
    }

    private float GetFallbackRange(UnitType type)
    {
        switch (type)
        {
            case UnitType.Archer: return archerRange;
            case UnitType.Monk:   return monkRange;
            case UnitType.Lancer: return lancerRange;
            case UnitType.Knight: return knightRange;
            default: return 3f;
        }
    }

    private float ExtractRangeFromPrefab(GameObject prefab)
    {
        string[] keywords = { "range", "radius", "jarak", "jangkauan", "area", "dist", "detect" };

        MonoBehaviour[] scripts = prefab.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in scripts)
        {
            if (script == null) continue;
            FieldInfo[] fields = script.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (FieldInfo field in fields)
            {
                if (field.FieldType == typeof(float))
                {
                    string lowerName = field.Name.ToLower();
                    foreach (string key in keywords)
                    {
                        if (lowerName.Contains(key))
                        {
                            float val = (float)field.GetValue(script);
                            if (val > 0.1f) return val;
                        }
                    }
                }
            }
        }

        CircleCollider2D[] circles = prefab.GetComponentsInChildren<CircleCollider2D>(true);
        foreach (CircleCollider2D col in circles)
        {
            if (col.isTrigger && col.radius > 0.6f)
            {
                return col.radius * prefab.transform.localScale.x;
            }
        }

        return -1f;
    }
}