using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RaftSimplified.SeaChart.Core;

public readonly struct TrailSample
{
    public TrailSample(double absX, double absZ)
    {
        AbsX = absX;
        AbsZ = absZ;
    }

    public double AbsX { get; }
    public double AbsZ { get; }
}

/// <summary>
/// Kayan pencereli keşif sisi (bit-paketlenmiş hücreler) + 256 noktalı sabit kapasiteli sal seyir izi.
/// Hücre başına 1 bit kullanarak bellek ve disk izini minimumda tutar; dünya ilerledikçe
/// otomatik kaydırma destekler (0 B/frame sıcak yol).
/// </summary>
public sealed class FogOfWarGrid
{
    public const int GridSize = 128; // 128x128 hücre = 16.384 hücre = yalnızca 2.048 bayt (256 ulong)
    public const double CellSizeMeters = 100.0; // Toplam 12.8 km × 12.8 km kesintisiz keşif penceresi
    public const int WordCount = (GridSize * GridSize) / 64;
    public const int MaxTrailSamples = 256;

    private readonly ulong[] _revealedBits = new ulong[WordCount];
    private readonly TrailSample[] _trailRing = new TrailSample[MaxTrailSamples];

    private int _originCellX = -GridSize / 2;
    private int _originCellZ = -GridSize / 2;
    private int _trailHead;
    private int _trailCount;
    private bool _hasLastTrailPoint;
    private double _lastTrailX;
    private double _lastTrailZ;

    public int RevealedCellCount { get; private set; }
    public int TrailCount => _trailCount;
    public int DirtyVersion { get; private set; }
    public int OriginCellX => _originCellX;
    public int OriginCellZ => _originCellZ;

    public void GetGridWorldCenter(out double absX, out double absZ)
    {
        absX = (_originCellX + (GridSize * 0.5)) * CellSizeMeters;
        absZ = (_originCellZ + (GridSize * 0.5)) * CellSizeMeters;
    }

    public void Reset()
    {
        Array.Clear(_revealedBits, 0, _revealedBits.Length);
        Array.Clear(_trailRing, 0, _trailRing.Length);
        _originCellX = -GridSize / 2;
        _originCellZ = -GridSize / 2;
        _trailHead = 0;
        _trailCount = 0;
        _hasLastTrailPoint = false;
        _lastTrailX = 0.0;
        _lastTrailZ = 0.0;
        RevealedCellCount = 0;
        DirtyVersion++;
    }

    public bool RevealCircle(double absX, double absZ, double radiusMeters)
    {
        if (double.IsNaN(absX) || double.IsNaN(absZ) || radiusMeters <= 0.0)
        {
            return false;
        }

        int centerCellX = (int)Math.Floor(absX / CellSizeMeters);
        int centerCellZ = (int)Math.Floor(absZ / CellSizeMeters);
        EnsureCenteredNear(centerCellX, centerCellZ);

        int cellRadius = Math.Max(1, (int)Math.Ceiling(radiusMeters / CellSizeMeters));
        double radiusSq = radiusMeters * radiusMeters;
        bool anyChanged = false;

        for (int dz = -cellRadius; dz <= cellRadius; dz++)
        {
            int gx = centerCellZ + dz - _originCellZ;
            if ((uint)gx >= GridSize)
            {
                continue;
            }

            double cellCenterZ = (centerCellZ + dz + 0.5) * CellSizeMeters;
            double distZ = cellCenterZ - absZ;

            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                int localX = centerCellX + dx - _originCellX;
                if ((uint)localX >= GridSize)
                {
                    continue;
                }

                double cellCenterX = (centerCellX + dx + 0.5) * CellSizeMeters;
                double distX = cellCenterX - absX;
                if ((distX * distX) + (distZ * distZ) > radiusSq)
                {
                    continue;
                }

                if (SetCellBit(localX, gx))
                {
                    anyChanged = true;
                }
            }
        }

        if (anyChanged)
        {
            DirtyVersion++;
        }

