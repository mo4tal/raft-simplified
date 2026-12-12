using RaftSimplified.StackSizeBoost.Core;
using Xunit;

namespace StackSizeBoost.Tests;

public class StackSizeEngineTests
{
    [Theory]
    [InlineData(2, 5)]
    [InlineData(4, 10)]
    [InlineData(5, 15)]
    [InlineData(10, 25)]
    [InlineData(15, 40)]
    [InlineData(20, 50)]
    [InlineData(30, 75)]
    [InlineData(40, 100)]
    public void ComputeTargetStackSize_Default25xRoundsToCleanMultiplesOfFive(int vanilla, int expected)
    {
        StackBoostSettings settings = StackBoostSettings.CreateDefault();
        var item = new StackItemDescriptor(1, "Plank", vanilla);

        int actual = StackSizeEngine.ComputeTargetStackSize(item, settings);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ComputeTargetStackSize_NeverModifiesToolsEquipmentBlueprintsOrMultiUseItems()
    {
        var settings = new StackBoostSettings(
            globalMultiplier: 3.0f,
            itemOverrides: new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Hook_Plastic"] = 50,
                ["Blueprint_Engine"] = 10,
                ["DevHat"] = 20,
            });

        var nonStackableTool = new StackItemDescriptor(10, "Hook_Plastic", vanillaStackSize: 1, maxUses: 60);
        var blueprint = new StackItemDescriptor(11, "Blueprint_Engine", vanillaStackSize: 1, isBlueprint: true);
        var equipment = new StackItemDescriptor(12, "DevHat", vanillaStackSize: 1, isEquipment: true);
        var multiUseStackable = new StackItemDescriptor(13, "PlasticBottle_Water", vanillaStackSize: 5, maxUses: 5);

        Assert.Equal(1, StackSizeEngine.ComputeTargetStackSize(nonStackableTool, settings));
        Assert.Equal(1, StackSizeEngine.ComputeTargetStackSize(blueprint, settings));
        Assert.Equal(1, StackSizeEngine.ComputeTargetStackSize(equipment, settings));
        Assert.Equal(5, StackSizeEngine.ComputeTargetStackSize(multiUseStackable, settings));

        var allowMultiUse = new StackBoostSettings(globalMultiplier: 2.0f, excludeMultiUseItems: false);
        Assert.Equal(10, StackSizeEngine.ComputeTargetStackSize(multiUseStackable, allowMultiUse));
    }

    [Theory]
    [InlineData("2.5", 2.5f, false)]
    [InlineData("2,5", 2.5f, false)]
    [InlineData(" 3.0x ", 3.0f, false)]
    [InlineData("-1", 2.5f, true)]
    [InlineData("abc", 2.5f, true)]
    [InlineData("", 2.5f, true)]
    [InlineData("999", 500f, true)]
    public void ParsePositiveFloat_HandlesDotCommaXAndInvalidBounds(
        string raw,
        float expected,
        bool expectedWarn)
    {
        float actual = StackSizeEngine.ParsePositiveFloat(raw, fallback: 2.5f, minAllowed: 0.1f, maxAllowed: 500f, out bool warned);

        Assert.Equal(expectedWarn, warned);
        Assert.InRange(actual, expected - 0.0001f, expected + 0.0001f);
    }

