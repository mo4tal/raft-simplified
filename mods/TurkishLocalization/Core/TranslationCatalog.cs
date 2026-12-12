using System;
using System.Collections.Generic;
using RaftSimplified.TurkishLocalization.Core.TranslationDictionary;

namespace RaftSimplified.TurkishLocalization.Core;

/// <summary>
/// Raft'in I2.Loc terim anahtarlarini O(1) karma tablosu uzerinden sifir kare-basi
/// tahsisat (0 B/frame) ile Turkce karsiliklarina cozumleyen merkezi ceviri katalogu.
/// </summary>
public sealed class TranslationCatalog
{
    public const string TurkishLanguageName = "Türkçe";
    public const string TurkishLanguageAlias = "Turkish";
    public const string TurkishLanguageCode = "tr";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> BuiltInEntriesLazy =
        new(BuildBuiltInDictionary, isThreadSafe: true);

    private readonly Dictionary<string, string> _exactLookup;
    private readonly Dictionary<string, string> _ignoreCaseLookup;
    private int _activeOverrideCount;

    public static IReadOnlyDictionary<string, string> BuiltInEntries => BuiltInEntriesLazy.Value;

    public int Count => _exactLookup.Count;

    public int ActiveOverrideCount => _activeOverrideCount;

    public IReadOnlyDictionary<string, string> Entries => _exactLookup;

    public TranslationCatalog()
    {
        IReadOnlyDictionary<string, string> builtIn = BuiltInEntries;
        _exactLookup = new Dictionary<string, string>(builtIn.Count + 64, StringComparer.Ordinal);
        _ignoreCaseLookup = new Dictionary<string, string>(builtIn.Count + 64, StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, string> kv in builtIn)
        {
            _exactLookup[kv.Key] = kv.Value;
            _ignoreCaseLookup[kv.Key] = kv.Value;
        }
    }

    public static bool IsTurkishLanguageName(string? language)
    {
        if (string.IsNullOrEmpty(language))
        {
            return false;
        }

        return string.Equals(language, TurkishLanguageName, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(language, TurkishLanguageAlias, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(language, "Turkce", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(language, TurkishLanguageCode, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(language, "tr-TR", StringComparison.OrdinalIgnoreCase);
    }

    public bool TryGetTranslation(string? term, out string translation)
    {
        if (string.IsNullOrEmpty(term))
        {
            translation = string.Empty;
            return false;
        }

        string key = term!;
        if (_exactLookup.TryGetValue(key, out string? exact) && exact != null)
        {
            translation = exact;
            return true;
        }

        if (_ignoreCaseLookup.TryGetValue(key, out string? fallback) && fallback != null)
        {
            translation = fallback;
            return true;
        }

        // Ters egik cizgi (Kategori\Terim) normallestirmesi — yalnizca '\' iceriyorsa calisir
        if (key.IndexOf('\\') >= 0)
        {
            string normalized = key.Replace('\\', '/');
            if (_exactLookup.TryGetValue(normalized, out exact) && exact != null)
            {
                translation = exact;
                return true;
            }

            if (_ignoreCaseLookup.TryGetValue(normalized, out fallback) && fallback != null)
            {
                translation = fallback;
                return true;
            }
        }

        translation = string.Empty;
        return false;
    }

    public static bool TrySplitItemTerm(string? combinedTranslation, out string displayName, out string description)
    {
        if (string.IsNullOrEmpty(combinedTranslation))
        {
            displayName = string.Empty;
            description = string.Empty;
            return false;
        }

        string raw = combinedTranslation!;
        int atIndex = raw.IndexOf('@');
        if (atIndex < 0)
        {
            displayName = raw;
            description = string.Empty;
            return false;
        }

        displayName = raw.Substring(0, atIndex);
        description = raw.Substring(atIndex + 1);
        return true;
    }

    public void ResetToBuiltInAndApplyOverrides(IEnumerable<KeyValuePair<string, string>>? customOverrides)
    {
        _exactLookup.Clear();
        _ignoreCaseLookup.Clear();
        _activeOverrideCount = 0;

        foreach (KeyValuePair<string, string> kv in BuiltInEntries)
        {
            _exactLookup[kv.Key] = kv.Value;
            _ignoreCaseLookup[kv.Key] = kv.Value;
        }

        if (customOverrides == null)
        {
            return;
        }

        foreach (KeyValuePair<string, string> kv in customOverrides)
        {
            if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null)
            {
                continue;
            }

            string cleanKey = kv.Key.Trim().Replace('\\', '/');
            if (cleanKey.Length == 0)
            {
                continue;
            }

            _exactLookup[cleanKey] = kv.Value;
            _ignoreCaseLookup[cleanKey] = kv.Value;
            _activeOverrideCount++;
        }
    }

    private static IReadOnlyDictionary<string, string> BuildBuiltInDictionary()
    {
        var dict = new Dictionary<string, string>(2000, StringComparer.Ordinal);
        MenuAndSettingsTerms.Populate(dict);
        GameplayAndHudTerms.Populate(dict);
        ItemTerms.Populate(dict);
        dict["Item/SeaChart_Parchment"] = "Denizci Parşömen Haritası@Yarı-3D mini harita (F10) ve tam ekran keşif haritası (M) açar; kalıcı pinlerle pusulana yön verir.";
        BlockTerms.Populate(dict);
        StoryTerms.Populate(dict);
        StoryVoicelineTerms.Populate(dict);
        return dict;
    }
}
