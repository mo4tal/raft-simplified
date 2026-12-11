using System;
using System.Collections.Generic;
using System.Globalization;

namespace RaftSimplified.BarrelLootBoost.Core;

public static class BarrelLootEngine
{
    public static float ParsePercentChance(string? raw, float fallbackPercent, out bool wasAdjustedOrWarned)
    {
        wasAdjustedOrWarned = false;
        float safeFallback = Math.Clamp(fallbackPercent, 0f, 100f) / 100f;

        if (string.IsNullOrWhiteSpace(raw))
        {
            wasAdjustedOrWarned = true;
            return safeFallback;
        }

        string normalized = raw.Trim().Replace("%", string.Empty).Replace(" ", string.Empty);
        if (normalized.IndexOf(',') >= 0)
        {
            normalized = normalized.Replace(',', '.');
        }

        if (!float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ||
            float.IsNaN(parsed) ||
            float.IsInfinity(parsed) ||
            parsed < 0f)
        {
            wasAdjustedOrWarned = true;
            return safeFallback;
        }

        if (parsed > 100f)
        {
            wasAdjustedOrWarned = true;
            return 1.0f;
        }

        return parsed / 100f;
    }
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
    public static LootTierDefinition? SelectTier(float roll01, BarrelLootSettings settings, float chanceMultiplier = 1.0f)
    {
        if (settings == null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        float mult = (float.IsNaN(chanceMultiplier) || float.IsInfinity(chanceMultiplier) || chanceMultiplier < 0f)
            ? 0f
            : chanceMultiplier;

        float r = float.IsNaN(roll01) ? 1.0f : Math.Clamp(roll01, 0f, 0.9999999f);

        float c3 = Math.Clamp(settings.Tier3.Chance * mult, 0f, 1f);
        float c2 = Math.Clamp(settings.Tier2.Chance * mult, 0f, 1f);
        float c1 = Math.Clamp(settings.Tier1.Chance * mult, 0f, 1f);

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
        return RollBonusLoot(
            settings,
            rng,
            ContainerKind.FloatingBarrel,
            tracker: null,
            progression: null,
            progressionOptions: null,
            stageCatalog: null);
    }

    public static BarrelLootRollResult RollBonusLoot(
        BarrelLootSettings settings,
        IRandomSource rng,
        ContainerKind containerKind,
        BarrelRollTracker? tracker,
        ProgressionEvaluation? progression,
        ProgressionOptions? progressionOptions,
        IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = null)
    {
        if (settings == null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (rng == null)
        {
            throw new ArgumentNullException(nameof(rng));
        }

        ProgressionStage? activeStage = (progression != null && progressionOptions != null && progressionOptions.EnableProgressionScaling)
            ? progression.Stage
            : null;

        if (tracker != null && !tracker.TryBeginRoll(out int cooldownRemaining))
        {
            return new BarrelLootRollResult(
                tier: null,
                bonusGrants: Array.Empty<ItemGrant>(),
                rollValue: 1.0f,
                blockedByCooldown: true,
                cooldownRemaining: cooldownRemaining,
                progressionStage: activeStage,
                containerKind: containerKind);
        }

        float chanceMultiplier = settings.GetChanceMultiplier(containerKind);
        float roll = rng.NextFloat01();
        LootTierDefinition? tier = SelectTier(roll, settings, chanceMultiplier);
        if (tier == null)
        {
            return new BarrelLootRollResult(
                tier: null,
                bonusGrants: Array.Empty<ItemGrant>(),
                rollValue: roll,
                blockedByCooldown: false,
                cooldownRemaining: 0,
                progressionStage: activeStage,
                containerKind: containerKind);
        }

        tracker?.RecordTrigger(tier.Id, settings.MinBarrelsBetweenTriggers);

        IReadOnlyList<ItemGrant> grants = (progression != null && progressionOptions != null && progressionOptions.EnableProgressionScaling)
            ? BuildProgressionGrants(tier, settings, rng, progression, progressionOptions, stageCatalog)
            : BuildClassicGrants(tier, settings, rng);

        return new BarrelLootRollResult(
            tier: tier,
            bonusGrants: grants,
            rollValue: roll,
            blockedByCooldown: false,
            cooldownRemaining: 0,
            progressionStage: activeStage,
            containerKind: containerKind);
    }

    private static IReadOnlyList<ItemGrant> BuildClassicGrants(
        LootTierDefinition tier,
        BarrelLootSettings settings,
        IRandomSource rng)
    {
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

        return grants;
    }

    private static IReadOnlyList<ItemGrant> BuildProgressionGrants(
        LootTierDefinition tier,
        BarrelLootSettings settings,
        IRandomSource rng,
        ProgressionEvaluation progression,
        ProgressionOptions progressionOptions,
        IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog)
    {
        StageLootPool pool = TieredLootCatalog.ResolveStagePool(progression.Stage, stageCatalog);
        var grants = new List<ItemGrant>(7);

        if (tier.CookedVegetableAmount > 0)
        {
            string? food = PickEligibleItem(pool.FoodPool, pool.FallbackFoodPool, pool.Stage, progression, progressionOptions, rng);
            if (!string.IsNullOrEmpty(food))
            {
                AddOrMergeGrant(grants, food, tier.CookedVegetableAmount, settings.MaxSingleGrantAmount);
            }
        }

        if ((tier.LeatherAmount > 0 || tier.RelatedRawMeatAmount > 0) && pool.LeatherMeatPairs.Count > 0)
        {
            LeatherMeatPair? pair = PickEligibleLeatherMeatPair(pool.LeatherMeatPairs, pool.Stage, progression, progressionOptions, rng);
            if (pair != null)
            {
                if (tier.LeatherAmount > 0)
                {
                    AddOrMergeGrant(grants, pair.LeatherItem, tier.LeatherAmount, settings.MaxSingleGrantAmount);
                }

                if (tier.RelatedRawMeatAmount > 0)
                {
                    AddOrMergeGrant(grants, pair.RawMeatItem, tier.RelatedRawMeatAmount, settings.MaxSingleGrantAmount);
                }
            }
        }

        string? primaryItem = null;
        (int minPrimary, int maxPrimary) = NormalizeRange(tier.MetalIngotMin, tier.MetalIngotMax);
        if (maxPrimary > 0)
        {
            int primaryAmount = rng.NextIntInclusive(minPrimary, maxPrimary);
            if (primaryAmount > 0)
            {
                primaryItem = PickEligibleItem(
                    pool.PrimaryMaterialPool,
                    pool.FallbackBasicPool,
                    pool.Stage,
                    progression,
                    progressionOptions,
                    rng);

                if (!string.IsNullOrEmpty(primaryItem))
                {
                    AddOrMergeGrant(grants, primaryItem, primaryAmount, settings.MaxSingleGrantAmount);
                }
            }
        }

        if (pool.SecondaryMaterialPool.Count > 0 && maxPrimary > 0)
        {
            int secMin = Math.Max(1, minPrimary / 2);
            int secMax = Math.Max(secMin, (maxPrimary + 1) / 2);
            int secondaryAmount = rng.NextIntInclusive(secMin, secMax);
            string? secondaryItem = PickEligibleItem(
                pool.SecondaryMaterialPool,
                pool.FallbackBasicPool,
                pool.Stage,
                progression,
                progressionOptions,
                rng,
                excludeItem: primaryItem);

            if (!string.IsNullOrEmpty(secondaryItem))
            {
                AddOrMergeGrant(grants, secondaryItem, secondaryAmount, settings.MaxSingleGrantAmount);
            }
        }

        if (tier.PlankAmount > 0)
        {
            AddOrMergeGrant(grants, settings.PlankItem, tier.PlankAmount, settings.MaxSingleGrantAmount);
        }

        if (tier.PlasticAmount > 0)
        {
            AddOrMergeGrant(grants, settings.PlasticItem, tier.PlasticAmount, settings.MaxSingleGrantAmount);
        }

        return grants;
    }

    private static void AddOrMergeGrant(List<ItemGrant> grants, string itemName, int amount, int maxSingleGrantAmount)
    {
        int clamped = Math.Min(amount, maxSingleGrantAmount);
        if (clamped <= 0)
        {
            return;
        }

        for (int i = 0; i < grants.Count; i++)
        {
            if (string.Equals(grants[i].ItemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                int merged = Math.Min(grants[i].Amount + clamped, maxSingleGrantAmount);
                grants[i] = new ItemGrant(grants[i].ItemName, merged);
                return;
            }
        }

        grants.Add(new ItemGrant(itemName, clamped));
    }

    private static string? PickEligibleItem(
        IReadOnlyList<string> candidates,
        IReadOnlyList<string> fallbackPool,
        ProgressionStage stage,
        ProgressionEvaluation progression,
        ProgressionOptions progressionOptions,
        IRandomSource rng,
        string? excludeItem = null)
    {
        var eligible = new List<string>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            string item = candidates[i];
            if (!string.IsNullOrEmpty(excludeItem) &&
                string.Equals(item, excludeItem, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (ProgressionEvaluator.IsSpecialItemEligible(item, stage, progression, progressionOptions))
            {
                eligible.Add(item);
            }
        }

        if (eligible.Count > 0)
        {
            return eligible[rng.NextIntInclusive(0, eligible.Count - 1)];
        }

        if (!string.IsNullOrEmpty(excludeItem))
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                string item = candidates[i];
                if (ProgressionEvaluator.IsSpecialItemEligible(item, stage, progression, progressionOptions))
                {
                    eligible.Add(item);
                }
            }

            if (eligible.Count > 0)
            {
                return eligible[rng.NextIntInclusive(0, eligible.Count - 1)];
            }
        }

        if (fallbackPool.Count > 0)
        {
            if (!string.IsNullOrEmpty(excludeItem) && fallbackPool.Count > 1)
            {
                var fallbackFiltered = new List<string>(fallbackPool.Count);
                for (int i = 0; i < fallbackPool.Count; i++)
                {
                    if (!string.Equals(fallbackPool[i], excludeItem, StringComparison.OrdinalIgnoreCase))
                    {
                        fallbackFiltered.Add(fallbackPool[i]);
                    }
                }

                if (fallbackFiltered.Count > 0)
                {
                    return fallbackFiltered[rng.NextIntInclusive(0, fallbackFiltered.Count - 1)];
                }
            }

            return fallbackPool[rng.NextIntInclusive(0, fallbackPool.Count - 1)];
        }

        return candidates.Count > 0 ? candidates[0] : null;
    }

    private static LeatherMeatPair? PickEligibleLeatherMeatPair(
        IReadOnlyList<LeatherMeatPair> pairs,
        ProgressionStage stage,
        ProgressionEvaluation progression,
        ProgressionOptions progressionOptions,
        IRandomSource rng)
    {
        var eligible = new List<LeatherMeatPair>(pairs.Count);
        for (int i = 0; i < pairs.Count; i++)
        {
            LeatherMeatPair pair = pairs[i];
            if (ProgressionEvaluator.IsSpecialItemEligible(pair.LeatherItem, stage, progression, progressionOptions))
            {
                eligible.Add(pair);
            }
        }

        if (eligible.Count > 0)
        {
            return eligible[rng.NextIntInclusive(0, eligible.Count - 1)];
        }

        return null;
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

    public static IReadOnlyList<int> SplitIntoStackChunks(int totalAmount, int maxStackSize)
    {
        if (totalAmount <= 0)
        {
            return Array.Empty<int>();
        }

        int safeStack = Math.Max(1, maxStackSize);
        int fullChunks = totalAmount / safeStack;
        int remainder = totalAmount % safeStack;
        int count = fullChunks + (remainder > 0 ? 1 : 0);

        var chunks = new int[count];
        for (int i = 0; i < fullChunks; i++)
        {
            chunks[i] = safeStack;
        }

        if (remainder > 0)
        {
            chunks[fullChunks] = remainder;
        }

        return chunks;
    }

    public static bool TryParseChatCommand(string? message, out string subCommand)
    {
        subCommand = string.Empty;
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        string trimmed = message.Trim();
        const string prefix = "/barrelstats";
        if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (trimmed.Length == prefix.Length)
        {
            return true;
        }

        if (!char.IsWhiteSpace(trimmed[prefix.Length]))
        {
            return false;
        }

        string arg = trimmed.Substring(prefix.Length).Trim();
        if (arg.Length == 0)
        {
            return true;
        }

        if (string.Equals(arg, "test", StringComparison.OrdinalIgnoreCase))
        {
            subCommand = "test";
            return true;
        }

        if (string.Equals(arg, "reset", StringComparison.OrdinalIgnoreCase))
        {
            subCommand = "reset";
            return true;
        }

        return false;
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
        return Classify(input, options) != ContainerKind.Unknown;
    }

    public static ContainerKind Classify(BarrelClassificationInput input, BarrelScopeOptions options)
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
            return ContainerKind.Unknown;
        }

        for (int i = 0; i < HardExcludedSubstrings.Length; i++)
        {
            if (ContainsAnySource(input, HardExcludedSubstrings[i]))
            {
                return ContainerKind.Unknown;
            }
        }

        bool isLandmarkCrate =
            ContainsAnySource(input, "LandmarkCrate") ||
            (ContainsAnySource(input, "Pickup_Landmark") &&
             (ContainsAnySource(input, "Crate") ||
              ContainsAnySource(input, "Box") ||
              ContainsAnySource(input, "Barrel")));

        if (isLandmarkCrate)
        {
            return options.IncludeLandmarkCrates ? ContainerKind.LandmarkCrate : ContainerKind.Unknown;
        }

        bool isFloatingBarrel =
            string.Equals(input.PickupTerm, "Item/Barrel", StringComparison.OrdinalIgnoreCase) ||
            ContainsAnySource(input, "Barrel");

        if (isFloatingBarrel)
        {
            return options.IncludeFloatingBarrels ? ContainerKind.FloatingBarrel : ContainerKind.Unknown;
        }

        bool isFloatingCrate =
            string.Equals(input.PickupTerm, "Item/Crate", StringComparison.OrdinalIgnoreCase) ||
            ContainsAnySource(input, "Floating_Box") ||
            ContainsAnySource(input, "Floating_Crate") ||
            ContainsAnySource(input, "FloatingBox") ||
            ContainsAnySource(input, "FloatingCrate");

        if (isFloatingCrate)
        {
            return options.IncludeFloatingCrates ? ContainerKind.FloatingCrate : ContainerKind.Unknown;
        }

        for (int i = 0; i < options.ExtraNamePatterns.Count; i++)
        {
            string pattern = options.ExtraNamePatterns[i];
            if (string.IsNullOrWhiteSpace(pattern))
            {
                continue;
            }

            if (ContainsAnySource(input, pattern) ||
                ContainsOrdinalIgnoreCase(input.PickupTerm, pattern))
            {
                return ContainerKind.CustomPattern;
            }
        }

        return ContainerKind.Unknown;
    }

    private static bool ContainsAnySource(BarrelClassificationInput input, string value)
    {
        return ContainsOrdinalIgnoreCase(input.ObjectName, value) ||
               ContainsOrdinalIgnoreCase(input.DropperAssetName, value) ||
               ContainsOrdinalIgnoreCase(input.YieldAssetName, value);
    }

    private static bool ContainsOrdinalIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               !string.IsNullOrEmpty(value) &&
               source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
