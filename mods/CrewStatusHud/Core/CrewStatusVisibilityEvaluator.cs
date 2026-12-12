using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Co-op oyuncu barları için görünürlük, kurtarma menzili, sağlıklı kompaktlaştırma ve sinüs nabzı ayarları.
/// </summary>
public readonly struct CrewVisibilityOptions
{
    public CrewVisibilityOptions()
        : this(maxDistance: CrewStatusVisibilityEvaluator.DefaultMaxDistance)
    {
    }

    public CrewVisibilityOptions(
        float maxDistance,
        float downedMaxDistance = CrewStatusVisibilityEvaluator.DefaultDownedMaxDistance,
        bool showDownedThroughWalls = true,
        float reticleConeDot = 0.985f,
        bool autoCompactWhenHealthy = true,
        float healthyThreshold = 0.92f,
        bool showLocalPlayerInThirdPerson = true,
        float nearScale = CrewStatusVisibilityEvaluator.DefaultNearScale,
        float farScale = CrewStatusVisibilityEvaluator.DefaultFarScale,
        float nearScaleDistance = CrewStatusVisibilityEvaluator.DefaultNearScaleDistance,
        float fadeStartRatio = CrewStatusVisibilityEvaluator.DefaultFadeStartRatio,
        float barMaxDistance = CrewStatusVisibilityEvaluator.DefaultBarMaxDistance)
    {
        MaxDistance = Math.Max(8f, maxDistance);
        BarMaxDistance = Math.Clamp(barMaxDistance, Math.Min(4f, MaxDistance), MaxDistance);
        DownedMaxDistance = Math.Max(MaxDistance, downedMaxDistance);
        ShowDownedThroughWalls = showDownedThroughWalls;
        ReticleConeDot = Math.Clamp(reticleConeDot, 0.70f, 0.9995f);
        AutoCompactWhenHealthy = autoCompactWhenHealthy;
        HealthyThreshold = Math.Clamp(healthyThreshold, 0.50f, 0.995f);
        ShowLocalPlayerInThirdPerson = showLocalPlayerInThirdPerson;
        NearScale = Math.Clamp(nearScale, 0.50f, 2.00f);
        FarScale = Math.Clamp(farScale, 0.20f, NearScale);
        NearScaleDistance = Math.Clamp(nearScaleDistance, 0.5f, MaxDistance * 0.5f);
        FadeStartRatio = Math.Clamp(fadeStartRatio, 0.20f, 0.95f);
    }

    public float MaxDistance { get; }
    public float BarMaxDistance { get; }
    public float DownedMaxDistance { get; }
    public bool ShowDownedThroughWalls { get; }
    public float ReticleConeDot { get; }
    public bool AutoCompactWhenHealthy { get; }
    public float HealthyThreshold { get; }
    public bool ShowLocalPlayerInThirdPerson { get; }
    public float NearScale { get; }
    public float FarScale { get; }
    public float NearScaleDistance { get; }
    public float FadeStartRatio { get; }

    public static CrewVisibilityOptions Default => new();
}

/// <summary>
/// Tek bir co-op oyuncusunun kare içi görünürlük değerlendirme girdisi.
/// </summary>
public readonly struct CrewCandidateInput
{
    public CrewCandidateInput(
        bool isLocalPlayer,
        bool isThirdPerson,
        bool hasSyncedTelemetry,
        float hpNormalized,
        float thirstNormalized,
        float hungerNormalized,
        float oxygenNormalized,
        CrewStatusFlags flags,
        float distanceSquared,
        float cameraForwardDot)
    {
        IsLocalPlayer = isLocalPlayer;
        IsThirdPerson = isThirdPerson;
        HasSyncedTelemetry = hasSyncedTelemetry;
        HpNormalized = hpNormalized;
        ThirstNormalized = thirstNormalized;
        HungerNormalized = hungerNormalized;
        OxygenNormalized = oxygenNormalized;
        Flags = flags;
        DistanceSquared = distanceSquared;
        CameraForwardDot = cameraForwardDot;
    }

    public bool IsLocalPlayer { get; }
    public bool IsThirdPerson { get; }
    public bool HasSyncedTelemetry { get; }
    public float HpNormalized { get; }
    public float ThirstNormalized { get; }
    public float HungerNormalized { get; }
    public float OxygenNormalized { get; }
    public CrewStatusFlags Flags { get; }
    public float DistanceSquared { get; }
    public float CameraForwardDot { get; }
}

