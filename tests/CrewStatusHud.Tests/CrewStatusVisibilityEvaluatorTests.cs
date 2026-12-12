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
    public void DownedPlayer_VisibleUpTo120mAndBypassesWallsWithTopPriority()
    {
        var opts = CrewVisibilityOptions.Default;

        var farLiving = new CrewCandidateInput(
            false, false, true, 0.8f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.None, distanceSquared: 95f * 95f, cameraForwardDot: 0.90f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in farLiving, in opts).IsVisible);

        var farDowned = new CrewCandidateInput(
            false, false, true, 0f, 0.8f, 0.8f, 1f,
            CrewStatusFlags.Dead, distanceSquared: 110f * 110f, cameraForwardDot: 0.90f);
        CrewEvaluationResult downedRes = CrewStatusVisibilityEvaluator.Evaluate(in farDowned, in opts);
        Assert.True(downedRes.IsVisible);
        Assert.True(downedRes.IsDownedRescueMode);
        Assert.True(downedRes.BypassLineOfSight);
        Assert.True(downedRes.DistanceAlpha >= 0.80f);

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

        var noCompactOpts = new CrewVisibilityOptions(maxDistance: 56f, autoCompactWhenHealthy: false);
        var awakeHealthy = new CrewCandidateInput(
            false, false, true, 0.99f, 0.99f, 0.99f, 1.0f,
            CrewStatusFlags.None, distanceSquared: 16f, cameraForwardDot: 0.80f);
        Assert.False(CrewStatusVisibilityEvaluator.Evaluate(in awakeHealthy, in noCompactOpts).ShouldCompactSubBars);
    }
}
