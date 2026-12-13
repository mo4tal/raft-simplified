using System;
using System.Collections.Generic;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Çevresel nesnelerin boyut tabanlı vuruş (HP) hesabı, alet uyumluluğu ve seviye ölçeklemesi,
/// malzeme bazlı verim dağılımı ve yığın (StackSize) taşmasını önleyen parçalayıcı.
/// </summary>
public static class HarvestYieldCalculator
{
    public const float MaxSanitizedAxisMeters = 1000f;
    public const float MinValidAxisMeters = 0.001f;

    public const float HookScrapeIntervalBasicSeconds = 0.58f;
    public const float HookScrapeIntervalStandardSeconds = 0.48f;
    public const float HookScrapeIntervalTitaniumSeconds = 0.34f;
    public const float HookScrapeIntervalUnscaledSeconds = 0.55f;

    public static bool IsFinitePositive(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value) && value >= MinValidAxisMeters;

    public static bool TrySanitizeBounds(
        float sizeX,
        float sizeY,
        float sizeZ,
        out float clampedX,
        out float clampedY,
        out float clampedZ,
        out float volume)
    {
        if (!IsFinitePositive(sizeX) || !IsFinitePositive(sizeY) || !IsFinitePositive(sizeZ))
        {
            clampedX = 0f;
            clampedY = 0f;
            clampedZ = 0f;
            volume = 0f;
            return false;
        }

        clampedX = Math.Clamp(sizeX, MinValidAxisMeters, MaxSanitizedAxisMeters);
        clampedY = Math.Clamp(sizeY, MinValidAxisMeters, MaxSanitizedAxisMeters);
        clampedZ = Math.Clamp(sizeZ, MinValidAxisMeters, MaxSanitizedAxisMeters);
        volume = clampedX * clampedY * clampedZ;
        return !float.IsNaN(volume) && !float.IsInfinity(volume) && volume > 0f;
    }

    public static float SanitizeVolume(float sizeX, float sizeY, float sizeZ) =>
        TrySanitizeBounds(sizeX, sizeY, sizeZ, out _, out _, out _, out float volume) ? volume : 0f;

    public static int CalculateRequiredHits(
        HarvestMaterialKind material,
        float sanitizedVolume,
        HarvestBalanceOptions? options = null)
    {
        if (material == HarvestMaterialKind.None)
        {
            return 0;
        }

        int minHits = Math.Clamp(options?.MinHits ?? 2, 1, 20);
        int maxHits = Math.Clamp(options?.MaxHits ?? 8, minHits, 20);
        float rawMultiplier = options?.HitCountMultiplier ?? 1.0f;
        float hitMultiplier = (!float.IsNaN(rawMultiplier) && !float.IsInfinity(rawMultiplier))
            ? Math.Clamp(rawMultiplier, 0.25f, 3.0f)
            : 1.0f;

        float vol = (!float.IsNaN(sanitizedVolume) && !float.IsInfinity(sanitizedVolume) && sanitizedVolume > 0f)
            ? sanitizedVolume
            : 0.25f;

        int baseHits = vol switch
        {
            < 0.35f => 2,
            < 1.50f => 3,
            < 6.00f => 4,
            < 18.0f => 5,
            < 55.0f => 6,
            < 160.0f => 7,
            _ => 8,
        };

        int toughnessDelta = material switch
        {
            HarvestMaterialKind.Foliage => -1,
            HarvestMaterialKind.Fabric => -1,
            HarvestMaterialKind.Plastic => -1,
            HarvestMaterialKind.Glass => -1,
            HarvestMaterialKind.Stone => 1,
            HarvestMaterialKind.Metal => 1,
            HarvestMaterialKind.TechScrap => 1,
            _ => 0,
        };

        int preMultiplied = Math.Max(1, baseHits + toughnessDelta);
        int scaled = (int)Math.Round(preMultiplied * hitMultiplier, MidpointRounding.AwayFromZero);
        return Math.Clamp(scaled, minHits, maxHits);
    }

