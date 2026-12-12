using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using I2.Loc;
using RaftSimplified.TurkishLocalization.Core;

namespace RaftSimplified.TurkishLocalization.Runtime;

/// <summary>
/// I2.Loc.LocalizationManager ve Raft'in ItemManager yerellestirme akisina
/// "Türkçe" (tr) dilini dogal olarak kaydeden, ozel ceviri gecersiz kilma dosyasini
/// yukleyen ve CultureInfo.CurrentCulture'in bozulmasini onleyen entegrasyon yoneticisi.
/// </summary>
internal static class I2IntegrationManager
{
    private static readonly HashSet<int> RegisteredSourceHashes = new();
    private static string _previousNonTurkishLanguage = "English";
    private static bool _isRegisteringSources;

    public static bool IsTurkishCurrentlyActive()
    {
        if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value)
        {
            return false;
        }

        return TranslationCatalog.IsTurkishLanguageName(LocalizationManager.CurrentLanguage);
    }

    public static void Initialize()
    {
        EnforceInvariantThreadCultureSafety();
        LoadCustomOverridesFromDisk(logSummary: true);

        LocalizationManager.OnLocalizeEvent -= OnGlobalLocalizeEvent;
        LocalizationManager.OnLocalizeEvent += OnGlobalLocalizeEvent;

        LocalizationManager.InitializeIfNeeded();
        RegisterTurkishIntoAllSources();
        FontFallbackManager.EnsureInitialized();

        if (Plugin.Settings.AutoSelectTurkishOnStartup.Value)
        {
            ActivateTurkishLanguage();
        }
        else if (IsTurkishCurrentlyActive())
        {
            RefreshAllGameTexts();
        }
    }

    public static void ShutdownOnQuit()
    {
        LocalizationManager.OnLocalizeEvent -= OnGlobalLocalizeEvent;
        RegisteredSourceHashes.Clear();
    }

    private static void OnGlobalLocalizeEvent()
    {
        if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value)
        {
            return;
        }

        if (IsTurkishCurrentlyActive())
        {
            FontFallbackManager.RefreshAfterSourceUpdate();
        }
        else
        {
            FontFallbackManager.RestoreOriginalLegacyFonts();
        }
    }

    public static void EnforceInvariantThreadCultureSafety()
    {
        try
        {
            // I2.Loc'un dil degisiminde Thread.CurrentThread.CurrentCulture'a yazmasini devre disi birak;
            // mevcut global CultureInfo.CurrentCulture'a ASLA dokunma!
            LocalizationManager.EnableChangingCultureInfo(bEnable: false);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"CultureInfo koruma kontrolu: {ex.Message}");
        }
    }

    public static void RegisterTurkishIntoAllSources()
    {
        if (_isRegisteringSources || Plugin.Settings == null || !Plugin.Settings.Enabled.Value)
        {
            return;
        }

        _isRegisteringSources = true;
        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources == null || sources.Count == 0)
            {
                return;
            }

            for (int i = 0; i < sources.Count; i++)
            {
                LanguageSourceData? source = sources[i];
                if (source == null)
                {
                    continue;
                }

                PopulateSourceWithTurkish(source);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"I2.Loc kaynaklarina Türkçe eklenirken hata: {ex.Message}");
        }
        finally
        {
            _isRegisteringSources = false;
        }
    }

    public static void ToggleTurkishLanguage()
    {
        if (!Plugin.Settings.Enabled.Value)
        {
            return;
        }

        RegisterTurkishIntoAllSources();

        if (IsTurkishCurrentlyActive())
        {
            string fallbackLang = string.IsNullOrWhiteSpace(_previousNonTurkishLanguage)
                ? "English"
                : _previousNonTurkishLanguage;
            if (!LocalizationManager.HasLanguage(fallbackLang))
            {
                fallbackLang = "English";
            }

            LocalizationManager.CurrentLanguage = fallbackLang;
            FontFallbackManager.RestoreOriginalLegacyFonts();
            RefreshAllGameTexts();
            Plugin.Log?.LogInfo($"Oyun dili degistirildi -> {LocalizationManager.CurrentLanguage}");
        }
        else
        {
            ActivateTurkishLanguage();
        }
    }

    public static void ActivateTurkishLanguage()
    {
        if (!Plugin.Settings.Enabled.Value)
        {
            return;
        }

        EnforceInvariantThreadCultureSafety();
        RegisterTurkishIntoAllSources();

        string current = LocalizationManager.CurrentLanguage;
        if (!string.IsNullOrWhiteSpace(current) && !TranslationCatalog.IsTurkishLanguageName(current))
        {
            _previousNonTurkishLanguage = current;
        }

        if (!TranslationCatalog.IsTurkishLanguageName(current))
        {
            LocalizationManager.SetLanguageAndCode(
                TranslationCatalog.TurkishLanguageName,
                TranslationCatalog.TurkishLanguageCode,
                RememberLanguage: true,
                Force: true);
        }

        EnforceInvariantThreadCultureSafety();
        FontFallbackManager.RefreshAfterSourceUpdate();
        RefreshAllGameTexts();
    }

    public static void ReloadOverridesAndRefresh()
    {
        LoadCustomOverridesFromDisk(logSummary: true);
        RegisteredSourceHashes.Clear();
        RegisterTurkishIntoAllSources();
        RefreshAllGameTexts();
    }

    public static void RefreshAllGameTexts()
    {
        try
        {
            EnforceInvariantThreadCultureSafety();
            LocalizationManager.LocalizeAll(Force: true);
            LocalizeLoadedItemsIfReady();
            Helper.BroadCastLocalizeEvent();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Tum metinler yenilenirken hata: {ex.Message}");
        }
    }

    public static void LocalizeLoadedItemsIfReady()
    {
        try
        {
            if (!ItemManager.ItemsLoaded)
            {
                return;
            }

            List<Item_Base>? allItems = ItemManager.GetAllItems();
            if (allItems == null)
            {
                return;
            }

            for (int i = 0; i < allItems.Count; i++)
            {
                Item_Base item = allItems[i];
                ItemInstance_Inventory? inv = item != null ? item.settings_Inventory : null;
                if (inv == null || string.IsNullOrEmpty(inv.LocalizationTerm))
                {
                    continue;
                }

                string translated = Helper.GetTerm(inv.LocalizationTerm);
                if (TranslationCatalog.TrySplitItemTerm(translated, out string dispName, out string desc))
                {
                    inv.DisplayName = dispName;
                    inv.Description = desc;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Esya isimleri guncellenirken hata: {ex.Message}");
        }
    }

    private static void PopulateSourceWithTurkish(LanguageSourceData source)
    {
        int langIndex = source.GetLanguageIndex(TranslationCatalog.TurkishLanguageName, AllowDiscartingRegion: false, SkipDisabled: false);
        if (langIndex < 0)
        {
            source.AddLanguage(TranslationCatalog.TurkishLanguageName, TranslationCatalog.TurkishLanguageCode);
            langIndex = source.GetLanguageIndex(TranslationCatalog.TurkishLanguageName, AllowDiscartingRegion: false, SkipDisabled: false);
        }

        if (langIndex < 0)
        {
            return;
        }

        int sourceKey = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(source);
        bool firstTimeForSource = RegisteredSourceHashes.Add(sourceKey);

        List<TermData>? terms = source.mTerms;
        if (terms == null)
        {
            return;
        }

        int languageCount = source.mLanguages.Count;
        int appliedCount = 0;

        for (int i = 0; i < terms.Count; i++)
        {
            TermData? termData = terms[i];
            if (termData == null || string.IsNullOrEmpty(termData.Term))
            {
                continue;
            }

            if (termData.Languages.Length < languageCount)
            {
                Array.Resize(ref termData.Languages, languageCount);
                Array.Resize(ref termData.Flags, languageCount);
            }

            if (TryResolveFontTermForTurkish(termData.Term, out string fontAssetName))
            {
                termData.Languages[langIndex] = fontAssetName;
                continue;
            }

            if (Plugin.Catalog.TryGetTranslation(termData.Term, out string trText))
            {
                termData.Languages[langIndex] = trText;
                appliedCount++;
            }
        }

        source.UpdateDictionary(force: firstTimeForSource);

        if (firstTimeForSource && appliedCount > 0)
        {
            Plugin.Log?.LogInfo(
                $"I2.Loc kaynagina '{TranslationCatalog.TurkishLanguageName}' eklendi ({appliedCount} ceviri terimi aktif).");
        }
    }

    public static bool TryResolveFontTermForTurkish(string? term, out string fontAssetName)
    {
        switch (term)
        {
            case "Fonts/Calibrib":
                fontAssetName = "NotoSemiCondensedRussianRegular";
                return true;
            case "Fonts/ChineseRocks":
                fontAssetName = "NotoSemiCondensedRussianBold";
                return true;
            case "Fonts/tt_marks_rough_bold":
                fontAssetName = "NotoSans-ExtraCondensedSemiBold SDF";
                return true;
            case "Fonts/CalibriTMP":
                fontAssetName = "NotoSans-ExtraCondensedSemiBold SDF";
                return true;
            case "Fonts/monorama-medium":
                fontAssetName = "NotoSans-ExtraCondensedSemiBold SDF";
                return true;
            case "Fonts/Dialog":
                fontAssetName = "calibrib SDF 2";
                return true;
            default:
                fontAssetName = string.Empty;
                return false;
        }
    }

    private static void LoadCustomOverridesFromDisk(bool logSummary)
    {
        try
        {
            string fileName = Plugin.Settings.CustomOverridesFileName.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(fileName))
            {
                Plugin.Catalog.ResetToBuiltInAndApplyOverrides(null);
                return;
            }

            string configDir = Paths.ConfigPath;
            string fullPath = Path.IsPathRooted(fileName) ? fileName : Path.Combine(configDir, fileName);

            if (!File.Exists(fullPath))
            {
                Plugin.Catalog.ResetToBuiltInAndApplyOverrides(null);
                if (Plugin.Settings.ExportTemplateOverridesFile.Value &&
                    fullPath.EndsWith(".tsv", StringComparison.OrdinalIgnoreCase))
                {
                    string? parentDir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(parentDir))
                    {
                        Directory.CreateDirectory(parentDir);
                    }

                    File.WriteAllText(fullPath, TranslationOverrideSerializer.BuildSampleTemplateTsv(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                }

                return;
            }

            string rawContent = File.ReadAllText(fullPath, Encoding.UTF8);
            Dictionary<string, string> overrides = TranslationOverrideSerializer.ParseAuto(rawContent, fullPath);
            Plugin.Catalog.ResetToBuiltInAndApplyOverrides(overrides);

            if (logSummary && overrides.Count > 0)
            {
                Plugin.Log?.LogInfo($"Ozel ceviri dosyasindan {overrides.Count} terim yuklendi: {fullPath}");
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"Ozel ceviri dosyasi okunamadi: {ex.Message}");
            Plugin.Catalog.ResetToBuiltInAndApplyOverrides(null);
        }
    }
}
