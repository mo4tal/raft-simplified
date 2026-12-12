using System;
using System.Globalization;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Kare içi string tahsisatını sıfırlamak için bağlamsal rozet metinlerini önceden önbelleğe alır.
/// </summary>
public static class CrewBadgeResolver
{
    public const string LabelDowned = "BAYGIN";
    public const string LabelBeingCarried = "Taşınıyor";
    public const string LabelSleeping = "Uyuyor";
    public const string LabelBreath = "Nefes";
    public const string LabelHealing = "İyileşiyor";
    public const string LabelProtected = "Koruma";

    private static readonly string[] ArmorPercentStrings = BuildArmorPercentTable();

    public static CrewBadgeKind Resolve(
        bool enabled,
        CrewStatusFlags flags,
        bool hasSyncedTelemetry,
        float oxygenNormalized,
        float armorNormalized,
        out string badgeText)
    {
        return Resolve(enabled, flags, hasSyncedTelemetry, hpNormalized: 1f, oxygenNormalized, armorNormalized, out badgeText);
    }

    public static CrewBadgeKind Resolve(
        bool enabled,
        CrewStatusFlags flags,
        bool hasSyncedTelemetry,
        float hpNormalized,
        float oxygenNormalized,
        float armorNormalized,
        out string badgeText)
    {
        if (!enabled)
        {
            badgeText = string.Empty;
            return CrewBadgeKind.None;
        }

        if ((flags & CrewStatusFlags.BeingCarried) != 0)
        {
            badgeText = LabelBeingCarried;
            return CrewBadgeKind.BeingCarried;
        }

        if ((flags & CrewStatusFlags.Dead) != 0)
        {
            badgeText = LabelDowned;
            return CrewBadgeKind.Downed;
        }

        if ((flags & CrewStatusFlags.Sleeping) != 0)
        {
            badgeText = LabelSleeping;
            return CrewBadgeKind.Sleeping;
        }

        if (hasSyncedTelemetry &&
            ((flags & CrewStatusFlags.Underwater) != 0 || oxygenNormalized < CrewStatusVisibilityEvaluator.BreathRevealThreshold))
        {
            badgeText = LabelBreath;
            return CrewBadgeKind.Underwater;
        }

        if (hasSyncedTelemetry && (flags & CrewStatusFlags.Healing) != 0 && hpNormalized < 0.96f)
        {
            badgeText = LabelHealing;
            return CrewBadgeKind.Healing;
        }

        if (hasSyncedTelemetry && armorNormalized > 0.005f)
        {
            int armorPct = Math.Clamp((int)MathF.Round(armorNormalized * 100f), 1, 100);
            badgeText = ArmorPercentStrings[armorPct];
            return CrewBadgeKind.Armor;
        }

        if (hasSyncedTelemetry && (flags & CrewStatusFlags.DeathPrevention) != 0)
        {
            badgeText = LabelProtected;
            return CrewBadgeKind.Protected;
        }

        badgeText = string.Empty;
        return CrewBadgeKind.None;
    }

    public static string FormatArmorPercent(int percent)
    {
        int clamped = Math.Clamp(percent, 0, 100);
        return ArmorPercentStrings[clamped];
    }

    private static string[] BuildArmorPercentTable()
    {
        var table = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            table[i] = "Zırh %" + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }
}

/// <summary>
/// Kare içi sıfır tahsisatlı işaretli hasar/iyileşme delta dizgi tablosu (<c>-100..-1</c>, <c>+1..+100</c>).
/// </summary>
public static class CrewHitDeltaFormatter
{
    private static readonly string[] NegativeTable = BuildSignedTable(positive: false);
    private static readonly string[] PositiveTable = BuildSignedTable(positive: true);

    public static string FormatSignedDelta(int signedDelta)
    {
        if (signedDelta == 0)
        {
            return string.Empty;
        }

        int mag = Math.Clamp(Math.Abs(signedDelta), 1, 100);
        return signedDelta < 0 ? NegativeTable[mag] : PositiveTable[mag];
    }

    private static string[] BuildSignedTable(bool positive)
    {
        var table = new string[101];
        table[0] = string.Empty;
        string prefix = positive ? "+" : "-";
        for (int i = 1; i <= 100; i++)
        {
            table[i] = prefix + i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }
}

/// <summary>
/// Havuzdaki tek bir ekip widget yuvasının mantıksal bağlama, önbellekli metin ve yumuşak geçiş durumu.
/// </summary>
public sealed class CrewSlotState
{
    public const int UnboundEntityId = 0;

