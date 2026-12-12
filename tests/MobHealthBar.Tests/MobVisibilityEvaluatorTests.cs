using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class MobVisibilityEvaluatorTests
{
    [Fact]
    public void FullHpDomesticAnimal_IsHiddenByDefault_RevealedOnCloseAimOrWhenInjured()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        // Sal üzerinde yürüyen tam canlı Lama (nişan alınmıyor) -> GİZLİ
        var idleLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 36f, // 6m
            cameraForwardDot: 0.75f,
            secondsSinceLastDamaged: 999f);
        Assert.False(MobVisibilityEvaluator.Evaluate(in idleLlama, in opts).IsVisible);

        // Yakından doğrudan nişan alınan tam canlı Lama (6m <= 10m, dot 0.995 >= 0.985) -> GÖRÜNÜR
        var aimedLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 36f,
            cameraForwardDot: 0.995f,
            secondsSinceLastDamaged: 999f);
        Assert.True(MobVisibilityEvaluator.Evaluate(in aimedLlama, in opts).IsVisible);

        // Çok uzaktan (18m > 10m) nişan alınan tam canlı Lama -> GİZLİ
        var farAimedLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 324f,
            cameraForwardDot: 0.995f,
            secondsSinceLastDamaged: 999f);
        Assert.False(MobVisibilityEvaluator.Evaluate(in farAimedLlama, in opts).IsVisible);

        // Yaralı Lama (nişan alınmasa bile) -> GÖRÜNÜR
        var injuredLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 65f,
            maxHp: 100f,
            distanceSquared: 64f,
            cameraForwardDot: 0.50f,
            secondsSinceLastDamaged: 30f);
        Assert.True(MobVisibilityEvaluator.Evaluate(in injuredLlama, in opts).IsVisible);

        // Oyuncunun kucağında taşıdığı yaralı Lama -> GİZLİ
        var carriedLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 65f,
            maxHp: 100f,
            distanceSquared: 1f,
            cameraForwardDot: 0.99f,
            secondsSinceLastDamaged: 1f,
            isCarriedByLocalPlayer: true);
        Assert.False(MobVisibilityEvaluator.Evaluate(in carriedLlama, in opts).IsVisible);
    }

    [Fact]
    public void PriorityHierarchy_StrictlyOrders_Boss_Over_Reticle_Over_RecentlyDamaged_Over_ClosestHostile()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        MobEvaluationResult boss = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Boss, 500f, 500f, distanceSquared: 400f, cameraForwardDot: 0.60f, secondsSinceLastDamaged: 99f),
            in opts);

        MobEvaluationResult reticleHostile = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 225f, cameraForwardDot: 0.994f, secondsSinceLastDamaged: 99f),
            in opts);

        MobEvaluationResult damagedHostile = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 70f, 100f, distanceSquared: 196f, cameraForwardDot: 0.65f, secondsSinceLastDamaged: 1.5f),
            in opts);

        MobEvaluationResult closeUndamagedHostile = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 25f, cameraForwardDot: 0.70f, secondsSinceLastDamaged: 99f),
            in opts);

        MobEvaluationResult injuredDomestic = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Domestic, 50f, 100f, distanceSquared: 25f, cameraForwardDot: 0.70f, secondsSinceLastDamaged: 25f),
            in opts);

        Assert.True(boss.IsVisible);
        Assert.True(reticleHostile.IsVisible);
        Assert.True(damagedHostile.IsVisible);
        Assert.True(closeUndamagedHostile.IsVisible);
        Assert.True(injuredDomestic.IsVisible);

        Assert.True(boss.PriorityScore > reticleHostile.PriorityScore);
        Assert.True(reticleHostile.PriorityScore > damagedHostile.PriorityScore);
        Assert.True(damagedHostile.PriorityScore > closeUndamagedHostile.PriorityScore);
        Assert.True(closeUndamagedHostile.PriorityScore > injuredDomestic.PriorityScore);
    }

    [Fact]
    public void InvulnerableEntities_HideNonBosses_ButKeepBossVisibleDuringInvulnerablePhases()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        var invulnHostile = new MobCandidateInput(
            MobCategory.Hostile,
            100f,
            100f,
            distanceSquared: 25f,
            cameraForwardDot: 0.995f,
            secondsSinceLastDamaged: 0.5f,
            isInvulnerable: true);

        var invulnRhinoSharkBoss = new MobCandidateInput(
            MobCategory.Boss,
            400f,
            400f,
            distanceSquared: 144f,
            cameraForwardDot: 0.85f,
            secondsSinceLastDamaged: 5f,
            isInvulnerable: true);

        Assert.False(MobVisibilityEvaluator.Evaluate(in invulnHostile, in opts).IsVisible);
        Assert.True(MobVisibilityEvaluator.Evaluate(in invulnRhinoSharkBoss, in opts).IsVisible);
    }

    [Fact]
    public void DeadBehindCameraAndOutOfRangeMobs_AreCulledImmediately()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        Assert.False(MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 0f, 100f, 16f, 0.99f, 0.1f), in opts).IsVisible);

        Assert.False(MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, 16f, -0.35f, 0.1f), in opts).IsVisible);

        // Normal yaratık 40m'de (>32m) gizli, Boss 40m'de (<=48m) görünür
        Assert.False(MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, 1600f, 0.995f, 0.1f), in opts).IsVisible);
        Assert.True(MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Boss, 500f, 500f, 1600f, 0.80f, 99f), in opts).IsVisible);
    }

    [Fact]
    public void DistanceAlphaAndOcclusionFade_FollowSmoothMonotonicCurves()
    {
        Assert.Equal(1f, MobVisibilityEvaluator.ComputeDistanceAlpha(10f, 32f, 0.68f), 3);
        float midFade = MobVisibilityEvaluator.ComputeDistanceAlpha(27f, 32f, 0.68f);
        float farFade = MobVisibilityEvaluator.ComputeDistanceAlpha(30.5f, 32f, 0.68f);
        Assert.True(midFade < 1f && midFade > farFade && farFade > 0f);
        Assert.Equal(0f, MobVisibilityEvaluator.ComputeDistanceAlpha(32f, 32f, 0.68f), 3);

        float vis = 1f;
        vis = MobVisibilityEvaluator.StepOcclusionVisibility(vis, isOccluded: true, deltaTime: 0.05f, fadeSpeed: 10f);
        Assert.Equal(0.5f, vis, 3);
        vis = MobVisibilityEvaluator.StepOcclusionVisibility(vis, isOccluded: true, deltaTime: 0.10f, fadeSpeed: 10f);
        Assert.Equal(0f, vis, 3);
    }

    [Fact]
    public void CompactScaleOptions_ClampSafelyWithinBounds()
    {
        var compact = new MobVisibilityOptions(
            maxDistance: 32f,
            nearScale: 0.96f,
            farScale: 0.68f);

        Assert.Equal(0.96f, compact.NearScale, 3);
        Assert.Equal(0.68f, compact.FarScale, 3);
        Assert.Equal(0.96f, MobVisibilityEvaluator.ComputeDistanceScale(2f, 4.5f, 32f, compact.NearScale, compact.FarScale), 3);
        Assert.Equal(0.68f, MobVisibilityEvaluator.ComputeDistanceScale(32f, 4.5f, 32f, compact.NearScale, compact.FarScale), 3);
    }
}
