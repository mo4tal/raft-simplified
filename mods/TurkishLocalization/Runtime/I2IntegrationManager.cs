using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using I2.Loc;
using RaftSimplified.TurkishLocalization.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RaftSimplified.TurkishLocalization.Runtime;

/// <summary>
/// I2.Loc.LocalizationManager ve Raft'in ItemManager yerellestirme akisina
/// "Türkçe" (tr) dilini dogal olarak kaydeden, ozel ceviri gecersiz kilma dosyasini
/// yukleyen ve CultureInfo.CurrentCulture'in bozulmasini onleyen entegrasyon yoneticisi.
/// </summary>
internal static class I2IntegrationManager
{
    /// <summary>
    /// LocalizationManager.CurrentLanguage property getter'i mCurrentLanguage henuz null/bos iken
    /// InitializeIfNeeded() -> UpdateSources() tetikledigi icin sonsuz ozyineleme (StackOverflowException)
    /// yaratir. Bu nedenle aktif dil yalnizca mCurrentLanguage statik alanindan O(1) okunur.
    /// </summary>
    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguage");

    private static readonly AccessTools.FieldRef<PauseMenu, Raft_Network?> PauseMenuNetworkRef =
        AccessTools.FieldRefAccess<PauseMenu, Raft_Network?>("network");

    private static readonly FieldInfo? AllAvailableItemsField =
        AccessTools.Field(typeof(ItemManager), "allAvailableItems");

    private static readonly LocalizationLifecycleGuard LifecycleGuard = new();
    private static readonly HashSet<int> RegisteredSourceHashes = new();
    private static string _previousNonTurkishLanguage = "English";

    private static bool _isUpdatingSources;
    private static bool _isHandlingLocalizeEvent;
    private static bool _isActivatingLanguage;
    private static bool _isRegisteringSources;
    private static bool _isInitializingManager;
    private static bool _isLocalizingItems;

    private static string? _cachedRawLanguageRef;
    private static bool _cachedIsTurkishActive;

    internal static bool IsUpdatingSources => _isUpdatingSources || LifecycleGuard.IsUpdatingSources;

    public static string? ReadCurrentLanguageRaw()
    {
        return CurrentLanguageFieldRef(null!);
    }

