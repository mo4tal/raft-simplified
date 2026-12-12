using System;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RaftSimplified.TurkishLocalization.Runtime;

/// <summary>
/// Windows ve Linux (Proton / Steam Deck) uzerinde hem TextMeshPro (SDF) hem klasik
/// UnityEngine.UI.Text bilesenlerinde Turkce karakterlerin (ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü)
/// kutu (□) olmadan jilet gibi keskin cizilmesini saglayan sifir-sizinti font yedek motoru.
/// </summary>
internal static class FontFallbackManager
{
    public const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string TurkishRequiredGlyphs = "çÇğĞıİöÖşŞüÜ";

    private const string PrewarmCharacterSet =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz" +
        "0123456789.,:;!?+-*/=()[]{}<>%#|'\"‹›«»•–—…“”";

    private static readonly string[] PreferredOsRegularFonts =
    {
        "Segoe UI",
        "Calibri",
        "Noto Sans",
        "Liberation Sans",
        "DejaVu Sans",
        "Arial",
        "Tahoma",
        "Ubuntu",
        "Cantarell",
    };

    private static readonly string[] PreferredOsBoldFonts =
    {
        "Segoe UI Bold",
        "Segoe UI Semibold",
        "Calibri Bold",
        "Noto Sans Bold",
        "Liberation Sans Bold",
        "DejaVu Sans Bold",
        "Arial Bold",
        "Tahoma Bold",
        "Segoe UI",
        "Noto Sans",
        "Liberation Sans",
        "DejaVu Sans",
        "Arial",
    };

    private const int MaxTrackedLegacyTexts = 4096;

    private readonly struct OriginalTextFontEntry
    {
        public readonly Text TextComponent;
        public readonly Font OriginalFont;

        public OriginalTextFontEntry(Text textComponent, Font originalFont)
        {
            TextComponent = textComponent;
            OriginalFont = originalFont;
        }
    }

    private static readonly HashSet<int> ProcessedTmpFontAssetIds = new();
    private static readonly Dictionary<int, Font?> LegacyFontReplacementById = new();
    private static readonly Dictionary<int, OriginalTextFontEntry> SwappedLegacyTextsById = new();

    private static Font? _regularTurkishFont;
    private static Font? _boldTurkishFont;
    private static TMP_FontAsset? _dynamicTmpFallback;
    private static bool _dynamicTmpFromBundledFont;
    private static bool _sceneHookRegistered;
    private static bool _initialized;
    private static bool _isScanningFonts;

    public static Font? RegularFont => _regularTurkishFont;
    public static Font? BoldFont => _boldTurkishFont;
    public static TMP_FontAsset? DynamicTmpFallback => _dynamicTmpFallback;

    public static void EnsureInitialized()
    {
        if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value || !Plugin.Settings.EnableFontFallback.Value)
        {
            return;
        }

