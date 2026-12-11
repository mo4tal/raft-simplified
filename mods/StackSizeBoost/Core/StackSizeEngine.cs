using System;
using System.Collections.Generic;
using System.Globalization;

namespace RaftSimplified.StackSizeBoost.Core;

public static class StackSizeEngine
{
    public static float ParsePositiveFloat(
        string? raw,
        float fallback,
        float minAllowed,
        float maxAllowed,
        out bool warned)
    {
        warned = false;
        float safeFallback = Math.Clamp(fallback, minAllowed, maxAllowed);

        if (string.IsNullOrWhiteSpace(raw))
        {
            warned = true;
            return safeFallback;
        }

        string normalized = raw.Trim()
            .Replace("x", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(" ", string.Empty);

        if (normalized.IndexOf(',') >= 0)
        {
            normalized = normalized.Replace(',', '.');
        }

        if (!float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ||
            float.IsNaN(parsed) ||
            float.IsInfinity(parsed) ||
            parsed < minAllowed)
        {
            warned = true;
            return safeFallback;
        }

        if (parsed > maxAllowed)
        {
            warned = true;
            return maxAllowed;
        }

        return parsed;
    }

    public static HashSet<string> ParseCsvSet(string? raw)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return set;
        }

        string[] parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string trimmed = parts[i].Trim();
            if (trimmed.Length > 0)
            {
                set.Add(trimmed);
            }
        }

        return set;
    }

    public static Dictionary<string, int> ParseItemOverrides(string? raw)
    {
        var overrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return overrides;
        }

        string[] entries = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Length; i++)
        {
            string entry = entries[i].Trim();
            int sep = entry.IndexOf(':');
            if (sep <= 0 || sep >= entry.Length - 1)
            {
                continue;
            }

            string itemName = entry.Substring(0, sep).Trim();
            string sizePart = entry.Substring(sep + 1).Trim();
            if (itemName.Length == 0)
            {
                continue;
            }

            if (int.TryParse(sizePart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int size) && size > 0)
            {
                overrides[itemName] = size;
            }
        }

        return overrides;
    }

    public static bool IsProtectedFromStackBoost(StackItemDescriptor item, StackBoostSettings settings)
    {
        if (item.VanillaStackSize <= 1)
        {
            return true;
        }

        if (item.IsEquipment || item.IsBlueprint)
        {
            return true;
        }

        if (settings.ExcludeMultiUseItems && item.MaxUses > 1)
        {
            return true;
        }

        return false;
    }

    public static int ComputeTargetStackSize(StackItemDescriptor item, StackBoostSettings settings)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        if (settings == null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (IsProtectedFromStackBoost(item, settings) || settings.IsExcluded(item.UniqueName))
        {
            return item.VanillaStackSize;
        }

        if (settings.ItemOverrides.TryGetValue(item.UniqueName.Trim(), out int explicitSize))
        {
            return Math.Clamp(explicitSize, 1, settings.MaxStackSize);
        }

        double raw = (double)item.VanillaStackSize * settings.GlobalMultiplier * settings.GetCategoryMultiplier(item.Category);
        int computed = settings.RoundToMultipleOfFive
            ? RoundToNearestFiveUpOnTie(raw)
            : (int)Math.Round(raw, MidpointRounding.AwayFromZero);

        if (computed < 2)
        {
            computed = 2;
        }

        if (settings.MinimumBoostedStackSize > 0 && computed < settings.MinimumBoostedStackSize)
        {
            computed = settings.MinimumBoostedStackSize;
        }

        return Math.Clamp(computed, 2, settings.MaxStackSize);
    }

    public static int RoundToNearestFiveUpOnTie(double value)
    {
        if (value <= 1.0)
        {
            return 1;
        }

        // +2.5 + Floor(/5)*5 tam buçuklarda (7.5 -> 10, 12.5 -> 15, 37.5 -> 40) yukarı yuvarlar.
        return (int)Math.Floor((value + 2.5) / 5.0) * 5;
    }

    public static bool TryParseChatCommand(string? raw, out string subCommand)
    {
        subCommand = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw.Trim();
        const string command = "/stackstats";
        if (!trimmed.StartsWith(command, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (trimmed.Length == command.Length)
        {
            return true;
        }

        if (!char.IsWhiteSpace(trimmed[command.Length]))
        {
            return false;
        }

        subCommand = trimmed.Substring(command.Length).Trim().ToLowerInvariant();
        return true;
    }

    public static int ResolveSynchronizedStackSize(int currentInstanceStackSize, int baseItemStackSize)
    {
        return baseItemStackSize > 0 ? baseItemStackSize : currentInstanceStackSize;
    }
}