    public static bool IsTurkishCurrentlyActive()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled)
        {
            return false;
        }

        string? raw = ReadCurrentLanguageRaw();
        if (object.ReferenceEquals(raw, _cachedRawLanguageRef))
        {
            return _cachedIsTurkishActive;
        }

        bool isTurkish = TranslationCatalog.IsTurkishLanguageName(raw);
        _cachedRawLanguageRef = raw;
        _cachedIsTurkishActive = isTurkish;
        return isTurkish;
    }

    public static void Initialize()
    {
        if (_isInitializingManager)
        {
            return;
        }

        _isInitializingManager = true;
        try
        {
            EnforceInvariantThreadCultureSafety();
            LoadCustomOverridesFromDisk(logSummary: true);

            LocalizationManager.OnLocalizeEvent -= OnGlobalLocalizeEvent;
            LocalizationManager.OnLocalizeEvent += OnGlobalLocalizeEvent;

            EnsureSourcesInitializedOnce();
            RegisterTurkishIntoAllSources();
            FontFallbackManager.EnsureInitialized();

            if (Plugin.Settings.CachedAutoSelectTurkishOnStartup)
            {
                ActivateTurkishLanguage();
            }
            else if (IsTurkishCurrentlyActive())
            {
                RefreshAllGameTexts();
            }
        }
        finally
        {
            _isInitializingManager = false;
        }
    }

    public static void ShutdownOnQuit()
    {
        LocalizationManager.OnLocalizeEvent -= OnGlobalLocalizeEvent;
        RegisteredSourceHashes.Clear();
        LifecycleGuard.Reset();
        _isUpdatingSources = false;
        _isHandlingLocalizeEvent = false;
        _isActivatingLanguage = false;
        _isRegisteringSources = false;
        _isInitializingManager = false;
        _isLocalizingItems = false;
        _cachedRawLanguageRef = null;
        _cachedIsTurkishActive = false;
    }

    public static void HandleUpdateSourcesPostfix()
    {
        if (_isUpdatingSources ||
            !LifecycleGuard.TryEnterUpdateSources())
        {
            return;
        }

        _isUpdatingSources = true;
        try
        {
            if (Plugin.Settings != null && Plugin.Settings.CachedEnabled)
            {
                RegisterTurkishIntoAllSources();
                FontFallbackManager.RefreshAfterSourceUpdate();
            }
        }
        finally
        {
            _isUpdatingSources = false;
            LifecycleGuard.ExitUpdateSources();
        }
    }

    private static void EnsureSourcesInitializedOnce()
    {
        if (_isUpdatingSources || LifecycleGuard.IsUpdatingSources)
        {
            return;
        }

        List<LanguageSourceData>? sources = LocalizationManager.Sources;
        string? rawLang = ReadCurrentLanguageRaw();
        if (sources == null || sources.Count == 0 || string.IsNullOrEmpty(rawLang))
        {
            LocalizationManager.InitializeIfNeeded();
        }
    }

    private static void OnGlobalLocalizeEvent()
    {
        if (_isHandlingLocalizeEvent ||
            Plugin.Settings == null ||
            !Plugin.Settings.CachedEnabled ||
            !LifecycleGuard.TryEnterLocalizeEvent())
        {
            return;
        }

        _isHandlingLocalizeEvent = true;
        try
        {
            if (IsTurkishCurrentlyActive())
            {
                FontFallbackManager.RefreshAfterSourceUpdate();
                LocalizeLoadedItemsIfReady();
            }
            else
            {
                FontFallbackManager.RestoreOriginalLegacyFonts();
            }
        }
        finally
        {
            _isHandlingLocalizeEvent = false;
            LifecycleGuard.ExitLocalizeEvent();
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
        if (_isRegisteringSources ||
            Plugin.Settings == null ||
            !Plugin.Settings.CachedEnabled ||
            !LifecycleGuard.TryEnterRegisteringSources())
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
            LifecycleGuard.ExitRegisteringSources();
        }
    }

    public static void ToggleTurkishLanguage()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled || _isActivatingLanguage)
        {
            return;
        }

        EnsureSourcesInitializedOnce();
        RegisterTurkishIntoAllSources();

        if (IsTurkishCurrentlyActive())
        {
            if (!LifecycleGuard.TryEnterActivatingLanguage())
            {
                return;
            }

            _isActivatingLanguage = true;
            try
            {
                string fallbackLang = string.IsNullOrWhiteSpace(_previousNonTurkishLanguage)
                    ? "English"
                    : _previousNonTurkishLanguage;
                if (!LocalizationManager.HasLanguage(fallbackLang, AllowDiscartingRegion: true, Initialize: false))
                {
                    fallbackLang = "English";
                }

                string fallbackCode = LocalizationManager.GetLanguageCode(fallbackLang);
                if (string.IsNullOrEmpty(fallbackCode))
                {
                    fallbackCode = "en";
                }

                EnforceInvariantThreadCultureSafety();
                LocalizationManager.SetLanguageAndCode(
                    fallbackLang,
                    fallbackCode,
                    RememberLanguage: true,
                    Force: true);
                EnforceInvariantThreadCultureSafety();
                FontFallbackManager.RestoreOriginalLegacyFonts();
                RefreshAllGameTexts();
                Plugin.Log?.LogInfo($"Oyun dili degistirildi -> {ReadCurrentLanguageRaw() ?? fallbackLang}");
            }
            finally
            {
                _isActivatingLanguage = false;
                LifecycleGuard.ExitActivatingLanguage();
            }
        }
        else
        {
            ActivateTurkishLanguage();
        }
    }

    public static void ActivateTurkishLanguage()
    {
        if (Plugin.Settings == null ||
            !Plugin.Settings.CachedEnabled ||
            _isActivatingLanguage ||
            !LifecycleGuard.TryEnterActivatingLanguage())
        {
            return;
        }

        _isActivatingLanguage = true;
        try
        {
            EnsureSourcesInitializedOnce();
            EnforceInvariantThreadCultureSafety();
            RegisterTurkishIntoAllSources();

            string? current = ReadCurrentLanguageRaw();
            if (!string.IsNullOrWhiteSpace(current) && !TranslationCatalog.IsTurkishLanguageName(current))
            {
                _previousNonTurkishLanguage = current!;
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
        finally
        {
            _isActivatingLanguage = false;
            LifecycleGuard.ExitActivatingLanguage();
        }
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
            BroadcastLocalizeEventSafely();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Tum metinler yenilenirken hata: {ex.Message}");
        }
    }

    /// <summary>
    /// Vanilla Helper.BroadCastLocalizeEvent(), BepInEx Chainloader Awake sirasinda henuz yuklenmemis
    /// Scene 0 uzerinde GetRootGameObjects cagirip ArgumentException firlatabilir veya Start() calismamis
    /// PauseMenu.OnLocalizeEvent() icinde null Raft_Network referansina carpabilir.
    /// Assembly-CSharp.dll icindeki LocalizeEventInterface uygulayicilari (PauseMenu ve BlueprintComponent)
    /// yalnizca aktif dunya sahnesinde ve alanlari baslatildiktan sonra O(1) guvenle guncellenir.
    /// </summary>
    private static void BroadcastLocalizeEventSafely()
    {
        if (Raft_Network.InMenuScene ||
            !Raft_Network.WorldHasBeenRecieved ||
            ComponentManager<Raft_Network>.Value == null)
        {
            return;
        }

        try
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
            {
                return;
            }

            PauseMenu? pauseMenu = ComponentManager<PauseMenu>.Value;
            if (pauseMenu != null && PauseMenuNetworkRef(pauseMenu) != null)
            {
                try
                {
                    pauseMenu.OnLocalizeEvent();
                }
                catch (Exception pauseEx)
                {
                    Plugin.Log?.LogDebug($"PauseMenu yerellestirme guncellemesi atlandi: {pauseEx.Message}");
                }
            }

            Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
            if (localPlayer != null)
            {
                BlueprintComponent[] blueprints = localPlayer.GetComponentsInChildren<BlueprintComponent>(includeInactive: true);
                for (int i = 0; i < blueprints.Length; i++)
                {
                    BlueprintComponent bp = blueprints[i];
                    if (bp == null)
                    {
                        continue;
                    }

                    try
                    {
                        bp.OnLocalizeEvent();
                    }
                    catch (Exception bpEx)
                    {
                        Plugin.Log?.LogDebug($"BlueprintComponent yerellestirme guncellemesi atlandi: {bpEx.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Guvenli LocalizeEvent yayini atlandi: {ex.Message}");
        }
    }

    public static void LocalizeLoadedItemsIfReady()
    {
        if (_isLocalizingItems || !ItemManager.ItemsLoaded)
        {
            return;
        }

        _isLocalizingItems = true;
        try
        {
            if (AllAvailableItemsField?.GetValue(null) is not List<Item_Base> allItems || allItems.Count == 0)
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
        finally
        {
            _isLocalizingItems = false;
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
