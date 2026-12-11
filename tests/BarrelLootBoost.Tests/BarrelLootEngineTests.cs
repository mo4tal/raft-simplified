using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace BarrelLootBoost.Tests;

internal sealed class ScriptedRandomSource : IRandomSource
{
    private readonly float _floatRoll;
    private readonly Queue<int> _intQueue;

    public ScriptedRandomSource(float floatRoll, params int[] ints)
    {
        _floatRoll = floatRoll;
        _intQueue = new Queue<int>(ints);
    }

    public float NextFloat01() => _floatRoll;

    public int NextIntInclusive(int minInclusive, int maxInclusive)
    {
        if (minInclusive >= maxInclusive)
        {
            return minInclusive;
        }

        if (_intQueue.Count == 0)
        {
            return minInclusive;
        }

        int next = _intQueue.Dequeue();
        return Math.Clamp(next, minInclusive, maxInclusive);
    }
}

internal sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;

    public SystemRandomSource(int seed)
    {
        _random = new Random(seed);
    }

    public float NextFloat01() => (float)_random.NextDouble();

    public int NextIntInclusive(int minInclusive, int maxInclusive)
    {
        if (minInclusive >= maxInclusive)
        {
            return minInclusive;
        }

        return _random.Next(minInclusive, maxInclusive + 1);
    }
}

public class BarrelLootEngineTests
{
    [Theory]
    [InlineData(0.000000f, "Tier3", 10)]
    [InlineData(0.009999f, "Tier3", 10)]
    [InlineData(0.010000f, "Tier2", 7)]
    [InlineData(0.039999f, "Tier2", 7)]
    [InlineData(0.040000f, "Tier1", 5)]
    [InlineData(0.089999f, "Tier1", 5)]
    [InlineData(0.090000f, null, 1)]
    [InlineData(0.999999f, null, 1)]
    [InlineData(1.000000f, null, 1)]
    public void SelectTier_ExactProbabilityBoundaries(float roll, string? expectedId, int expectedMultiplier)
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        LootTierDefinition? tier = BarrelLootEngine.SelectTier(roll, settings);

