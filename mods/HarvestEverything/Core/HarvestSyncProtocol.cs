using System;
using System.Globalization;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Co-op çok oyunculu oturumlarda .rgd kayıt dosyasına veya NetworkIDManager tablosuna
/// hiç dokunmadan kırılan ada nesnesini deterministik yerel koordinat + isim özeti ile eşleyen protokol.
/// </summary>
public readonly struct PropBreakSyncMessage : IEquatable<PropBreakSyncMessage>
{
    public uint LandmarkUniqueIndex { get; }
    public uint NameHash { get; }
    public int QuantizedLocalX { get; }
    public int QuantizedLocalY { get; }
    public int QuantizedLocalZ { get; }

    public PropBreakSyncMessage(
        uint landmarkUniqueIndex,
        uint nameHash,
        int quantizedLocalX,
        int quantizedLocalY,
        int quantizedLocalZ)
    {
        LandmarkUniqueIndex = landmarkUniqueIndex;
        NameHash = nameHash;
        QuantizedLocalX = quantizedLocalX;
        QuantizedLocalY = quantizedLocalY;
        QuantizedLocalZ = quantizedLocalZ;
    }

    public static PropBreakSyncMessage FromLocalPosition(
        uint landmarkUniqueIndex,
        string? objectName,
        float localX,
        float localY,
        float localZ) =>
        new(
            landmarkUniqueIndex,
            HarvestSyncProtocol.ComputeFnv1aIgnoreCase(objectName),
            HarvestSyncProtocol.QuantizeCentimeters(localX),
            HarvestSyncProtocol.QuantizeCentimeters(localY),
            HarvestSyncProtocol.QuantizeCentimeters(localZ));

    public bool Equals(PropBreakSyncMessage other) =>
        LandmarkUniqueIndex == other.LandmarkUniqueIndex &&
        NameHash == other.NameHash &&
        QuantizedLocalX == other.QuantizedLocalX &&
        QuantizedLocalY == other.QuantizedLocalY &&
        QuantizedLocalZ == other.QuantizedLocalZ;

    public override bool Equals(object? obj) => obj is PropBreakSyncMessage other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(LandmarkUniqueIndex, NameHash, QuantizedLocalX, QuantizedLocalY, QuantizedLocalZ);
}

public static class HarvestSyncProtocol
{
    public const string Prefix = "[RSH|1|BREAK|";

    public static int QuantizeCentimeters(float meters)
    {
        if (float.IsNaN(meters) || float.IsInfinity(meters))
        {
            return 0;
        }

        float clamped = Math.Clamp(meters, -20000f, 20000f);
        return (int)Math.Round(clamped * 100f, MidpointRounding.AwayFromZero);
    }

    public static uint ComputeFnv1aIgnoreCase(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0u;
        }

        uint hash = 2166136261u;
        for (int i = 0; i < text!.Length; i++)
        {
            char c = text[i];
            if (c >= 'A' && c <= 'Z')
            {
                c = (char)(c + ('a' - 'A'));
            }

            hash ^= c;
            hash *= 16777619u;
        }

        return hash;
    }

    public static string Encode(PropBreakSyncMessage msg) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "{0}{1}|{2:X8}|{3}|{4}|{5}]",
            Prefix,
            msg.LandmarkUniqueIndex,
            msg.NameHash,
            msg.QuantizedLocalX,
            msg.QuantizedLocalY,
            msg.QuantizedLocalZ);

    public static bool TryDecode(string? wireText, out PropBreakSyncMessage message)
    {
        message = default;
        if (string.IsNullOrEmpty(wireText))
        {
            return false;
        }

        string trimmed = wireText!.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal) ||
            !trimmed.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        string inner = trimmed.Substring(Prefix.Length, trimmed.Length - Prefix.Length - 1);
        string[] parts = inner.Split('|');
        if (parts.Length != 5)
        {
            return false;
        }

        if (!uint.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint landmarkIdx) ||
            !uint.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint nameHash) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qx) ||
            !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qy) ||
            !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qz))
        {
            return false;
        }

        message = new PropBreakSyncMessage(landmarkIdx, nameHash, qx, qy, qz);
        return true;
    }

    public static bool MatchesLocalPosition(
        PropBreakSyncMessage msg,
        string? candidateName,
        float candidateLocalX,
        float candidateLocalY,
        float candidateLocalZ,
        int toleranceCentimeters = 18)
    {
        if (ComputeFnv1aIgnoreCase(candidateName) != msg.NameHash)
        {
            return false;
        }

        int dx = Math.Abs(QuantizeCentimeters(candidateLocalX) - msg.QuantizedLocalX);
        int dy = Math.Abs(QuantizeCentimeters(candidateLocalY) - msg.QuantizedLocalY);
        int dz = Math.Abs(QuantizeCentimeters(candidateLocalZ) - msg.QuantizedLocalZ);
        int tol = Math.Max(1, toleranceCentimeters);
        return dx <= tol && dy <= tol && dz <= tol;
    }
}
