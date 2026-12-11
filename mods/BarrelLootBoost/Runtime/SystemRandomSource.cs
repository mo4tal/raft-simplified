using System;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal sealed class SystemRandomSource : IRandomSource
{
    public static readonly SystemRandomSource Instance = new();

    private readonly object _sync = new();
    private readonly Random _random;

    private SystemRandomSource()
    {
        int seed = unchecked(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
        _random = new Random(seed);
    }

    public static SystemRandomSource CreateIsolated() => new();

    public float NextFloat01()
    {
        lock (_sync)
        {
            double value = _random.NextDouble();
            float f = (float)value;
            return f >= 1.0f ? 0.9999999f : f;
        }
    }

    public int NextIntInclusive(int minInclusive, int maxInclusive)
    {
        if (minInclusive >= maxInclusive)
        {
            return minInclusive;
        }

        lock (_sync)
        {
            int maxExclusive = maxInclusive == int.MaxValue ? int.MaxValue : maxInclusive + 1;
            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
