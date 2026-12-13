using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Görünürlük, mesafe sönümü ve öncelik hesaplaması için salt-okunur ayar paketi.
/// </summary>
public readonly struct MobVisibilityOptions
{
    public MobVisibilityOptions()
        : this(maxDistance: 32f)
    {
    }

    public MobVisibilityOptions(
        float maxDistance,
        float bossMaxDistance = 48f,
        float aggroShowRadius = 16f,
        float combatHoldSeconds = 8f,
        float reticleConeDot = 0.985f,
        float domesticAimMaxDistance = 10f,
        bool hideFullHpDomestic = true,
        bool showDomesticOnAim = true,
        bool showWoundedHostiles = true,
        bool alwaysShowHostilesInRange = false,
        float nearScale = 1.05f,
        float farScale = 0.74f,
        float nearScaleDistance = 4.5f,
        float fadeStartRatio = 0.68f,
        bool showStarvingDomesticAlert = true,
        MobScaleCurveMode scaleCurveMode = MobScaleCurveMode.Perspective3D,
        float perspectiveReferenceDistance = 2.6f,
        float perspectiveSoftOffset = 1.15f,
        float perspectiveExponent = 0.88f,
        float perspectiveCloseScale = 1.08f,
        float perspectiveMaxCloseScale = 1.42f,
        float perspectiveFarMinScale = 0.28f,
        bool enableFovCompensation = true,
        float uiScaleMultiplier = 1.0f)
    {
        MaxDistance = Math.Max(4f, maxDistance);
        BossMaxDistance = Math.Max(MaxDistance, bossMaxDistance);
        AggroShowRadius = Math.Clamp(aggroShowRadius, 1f, MaxDistance);
        CombatHoldSeconds = Math.Max(0.5f, combatHoldSeconds);
        ReticleConeDot = Math.Clamp(reticleConeDot, 0.70f, 0.9995f);
        DomesticAimMaxDistance = Math.Clamp(domesticAimMaxDistance, 2f, MaxDistance);
        HideFullHpDomestic = hideFullHpDomestic;
        ShowDomesticOnAim = showDomesticOnAim;
        ShowWoundedHostiles = showWoundedHostiles;
        AlwaysShowHostilesInRange = alwaysShowHostilesInRange;
        NearScale = Math.Clamp(nearScale, 0.5f, 2.0f);
        FarScale = Math.Clamp(farScale, 0.35f, NearScale);
        NearScaleDistance = Math.Clamp(nearScaleDistance, 0.5f, MaxDistance * 0.5f);
        FadeStartRatio = Math.Clamp(fadeStartRatio, 0.25f, 0.95f);
        ShowStarvingDomesticAlert = showStarvingDomesticAlert;

        ScaleCurveMode = scaleCurveMode;
        PerspectiveReferenceDistance = Math.Clamp(perspectiveReferenceDistance, 0.5f, 15.0f);
        PerspectiveSoftOffset = Math.Clamp(perspectiveSoftOffset, 0.15f, 6.0f);
        PerspectiveExponent = Math.Clamp(perspectiveExponent, 0.30f, 1.50f);
        PerspectiveCloseScale = Math.Clamp(perspectiveCloseScale, 0.50f, 2.00f);
        PerspectiveMaxCloseScale = Math.Clamp(perspectiveMaxCloseScale, PerspectiveCloseScale, 2.50f);
        PerspectiveFarMinScale = Math.Clamp(perspectiveFarMinScale, 0.15f, PerspectiveCloseScale);
        EnableFovCompensation = enableFovCompensation;
        UiScaleMultiplier = Math.Clamp(uiScaleMultiplier, 0.65f, 1.75f);
    }

    public float MaxDistance { get; }

    public float BossMaxDistance { get; }

    public float AggroShowRadius { get; }

    public float CombatHoldSeconds { get; }

    public float ReticleConeDot { get; }

    public float DomesticAimMaxDistance { get; }

    public bool HideFullHpDomestic { get; }

    public bool ShowDomesticOnAim { get; }

    public bool ShowWoundedHostiles { get; }

    public bool AlwaysShowHostilesInRange { get; }

    public float NearScale { get; }

    public float FarScale { get; }

    public float NearScaleDistance { get; }

    public float FadeStartRatio { get; }

    public bool ShowStarvingDomesticAlert { get; }

    public MobScaleCurveMode ScaleCurveMode { get; }

    public float PerspectiveReferenceDistance { get; }

    public float PerspectiveSoftOffset { get; }

    public float PerspectiveExponent { get; }

    public float PerspectiveCloseScale { get; }

    public float PerspectiveMaxCloseScale { get; }

    public float PerspectiveFarMinScale { get; }

    public bool EnableFovCompensation { get; }

    public float UiScaleMultiplier { get; }

    public static MobVisibilityOptions Default => new();
}

