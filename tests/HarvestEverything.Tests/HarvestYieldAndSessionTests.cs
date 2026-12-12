using RaftSimplified.HarvestEverything.Core;
using Xunit;

namespace RaftSimplified.HarvestEverything.Tests;

public sealed class HarvestYieldAndSessionTests
{
    private static readonly HashSet<string> ValidRaftItems = new(StringComparer.Ordinal)
    {
        "Plank",
        "Thatch",
        "Rope",
        "VineGoo",
        "Stone",
        "Clay",
        "Sand",
        "MetalOre",
        "Scrap",
        "Bolt",
        "Hinge",
        "Nail",
        "Plastic",
        "Glass",
        "Seed_Palm",
        "Seed_Mango",
        "Seed_Banana",
        "Seed_Birch",
        "Seed_Pine",
        "Coconut",
        "Mango",
        "Banana",
    };

    [Fact]
    public void SanitizeVolume_HandlesZeroNegativeNaNInfinityAndHugeBounds()
    {
        Assert.Equal(0f, HarvestYieldCalculator.SanitizeVolume(0f, 1f, 1f));
        Assert.Equal(0f, HarvestYieldCalculator.SanitizeVolume(-2f, 1f, 1f));
        Assert.Equal(0f, HarvestYieldCalculator.SanitizeVolume(float.NaN, 2f, 2f));
        Assert.Equal(0f, HarvestYieldCalculator.SanitizeVolume(float.PositiveInfinity, 2f, 2f));
        Assert.Equal(0f, HarvestYieldCalculator.SanitizeVolume(2f, float.NegativeInfinity, 2f));

        float huge = HarvestYieldCalculator.SanitizeVolume(1e20f, 1e20f, 1e20f);
        Assert.False(float.IsInfinity(huge));
        Assert.False(float.IsNaN(huge));
        Assert.Equal(1e9f, huge);
    }

