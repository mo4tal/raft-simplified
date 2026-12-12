using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public interface IRandomSource
{
    /// <summary>Returns a float in [0.0, 1.0).</summary>
    float NextFloat01();

    /// <summary>Returns an integer in [minInclusive, maxInclusive].</summary>
    int NextIntInclusive(int minInclusive, int maxInclusive);
}

public sealed class ItemGrant
{
    public string ItemName { get; }
    public int Amount { get; }

    public ItemGrant(string itemName, int amount)
    {
        ItemName = itemName ?? throw new ArgumentNullException(nameof(itemName));
        Amount = amount;
    }
}

public sealed class VanillaLootEntry
{
    public string ItemName { get; }
    public int Amount { get; }
    public bool IsStackable { get; }

    public VanillaLootEntry(string itemName, int amount, bool isStackable = true)
    {
        ItemName = itemName ?? throw new ArgumentNullException(nameof(itemName));
        Amount = Math.Max(0, amount);
        IsStackable = isStackable;
    }
}

public sealed class LeatherMeatPair
{
    public string LeatherItem { get; }
    public string RawMeatItem { get; }

    public LeatherMeatPair(string leatherItem, string rawMeatItem)
    {
        LeatherItem = leatherItem ?? throw new ArgumentNullException(nameof(leatherItem));
        RawMeatItem = rawMeatItem ?? throw new ArgumentNullException(nameof(rawMeatItem));
    }
}

public sealed class LootTierDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public float Chance { get; }
    public int Multiplier { get; }
    public int CookedVegetableAmount { get; }
    public int LeatherAmount { get; }
    public int RelatedRawMeatAmount { get; }
    public int MetalIngotMin { get; }
    public int MetalIngotMax { get; }
    public int PlankAmount { get; }
    public int PlasticAmount { get; }

    public LootTierDefinition(
        string id,
        string displayName,
        float chance,
        int multiplier,
        int cookedVegetableAmount,
        int leatherAmount,
        int relatedRawMeatAmount,
        int metalIngotMin,
        int metalIngotMax,
        int plankAmount,
        int plasticAmount)
    {
        Id = id;
        DisplayName = (displayName ?? string.Empty).Trim();
        Chance = chance;
        Multiplier = multiplier;
        CookedVegetableAmount = cookedVegetableAmount;
        LeatherAmount = leatherAmount;
        RelatedRawMeatAmount = relatedRawMeatAmount;
        MetalIngotMin = metalIngotMin;
        MetalIngotMax = metalIngotMax;
        PlankAmount = plankAmount;
        PlasticAmount = plasticAmount;
    }
}

public sealed class ProbabilisticLootOptions
{
    public bool EnableEverydayProbabilisticDrops { get; }
    public float BaseSupplyChance { get; }
    public int BaseSupplyMin { get; }
    public int BaseSupplyMax { get; }
    public float ComponentChance { get; }
    public int ComponentMin { get; }
    public int ComponentMax { get; }
    public float ProvisionChance { get; }
    public int ProvisionMin { get; }
    public int ProvisionMax { get; }
    public float RareSalvageChance { get; }
    public bool EnableSoftPity { get; }
    public int SoftPityThreshold { get; }
    public float SoftPityBonusPerBarrel { get; }
    public bool EnableLoreDrops { get; }