/// <summary>
/// Görünürlük, ölçek, saydamlık, kurtarma modu ve bağlamsal satır karar çıktısı.
/// </summary>
public readonly struct CrewEvaluationResult
{
    public CrewEvaluationResult(
        bool isVisible,
        float priorityScore,
        float distanceScale,
        float distanceAlpha,
        float barsDistanceAlpha,
        bool isReticleTarget,
        bool bypassLineOfSight,
        bool isDownedRescueMode,
        bool shouldCompactSubBars,
        bool showBreathBar,
        bool hasCriticalBar,
        bool isHealthyIdle)
    {
        IsVisible = isVisible;
        PriorityScore = priorityScore;
        DistanceScale = distanceScale;
        DistanceAlpha = distanceAlpha;
        BarsDistanceAlpha = barsDistanceAlpha;
        IsReticleTarget = isReticleTarget;
        BypassLineOfSight = bypassLineOfSight;
        IsDownedRescueMode = isDownedRescueMode;
        ShouldCompactSubBars = shouldCompactSubBars;
        ShowBreathBar = showBreathBar;
        HasCriticalBar = hasCriticalBar;
        IsHealthyIdle = isHealthyIdle;
    }

    public static CrewEvaluationResult Hidden => new(false, 0f, 1f, 0f, 0f, false, false, false, false, false, false, false);

    public bool IsVisible { get; }
    public float PriorityScore { get; }
    public float DistanceScale { get; }
    public float DistanceAlpha { get; }
    public float BarsDistanceAlpha { get; }
    public bool IsReticleTarget { get; }
    public bool BypassLineOfSight { get; }
    public bool IsDownedRescueMode { get; }
    public bool ShouldCompactSubBars { get; }
    public bool ShowBreathBar { get; }
    public bool HasCriticalBar { get; }
    public bool IsHealthyIdle { get; }
}

/// <summary>
/// Vanilla Raft <c>Stat_WellBeing.WellBeingLimit = 0.15f</c> ve <c>UISlider_Stat</c> nabız eğrisiyle uyumlu
/// sıfır tahsisatlı ekip durum değerlendiricisi.
/// </summary>
public static class CrewStatusVisibilityEvaluator
{
    public const float WellBeingLimit = 0.15f;
    public const float BreathRevealThreshold = 0.98f;
    public const float MinForwardDot = 0.05f;

    public const float DefaultMaxDistance = 30f;
    public const float DefaultBarMaxDistance = 22f;
    public const float DefaultDownedMaxDistance = 95f;
    public const float DefaultNearScale = 1.00f;
    public const float DefaultFarScale = 0.46f;
    public const float DefaultNearScaleDistance = 3.5f;
    public const float DefaultFadeStartRatio = 0.35f;
    public const float BarFadeStartRatio = 0.68f;
    public const float FarSubBarCompactDistance = 13f;
    public const float PerspectiveScaleExponent = 1.40f;

    public const float DefaultBarOpacity = 0.72f;
    public const float DefaultIdleOpacityMultiplier = 0.58f;
    public const float DownedRescueOpacityFloor = 0.86f;