/// <summary>
/// Tek bir yaratığın görünürlük değerlendirme girdisi (heap tahsisatsız değer tipi).
/// </summary>
public readonly struct MobCandidateInput
{
    public MobCandidateInput(
        MobCategory category,
        float currentHp,
        float maxHp,
        float distanceSquared,
        float cameraForwardDot,
        float secondsSinceLastDamaged,
        bool isInvulnerable = false,
        bool isCarriedByLocalPlayer = false,
        int speciesCode = CreatureCatalog.UnknownSpeciesCode,
        MobDynamicTrait traits = MobDynamicTrait.None,
        bool isTamedDomestic = true,
        bool isDeathLingering = false,
        float deathLingerNormalized = 1f,
        float cameraVerticalFovDegrees = 60f)
    {
        Category = category;
        CurrentHp = currentHp;
        MaxHp = maxHp;
        DistanceSquared = distanceSquared;
        CameraForwardDot = cameraForwardDot;
        SecondsSinceLastDamaged = secondsSinceLastDamaged;
        IsInvulnerable = isInvulnerable;
        IsCarriedByLocalPlayer = isCarriedByLocalPlayer;
        SpeciesCode = speciesCode;
        Traits = traits;
        IsTamedDomestic = isTamedDomestic;
        IsDeathLingering = isDeathLingering;
        DeathLingerNormalized = deathLingerNormalized;
        CameraVerticalFovDegrees = cameraVerticalFovDegrees;
    }

    public MobCategory Category { get; }

    public float CurrentHp { get; }

    public float MaxHp { get; }

    public float DistanceSquared { get; }

    public float CameraForwardDot { get; }

    public float SecondsSinceLastDamaged { get; }

    public bool IsInvulnerable { get; }

    public bool IsCarriedByLocalPlayer { get; }

    public int SpeciesCode { get; }

    public MobDynamicTrait Traits { get; }

    public bool IsTamedDomestic { get; }

    public bool IsDeathLingering { get; }

    public float DeathLingerNormalized { get; }

    public float CameraVerticalFovDegrees { get; }
}

/// <summary>
/// Görünürlük, havuz öncelik puanı, mesafe ölçeği ve alfa saydamlık çıktısı.
/// </summary>
public readonly struct MobEvaluationResult
{
    public MobEvaluationResult(
        bool isVisible,
        float priorityScore,
        float distanceScale,
        float distanceAlpha,
        bool isReticleTarget,
        bool bypassBlockOcclusion = false,
        MobDetailLod detailLod = MobDetailLod.ClosePrecision)
    {
        IsVisible = isVisible;
        PriorityScore = priorityScore;
        DistanceScale = distanceScale;
        DistanceAlpha = distanceAlpha;
        IsReticleTarget = isReticleTarget;
        BypassBlockOcclusion = bypassBlockOcclusion;
        DetailLod = detailLod;
    }

    public static MobEvaluationResult Hidden => new(false, 0f, 1f, 0f, false, false, MobDetailLod.FarSilhouette);

    public bool IsVisible { get; }

    public float PriorityScore { get; }

    public float DistanceScale { get; }

    public float DistanceAlpha { get; }

    public bool IsReticleTarget { get; }

    public bool BypassBlockOcclusion { get; }

    public MobDetailLod DetailLod { get; }
}

/// <summary>
/// Sıfır tahsisatlı, 21 yaratık türüne özel görünürlük kapısı, öncelik sıralayıcı ve mesafe/engel saydamlık eğrisi hesaplayıcısı.
/// </summary>
public static class MobVisibilityEvaluator
{
    public const float MinForwardDot = 0.05f;
    public const float ReferenceVerticalFovDegrees = 60f;
    public const float CloseLodMinScale = 0.76f;
    public const float MidLodMinScale = 0.46f;
    private const float WoundedEpsilon = 0.01f;