    public ProbabilisticLootOptions(
        bool enableEverydayProbabilisticDrops = true,
        float baseSupplyChance = 0.42f,
        int baseSupplyMin = 1,
        int baseSupplyMax = 3,
        float componentChance = 0.22f,
        int componentMin = 1,
        int componentMax = 2,
        float provisionChance = 0.16f,
        int provisionMin = 1,
        int provisionMax = 2,
        float rareSalvageChance = 0.05f,
        bool enableSoftPity = true,
        int softPityThreshold = 16,
        float softPityBonusPerBarrel = 0.025f,
        bool enableLoreDrops = true)
    {
        EnableEverydayProbabilisticDrops = enableEverydayProbabilisticDrops;
        BaseSupplyChance = Clamp01(baseSupplyChance);
        (BaseSupplyMin, BaseSupplyMax) = BarrelLootEngine.NormalizeRange(baseSupplyMin, baseSupplyMax);
        ComponentChance = Clamp01(componentChance);
        (ComponentMin, ComponentMax) = BarrelLootEngine.NormalizeRange(componentMin, componentMax);
        ProvisionChance = Clamp01(provisionChance);
        (ProvisionMin, ProvisionMax) = BarrelLootEngine.NormalizeRange(provisionMin, provisionMax);
        RareSalvageChance = Clamp01(rareSalvageChance);
        EnableSoftPity = enableSoftPity;
        SoftPityThreshold = Math.Max(1, softPityThreshold);
        SoftPityBonusPerBarrel = Clamp01(softPityBonusPerBarrel);
        EnableLoreDrops = enableLoreDrops;
    }

    public static ProbabilisticLootOptions CreateDefault() => new();

    private static float Clamp01(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return Math.Clamp(value, 0f, 1f);
    }
}

public sealed class BarrelLootSettings
{
    public LootTierDefinition Tier1 { get; }
    public LootTierDefinition Tier2 { get; }
    public LootTierDefinition Tier3 { get; }
    public IReadOnlyList<string> CookedVegetablePool { get; }
    public IReadOnlyList<LeatherMeatPair> LeatherMeatPairs { get; }
    public string MetalIngotItem { get; }
    public string PlankItem { get; }
    public string PlasticItem { get; }
    public int MaxSingleGrantAmount { get; }
    public int MinBarrelsBetweenTriggers { get; }
    public float FloatingBarrelChanceMultiplier { get; }
    public float FloatingCrateChanceMultiplier { get; }
    public float LandmarkCrateChanceMultiplier { get; }

    public BarrelLootSettings(
        LootTierDefinition tier1,
        LootTierDefinition tier2,
        LootTierDefinition tier3,
        IReadOnlyList<string> cookedVegetablePool,
        IReadOnlyList<LeatherMeatPair> leatherMeatPairs,
        string metalIngotItem = "MetalIngot",
        string plankItem = "Plank",
        string plasticItem = "Plastic",
        int maxSingleGrantAmount = 999,
        int minBarrelsBetweenTriggers = 0,
        float floatingBarrelChanceMultiplier = 1.0f,
        float floatingCrateChanceMultiplier = 1.0f,
        float landmarkCrateChanceMultiplier = 1.0f)
    {
        Tier1 = tier1 ?? throw new ArgumentNullException(nameof(tier1));
        Tier2 = tier2 ?? throw new ArgumentNullException(nameof(tier2));
        Tier3 = tier3 ?? throw new ArgumentNullException(nameof(tier3));
        CookedVegetablePool = cookedVegetablePool ?? throw new ArgumentNullException(nameof(cookedVegetablePool));
        LeatherMeatPairs = leatherMeatPairs ?? throw new ArgumentNullException(nameof(leatherMeatPairs));
        MetalIngotItem = string.IsNullOrWhiteSpace(metalIngotItem) ? "MetalIngot" : metalIngotItem.Trim();
        PlankItem = string.IsNullOrWhiteSpace(plankItem) ? "Plank" : plankItem.Trim();
        PlasticItem = string.IsNullOrWhiteSpace(plasticItem) ? "Plastic" : plasticItem.Trim();
        MaxSingleGrantAmount = Math.Max(1, maxSingleGrantAmount);
        MinBarrelsBetweenTriggers = Math.Max(0, minBarrelsBetweenTriggers);
        FloatingBarrelChanceMultiplier = ClampMultiplier(floatingBarrelChanceMultiplier);
        FloatingCrateChanceMultiplier = ClampMultiplier(floatingCrateChanceMultiplier);
        LandmarkCrateChanceMultiplier = ClampMultiplier(landmarkCrateChanceMultiplier);
    }