    public static CrewEvaluationResult Evaluate(in CrewCandidateInput input, in CrewVisibilityOptions options)
    {
        if (input.IsLocalPlayer && (!options.ShowLocalPlayerInThirdPerson || !input.IsThirdPerson))
        {
            return CrewEvaluationResult.Hidden;
        }

        if (float.IsNaN(input.CameraForwardDot) || input.CameraForwardDot <= MinForwardDot)
        {
            return CrewEvaluationResult.Hidden;
        }

        if (float.IsNaN(input.DistanceSquared) || input.DistanceSquared < 0f)
        {
            return CrewEvaluationResult.Hidden;
        }

        bool isDowned = (input.Flags & CrewStatusFlags.Dead) != 0;
        float effectiveMaxDist = isDowned ? options.DownedMaxDistance : options.MaxDistance;
        if (input.DistanceSquared > effectiveMaxDist * effectiveMaxDist)
        {
            return CrewEvaluationResult.Hidden;
        }

        float distance = MathF.Sqrt(input.DistanceSquared);
        float alpha = isDowned
            ? Math.Clamp(1.0f - (distance / Math.Max(1f, effectiveMaxDist)) * 0.18f, 0.80f, 1.0f)
            : ComputeDistanceAlpha(distance, effectiveMaxDist, options.FadeStartRatio);

        if (alpha <= 0.001f)
        {
            return CrewEvaluationResult.Hidden;
        }

        float scale = ComputeDistanceScale(
            distance,
            options.NearScaleDistance,
            effectiveMaxDist,
            options.NearScale,
            options.FarScale);

        float barsDistanceAlpha = isDowned
            ? 1f
            : ComputeDistanceAlpha(distance, options.BarMaxDistance, BarFadeStartRatio);

        bool inReticleCone = input.CameraForwardDot >= options.ReticleConeDot;
        bool isUnderwater = (input.Flags & CrewStatusFlags.Underwater) != 0;
        bool showBreathBar = input.HasSyncedTelemetry && !isDowned && (isUnderwater || input.OxygenNormalized < BreathRevealThreshold);

        bool hasCriticalBar = !isDowned && (
            input.HpNormalized < WellBeingLimit ||
            (input.HasSyncedTelemetry && (
                input.ThirstNormalized < WellBeingLimit ||
                input.HungerNormalized < WellBeingLimit ||
                input.OxygenNormalized < WellBeingLimit)));

        bool isSleeping = (input.Flags & CrewStatusFlags.Sleeping) != 0;
        bool allAboveHealthy =
            input.HpNormalized > options.HealthyThreshold &&
            (!input.HasSyncedTelemetry ||
             (input.ThirstNormalized > options.HealthyThreshold &&
              input.HungerNormalized > options.HealthyThreshold &&
              input.OxygenNormalized > options.HealthyThreshold));

        bool farCompactSubBars = distance > FarSubBarCompactDistance && !inReticleCone && !hasCriticalBar;

        bool shouldCompactSubBars =
            input.HasSyncedTelemetry &&
            !isDowned &&
            (farCompactSubBars ||
             (options.AutoCompactWhenHealthy &&
              !isSleeping &&
              !showBreathBar &&
              !inReticleCone &&
              allAboveHealthy));

        bool isHealthyIdle =
            !isDowned &&
            !inReticleCone &&
            !hasCriticalBar &&
            !showBreathBar &&
            allAboveHealthy;

        float priority = ComputePriorityScore(
            isDowned,
            hasCriticalBar,
            inReticleCone,
            input.CameraForwardDot,
            distance,
            effectiveMaxDist,
            input.IsLocalPlayer);

        return new CrewEvaluationResult(
            isVisible: true,
            priorityScore: priority,
            distanceScale: scale,
            distanceAlpha: alpha,
            barsDistanceAlpha: barsDistanceAlpha,
            isReticleTarget: inReticleCone,
            bypassLineOfSight: isDowned && options.ShowDownedThroughWalls,
            isDownedRescueMode: isDowned,
            shouldCompactSubBars: shouldCompactSubBars,
            showBreathBar: showBreathBar,
            hasCriticalBar: hasCriticalBar,
            isHealthyIdle: isHealthyIdle);
    }

