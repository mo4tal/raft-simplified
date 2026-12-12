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
