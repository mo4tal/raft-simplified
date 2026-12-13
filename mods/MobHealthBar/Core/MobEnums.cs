using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Yaratığın görsel tema, öncelik ve görünürlük davranışını belirleyen sınıf.
/// </summary>
public enum MobCategory : byte
{
    Excluded = 0,
    Domestic = 1,
    Hostile = 2,
    Boss = 3,
}

/// <summary>
/// Yaratık adı dil seçimi.
/// </summary>
public enum MobLanguageMode : byte
{
    Turkish = 0,
    English = 1,
    GameLocalized = 2,
}

/// <summary>
/// Can barı üzerindeki sayısal metin biçimi.
/// </summary>
public enum HpTextFormat : byte
{
    CurrentAndMax = 0,
    CurrentOnly = 1,
    Percentage = 2,
    Hidden = 3,
    CurrentMaxAndPercent = 4,
    DetailedPrecision = 5,
}

/// <summary>
/// Mesafeye bağlı 3B ölçekleme eğrisi modu.
/// </summary>
public enum MobScaleCurveMode : byte
{
    Perspective3D = 0,
    LegacyLinear = 1,
}

/// <summary>
/// Ekran ölçeğine göre 3 kademeli görsel ayrıntı düzeyi (LOD).
/// </summary>
public enum MobDetailLod : byte
{
    FarSilhouette = 0,
    MidTactical = 1,
    ClosePrecision = 2,
}

/// <summary>
/// Sayısal HP metninin can barına göre yerleşimi.
/// Varsayılan <see cref="InsideBarCenter"/> sayesinde barın tam üstündeki ortalı isimle asla çakışmaz.
/// </summary>
public enum HpTextPlacement : byte
{
    InsideBarCenter = 0,
    BelowBarCenter = 1,
}

/// <summary>
/// Anlık hasar farkı (-15 gibi) gösterim modu.
/// </summary>
public enum HitDeltaDisplayMode : byte
{
    Off = 0,
    InlineMinimal = 1,
    FloatingSubtle = 2,
}

/// <summary>
/// Her yaratık türü için canlı durum makinesi ve etkileşim bağlamından okunan dinamik nitelik bitleri.
/// </summary>
[Flags]
public enum MobDynamicTrait : ushort
{
    None = 0,
    BitingRaft = 1 << 0,
    AggressiveTarget = 1 << 1,
    CropRaider = 1 << 2,
    PeacefulNesting = 1 << 3,
    ArmoredShell = 1 << 4,
    HealingPhase = 1 << 5,
    ExplosiveHazard = 1 << 6,
    WildCatchable = 1 << 7,
    RareVariant = 1 << 8,
    StarvingPet = 1 << 9,
}
