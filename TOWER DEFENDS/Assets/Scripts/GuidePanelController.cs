using System.Collections;
using System.Text;
using UnityEngine;
using TMPro;

public class GuidePanelController : MonoBehaviour
{
    [Header("Referensi Konten Kanan")]
    public CanvasGroup infoBoxGroup;
    public TextMeshProUGUI sectionTitleText;
    public TextMeshProUGUI sectionBodyText;

    [Header("Animasi Pita Kanan (Opsional)")]
    [Tooltip("Tarik RightSlashPanel ke sini agar ikut meluncur masuk dari kanan")]
    public RectTransform rightSlashPanel;
    public float slideOffsetX = 750f;
    public float slideDuration = 0.30f;

    [Header("Animasi Ganti Tab")]
    public float fadeDuration = 0.14f;

    private Vector2 rightBasePos;
    private bool hasCapturedBasePos = false;
    private Coroutine fadeRoutine;
    private Coroutine slideRoutine;

    private void Awake()
    {
        CaptureBasePos();
    }

    private void OnEnable()
    {
        CaptureBasePos();

        if (rightSlashPanel != null)
        {
            if (slideRoutine != null) StopCoroutine(slideRoutine);
            slideRoutine = StartCoroutine(SlideInRightPanel());
        }

        ShowControls();
    }

    private void CaptureBasePos()
    {
        if (hasCapturedBasePos || rightSlashPanel == null) return;
        rightBasePos = rightSlashPanel.anchoredPosition;
        hasCapturedBasePos = true;
    }

    public void ShowControls()
    {
        string body =
            "<color=#5CE1E6><b>DRAG KARTU</b></color>\n" +
            "Taruh unit di map (Knight khusus di jalur musuh).\n\n" +
            "<color=#5CE1E6><b>TAHAN KLIK KARTU</b></color>\n" +
            "Lihat stat dasar dan harga unit.\n\n" +
            "<color=#FFD166><b>KLIK KANAN KARTU</b></color>\n" +
            "Lock kartu agar tidak hilang saat Reroll atau ganti Wave.\n\n" +
            "<color=#FFD166><b>TOMBOL R / REROLL</b></color>\n" +
            "Ganti kartu baru (+5G tiap klik, reset ke 5G di Wave baru).\n\n" +
            "<color=#FF6B6B><b>KLIK KANAN UNIT</b></color>\n" +
            "Jual unit yang sudah dipasang untuk ambil balik Gold.";

        SwitchContent("CONTROLS", body);
    }

    public void ShowRuneTiles()
    {
        string body =
            "Muncul acak tiap Wave. Efek buff aktif selama <b>1 Wave</b>:\n\n" +
            "<color=#FF5C5C><b>PEDANG MERAH</b></color>   +35% Damage\n\n" +
            "<color=#5CE1E6><b>PETIR BIRU</b></color>   -25% Cooldown (serang lebih cepat)\n\n" +
            "<color=#7BFF7B><b>BIDIKAN HIJAU</b></color>   +1 Jangkauan serang (Range)\n\n" +
            "<color=#FFD166><b>PERISAI EMAS</b></color>   +50% Max HP (khusus jalur Knight)";

        SwitchContent("RUNE TILES", body);
    }

    public void ShowBuffGlossary()
    {
        string body =
            "Buff antar Wave berlaku permanen & bisa ditumpuk. Efek khusus:\n\n" +
            "<color=#7BFF7B><b>CRITICAL (Archer)</b></color>\n" +
            "Peluang serangan menghasilkan 2x Damage.\n\n" +
            "<color=#FFD166><b>THORNS (Knight)</b></color>\n" +
            "Memantulkan sebagian damage balik ke musuh.\n\n" +
            "<color=#FFD166><b>BBQ TIME (Knight)</b></color>\n" +
            "Domba yang mati menjatuhkan daging (+5% Heal Knight).\n\n" +
            "<color=#FF8C42><b>BLEEDING EDGE (Lancer)</b></color>\n" +
            "Tusukan membuat musuh kena damage pendarahan.\n\n" +
            "<color=#6BE5FF><b>WRATHFUL / FROST AURA (Monk)</b></color>\n" +
            "Perkuat ledakan area & bikin gerak musuh melambat.";

        SwitchContent("CARD BUFFS", body);
    }

