using System;

namespace RaftSimplified.PlayerCompass.Core;

/// <summary>
/// Oyuncu saldan ayrıldığında (örn. >= 20m) "Sal" işaretleyicisini yumuşakça görünür kılan,
/// 19.9m &lt;-&gt; 20.1m sınırında titreşimi (flicker) önlemek için çift eşikli histerezis
/// ve yumuşak alfa geçişi uygulayan saf durum makinesi.
/// </summary>
public struct RaftMarkerHysteresis
{
    private const float MinHysteresisGapMeters = 3.0f;
    private const float DefaultHysteresisRatio = 0.80f;

    public bool IsLatchedVisible { get; private set; }
    public float CurrentAlpha { get; private set; }

    public static float ComputeHideThreshold(float showThresholdMeters)
    {
        float safeShow = MathF.Max(5f, showThresholdMeters);
        float proportional = safeShow * DefaultHysteresisRatio;
        float maxAllowedHide = MathF.Max(2f, safeShow - MinHysteresisGapMeters);
        return Math.Clamp(proportional, 2f, maxAllowedHide);
    }

    /// <summary>
    /// Her karede sal mesafesi ve oyuncunun sal üzerinde olup olmadığı bilgisiyle güncellenir.
    /// Güncel görünürlük alfasını [0..1] aralığında döndürür.
    /// </summary>
    public float Update(
        float distanceToRaftMeters,
        bool isStandingOnRaft,
        float showThresholdMeters = 20f,
        float deltaTimeSeconds = 0.016f,
        float fadeSpeedPerSecond = 4.5f)
    {
        if (float.IsNaN(distanceToRaftMeters) || distanceToRaftMeters < 0f)
        {
            distanceToRaftMeters = 0f;
        }

        float safeShow = MathF.Max(5f, showThresholdMeters);
        float hideThreshold = ComputeHideThreshold(safeShow);

        if (isStandingOnRaft)
        {
            // Oyuncu fiziksel olarak salın üzerinde yürüyorsa (büyük sallarda merkezden 25m uzakta olsa bile) gizle
            IsLatchedVisible = false;
        }
        else if (!IsLatchedVisible)
        {
            if (distanceToRaftMeters >= safeShow)
            {
                IsLatchedVisible = true;
            }
        }
        else
        {
            if (distanceToRaftMeters <= hideThreshold)
            {
                IsLatchedVisible = false;
            }
        }

        float targetAlpha = IsLatchedVisible ? 1f : 0f;
        float safeDt = (float.IsNaN(deltaTimeSeconds) || deltaTimeSeconds < 0f)
            ? 0f
            : MathF.Min(deltaTimeSeconds, 0.25f);
        float step = MathF.Max(0.5f, fadeSpeedPerSecond) * safeDt;

        if (CurrentAlpha < targetAlpha)
        {
            CurrentAlpha = MathF.Min(targetAlpha, CurrentAlpha + step);
        }
        else if (CurrentAlpha > targetAlpha)
        {
            CurrentAlpha = MathF.Max(targetAlpha, CurrentAlpha - step);
        }

        return CurrentAlpha;
    }

    public void Reset()
    {
        IsLatchedVisible = false;
        CurrentAlpha = 0f;
    }
}
