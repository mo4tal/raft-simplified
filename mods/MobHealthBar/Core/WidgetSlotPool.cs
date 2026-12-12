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
    private const int CachedComboMax = 16;

    private static readonly string[] NonNegativeStrings = BuildNonNegativeTable();
    private static readonly string[] NegativeDeltaStrings = BuildSignedDeltaTable(positive: false);
    private static readonly string[] PositiveDeltaStrings = BuildSignedDeltaTable(positive: true);
    private static readonly string[] PercentStrings = BuildPercentTable();
    private static readonly string[] ComboSuffixStrings = BuildComboSuffixTable();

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
                    ? string.Concat(FormatInt(pct), "%")
                    : PercentStrings[pct];
            }

            case HpTextFormat.CurrentMaxAndPercent:
            {
                int pct = ComputeDisplayPercent(safeCur, safeMax);
                return language == MobLanguageMode.English
                    ? string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax), " (", FormatInt(pct), "%)")
                    : string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax), " (", PercentStrings[pct], ")");
            }

            case HpTextFormat.CurrentAndMax:
            default:
                return string.Concat(FormatInt(safeCur), " / ", FormatInt(safeMax));
        }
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

    public static string FormatInt(int value)
    {
        if (value >= 0 && value <= CachedIntMax)
        {
            return NonNegativeStrings[value];
        }

        return value.ToString(CultureInfo.InvariantCulture);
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

    private static string[] BuildNonNegativeTable()
    {
        var table = new string[CachedIntMax + 1];
        for (int i = 0; i <= CachedIntMax; i++)
        {
            table[i] = i.ToString(CultureInfo.InvariantCulture);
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

    public HpTextFormat CachedFormat { get; private set; } = (HpTextFormat)255;

    public MobLanguageMode CachedLanguage { get; private set; } = (MobLanguageMode)255;

    public string CachedHpText { get; private set; } = string.Empty;

    public string CachedNameText { get; private set; } = string.Empty;

    public string CachedTraitText { get; private set; } = string.Empty;

    public int CachedDeltaValue { get; private set; }

    public int CachedDeltaCombo { get; private set; }

    public bool CachedDeltaIsHeal { get; private set; }

    public string CachedDeltaText { get; private set; } = string.Empty;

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
        CachedFormat = (HpTextFormat)255;
        CachedLanguage = (MobLanguageMode)255;
        CachedHpText = string.Empty;
        CachedNameText = string.Empty;
        CachedTraitText = string.Empty;
        CachedDeltaValue = 0;
        CachedDeltaCombo = 0;
        CachedDeltaIsHeal = false;
        CachedDeltaText = string.Empty;
    }

    /// <summary>
    /// Yalnızca <c>(int currentHp, int maxHp, format, language)</c> demeti gerçekten değiştiğinde
    /// HP dizgisini yeniden üretir ve <c>true</c> döndürür; aynı kaldığı karelerde 0 B tahsisatla <c>false</c> döner.
    /// </summary>
    public bool TryRefreshHpText(
        float rawCurrentHp,
        float rawMaxHp,
        HpTextFormat format,
        MobLanguageMode language,
        out string hpText)
    {
        int curInt = HpTextFormatter.QuantizeDisplayHp(rawCurrentHp);
        int maxInt = Math.Max(curInt, HpTextFormatter.QuantizeMaxHp(rawMaxHp));

        if (curInt == CachedCurrentHp &&
            maxInt == CachedMaxHp &&
            format == CachedFormat &&
            language == CachedLanguage)
        {
            hpText = CachedHpText;
            return false;
        }

        CachedCurrentHp = curInt;
        CachedMaxHp = maxInt;
        CachedFormat = format;
        CachedLanguage = language;
        CachedHpText = HpTextFormatter.FormatHp(curInt, maxInt, format, language);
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
        int safeCombo = isHeal ? 1 : Math.Max(1, comboHits);
        if (safeMag == CachedDeltaValue && safeCombo == CachedDeltaCombo && isHeal == CachedDeltaIsHeal)
        {
            deltaText = CachedDeltaText;
            return false;
        }

        CachedDeltaValue = safeMag;
        CachedDeltaCombo = safeCombo;
        CachedDeltaIsHeal = isHeal;
        CachedDeltaText = isHeal
            ? HpTextFormatter.FormatHealDelta(safeMag)
            : HpTextFormatter.FormatDamageDelta(safeMag, safeCombo);
        deltaText = CachedDeltaText;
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
