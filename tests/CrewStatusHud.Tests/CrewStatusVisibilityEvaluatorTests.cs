using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewStatusVisibilityEvaluatorTests
{
    [Fact]
    public void LocalPlayer_HiddenInFirstPerson_VisibleInThirdPersonWhenEnabled()
    {
        var opts = CrewVisibilityOptions.Default;

        var firstPerson = new CrewCandidateInput(
            isLocalPlayer: true,
            isThirdPerson: false,
            hasSyncedTelemetry: true,
            hpNormalized: 0.9f,
            thirstNormalized: 0.9f,
            hungerNormalized: 0.9f,
            oxygenNormalized: 1f,
            flags: CrewStatusFlags.None,
            distanceSquared: 4f,
            cameraForwardDot: 0.99f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in firstPerson, in opts).IsVisible);

        var thirdPerson = new CrewCandidateInput(
            isLocalPlayer: true,
            isThirdPerson: true,
            hasSyncedTelemetry: true,
            hpNormalized: 0.9f,
            thirstNormalized: 0.9f,
            hungerNormalized: 0.9f,
            oxygenNormalized: 1f,
            flags: CrewStatusFlags.None,
            distanceSquared: 4f,
            cameraForwardDot: 0.99f);
        Assert.True(CrewStatusVisibilityEvaluator.Evaluate(in thirdPerson, in opts).IsVisible);

        var disabledOpts = new CrewVisibilityOptions(maxDistance: 56f, showLocalPlayerInThirdPerson: false);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in thirdPerson, in disabledOpts).IsVisible);
    }

    [Fact]
    public void DownedPlayer_VisibleUpTo95mAndBypassesWallsWithTopPriority()
    {
        var opts = CrewVisibilityOptions.Default;

        var farLiving = new CrewCandidateInput(
            false, false, true, 0.8f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.None, distanceSquared: 35f * 35f, cameraForwardDot: 0.90f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in farLiving, in opts).IsVisible);

        var farDowned = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, distanceSquared: 85f * 85f, cameraForwardDot: 0.90f);
        CrewEvaluationResult downedRes = CrewStatusVisibilityEvaluator.Evaluate(in farDowned, in opts);
        Assert.True(downedRes.IsVisible);
        Assert.True(downedRes.IsDownedRescueMode);
        Assert.True(downedRes.BypassLineOfSight);
        Assert.True(downedRes.DistanceAlpha >= 0.80f);
        Assert.Equal(1.0f, downedRes.BarsDistanceAlpha, 3);

        var beyondDowned = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, distanceSquared: 100f * 100f, cameraForwardDot: 0.90f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in beyondDowned, in opts).IsVisible);

        var closeLiving = new CrewCandidateInput(
            false, false, true, 0.95f, 0.95f, 0.95f, 1f,
            CrewStatusFlags.None, distanceSquared: 9f, cameraForwardDot: 0.995f);
        CrewEvaluationResult closeRes = CrewStatusVisibilityEvaluator.Evaluate(in closeLiving, in opts);
        Assert.True(downedRes.PriorityScore > closeRes.PriorityScore);
    }

    [Fact]
    public void AutoCompactWhenHealthy_CompactsAbove92PercentUnlessAimedOrDamaged()
    {
        var opts = CrewVisibilityOptions.Default;

        var healthyOffReticle = new CrewCandidateInput(
            false, false, true, 0.96f, 0.95f, 0.94f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.85f);
        CrewEvaluationResult resHealthy = CrewStatusVisibilityEvaluator.Evaluate(in healthyOffReticle, in opts);
        Assert.True(resHealthy.IsVisible);
        Assert.True(resHealthy.ShouldCompactSubBars);

        // Nişangâh üstündeyken alt barlar genişlemeli
        var healthyOnReticle = new CrewCandidateInput(
            false, false, true, 0.96f, 0.95f, 0.94f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.995f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in healthyOnReticle, in opts).ShouldCompactSubBars);

        // Açlık %92 veya altına indiğinde alt barlar genişlemeli
        var hungry = new CrewCandidateInput(
            false, false, true, 0.98f, 0.98f, 0.90f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.85f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in hungry, in opts).ShouldCompactSubBars);
    }

    [Fact]
    public void BreathBarAndCriticalPulse_FollowExactThresholds()
    {
        var opts = CrewVisibilityOptions.Default;

        // Oksijen < 0.98 veya Underwater iken nefes barı açılır
        var lowBreath = new CrewCandidateInput(
            false, false, true, 0.99f, 0.99f, 0.99f, 0.96f,
            CrewStatusFlags.None, distanceSquared: 16f, cameraForwardDot: 0.85f);
        CrewEvaluationResult breathRes = CrewStatusVisibilityEvaluator.Evaluate(in lowBreath, in opts);
        Assert.True(breathRes.ShowBreathBar);
        Assert.False(breathRes.ShouldCompactSubBars);
        Assert.False(breathRes.HasCriticalBar);

        // %15 (WellBeingLimit = 0.15f) altında kritik nabız tetiklenmeli
        var criticalHunger = new CrewCandidateInput(
            false, false, true, 0.95f, 0.80f, 0.12f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 16f, cameraForwardDot: 0.85f);
        Assert.True(CrewStatusVisibilityEvaluator.Evaluate(in criticalHunger, in opts).HasCriticalBar);

        // Modsuz arkadaşta sahte nefes/kritik açlık gösterilmemeli
        var modless = new CrewCandidateInput(
            false, false, hasSyncedTelemetry: false, 0.95f, 0.10f, 0.10f, 0.50f,
            CrewStatusFlags.Underwater, distanceSquared: 16f, cameraForwardDot: 0.85f);
        CrewEvaluationResult modlessRes = CrewStatusVisibilityEvaluator.Evaluate(in modless, in opts);
        Assert.False(modlessRes.ShowBreathBar);
        Assert.False(modlessRes.HasCriticalBar);
        Assert.False(modlessRes.ShouldCompactSubBars);

        for (float t = 0f; t < 10f; t += 0.37f)
        {
            float pulse = CrewStatusVisibilityEvaluator.EvaluateCriticalPulseAlpha(t);
            Assert.InRange(pulse, 0.34f, 1.0f);
        }

        Assert.Equal(1.0f, CrewStatusVisibilityEvaluator.EvaluateCriticalPulseAlpha(float.NaN));
    }

    [Fact]
    public void OcclusionVisibility_StepsSmoothlyWithinBounds()
    {
        float v = 1f;
        v = CrewStatusVisibilityEvaluator.StepOcclusionVisibility(v, isOccluded: true, deltaTime: 0.05f, fadeSpeed: 10f);
        Assert.Equal(0.5f, v, 3);
        v = CrewStatusVisibilityEvaluator.StepOcclusionVisibility(v, isOccluded: true, deltaTime: 1.0f, fadeSpeed: 10f);
        Assert.Equal(0f, v, 3);
        v = CrewStatusVisibilityEvaluator.StepOcclusionVisibility(v, isOccluded: false, deltaTime: 0.05f, fadeSpeed: 10f);
        Assert.Equal(0.5f, v, 3);
    }

    [Fact]
    public void BehindCamera_HiddenEvenWhenDowned_AndSleepingDisablesCompactMode()
    {
        var opts = CrewVisibilityOptions.Default;
        var behind = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, distanceSquared: 25f, cameraForwardDot: -0.2f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in behind, in opts).IsVisible);

        var sleepingHealthy = new CrewCandidateInput(
            false, false, true, 0.99f, 0.99f, 0.99f, 1.0f,
            CrewStatusFlags.Sleeping, distanceSquared: 16f, cameraForwardDot: 0.80f);
        CrewEvaluationResult sleepRes = CrewStatusVisibilityEvaluator.Evaluate(in sleepingHealthy, in opts);
        Assert.True(sleepRes.IsVisible);
        Assert.False(sleepRes.ShouldCompactSubBars);

        var noCompactOpts = new CrewVisibilityOptions(maxDistance: 30f, autoCompactWhenHealthy: false);
        var awakeHealthy = new CrewCandidateInput(
            false, false, true, 0.99f, 0.99f, 0.99f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 16f, cameraForwardDot: 0.80f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in awakeHealthy, in noCompactOpts).ShouldCompactSubBars);
    }

    [Fact]
    public void PerspectiveDistanceScale_FollowsNonLinearCurveFrom3Point5To30Meters()
    {
        var opts = CrewVisibilityOptions.Default;
        Assert.Equal(30f, opts.MaxDistance, 3);
        Assert.Equal(22f, opts.BarMaxDistance, 3);
        Assert.Equal(95f, opts.DownedMaxDistance, 3);
        Assert.Equal(1.00f, opts.NearScale, 3);
        Assert.Equal(0.46f, opts.FarScale, 3);
        Assert.Equal(3.5f, opts.NearScaleDistance, 3);
        Assert.Equal(0.35f, opts.FadeStartRatio, 3);

        float sNear = CrewStatusVisibilityEvaluator.ComputeDistanceScale(3.5f, opts.NearScaleDistance, opts.MaxDistance, opts.NearScale, opts.FarScale);
        float sMid = CrewStatusVisibilityEvaluator.ComputeDistanceScale(16.75f, opts.NearScaleDistance, opts.MaxDistance, opts.NearScale, opts.FarScale);
        float sBarMax = CrewStatusVisibilityEvaluator.ComputeDistanceScale(22f, opts.NearScaleDistance, opts.MaxDistance, opts.NearScale, opts.FarScale);
        float sFar = CrewStatusVisibilityEvaluator.ComputeDistanceScale(30f, opts.NearScaleDistance, opts.MaxDistance, opts.NearScale, opts.FarScale);

        Assert.Equal(1.00f, sNear, 3);
        Assert.Equal(0.46f, sFar, 3);
        Assert.True(sNear > sMid && sMid > sBarMax && sBarMax > sFar);

        // Perspektif üssü 1.40 nedeniyle orta mesafe ölçeği doğrusal ortalamadan (0.73) daha küçük olmalı
        float linearMid = (opts.NearScale + opts.FarScale) * 0.5f;
        Assert.True(sMid < linearMid);
        float expectedMid = 0.46f + (1.00f - 0.46f) * MathF.Pow(0.5f, 1.40f);
        Assert.Equal(expectedMid, sMid, 3);
    }

    [Fact]
    public void BarMaxDistanceFadeOut_AndEarlySubBarCompactingBeyond13m_WorkSmoothly()
    {
        var opts = CrewVisibilityOptions.Default;

        // 12m'de hasarlı arkadaş: barlar tam görünür (1.0) ve alt barlar açık
        var midDamaged = new CrewCandidateInput(
            false, false, true, 0.70f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 12f * 12f, cameraForwardDot: 0.85f);
        CrewEvaluationResult res12 = CrewStatusVisibilityEvaluator.Evaluate(in midDamaged, in opts);
        Assert.Equal(1.0f, res12.BarsDistanceAlpha, 3);
        Assert.False(res12.ShouldCompactSubBars);

        // 14m'de (>13m) nişangâh dışı ve kritik olmayan arkadaş: alt barlar erken kompaktlaşır
        var far14 = new CrewCandidateInput(
            false, false, true, 0.70f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 14f * 14f, cameraForwardDot: 0.85f);
        CrewEvaluationResult res14 = CrewStatusVisibilityEvaluator.Evaluate(in far14, in opts);
        Assert.True(res14.ShouldCompactSubBars);
        Assert.Equal(1.0f, res14.BarsDistanceAlpha, 3);

        // 14m'de nişangâha alındığında veya kritik olduğunda alt barlar açık kalır
        var far14Aimed = new CrewCandidateInput(
            false, false, true, 0.70f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 14f * 14f, cameraForwardDot: 0.995f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in far14Aimed, in opts).ShouldCompactSubBars);

        var far14Critical = new CrewCandidateInput(
            false, false, true, 0.10f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 14f * 14f, cameraForwardDot: 0.85f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in far14Critical, in opts).ShouldCompactSubBars);

        // 18.5m (~15m..22m arası): barlar kısmen sönümlenmiş olmalı
        var midFade = new CrewCandidateInput(
            false, false, true, 0.70f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 18.5f * 18.5f, cameraForwardDot: 0.85f);
        CrewEvaluationResult res185 = CrewStatusVisibilityEvaluator.Evaluate(in midFade, in opts);
        Assert.InRange(res185.BarsDistanceAlpha, 0.05f, 0.95f);

        // 23m (> BarMaxDistance=22m, < MaxDistance=30m): widget/isim görünür, barlar tamamen 0!
        var beyondBars = new CrewCandidateInput(
            false, false, true, 0.70f, 0.70f, 0.70f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 23f * 23f, cameraForwardDot: 0.90f);
        CrewEvaluationResult res23 = CrewStatusVisibilityEvaluator.Evaluate(in beyondBars, in opts);
        Assert.True(res23.IsVisible);
        Assert.True(res23.DistanceAlpha > 0f);
        Assert.Equal(0f, res23.BarsDistanceAlpha, 4);
    }

    [Fact]
    public void ContextualOpacity_DistinguishesSoftIdleFocusedDamagedAndDownedRescue()
    {
        var opts = CrewVisibilityOptions.Default;
        float barOpacity = CrewStatusVisibilityEvaluator.DefaultBarOpacity;
        float idleMul = CrewStatusVisibilityEvaluator.DefaultIdleOpacityMultiplier;
        Assert.Equal(0.72f, barOpacity, 3);
        Assert.Equal(0.58f, idleMul, 3);

        // Sağlıklı ve nişangâh dışı -> ~0.42 sakin yumuşaklık
        var idleHealthy = new CrewCandidateInput(
            false, false, true, 0.98f, 0.98f, 0.98f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.80f);
        CrewEvaluationResult idleRes = CrewStatusVisibilityEvaluator.Evaluate(in idleHealthy, in opts);
        Assert.True(idleRes.IsHealthyIdle);
        Assert.Equal(0.72f * 0.58f, CrewStatusVisibilityEvaluator.ComputeTargetOpacity(in idleRes, barOpacity, idleMul), 4);

        // Nişangâh üstünde -> 0.72 odak tavanı
        var aimedHealthy = new CrewCandidateInput(
            false, false, true, 0.98f, 0.98f, 0.98f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.995f);
        CrewEvaluationResult aimedRes = CrewStatusVisibilityEvaluator.Evaluate(in aimedHealthy, in opts);
        Assert.False(aimedRes.IsHealthyIdle);
        Assert.Equal(0.72f, CrewStatusVisibilityEvaluator.ComputeTargetOpacity(in aimedRes, barOpacity, idleMul), 4);

        // Hasarlı -> 0.72 odak tavanı
        var damaged = new CrewCandidateInput(
            false, false, true, 0.75f, 0.98f, 0.98f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 25f, cameraForwardDot: 0.80f);
        CrewEvaluationResult dmgRes = CrewStatusVisibilityEvaluator.Evaluate(in damaged, in opts);
        Assert.False(dmgRes.IsHealthyIdle);
        Assert.Equal(0.72f, CrewStatusVisibilityEvaluator.ComputeTargetOpacity(in dmgRes, barOpacity, idleMul), 4);

        // Gerçek baygın kurtarma modu -> en az 0.86 (veya kullanıcı tavanı daha yüksekse o değer)
        var downed = new CrewCandidateInput(
            false, false, true, 0f, 0.80f, 0.80f, 1.0f,
            CrewStatusFlags.Dead, distanceSquared: 100f, cameraForwardDot: 0.80f);
        CrewEvaluationResult downedRes = CrewStatusVisibilityEvaluator.Evaluate(in downed, in opts);
        Assert.Equal(0.86f, CrewStatusVisibilityEvaluator.ComputeTargetOpacity(in downedRes, barOpacity, idleMul), 4);
        Assert.Equal(0.94f, CrewStatusVisibilityEvaluator.ComputeTargetOpacity(in downedRes, 0.94f, idleMul), 4);
    }

    [Fact]
    public void WidgetMetrics_MatchCompact30PercentSmallerBarsAnd10PercentLargerCenteredName()
    {
        Assert.Equal(110f, CrewWidgetMetrics.WidgetWidth, 3);
        Assert.Equal(9f, CrewWidgetMetrics.MainBarHeight, 3);
        Assert.Equal(53f, CrewWidgetMetrics.SubBarWidth, 3);
        Assert.Equal(110f, CrewWidgetMetrics.SubBarWidth + 4f + CrewWidgetMetrics.SubBarWidth, 3);
        Assert.Equal(7f, CrewWidgetMetrics.SubBarHeight, 3);
        Assert.Equal(4.5f, CrewWidgetMetrics.BreathBarHeight, 3);
        Assert.Equal(13.5f, CrewWidgetMetrics.HeartTabSize, 3);
        Assert.Equal(-2.5f, CrewWidgetMetrics.HeartTabOffsetX, 3);
        Assert.Equal(10.5f, CrewWidgetMetrics.SubTabSize, 3);
        Assert.Equal(2.2f, CrewWidgetMetrics.SubTabOffsetX, 3);
        Assert.Equal(42f, CrewWidgetMetrics.EnvelopeHeightFull, 3);
        Assert.Equal(26f, CrewWidgetMetrics.EnvelopeHeightCompact, 3);
        Assert.Equal(-3f, CrewWidgetMetrics.DropShadowMarginX, 3);
        Assert.Equal(-2.5f, CrewWidgetMetrics.DropShadowMarginY, 3);
        Assert.InRange(CrewWidgetMetrics.DropShadowMaxAlpha, 0.14f, 0.16f);

        Assert.Equal(12.8f, CrewWidgetMetrics.NameFontSize, 3);
        Assert.Equal(154f, CrewWidgetMetrics.NameRectWidth, 3);
        Assert.Equal(9.4f, CrewWidgetMetrics.BadgeFontSize, 3);
        Assert.Equal(13f, CrewWidgetMetrics.BadgeHeight, 3);
        Assert.Equal(2f, CrewWidgetMetrics.BadgeOffsetY, 3);
    }
}