    public CrewDamageChipState ChipState;

    public int BoundEntityId { get; private set; } = UnboundEntityId;
    public bool IsActiveThisFrame { get; internal set; }
    public float SubBarsExpandFactor { get; set; } = 1f;
    public float FocusAlphaFactor { get; set; } = CrewStatusVisibilityEvaluator.DefaultBarOpacity;
    public string CachedNameText { get; private set; } = string.Empty;
    public CrewBadgeKind CachedBadgeKind { get; private set; } = CrewBadgeKind.None;
    public string CachedBadgeText { get; private set; } = string.Empty;
    public int CachedSignedDelta { get; private set; }
    public string CachedDeltaText { get; private set; } = string.Empty;
    public bool IsBound => BoundEntityId != UnboundEntityId;

    internal void BindNewEntity(int entityId, float normalizedHp)
    {
        BoundEntityId = entityId;
        IsActiveThisFrame = true;
        ChipState = default;
        ChipState.BindInitial(normalizedHp);
        SubBarsExpandFactor = 1f;
        FocusAlphaFactor = CrewStatusVisibilityEvaluator.DefaultBarOpacity;
        InvalidateTextCaches();
    }

    public void SyncFromPersistentChip(in CrewDamageChipState persistentChip)
    {
        ChipState = persistentChip;
    }

    public void Unbind()
    {
        BoundEntityId = UnboundEntityId;
        IsActiveThisFrame = false;
        ChipState = default;
        SubBarsExpandFactor = 1f;
        FocusAlphaFactor = CrewStatusVisibilityEvaluator.DefaultBarOpacity;
        InvalidateTextCaches();
    }

    public void InvalidateTextCaches()
    {
        CachedNameText = string.Empty;
        CachedBadgeKind = CrewBadgeKind.None;
        CachedBadgeText = string.Empty;
        CachedSignedDelta = 0;
        CachedDeltaText = string.Empty;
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

    public bool TryRefreshBadge(CrewBadgeKind kind, string text, out CrewBadgeKind outKind, out string outText)
    {
        string safe = text ?? string.Empty;
        if (CachedBadgeKind == kind && string.Equals(CachedBadgeText, safe, StringComparison.Ordinal))
        {
            outKind = CachedBadgeKind;
            outText = CachedBadgeText;
            return false;
        }

        CachedBadgeKind = kind;
        CachedBadgeText = safe;
        outKind = CachedBadgeKind;
        outText = CachedBadgeText;
        return true;
    }

    public bool TryRefreshDeltaText(int signedDelta, out string deltaText)
    {
        if (CachedSignedDelta == signedDelta)
        {
            deltaText = CachedDeltaText;
            return false;
        }

        CachedSignedDelta = signedDelta;
        CachedDeltaText = CrewHitDeltaFormatter.FormatSignedDelta(signedDelta);
        deltaText = CachedDeltaText;
        return true;
    }
}

/// <summary>
/// Sabit <c>8</c> slotlu co-op ekip widget havuzu bağlayıcısı (0 B/frame).
/// </summary>
public sealed class CrewWidgetSlotPool
{
    public const int DefaultPoolSize = 8;

    private readonly CrewSlotState[] _slots;

    public CrewWidgetSlotPool(int capacity = DefaultPoolSize)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Havuz kapasitesi pozitif olmalıdır.");
        }

        _slots = new CrewSlotState[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _slots[i] = new CrewSlotState();
        }
    }

    public int Capacity => _slots.Length;
    public CrewSlotState this[int index] => _slots[index];

    public void BeginFrame()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].IsActiveThisFrame = false;
        }
    }

    public int AcquireSlot(int entityId, float normalizedHp, out bool isNewlyBound)
    {
        if (entityId == CrewSlotState.UnboundEntityId)
        {
            isNewlyBound = false;
            return -1;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].BoundEntityId == entityId)
            {
                _slots[i].IsActiveThisFrame = true;
                isNewlyBound = false;
                return i;
            }
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].IsBound)
            {
                _slots[i].BindNewEntity(entityId, normalizedHp);
                isNewlyBound = true;
                return i;
            }
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].IsActiveThisFrame)
            {
                _slots[i].BindNewEntity(entityId, normalizedHp);
                isNewlyBound = true;
                return i;
            }
        }

        isNewlyBound = false;
        return -1;
    }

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
        if (entityId == CrewSlotState.UnboundEntityId)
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
