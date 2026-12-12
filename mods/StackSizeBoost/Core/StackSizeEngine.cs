using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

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

    /// <summary>
    /// Sohbet fontu Türkçe karakterleri destekliyorsa doğal Türkçe metni korur;
    /// aksi halde kutu (□) karakter oluşmaması için okunaklı cümle-düzeni ASCII Türkçeye dönüştürür.
    /// </summary>
    public static string FormatDisplayTurkish(string? input, bool supportsTurkishUnicode)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        if (supportsTurkishUnicode)
        {
            return input!;
        }

        bool allAscii = true;
        for (int i = 0; i < input!.Length; i++)
        {
            char c = input[i];
            if (!((c >= 32 && c <= 126) || c == '\n' || c == '\r' || c == '\t'))
            {
                allAscii = false;
                break;
            }
        }

        if (allAscii)
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 4);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            switch (c)
            {
                case 'ç': sb.Append('c'); break;
                case 'Ç': sb.Append('C'); break;
                case 'ğ': sb.Append('g'); break;
                case 'Ğ': sb.Append('G'); break;
                case 'ı': sb.Append('i'); break;
                case 'İ': sb.Append('I'); break;
                case 'ö': sb.Append('o'); break;
                case 'Ö': sb.Append('O'); break;
                case 'ş': sb.Append('s'); break;
                case 'Ş': sb.Append('S'); break;
                case 'ü': sb.Append('u'); break;
                case 'Ü': sb.Append('U'); break;
                case 'â': sb.Append('a'); break;
                case 'Â': sb.Append('A'); break;
                case 'î': sb.Append('i'); break;
                case 'Î': sb.Append('I'); break;
                case 'û': sb.Append('u'); break;
                case 'Û': sb.Append('U'); break;
                case '→': sb.Append("->"); break;
                case '—':
                case '–': sb.Append('-'); break;
                case '•': sb.Append('*'); break;
                case '…': sb.Append("..."); break;
                case '“':
                case '”':
                case '«':
                case '»': sb.Append('"'); break;
                case '‘':
                case '’': sb.Append('\''); break;
                case '✓':
                case '✔': sb.Append("OK"); break;
                case '×': sb.Append('x'); break;
                case '\u00A0': sb.Append(' '); break;
                default:
                    if ((c >= 32 && c <= 126) || c == '\n' || c == '\r' || c == '\t')
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }

        return sb.ToString();
    }
}