    public static MobEvaluationResult Evaluate(in MobCandidateInput input, in MobVisibilityOptions options)
    {
        if (input.Category == MobCategory.Excluded || input.IsCarriedByLocalPlayer)
        {
            return MobEvaluationResult.Hidden;
        }

        if (float.IsNaN(input.CurrentHp) || float.IsNaN(input.MaxHp) || input.MaxHp <= 0f)
        {
            return MobEvaluationResult.Hidden;
        }

        bool isLingeringDeath = input.IsDeathLingering && input.DeathLingerNormalized > 0.01f;
        if (input.CurrentHp <= 0f && !isLingeringDeath)
        {
            return MobEvaluationResult.Hidden;
        }

        // Boss veya kalkan durumundaki (Buz Böceği) yaratıklar hariç ölümsüz ortam varlıkları bar göstermez
        bool hasArmoredTrait = (input.Traits & MobDynamicTrait.ArmoredShell) != 0;
        if (input.IsInvulnerable && input.Category != MobCategory.Boss && !hasArmoredTrait)
        {
            return MobEvaluationResult.Hidden;
        }

        if (float.IsNaN(input.CameraForwardDot) || input.CameraForwardDot <= MinForwardDot)
        {
            return MobEvaluationResult.Hidden;
        }

        if (float.IsNaN(input.DistanceSquared) || input.DistanceSquared < 0f)
        {
            return MobEvaluationResult.Hidden;
        }

        SpeciesBehaviorProfile profile = SpeciesProfileCatalog.Resolve(input.SpeciesCode);

        float baseMaxDist = input.Category == MobCategory.Boss
            ? options.BossMaxDistance
            : options.MaxDistance;
        float effectiveMaxDist = input.Category == MobCategory.Boss
            ? MathF.Max(baseMaxDist, baseMaxDist * profile.RangeMultiplier)
            : baseMaxDist * profile.RangeMultiplier;

        float maxDistSqr = effectiveMaxDist * effectiveMaxDist;
        if (input.DistanceSquared > maxDistSqr)
        {
            return MobEvaluationResult.Hidden;
        }

        bool isWounded = input.CurrentHp < (input.MaxHp - WoundedEpsilon);
        bool recentlyDamaged = !float.IsNaN(input.SecondsSinceLastDamaged) &&
                               input.SecondsSinceLastDamaged >= 0f &&
                               input.SecondsSinceLastDamaged <= options.CombatHoldSeconds;
        bool inReticleCone = input.CameraForwardDot >= options.ReticleConeDot;
        bool isBitingRaft = (input.Traits & MobDynamicTrait.BitingRaft) != 0;
        bool isCropRaider = (input.Traits & MobDynamicTrait.CropRaider) != 0;
        bool isAggressive = (input.Traits & MobDynamicTrait.AggressiveTarget) != 0;
        bool isPeacefulNesting = (input.Traits & MobDynamicTrait.PeacefulNesting) != 0;
        bool isStarvingPet = (input.Traits & MobDynamicTrait.StarvingPet) != 0;

        switch (input.Category)
        {
            case MobCategory.Domestic:
            {
                if (!isLingeringDeath && options.HideFullHpDomestic && !isWounded && !recentlyDamaged)
                {
                    // Saldaki evcil hayvan açlıktan kuruyorsa nazik bakım uyarısıyla görünür
                    bool starvingAlert = input.IsTamedDomestic &&
                                         options.ShowStarvingDomesticAlert &&
                                         isStarvingPet &&
                                         input.DistanceSquared <= (14f * 14f);

                    // Adadaki vahşi (!IsTamed) hayvanlarda Ağ Atar menzili (24m) için genişletilmiş nişan incelemesi
                    float effectiveAimDist = input.IsTamedDomestic
                        ? options.DomesticAimMaxDistance
                        : MathF.Max(options.DomesticAimMaxDistance, SpeciesProfileCatalog.WildDomesticAimMinDistance);
                    float aimDistSqr = effectiveAimDist * effectiveAimDist;
                    bool aimedClose = options.ShowDomesticOnAim &&
                                      inReticleCone &&
                                      input.DistanceSquared <= aimDistSqr;

                    if (!aimedClose && !starvingAlert)
                    {
                        return MobEvaluationResult.Hidden;
                    }
                }

                break;
            }

            case MobCategory.Hostile:
            {
                if (!isLingeringDeath)
                {
                    float speciesAggroRadius = options.AggroShowRadius * profile.PassiveAggroRadiusMultiplier;
                    float aggroSqr = speciesAggroRadius * speciesAggroRadius;
                    // Yuvasında sakin yatan martı (PeacefulNesting) yalnızca nişan veya hasar alındığında görünür
                    bool inAggroRadius = !isPeacefulNesting && input.DistanceSquared <= aggroSqr;
                    bool activeThreatState = isBitingRaft || isCropRaider || isAggressive;
                    bool passesGate = options.AlwaysShowHostilesInRange ||
                                      recentlyDamaged ||
                                      inReticleCone ||
                                      activeThreatState ||
                                      inAggroRadius ||
                                      (options.ShowWoundedHostiles && isWounded);
                    if (!passesGate)
                    {
                        return MobEvaluationResult.Hidden;
                    }
                }

                break;
            }

            case MobCategory.Boss:
                break;

            default:
                return MobEvaluationResult.Hidden;
        }

        float distance = MathF.Sqrt(input.DistanceSquared);
        float alpha = ComputeDistanceAlpha(distance, effectiveMaxDist, options.FadeStartRatio);
        if (isLingeringDeath)
        {
            alpha *= Math.Clamp(input.DeathLingerNormalized, 0f, 1f);
        }

        if (alpha <= 0.001f)
        {
            return MobEvaluationResult.Hidden;
        }

        float scale;
        if (options.ScaleCurveMode == MobScaleCurveMode.Perspective3D)
        {
            scale = ComputePerspectiveDistanceScale(
                distance,
                in options,
                input.CameraVerticalFovDegrees,
                profile.BodyScaleFactor);

            if (input.Category == MobCategory.Boss)
            {
                scale *= 1.05f;
            }
            else if (inReticleCone)
            {
                scale *= 1.035f;
            }
        }
        else
        {
            scale = ComputeDistanceScale(
                distance,
                options.NearScaleDistance,
                effectiveMaxDist,
                options.NearScale,
                options.FarScale);

            if (input.Category == MobCategory.Boss)
            {
                scale *= 1.12f;
            }
            else if (inReticleCone)
            {
                scale *= 1.035f;
            }
        }

        MobDetailLod detailLod = ResolveDetailLod(scale, inReticleCone);

        float priority = ComputePriorityScore(
            input.Category,
            distance,
            effectiveMaxDist,
            inReticleCone,
            input.CameraForwardDot,
            recentlyDamaged,
            input.SecondsSinceLastDamaged,
            options.CombatHoldSeconds,
            isWounded,
            input.Traits);

        bool bypassBlockOcclusion = profile.BypassBlockOcclusionWhenAttackingRaft && isBitingRaft;

        return new MobEvaluationResult(
            isVisible: true,
            priorityScore: priority,
            distanceScale: scale,
            distanceAlpha: alpha,
            isReticleTarget: inReticleCone,
            bypassBlockOcclusion: bypassBlockOcclusion,
            detailLod: detailLod);
    }