        if (!_sceneHookRegistered)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _sceneHookRegistered = true;
        }

        _initialized = true;
        ScanAndUpgradeLoadedFontsAndTexts();
    }

    public static void RefreshAfterSourceUpdate()
    {
        if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value || !Plugin.Settings.EnableFontFallback.Value)
        {
            return;
        }

        if (!_initialized)
        {
            EnsureInitialized();
            return;
        }

        ScanAndUpgradeLoadedFontsAndTexts();
    }

    public static void ShutdownOnQuit()
    {
        if (_sceneHookRegistered)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _sceneHookRegistered = false;
        }

        ProcessedTmpFontAssetIds.Clear();
        LegacyFontReplacementById.Clear();
        SwappedLegacyTextsById.Clear();
        _initialized = false;
        _isScanningFonts = false;
    }

    /// <summary>
    /// Aktif dil Türkçe'den baska bir dile cevrildiginde klasik UI.Text bilesenlerinin
    /// orijinal vanilya fontlarini (orn. ChineseRocks, calibrib) eksiksiz geri yukler.
    /// </summary>
    public static void RestoreOriginalLegacyFonts()
    {
        if (SwappedLegacyTextsById.Count == 0)
        {
            return;
        }

        foreach (KeyValuePair<int, OriginalTextFontEntry> kv in SwappedLegacyTextsById)
        {
            Text txt = kv.Value.TextComponent;
            Font orig = kv.Value.OriginalFont;
            if (txt != null && orig != null && !ReferenceEquals(txt.font, orig))
            {
                txt.font = orig;
                txt.SetVerticesDirty();
            }
        }

        SwappedLegacyTextsById.Clear();
    }

    /// <summary>
    /// Text.OnEnable kancasindan cagrilir. Yalnizca aktif dil Türkçe iken O(1) int InstanceID
    /// sozluk aramasi yapar; Ingilizce veya diger dillerde vanilya fontlara hic dokunmaz.
    /// </summary>
    public static void UpgradeLegacyTextIfNeeded(Text? text)
    {
        if (!_initialized || text == null || !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        Font? currentFont = text.font;
        if (currentFont == null)
        {
            return;
        }

        int fontId = currentFont.GetInstanceID();
        if (!LegacyFontReplacementById.TryGetValue(fontId, out Font? replacement))
        {
            replacement = ComputeLegacyFontReplacement(currentFont);
            LegacyFontReplacementById[fontId] = replacement;
        }

        if (replacement != null && !ReferenceEquals(currentFont, replacement))
        {
            int textId = text.GetInstanceID();
            if (!SwappedLegacyTextsById.ContainsKey(textId))
            {
                if (SwappedLegacyTextsById.Count >= MaxTrackedLegacyTexts)
                {
                    PruneDeadLegacyTextEntries();
                }

                if (SwappedLegacyTextsById.Count < MaxTrackedLegacyTexts)
                {
                    SwappedLegacyTextsById[textId] = new OriginalTextFontEntry(text, currentFont);
                }
            }

            text.font = replacement;
            text.SetVerticesDirty();
        }
    }

    private static void PruneDeadLegacyTextEntries()
    {
        var deadKeys = new List<int>(64);
        foreach (KeyValuePair<int, OriginalTextFontEntry> kv in SwappedLegacyTextsById)
        {
            if (kv.Value.TextComponent == null)
            {
                deadKeys.Add(kv.Key);
            }
        }

        for (int i = 0; i < deadKeys.Count; i++)
        {
            SwappedLegacyTextsById.Remove(deadKeys[i]);
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            if (Plugin.Settings != null && Plugin.Settings.Enabled.Value && Plugin.Settings.EnableFontFallback.Value)
            {
                ScanAndUpgradeLoadedFontsAndTexts();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Sahne yuklemesinde font yedegi guncellenirken hata: {ex.Message}");
        }
    }

    private static void EnsureBaseFontsResolved()
    {
        // Raft'in kendi gomulu dinamik Noto TTF fontlari (resources.assets / sharedassets0.assets)
        // hem Windows hem Linux/Proton'da %100 Turkce Unicode gliflerini icerir ve oyunun
        // vanilya oranlariyla birebir uyumludur. Klasik UnityEngine.UI.Text bilesenleri icin
        // yalnizca gomulu font bulunamazsa OS dinamik fontu veya Arial.ttf yedegine dusulur.
        Font? raftRegular = TryFindBundledRaftUnicodeFont(preferBold: false);
        Font? raftBold = TryFindBundledRaftUnicodeFont(preferBold: true);

        if (_regularTurkishFont == null)
        {
            _regularTurkishFont = raftRegular
                                  ?? TryCreateVerifiedOsDynamicFont(PreferredOsRegularFonts)
                                  ?? GetBuiltinArialFallback();
        }
        else if (raftRegular != null && !ReferenceEquals(_regularTurkishFont, raftRegular) &&
                 !IsBundledRaftFontName(_regularTurkishFont.name))
        {
            _regularTurkishFont = raftRegular;
            LegacyFontReplacementById.Clear();
        }

        if (_boldTurkishFont == null)
        {
            _boldTurkishFont = raftBold
                               ?? TryCreateVerifiedOsDynamicFont(PreferredOsBoldFonts)
                               ?? _regularTurkishFont;
        }
        else if (raftBold != null && !ReferenceEquals(_boldTurkishFont, raftBold) &&
                 (_boldTurkishFont == _regularTurkishFont || !IsBundledRaftFontName(_boldTurkishFont.name)))
        {
            _boldTurkishFont = raftBold;
            LegacyFontReplacementById.Clear();
        }
    }

    private static void EnsureTmpFallbackCreatedAndAttached()
    {
        // Oncelik 1: Zaten olusturulmus paylasimli RaftTurkishFallback_DynamicSDF varsa yeniden kullan
        if (_dynamicTmpFallback == null)
        {
            TMP_FontAsset? existingShared = TryFindExistingSharedTurkishTmpFallback();
            if (existingShared != null)
            {
                _dynamicTmpFallback = existingShared;
                _dynamicTmpFromBundledFont = true;
            }
        }

        // Oncelik 2: Yalnizca gomulu font verisi ("Include Font Data") tasiyan Raft TTF fontlarindan
        // (NotoSemiCondensedRussianRegular / Bold / Roboto-Regular) dinamik SDF olustur.
        // ASLA Font.CreateDynamicFontFromOSFont(...) veya builtin Arial.ttf uzerinde CreateFontAsset cagirma!
        if (_dynamicTmpFallback == null || !_dynamicTmpFromBundledFont)
        {
            Font? bundledSource = TryFindBundledRaftUnicodeFont(preferBold: false)
                                  ?? TryFindBundledRaftUnicodeFont(preferBold: true);
            if (bundledSource != null)
            {
                TMP_FontAsset? created = CreateDynamicSdfTmpFont(bundledSource);
                if (created != null)
                {
                    _dynamicTmpFallback = created;
                    _dynamicTmpFromBundledFont = true;
                    ProcessedTmpFontAssetIds.Clear();
                }
            }
        }

        // Oncelik 3: Hicbir gomulu dinamik TTF bulunamadiysa (orn. kaynaklar henuz acilmadiysa),
        // OS/Arial uzerinde CreateFontAsset cagirmak yerine Raft'in hazir TMP_FontAsset varligini kullan.
        if (_dynamicTmpFallback == null)
        {
            _dynamicTmpFallback = TryFindBundledRaftTmpFontAsset();
            _dynamicTmpFromBundledFont = false;
        }

        if (_dynamicTmpFallback == null)
        {
            return;
        }

        try
        {
            List<TMP_FontAsset>? globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null && !globalFallbacks.Contains(_dynamicTmpFallback))
            {
                globalFallbacks.Insert(0, _dynamicTmpFallback);
            }
        }
        catch
        {
            // TMP_Settings henuz hazir degilse bir sonraki sahne taramasinda baglanir
        }
    }

    private static TMP_FontAsset? TryFindExistingSharedTurkishTmpFallback()
    {
        try
        {
            List<TMP_FontAsset>? globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null)
            {
                for (int i = 0; i < globalFallbacks.Count; i++)
                {
                    TMP_FontAsset candidate = globalFallbacks[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }
        }
        catch
        {
            // Resources taramasina gec
        }

        try
        {
            TMP_FontAsset[] loadedTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int i = 0; i < loadedTmp.Length; i++)
            {
                TMP_FontAsset candidate = loadedTmp[i];
                if (candidate != null &&
                    string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static TMP_FontAsset? TryFindBundledRaftTmpFontAsset()
    {
        string[] preferredTmpNames =
        {
            "NotoSans-ExtraCondensedSemiBold SDF",
            "calibrib SDF 2",
        };

        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int n = 0; n < preferredTmpNames.Length; n++)
                {
                    string targetName = preferredTmpNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(targetName) is TMP_FontAsset foundTmp)
                        {
                            return foundTmp;
                        }
                    }
                }
            }

            TMP_FontAsset[] allTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int n = 0; n < preferredTmpNames.Length; n++)
            {
                string targetName = preferredTmpNames[n];
                for (int i = 0; i < allTmp.Length; i++)
                {
                    TMP_FontAsset candidate = allTmp[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, targetName, StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            return TMP_Settings.defaultFontAsset;
        }
        catch
        {
            return null;
        }
    }

    private static TMP_FontAsset? CreateDynamicSdfTmpFont(Font sourceFont)
    {
        try
        {
            TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 44,
                atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (created == null)
            {
                return null;
            }

            created.name = SharedTurkishSdfAssetName;
            created.hideFlags |= HideFlags.HideAndDontSave;

            if (created.material != null)
            {
                created.material.hideFlags |= HideFlags.HideAndDontSave;
            }

            if (created.atlasTextures != null)
            {
                for (int i = 0; i < created.atlasTextures.Length; i++)
                {
                    if (created.atlasTextures[i] != null)
                    {
                        created.atlasTextures[i].hideFlags |= HideFlags.HideAndDontSave;
                    }
                }
            }

            created.TryAddCharacters(PrewarmCharacterSet, out _);
            Plugin.Log?.LogInfo($"Dinamik SDF Turkce TMP font yedegi olusturuldu (kaynak: {sourceFont.name}).");
            return created;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"TMP dinamik font yedegi olusturulamadi ({sourceFont.name}): {ex.Message}");
            return null;
        }
    }

    private static void ScanAndUpgradeLoadedFontsAndTexts()
    {
        if (_isScanningFonts)
        {
            return;
        }

        _isScanningFonts = true;
        try
        {
            EnsureBaseFontsResolved();
            EnsureTmpFallbackCreatedAndAttached();

            if (_dynamicTmpFallback != null)
            {
                TMP_FontAsset[] allTmpFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                for (int i = 0; i < allTmpFonts.Length; i++)
                {
                    TMP_FontAsset fa = allTmpFonts[i];
                    if (fa == null || ReferenceEquals(fa, _dynamicTmpFallback))
                    {
                        continue;
                    }

                    int id = fa.GetInstanceID();
                    if (!ProcessedTmpFontAssetIds.Add(id))
                    {
                        continue;
                    }

                    List<TMP_FontAsset>? table = fa.fallbackFontAssetTable;
                    if (table == null)
                    {
                        fa.fallbackFontAssetTable = new List<TMP_FontAsset>(2) { _dynamicTmpFallback };
                    }
                    else if (!table.Contains(_dynamicTmpFallback))
                    {
                        table.Add(_dynamicTmpFallback);
                    }
                }
            }

            if (I2IntegrationManager.IsTurkishCurrentlyActive())
            {
                Text[] allTexts = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < allTexts.Length; i++)
                {
                    UpgradeLegacyTextIfNeeded(allTexts[i]);
                }
            }
            else
            {
                RestoreOriginalLegacyFonts();
            }
        }
        finally
        {
            _isScanningFonts = false;
        }
    }

    private static Font? ComputeLegacyFontReplacement(Font font)
    {
        if (ReferenceEquals(font, _regularTurkishFont) || ReferenceEquals(font, _boldTurkishFont))
        {
            return null;
        }

        string fontName = font.name ?? string.Empty;

        // ChineseRocks: ALL-CAPS statik/bitmap baslik fontudur ve ğ, ı, İ, ş gliflerini icermez.
        if (fontName.IndexOf("ChineseRocks", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return _boldTurkishFont ?? _regularTurkishFont;
        }

        if (HasAllTurkishGlyphs(font))
        {
            return null;
        }

        bool wantsBold =
            fontName.Equals("calibrib", StringComparison.OrdinalIgnoreCase) ||
            fontName.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0 ||
            fontName.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0;

        return wantsBold ? (_boldTurkishFont ?? _regularTurkishFont) : _regularTurkishFont;
    }

    private static bool IsBundledRaftFontName(string? fontName)
    {
        if (string.IsNullOrEmpty(fontName))
        {
            return false;
        }

        return string.Equals(fontName, "NotoSemiCondensedRussianRegular", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "NotoSemiCondensedRussianBold", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "Roboto-Regular", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "NotoSans-ExtraCondensedSemiBold", StringComparison.OrdinalIgnoreCase);
    }

    private static Font? TryFindBundledRaftUnicodeFont(bool preferBold)
    {
        string primaryTarget = preferBold ? "NotoSemiCondensedRussianBold" : "NotoSemiCondensedRussianRegular";
        string secondaryTarget = preferBold ? "NotoSans-ExtraCondensedSemiBold" : "Roboto-Regular";

        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    LanguageSourceData? src = sources[i];
                    if (src == null)
                    {
                        continue;
                    }

                    if (src.FindAsset(primaryTarget) is Font foundPrimary && HasAllTurkishGlyphs(foundPrimary))
                    {
                        return foundPrimary;
                    }
                }
            }

            Font[] loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
            Font? secondaryCandidate = null;

            for (int i = 0; i < loadedFonts.Length; i++)
            {
                Font f = loadedFonts[i];
                if (f == null || !f.dynamic)
                {
                    continue;
                }

                if (string.Equals(f.name, primaryTarget, StringComparison.OrdinalIgnoreCase) && HasAllTurkishGlyphs(f))
                {
                    return f;
                }

                if (secondaryCandidate == null &&
                    string.Equals(f.name, secondaryTarget, StringComparison.OrdinalIgnoreCase) &&
                    HasAllTurkishGlyphs(f))
                {
                    secondaryCandidate = f;
                }
            }

            return secondaryCandidate;
        }
        catch
        {
            return null;
        }
    }

    private static Font? TryCreateVerifiedOsDynamicFont(string[] preferredOrder)
    {
        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            if (installed != null && installed.Length > 0)
            {
                var matched = new List<string>(6);
                for (int p = 0; p < preferredOrder.Length; p++)
                {
                    string target = preferredOrder[p];
                    for (int i = 0; i < installed.Length; i++)
                    {
                        if (string.Equals(installed[i], target, StringComparison.OrdinalIgnoreCase) &&
                            !matched.Contains(installed[i]))
                        {
                            matched.Add(installed[i]);
                            break;
                        }
                    }
                }

                if (matched.Count > 0)
                {
                    Font? osFont = Font.CreateDynamicFontFromOSFont(matched.ToArray(), 16);
                    if (osFont != null)
                    {
                        osFont.hideFlags |= HideFlags.HideAndDontSave;
                        if (HasAllTurkishGlyphs(osFont))
                        {
                            return osFont;
                        }
                    }
                }
            }

            // Dogrudan liste ile ikinci deneme (Proton/Wine uzerinde GetOSInstalledFontNames bos donerse)
            Font? directOsFont = Font.CreateDynamicFontFromOSFont(preferredOrder, 16);
            if (directOsFont != null)
            {
                directOsFont.hideFlags |= HideFlags.HideAndDontSave;
                if (HasAllTurkishGlyphs(directOsFont))
                {
                    return directOsFont;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"OS dinamik font sorgusu atlandi: {ex.Message}");
        }

        return null;
    }

    private static Font? GetBuiltinArialFallback()
    {
        try
        {
            Font? arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null)
            {
                arial.RequestCharactersInTexture(TurkishRequiredGlyphs, 16, FontStyle.Normal);
            }

            return arial;
        }
        catch
        {
            return null;
        }
    }

    private static bool HasAllTurkishGlyphs(Font? font)
    {
        if (font == null)
        {
            return false;
        }

        try
        {
            if (font.dynamic)
            {
                font.RequestCharactersInTexture(TurkishRequiredGlyphs, 16, FontStyle.Normal);
            }

            for (int i = 0; i < TurkishRequiredGlyphs.Length; i++)
            {
                if (!font.HasCharacter(TurkishRequiredGlyphs[i]))
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