        if (expectedId == null)
        {
            Assert.Null(tier);
        }
        else
        {
            Assert.NotNull(tier);
            Assert.Equal(expectedId, tier!.Id);
            Assert.Equal(expectedMultiplier, tier.Multiplier);
        }
    }

    [Fact]
    public void RollBonusLoot_Tier1_GrantsExact5xExtras()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var rng = new ScriptedRandomSource(0.05f, 1, 2); // veg index 1 -> Cooked_Beet, ingot = 2

        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(settings, rng);

        Assert.NotNull(result.Tier);
        Assert.Equal(5, result.Tier!.Multiplier);
        Assert.Collection(
            result.BonusGrants,
            g => { Assert.Equal("Cooked_Beet", g.ItemName); Assert.Equal(5, g.Amount); },
            g => { Assert.Equal("MetalIngot", g.ItemName); Assert.Equal(2, g.Amount); },
            g => { Assert.Equal("Plank", g.ItemName); Assert.Equal(2, g.Amount); },
            g => { Assert.Equal("Plastic", g.ItemName); Assert.Equal(3, g.Amount); });
    }

    [Fact]
    public void RollBonusLoot_Tier2_GrantsExact7xExtrasWithPairedLeatherAndMeat()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var rng = new ScriptedRandomSource(0.02f, 0, 3); // Cooked_Potato, single Leather:Raw_GenericMeat pair, ingot = 3

        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(settings, rng);

        Assert.NotNull(result.Tier);
        Assert.Equal(7, result.Tier!.Multiplier);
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
    public void RollBonusLoot_Tier3_GrantsExact10xExtrasWithPairedLeatherAndMeat()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var rng = new ScriptedRandomSource(0.005f, 1, 7); // Cooked_Beet, single Leather:Raw_GenericMeat pair, ingot = 7

        BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(settings, rng);

        Assert.NotNull(result.Tier);
        Assert.Equal(10, result.Tier!.Multiplier);
        Assert.Collection(
            result.BonusGrants,
            g => { Assert.Equal("Cooked_Beet", g.ItemName); Assert.Equal(8, g.Amount); },
            g => { Assert.Equal("Leather", g.ItemName); Assert.Equal(5, g.Amount); },
            g => { Assert.Equal("Raw_GenericMeat", g.ItemName); Assert.Equal(5, g.Amount); },
            g => { Assert.Equal("MetalIngot", g.ItemName); Assert.Equal(7, g.Amount); },
            g => { Assert.Equal("Plank", g.ItemName); Assert.Equal(5, g.Amount); },
            g => { Assert.Equal("Plastic", g.ItemName); Assert.Equal(8, g.Amount); });
    }

    [Fact]
    public void RollBonusLoot_MonteCarlo_MatchesConfiguredRatesAndRanges()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var rng = new SystemRandomSource(20261211);
        const int trials = 100_000;

        int tier1Count = 0;
        int tier2Count = 0;
        int tier3Count = 0;
        int noneCount = 0;
        var vegSeen = new HashSet<string>();
        var tier1Ingots = new HashSet<int>();
        var tier2Ingots = new HashSet<int>();
        var tier3Ingots = new HashSet<int>();

        for (int i = 0; i < trials; i++)
        {
            BarrelLootRollResult res = BarrelLootEngine.RollBonusLoot(settings, rng);
            if (res.Tier == null)
            {
                noneCount++;
                Assert.Empty(res.BonusGrants);
                continue;
            }

            vegSeen.Add(res.BonusGrants[0].ItemName);
            ItemGrant ingotGrant = res.BonusGrants.Single(g => g.ItemName == "MetalIngot");

            switch (res.Tier.Id)
            {
                case "Tier1":
                    tier1Count++;
                    Assert.InRange(ingotGrant.Amount, 1, 2);
                    tier1Ingots.Add(ingotGrant.Amount);
                    break;
                case "Tier2":
                    tier2Count++;
                    Assert.InRange(ingotGrant.Amount, 2, 3);
                    tier2Ingots.Add(ingotGrant.Amount);
                    break;
                case "Tier3":
                    tier3Count++;
                    Assert.InRange(ingotGrant.Amount, 5, 8);
                    tier3Ingots.Add(ingotGrant.Amount);
                    break;
                default:
                    Assert.Fail($"Unexpected tier ID: {res.Tier.Id}");
                    break;
            }
        }

        Assert.InRange((double)tier3Count / trials, 0.007, 0.013);
        Assert.InRange((double)tier2Count / trials, 0.027, 0.033);
        Assert.InRange((double)tier1Count / trials, 0.047, 0.053);
        Assert.InRange((double)noneCount / trials, 0.905, 0.915);
        Assert.Contains("Cooked_Potato", vegSeen);
        Assert.Contains("Cooked_Beet", vegSeen);
        Assert.Equal(new[] { 1, 2 }, tier1Ingots.OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 2, 3 }, tier2Ingots.OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 5, 6, 7, 8 }, tier3Ingots.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void RollBonusLoot_PairedLeatherAndMeatAlwaysStayPaired()
    {
        BarrelLootSettings baseDefaults = BarrelLootSettings.CreateDefault();
        var customSettings = new BarrelLootSettings(
            baseDefaults.Tier1,
            baseDefaults.Tier2,
            baseDefaults.Tier3,
            baseDefaults.CookedVegetablePool,
            BarrelLootEngine.ParseLeatherMeatPairs("LeatherA:MeatA, LeatherB:MeatB"));

        BarrelLootRollResult r0 = BarrelLootEngine.RollBonusLoot(customSettings, new ScriptedRandomSource(0.02f, 0, 0, 2));
        Assert.Equal("LeatherA", r0.BonusGrants[1].ItemName);
        Assert.Equal("MeatA", r0.BonusGrants[2].ItemName);

        BarrelLootRollResult r1 = BarrelLootEngine.RollBonusLoot(customSettings, new ScriptedRandomSource(0.02f, 0, 1, 2));
        Assert.Equal("LeatherB", r1.BonusGrants[1].ItemName);
        Assert.Equal("MeatB", r1.BonusGrants[2].ItemName);
    }

    [Fact]
    public void NormalizeRange_SwapsInvertedBoundsAndClampsNegative()
    {
        Assert.Equal((2, 5), BarrelLootEngine.NormalizeRange(5, 2));
        Assert.Equal((0, 3), BarrelLootEngine.NormalizeRange(3, -4));
    }

    [Fact]
    public void SelectTier_ScalesChancesProportionallyWhenSumExceedsOne()
    {
        BarrelLootSettings d = BarrelLootSettings.CreateDefault();
        var inflated = new BarrelLootSettings(
            new LootTierDefinition("Tier1", "5x", 0.50f, 5, 5, 0, 0, 1, 2, 2, 3),
            new LootTierDefinition("Tier2", "7x", 0.50f, 7, 5, 2, 3, 2, 3, 3, 5),
            new LootTierDefinition("Tier3", "10x", 1.00f, 10, 8, 5, 5, 5, 8, 5, 8),
            d.CookedVegetablePool,
            d.LeatherMeatPairs);

        // Total 2.0 => scaled: Tier3=0.50 [0,0.5), Tier2=0.25 [0.5,0.75), Tier1=0.25 [0.75,1.0)
        Assert.Equal("Tier3", BarrelLootEngine.SelectTier(0.25f, inflated)?.Id);
        Assert.Equal("Tier2", BarrelLootEngine.SelectTier(0.60f, inflated)?.Id);
        Assert.Equal("Tier1", BarrelLootEngine.SelectTier(0.85f, inflated)?.Id);
    }

    [Fact]
    public void SafeMultiplyAmount_ClampsAndHandlesEdgeCases()
    {
        Assert.Equal(10, BarrelLootEngine.SafeMultiplyAmount(2, 5));
        Assert.Equal(999, BarrelLootEngine.SafeMultiplyAmount(500_000_000, 10, 999));
        Assert.Equal(3, BarrelLootEngine.SafeMultiplyAmount(3, 1));
        Assert.Equal(0, BarrelLootEngine.SafeMultiplyAmount(0, 10));
        Assert.Equal(-1, BarrelLootEngine.SafeMultiplyAmount(-1, 5));
    }

    [Theory]
    [InlineData("Item/Barrel", "Pickup_Floating_Barrel(Clone)", "Dropper_FloatingBarrel", "ItemYield_Pickup_Floating_Barrel", true)]
    [InlineData("Item/Crate", "Pickup_Floating_Box(Clone)", "", "ItemYield_Pickup_Floating_Box", true)]
    [InlineData("", "Pickup_Landmark_LandmarkCrateWood", "Dropper_Landmark_RandomLoot_Materials", "", true)]
    [InlineData("", "Pickup_Landmark_LandmarkCrateRaft", "Dropper_LandmarkCrate_Raft", "", true)]
    [InlineData("", "Pickup_Landmark_LandmarkCrateMetal", "Dropper_LandmarkCrate_Metal", "", true)]
    [InlineData("Item/Plank", "Pickup_Floating_Plank", "", "ItemYield_Pickup_Plank", false)]
    [InlineData("", "Pickup_DropBox", "", "", false)]
    [InlineData("", "Game/ExplosiveBarrel", "Dropper_FloatingBarrel", "", false)]
    [InlineData("", "Pickup_Landmark_MarketGood_Banana_CrateBig02", "", "", false)]
    [InlineData("", "Pickup_Landmark_LandmarkCrate_Treasure_Briefcase", "Dropper_LandmarkCrate_TangaroaBriefcase", "", false)]
    [InlineData("", "Pickup_Landmark_LandmarkCrate_Treasure_Safe", "Dropper_LandmarkCrate_TangaroaSafe", "", false)]
    public void ClassifierRules_IdentifiesAllBarrelVarietiesAndRejectsExclusions(
        string term,
        string objectName,
        string dropperName,
        string yieldName,
        bool expected)
    {
        var input = new BarrelClassificationInput(
            pickupTerm: term,
            objectName: objectName,
            dropperAssetName: dropperName,
            yieldAssetName: yieldName,
            isDropped: false,
            isDefaultPickupType: true,
            hasValidItemInstance: false,
            hasLootSource: true);

        Assert.Equal(expected, BarrelClassifierRules.IsTargetBarrel(input, new BarrelScopeOptions()));
    }

    [Fact]
    public void ClassifierRules_RespectsScopeTogglesAndStateGuards()
    {
        var boxInput = new BarrelClassificationInput(
            "Item/Crate",
            "Pickup_Floating_Box(Clone)",
            "",
            "ItemYield_Pickup_Floating_Box",
            isDropped: false,
            isDefaultPickupType: true,
            hasValidItemInstance: false,
            hasLootSource: true);

        Assert.False(BarrelClassifierRules.IsTargetBarrel(
            boxInput,
            new BarrelScopeOptions(includeFloatingBarrels: true, includeFloatingCrates: false, includeLandmarkCrates: true)));

        var droppedBarrel = new BarrelClassificationInput(
            "Item/Barrel",
            "Pickup_Floating_Barrel",
            "Dropper_FloatingBarrel",
            "ItemYield_Pickup_Floating_Barrel",
            isDropped: true,
            isDefaultPickupType: true,
            hasValidItemInstance: false,
            hasLootSource: true);

        Assert.False(BarrelClassifierRules.IsTargetBarrel(droppedBarrel, new BarrelScopeOptions()));

        var itemInstanceBarrel = new BarrelClassificationInput(
            "Item/Barrel",
            "Pickup_DropBox",
            "",
            "",
            isDropped: false,
            isDefaultPickupType: true,
            hasValidItemInstance: true,
            hasLootSource: true);

        Assert.False(BarrelClassifierRules.IsTargetBarrel(itemInstanceBarrel, new BarrelScopeOptions()));

        var customMatch = new BarrelClassificationInput(
            "",
            "Pickup_Custom_SpecialCask",
            "",
            "",
            isDropped: false,
            isDefaultPickupType: true,
            hasValidItemInstance: false,
            hasLootSource: true);

        Assert.True(BarrelClassifierRules.IsTargetBarrel(
            customMatch,
            new BarrelScopeOptions(extraNamePatterns: new[] { "SpecialCask" })));
    }
}
