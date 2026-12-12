using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class SpeciesProfileAndDynamicFeaturesTests
{
    [Theory]
    [InlineData(CreatureCatalog.SeagullSpeciesCode, true, false, false, 0)]
    [InlineData(CreatureCatalog.TypeStoneBird, true, false, false, 0)]
    [InlineData(CreatureCatalog.TypeStoneBirdCaravan, true, false, false, 0)]
    [InlineData(CreatureCatalog.TypeShark, false, true, false, 0)]
    [InlineData(CreatureCatalog.TypePufferFish, false, true, false, 0)]
    [InlineData(CreatureCatalog.TypeAnglerFish, false, true, false, 0)]
    [InlineData(CreatureCatalog.TypeBoar, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypePig, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeBear, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypePolarBear, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeHyena, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeRat, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeRatTangaroa, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeRoach, false, false, true, 0)]
    [InlineData(CreatureCatalog.TypeButlerBot, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeMamaBear, false, false, false, 3)]
    [InlineData(CreatureCatalog.TypeBossVaruna, false, true, true, 3)]
    [InlineData(CreatureCatalog.TypeHyenaBoss, false, false, true, 3)]
    [InlineData(CreatureCatalog.TypeLlama, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeGoat, false, false, false, 0)]
    [InlineData(CreatureCatalog.TypeChicken, false, false, false, 0)]
    public void All21Species_HaveDedicatedVerifiedBehaviorProfiles(
        int speciesCode,
        bool expectedAerial,
        bool expectedAquatic,
        bool expectedArmor,
        int expectedBossTicks)
    {
        SpeciesBehaviorProfile profile = SpeciesProfileCatalog.Resolve(speciesCode);

        Assert.Equal(speciesCode, profile.SpeciesCode);
        Assert.Equal(expectedAerial, profile.IsAerial);
        Assert.Equal(expectedAquatic, profile.IsAquatic);
        Assert.Equal(expectedArmor, profile.HasArmorState);
        Assert.Equal(expectedBossTicks, profile.BossPhaseTickCount);
        Assert.InRange(profile.RangeMultiplier, 0.5f, 2.0f);
        Assert.InRange(profile.PostureSmoothingSpeed, 3.0f, 24.0f);
    }

    [Fact]
    public void SharkBitingRaft_BypassesBlockOcclusionAndBoostsPriority()
    {
        var opts = MobVisibilityOptions.Default;
        var bitingInput = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 14f * 14f,
            cameraForwardDot: 0.70f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.TypeShark,
            traits: MobDynamicTrait.BitingRaft);

        var patrollingInput = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 14f * 14f,
            cameraForwardDot: 0.70f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.TypeShark,
            traits: MobDynamicTrait.None);

        MobEvaluationResult bitingEval = MobVisibilityEvaluator.Evaluate(in bitingInput, in opts);
        MobEvaluationResult patrolEval = MobVisibilityEvaluator.Evaluate(in patrollingInput, in opts);

        Assert.True(bitingEval.IsVisible);
        Assert.True(bitingEval.BypassBlockOcclusion);
        // Sakin devriye atan köpekbalığı (aggro 16 * 0.62 = 9.92m < 14m) gereksiz görünmez
        Assert.False(patrolEval.IsVisible);
        Assert.Equal("Salı Isırıyor", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.BitingRaft, MobLanguageMode.Turkish));
        Assert.Equal("Biting Raft", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.BitingRaft, MobLanguageMode.English));
    }

    [Fact]
    public void SeagullNestingIsQuiet_WhileCropRaidingImmediatelyShows()
    {
        var opts = MobVisibilityOptions.Default;

        var nesting = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 30f,
            maxHp: 30f,
            distanceSquared: 6f * 6f,
            cameraForwardDot: 0.80f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.SeagullSpeciesCode,
            traits: MobDynamicTrait.PeacefulNesting);

        var raiding = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 30f,
            maxHp: 30f,
            distanceSquared: 18f * 18f,
            cameraForwardDot: 0.80f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.SeagullSpeciesCode,
            traits: MobDynamicTrait.CropRaider);

        Assert.False(MobVisibilityEvaluator.Evaluate(in nesting, in opts).IsVisible);
        Assert.True(MobVisibilityEvaluator.Evaluate(in raiding, in opts).IsVisible);
        Assert.Equal("Ekin Gagalıyor", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.CropRaider, MobLanguageMode.Turkish));
    }

    [Fact]
    public void DomesticAnimals_SupportWild24mAim_StarvingAlert_AndRareBadge()
    {
        var opts = MobVisibilityOptions.Default;

        // Adada vahşi lama 20m'de nişan alınınca Ağ Atar için görünmeli
        var wildLlama = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 20f * 20f,
            cameraForwardDot: 0.995f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.TypeLlama,
            traits: MobDynamicTrait.WildCatchable | MobDynamicTrait.RareVariant,
            isTamedDomestic: false);

        // Saldaki evcil lama 20m'de nişan alınsa bile gizli (10m sınırı), ama açsa 12m'de görünmeli
        var starvingTamed = new MobCandidateInput(
            category: MobCategory.Domestic,
            currentHp: 100f,
            maxHp: 100f,
            distanceSquared: 12f * 12f,
            cameraForwardDot: 0.70f,
            secondsSinceLastDamaged: 99f,
            speciesCode: CreatureCatalog.TypeLlama,
            traits: MobDynamicTrait.StarvingPet,
            isTamedDomestic: true);

        Assert.True(MobVisibilityEvaluator.Evaluate(in wildLlama, in opts).IsVisible);
        Assert.True(MobVisibilityEvaluator.Evaluate(in starvingTamed, in opts).IsVisible);
        Assert.Equal("★ Nadir", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.RareVariant, MobLanguageMode.Turkish));
        Assert.Equal("Aç", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.StarvingPet, MobLanguageMode.Turkish));
    }

    [Fact]
    public void ArmoredRoach_HealingHyenaBoss_AndToxicPufferFish_ExposeCorrectTraitLabelsAndVisibility()
    {
        var opts = MobVisibilityOptions.Default;

        // Kalkanlı (invulnerable) Buz Böceği barı gizlenmemeli, Kalkanlı etiketi göstermeli
        var armoredRoach = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 50f,
            maxHp: 50f,
            distanceSquared: 8f * 8f,
            cameraForwardDot: 0.99f,
            secondsSinceLastDamaged: 1f,
            isInvulnerable: true,
            speciesCode: CreatureCatalog.TypeRoach,
            traits: MobDynamicTrait.ArmoredShell);

        Assert.True(MobVisibilityEvaluator.Evaluate(in armoredRoach, in opts).IsVisible);
        Assert.Equal("Kalkanlı", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.ArmoredShell, MobLanguageMode.Turkish));
        Assert.Equal("İyileşiyor", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.HealingPhase, MobLanguageMode.Turkish));
        Assert.Equal("Zehirli", SpeciesProfileCatalog.ResolveTraitLabel(MobDynamicTrait.ExplosiveHazard, MobLanguageMode.Turkish));
    }

    [Fact]
    public void FirstHitPreSeed_ComboMultiplier_HealTrail_CriticalPulse_AndKillLinger_WorkInHarmony()
    {
        var chip = default(DamageChipState);
        // İlk vuruşta yaratık henüz ekranda yoktu: preHit=100 -> postHit=75
        chip.PreSeedAndObserveDamage(preHitHp: 100f, postHitHp: 75f, maxHp: 100f);

        Assert.True(chip.IsInitialized);
        Assert.Equal(0.75f, chip.PrimaryRatio, 3);
        Assert.Equal(1.00f, chip.ChipRatio, 3);
        Assert.Equal(25, chip.DisplayedDamageDelta);
        Assert.Equal(1, chip.ComboHitCount);
        Assert.True(chip.ImpactPopNormalized > 0.9f);

        // Ardışık 2 darbe -> kombo ×3, toplam -85, kritik <20% HP
        chip.ObserveHealth(45f, 100f);
        chip.ObserveHealth(15f, 100f);
        Assert.Equal(85, chip.DisplayedDamageDelta);
        Assert.Equal(3, chip.ComboHitCount);
        Assert.True(chip.IsCriticalLowHp);
        Assert.Equal("-85 ×3", HpTextFormatter.FormatDamageDelta(chip.DisplayedDamageDelta, chip.ComboHitCount));

        // İyileşme (ör. Boss beslenme)
        chip.Step(2.0f);
        chip.ObserveHealth(40f, 100f);
        Assert.Equal(0.40f, chip.PrimaryRatio, 3);
        Assert.Equal(0.15f, chip.HealOriginRatio, 3);
        Assert.Equal(25, chip.DisplayedHealDelta);
        Assert.True(chip.HealAlpha > 0.9f);
        Assert.True(chip.HealHighlightAlpha > 0.25f);
        Assert.Equal("+25", HpTextFormatter.FormatHealDelta(chip.DisplayedHealDelta));

        // Ölüm kalıcılığı görünürlüğü
        var opts = MobVisibilityOptions.Default;
        var lingerInput = new MobCandidateInput(
            category: MobCategory.Hostile,
            currentHp: 0f,
            maxHp: 100f,
            distanceSquared: 10f * 10f,
            cameraForwardDot: 0.99f,
            secondsSinceLastDamaged: 0.1f,
            isDeathLingering: true,
            deathLingerNormalized: 0.5f);
        MobEvaluationResult lingerEval = MobVisibilityEvaluator.Evaluate(in lingerInput, in opts);
        Assert.True(lingerEval.IsVisible);
        Assert.Equal(0.5f, lingerEval.DistanceAlpha, 2);

        // Kritik nabız güvenli aralıkta
        float pulse = MobVisibilityEvaluator.EvaluateCriticalPulse(1.25f);
        Assert.InRange(pulse, 0.68f, 1.0f);
    }

    [Fact]
    public void ScreenOverlapSolver_ResolveWithObstacles_PushesMobBarsClearOfCrewBars()
    {
        ScreenObstacleBox[] crewObstacles =
        {
            new ScreenObstacleBox(x: 960f, y: 540f, width: 120f, height: 42f),
        };

        ScreenBarPlacement[] mobBars =
        {
            new ScreenBarPlacement
            {
                EntityId = 101,
                X = 965f,
                Y = 542f,
                Width = 136f,
                Height = 36f,
                Depth = 8f,
                PriorityScore = 5000f,
            },
        };

        ScreenOverlapSolver.ResolveWithObstacles(
            mobBars,
            mobBars.Length,
            crewObstacles,
            minScreenY: 30f,
            maxScreenY: 1000f);

        float minRequiredGap = (mobBars[0].Height + crewObstacles[0].Height) * 0.5f + ScreenOverlapSolver.DefaultVerticalPadding;
        Assert.True(mobBars[0].Y >= crewObstacles[0].Y + minRequiredGap - 0.5f);
    }

    [Fact]
    public void SmoothVerticalAnchor_AndCurrentMaxAndPercentFormat_AreDeterministicAndSafe()
    {
        float y = SpeciesProfileCatalog.SmoothVerticalAnchor(1.0f, 3.0f, deltaTime: 0.1f, smoothingSpeed: 10f);
        Assert.True(y > 1.0f && y < 3.0f);
        Assert.Equal(1.0f, SpeciesProfileCatalog.SmoothVerticalAnchor(1.0f, float.NaN, 0.1f, 10f), 3);

        Assert.Equal("85 / 100 (%85)", HpTextFormatter.FormatHp(85, 100, HpTextFormat.CurrentMaxAndPercent, MobLanguageMode.Turkish));
        Assert.Equal("85 / 100 (85%)", HpTextFormatter.FormatHp(85, 100, HpTextFormat.CurrentMaxAndPercent, MobLanguageMode.English));
    }
}