    public float GetChanceMultiplier(ContainerKind kind)
    {
        return kind switch
        {
            ContainerKind.FloatingBarrel => FloatingBarrelChanceMultiplier,
            ContainerKind.FloatingCrate => FloatingCrateChanceMultiplier,
            ContainerKind.LandmarkCrate => LandmarkCrateChanceMultiplier,
            _ => 1.0f,
        };
    }

    private static float ClampMultiplier(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
        {
            return 1.0f;
        }

        return Math.Min(value, 10f);
    }

    public static BarrelLootSettings CreateDefault()
    {
        return new BarrelLootSettings(
            tier1: new LootTierDefinition(
                id: "Tier1",
                displayName: "Bereketli Akıntı (+5x)",
                chance: 0.05f,
                multiplier: 5,
                cookedVegetableAmount: 5,
                leatherAmount: 0,
                relatedRawMeatAmount: 0,
                metalIngotMin: 1,
                metalIngotMax: 2,
                plankAmount: 2,
                plasticAmount: 3),
            tier2: new LootTierDefinition(
                id: "Tier2",
                displayName: "Konvoy Zulası (+7x)",
                chance: 0.03f,
                multiplier: 7,
                cookedVegetableAmount: 5,
                leatherAmount: 2,
                relatedRawMeatAmount: 3,
                metalIngotMin: 2,
                metalIngotMax: 3,
                plankAmount: 3,
                plasticAmount: 5),
            tier3: new LootTierDefinition(
                id: "Tier3",
                displayName: "Efsanevi Tufan Kasası (+10x)",
                chance: 0.01f,
                multiplier: 10,
                cookedVegetableAmount: 8,
                leatherAmount: 5,
                relatedRawMeatAmount: 5,
                metalIngotMin: 5,
                metalIngotMax: 8,
                plankAmount: 5,
                plasticAmount: 8),
            cookedVegetablePool: new[] { "Cooked_Potato", "Cooked_Beet" },
            leatherMeatPairs: new[] { new LeatherMeatPair("Leather", "Raw_GenericMeat") });
    }
}

public sealed class BarrelLootRollResult
{
    public LootTierDefinition? Tier { get; }
    public IReadOnlyList<ItemGrant> BonusGrants { get; }
    public float RollValue { get; }
    public bool BlockedByCooldown { get; }
    public int CooldownRemaining { get; }
    public ProgressionStage? ProgressionStage { get; }
    public ContainerKind ContainerKind { get; }

    public BarrelLootRollResult(
        LootTierDefinition? tier,
        IReadOnlyList<ItemGrant> bonusGrants,
        float rollValue = 1.0f,
        bool blockedByCooldown = false,
        int cooldownRemaining = 0,
        ProgressionStage? progressionStage = null,
        ContainerKind containerKind = ContainerKind.Unknown)
    {
        Tier = tier;
        BonusGrants = bonusGrants ?? throw new ArgumentNullException(nameof(bonusGrants));
        RollValue = rollValue;
        BlockedByCooldown = blockedByCooldown;
        CooldownRemaining = cooldownRemaining;
        ProgressionStage = progressionStage;
        ContainerKind = containerKind;
    }
}

public sealed class AdditiveBarrelLootPlan
{
    public BarrelLootRollResult SurgeRoll { get; }
    public IReadOnlyList<VanillaLootEntry> ObservedVanillaLoot { get; }
    public IReadOnlyList<ItemGrant> VanillaSurgeAdditiveGrants { get; }
    public IReadOnlyList<ItemGrant> EverydayProbabilisticGrants { get; }
    public bool TriggeredRareSalvage { get; }
    public LoreChapter? UnlockedLoreChapter { get; }
    public DetailedMasteryInfo MasteryBefore { get; }
    public DetailedMasteryInfo MasteryAfter { get; }
    public int XpGained { get; }
    public uint UpdatedLoreMask { get; }
    public IReadOnlyList<ItemGrant> TotalAdditiveGrants { get; }

