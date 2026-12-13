using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Co-op oyuncu durum bayrakları bitmaskesi (<c>[RSC|1|S|...]</c> tel protokolü ve yerel durum değerlendiricisi).
/// </summary>
[Flags]
public enum CrewStatusFlags : ushort
{
    None = 0,
    Dead = 1 << 0,
    BeingCarried = 1 << 1,
    Carrying = 1 << 2,
    Sleeping = 1 << 3,
    Underwater = 1 << 4,
    Consuming = 1 << 5,
    Ziplining = 1 << 6,
    Invulnerable = 1 << 7,
    Healing = 1 << 8,
    DeathPrevention = 1 << 9,
    DamageOverTime = 1 << 10,
}

/// <summary>
/// Ekip üyesi için eldeki verinin kaynağı (modlu canlı senkron veya modsuz vanilla yedek).
/// </summary>
public enum CrewTelemetrySource : byte
{
    None = 0,
    VanillaFallback = 1,
    Synced = 2,
}

/// <summary>
/// Üst satırda yalnızca aktif durumda gösterilen bağlamsal küçük rozet türleri.
/// </summary>
public enum CrewBadgeKind : byte
{
    None = 0,
    Downed = 1,
    BeingCarried = 2,
    Sleeping = 3,
    Underwater = 4,
    Armor = 5,
    Healing = 6,
    Protected = 7,
}

/// <summary>
/// Co-op ekip barlarının mesafe ölçekleme eğrisi modu.
/// </summary>
public enum CrewScaleCurveMode : byte
{
    /// <summary>
    /// Gerçek 3B blok benzeri hiperbolik perspektif ve dikey FOV telafili ölçekleme (v1.3.0 varsayılanı).
    /// </summary>
    Perspective3D = 0,

    /// <summary>
    /// Eski doğrusal/üstel yakın-uzak ölçek eğrisi (<c>NearScale</c> / <c>FarScale</c>).
    /// </summary>
    LegacyCurve = 1,
}

/// <summary>
/// Mesafe ve nişangâh odağına göre 3 kademeli ayrıntı seviyesi (LOD).
/// </summary>
public enum CrewDetailLod : byte
{
    /// <summary>
    /// Yakın mesafe veya nişangâh odağı: %25/%50/%75 kılavuz çentikleri + sayısal HP/kalkan ve mesafe mikro satırı.
    /// </summary>
    ClosePrecision = 0,

    /// <summary>
    /// Orta mesafe: yumuşatılmış %25/%50/%75 kılavuz çentikleri, temiz barlar; sayısal mikro satır gizli.
    /// </summary>
    MidTactical = 1,

    /// <summary>
    /// Uzak mesafe: ince siluet bar + keskin isim; kılavuz çentikleri ve sayısal mikro satır kapalı.
    /// </summary>
    FarSilhouette = 2,
}
