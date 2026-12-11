using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace BarrelLootBoost.Tests;

public class ProgressionAndPercentTests
{
    [Theory]
    [InlineData("5.0", 5f, 0.05f, false)]
    [InlineData("0,05", 5f, 0.0005f, false)]
    [InlineData("2,5", 3f, 0.025f, false)]
    [InlineData("3%", 3f, 0.03f, false)]
    [InlineData(" 1.25 % ", 1f, 0.0125f, false)]
    [InlineData("150", 5f, 1.0f, true)]
    [InlineData("-5", 5f, 0.05f, true)]
    [InlineData("abc", 3f, 0.03f, true)]
    [InlineData("", 1f, 0.01f, true)]
    public void ParsePercentChance_HandlesCommaDotPercentAndInvalidInputs(
        string raw,
        float fallbackPercent,
        float expectedFraction,
        bool expectedWarn)
    {
        float actual = BarrelLootEngine.ParsePercentChance(raw, fallbackPercent, out bool warned);

        Assert.Equal(expectedWarn, warned);
        Assert.InRange(actual, expectedFraction - 0.00001f, expectedFraction + 0.00001f);
    }

    [Fact]
    public void RollTracker_AntiStreakBlocksImmediateSubsequentRolls()
    {
        BarrelLootSettings baseDefaults = BarrelLootSettings.CreateDefault();
        var alwaysHit = new BarrelLootSettings(
            new LootTierDefinition("Tier1", "5x", 1.0f, 5, 5, 0, 0, 1, 2, 2, 3),
            new LootTierDefinition("Tier2", "7x", 0.0f, 7, 5, 2, 3, 2, 3, 3, 5),
            new LootTierDefinition("Tier3", "10x", 0.0f, 10, 8, 5, 5, 5, 8, 5, 8),
            baseDefaults.CookedVegetablePool,
            baseDefaults.LeatherMeatPairs,
            minBarrelsBetweenTriggers: 3);

        var tracker = new BarrelRollTracker();
        var rng = new ScriptedRandomSource(0.01f, 0, 1);

        BarrelLootRollResult r1 = BarrelLootEngine.RollBonusLoot(alwaysHit, rng, ContainerKind.FloatingBarrel, tracker, null, null);
        BarrelLootRollResult r2 = BarrelLootEngine.RollBonusLoot(alwaysHit, rng, ContainerKind.FloatingBarrel, tracker, null, null);
        BarrelLootRollResult r3 = BarrelLootEngine.RollBonusLoot(alwaysHit, rng, ContainerKind.FloatingBarrel, tracker, null, null);
        BarrelLootRollResult r4 = BarrelLootEngine.RollBonusLoot(alwaysHit, rng, ContainerKind.FloatingBarrel, tracker, null, null);
        BarrelLootRollResult r5 = BarrelLootEngine.RollBonusLoot(alwaysHit, rng, ContainerKind.FloatingBarrel, tracker, null, null);

        Assert.NotNull(r1.Tier);
        Assert.False(r1.BlockedByCooldown);

        Assert.Null(r2.Tier);
        Assert.True(r2.BlockedByCooldown);
        Assert.Equal(3, r2.CooldownRemaining);

        Assert.Null(r3.Tier);
        Assert.True(r3.BlockedByCooldown);
        Assert.Equal(2, r3.CooldownRemaining);

        Assert.Null(r4.Tier);
        Assert.True(r4.BlockedByCooldown);
        Assert.Equal(1, r4.CooldownRemaining);

        Assert.NotNull(r5.Tier);
        Assert.False(r5.BlockedByCooldown);
        Assert.Equal(5, tracker.TotalBarrels);
        Assert.Equal(2, tracker.TriggeredCount);
        Assert.Equal(3, tracker.CooldownBlockedCount);
    }

