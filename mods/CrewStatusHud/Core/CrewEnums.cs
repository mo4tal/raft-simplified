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
