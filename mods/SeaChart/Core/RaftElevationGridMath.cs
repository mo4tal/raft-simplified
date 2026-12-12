using System;
using System.Collections.Generic;

namespace RaftSimplified.SeaChart.Core;

public enum RaftStationHint : byte
{
    None = 0,
    Sail = 1,
    Receiver = 2,
    Anchor = 3,
    Engine = 4,
    Steering = 5,
}

public readonly struct RaftBlockSample
{
    public RaftBlockSample(float localX, float localY, float localZ, RaftStationHint station = RaftStationHint.None)
    {
        LocalX = localX;
        LocalY = localY;
        LocalZ = localZ;
        Station = station;
    }

    public float LocalX { get; }
    public float LocalY { get; }
    public float LocalZ { get; }
    public RaftStationHint Station { get; }
}

public readonly struct RaftDeckCell
{
    public RaftDeckCell(float localX, float localZ, byte tier, RaftStationHint station = RaftStationHint.None)
    {
        LocalX = localX;
        LocalZ = localZ;
        Tier = tier;
        Station = station;
    }

    public float LocalX { get; }
    public float LocalZ { get; }
    public byte Tier { get; }
    public RaftStationHint Station { get; }
}

/// <summary>
/// Rastgele <c>i += stride</c> atlaması yerine sıfır tahsisli uzamsal ızgara gruplamasıyla
/// tüm sal gövdesini bitişik biçimde 0..4 kat yüksekliği (dalga salınımından bağımsız yerel taban <c>baseY</c>)
/// ve kritik istasyon ipuçlarıyla özetleyen saf C# (Unity bağımsız) haritalama matematiği.
/// </summary>
public static class RaftElevationGridMath
{
    public const int DefaultMaxCells = 256;
    public const float DefaultBaseCellMeters = 1.5f;

    public static byte ComputeElevationTier(float deltaYFromBase)
    {
        if (float.IsNaN(deltaYFromBase) || float.IsInfinity(deltaYFromBase) || deltaYFromBase < 1.1f)
        {
            return 0;
        }

        if (deltaYFromBase < 3.4f) return 1;
        if (deltaYFromBase < 6.0f) return 2;
        if (deltaYFromBase < 8.8f) return 3;
        return 4;
    }

    public static RaftStationHint ClassifyBuildableName(string? uniqueName)
    {
        if (string.IsNullOrWhiteSpace(uniqueName))
        {
            return RaftStationHint.None;
        }

        if (uniqueName!.IndexOf("SteeringWheel", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return RaftStationHint.Steering;
        }

        if (uniqueName.IndexOf("MotorWheel", StringComparison.OrdinalIgnoreCase) >= 0 ||
            uniqueName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return RaftStationHint.Engine;
        }

        if (uniqueName.IndexOf("Anchor", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return RaftStationHint.Anchor;
        }

        if (uniqueName.IndexOf("Reciever", StringComparison.OrdinalIgnoreCase) >= 0 ||
            uniqueName.IndexOf("Receiver", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return RaftStationHint.Receiver;
        }

        if (uniqueName.IndexOf("Sail", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return RaftStationHint.Sail;
        }

        return RaftStationHint.None;
    }

    /// <summary>
    /// Verilen yerel sal bloklarını <paramref name="maxCells"/> sınırını aşmadan bitişik uzamsal
    /// hücrelere gruplar. Çağıranın sağladığı <paramref name="output"/> ve <paramref name="scratchCellIndex"/>
    /// yeniden kullanıldığı için sıcak yolda sıfır tahsisle çalışır.
    /// </summary>
    public static float BinBlocksToGrid(
        IReadOnlyList<RaftBlockSample> samples,
        List<RaftDeckCell> output,
        Dictionary<long, int> scratchCellIndex,
        int maxCells = DefaultMaxCells,
        float baseCellMeters = DefaultBaseCellMeters)
    {
        output.Clear();
        scratchCellIndex.Clear();

        if (samples == null || samples.Count == 0)
        {
            return baseCellMeters;
        }

        int safeMaxCells = Math.Max(8, maxCells);
        float cellSize = float.IsNaN(baseCellMeters) || float.IsInfinity(baseCellMeters) || baseCellMeters < 0.5f
            ? DefaultBaseCellMeters
            : baseCellMeters;

        // 1) Dalga salınımından bağımsız gerçek temel taban yüksekliğini (baseY) ve yatay sınırları bul
        float baseY = float.MaxValue;
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;
        int validCount = 0;

        for (int i = 0; i < samples.Count; i++)
        {
            RaftBlockSample s = samples[i];
            if (!IsFinite(s.LocalX) || !IsFinite(s.LocalY) || !IsFinite(s.LocalZ))
            {
                continue;
            }

            if (s.LocalY < baseY) baseY = s.LocalY;
            if (s.LocalX < minX) minX = s.LocalX;
            if (s.LocalX > maxX) maxX = s.LocalX;
            if (s.LocalZ < minZ) minZ = s.LocalZ;
            if (s.LocalZ > maxZ) maxZ = s.LocalZ;
            validCount++;
        }

        if (validCount == 0)
        {
            return cellSize;
        }

        // 2) Büyük sallarda boşluk oluşturmadan hücre boyutunu uyarlayarak tüm gövdeyi maxCells içine sığdır
        for (int attempt = 0; attempt < 8; attempt++)
        {
            output.Clear();
            scratchCellIndex.Clear();

            float invCell = 1f / cellSize;
            bool overflow = false;

            for (int i = 0; i < samples.Count; i++)
            {
                RaftBlockSample s = samples[i];
                if (!IsFinite(s.LocalX) || !IsFinite(s.LocalY) || !IsFinite(s.LocalZ))
                {
                    continue;
                }

                int gx = (int)MathF.Floor(s.LocalX * invCell);
                int gz = (int)MathF.Floor(s.LocalZ * invCell);
                long key = PackCellKey(gx, gz);
                byte tier = ComputeElevationTier(s.LocalY - baseY);

                if (scratchCellIndex.TryGetValue(key, out int existingIdx))
                {
                    RaftDeckCell existing = output[existingIdx];
                    byte mergedTier = tier > existing.Tier ? tier : existing.Tier;
                    RaftStationHint mergedStation = (byte)s.Station > (byte)existing.Station ? s.Station : existing.Station;
                    if (mergedTier != existing.Tier || mergedStation != existing.Station)
                    {
                        output[existingIdx] = new RaftDeckCell(existing.LocalX, existing.LocalZ, mergedTier, mergedStation);
                    }
                }
                else
                {
                    if (output.Count >= safeMaxCells)
                    {
                        overflow = true;
                        break;
                    }

                    float centerX = (gx + 0.5f) * cellSize;
                    float centerZ = (gz + 0.5f) * cellSize;
                    scratchCellIndex.Add(key, output.Count);
                    output.Add(new RaftDeckCell(centerX, centerZ, tier, s.Station));
                }
            }

            if (!overflow)
            {
                return cellSize;
            }

            // Hücre boyutunu √2 büyüt ve tekrar grupla
            cellSize *= 1.4142135f;
        }

        return cellSize;
    }

    private static long PackCellKey(int gx, int gz)
    {
        return ((long)gx << 32) | (uint)gz;
    }

    private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
}