    [Fact]
    public void RollTracker_MonteCarloWithAntiStreakMatchesMarkovExpectation()
    {
        BarrelLootSettings baseDefaults = BarrelLootSettings.CreateDefault();
        var settings = new BarrelLootSettings(
            baseDefaults.Tier1,
            baseDefaults.Tier2,
            baseDefaults.Tier3,
            baseDefaults.CookedVegetablePool,
            baseDefaults.LeatherMeatPairs,
            minBarrelsBetweenTriggers: 3);

        var tracker = new BarrelRollTracker();
        var rng = new SystemRandomSource(20261212);
        const int trials = 100_000;

        for (int i = 0; i < trials; i++)
        {
            BarrelLootEngine.RollBonusLoot(settings, rng, ContainerKind.FloatingBarrel, tracker, null, null);
        }

        // p = 0.09, k = 3 => efektif oran p / (1 + k * p) = 0.09 / 1.27 ≈ 0.07087
        Assert.InRange(tracker.ObservedTriggerRate, 0.066, 0.076);
    }

    [Fact]
    public void ProgressionEvaluator_DetectsAllFiveStagesFromMilestones()
    {
        var opts = ProgressionOptions.CreateDefault();

        Assert.Equal(ProgressionStage.Stage0_EarlyRaft, ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, opts).Stage);

        var s1 = new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_CookingStand_Smelter" });
        Assert.Equal(ProgressionStage.Stage1_SmelterMetal, ProgressionEvaluator.Evaluate(s1, opts).Stage);

        var s2 = new ProgressionSnapshot(researchedItems: new[] { "CopperIngot" });
        Assert.Equal(ProgressionStage.Stage2_NavigationCopper, ProgressionEvaluator.Evaluate(s2, opts).Stage);

        var s3 = new ProgressionSnapshot(unlockedStoryLocations: new[] { "Landmark_Tangaroa" });
        Assert.Equal(ProgressionStage.Stage3_BiofuelIndustry, ProgressionEvaluator.Evaluate(s3, opts).Stage);

