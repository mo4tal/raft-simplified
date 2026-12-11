using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace BarrelLootBoost.Tests;

public class ChannelAndChunkTests
{
    [Fact]
    public void SplitIntoStackChunks_SplitsEvenlyAndHandlesRemaindersAndEdgeCases()
    {
        Assert.Equal(new[] { 20, 20, 20 }, BarrelLootEngine.SplitIntoStackChunks(60, 20));
        Assert.Equal(new[] { 50, 5 }, BarrelLootEngine.SplitIntoStackChunks(55, 50));
        Assert.Equal(new[] { 7 }, BarrelLootEngine.SplitIntoStackChunks(7, 20));
        Assert.Equal(new[] { 1, 1, 1 }, BarrelLootEngine.SplitIntoStackChunks(3, 0));
        Assert.Equal(new[] { 1, 1 }, BarrelLootEngine.SplitIntoStackChunks(2, -5));
        Assert.Empty(BarrelLootEngine.SplitIntoStackChunks(0, 20));
        Assert.Empty(BarrelLootEngine.SplitIntoStackChunks(-10, 20));
    }

    [Fact]
    public void ChannelLootSessionTracker_ReusesSessionAcrossTicksAndGrantsOnce()
    {
        var tracker = new ChannelLootSessionTracker();
        int rollCalls = 0;

        ChannelLootSession s1 = tracker.GetOrCreateSession(
            101,
            "Pickup_Landmark_LandmarkCrateWood",
            () =>
            {
                rollCalls++;
                BarrelLootRollResult res = BarrelLootEngine.RollBonusLoot(
                    BarrelLootSettings.CreateDefault(),
                    new ScriptedRandomSource(0.05f, 0, 1));
                return (res, null);
            },
            out bool created1);

        Assert.True(created1);
        Assert.Equal(1, rollCalls);
        Assert.NotNull(s1.RollResult.Tier);

        ChannelLootSession s2 = tracker.GetOrCreateSession(
            101,
            "Pickup_Landmark_LandmarkCrateWood",
            () =>
            {
                rollCalls++;
                return (new BarrelLootRollResult(null, Array.Empty<ItemGrant>()), null);
            },
            out bool created2);

        Assert.False(created2);
        Assert.Equal(1, rollCalls);
        Assert.Same(s1, s2);
        Assert.True(tracker.TryGetSession(101, out ChannelLootSession? peeked));
        Assert.Same(s1, peeked);

        Assert.True(tracker.TryMarkExtrasGranted(101, out ChannelLootSession? granted));
        Assert.Same(s1, granted);
        Assert.True(granted!.ExtrasGranted);
        Assert.False(tracker.TryGetSession(101, out _));
        Assert.False(tracker.TryMarkExtrasGranted(101, out _));
    }

    [Fact]
    public void ChannelLootSessionTracker_EvictsOldestWhenCapacityExceededAndSupportsClear()
    {
        var tracker = new ChannelLootSessionTracker(maxEntries: 3);

        for (int i = 1; i <= 4; i++)
        {
            int id = i;
            tracker.GetOrCreateSession(
                id,
                $"Crate_{id}",
                () => (new BarrelLootRollResult(null, Array.Empty<ItemGrant>()), null),
                out _);
        }

        Assert.Equal(3, tracker.Count);
        Assert.False(tracker.TryGetSession(1, out _));
        Assert.True(tracker.TryGetSession(2, out _));
        Assert.True(tracker.TryGetSession(3, out _));
        Assert.True(tracker.TryGetSession(4, out _));

        tracker.Clear();
        Assert.Equal(0, tracker.Count);
        Assert.False(tracker.TryGetSession(4, out _));
    }

    [Theory]
    [InlineData("", "Pickup_Landmark_Barrel_01", "", "", true, ContainerKind.LandmarkCrate)]
    [InlineData("", "Pickup_Landmark_Box_02", "", "", true, ContainerKind.LandmarkCrate)]
    [InlineData("", "Pickup_Landmark_Crate_03", "", "", true, ContainerKind.LandmarkCrate)]
    [InlineData("", "Pickup_Landmark_Barrel_01", "", "", false, ContainerKind.Unknown)]
    [InlineData("Item/Crate", "GenericPickup", "", "", true, ContainerKind.FloatingCrate)]
    [InlineData("", "Pickup_FloatingCrate_01", "", "", true, ContainerKind.FloatingCrate)]
    [InlineData("", "Pickup_FloatingBox_01", "", "", true, ContainerKind.FloatingCrate)]
    [InlineData("", "Pickup_Normal_Crate", "Dropper_Explosive_01", "", true, ContainerKind.Unknown)]
    [InlineData("", "Pickup_Normal_Crate", "", "Yield_Briefcase_01", true, ContainerKind.Unknown)]
    [InlineData("", "Pickup_Normal_Crate", "", "Yield_Safe_01", true, ContainerKind.Unknown)]
    public void ClassifierRules_PrioritizesLandmarkBeforeBarrelAndChecksAllSourcesForExclusions(
        string term,
        string objectName,
        string dropperName,
        string yieldName,
        bool includeLandmarkCrates,
        ContainerKind expected)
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

        var scope = new BarrelScopeOptions(
            includeFloatingBarrels: true,
            includeFloatingCrates: true,
            includeLandmarkCrates: includeLandmarkCrates);

        Assert.Equal(expected, BarrelClassifierRules.Classify(input, scope));
    }

    [Theory]
    [InlineData("/barrelstats", true, "")]
    [InlineData("  /BARRELSTATS  ", true, "")]
    [InlineData("/barrelstats test", true, "test")]
    [InlineData("/BarrelStats   TEST ", true, "test")]
    [InlineData("/barrelstats reset", true, "reset")]
    [InlineData("/BARRELSTATS ReSeT", true, "reset")]
    [InlineData("/barrelstats2", false, "")]
    [InlineData("/barrelstats unknown", false, "")]
    [InlineData("barrelstats", false, "")]
    [InlineData("", false, "")]
    [InlineData(null, false, "")]
    public void TryParseChatCommand_ParsesSupportedCommandsCaseInsensitively(
        string? message,
        bool expectedMatched,
        string expectedSubCommand)
    {
        bool matched = BarrelLootEngine.TryParseChatCommand(message, out string subCommand);

        Assert.Equal(expectedMatched, matched);
        Assert.Equal(expectedSubCommand, subCommand);
    }
}