    public static float ComputeTargetOpacity(
        in CrewEvaluationResult eval,
        float barOpacity,
        float idleOpacityMultiplier)
    {
        float clampedBar = Math.Clamp(barOpacity, 0.20f, 1.00f);
        float clampedIdle = Math.Clamp(idleOpacityMultiplier, 0.25f, 1.00f);

        if (eval.IsDownedRescueMode)
        {
            return MathF.Max(clampedBar, DownedRescueOpacityFloor);
        }

        if (eval.IsHealthyIdle)
        {
            return clampedBar * clampedIdle;
        }

        return clampedBar;
    }

    /// <summary>
    /// Vanilla <c>UISlider_Stat</c> sinüs nabzını üretir (<c>0.34 .. 1.0</c> aralığında okunaklı nabız).
    /// </summary>
    public static float EvaluateCriticalPulseAlpha(float timeSeconds, float frequency = 3.2f)
    {
        if (float.IsNaN(timeSeconds) || float.IsInfinity(timeSeconds))
        {
            return 1f;
        }

        float s = MathF.Sin(timeSeconds * frequency);
        float mapped01 = (s + 1f) * 0.5f;
        return 0.34f + mapped01 * 0.66f;
    }

    public static float ComputeDistanceAlpha(float distance, float maxDistance, float fadeStartRatio = DefaultFadeStartRatio)
    {
        if (float.IsNaN(distance) || float.IsNaN(maxDistance) || maxDistance <= 0.01f || distance >= maxDistance)
        {
            return 0f;
        }

        if (distance <= 0f)
        {
            return 1f;
        }

        float clampedRatio = Math.Clamp(fadeStartRatio, 0.1f, 0.98f);
        float fadeStart = maxDistance * clampedRatio;
        if (distance <= fadeStart)
        {
            return 1f;
        }

        float span = Math.Max(0.01f, maxDistance - fadeStart);
        float t = Math.Clamp((distance - fadeStart) / span, 0f, 1f);
        float smooth = t * t * (3f - 2f * t);
        return Math.Clamp(1f - smooth, 0f, 1f);
    }

    public static float ComputeDistanceScale(
        float distance,
        float nearDistance,
        float maxDistance,
        float nearScale,
        float farScale)
    {
        if (maxDistance <= nearDistance + 0.01f || distance <= nearDistance)
        {
            return nearScale;
        }

        if (distance >= maxDistance)
        {
            return farScale;
        }

        float t = Math.Clamp((distance - nearDistance) / (maxDistance - nearDistance), 0f, 1f);
        return farScale + (nearScale - farScale) * MathF.Pow(1f - t, PerspectiveScaleExponent);
    }

    public static float StepOcclusionVisibility(float currentVisibility, bool isOccluded, float deltaTime, float fadeSpeed = 9f)
    {
        float target = isOccluded ? 0f : 1f;
        if (float.IsNaN(deltaTime) || deltaTime <= 0f)
        {
            return Math.Clamp(currentVisibility, 0f, 1f);
        }

        float step = Math.Max(0.5f, fadeSpeed) * Math.Min(deltaTime, 0.25f);
        if (currentVisibility < target)
        {
            return Math.Min(target, currentVisibility + step);
        }

        if (currentVisibility > target)
        {
            return Math.Max(target, currentVisibility - step);
        }

        return target;
    }

    private static float ComputePriorityScore(
        bool isDowned,
        bool hasCriticalBar,
        bool inReticleCone,
        float cameraDot,
        float distance,
        float maxDistance,
        bool isLocalPlayer)
    {
        float score = 0f;
        if (isDowned)
        {
            score += 20000f;
        }

        if (hasCriticalBar)
        {
            score += 8000f;
        }

        if (inReticleCone)
        {
            score += 4000f + Math.Clamp(cameraDot, 0f, 1f) * 350f;
        }

        if (!isLocalPlayer)
        {
            score += 500f;
        }

        float proximity = 1f - Math.Clamp(distance / Math.Max(1f, maxDistance), 0f, 1f);
        score += proximity * 300f;
        return score;
    }
}
