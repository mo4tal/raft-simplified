using System;
using System.Globalization;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Sık kullanılan tamsayı, hasar/iyileşme farkı ve kombo dizgilerini önbelleğe alarak kare içi sıfır tahsisatla
/// can metni üreten yardımcı.
/// </summary>
public static class HpTextFormatter
{
    private const int CachedIntMax = 512;
    private const int CachedTenthsMax = 2000;
    private const int CachedComboMax = 16;
    private const int CachedDistanceTenthsMax = 600;
    private const int CachedHitsMax = 99;

    private static readonly string[] NonNegativeStrings = BuildNonNegativeTable();
    private static readonly string[] TenthsStrings = BuildTenthsTable();
    private static readonly string[] DecimalTenthsSuffixStrings = BuildDecimalTenthsSuffixTable();
    private static readonly string[] NegativeDeltaStrings = BuildSignedDeltaTable(positive: false);
    private static readonly string[] PositiveDeltaStrings = BuildSignedDeltaTable(positive: true);
    private static readonly string[] PercentStrings = BuildPercentTable();
    private static readonly string[] PercentEnglishStrings = BuildPercentEnglishTable();
    private static readonly string[] PercentTenthsTurkishStrings = BuildPercentTenthsTable(english: false);
    private static readonly string[] PercentTenthsEnglishStrings = BuildPercentTenthsTable(english: true);
    private static readonly string[] ComboSuffixStrings = BuildComboSuffixTable();
    private static readonly string[] DistanceMeterStrings = BuildDistanceMeterTable();
    private static readonly string[] HitsSuffixTurkishStrings = BuildHitsSuffixTable(english: false);
    private static readonly string[] HitsSuffixEnglishStrings = BuildHitsSuffixTable(english: true);

    public static int QuantizeDisplayHp(float rawHp)
    {
        if (float.IsNaN(rawHp) || rawHp <= 0f)
        {
            return 0;
        }

        if (float.IsPositiveInfinity(rawHp) || rawHp >= int.MaxValue)
        {
            return int.MaxValue;
        }

        // 0.2 HP kalmış bir yaratığın hayattayken "0 / 100" görünmemesi için ceil uygula
        int rounded = (int)MathF.Ceiling(rawHp - 0.001f);
        return Math.Max(1, rounded);
    }

