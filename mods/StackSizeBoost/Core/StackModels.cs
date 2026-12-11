using System;
using System.Collections.Generic;

namespace RaftSimplified.StackSizeBoost.Core;

public enum ItemStackCategory
{
    Resource = 0,
    Food = 1,
    Placeable = 2,
    Ammunition = 3,
}

public sealed class StackItemDescriptor
{
    public int UniqueIndex { get; }
    public string UniqueName { get; }
    public int VanillaStackSize { get; }
    public int MaxUses { get; }
    public bool IsEquipment { get; }
    public bool IsBlueprint { get; }
    public ItemStackCategory Category { get; }

    public StackItemDescriptor(
        int uniqueIndex,
        string uniqueName,
        int vanillaStackSize,
        int maxUses = 1,
        bool isEquipment = false,
        bool isBlueprint = false,
        ItemStackCategory category = ItemStackCategory.Resource)
    {
        UniqueIndex = uniqueIndex;
        UniqueName = uniqueName ?? string.Empty;
        VanillaStackSize = vanillaStackSize;
        MaxUses = maxUses;
        IsEquipment = isEquipment;
        IsBlueprint = isBlueprint;
        Category = category;
    }
}

public sealed class StackBoostSettings
{
    private readonly HashSet<string> _excludedItems;

    public float GlobalMultiplier { get; }
    public bool RoundToMultipleOfFive { get; }
    public int MaxStackSize { get; }
    public int MinimumBoostedStackSize { get; }
    public bool ExcludeMultiUseItems { get; }
    public float ResourceCategoryMultiplier { get; }
    public float FoodCategoryMultiplier { get; }
    public float PlaceableCategoryMultiplier { get; }
    public float AmmunitionCategoryMultiplier { get; }
    public IReadOnlyCollection<string> ExcludedItems => _excludedItems;
    public IReadOnlyDictionary<string, int> ItemOverrides { get; }

    public StackBoostSettings(
        float globalMultiplier = 2.5f,
        bool roundToMultipleOfFive = true,
        int maxStackSize = 250,
        int minimumBoostedStackSize = 0,
        bool excludeMultiUseItems = true,
        float resourceCategoryMultiplier = 1.0f,
        float foodCategoryMultiplier = 1.0f,
        float placeableCategoryMultiplier = 1.0f,
        float ammunitionCategoryMultiplier = 1.0f,
        IEnumerable<string>? excludedItems = null,
        IReadOnlyDictionary<string, int>? itemOverrides = null)
    {
        GlobalMultiplier = ClampMultiplier(globalMultiplier, 2.5f);
        RoundToMultipleOfFive = roundToMultipleOfFive;
        MaxStackSize = Math.Clamp(maxStackSize, 1, 9999);
        MinimumBoostedStackSize = Math.Clamp(minimumBoostedStackSize, 0, MaxStackSize);
        ExcludeMultiUseItems = excludeMultiUseItems;
        ResourceCategoryMultiplier = ClampMultiplier(resourceCategoryMultiplier, 1.0f);
        FoodCategoryMultiplier = ClampMultiplier(foodCategoryMultiplier, 1.0f);
        PlaceableCategoryMultiplier = ClampMultiplier(placeableCategoryMultiplier, 1.0f);
        AmmunitionCategoryMultiplier = ClampMultiplier(ammunitionCategoryMultiplier, 1.0f);

        _excludedItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (excludedItems != null)
        {
            foreach (string item in excludedItems)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    _excludedItems.Add(item.Trim());
                }
            }
        }

        ItemOverrides = itemOverrides ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    public static StackBoostSettings CreateDefault() => new();

    public bool IsExcluded(string uniqueName)
    {
        return !string.IsNullOrWhiteSpace(uniqueName) && _excludedItems.Contains(uniqueName.Trim());
    }

    public float GetCategoryMultiplier(ItemStackCategory category)
    {
        return category switch
        {
            ItemStackCategory.Resource => ResourceCategoryMultiplier,
            ItemStackCategory.Food => FoodCategoryMultiplier,
            ItemStackCategory.Placeable => PlaceableCategoryMultiplier,
            ItemStackCategory.Ammunition => AmmunitionCategoryMultiplier,
            _ => 1.0f,
        };
    }

    private static float ClampMultiplier(float value, float fallback)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
        {
            return fallback;
        }

        return Math.Min(value, 500f);
    }
}

public readonly struct StackApplySummary
{
    public int TotalItemsScanned { get; }
    public int ModifiedCount { get; }
    public int SkippedNonStackableCount { get; }
    public int SkippedProtectedCount { get; }
    public int OverrideAppliedCount { get; }

    public StackApplySummary(
        int totalItemsScanned,
        int modifiedCount,
        int skippedNonStackableCount,
        int skippedProtectedCount,
        int overrideAppliedCount)
    {
        TotalItemsScanned = totalItemsScanned;
        ModifiedCount = modifiedCount;
        SkippedNonStackableCount = skippedNonStackableCount;
        SkippedProtectedCount = skippedProtectedCount;
        OverrideAppliedCount = overrideAppliedCount;
    }
}
