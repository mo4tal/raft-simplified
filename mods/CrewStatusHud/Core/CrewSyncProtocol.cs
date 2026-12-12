using System;
using System.Globalization;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Tek bir oyuncunun normalize (<c>0..1</c>) statü ve bitmask durum anlık görüntüsü.
/// </summary>
public readonly struct CrewSyncSnapshot : IEquatable<CrewSyncSnapshot>
{
    public const int QuantizedMax = 1000;

    public CrewSyncSnapshot(
        float hp,
        float bonusHp,
        float thirst,
        float bonusThirst,
        float hunger,
        float bonusHunger,
        float oxygen,
        float armor,
        CrewStatusFlags flags)
    {
        Hp = Clamp01(hp);
        BonusHp = Clamp01(bonusHp);
        Thirst = Clamp01(thirst);
        BonusThirst = Clamp01(bonusThirst);
        Hunger = Clamp01(hunger);
        BonusHunger = Clamp01(bonusHunger);
        Oxygen = Clamp01(oxygen);
        Armor = Clamp01(armor);
        Flags = flags;
    }

    public float Hp { get; }
    public float BonusHp { get; }
    public float Thirst { get; }
    public float BonusThirst { get; }
    public float Hunger { get; }
    public float BonusHunger { get; }
    public float Oxygen { get; }
    public float Armor { get; }
    public CrewStatusFlags Flags { get; }

    public int QuantizedHp => Quantize01(Hp);
    public int QuantizedBonusHp => Quantize01(BonusHp);
    public int QuantizedThirst => Quantize01(Thirst);
    public int QuantizedBonusThirst => Quantize01(BonusThirst);
    public int QuantizedHunger => Quantize01(Hunger);
    public int QuantizedBonusHunger => Quantize01(BonusHunger);
    public int QuantizedOxygen => Quantize01(Oxygen);
    public int QuantizedArmor => Quantize01(Armor);

    public static int Quantize01(float value)
    {
        if (float.IsNaN(value) || value <= 0f)
        {
            return 0;
        }

        if (float.IsPositiveInfinity(value) || value >= 1f)
        {
            return QuantizedMax;
        }

        return Math.Clamp((int)MathF.Round(value * QuantizedMax), 0, QuantizedMax);
    }

    public static float Dequantize01(int quantized)
    {
        if (quantized <= 0)
        {
            return 0f;
        }

        if (quantized >= QuantizedMax)
        {
            return 1f;
        }

        return quantized / (float)QuantizedMax;
    }

    public bool Equals(CrewSyncSnapshot other) =>
        QuantizedHp == other.QuantizedHp &&
        QuantizedBonusHp == other.QuantizedBonusHp &&
        QuantizedThirst == other.QuantizedThirst &&
        QuantizedBonusThirst == other.QuantizedBonusThirst &&
        QuantizedHunger == other.QuantizedHunger &&
        QuantizedBonusHunger == other.QuantizedBonusHunger &&
        QuantizedOxygen == other.QuantizedOxygen &&
        QuantizedArmor == other.QuantizedArmor &&
        Flags == other.Flags;

    public override bool Equals(object? obj) => obj is CrewSyncSnapshot other && Equals(other);

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(QuantizedHp);
        hc.Add(QuantizedBonusHp);
        hc.Add(QuantizedThirst);
        hc.Add(QuantizedBonusThirst);
        hc.Add(QuantizedHunger);
        hc.Add(QuantizedBonusHunger);
        hc.Add(QuantizedOxygen);
        hc.Add(QuantizedArmor);
        hc.Add(Flags);
        return hc.ToHashCode();
    }

    public static bool operator ==(CrewSyncSnapshot left, CrewSyncSnapshot right) => left.Equals(right);
    public static bool operator !=(CrewSyncSnapshot left, CrewSyncSnapshot right) => !left.Equals(right);

    private static float Clamp01(float v)
    {
        if (float.IsNaN(v) || v <= 0f)
        {
            return 0f;
        }

        if (float.IsPositiveInfinity(v) || v >= 1f)
        {
            return 1f;
        }

        return v;
    }
}

public enum CrewSyncPacketKind : byte
{
    State = 0,
    Request = 1,
}

public readonly struct CrewSyncMessage
{
    public CrewSyncMessage(CrewSyncPacketKind kind, ushort sequence, CrewSyncSnapshot snapshot)
    {
        Kind = kind;
        Sequence = sequence;
        Snapshot = snapshot;
    }

    public CrewSyncPacketKind Kind { get; }
    public ushort Sequence { get; }
    public CrewSyncSnapshot Snapshot { get; }
}