    [Fact]
    public void ComputeTargetStackSize_RespectsOverridesExclusionsMaxClampAndMinFloor()
    {
        Dictionary<string, int> overrides = StackSizeEngine.ParseItemOverrides("Plank:120, Plastic:9999, Invalid:-5");
        HashSet<string> excluded = StackSizeEngine.ParseCsvSet("Stone, Sand");

        var settings = new StackBoostSettings(
            globalMultiplier: 2.5f,
            maxStackSize: 250,
            minimumBoostedStackSize: 30,
            excludedItems: excluded,
            itemOverrides: overrides);

        Assert.Equal(120, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(1, "Plank", 20), settings));
        Assert.Equal(250, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(2, "Plastic", 20), settings));
        Assert.Equal(20, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(3, "Stone", 20), settings));
        Assert.Equal(30, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(4, "Clay", 5), settings)); // 5*2.5=15 -> floor 30
    }

    [Fact]
    public void ComputeTargetStackSize_AppliesCategoryMultipliersAndRawRoundingOption()
    {
        var settings = new StackBoostSettings(
            globalMultiplier: 2.0f,
            roundToMultipleOfFive: false,
            maxStackSize: 200,
            resourceCategoryMultiplier: 1.5f,
            foodCategoryMultiplier: 1.0f,
            placeableCategoryMultiplier: 0.75f,
            ammunitionCategoryMultiplier: 2.0f);

        Assert.Equal(60, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(1, "MetalIngot", 20, category: ItemStackCategory.Resource), settings));
        Assert.Equal(40, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(2, "Cooked_Potato", 20, category: ItemStackCategory.Food), settings));
        Assert.Equal(15, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(3, "Placeable_Torch", 10, category: ItemStackCategory.Placeable), settings));
        Assert.Equal(120, StackSizeEngine.ComputeTargetStackSize(new StackItemDescriptor(4, "Arrow_Metal", 30, category: ItemStackCategory.Ammunition), settings));
    }

    [Theory]
    [InlineData("/stackstats", true, "")]
    [InlineData("  /StackStats  ", true, "")]
    [InlineData("/stackstats reload", true, "reload")]
    [InlineData("/STACKSTATS   ReLoAd ", true, "reload")]
    [InlineData("/stackstats info", true, "info")]
    [InlineData("/stackstatsfoo", false, "")]
    [InlineData("/barrelstats", false, "")]
    [InlineData("", false, "")]
    [InlineData("   ", false, "")]
    [InlineData(null, false, "")]
    public void TryParseChatCommand_ParsesStatsAndReloadCaseInsensitively(
        string? raw,
        bool expectedMatched,
        string expectedSubCommand)
    {
        bool matched = StackSizeEngine.TryParseChatCommand(raw, out string subCommand);

        Assert.Equal(expectedMatched, matched);
        Assert.Equal(expectedSubCommand, subCommand);
    }

    [Theory]
    [InlineData(20, 50, 50)]
    [InlineData(50, 50, 50)]
    [InlineData(50, 20, 20)]
    [InlineData(20, 0, 20)]
    [InlineData(20, -1, 20)]
    [InlineData(1, 1, 1)]
    public void ResolveSynchronizedStackSize_UsesPositiveBaseStackOrFallsBackToInstance(
        int currentInstanceStackSize,
        int baseItemStackSize,
        int expected)
    {
        int actual = StackSizeEngine.ResolveSynchronizedStackSize(currentInstanceStackSize, baseItemStackSize);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FormatDisplayTurkish_PreservesNaturalTurkishOrDegradesWithoutTofuBoxes()
    {
        const string msg = "<color=#E6B86A>[StackSizeBoost v1.3.6]</color> Yığın çarpanı: 2.5x | Güncellenen: 142/310 | Örnek: Kalas 20→50 | Eldeki: Yok";
        Assert.Same(msg, StackSizeEngine.FormatDisplayTurkish(msg, supportsTurkishUnicode: true));

        string degraded = StackSizeEngine.FormatDisplayTurkish(msg, supportsTurkishUnicode: false);
        Assert.Equal(
            "<color=#E6B86A>[StackSizeBoost v1.3.6]</color> Yigin carpani: 2.5x | Guncellenen: 142/310 | Ornek: Kalas 20->50 | Eldeki: Yok",
            degraded);

        const string extended = "→ • ✓ — – … “Yığın” ’âîû’";
        Assert.Equal("-> * OK - - ... \"Yigin\" 'aiu'", StackSizeEngine.FormatDisplayTurkish(extended, supportsTurkishUnicode: false));

        const string asciiOnly = "[StackSizeBoost] Plank 20->50";
        Assert.Same(asciiOnly, StackSizeEngine.FormatDisplayTurkish(asciiOnly, supportsTurkishUnicode: false));
    }

    [Theory]
    [InlineData(0.5, 1)]
    [InlineData(1.0, 1)]
    [InlineData(7.49, 5)]
    [InlineData(7.5, 10)]
    [InlineData(12.49, 10)]
    [InlineData(12.5, 15)]
    [InlineData(37.5, 40)]
    public void RoundToNearestFiveUpOnTie_HandlesExactHalfMultiplesDeterministically(double raw, int expected)
    {
        Assert.Equal(expected, StackSizeEngine.RoundToNearestFiveUpOnTie(raw));
    }

    [Theory]
    [InlineData("/stackstats help", "help")]
    [InlineData("/stackstats YARDIM", "yardim")]
    public void TryParseChatCommand_ParsesHelpSubcommands(string raw, string expectedSub)
    {
        Assert.True(StackSizeEngine.TryParseChatCommand(raw, out string actualSub));
        Assert.Equal(expectedSub, actualSub);
    }
}
