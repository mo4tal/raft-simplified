using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public static class BarrelLootEngine
{
    public static IReadOnlyList<string> ParseCsvList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Array.Empty<string>();
        }

        string[] parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        var result = new List<string>(parts.Length);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < parts.Length; i++)
        {
            string trimmed = parts[i].Trim();
            if (trimmed.Length > 0 && seen.Add(trimmed))
            {
                result.Add(trimmed);
            }
        }

        return result;
    }

    public static IReadOnlyList<LeatherMeatPair> ParseLeatherMeatPairs(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Array.Empty<LeatherMeatPair>();
        }

        string[] entries = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        var pairs = new List<LeatherMeatPair>(entries.Length);

        for (int i = 0; i < entries.Length; i++)
        {
            string entry = entries[i].Trim();
            int sep = entry.IndexOf(':');
            if (sep <= 0 || sep >= entry.Length - 1)
            {
                continue;
            }

            string leather = entry.Substring(0, sep).Trim();
            string meat = entry.Substring(sep + 1).Trim();
            if (leather.Length > 0 && meat.Length > 0)
            {
                pairs.Add(new LeatherMeatPair(leather, meat));
            }
        }

        return pairs;
    }

    public static (int Min, int Max) NormalizeRange(int min, int max)
    {
        int clampedMin = Math.Max(0, min);
        int clampedMax = Math.Max(0, max);
        return clampedMin <= clampedMax
            ? (clampedMin, clampedMax)
            : (clampedMax, clampedMin);
    }

    /// <summary>
    /// Selects at most one loot tier from mutually exclusive probability bands.
    /// Tiers are evaluated from rarest/highest multiplier (Tier3 -> Tier2 -> Tier1).
    /// </summary>
    public static LootTierDefinition? SelectTier(float roll01, BarrelLootSettings settings)
    {
        if (settings == null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        float r = float.IsNaN(roll01) ? 1.0f : Math.Clamp(roll01, 0f, 0.9999999f);

        float c3 = Math.Clamp(settings.Tier3.Chance, 0f, 1f);
        float c2 = Math.Clamp(settings.Tier2.Chance, 0f, 1f);
        float c1 = Math.Clamp(settings.Tier1.Chance, 0f, 1f);

        float total = c3 + c2 + c1;
        if (total <= 0f)
        {
            return null;
        }

        if (total > 1.0f)
        {
            float scale = 1.0f / total;
            c3 *= scale;
            c2 *= scale;
            c1 *= scale;
        }

        float threshold3 = c3;
        if (c3 > 0f && r < threshold3)
        {
            return settings.Tier3;
        }

        float threshold2 = threshold3 + c2;
        if (c2 > 0f && r < threshold2)
        {
            return settings.Tier2;
        }

        float threshold1 = threshold2 + c1;
        if (c1 > 0f && r < threshold1)
        {
            return settings.Tier1;
        }

        return null;
    }

    public static BarrelLootRollResult RollBonusLoot(BarrelLootSettings settings, IRandomSource rng)
    {
        if (settings == null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (rng == null)
        {
            throw new ArgumentNullException(nameof(rng));
        }

        LootTierDefinition? tier = SelectTier(rng.NextFloat01(), settings);
        if (tier == null)
        {
            return new BarrelLootRollResult(null, Array.Empty<ItemGrant>());
        }

        var grants = new List<ItemGrant>(6);

        if (tier.CookedVegetableAmount > 0 && settings.CookedVegetablePool.Count > 0)
        {
            int idx = rng.NextIntInclusive(0, settings.CookedVegetablePool.Count - 1);
            string veg = settings.CookedVegetablePool[idx];
            grants.Add(new ItemGrant(veg, Math.Min(tier.CookedVegetableAmount, settings.MaxSingleGrantAmount)));
        }

        if ((tier.LeatherAmount > 0 || tier.RelatedRawMeatAmount > 0) && settings.LeatherMeatPairs.Count > 0)
        {
            int idx = rng.NextIntInclusive(0, settings.LeatherMeatPairs.Count - 1);
            LeatherMeatPair pair = settings.LeatherMeatPairs[idx];

            if (tier.LeatherAmount > 0)
            {
                grants.Add(new ItemGrant(pair.LeatherItem, Math.Min(tier.LeatherAmount, settings.MaxSingleGrantAmount)));
            }

            if (tier.RelatedRawMeatAmount > 0)
            {
                grants.Add(new ItemGrant(pair.RawMeatItem, Math.Min(tier.RelatedRawMeatAmount, settings.MaxSingleGrantAmount)));
            }
        }

        (int minIngot, int maxIngot) = NormalizeRange(tier.MetalIngotMin, tier.MetalIngotMax);
        if (maxIngot > 0)
        {
            int ingotAmount = rng.NextIntInclusive(minIngot, maxIngot);
            if (ingotAmount > 0)
            {
                grants.Add(new ItemGrant(settings.MetalIngotItem, Math.Min(ingotAmount, settings.MaxSingleGrantAmount)));
            }
        }

        if (tier.PlankAmount > 0)
        {
            grants.Add(new ItemGrant(settings.PlankItem, Math.Min(tier.PlankAmount, settings.MaxSingleGrantAmount)));
        }

        if (tier.PlasticAmount > 0)
        {
            grants.Add(new ItemGrant(settings.PlasticItem, Math.Min(tier.PlasticAmount, settings.MaxSingleGrantAmount)));
        }

        return new BarrelLootRollResult(tier, grants);
    }

    public static int SafeMultiplyAmount(int baseAmount, int multiplier, int maxAmount = 999)
    {
        if (baseAmount <= 0 || multiplier <= 1)
        {
            return baseAmount;
        }

        int ceiling = Math.Max(1, maxAmount);
        long product = (long)baseAmount * multiplier;
        return product >= ceiling ? ceiling : (int)product;
    }
}

public static class BarrelClassifierRules
{
    private static readonly string[] HardExcludedSubstrings =
    {
        "DropBox",
        "Explosive",
        "MarketGood",
        "Briefcase",
        "Safe",
    };

    public static bool IsTargetBarrel(BarrelClassificationInput input, BarrelScopeOptions options)
    {
        if (input == null)
        {
            throw new ArgumentNullException(nameof(input));
        }

        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        if (input.IsDropped || !input.IsDefaultPickupType || input.HasValidItemInstance || !input.HasLootSource)
        {
            return false;
        }

        for (int i = 0; i < HardExcludedSubstrings.Length; i++)
        {
            if (ContainsOrdinalIgnoreCase(input.ObjectName, HardExcludedSubstrings[i]))
            {
                return false;
            }
        }

        if (options.IncludeFloatingBarrels &&
            (string.Equals(input.PickupTerm, "Item/Barrel", StringComparison.OrdinalIgnoreCase) ||
             ContainsOrdinalIgnoreCase(input.ObjectName, "Barrel") ||
             ContainsOrdinalIgnoreCase(input.DropperAssetName, "Barrel") ||
             ContainsOrdinalIgnoreCase(input.YieldAssetName, "Barrel")))
        {
            return true;
        }

        if (options.IncludeFloatingCrates &&
            (ContainsOrdinalIgnoreCase(input.ObjectName, "Floating_Box") ||
             ContainsOrdinalIgnoreCase(input.ObjectName, "Floating_Crate") ||
             ContainsOrdinalIgnoreCase(input.YieldAssetName, "Floating_Box")))
        {
            return true;
        }

        if (options.IncludeLandmarkCrates &&
            (ContainsOrdinalIgnoreCase(input.ObjectName, "LandmarkCrate") ||
             ContainsOrdinalIgnoreCase(input.DropperAssetName, "LandmarkCrate")))
        {
            return true;
        }

        for (int i = 0; i < options.ExtraNamePatterns.Count; i++)
        {
            string pattern = options.ExtraNamePatterns[i];
            if (string.IsNullOrWhiteSpace(pattern))
            {
                continue;
            }

            if (ContainsOrdinalIgnoreCase(input.ObjectName, pattern) ||
                ContainsOrdinalIgnoreCase(input.PickupTerm, pattern) ||
                ContainsOrdinalIgnoreCase(input.DropperAssetName, pattern) ||
                ContainsOrdinalIgnoreCase(input.YieldAssetName, pattern))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsOrdinalIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               !string.IsNullOrEmpty(value) &&
               source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