    public static bool IsToolCompatible(
        HarvestToolKind tool,
        HarvestMaterialKind material,
        ToolCompatibilityMode mode)
    {
        if (tool == HarvestToolKind.None || material == HarvestMaterialKind.None)
        {
            return false;
        }

        switch (mode)
        {
            case ToolCompatibilityMode.AxeOnly:
                return tool == HarvestToolKind.Axe;

            case ToolCompatibilityMode.AllHarvestTools:
                if (tool == HarvestToolKind.Shears)
                {
                    return material == HarvestMaterialKind.Foliage ||
                           material == HarvestMaterialKind.Fabric;
                }

                return tool == HarvestToolKind.Axe ||
                       tool == HarvestToolKind.Machete ||
                       tool == HarvestToolKind.Shovel ||
                       tool == HarvestToolKind.Hook;

            case ToolCompatibilityMode.MaterialMatchedTools:
                return tool switch
                {
                    HarvestToolKind.Axe =>
                        material == HarvestMaterialKind.Wood ||
                        material == HarvestMaterialKind.Crate ||
                        material == HarvestMaterialKind.Foliage ||
                        material == HarvestMaterialKind.Glass,
                    HarvestToolKind.Machete =>
                        material == HarvestMaterialKind.Foliage ||
                        material == HarvestMaterialKind.Wood ||
                        material == HarvestMaterialKind.Plastic ||
                        material == HarvestMaterialKind.Crate ||
                        material == HarvestMaterialKind.Fabric,
                    HarvestToolKind.Shovel =>
                        material == HarvestMaterialKind.Stone ||
                        material == HarvestMaterialKind.ClayAndCeramic ||
                        material == HarvestMaterialKind.Foliage ||
                        material == HarvestMaterialKind.Plastic,
                    HarvestToolKind.Hook =>
                        material == HarvestMaterialKind.Metal ||
                        material == HarvestMaterialKind.TechScrap ||
                        material == HarvestMaterialKind.Plastic ||
                        material == HarvestMaterialKind.Crate ||
                        material == HarvestMaterialKind.Glass ||
                        material == HarvestMaterialKind.Stone ||
                        material == HarvestMaterialKind.ClayAndCeramic,
                    HarvestToolKind.Shears =>
                        material == HarvestMaterialKind.Foliage ||
                        material == HarvestMaterialKind.Fabric,
                    _ => false,
                };

            default:
                return false;
        }
    }

    public static bool IsIdealMaterialMatch(HarvestToolKind tool, HarvestMaterialKind material) =>
        tool switch
        {
            HarvestToolKind.Axe => material == HarvestMaterialKind.Wood || material == HarvestMaterialKind.Crate,
            HarvestToolKind.Machete => material == HarvestMaterialKind.Foliage || material == HarvestMaterialKind.Fabric,
            HarvestToolKind.Shovel => material == HarvestMaterialKind.ClayAndCeramic || material == HarvestMaterialKind.Stone,
            HarvestToolKind.Hook =>
                material == HarvestMaterialKind.Metal ||
                material == HarvestMaterialKind.TechScrap ||
                material == HarvestMaterialKind.Plastic ||
                material == HarvestMaterialKind.Glass,
            HarvestToolKind.Shears => material == HarvestMaterialKind.Foliage || material == HarvestMaterialKind.Fabric,
            _ => false,
        };

    public static int CalculateHitPower(
        HarvestToolKind tool,
        HarvestToolTier tier,
        HarvestMaterialKind material,
        int totalHits,
        bool enableToolTierScaling)
    {
        if (tool == HarvestToolKind.None || material == HarvestMaterialKind.None)
        {
            return 0;
        }

        if (!enableToolTierScaling)
        {
            return 1;
        }

        return tier switch
        {
            HarvestToolTier.Titanium => 2,
            HarvestToolTier.Standard => (totalHits >= 3 && IsIdealMaterialMatch(tool, material)) ? 2 : 1,
            _ => 1,
        };
    }