    public static int QuantizeMaxHp(float rawMaxHp)
    {
        if (float.IsNaN(rawMaxHp) || rawMaxHp <= 0f)
        {
            return 1;
        }

        if (float.IsPositiveInfinity(rawMaxHp) || rawMaxHp >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return Math.Max(1, (int)MathF.Round(rawMaxHp));
    }

    public static int QuantizeDisplayHpTenths(float rawHp)
    {
        if (float.IsNaN(rawHp) || rawHp <= 0f)
        {
            return 0;
        }

        const float MaxSafeTenthsInput = int.MaxValue / 10f - 10f;
        if (float.IsPositiveInfinity(rawHp) || rawHp >= MaxSafeTenthsInput)
        {
            return int.MaxValue;
        }

        int tenths = (int)MathF.Round(rawHp * 10f);
        return tenths <= 0 ? 1 : tenths;
    }

    public static int QuantizeMaxHpTenths(float rawMaxHp)
    {
        if (float.IsNaN(rawMaxHp) || rawMaxHp <= 0f)
        {
            return 10;
        }

        const float MaxSafeTenthsInput = int.MaxValue / 10f - 10f;
        if (float.IsPositiveInfinity(rawMaxHp) || rawMaxHp >= MaxSafeTenthsInput)
        {
            return int.MaxValue;
        }

        return Math.Max(10, (int)MathF.Round(rawMaxHp * 10f));
    }

    public static int QuantizeDistanceTenths(float distanceMeters)
    {
        if (float.IsNaN(distanceMeters) || float.IsNegativeInfinity(distanceMeters) || distanceMeters <= 0f)
        {
            return 0;
        }

        if (float.IsPositiveInfinity(distanceMeters) || distanceMeters >= 999f)
        {
            return 9990;
        }

        return Math.Max(0, (int)MathF.Round(distanceMeters * 10f));
    }

    public static int ComputeEstimatedHitsRemaining(int currentHpTenths, int lastHitDamageTenths, bool isInCombat)
    {
        if (!isInCombat || currentHpTenths <= 0 || lastHitDamageTenths <= 0)
        {
            return 0;
        }

        long hits = ((long)currentHpTenths + lastHitDamageTenths - 1L) / lastHitDamageTenths;
        if (hits <= 0L)
        {
            return 0;
        }

        return hits > CachedHitsMax ? CachedHitsMax : (int)hits;
    }

    public static string FormatHp(int currentHp, int maxHp, HpTextFormat format, MobLanguageMode language)
    {
        int safeMax = Math.Max(1, maxHp);
        int safeCur = Math.Clamp(currentHp, 0, safeMax);

        switch (format)
        {
            case HpTextFormat.Hidden:
                return string.Empty;

            case HpTextFormat.CurrentOnly:
                return FormatInt(safeCur);

            case HpTextFormat.Percentage:
            {
                int pct = ComputeDisplayPercent(safeCur, safeMax);
                return language == MobLanguageMode.English
                    ? PercentEnglishStrings[pct]
                    : PercentStrings[pct];
            }

            case HpTextFormat.CurrentMaxAndPercent:
            {
                int pct = ComputeDisplayPercent(safeCur, safeMax);
                return language == MobLanguageMode.English
                    ? string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax), " (", PercentEnglishStrings[pct], ")")
                    : string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax), " (", PercentStrings[pct], ")");
            }

            case HpTextFormat.DetailedPrecision:
                return FormatHpTenths(safeCur * 10, safeMax * 10, HpTextFormat.DetailedPrecision, language, MobDetailLod.ClosePrecision);

            case HpTextFormat.CurrentAndMax:
            default:
                return string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax));
        }
    }

    public static string FormatHpTenths(
        int currentHpTenths,
        int maxHpTenths,
        HpTextFormat format,
        MobLanguageMode language,
        MobDetailLod detailLod = MobDetailLod.ClosePrecision)
    {
        if (format == HpTextFormat.Hidden || detailLod == MobDetailLod.FarSilhouette)
        {
            return string.Empty;
        }

        int safeMaxTenths = Math.Max(10, maxHpTenths);
        int safeCurTenths = Math.Clamp(currentHpTenths, 0, safeMaxTenths);

        if (detailLod == MobDetailLod.MidTactical)
        {
            int curInt = TenthsToDisplayInt(safeCurTenths);
            int maxInt = Math.Max(curInt, (safeMaxTenths + 5) / 10);
            HpTextFormat midFormat = (format == HpTextFormat.DetailedPrecision || format == HpTextFormat.CurrentMaxAndPercent)
                ? HpTextFormat.CurrentAndMax
                : format;
            return FormatHp(curInt, maxInt, midFormat, language);
        }

        if (format == HpTextFormat.DetailedPrecision)
        {
            int pctTenths = ComputeDisplayPercentTenths(safeCurTenths, safeMaxTenths);
            string curStr = FormatTenths(safeCurTenths);
            string maxStr = FormatTenths(safeMaxTenths);
            string pctStr = language == MobLanguageMode.English
                ? PercentTenthsEnglishStrings[pctTenths]
                : PercentTenthsTurkishStrings[pctTenths];
            return string.Concat(curStr, " / ", maxStr, " (", pctStr, ")");
        }

        int displayCur = TenthsToDisplayInt(safeCurTenths);
        int displayMax = Math.Max(displayCur, (safeMaxTenths + 5) / 10);
        return FormatHp(displayCur, displayMax, format, language);
    }

    public static string FormatDamageDelta(int damageDelta)
    {
        return FormatDamageDelta(damageDelta, comboHits: 1);
    }

    public static string FormatDamageDelta(int damageDelta, int comboHits)
    {
        if (damageDelta <= 0)
        {
            return string.Empty;
        }

        string baseDelta = damageDelta <= CachedIntMax
            ? NegativeDeltaStrings[damageDelta]
            : ("-" + damageDelta.ToString(CultureInfo.InvariantCulture));

        if (comboHits >= 2)
        {
            int clampedCombo = Math.Clamp(comboHits, 2, CachedComboMax);
            return string.Concat(baseDelta, ComboSuffixStrings[clampedCombo]);
        }

        return baseDelta;
    }

    public static string FormatDamageDeltaTenths(int damageTenths, int comboHits = 1)
    {
        if (damageTenths <= 0)
        {
            return string.Empty;
        }

        if (damageTenths % 10 == 0)
        {
            return FormatDamageDelta(damageTenths / 10, comboHits);
        }

        string magStr = FormatTenths(damageTenths);
        if (comboHits >= 2)
        {
            int clampedCombo = Math.Clamp(comboHits, 2, CachedComboMax);
            return string.Concat("-", magStr, ComboSuffixStrings[clampedCombo]);
        }

        return string.Concat("-", magStr);
    }

    public static string FormatHealDelta(int healDelta)
    {
        if (healDelta <= 0)
        {
            return string.Empty;
        }

        if (healDelta <= CachedIntMax)
        {
            return PositiveDeltaStrings[healDelta];
        }

        return "+" + healDelta.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatHealDeltaTenths(int healTenths)
    {
        if (healTenths <= 0)
        {
            return string.Empty;
        }

        if (healTenths % 10 == 0)
        {
            return FormatHealDelta(healTenths / 10);
        }

        return string.Concat("+", FormatTenths(healTenths));
    }

    public static string FormatTacticalTelemetry(int distanceTenths, int estimatedHitsRemaining, MobLanguageMode language)
    {
        int safeDistTenths = Math.Max(0, distanceTenths);
        string distStr = safeDistTenths <= CachedDistanceTenthsMax
            ? DistanceMeterStrings[safeDistTenths]
            : string.Concat(FormatInt(safeDistTenths / 10), DecimalTenthsSuffixStrings[safeDistTenths % 10], " m");

        if (estimatedHitsRemaining <= 0)
        {
            return distStr;
        }

        int clampedHits = Math.Clamp(estimatedHitsRemaining, 1, CachedHitsMax);
        string suffix = language == MobLanguageMode.English
            ? HitsSuffixEnglishStrings[clampedHits]
            : HitsSuffixTurkishStrings[clampedHits];
        return string.Concat(distStr, suffix);
    }

    public static string FormatInt(int value)
    {
        if (value >= 0 && value <= CachedIntMax)
        {
            return NonNegativeStrings[value];
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatTenths(int tenths)
    {
        if (tenths <= 0)
        {
            return NonNegativeStrings[0];
        }

        int frac = tenths % 10;
        if (frac == 0)
        {
            return FormatInt(tenths / 10);
        }

        if (tenths <= CachedTenthsMax)
        {
            return TenthsStrings[tenths];
        }

        return string.Concat(FormatInt(tenths / 10), DecimalTenthsSuffixStrings[frac]);
    }

    private static int TenthsToDisplayInt(int safeCurTenths)
    {
        if (safeCurTenths <= 0)
        {
            return 0;
        }

        int ceilInt = (safeCurTenths + 9) / 10;
        return Math.Max(1, ceilInt);
    }

    private static int ComputeDisplayPercent(int safeCur, int safeMax)
    {
        int pct = (int)MathF.Round((safeCur * 100f) / safeMax);
        if (safeCur > 0 && pct == 0)
        {
            pct = 1;
        }

        return Math.Clamp(pct, 0, 100);
    }

    private static int ComputeDisplayPercentTenths(int safeCurTenths, int safeMaxTenths)
    {
        int pctTenths = (int)MathF.Round((safeCurTenths * 1000f) / safeMaxTenths);
        if (safeCurTenths > 0 && pctTenths == 0)
        {
            pctTenths = 1;
        }

        return Math.Clamp(pctTenths, 0, 1000);
    }

    private static string[] BuildNonNegativeTable()
    {
        var table = new string[CachedIntMax + 1];
        for (int i = 0; i <= CachedIntMax; i++)
        {
            table[i] = i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildTenthsTable()
    {
        var table = new string[CachedTenthsMax + 1];
        for (int i = 0; i <= CachedTenthsMax; i++)
        {
            int whole = i / 10;
            int frac = i % 10;
            table[i] = frac == 0
                ? whole.ToString(CultureInfo.InvariantCulture)
                : string.Concat(whole.ToString(CultureInfo.InvariantCulture), ".", frac.ToString(CultureInfo.InvariantCulture));
        }

        return table;
    }

    private static string[] BuildDecimalTenthsSuffixTable()
    {
        var table = new string[10];
        for (int i = 0; i < 10; i++)
        {
            table[i] = "." + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildSignedDeltaTable(bool positive)
    {
        var table = new string[CachedIntMax + 1];
        table[0] = string.Empty;
        string prefix = positive ? "+" : "-";
        for (int i = 1; i <= CachedIntMax; i++)
        {
            table[i] = prefix + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildPercentTable()
    {
        var table = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            table[i] = "%" + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildPercentEnglishTable()
    {
        var table = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            table[i] = i.ToString(CultureInfo.InvariantCulture) + "%";
        }

        return table;
    }

    private static string[] BuildPercentTenthsTable(bool english)
    {
        var table = new string[1001];
        for (int i = 0; i <= 1000; i++)
        {
            int whole = i / 10;
            int frac = i % 10;
            string num = frac == 0
                ? whole.ToString(CultureInfo.InvariantCulture)
                : string.Concat(whole.ToString(CultureInfo.InvariantCulture), ".", frac.ToString(CultureInfo.InvariantCulture));
            table[i] = english ? (num + "%") : ("%" + num);
        }

        return table;
    }

    private static string[] BuildComboSuffixTable()
    {
        var table = new string[CachedComboMax + 1];
        table[0] = string.Empty;
        table[1] = string.Empty;
        for (int i = 2; i <= CachedComboMax; i++)
        {
            table[i] = " ×" + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildDistanceMeterTable()
    {
        var table = new string[CachedDistanceTenthsMax + 1];
        for (int i = 0; i <= CachedDistanceTenthsMax; i++)
        {
            int whole = i / 10;
            int frac = i % 10;
            table[i] = string.Concat(
                whole.ToString(CultureInfo.InvariantCulture),
                ".",
                frac.ToString(CultureInfo.InvariantCulture),
                " m");
        }

        return table;
    }

    private static string[] BuildHitsSuffixTable(bool english)
    {
        var table = new string[CachedHitsMax + 1];
        table[0] = string.Empty;
        for (int i = 1; i <= CachedHitsMax; i++)
        {
            string countStr = i.ToString(CultureInfo.InvariantCulture);
            table[i] = english
                ? (i == 1 ? " • ~1 hit" : string.Concat(" • ~", countStr, " hits"))
                : string.Concat(" • ~", countStr, " vuruş");
        }

        return table;
    }
}

/// <summary>
/// Havuzdaki tek bir UI yuvasının (slot) mantıksal bağlama, önbellekli metin ve gecikmeli hasar izi durumu.
/// </summary>
public sealed class WidgetSlotState
{
    public const int UnboundEntityId = 0;

    public DamageChipState ChipState;

    public int BoundEntityId { get; private set; } = UnboundEntityId;

    public bool IsActiveThisFrame { get; internal set; }

    public int CachedCurrentHp { get; private set; } = int.MinValue;

    public int CachedMaxHp { get; private set; } = int.MinValue;

    public int CachedCurrentHpTenths { get; private set; } = int.MinValue;

    public int CachedMaxHpTenths { get; private set; } = int.MinValue;

    public HpTextFormat CachedFormat { get; private set; } = (HpTextFormat)255;

    public MobLanguageMode CachedLanguage { get; private set; } = (MobLanguageMode)255;

    public MobDetailLod CachedDetailLod { get; private set; } = (MobDetailLod)255;

    public string CachedHpText { get; private set; } = string.Empty;

    public string CachedNameText { get; private set; } = string.Empty;

    public string CachedTraitText { get; private set; } = string.Empty;

    public int CachedDeltaValue { get; private set; }

    public int CachedDeltaTenths { get; private set; }

    public int CachedDeltaCombo { get; private set; }

    public bool CachedDeltaIsHeal { get; private set; }

    public string CachedDeltaText { get; private set; } = string.Empty;

    public int CachedTelemetryDistanceTenths { get; private set; } = int.MinValue;

    public int CachedTelemetryHitsRemaining { get; private set; } = int.MinValue;

    public MobLanguageMode CachedTelemetryLanguage { get; private set; } = (MobLanguageMode)255;

    public MobDetailLod CachedTelemetryLod { get; private set; } = (MobDetailLod)255;

    public string CachedTelemetryText { get; private set; } = string.Empty;

    public bool IsBound => BoundEntityId != UnboundEntityId;

    internal void BindNewEntity(int entityId, float currentHp, float maxHp)
    {
        BoundEntityId = entityId;
        IsActiveThisFrame = true;
        ChipState = default;
        ChipState.BindInitial(currentHp, maxHp);
        InvalidateTextCaches();
    }

    public void SyncFromPersistentChip(in DamageChipState persistentChip)
    {
        ChipState = persistentChip;
    }

    public void Unbind()
    {
        BoundEntityId = UnboundEntityId;
        IsActiveThisFrame = false;
        ChipState = default;
        InvalidateTextCaches();
    }

    public void InvalidateTextCaches()
    {
        CachedCurrentHp = int.MinValue;
        CachedMaxHp = int.MinValue;
        CachedCurrentHpTenths = int.MinValue;
        CachedMaxHpTenths = int.MinValue;
        CachedFormat = (HpTextFormat)255;
        CachedLanguage = (MobLanguageMode)255;
        CachedDetailLod = (MobDetailLod)255;
        CachedHpText = string.Empty;
        CachedNameText = string.Empty;
        CachedTraitText = string.Empty;
        CachedDeltaValue = 0;
        CachedDeltaTenths = 0;
        CachedDeltaCombo = 0;
        CachedDeltaIsHeal = false;
        CachedDeltaText = string.Empty;
        CachedTelemetryDistanceTenths = int.MinValue;
        CachedTelemetryHitsRemaining = int.MinValue;
        CachedTelemetryLanguage = (MobLanguageMode)255;
        CachedTelemetryLod = (MobDetailLod)255;
        CachedTelemetryText = string.Empty;
    }

    /// <summary>
    /// Yalnızca <c>(currentHp, maxHp, format, language)</c> demeti gerçekten değiştiğinde
    /// HP dizgisini yeniden üretir ve <c>true</c> döndürür; aynı kaldığı karelerde 0 B tahsisatla <c>false</c> döner.
    /// </summary>
    public bool TryRefreshHpText(
        float rawCurrentHp,
        float rawMaxHp,
        HpTextFormat format,
        MobLanguageMode language,
        out string hpText)
    {
        return TryRefreshHpText(rawCurrentHp, rawMaxHp, format, language, MobDetailLod.ClosePrecision, out hpText);
    }

    /// <summary>
    /// <c>(curTenths, maxTenths, format, language, lodTier)</c> demetine göre yüksek hassasiyetli (0.1 HP / %0.1)
    /// ve LOD duyarlı HP metnini sıfır tahsisatla önbellekler.
    /// </summary>
    public bool TryRefreshHpText(
        float rawCurrentHp,
        float rawMaxHp,
        HpTextFormat format,
        MobLanguageMode language,
        MobDetailLod detailLod,
        out string hpText)
    {
        int curTenths;
        int maxTenths;
        int curInt;
        int maxInt;

        if (format == HpTextFormat.Hidden || detailLod == MobDetailLod.FarSilhouette)
        {
            curTenths = 0;
            maxTenths = 0;
            curInt = 0;
            maxInt = 0;
        }
        else if (format == HpTextFormat.DetailedPrecision && detailLod == MobDetailLod.ClosePrecision)
        {
            curTenths = HpTextFormatter.QuantizeDisplayHpTenths(rawCurrentHp);
            maxTenths = Math.Max(curTenths, HpTextFormatter.QuantizeMaxHpTenths(rawMaxHp));
            curInt = HpTextFormatter.QuantizeDisplayHp(rawCurrentHp);
            maxInt = Math.Max(curInt, HpTextFormatter.QuantizeMaxHp(rawMaxHp));
        }
        else
        {
            curInt = HpTextFormatter.QuantizeDisplayHp(rawCurrentHp);
            maxInt = Math.Max(curInt, HpTextFormatter.QuantizeMaxHp(rawMaxHp));
            curTenths = curInt * 10;
            maxTenths = maxInt * 10;
        }

        if (curTenths == CachedCurrentHpTenths &&
            maxTenths == CachedMaxHpTenths &&
            format == CachedFormat &&
            language == CachedLanguage &&
            detailLod == CachedDetailLod)
        {
            hpText = CachedHpText;
            return false;
        }

        CachedCurrentHp = curInt;
        CachedMaxHp = maxInt;
        CachedCurrentHpTenths = curTenths;
        CachedMaxHpTenths = maxTenths;
        CachedFormat = format;
        CachedLanguage = language;
        CachedDetailLod = detailLod;
        CachedHpText = HpTextFormatter.FormatHpTenths(curTenths, maxTenths, format, language, detailLod);
        hpText = CachedHpText;
        return true;
    }

    public bool TryRefreshNameText(string resolvedName, out string nameText)
    {
        string safe = resolvedName ?? string.Empty;
        if (string.Equals(CachedNameText, safe, StringComparison.Ordinal))
        {
            nameText = CachedNameText;
            return false;
        }

        CachedNameText = safe;
        nameText = CachedNameText;
        return true;
    }

    public bool TryRefreshTraitText(string resolvedTrait, out string traitText)
    {
        string safe = resolvedTrait ?? string.Empty;
        if (string.Equals(CachedTraitText, safe, StringComparison.Ordinal))
        {
            traitText = CachedTraitText;
            return false;
        }

        CachedTraitText = safe;
        traitText = CachedTraitText;
        return true;
    }

    public bool TryRefreshDeltaText(int deltaValue, out string deltaText)
    {
        return TryRefreshSignedDeltaText(deltaValue, comboHits: 1, isHeal: false, out deltaText);
    }

    public bool TryRefreshSignedDeltaText(int magnitude, int comboHits, bool isHeal, out string deltaText)
    {
        int safeMag = Math.Max(0, magnitude);
        return TryRefreshSignedDeltaTenthsText(safeMag * 10, comboHits, isHeal, out deltaText);
    }

    public bool TryRefreshSignedDeltaTenthsText(int magnitudeTenths, int comboHits, bool isHeal, out string deltaText)
    {
        int safeTenths = Math.Max(0, magnitudeTenths);
        int safeCombo = isHeal ? 1 : Math.Max(1, comboHits);
        if (safeTenths == CachedDeltaTenths && safeCombo == CachedDeltaCombo && isHeal == CachedDeltaIsHeal)
        {
            deltaText = CachedDeltaText;
            return false;
        }

        CachedDeltaTenths = safeTenths;
        CachedDeltaValue = (safeTenths + 5) / 10;
        CachedDeltaCombo = safeCombo;
        CachedDeltaIsHeal = isHeal;
        CachedDeltaText = isHeal
            ? HpTextFormatter.FormatHealDeltaTenths(safeTenths)
            : HpTextFormatter.FormatDamageDeltaTenths(safeTenths, safeCombo);
        deltaText = CachedDeltaText;
        return true;
    }

    /// <summary>
    /// Yakın hassasiyet kademesinde (<see cref="MobDetailLod.ClosePrecision"/>) bar altı mesafe + tahmini kalan vuruş
    /// telemetrisini sıfır tahsisatla önbellekler.
    /// </summary>
    public bool TryRefreshTelemetryText(
        float distanceMeters,
        int currentHpTenths,
        int lastHitDamageTenths,
        bool isInCombat,
        MobLanguageMode language,
        MobDetailLod detailLod,
        out string telemetryText)
    {
        int distTenths;
        int hitsRemaining;
        if (detailLod != MobDetailLod.ClosePrecision)
        {
            distTenths = -1;
            hitsRemaining = 0;
        }
        else
        {
            distTenths = HpTextFormatter.QuantizeDistanceTenths(distanceMeters);
            hitsRemaining = HpTextFormatter.ComputeEstimatedHitsRemaining(currentHpTenths, lastHitDamageTenths, isInCombat);
        }

        if (distTenths == CachedTelemetryDistanceTenths &&
            hitsRemaining == CachedTelemetryHitsRemaining &&
            language == CachedTelemetryLanguage &&
            detailLod == CachedTelemetryLod)
        {
            telemetryText = CachedTelemetryText;
            return false;
        }

        CachedTelemetryDistanceTenths = distTenths;
        CachedTelemetryHitsRemaining = hitsRemaining;
        CachedTelemetryLanguage = language;
        CachedTelemetryLod = detailLod;
        CachedTelemetryText = detailLod == MobDetailLod.ClosePrecision
            ? HpTextFormatter.FormatTacticalTelemetry(distTenths, hitsRemaining, language)
            : string.Empty;
        telemetryText = CachedTelemetryText;
        return true;
    }
}

/// <summary>
/// Sabit boyutlu UI widget havuzu bağlayıcısı. Kareler arası EntityId -> Slot yakınlığını (affinity) korur;
/// yuva tahliyesi (eviction) sırasında bayat HP dizgisi ve eski hasar izi sızıntısını %100 engeller.
/// </summary>
public sealed class WidgetSlotPool
{
    private readonly WidgetSlotState[] _slots;

    public WidgetSlotPool(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Havuz kapasitesi pozitif olmalıdır.");
        }

        _slots = new WidgetSlotState[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _slots[i] = new WidgetSlotState();
        }
    }

    public int Capacity => _slots.Length;

    public WidgetSlotState this[int index] => _slots[index];

    public void BeginFrame()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].IsActiveThisFrame = false;
        }
    }

    /// <summary>
    /// Verilen <paramref name="entityId"/> için mevcut bağlı yuvayı korur veya boş/bu karede kullanılmayan bir yuvaya bağlar.
    /// </summary>
    public int AcquireSlot(int entityId, float currentHp, float maxHp, out bool isNewlyBound)
    {
        if (entityId == WidgetSlotState.UnboundEntityId)
        {
            isNewlyBound = false;
            return -1;
        }

        // 1. Önce zaten bu yaratığa bağlı olan yuvayı bul (damage-chip ve string önbelleğini korur)
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].BoundEntityId == entityId)
            {
                _slots[i].IsActiveThisFrame = true;
                isNewlyBound = false;
                return i;
            }
        }

        // 2. Tamamen boş bir yuva ara
        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].IsBound)
            {
                _slots[i].BindNewEntity(entityId, currentHp, maxHp);
                isNewlyBound = true;
                return i;
            }
        }

        // 3. Bu karede aktif olmayan eski bir yuvayı tahliye et (evict) ve sıfırla
        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].IsActiveThisFrame)
            {
                _slots[i].BindNewEntity(entityId, currentHp, maxHp);
                isNewlyBound = true;
                return i;
            }
        }

        isNewlyBound = false;
        return -1;
    }

    /// <summary>
    /// Kare sonunda aktif seçilmeyen tüm yuvaları serbest bırakır.
    /// </summary>
    public void EndFrameReleaseUnused()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].IsBound && !_slots[i].IsActiveThisFrame)
            {
                _slots[i].Unbind();
            }
        }
    }

    public void ReleaseEntity(int entityId)
    {
        if (entityId == WidgetSlotState.UnboundEntityId)
        {
            return;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].BoundEntityId == entityId)
            {
                _slots[i].Unbind();
            }
        }
    }

    public void ResetAll()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].Unbind();
        }
    }
}