    public static float EvaluateCriticalPulse(float timeSeconds, float frequency = 4.2f)
    {
        if (float.IsNaN(timeSeconds) || float.IsInfinity(timeSeconds))
        {
            return 1f;
        }

        float mapped01 = (MathF.Sin(timeSeconds * frequency) + 1f) * 0.5f;
        return 0.68f + mapped01 * 0.32f;
    }

    public static float ComputeDistanceAlpha(float distance, float maxDistance, float fadeStartRatio = 0.68f)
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
        // Smoothstep: 1 - (3t^2 - 2t^3)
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
        return nearScale + (farScale - nearScale) * t;
    }

    /// <summary>
    /// Kamera dikey görüş açısı (FOV) değiştiğinde barın 3B cisimlerle orantılı kalması için referans 60° FOV telafisi üretir.
    /// </summary>
    public static float ComputeFovCompensationFactor(float cameraVerticalFovDegrees, bool enableFovCompensation = true)
    {
        if (!enableFovCompensation ||
            float.IsNaN(cameraVerticalFovDegrees) ||
            float.IsInfinity(cameraVerticalFovDegrees) ||
            cameraVerticalFovDegrees <= 0f)
        {
            return 1f;
        }

        const float DegToRad = MathF.PI / 180f;
        float clampedFov = Math.Clamp(cameraVerticalFovDegrees, 35f, 120f);
        float refTan = MathF.Tan(ReferenceVerticalFovDegrees * 0.5f * DegToRad);
        float curTan = MathF.Tan(clampedFov * 0.5f * DegToRad);
        return curTan > 0.0001f ? Math.Clamp(refTan / curTan, 0.55f, 1.45f) : 1f;
    }

    /// <summary>
    /// Gerçek 3B iğne-deliği (pinhole) hiperbolik perspektif ölçeklemesi: yakında 3B Raft blokları/yaratıklarıyla
    /// uyumlu biçimde büyür, uzaklaştıkça doğal ve kesintisiz biçimde küçülür.
    /// </summary>
    public static float ComputePerspectiveDistanceScale(
        float distance,
        in MobVisibilityOptions options,
        float cameraVerticalFovDegrees = ReferenceVerticalFovDegrees,
        float speciesBodyScale = 1.0f)
    {
        float safeDist = float.IsNaN(distance) || float.IsInfinity(distance)
            ? options.PerspectiveReferenceDistance
            : MathF.Max(0.35f, distance);

        float fovFactor = ComputeFovCompensationFactor(cameraVerticalFovDegrees, options.EnableFovCompensation);
        float bodyScale = float.IsNaN(speciesBodyScale) || float.IsInfinity(speciesBodyScale)
            ? 1.0f
            : Math.Clamp(speciesBodyScale, 0.70f, 1.40f);

        float numerator = options.PerspectiveReferenceDistance + options.PerspectiveSoftOffset;
        float denominator = safeDist + options.PerspectiveSoftOffset;
        float ratio = denominator > 0.0001f ? (numerator / denominator) : 1f;

        float rawScale = options.PerspectiveCloseScale *
                         MathF.Pow(ratio, options.PerspectiveExponent) *
                         fovFactor *
                         bodyScale;

        float clamped = Math.Clamp(rawScale, options.PerspectiveFarMinScale, options.PerspectiveMaxCloseScale);
        return clamped * options.UiScaleMultiplier;
    }

    /// <summary>
    /// Mesafe ölçeği ve nişangâh odaklanmasına göre 3 kademeli ayrıntı düzeyini (<see cref="MobDetailLod"/>) belirler.
    /// </summary>
    public static MobDetailLod ResolveDetailLod(float distanceScale, bool isReticleTarget)
    {
        if (isReticleTarget || distanceScale >= CloseLodMinScale)
        {
            return MobDetailLod.ClosePrecision;
        }

        if (distanceScale >= MidLodMinScale)
        {
            return MobDetailLod.MidTactical;
        }

        return MobDetailLod.FarSilhouette;
    }

    /// <summary>
    /// Dağ/duvar arkası görüş hattı (LoS) geçişlerini keskin aç-kapa yerine yumuşakça sönümler.
    /// </summary>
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
        MobCategory category,
        float distance,
        float maxDistance,
        bool inReticleCone,
        float cameraDot,
        bool recentlyDamaged,
        float secondsSinceDamaged,
        float combatHoldSeconds,
        bool isWounded,
        MobDynamicTrait traits)
    {
        // Katı hiyerarşi: Boss > Nişangâh Hedefi > Son Hasar Alan > Salı Isıran / Ekin Gagalayan > En Yakın Saldırgan > Evcil
        float score = 0f;

        if (category == MobCategory.Boss)
        {
            score += 16000f;
        }

        if (inReticleCone)
        {
            score += 8000f + Math.Clamp(cameraDot, 0f, 1f) * 400f;
        }

        if (recentlyDamaged)
        {
            float recency = 1f - Math.Clamp(secondsSinceDamaged / Math.Max(0.1f, combatHoldSeconds), 0f, 1f);
            score += 4000f + recency * 500f;
        }

        if ((traits & MobDynamicTrait.BitingRaft) != 0)
        {
            score += 2200f;
        }
        else if ((traits & (MobDynamicTrait.CropRaider | MobDynamicTrait.AggressiveTarget)) != 0)
        {
            score += 900f;
        }

        if (category == MobCategory.Hostile)
        {
            score += 1500f;
            if (isWounded && !recentlyDamaged)
            {
                score += 500f;
            }
        }
        else if (category == MobCategory.Domestic)
        {
            score += 100f;
            if (isWounded && !recentlyDamaged)
            {
                score += 250f;
            }

            if ((traits & MobDynamicTrait.StarvingPet) != 0)
            {
                score += 180f;
            }
        }

        float proximity = 1f - Math.Clamp(distance / Math.Max(1f, maxDistance), 0f, 1f);
        score += proximity * 300f;

        return score;
    }
}