    public static float GetHookScrapeIntervalSeconds(HarvestToolTier tier, bool enableToolTierScaling)
    {
        if (!enableToolTierScaling)
        {
            return HookScrapeIntervalUnscaledSeconds;
        }

        return tier switch
        {
            HarvestToolTier.Titanium => HookScrapeIntervalTitaniumSeconds,
            HarvestToolTier.Standard => HookScrapeIntervalStandardSeconds,
            _ => HookScrapeIntervalBasicSeconds,
        };
    }

    public static HarvestToolTier ResolveToolTierFromUniqueName(string? itemUniqueName)
    {
        if (string.IsNullOrEmpty(itemUniqueName))
        {
            return HarvestToolTier.Standard;
        }

        if (itemUniqueName!.IndexOf("Titanium", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return HarvestToolTier.Titanium;
        }

        if (string.Equals(itemUniqueName, "Axe_Stone", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(itemUniqueName, "Hook_Plastic", StringComparison.OrdinalIgnoreCase))
        {
            return HarvestToolTier.Basic;
        }

        return HarvestToolTier.Standard;
    }

    public static IReadOnlyList<HarvestYieldEntry> BuildTotalYieldPlan(
        HarvestMaterialKind material,
        TreeSubSpecies subSpecies,
        int requiredHits,
        float yieldMultiplier,
        uint deterministicSeed)
    {
        if (material == HarvestMaterialKind.None)
        {
            return Array.Empty<HarvestYieldEntry>();
        }

        int hits = Math.Clamp(requiredHits, 1, 20);
        float mult = (!float.IsNaN(yieldMultiplier) && !float.IsInfinity(yieldMultiplier))
            ? Math.Clamp(yieldMultiplier, 0.1f, 5.0f)
            : 1.0f;

        uint h1 = MixHash(deterministicSeed ^ ((uint)material * 0x9E3779B9u));
        uint h2 = MixHash(h1 ^ 0x85EBCA6Bu);
        uint h3 = MixHash(h2 ^ 0xC2B2AE35u);

        int rollA = (int)(h1 % 100u);
        int rollB = (int)(h2 % 100u);
        int rollC = (int)(h3 % 100u);

        var items = new List<HarvestYieldEntry>(5);

        switch (material)
        {
            case HarvestMaterialKind.Wood:
            {
                AddScaled(items, "Plank", 1.15f + 0.85f * hits, mult, minGuaranteed: 1);
                int leafAmt = ScaleOptional(0.35f + 0.45f * hits, mult);
                if (leafAmt > 0)
                {
                    items.Add(new HarvestYieldEntry("Thatch", leafAmt));
                }

                if (rollA < 22)
                {
                    items.Add(new HarvestYieldEntry("Rope", Math.Max(1, ScaleOptional(1.0f, mult))));
                }
                else if (rollA < 36)
                {
                    items.Add(new HarvestYieldEntry("VineGoo", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                AppendTreeSubSpeciesBonus(items, subSpecies, mult, rollB, rollC);
                break;
            }

            case HarvestMaterialKind.Foliage:
            {
                AddScaled(items, "Thatch", 1.25f + 0.70f * hits, mult, minGuaranteed: 1);
                if (rollA < 45)
                {
                    items.Add(new HarvestYieldEntry("Plank", Math.Max(1, ScaleOptional(0.8f + 0.25f * hits, mult))));
                }

                if (rollB < 24)
                {
                    items.Add(new HarvestYieldEntry("Rope", Math.Max(1, ScaleOptional(1.0f, mult))));
                }
                else if (rollB < 38)
                {
                    items.Add(new HarvestYieldEntry("VineGoo", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.Crate:
            {
                AddScaled(items, "Plank", 1.0f + 0.65f * hits, mult, minGuaranteed: 1);
                AddScaled(items, "Scrap", 0.55f + 0.45f * hits, mult, minGuaranteed: 1);

                if (rollA < 30)
                {
                    items.Add(new HarvestYieldEntry("Nail", Math.Max(1, ScaleOptional(1.2f, mult))));
                }
                else if (rollA < 48)
                {
                    items.Add(new HarvestYieldEntry("Rope", Math.Max(1, ScaleOptional(1.0f, mult))));
                }
                else if (rollA < 60)
                {
                    items.Add(new HarvestYieldEntry("Bolt", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.Stone:
            {
                AddScaled(items, "Stone", 1.2f + 0.80f * hits, mult, minGuaranteed: 1);

                if (rollA < 28)
                {
                    items.Add(new HarvestYieldEntry("Clay", Math.Max(1, ScaleOptional(1.1f, mult))));
                }
                else if (rollA < 52)
                {
                    items.Add(new HarvestYieldEntry("Sand", Math.Max(1, ScaleOptional(1.2f, mult))));
                }

                if (hits >= 4 && rollB < 20)
                {
                    items.Add(new HarvestYieldEntry("MetalOre", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.Metal:
            {
                AddScaled(items, "Scrap", 1.15f + 0.75f * hits, mult, minGuaranteed: 1);

                if (rollA < 26)
                {
                    items.Add(new HarvestYieldEntry("Bolt", Math.Max(1, ScaleOptional(1.1f, mult))));
                }
                else if (rollA < 46)
                {
                    items.Add(new HarvestYieldEntry("Nail", Math.Max(1, ScaleOptional(1.3f, mult))));
                }
                else if (rollA < 60)
                {
                    items.Add(new HarvestYieldEntry("Hinge", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                if (hits >= 4 && rollB < 18)
                {
                    items.Add(new HarvestYieldEntry("MetalOre", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.Plastic:
            {
                AddScaled(items, "Plastic", 1.25f + 0.75f * hits, mult, minGuaranteed: 1);

                if (rollA < 35)
                {
                    items.Add(new HarvestYieldEntry("Rope", Math.Max(1, ScaleOptional(1.1f, mult))));
                }
                else if (rollA < 52)
                {
                    items.Add(new HarvestYieldEntry("Scrap", Math.Max(1, ScaleOptional(1.0f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.Glass:
            {
                AddScaled(items, "Glass", 0.65f + 0.45f * hits, mult, minGuaranteed: 1);
                AddScaled(items, "Scrap", 0.40f + 0.30f * hits, mult, minGuaranteed: 1);
                break;
            }

            case HarvestMaterialKind.Fabric:
            {
                AddScaled(items, "Rope", 1.0f + 0.60f * hits, mult, minGuaranteed: 1);

                if (rollA < 62)
                {
                    items.Add(new HarvestYieldEntry("Thatch", Math.Max(1, ScaleOptional(0.85f + 0.45f * hits, mult))));
                }

                if (rollB < 38)
                {
                    items.Add(new HarvestYieldEntry("Plastic", Math.Max(1, ScaleOptional(0.75f + 0.30f * hits, mult))));
                }

                break;
            }

            case HarvestMaterialKind.ClayAndCeramic:
            {
                AddScaled(items, "Clay", 1.05f + 0.65f * hits, mult, minGuaranteed: 1);

                if (rollA < 52)
                {
                    items.Add(new HarvestYieldEntry("Sand", Math.Max(1, ScaleOptional(0.8f + 0.40f * hits, mult))));
                }
                else if (rollA < 82)
                {
                    items.Add(new HarvestYieldEntry("Stone", Math.Max(1, ScaleOptional(0.7f + 0.35f * hits, mult))));
                }

                if (rollB < 30)
                {
                    items.Add(new HarvestYieldEntry("Dirt", Math.Max(1, ScaleOptional(1.0f, mult))));
                }
                else if (rollB < 52)
                {
                    items.Add(new HarvestYieldEntry("Thatch", Math.Max(1, ScaleOptional(1.1f, mult))));
                }

                break;
            }

            case HarvestMaterialKind.TechScrap:
            {
                AddScaled(items, "Scrap", 1.15f + 0.70f * hits, mult, minGuaranteed: 1);

                if (rollA < 54)
                {
                    items.Add(new HarvestYieldEntry("Bolt", Math.Max(1, ScaleOptional(0.85f + 0.30f * hits, mult))));
                }
                else
                {
                    items.Add(new HarvestYieldEntry("Hinge", Math.Max(1, ScaleOptional(0.75f + 0.25f * hits, mult))));
                }

                if (hits >= 3 && rollB < 36)
                {
                    items.Add(new HarvestYieldEntry("CopperOre", Math.Max(1, ScaleOptional(0.9f + 0.20f * hits, mult))));
                }

                if (rollC < 26)
                {
                    items.Add(new HarvestYieldEntry("Glass", Math.Max(1, ScaleOptional(1.0f, mult))));
                }
                else if (rollC < 52)
                {
                    items.Add(new HarvestYieldEntry("Plastic", Math.Max(1, ScaleOptional(1.1f, mult))));
                }

                break;
            }
        }

        return items;
    }

    /// <summary>
    /// Toplam ganimet planını 1..totalHits vuruşlarına kayıpsız olarak dağıtır.
    /// Böylece her vuruşta doğal geri bildirim verilir ve kısmi vuruş istismarı engellenir.
    /// </summary>
    public static IReadOnlyList<HarvestYieldEntry>[] DistributeYieldAcrossHits(
        IReadOnlyList<HarvestYieldEntry> totalYield,
        int totalHits)
    {
        int clampedHits = Math.Clamp(totalHits, 1, 20);
        var buckets = new List<HarvestYieldEntry>[clampedHits];
        for (int i = 0; i < clampedHits; i++)
        {
            buckets[i] = new List<HarvestYieldEntry>(2);
        }

        if (totalYield == null || totalYield.Count == 0)
        {
            var emptyResult = new IReadOnlyList<HarvestYieldEntry>[clampedHits];
            for (int i = 0; i < clampedHits; i++)
            {
                emptyResult[i] = Array.Empty<HarvestYieldEntry>();
            }

            return emptyResult;
        }

        for (int entryIdx = 0; entryIdx < totalYield.Count; entryIdx++)
        {
            HarvestYieldEntry entry = totalYield[entryIdx];
            if (entry.Amount <= 0 || string.IsNullOrEmpty(entry.ItemUniqueName))
            {
                continue;
            }

            if (entryIdx == 0 && entry.Amount >= clampedHits)
            {
                int perHit = entry.Amount / clampedHits;
                int remainder = entry.Amount % clampedHits;
                for (int h = 0; h < clampedHits; h++)
                {
                    int amt = perHit + (h == clampedHits - 1 ? remainder : 0);
                    if (amt > 0)
                    {
                        buckets[h].Add(new HarvestYieldEntry(entry.ItemUniqueName, amt));
                    }
                }
            }
            else if (entry.Amount > 1 && clampedHits >= 2)
            {
                int firstHalf = entry.Amount / 2;
                int finalPart = entry.Amount - firstHalf;
                int midHit = (clampedHits - 1) / 2;
                if (midHit == clampedHits - 1)
                {
                    buckets[clampedHits - 1].Add(entry);
                }
                else
                {
                    if (firstHalf > 0)
                    {
                        buckets[midHit].Add(new HarvestYieldEntry(entry.ItemUniqueName, firstHalf));
                    }

                    if (finalPart > 0)
                    {
                        buckets[clampedHits - 1].Add(new HarvestYieldEntry(entry.ItemUniqueName, finalPart));
                    }
                }
            }
            else
            {
                buckets[clampedHits - 1].Add(entry);
            }
        }

        var result = new IReadOnlyList<HarvestYieldEntry>[clampedHits];
        for (int i = 0; i < clampedHits; i++)
        {
            result[i] = buckets[i].Count > 0 ? buckets[i].ToArray() : Array.Empty<HarvestYieldEntry>();
        }

        return result;
    }

    /// <summary>
    /// Raft'ın Inventory.AddItem metodunda boş slota StackSize üstü tek seferde yazılmasını
    /// önlemek için toplam miktarı güvenli yığın parçalarına böler.
    /// </summary>
    public static IReadOnlyList<int> SplitIntoStackChunks(int totalAmount, int maxStackSize)
    {
        if (totalAmount <= 0)
        {
            return Array.Empty<int>();
        }

        int safeStack = Math.Max(1, maxStackSize);
        if (totalAmount <= safeStack)
        {
            return new[] { totalAmount };
        }

        int fullChunks = totalAmount / safeStack;
        int remainder = totalAmount % safeStack;
        var chunks = new int[fullChunks + (remainder > 0 ? 1 : 0)];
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

    public static int ComputeDurabilityLoss(bool consumeDurability, float durabilityMultiplier = 1.0f)
    {
        if (!consumeDurability)
        {
            return 0;
        }

        if (float.IsNaN(durabilityMultiplier) || float.IsInfinity(durabilityMultiplier))
        {
            return 1;
        }

        float clamped = Math.Clamp(durabilityMultiplier, 0f, 5f);
        if (clamped <= 0f)
        {
            return 0;
        }

        return Math.Clamp((int)Math.Round(clamped, MidpointRounding.AwayFromZero), 1, 10);
    }

    private static void AddScaled(
        List<HarvestYieldEntry> list,
        string itemUniqueName,
        float rawBase,
        float multiplier,
        int minGuaranteed)
    {
        int scaled = (int)Math.Round(rawBase * multiplier, MidpointRounding.AwayFromZero);
        int finalAmount = Math.Clamp(Math.Max(minGuaranteed, scaled), minGuaranteed, 100);
        if (finalAmount > 0)
        {
            list.Add(new HarvestYieldEntry(itemUniqueName, finalAmount));
        }
    }

    private static int ScaleOptional(float rawBase, float multiplier)
    {
        int scaled = (int)Math.Round(rawBase * multiplier, MidpointRounding.AwayFromZero);
        return Math.Clamp(scaled, 0, 50);
    }

    private static void AppendTreeSubSpeciesBonus(
        List<HarvestYieldEntry> items,
        TreeSubSpecies subSpecies,
        float mult,
        int seedRoll,
        int fruitRoll)
    {
        if (subSpecies == TreeSubSpecies.None)
        {
            return;
        }

        string? seedName = subSpecies switch
        {
            TreeSubSpecies.Palm => "Seed_Palm",
            TreeSubSpecies.Mango => "Seed_Mango",
            TreeSubSpecies.Banana => "Seed_Banana",
            TreeSubSpecies.Birch => "Seed_Birch",
            TreeSubSpecies.Pine => "Seed_Pine",
            _ => null,
        };

        if (!string.IsNullOrEmpty(seedName) && seedRoll < 40)
        {
            items.Add(new HarvestYieldEntry(seedName!, Math.Max(1, ScaleOptional(1.0f, mult))));
        }

        string? fruitName = subSpecies switch
        {
            TreeSubSpecies.Palm => "Coconut",
            TreeSubSpecies.Mango => "Mango",
            TreeSubSpecies.Banana => "Banana",
            _ => null,
        };

        if (!string.IsNullOrEmpty(fruitName) && fruitRoll < 30)
        {
            items.Add(new HarvestYieldEntry(fruitName!, Math.Max(1, ScaleOptional(1.0f, mult))));
        }
    }

    private static uint MixHash(uint x)
    {
        x ^= x >> 16;
        x *= 0x7FEB352Du;
        x ^= x >> 15;
        x *= 0x846CA68Bu;
        x ^= x >> 16;
        return x;
    }
}
