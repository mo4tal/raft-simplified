using System;
using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewPerspectiveAndDetailLodTests
{
    [Fact]
    public void Perspective3D_DefaultsAndMonotonicity_Across1Point2To28Meters()
    {
        CrewVisibilityOptions opts = CrewVisibilityOptions.Default;

        Assert.Equal(CrewScaleCurveMode.Perspective3D, opts.ScaleCurveMode);
        Assert.Equal(2.5f, opts.PerspectiveReferenceDistance, 3);
        Assert.Equal(1.10f, opts.PerspectiveSoftOffset, 3);
        Assert.Equal(0.86f, opts.PerspectiveExponent, 3);
        Assert.Equal(1.38f, opts.PerspectiveCloseScale, 3);
        Assert.Equal(1.72f, opts.PerspectiveMaxCloseScale, 3);
        Assert.Equal(0.36f, opts.PerspectiveFarMinScale, 3);
        Assert.True(opts.EnableFovCompensation);
        Assert.Equal(1.0f, opts.UiScaleMultiplier, 3);

        // 1.2m -> 2.5m -> 6m -> 15m -> 28m: kesin tekdüze (monotonik) küçülme
        float s12 = EvaluateScaleAt(1.2f, in opts);
        float s18 = EvaluateScaleAt(1.8f, in opts);
        float s25 = EvaluateScaleAt(2.5f, in opts);
        float s35 = EvaluateScaleAt(3.5f, in opts);
        float s60 = EvaluateScaleAt(6.0f, in opts);
        float s15 = EvaluateScaleAt(15.0f, in opts);
        float s28 = EvaluateScaleAt(28.0f, in opts);

        Assert.Equal(1.72f, s12, 3);
        Assert.Equal(1.38f, s25, 3);
        Assert.Equal(0.36f, s28, 3);

        // Eski 3.5m donması artık yok: 1.8m > 2.5m > 3.5m
        Assert.True(s12 > s18 && s18 > s25 && s25 > s35);
        Assert.True(s12 > s25 && s25 > s60 && s60 > s15 && s15 > s28);

        // Fiziksel ekran genişlikleri (110f * scale): ~189px @ 1.2m, ~152px @ 2.5m, ~40px @ 28m
        Assert.InRange(CrewWidgetMetrics.WidgetWidth * s12, 188f, 190f);
        Assert.InRange(CrewWidgetMetrics.WidgetWidth * s25, 151f, 153f);
        Assert.InRange(CrewWidgetMetrics.WidgetWidth * s28, 39f, 41f);
    }

    [Fact]
    public void Perspective3D_UiScaleMultiplierAndLegacyCurveFallback_WorkCorrectly()
    {
        var scaledOpts = new CrewVisibilityOptions(
            maxDistance: 30f,
            scaleCurveMode: CrewScaleCurveMode.Perspective3D,
            uiScaleMultiplier: 1.25f);
        float s25Scaled = EvaluateScaleAt(2.5f, in scaledOpts);
        Assert.Equal(1.38f * 1.25f, s25Scaled, 3);

        var legacyOpts = new CrewVisibilityOptions(
            maxDistance: 30f,
            nearScale: 1.00f,
            farScale: 0.46f,
            scaleCurveMode: CrewScaleCurveMode.LegacyCurve,
            uiScaleMultiplier: 1.0f);
        float legacyClose = EvaluateScaleAt(2.0f, in legacyOpts);
        float legacyRef = EvaluateScaleAt(3.5f, in legacyOpts);
        float legacyFar = EvaluateScaleAt(28.0f, in legacyOpts);

        Assert.Equal(1.00f, legacyClose, 3);
        Assert.Equal(1.00f, legacyRef, 3);
        Assert.True(legacyFar < legacyRef && legacyFar > 0.46f);
    }

    [Fact]
    public void FovCompensation_ScalesInverselyWithTanHalfFovAndClampsSafely()
    {
        Assert.Equal(1.0f, CrewStatusVisibilityEvaluator.ComputeFovFactor(60f, enableFovCompensation: true), 4);
        Assert.Equal(1.0f, CrewStatusVisibilityEvaluator.ComputeFovFactor(90f, enableFovCompensation: false), 4);
        Assert.Equal(1.0f, CrewStatusVisibilityEvaluator.ComputeFovFactor(float.NaN, enableFovCompensation: true), 4);

        float f45 = CrewStatusVisibilityEvaluator.ComputeFovFactor(45f, enableFovCompensation: true);
        float f90 = CrewStatusVisibilityEvaluator.ComputeFovFactor(90f, enableFovCompensation: true);
        float fMinClamp = CrewStatusVisibilityEvaluator.ComputeFovFactor(120f, enableFovCompensation: true);
        float fMaxClamp = CrewStatusVisibilityEvaluator.ComputeFovFactor(35f, enableFovCompensation: true);

        Assert.InRange(f45, 1.38f, 1.41f);
        Assert.InRange(f90, 0.57f, 0.585f);
        Assert.Equal(CrewStatusVisibilityEvaluator.MinFovFactor, fMinClamp, 4);
        Assert.Equal(CrewStatusVisibilityEvaluator.MaxFovFactor, fMaxClamp, 4);

        CrewVisibilityOptions opts = CrewVisibilityOptions.Default;
        float scaleAt6mFov45 = EvaluateScaleAt(6.0f, in opts, fovY: 45f);
        float scaleAt6mFov60 = EvaluateScaleAt(6.0f, in opts, fovY: 60f);
        float scaleAt6mFov90 = EvaluateScaleAt(6.0f, in opts, fovY: 90f);

        Assert.True(scaleAt6mFov45 > scaleAt6mFov60);
        Assert.True(scaleAt6mFov60 > scaleAt6mFov90);

        var noFovOpts = new CrewVisibilityOptions(maxDistance: 30f, enableFovCompensation: false);
        Assert.Equal(
            EvaluateScaleAt(6.0f, in noFovOpts, fovY: 45f),
            EvaluateScaleAt(6.0f, in noFovOpts, fovY: 90f),
            4);
    }

    [Fact]
    public void DetailLodAndPrecisionTicks_TransitionCleanlyByDistanceAndReticle()
    {
        CrewVisibilityOptions opts = CrewVisibilityOptions.Default;

        // 1.2m & 2.5m (nişangâh dışı): ClosePrecision + tam çentik
        CrewEvaluationResult r12 = EvaluateAt(1.2f, dot: 0.85f, in opts);
        CrewEvaluationResult r25 = EvaluateAt(2.5f, dot: 0.85f, in opts);
        Assert.Equal(CrewDetailLod.ClosePrecision, r12.DetailLod);
        Assert.Equal(CrewDetailLod.ClosePrecision, r25.DetailLod);
        Assert.Equal(1.0f, r12.PrecisionTickAlpha, 3);
        Assert.Equal(1.0f, r25.PrecisionTickAlpha, 3);
        Assert.Equal(2.5f, r25.DistanceMeters, 2);

        // 6.0m (nişangâh dışı): MidTactical + yumuşatılmış çentik
        CrewEvaluationResult r6Off = EvaluateAt(6.0f, dot: 0.85f, in opts);
        Assert.Equal(CrewDetailLod.MidTactical, r6Off.DetailLod);
        Assert.InRange(r6Off.PrecisionTickAlpha, 0.30f, 0.85f);

        // 6.0m (nişangâh üstü): ClosePrecision terfisi
        CrewEvaluationResult r6Aim = EvaluateAt(6.0f, dot: 0.995f, in opts);
        Assert.Equal(CrewDetailLod.ClosePrecision, r6Aim.DetailLod);
        Assert.Equal(1.0f, r6Aim.PrecisionTickAlpha, 3);

        // 15.0m (nişangâh dışı): FarSilhouette + çentikler kapalı (0.0)
        CrewEvaluationResult r15Off = EvaluateAt(15.0f, dot: 0.85f, in opts);
        Assert.Equal(CrewDetailLod.FarSilhouette, r15Off.DetailLod);
        Assert.Equal(0.0f, r15Off.PrecisionTickAlpha, 3);

        // 15.0m (nişangâh üstü, barlar hâlâ görünür < 22m): ClosePrecision
        CrewEvaluationResult r15Aim = EvaluateAt(15.0f, dot: 0.995f, in opts);
        Assert.Equal(CrewDetailLod.ClosePrecision, r15Aim.DetailLod);
        Assert.Equal(1.0f, r15Aim.PrecisionTickAlpha, 3);

        // 25.0m (> BarMaxDistance=22m, barlar tamamen sönmüş): nişangâhta bile FarSilhouette
        CrewEvaluationResult r25mAim = EvaluateAt(25.0f, dot: 0.995f, in opts);
        Assert.True(r25mAim.IsVisible);
        Assert.Equal(0.0f, r25mAim.BarsDistanceAlpha, 4);
        Assert.Equal(CrewDetailLod.FarSilhouette, r25mAim.DetailLod);
        Assert.Equal(0.0f, r25mAim.PrecisionTickAlpha, 3);

        // 45.0m baygın kurtarma: nişangâh dışı FarSilhouette, nişangâhta ClosePrecision
        var downedOffInput = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, 45f * 45f, 0.85f, 60f);
        CrewEvaluationResult downedOff = CrewStatusVisibilityEvaluator.Evaluate(in downedOffInput, in opts);
        Assert.Equal(CrewDetailLod.FarSilhouette, downedOff.DetailLod);

        var downedAimInput = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, 45f * 45f, 0.995f, 60f);
        CrewEvaluationResult downedAim = CrewStatusVisibilityEvaluator.Evaluate(in downedAimInput, in opts);
        Assert.Equal(CrewDetailLod.ClosePrecision, downedAim.DetailLod);
    }

    [Fact]
    public void NumericHpShieldAndDistanceFormatter_FormatsInvariantAndAllocatesZeroBytesOnHotPath()
    {
        Assert.Equal("85 / 100", CrewNumericReadoutFormatter.FormatHpShield(85, 0));
        Assert.Equal("85+15", CrewNumericReadoutFormatter.FormatHpShield(85, 15));
        Assert.Equal("0 / 100", CrewNumericReadoutFormatter.FormatHpShield(-5, 0));
        Assert.Equal("100+100", CrewNumericReadoutFormatter.FormatHpShield(150, 200));

        string normNoShield = CrewNumericReadoutFormatter.FormatHpShieldFromNormalized(0.85f, 0f, isDowned: false, out int hp1, out int sh1);
        Assert.Equal("85 / 100", normNoShield);
        Assert.Equal(85, hp1);
        Assert.Equal(0, sh1);

        string normShield = CrewNumericReadoutFormatter.FormatHpShieldFromNormalized(0.85f, 0.15f, isDowned: false, out int hp2, out int sh2);
        Assert.Equal("85+15", normShield);
        Assert.Equal(85, hp2);
        Assert.Equal(15, sh2);

        string downedStr = CrewNumericReadoutFormatter.FormatHpShieldFromNormalized(0.40f, 0.20f, isDowned: true, out int hp3, out int sh3);
        Assert.Equal("0 / 100", downedStr);
        Assert.Equal(0, hp3);
        Assert.Equal(0, sh3);

        Assert.Equal("0.0 m", CrewNumericReadoutFormatter.FormatDistance(0f));
        Assert.Equal("0.0 m", CrewNumericReadoutFormatter.FormatDistance(float.NaN));
        Assert.Equal("1.2 m", CrewNumericReadoutFormatter.FormatDistance(1.2f));
        Assert.Equal("2.5 m", CrewNumericReadoutFormatter.FormatDistance(2.5f));
        Assert.Equal("9.9 m", CrewNumericReadoutFormatter.FormatDistance(9.94f));
        Assert.Equal("10 m", CrewNumericReadoutFormatter.FormatDistance(10.0f));
        Assert.Equal("15 m", CrewNumericReadoutFormatter.FormatDistance(15.2f));
        Assert.Equal("250 m", CrewNumericReadoutFormatter.FormatDistance(500f));

        // Slot kirli-demet önbelleği ve ısınmış sıcak yolda kesin 0 B tahsisat
        var slot = new CrewSlotState();
        Assert.True(slot.TryRefreshHpReadout(0.85f, 0.15f, isDowned: false, out string firstHp, out bool hasShield));
        Assert.True(hasShield);
        Assert.Equal("85+15", firstHp);
        Assert.True(slot.TryRefreshDistanceText(2.5f, out string firstDist));
        Assert.Equal("2.5 m", firstDist);

        // Tekrar aynı değerlerde false + aynı string referansı + 0 B
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            bool hpChanged = slot.TryRefreshHpReadout(0.85f, 0.15f, isDowned: false, out string repeatedHp, out bool sh);
            bool distChanged = slot.TryRefreshDistanceText(2.5f, out string repeatedDist);
            string directHp = CrewNumericReadoutFormatter.FormatHpShield(85, 0);
            string directShield = CrewNumericReadoutFormatter.FormatHpShield(85, 15);
            string directDist = CrewNumericReadoutFormatter.FormatDistance(2.5f);

            Assert.False(hpChanged);
            Assert.False(distChanged);
            Assert.True(sh);
            Assert.Same(firstHp, repeatedHp);
            Assert.Same(firstDist, repeatedDist);
            Assert.Same(normNoShield, directHp);
            Assert.Same(firstHp, directShield);
            Assert.Same(firstDist, directDist);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);

        // Değer değiştiğinde ve InvalidateTextCaches sonrasında yeniden tetiklenmeli
        Assert.True(slot.TryRefreshHpReadout(0.84f, 0.15f, isDowned: false, out string nextHp, out _));
        Assert.Equal("84+15", nextHp);
        Assert.True(slot.TryRefreshDistanceText(2.6f, out string nextDist));
        Assert.Equal("2.6 m", nextDist);

        slot.InvalidateTextCaches();
        Assert.True(slot.TryRefreshHpReadout(0.84f, 0.15f, isDowned: false, out _, out _));
        Assert.True(slot.TryRefreshDistanceText(2.6f, out _));
    }

    [Fact]
    public void ScaledScreenBox_MatchesPerspectiveScaleAndMicroReadoutEnvelope()
    {
        CrewVisibilityOptions opts = CrewVisibilityOptions.Default;
        CrewEvaluationResult rClose = EvaluateAt(1.2f, dot: 0.90f, in opts);
        CrewEvaluationResult rMid = EvaluateAt(6.0f, dot: 0.90f, in opts);
        CrewEvaluationResult rFar = EvaluateAt(25.0f, dot: 0.90f, in opts);

        CrewWidgetMetrics.ComputeScaledScreenBox(
            rClose.DistanceScale,
            barsVisible: true,
            hasSyncedTelemetry: true,
            isDownedRescueMode: false,
            showBreathBar: false,
            showNumericReadout: true,
            out float envClose,
            out float wClose,
            out float hClose);

        Assert.Equal(CrewWidgetMetrics.EnvelopeHeightFull + CrewWidgetMetrics.MicroReadoutRowHeight, envClose, 3);
        Assert.Equal((CrewWidgetMetrics.WidgetWidth + 16f) * rClose.DistanceScale, wClose, 3);
        Assert.Equal(envClose * rClose.DistanceScale, hClose, 3);

        CrewWidgetMetrics.ComputeScaledScreenBox(
            rMid.DistanceScale,
            barsVisible: true,
            hasSyncedTelemetry: true,
            isDownedRescueMode: false,
            showBreathBar: false,
            showNumericReadout: false,
            out float envMid,
            out float wMid,
            out float hMid);

        Assert.Equal(CrewWidgetMetrics.EnvelopeHeightFull, envMid, 3);
        Assert.True(wClose > wMid && hClose > hMid);

        CrewWidgetMetrics.ComputeScaledScreenBox(
            rFar.DistanceScale,
            barsVisible: false,
            hasSyncedTelemetry: true,
            isDownedRescueMode: false,
            showBreathBar: false,
            showNumericReadout: false,
            out float envFar,
            out float wFar,
            out float hFar);

        Assert.Equal(CrewWidgetMetrics.TopRowHeight + 2f, envFar, 3);
        Assert.True(wMid > wFar && hMid > hFar);

        // Korumalı sabitler değişmemeli
        Assert.Equal(110f, CrewWidgetMetrics.WidgetWidth, 3);
        Assert.Equal(12.8f, CrewWidgetMetrics.NameFontSize, 3);
        Assert.Equal(28f, CrewWidgetMetrics.NameSafeRectHeight, 3);
        Assert.Equal(-1.0f, CrewWidgetMetrics.NameAboveBarAnchorY, 3);
    }

    private static float EvaluateScaleAt(float distance, in CrewVisibilityOptions opts, float fovY = 60f)
    {
        CrewEvaluationResult res = EvaluateAt(distance, dot: 0.90f, in opts, fovY: fovY);
        Assert.True(res.IsVisible);
        return res.DistanceScale;
    }

    private static CrewEvaluationResult EvaluateAt(float distance, float dot, in CrewVisibilityOptions opts, float fovY = 60f)
    {
        var input = new CrewCandidateInput(
            isLocalPlayer: false,
            isThirdPerson: false,
            hasSyncedTelemetry: true,
            hpNormalized: 0.85f,
            thirstNormalized: 0.85f,
            hungerNormalized: 0.85f,
            oxygenNormalized: 1.0f,
            flags: CrewStatusFlags.None,
            distanceSquared: distance * distance,
            cameraForwardDot: dot,
            cameraVerticalFovDegrees: fovY);
        return CrewStatusVisibilityEvaluator.Evaluate(in input, in opts);
    }
}
