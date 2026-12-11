using RaftSimplified.BarrelLootBoost.Core;
using UnityEngine;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal sealed class UnityRandomSource : IRandomSource
{
    public static readonly UnityRandomSource Instance = new();

    private UnityRandomSource()
    {
    }

    public float NextFloat01()
    {
        // UnityEngine.Random.value [0.0, 1.0] döndürür; üst sınırı [0.0, 1.0) aralığına çek.
        float value = Random.value;
        return value >= 1.0f ? 0.9999999f : value;
    }

    public int NextIntInclusive(int minInclusive, int maxInclusive)
    {
        if (minInclusive >= maxInclusive)
        {
            return minInclusive;
        }

        int maxExclusive = maxInclusive == int.MaxValue ? int.MaxValue : maxInclusive + 1;
        return Random.Range(minInclusive, maxExclusive);
    }
}