    public bool LevelUpgraded => MasteryAfter.Level > MasteryBefore.Level;

    public AdditiveBarrelLootPlan(
        BarrelLootRollResult surgeRoll,
        IReadOnlyList<VanillaLootEntry> observedVanillaLoot,
        IReadOnlyList<ItemGrant> vanillaSurgeAdditiveGrants,
        IReadOnlyList<ItemGrant> everydayProbabilisticGrants,
        bool triggeredRareSalvage,
        LoreChapter? unlockedLoreChapter,
        DetailedMasteryInfo masteryBefore,
        DetailedMasteryInfo masteryAfter,
        int xpGained,
        uint updatedLoreMask,
        IReadOnlyList<ItemGrant> totalAdditiveGrants)
    {
        SurgeRoll = surgeRoll ?? throw new ArgumentNullException(nameof(surgeRoll));
        ObservedVanillaLoot = observedVanillaLoot ?? Array.Empty<VanillaLootEntry>();
        VanillaSurgeAdditiveGrants = vanillaSurgeAdditiveGrants ?? Array.Empty<ItemGrant>();
        EverydayProbabilisticGrants = everydayProbabilisticGrants ?? Array.Empty<ItemGrant>();
        TriggeredRareSalvage = triggeredRareSalvage;
        UnlockedLoreChapter = unlockedLoreChapter;
        MasteryBefore = masteryBefore ?? throw new ArgumentNullException(nameof(masteryBefore));
        MasteryAfter = masteryAfter ?? throw new ArgumentNullException(nameof(masteryAfter));
        XpGained = Math.Max(0, xpGained);
        UpdatedLoreMask = updatedLoreMask;
        TotalAdditiveGrants = totalAdditiveGrants ?? Array.Empty<ItemGrant>();
    }
}

public sealed class BarrelClassificationInput
{
    public string PickupTerm { get; }
    public string ObjectName { get; }
    public string DropperAssetName { get; }
    public string YieldAssetName { get; }
    public bool IsDropped { get; }
    public bool IsDefaultPickupType { get; }
    public bool HasValidItemInstance { get; }
    public bool HasLootSource { get; }

    public BarrelClassificationInput(
        string? pickupTerm,
        string? objectName,
        string? dropperAssetName,
        string? yieldAssetName,
        bool isDropped,
        bool isDefaultPickupType,
        bool hasValidItemInstance,
        bool hasLootSource)
    {
        PickupTerm = pickupTerm ?? string.Empty;
        ObjectName = objectName ?? string.Empty;
        DropperAssetName = dropperAssetName ?? string.Empty;
        YieldAssetName = yieldAssetName ?? string.Empty;
        IsDropped = isDropped;
        IsDefaultPickupType = isDefaultPickupType;
        HasValidItemInstance = hasValidItemInstance;
        HasLootSource = hasLootSource;
    }
}

public sealed class BarrelScopeOptions
{
    public bool IncludeFloatingBarrels { get; }
    public bool IncludeFloatingCrates { get; }
    public bool IncludeLandmarkCrates { get; }
    public IReadOnlyList<string> ExtraNamePatterns { get; }

    public BarrelScopeOptions(
        bool includeFloatingBarrels = true,
        bool includeFloatingCrates = true,
        bool includeLandmarkCrates = true,
        IReadOnlyList<string>? extraNamePatterns = null)
    {
        IncludeFloatingBarrels = includeFloatingBarrels;
        IncludeFloatingCrates = includeFloatingCrates;
        IncludeLandmarkCrates = includeLandmarkCrates;
        ExtraNamePatterns = extraNamePatterns ?? Array.Empty<string>();
    }
}