        var s4 = new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_CookingStand_Smelter_Electric" });
        Assert.Equal(ProgressionStage.Stage4_TitaniumElectric, ProgressionEvaluator.Evaluate(s4, opts).Stage);
    }

    [Fact]
    public void ProgressionEvaluator_RespectsModesCreativeAndOverride()
    {
        var snap = new ProgressionSnapshot(
            researchedItems: new[] { "MetalIngot" },
            unlockedStoryLocations: new[] { "Landmark_Tangaroa" });

        ProgressionEvaluation researchOnly = ProgressionEvaluator.Evaluate(
            snap,
            new ProgressionOptions(mode: ProgressionMode.ResearchOnly));
        Assert.Equal(ProgressionStage.Stage1_SmelterMetal, researchOnly.Stage);

        ProgressionEvaluation storyOnly = ProgressionEvaluator.Evaluate(
            snap,
            new ProgressionOptions(mode: ProgressionMode.StoryOnly));
        Assert.Equal(ProgressionStage.Stage3_BiofuelIndustry, storyOnly.Stage);

        ProgressionEvaluation manualOverride = ProgressionEvaluator.Evaluate(
            snap,
            new ProgressionOptions(manualStageOverride: 4));
        Assert.Equal(ProgressionStage.Stage4_TitaniumElectric, manualOverride.Stage);

        ProgressionEvaluation creative = ProgressionEvaluator.Evaluate(
            new ProgressionSnapshot(isCreativeOrLearnAll: true),
            new ProgressionOptions(creativeModeStage: ProgressionStage.Stage2_NavigationCopper));
        Assert.Equal(ProgressionStage.Stage2_NavigationCopper, creative.Stage);
    }

    [Fact]
    public void TieredRollBonusLoot_Stage0NeverGrantsMetalOrLeather()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = ProgressionOptions.CreateDefault();
        ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, options);

        var rng = new ScriptedRandomSource(0.005f, 0, 1, 0, 2);
        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
            settings,
            rng,
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options);

        Assert.NotNull(result.Tier);
        Assert.Equal(ProgressionStage.Stage0_EarlyRaft, result.ProgressionStage);
        Assert.DoesNotContain(result.BonusGrants, g => g.ItemName == "MetalIngot");
        Assert.DoesNotContain(result.BonusGrants, g => g.ItemName == "Leather");
        Assert.DoesNotContain(result.BonusGrants, g => g.ItemName == "Raw_GenericMeat");
        Assert.Contains(result.BonusGrants, g => g.ItemName is "Scrap" or "Rope" or "Nail");
    }

    [Fact]
    public void TieredRollBonusLoot_Stage1GrantsMetalAndLeatherWhenUnlocked()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = ProgressionOptions.CreateDefault();
        var snap = new ProgressionSnapshot(
            researchedItems: new[] { "MetalIngot", "Leather", "Glass" },
            learnedRecipes: new[] { "Placeable_CookingStand_Smelter" });
        ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(snap, options);

        var rng = new ScriptedRandomSource(0.005f, 0, 6, 0, 2, 0);
        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
            settings,
            rng,
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options);

        Assert.Equal(ProgressionStage.Stage1_SmelterMetal, result.ProgressionStage);
        Assert.Contains(result.BonusGrants, g => g.ItemName == "MetalIngot" && g.Amount == 6);
        Assert.Contains(result.BonusGrants, g => g.ItemName == "Leather" && g.Amount == 5);
        Assert.Contains(result.BonusGrants, g => g.ItemName == "Raw_GenericMeat" && g.Amount == 5);
    }

    [Fact]
    public void TieredRollBonusLoot_LockedSpecialItemFallsBackWithoutEmptyGrants()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = new ProgressionOptions(requireItemUnlockedForSpecialGrants: true);
        // Evre 4 yalnızca Landmark_Temperance ile açıldı, TitaniumIngot/TitaniumOre henüz araştırılmadı.
        var snap = new ProgressionSnapshot(unlockedStoryLocations: new[] { "Landmark_Temperance" });
        ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(snap, options);

        var rng = new ScriptedRandomSource(0.05f, 0, 2, 0, 1);
        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
            settings,
            rng,
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options);

        Assert.Equal(ProgressionStage.Stage4_TitaniumElectric, result.ProgressionStage);
        Assert.NotEmpty(result.BonusGrants);
        Assert.DoesNotContain(result.BonusGrants, g => g.ItemName == "TitaniumIngot" || g.ItemName == "TitaniumOre");
    }

    [Fact]
    public void Classifier_IdentifiesSpecificContainerKinds()
    {
        var opts = new BarrelScopeOptions();
        var barrel = new BarrelClassificationInput("Item/Barrel", "Pickup_Floating_Barrel", "Dropper_FloatingBarrel", "", false, true, false, true);
        var crate = new BarrelClassificationInput("Item/Crate", "Pickup_Floating_Box(Clone)", "", "ItemYield_Pickup_Floating_Box", false, true, false, true);
        var landmark = new BarrelClassificationInput("", "Pickup_Landmark_LandmarkCrateWood", "", "", false, true, false, true);

        Assert.Equal(ContainerKind.FloatingBarrel, BarrelClassifierRules.Classify(barrel, opts));
        Assert.Equal(ContainerKind.FloatingCrate, BarrelClassifierRules.Classify(crate, opts));
        Assert.Equal(ContainerKind.LandmarkCrate, BarrelClassifierRules.Classify(landmark, opts));
    }

    [Fact]
    public void RollBonusLoot_ClassicModeWhenProgressionScalingDisabled_PreservesV1Grants()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = new ProgressionOptions(enableProgressionScaling: false);
        ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, options);

        var rng = new ScriptedRandomSource(0.02f, 0, 3); // Tier2: Cooked_Potato, Leather:Raw_GenericMeat, MetalIngot=3
        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
            settings,
            rng,
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options);

        Assert.NotNull(result.Tier);
        Assert.Equal(7, result.Tier!.Multiplier);
        Assert.Null(result.ProgressionStage);
        Assert.Collection(
            result.BonusGrants,
            g => { Assert.Equal("Cooked_Potato", g.ItemName); Assert.Equal(5, g.Amount); },
            g => { Assert.Equal("Leather", g.ItemName); Assert.Equal(2, g.Amount); },
            g => { Assert.Equal("Raw_GenericMeat", g.ItemName); Assert.Equal(3, g.Amount); },
            g => { Assert.Equal("MetalIngot", g.ItemName); Assert.Equal(3, g.Amount); },
            g => { Assert.Equal("Plank", g.ItemName); Assert.Equal(3, g.Amount); },
            g => { Assert.Equal("Plastic", g.ItemName); Assert.Equal(5, g.Amount); });
    }

    [Fact]
    public void TieredRollBonusLoot_Stage1And2CommonFoodsAreNeverBlockedAsSpecialItems()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = new ProgressionOptions(requireItemUnlockedForSpecialGrants: true);

        // Stage 1 sadece Hook_Scrap ile acildi; Cooked_Potato/Cooked_Beet sıradan yemek olarak serbest olmalı
        var stage1Snap = new ProgressionSnapshot(learnedRecipes: new[] { "Hook_Scrap" });
        ProgressionEvaluation eval1 = ProgressionEvaluator.Evaluate(stage1Snap, options);
        Assert.True(ProgressionEvaluator.IsSpecialItemEligible("Cooked_Potato", ProgressionStage.Stage1_SmelterMetal, eval1, options));
        Assert.True(ProgressionEvaluator.IsSpecialItemEligible("Cooked_Beet", ProgressionStage.Stage1_SmelterMetal, eval1, options));

        // Stage 2 sadece Landmark_Vasagatan ile acildi; Cooked_Salmon/Cooked_Catfish serbest olmalı
        var stage2Snap = new ProgressionSnapshot(unlockedStoryLocations: new[] { "Landmark_Vasagatan" });
        ProgressionEvaluation eval2 = ProgressionEvaluator.Evaluate(stage2Snap, options);
        Assert.True(ProgressionEvaluator.IsSpecialItemEligible("Cooked_Salmon", ProgressionStage.Stage2_NavigationCopper, eval2, options));
        Assert.True(ProgressionEvaluator.IsSpecialItemEligible("Cooked_Catfish", ProgressionStage.Stage2_NavigationCopper, eval2, options));

        BarrelLootRollResult roll = BarrelLootEngine.RollBonusLoot(
            settings,
            new ScriptedRandomSource(0.05f, 0, 1, 1, 0),
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval2,
            progressionOptions: options);

        Assert.Contains(roll.BonusGrants, g => g.ItemName == "Cooked_Salmon" && g.Amount == 5);
    }

    [Fact]
    public void TieredRollBonusLoot_DeduplicatesGrantsAndScalesSecondaryAmount()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var options = new ProgressionOptions(requireItemUnlockedForSpecialGrants: false);
        var snap = new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_CookingStand_Smelter_Electric" });
        ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(snap, options);

        // Tekrarlayabilecek bir ozel katalog (Primary ve Fallback/Secondary'de ayni oge)
        var customCatalog = new Dictionary<ProgressionStage, StageLootPool>
        {
            [ProgressionStage.Stage4_TitaniumElectric] = new StageLootPool(
                ProgressionStage.Stage4_TitaniumElectric,
                foodPool: new[] { "Cooked_Potato" },
                primaryMaterialPool: new[] { "Plank" },
                secondaryMaterialPool: new[] { "Plank" },
                leatherMeatPairs: Array.Empty<LeatherMeatPair>())
        };

        // Tier 3 (10x): ingotMin=5, ingotMax=8 => secondary secMin=2, secMax=4
        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
            settings,
            new ScriptedRandomSource(0.005f, 0, 6, 0, 3), // primary Plank=6, secondary Plank=3, +5 Plank = 14 tek satirda birlesmeli
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options,
            stageCatalog: customCatalog);

        int plankGrantCount = result.BonusGrants.Count(g => g.ItemName == "Plank");
        Assert.Equal(1, plankGrantCount);
        Assert.Equal(14, result.BonusGrants.Single(g => g.ItemName == "Plank").Amount);

        // Gercek default Stage4 katalogda Secondary miktari [2..4] araliginda olmali
        BarrelLootRollResult defaultStage4 = BarrelLootEngine.RollBonusLoot(
            settings,
            new ScriptedRandomSource(0.005f, 0, 0, 7, 4, 4),
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: eval,
            progressionOptions: options);

        // Secondary slot (TrashCube / Battery_Advanced / Arrow_Titanium / CircuitBoard / ExplosivePowder) [2..4] arasinda olmali
        ItemGrant secondaryGrant = defaultStage4.BonusGrants.Single(
            g => g.ItemName is "Battery_Advanced" or "Arrow_Titanium" or "CircuitBoard" or "ExplosivePowder" or "TrashCube");
        Assert.InRange(secondaryGrant.Amount, 2, 4);
    }
}