/// <summary>
/// Vanilla sohbete sızmadan co-op ekip istatistiklerini senkronize eden saf ASCII tel protokolü:
/// <c>[RSC|1|S|&lt;seq&gt;|&lt;hp&gt;|&lt;bonusHp&gt;|&lt;thirst&gt;|&lt;bonusThirst&gt;|&lt;hunger&gt;|&lt;bonusHunger&gt;|&lt;oxygen&gt;|&lt;armor&gt;|&lt;flags&gt;]</c>
/// ve yeni oyuncu katıldığında tam durum isteği <c>[RSC|1|REQ]</c>.
/// </summary>
public static class CrewSyncProtocol
{
    public const string Prefix = "[RSC|1|";
    public const string RequestWire = "[RSC|1|REQ]";
    private const int HalfUShortRange = 32768;

    public static bool IsCrewWireMessage(string? raw)
    {
        if (string.IsNullOrEmpty(raw) || raw![0] != '[')
        {
            return false;
        }

        return raw.StartsWith(Prefix, StringComparison.Ordinal);
    }

    public static string EncodeState(ushort sequence, in CrewSyncSnapshot snapshot)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}S|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}]",
            Prefix,
            sequence,
            snapshot.QuantizedHp,
            snapshot.QuantizedBonusHp,
            snapshot.QuantizedThirst,
            snapshot.QuantizedBonusThirst,
            snapshot.QuantizedHunger,
            snapshot.QuantizedBonusHunger,
            snapshot.QuantizedOxygen,
            snapshot.QuantizedArmor,
            (ushort)snapshot.Flags);
    }

    public static string EncodeRequest() => RequestWire;

    public static bool TryDecode(string? raw, out CrewSyncMessage message)
    {
        message = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw!.Trim();
        if (trimmed.Length <= Prefix.Length ||
            trimmed[0] != '[' ||
            trimmed[trimmed.Length - 1] != ']' ||
            !trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        string inner = trimmed.Substring(Prefix.Length, trimmed.Length - Prefix.Length - 1);
        if (string.Equals(inner, "REQ", StringComparison.Ordinal))
        {
            message = new CrewSyncMessage(CrewSyncPacketKind.Request, 0, default);
            return true;
        }

        string[] parts = inner.Split('|');
        if (parts.Length != 11 || !string.Equals(parts[0], "S", StringComparison.Ordinal))
        {
            return false;
        }

        if (!ushort.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort seq) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qHp) ||
            !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qBonusHp) ||
            !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qThirst) ||
            !int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qBonusThirst) ||
            !int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qHunger) ||
            !int.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qBonusHunger) ||
            !int.TryParse(parts[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qOxygen) ||
            !int.TryParse(parts[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qArmor) ||
            !ushort.TryParse(parts[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort rawFlags))
        {
            return false;
        }

        if (!IsValidQuantizedRange(qHp) ||
            !IsValidQuantizedRange(qBonusHp) ||
            !IsValidQuantizedRange(qThirst) ||
            !IsValidQuantizedRange(qBonusThirst) ||
            !IsValidQuantizedRange(qHunger) ||
            !IsValidQuantizedRange(qBonusHunger) ||
            !IsValidQuantizedRange(qOxygen) ||
            !IsValidQuantizedRange(qArmor))
        {
            return false;
        }

        var snapshot = new CrewSyncSnapshot(
            hp: CrewSyncSnapshot.Dequantize01(qHp),
            bonusHp: CrewSyncSnapshot.Dequantize01(qBonusHp),
            thirst: CrewSyncSnapshot.Dequantize01(qThirst),
            bonusThirst: CrewSyncSnapshot.Dequantize01(qBonusThirst),
            hunger: CrewSyncSnapshot.Dequantize01(qHunger),
            bonusHunger: CrewSyncSnapshot.Dequantize01(qBonusHunger),
            oxygen: CrewSyncSnapshot.Dequantize01(qOxygen),
            armor: CrewSyncSnapshot.Dequantize01(qArmor),
            flags: (CrewStatusFlags)rawFlags);

        message = new CrewSyncMessage(CrewSyncPacketKind.State, seq, snapshot);
        return true;
    }

    /// <summary>
    /// RFC 1982 <c>ushort</c> sarmalama (wrap-around) sıra numarası koruması.
    /// Aynı veya geç kalmış eski sıra numaralı paketleri reddeder, <c>65535 -> 0</c> geçişini kabul eder.
    /// </summary>
    public static bool IsNewerSequence(ushort incoming, ushort lastSeen)
    {
        int diff = (ushort)(incoming - lastSeen);
        return diff > 0 && diff < HalfUShortRange;
    }

    private static bool IsValidQuantizedRange(int val) => val >= 0 && val <= CrewSyncSnapshot.QuantizedMax;
}
