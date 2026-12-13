using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Tek bir dinamik can cetveli (ruler) çizgisinin normalize konumu ve görsel ağırlığı.
/// </summary>
public readonly struct HpRulerTick
{
    public HpRulerTick(float normalizedPosition, bool isMajor, bool isBossPhase)
    {
        NormalizedPosition = normalizedPosition;
        IsMajor = isMajor;
        IsBossPhase = isBossPhase;
    }

    public float NormalizedPosition { get; }

    public bool IsMajor { get; }

    public bool IsBossPhase { get; }
}

/// <summary>
/// <c>MaxHp</c>, Boss fazı ve <see cref="MobDetailLod"/> kademesine göre sabit 9'luk havuz içinde
/// sıfır tahsisatla (<c>Span&lt;HpRulerTick&gt;</c>) dinamik can çentiği düzeni hesaplar.
/// </summary>
public static class MobHpRulerLayout
{
    public const int MaxPooledTicks = 9;
    public const float CriticalThresholdRatio = 0.20f;

    private const float MinEdgeNormalized = 0.04f;
    private const float MaxEdgeNormalized = 0.96f;

    public static float ResolveMajorHpStep(float maxHp)
    {
        if (float.IsNaN(maxHp) || float.IsInfinity(maxHp) || maxHp <= 0f)
        {
            return 10f;
        }

        if (maxHp <= 15f)
        {
            return 5f;
        }

        if (maxHp <= 40f)
        {
            return 10f;
        }

        if (maxHp <= 120f)
        {
            return 25f;
        }

        if (maxHp <= 250f)
        {
            return 50f;
        }

        if (maxHp <= 500f)
        {
            return 100f;
        }

        return maxHp * 0.25f;
    }

    /// <summary>
    /// Verilen hedef <paramref name="destination"/> dilimine en fazla <see cref="MaxPooledTicks"/> adet çentik yazar
    /// ve üretilen çentik sayısını döndürür.
    /// </summary>
    public static int ComputeTicks(
        float maxHp,
        bool isBoss,
        int bossPhaseTickCount,
        MobDetailLod detailLod,
        Span<HpRulerTick> destination)
    {
        if (detailLod == MobDetailLod.FarSilhouette ||
            destination.IsEmpty ||
            float.IsNaN(maxHp) ||
            float.IsInfinity(maxHp) ||
            maxHp <= 0f)
        {
            return 0;
        }

        int maxWrite = Math.Min(destination.Length, MaxPooledTicks);
        int written = 0;
        bool includeMinor = detailLod == MobDetailLod.ClosePrecision;

        if (isBoss || bossPhaseTickCount > 0)
        {
            int phaseCount = isBoss ? 3 : Math.Clamp(bossPhaseTickCount, 1, 3);
            if (phaseCount == 3)
            {
                written = TryAddTick(destination, written, maxWrite, 0.25f, isMajor: true, isBossPhase: true);
                written = TryAddTick(destination, written, maxWrite, 0.50f, isMajor: true, isBossPhase: true);
                written = TryAddTick(destination, written, maxWrite, 0.75f, isMajor: true, isBossPhase: true);

                if (includeMinor)
                {
                    written = TryAddTick(destination, written, maxWrite, 0.125f, isMajor: false, isBossPhase: false);
                    written = TryAddTick(destination, written, maxWrite, 0.375f, isMajor: false, isBossPhase: false);
                    written = TryAddTick(destination, written, maxWrite, 0.625f, isMajor: false, isBossPhase: false);
                    written = TryAddTick(destination, written, maxWrite, 0.875f, isMajor: false, isBossPhase: false);
                }

                return written;
            }

            float stepNorm = 1f / (phaseCount + 1);
            for (int i = 1; i <= phaseCount; i++)
            {
                written = TryAddTick(destination, written, maxWrite, stepNorm * i, isMajor: true, isBossPhase: true);
            }

            return written;
        }

        float majorStep = ResolveMajorHpStep(maxHp);
        if (majorStep <= 0.001f)
        {
            return 0;
        }

        // Önce ana (major) HP bölücüleri
        for (float hp = majorStep; hp < maxHp; hp += majorStep)
        {
            float norm = hp / maxHp;
            if (norm > MinEdgeNormalized && norm < MaxEdgeNormalized)
            {
                written = TryAddTick(destination, written, maxWrite, norm, isMajor: true, isBossPhase: false);
                if (written >= maxWrite)
                {
                    return written;
                }
            }
        }

        // Yakın hassasiyet kademesinde (ClosePrecision) yarım adımlı ara çentikler
        if (includeMinor && written < maxWrite)
        {
            float halfStep = majorStep * 0.5f;
            for (float hp = halfStep; hp < maxHp; hp += majorStep)
            {
                float norm = hp / maxHp;
                if (norm > MinEdgeNormalized && norm < MaxEdgeNormalized)
                {
                    written = TryAddTick(destination, written, maxWrite, norm, isMajor: false, isBossPhase: false);
                    if (written >= maxWrite)
                    {
                        break;
                    }
                }
            }
        }

        return written;
    }

    private static int TryAddTick(
        Span<HpRulerTick> destination,
        int written,
        int maxWrite,
        float normalizedPosition,
        bool isMajor,
        bool isBossPhase)
    {
        if (written >= maxWrite || normalizedPosition <= MinEdgeNormalized || normalizedPosition >= MaxEdgeNormalized)
        {
            return written;
        }

        destination[written] = new HpRulerTick(normalizedPosition, isMajor, isBossPhase);
        return written + 1;
    }
}
