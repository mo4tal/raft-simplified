using System;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Windows ve Linux/Proton üzerinde Türkçe karakterleri (<c>ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü</c>)
/// ve küçük puntolu metinleri bulanıklık olmadan jilet keskinliğinde çizen dinamik SDF
/// <see cref="TMP_FontAsset"/> sağlayıcısı.
/// </summary>
internal static class MobBarFontProvider
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";

    private const string PrewarmGlyphSet =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /%+-().,:'\"!?" +
        "çğıİöşüÇĞÖŞÜ";

    private static TMP_FontAsset? _primaryFontAsset;
    private static bool _isEnsuringI2Sources;

    public static TMP_FontAsset? GetOrCreateCrispFont()
    {
        if (_primaryFontAsset != null)
        {
            return _primaryFontAsset;
        }

        // Oncelik 1: TurkishLocalization tarafindan olusturulan RaftTurkishFallback_DynamicSDF varsa dogrudan paylas
        TMP_FontAsset? sharedFallback = TryFindSharedTurkishTmpFallback();
        if (sharedFallback != null)
        {
            sharedFallback.TryAddCharacters(PrewarmGlyphSet, out _);
            _primaryFontAsset = sharedFallback;
            return _primaryFontAsset;
        }

        // Oncelik 2: Raft'in gomulu font verisi ("Include Font Data") tasiyan Noto/Roboto TTF fontundan SDF uret.
        // ASLA Font.CreateDynamicFontFromOSFont(...) veya builtin Arial.ttf uzerinde CreateFontAsset cagrilmaz!
        Font? bundledSource = TryFindBundledRaftDynamicFont();
        if (bundledSource != null)
        {
            try
            {
                TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                    bundledSource,
                    samplingPointSize: 44,
                    atlasPadding: 5,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 1024,
                    atlasHeight: 1024,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (created != null)
                {
                    created.name = "MobHealthBar_CrispTurkishSDF";
                    created.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    ProtectTmpFontAsset(created);
                    created.TryAddCharacters(PrewarmGlyphSet, out _);
                    _primaryFontAsset = created;
                    return _primaryFontAsset;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogDebug($"MobHealthBar SDF font olusturma uyarisi: {ex.Message}");
            }
        }

        // Oncelik 3: Raft'in paketli TMP_FontAsset varligi (NotoSans-ExtraCondensedSemiBold SDF / calibrib SDF 2 / default)
        _primaryFontAsset = TryFindBundledRaftTmpFontAsset();
        return _primaryFontAsset;
    }

    private static TMP_FontAsset? TryFindSharedTurkishTmpFallback()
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

    private static void EnsureI2SourcesInitializedSafely()
    {
        if (_isEnsuringI2Sources)
        {
            return;
        }

        if (LocalizationManager.Sources == null || LocalizationManager.Sources.Count == 0)
        {
            _isEnsuringI2Sources = true;
            try
            {
                LocalizationManager.InitializeIfNeeded();
            }
            catch
            {
                // Kaynaklar hazir degilse Resources taramasi ile devam et
            }
            finally
            {
                _isEnsuringI2Sources = false;
            }
        }
    }

    private static Font? TryFindBundledRaftDynamicFont()
    {
        string[] bundledNames =
        {
            "NotoSemiCondensedRussianRegular",
            "NotoSemiCondensedRussianBold",
            "Roboto-Regular",
        };

        try
        {
            EnsureI2SourcesInitializedSafely();

            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int n = 0; n < bundledNames.Length; n++)
                {
                    string wanted = bundledNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(wanted) is Font found && SupportsTurkish(found))
                        {
                            return found;
                        }
                    }
                }
            }

            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int n = 0; n < bundledNames.Length; n++)
            {
                string wanted = bundledNames[n];
                for (int i = 0; i < fonts.Length; i++)
                {
                    Font f = fonts[i];
                    if (f != null &&
                        f.dynamic &&
                        string.Equals(f.name, wanted, StringComparison.OrdinalIgnoreCase) &&
                        SupportsTurkish(f))
                    {
                        return f;
                    }
                }
            }
        }
        catch
        {
            // Hazir TMP_FontAsset yedegine gec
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
                    string wanted = preferredTmpNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(wanted) is TMP_FontAsset foundTmp)
                        {
                            return foundTmp;
                        }
                    }
                }
            }

            TMP_FontAsset[] allTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int n = 0; n < preferredTmpNames.Length; n++)
            {
                string wanted = preferredTmpNames[n];
                for (int i = 0; i < allTmp.Length; i++)
                {
                    TMP_FontAsset candidate = allTmp[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, wanted, StringComparison.OrdinalIgnoreCase))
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

    private static bool SupportsTurkish(Font font)
    {
        try
        {
            if (font.dynamic)
            {
                font.RequestCharactersInTexture(RequiredTurkishGlyphs, 16, FontStyle.Normal);
            }

            for (int i = 0; i < RequiredTurkishGlyphs.Length; i++)
            {
                if (!font.HasCharacter(RequiredTurkishGlyphs[i]))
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

    private static void ProtectTmpFontAsset(TMP_FontAsset fontAsset)
    {
        fontAsset.hideFlags |= HideFlags.HideAndDontSave;
        if (fontAsset.material != null)
        {
            fontAsset.material.hideFlags |= HideFlags.HideAndDontSave;
        }

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                Texture2D tex = fontAsset.atlasTextures[i];
                if (tex != null)
                {
                    tex.hideFlags |= HideFlags.HideAndDontSave;
                }
            }
        }
    }
}