    [Fact]
    public void CalculateRequiredHits_ScalesMonotonicallyWithBoundsVolumeWithin2To8()
    {
        int tinyBush = HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Foliage, 0.2f);
        int smallCrate = HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Crate, 1.0f);
        int medTree = HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Wood, 12.0f);
        int largeBoulder = HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Stone, 80.0f);
        int hugeMetal = HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Metal, 250.0f);

        Assert.Equal(2, tinyBush);
        Assert.Equal(3, smallCrate);
        Assert.Equal(5, medTree);
        Assert.Equal(8, largeBoulder);
        Assert.Equal(8, hugeMetal);

        Assert.True(tinyBush <= smallCrate);
        Assert.True(smallCrate <= medTree);
        Assert.True(medTree <= largeBoulder);
    }

    [Fact]
    public void CalculateRequiredHits_ClampsExtremeMultipliersAndNaN()
    {
        var nanOpts = new HarvestBalanceOptions { MinHits = 2, MaxHits = 8, HitCountMultiplier = float.NaN };
        Assert.InRange(HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Wood, 5f, nanOpts), 2, 8);

        var hugeOpts = new HarvestBalanceOptions { MinHits = 2, MaxHits = 8, HitCountMultiplier = 999f };
        Assert.Equal(8, HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Wood, 5f, hugeOpts));

        var tinyOpts = new HarvestBalanceOptions { MinHits = 2, MaxHits = 8, HitCountMultiplier = 0.001f };
        Assert.Equal(2, HarvestYieldCalculator.CalculateRequiredHits(HarvestMaterialKind.Wood, 5f, tinyOpts));
    }

    [Fact]
    public void IsToolCompatible_RespectsAllThreeModes()
    {
        Assert.False(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.None,
            HarvestMaterialKind.Wood,
            ToolCompatibilityMode.AllHarvestTools));

        // AllHarvestTools
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Shovel,
            HarvestMaterialKind.Stone,
            ToolCompatibilityMode.AllHarvestTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Hook,
            HarvestMaterialKind.Metal,
            ToolCompatibilityMode.AllHarvestTools));

        // AxeOnly
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Axe,
            HarvestMaterialKind.Stone,
            ToolCompatibilityMode.AxeOnly));
        Assert.False(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Machete,
            HarvestMaterialKind.Foliage,
            ToolCompatibilityMode.AxeOnly));

        // MaterialMatchedTools
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Axe,
            HarvestMaterialKind.Wood,
            ToolCompatibilityMode.MaterialMatchedTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Machete,
            HarvestMaterialKind.Foliage,
            ToolCompatibilityMode.MaterialMatchedTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Shovel,
            HarvestMaterialKind.Stone,
            ToolCompatibilityMode.MaterialMatchedTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Hook,
            HarvestMaterialKind.Metal,
            ToolCompatibilityMode.MaterialMatchedTools));
        Assert.False(HarvestYieldCalculator.IsToolCompatible(
            HarvestToolKind.Machete,
            HarvestMaterialKind.Stone,
            ToolCompatibilityMode.MaterialMatchedTools));
    }

    [Theory]
    [InlineData(HarvestMaterialKind.Wood, TreeSubSpecies.Palm, "Plank")]
    [InlineData(HarvestMaterialKind.Foliage, TreeSubSpecies.None, "Thatch")]
    [InlineData(HarvestMaterialKind.Crate, TreeSubSpecies.None, "Plank")]
    [InlineData(HarvestMaterialKind.Stone, TreeSubSpecies.None, "Stone")]
    [InlineData(HarvestMaterialKind.Metal, TreeSubSpecies.None, "Scrap")]
    [InlineData(HarvestMaterialKind.Plastic, TreeSubSpecies.None, "Plastic")]
    [InlineData(HarvestMaterialKind.Glass, TreeSubSpecies.None, "Glass")]
    public void BuildTotalYieldPlan_ProducesValidRaftItemNamesAndConservesTotalAcrossHits(
        HarvestMaterialKind kind,
        TreeSubSpecies subSpecies,
        string expectedPrimaryItem)
    {
        for (uint seed = 1; seed <= 25; seed++)
        {
            IReadOnlyList<HarvestYieldEntry> totalPlan = HarvestYieldCalculator.BuildTotalYieldPlan(
                kind,
                subSpecies,
                requiredHits: 5,
                yieldMultiplier: 1.25f,
                deterministicSeed: seed * 7919u);

            Assert.NotEmpty(totalPlan);
            Assert.Equal(expectedPrimaryItem, totalPlan[0].ItemUniqueName);

            foreach (HarvestYieldEntry entry in totalPlan)
            {
                Assert.Contains(entry.ItemUniqueName, ValidRaftItems);
                Assert.True(entry.Amount > 0);
            }

            IReadOnlyList<HarvestYieldEntry>[] perHit = HarvestYieldCalculator.DistributeYieldAcrossHits(totalPlan, 5);
            Assert.Equal(5, perHit.Length);

            var expectedTotals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (HarvestYieldEntry e in totalPlan)
            {
                expectedTotals[e.ItemUniqueName] = expectedTotals.GetValueOrDefault(e.ItemUniqueName) + e.Amount;
            }

            var distributedTotals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (IReadOnlyList<HarvestYieldEntry> slice in perHit)
            {
                foreach (HarvestYieldEntry e in slice)
                {
                    distributedTotals[e.ItemUniqueName] = distributedTotals.GetValueOrDefault(e.ItemUniqueName) + e.Amount;
                }
            }

            Assert.Equal(expectedTotals, distributedTotals);
        }
    }

    [Fact]
    public void SplitIntoStackChunks_NeverOverflowsStackSize()
    {
        Assert.Empty(HarvestYieldCalculator.SplitIntoStackChunks(0, 20));
        Assert.Empty(HarvestYieldCalculator.SplitIntoStackChunks(-5, 20));
        Assert.Equal(new[] { 12 }, HarvestYieldCalculator.SplitIntoStackChunks(12, 20));
        Assert.Equal(new[] { 20 }, HarvestYieldCalculator.SplitIntoStackChunks(20, 20));
        Assert.Equal(new[] { 20, 20, 5 }, HarvestYieldCalculator.SplitIntoStackChunks(45, 20));
        Assert.Equal(new[] { 1, 1, 1 }, HarvestYieldCalculator.SplitIntoStackChunks(3, 1));
        Assert.Equal(new[] { 1, 1, 1 }, HarvestYieldCalculator.SplitIntoStackChunks(3, 0));
    }

    [Fact]
    public void ComputeDurabilityLoss_BoundsAndDisablesCleanly()
    {
        Assert.Equal(0, HarvestYieldCalculator.ComputeDurabilityLoss(consumeDurability: false, 1.0f));
        Assert.Equal(1, HarvestYieldCalculator.ComputeDurabilityLoss(consumeDurability: true, 1.0f));
        Assert.Equal(1, HarvestYieldCalculator.ComputeDurabilityLoss(consumeDurability: true, float.NaN));
        Assert.Equal(0, HarvestYieldCalculator.ComputeDurabilityLoss(consumeDurability: true, 0f));
        Assert.Equal(5, HarvestYieldCalculator.ComputeDurabilityLoss(consumeDurability: true, 99f));
    }

    [Fact]
    public void HarvestSessionTracker_TracksMultiHitDepletionTimeoutAndBoundedEviction()
    {
        var tracker = new HarvestSessionTracker(
            maxClassificationCacheEntries: 16,
            maxActiveSessions: 8,
            sessionTimeoutSeconds: 30f);

        HarvestClassificationResult rockClass = HarvestClassificationResult.Accepted(
            HarvestMaterialKind.Stone,
            TreeSubSpecies.None,
            sanitizedVolume: 3.5f,
            recommendedHits: 4);

        // 4 vuruşluk yaşam döngüsü
        for (int hit = 1; hit <= 4; hit++)
        {
            HarvestHitOutcome outcome = tracker.RegisterHit(
                targetInstanceId: 500,
                classification: rockClass,
                yieldMultiplier: 1.0f,
                deterministicSeed: 42u,
                nowSeconds: 10f + hit);

            Assert.Equal(4, outcome.TotalHitsRequired);
            Assert.Equal(hit, outcome.CurrentHits);
            Assert.Equal(4 - hit, outcome.RemainingHits);
            Assert.Equal(hit == 4, outcome.IsBroken);
        }

        Assert.Equal(0, tracker.ActiveSessionCount);

        // Zaman aşımı (stale session reset) testi
        HarvestHitOutcome firstHit = tracker.RegisterHit(600, rockClass, 1.0f, 99u, nowSeconds: 100f);
        Assert.Equal(3, firstHit.RemainingHits);

        tracker.GetTargetProgress(600, rockClass, nowSeconds: 150f, out int remAfterTimeout, out int totalAfterTimeout);
        Assert.Equal(4, remAfterTimeout);
        Assert.Equal(4, totalAfterTimeout);

        // Kapasite sınırı (bounded FIFO eviction) testi
        for (int i = 0; i < 40; i++)
        {
            tracker.StoreClassification(1000 + i, rockClass);
            tracker.RegisterHit(2000 + i, rockClass, 1.0f, (uint)i, nowSeconds: 200f);
        }

        Assert.True(tracker.CachedClassificationCount <= 16);
        Assert.True(tracker.ActiveSessionCount <= 8);

        tracker.ClearAll();
        Assert.Equal(0, tracker.CachedClassificationCount);
        Assert.Equal(0, tracker.ActiveSessionCount);
    }

    [Fact]
    public void HarvestSyncProtocol_EncodesDecodesAndMatchesPositionsAccurately()
    {
        PropBreakSyncMessage original = PropBreakSyncMessage.FromLocalPosition(
            landmarkUniqueIndex: 45u,
            objectName: "SmallRock_03",
            localX: -12.346f,
            localY: 4.082f,
            localZ: 88.901f);

        string wire = HarvestSyncProtocol.Encode(original);
        Assert.True(HarvestSyncProtocol.TryDecode(wire, out PropBreakSyncMessage decoded));
        Assert.Equal(original, decoded);

        Assert.True(HarvestSyncProtocol.MatchesLocalPosition(
            decoded,
            "smallrock_03",
            -12.31f,
            4.10f,
            88.95f));

        Assert.False(HarvestSyncProtocol.MatchesLocalPosition(
            decoded,
            "SmallRock_03",
            -10.0f,
            4.10f,
            88.95f));

        Assert.False(HarvestSyncProtocol.TryDecode("Merhaba arkadaslar!", out _));
        Assert.False(HarvestSyncProtocol.TryDecode("[RSH|1|BREAK|bozuk|veri]", out _));
    }

    [Fact]
    public void HarvestHudTextTable_ReturnsCachedTurkishInstancesWithZeroAllocations()
    {
        string first = HarvestHudTextTable.GetTargetReadout(HarvestMaterialKind.Wood, 3, 5);
        string second = HarvestHudTextTable.GetTargetReadout(HarvestMaterialKind.Wood, 3, 5);

        Assert.Same(first, second);
        Assert.Contains("Ahşap", first);
        Assert.Contains("3/5", first);

        Assert.Equal("Çevre Hasadı: Açık", HarvestHudTextTable.ModeEnabledToast);
        Assert.Equal("Çevre Hasadı: Kapalı", HarvestHudTextTable.ModeProtectedToast);

        Assert.Equal("Nesne", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.None));
        Assert.Equal("Ahşap", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Wood));
        Assert.Equal("Bitki", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Foliage));
        Assert.Equal("Kasa", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Crate));
        Assert.Equal("Kaya", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Stone));
        Assert.Equal("Hurda", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Metal));
        Assert.Equal("Plastik", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Plastic));
        Assert.Equal("Cam", HarvestHudTextTable.GetMaterialLabel(HarvestMaterialKind.Glass));

        foreach (HarvestMaterialKind kind in Enum.GetValues<HarvestMaterialKind>())
        {
            Assert.DoesNotContain("/", HarvestHudTextTable.GetMaterialLabel(kind));
        }
    }
}