    public void ShowActiveBuffs()
    {
        if (BuffManager.main == null)
        {
            SwitchContent("ACTIVE BUFFS", "Data buff belum tersedia.");
            return;
        }

        BuffManager bm = BuffManager.main;
        StringBuilder sb = new StringBuilder();

        AppendUnitBuffs(sb, "#7BFF7B", "ARCHER",
            FormatMult("DMG", bm.archerDamageMultiplier),
            FormatMult("SPD", bm.archerAttackSpeedMultiplier),
            FormatMult("RNG", bm.archerAttackRangeMultiplier),
            FormatPct("CRIT", bm.archerCriticalRateBonus));

        AppendUnitBuffs(sb, "#FFD166", "KNIGHT",
            FormatMult("DMG", bm.knightDamageMultiplier),
            FormatMult("SPD", bm.knightAttackSpeedMultiplier),
            FormatMult("RNG", bm.knightAttackRangeMultiplier),
            FormatMult("HP", bm.knightBaseHPMultiplier),
            FormatPct("THORNS", bm.knightDeflectMultiplier),
            FormatPct("BBQ HEAL", bm.knightKillHealPercent));

        AppendUnitBuffs(sb, "#FF8C42", "LANCER",
            FormatMult("DMG", bm.lancerDamageMultiplier),
            FormatMult("SPD", bm.lancerAttackSpeedMultiplier),
            FormatDur("BLEED", bm.lancerBleedDuration));

        AppendUnitBuffs(sb, "#6BE5FF", "MONK",
            FormatMult("DMG", bm.monkDamageMultiplier),
            FormatMult("SPD", bm.monkAttackSpeedMultiplier),
            FormatDur("SLOW", bm.monkSlowDuration));

        string result = sb.Length > 0
            ? "Total buff permanen yang aktif di run ini:\n\n" + sb.ToString()
            : "Belum ada buff aktif.\n\nSelesaikan wave untuk memilih kartu buff di Draft Panel.";

        SwitchContent("ACTIVE BUFFS", result);
    }

    private void AppendUnitBuffs(StringBuilder target, string hexColor, string unitName, params string[] entries)
    {
        StringBuilder line = new StringBuilder();
        foreach (string item in entries)
        {
            if (string.IsNullOrEmpty(item)) continue;
            if (line.Length > 0) line.Append("  |  ");
            line.Append(item);
        }

        if (line.Length > 0)
        {
            target.AppendLine($"<color={hexColor}><b>{unitName}</b></color>\n{line}\n");
        }
    }

    private string FormatMult(string label, float mult)
    {
        int bonus = Mathf.RoundToInt((mult - 1f) * 100f);
        return bonus == 0 ? null : $"{label} {(bonus > 0 ? "+" : "")}{bonus}%";
    }

    private string FormatPct(string label, float rawVal)
    {
        if (rawVal <= 0.0001f) return null;
        int pct = rawVal <= 1f ? Mathf.RoundToInt(rawVal * 100f) : Mathf.RoundToInt(rawVal);
        return $"{label} +{pct}%";
    }

    private string FormatDur(string label, float sec)
    {
        return sec <= 0.001f ? null : $"{label} {sec:0.0}s";
    }

    private void SwitchContent(string title, string body)
    {
        if (sectionTitleText != null) sectionTitleText.text = title;
        if (sectionBodyText != null) sectionBodyText.text = body;

        if (infoBoxGroup != null && gameObject.activeInHierarchy)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeInContent());
        }
    }

    private IEnumerator SlideInRightPanel()
    {
        Vector2 startPos = rightBasePos + new Vector2(slideOffsetX, 0f);
        rightSlashPanel.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float easeExpo = 1f - Mathf.Pow(2f, -10f * t);
            rightSlashPanel.anchoredPosition = Vector2.LerpUnclamped(startPos, rightBasePos, easeExpo);
            yield return null;
        }

        rightSlashPanel.anchoredPosition = rightBasePos;
        slideRoutine = null;
    }

    private IEnumerator FadeInContent()
    {
        infoBoxGroup.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            infoBoxGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }
        infoBoxGroup.alpha = 1f;
        fadeRoutine = null;
    }
}