        return anyChanged;
    }

    public bool IsRevealed(double absX, double absZ)
    {
        if (double.IsNaN(absX) || double.IsNaN(absZ))
        {
            return false;
        }

        int cellX = (int)Math.Floor(absX / CellSizeMeters) - _originCellX;
        int cellZ = (int)Math.Floor(absZ / CellSizeMeters) - _originCellZ;
        if ((uint)cellX >= GridSize || (uint)cellZ >= GridSize)
        {
            return false;
        }

        int bitIdx = (cellZ * GridSize) + cellX;
        return (_revealedBits[bitIdx >> 6] & (1UL << (bitIdx & 63))) != 0UL;
    }

    public bool IsGridCellRevealed(int localX, int localZ)
    {
        if ((uint)localX >= GridSize || (uint)localZ >= GridSize)
        {
            return false;
        }

        int bitIdx = (localZ * GridSize) + localX;
        return (_revealedBits[bitIdx >> 6] & (1UL << (bitIdx & 63))) != 0UL;
    }

    public void GetCellWorldCenter(int localX, int localZ, out double absX, out double absZ)
    {
        absX = (_originCellX + localX + 0.5) * CellSizeMeters;
        absZ = (_originCellZ + localZ + 0.5) * CellSizeMeters;
    }

    public bool RecordRaftTrailSample(double absX, double absZ, double minStepMeters = 28.0)
    {
        if (double.IsNaN(absX) || double.IsNaN(absZ))
        {
            return false;
        }

        if (_hasLastTrailPoint)
        {
            double dx = absX - _lastTrailX;
            double dz = absZ - _lastTrailZ;
            if ((dx * dx) + (dz * dz) < (minStepMeters * minStepMeters))
            {
                return false;
            }
        }

        _trailRing[_trailHead] = new TrailSample(absX, absZ);
        _trailHead = (_trailHead + 1) % MaxTrailSamples;
        if (_trailCount < MaxTrailSamples)
        {
            _trailCount++;
        }

        _hasLastTrailPoint = true;
        _lastTrailX = absX;
        _lastTrailZ = absZ;
        DirtyVersion++;
        return true;
    }

    public TrailSample GetTrailSampleChronological(int index)
    {
        if ((uint)index >= (uint)_trailCount)
        {
            return default;
        }

        int start = (_trailHead - _trailCount + MaxTrailSamples) % MaxTrailSamples;
        return _trailRing[(start + index) % MaxTrailSamples];
    }

    public string SerializeCompactBase64()
    {
        byte[] bytes = new byte[8 + (WordCount * 8)];
        WriteInt32(bytes, 0, _originCellX);
        WriteInt32(bytes, 4, _originCellZ);
        for (int i = 0; i < WordCount; i++)
        {
            ulong w = _revealedBits[i];
            int offset = 8 + (i * 8);
            for (int b = 0; b < 8; b++)
            {
                bytes[offset + b] = (byte)(w >> (b * 8));
            }
        }

        return Convert.ToBase64String(bytes);
    }

    public bool DeserializeCompactBase64(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            return false;
        }

        try
        {
            byte[] bytes = Convert.FromBase64String(base64!.Trim());
            if (bytes.Length != 8 + (WordCount * 8))
            {
                return false;
            }

            _originCellX = ReadInt32(bytes, 0);
            _originCellZ = ReadInt32(bytes, 4);
            int count = 0;
            for (int i = 0; i < WordCount; i++)
            {
                ulong w = 0UL;
                int offset = 8 + (i * 8);
                for (int b = 0; b < 8; b++)
                {
                    w |= ((ulong)bytes[offset + b]) << (b * 8);
                }

                _revealedBits[i] = w;
                count += PopCount(w);
            }

            RevealedCellCount = count;
            DirtyVersion++;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public string SerializeTrailCompact()
    {
        if (_trailCount == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(_trailCount * 16);
        for (int i = 0; i < _trailCount; i++)
        {
            if (i > 0) sb.Append(';');
            TrailSample s = GetTrailSampleChronological(i);
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#}", s.AbsX, s.AbsZ);
        }

        return sb.ToString();
    }

    public void DeserializeTrailCompact(string? raw)
    {
        _trailHead = 0;
        _trailCount = 0;
        _hasLastTrailPoint = false;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return;
        }

        string[] pairs = raw!.Split(';');
        for (int i = 0; i < pairs.Length; i++)
        {
            string[] xy = pairs[i].Split(',');
            if (xy.Length == 2 &&
                double.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double x) &&
                double.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double z))
            {
                RecordRaftTrailSample(x, z, minStepMeters: 0.0);
            }
        }
    }

    public bool MergeFrom(FogOfWarGrid other)
    {
        if (other == null)
        {
            return false;
        }

        bool changed = false;
        if (other.RevealedCellCount > 0)
        {
            if (RevealedCellCount == 0)
            {
                _originCellX = other._originCellX;
                _originCellZ = other._originCellZ;
                Array.Copy(other._revealedBits, _revealedBits, WordCount);
                RevealedCellCount = other.RevealedCellCount;
                changed = true;
            }
            else
            {
                for (int z = 0; z < GridSize; z++)
                {
                    for (int x = 0; x < GridSize; x++)
                    {
                        if (!other.IsGridCellRevealed(x, z))
                        {
                            continue;
                        }

                        int worldCellX = other._originCellX + x;
                        int worldCellZ = other._originCellZ + z;
                        int localX = worldCellX - _originCellX;
                        int localZ = worldCellZ - _originCellZ;
                        if ((uint)localX < GridSize && (uint)localZ < GridSize && SetCellBit(localX, localZ))
                        {
                            changed = true;
                        }
                    }
                }
            }
        }

        if (_trailCount == 0 && other._trailCount > 0)
        {
            for (int i = 0; i < other._trailCount; i++)
            {
                TrailSample s = other.GetTrailSampleChronological(i);
                if (RecordRaftTrailSample(s.AbsX, s.AbsZ, minStepMeters: 0.0))
                {
                    changed = true;
                }
            }
        }

        if (changed)
        {
            DirtyVersion++;
        }

        return changed;
    }

    private void EnsureCenteredNear(int centerCellX, int centerCellZ)
    {
        int localX = centerCellX - _originCellX;
        int localZ = centerCellZ - _originCellZ;

        // Oyuncu pencerenin 16 hücrelik kenar güvenlik şeridine yaklaşırsa bit dizisini kaydır
        int shiftX = 0;
        int shiftZ = 0;
        if (localX < 16 || localX >= GridSize - 16)
        {
            shiftX = centerCellX - (GridSize / 2) - _originCellX;
        }

        if (localZ < 16 || localZ >= GridSize - 16)
        {
            shiftZ = centerCellZ - (GridSize / 2) - _originCellZ;
        }

        if (shiftX == 0 && shiftZ == 0)
        {
            return;
        }

        if (Math.Abs(shiftX) >= GridSize || Math.Abs(shiftZ) >= GridSize)
        {
            Array.Clear(_revealedBits, 0, _revealedBits.Length);
            _originCellX += shiftX;
            _originCellZ += shiftZ;
            RevealedCellCount = 0;
            return;
        }

        var nextBits = new ulong[WordCount];
        int count = 0;
        for (int z = 0; z < GridSize; z++)
        {
            int srcZ = z + shiftZ;
            if ((uint)srcZ >= GridSize) continue;

            for (int x = 0; x < GridSize; x++)
            {
                int srcX = x + shiftX;
                if ((uint)srcX >= GridSize) continue;

                int srcIdx = (srcZ * GridSize) + srcX;
                if ((_revealedBits[srcIdx >> 6] & (1UL << (srcIdx & 63))) != 0UL)
                {
                    int dstIdx = (z * GridSize) + x;
                    nextBits[dstIdx >> 6] |= 1UL << (dstIdx & 63);
                    count++;
                }
            }
        }

        Array.Copy(nextBits, _revealedBits, WordCount);
        _originCellX += shiftX;
        _originCellZ += shiftZ;
        RevealedCellCount = count;
    }

    private bool SetCellBit(int localX, int localZ)
    {
        int bitIdx = (localZ * GridSize) + localX;
        int word = bitIdx >> 6;
        ulong mask = 1UL << (bitIdx & 63);
        if ((_revealedBits[word] & mask) != 0UL)
        {
            return false;
        }

        _revealedBits[word] |= mask;
        RevealedCellCount++;
        return true;
    }

    private static void WriteInt32(byte[] buf, int offset, int val)
    {
        buf[offset] = (byte)val;
        buf[offset + 1] = (byte)(val >> 8);
        buf[offset + 2] = (byte)(val >> 16);
        buf[offset + 3] = (byte)(val >> 24);
    }

    private static int ReadInt32(byte[] buf, int offset) =>
        buf[offset] | (buf[offset + 1] << 8) | (buf[offset + 2] << 16) | (buf[offset + 3] << 24);

    private static int PopCount(ulong x)
    {
        x -= (x >> 1) & 0x5555555555555555UL;
        x = (x & 0x3333333333333333UL) + ((x >> 2) & 0x3333333333333333UL);
        x = (x + (x >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
        return (int)((x * 0x0101010101010101UL) >> 56);
    }
}
