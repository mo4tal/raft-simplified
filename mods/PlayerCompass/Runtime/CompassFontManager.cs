using System;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.PlayerCompass.Runtime;

/// <summary>
/// Windows ve Linux/Proton ortamlarında Türkçe karakterleri (ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü)
/// eksiksiz ve jilet netliğinde (SDFAA + tek geçişli ince Underlay gölge) çizen TMP font yöneticisi.
/// </summary>
internal static class CompassFontManager
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";
    private const string CompassPrewarmCharacters =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzçğıİöşüÇĞÖŞÜâîûÂÎÛ.,+-/()[]!°•— ";

    private static TMP_FontAsset? _primaryFontAsset;
    private static Material? _shadowedMaterial;
    private static bool _isEnsuringI2Sources;

    public static bool SupportsWarningGlyph { get; private set; }

    public static TMP_FontAsset? GetOrCreateCrispFont(out Material? sharedShadowMaterial)
    {
        if (_primaryFontAsset != null)
        {
            sharedShadowMaterial = _shadowedMaterial != null ? _shadowedMaterial : _primaryFontAsset.material;
            return _primaryFontAsset;
        }

        // Oncelik 1: TurkishLocalization tarafindan olusturulan RaftTurkishFallback_DynamicSDF varsa dogrudan kullan
        TMP_FontAsset? sharedFallback = TryFindSharedTurkishTmpFallback();
        if (sharedFallback != null)
        {
            sharedFallback.TryAddCharacters(CompassPrewarmCharacters, out _);
            _primaryFontAsset = sharedFallback;
            _shadowedMaterial = CreateCrispUnderlayShadowMaterial(sharedFallback.material);
            sharedShadowMaterial = _shadowedMaterial ?? sharedFallback.material;
            ProbeWarningGlyph(_primaryFontAsset);
            return _primaryFontAsset;
        }

        TMP_FontAsset? existingGameTmp = FindExistingCleanGameTmpFont();

        // Oncelik 2: Raft'in gomulu font verisi ("Include Font Data") tasiyan Noto/Roboto TTF fontundan SDF uret.
        // ASLA Font.CreateDynamicFontFromOSFont(...) veya builtin Arial.ttf uzerinde CreateFontAsset cagrilmaz!
        Font? bundledSource = TryFindBundledRaftDynamicFont();
        if (bundledSource != null)
        {
            try
            {
                TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                    bundledSource,
                    samplingPointSize: 56,
                    atlasPadding: 6,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 1024,
                    atlasHeight: 1024,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (created != null && created.material != null)
                {
                    MarkFontAssetDontSave(created, "RaftSimplified_PlayerCompass_SDF");

                    if (created.material.shader == null && existingGameTmp != null && existingGameTmp.material != null)
                    {
                        created.material.shader = existingGameTmp.material.shader;
                    }

                    created.TryAddCharacters(CompassPrewarmCharacters, out _);

                    _primaryFontAsset = created;
                    _shadowedMaterial = CreateCrispUnderlayShadowMaterial(created.material);
                    sharedShadowMaterial = _shadowedMaterial ?? created.material;
                    ProbeWarningGlyph(_primaryFontAsset);
                    return _primaryFontAsset;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogDebug($"Dinamik SDF TMP_FontAsset oluşturulamadı, yedek yol deneniyor: {ex.Message}");
            }
        }

        // Oncelik 3: Raft'in kendi paketli TMP_FontAsset varligi (NotoSans-ExtraCondensedSemiBold SDF / calibrib SDF 2 / default)
        if (existingGameTmp != null)
        {
            _primaryFontAsset = existingGameTmp;
            _shadowedMaterial = CreateCrispUnderlayShadowMaterial(existingGameTmp.material);
            sharedShadowMaterial = _shadowedMaterial ?? existingGameTmp.material;
            ProbeWarningGlyph(_primaryFontAsset);
            return _primaryFontAsset;
        }

        sharedShadowMaterial = null;
        return null;
    }

    private static void ProbeWarningGlyph(TMP_FontAsset? font)
    {
        SupportsWarningGlyph = false;
        if (font == null)
        {
            return;
        }

        try
        {
            SupportsWarningGlyph = font.HasCharacter('\u26A0', searchFallbacks: true, tryAddCharacter: true);
        }
        catch
        {
            SupportsWarningGlyph = false;
        }
    }

    public static void ReleaseOnApplicationQuit()
    {
        if (_shadowedMaterial != null)
        {
            UnityEngine.Object.Destroy(_shadowedMaterial);
            _shadowedMaterial = null;
        }

        // Yalnızca bizim oluşturduğumuz dinamik font varlığını temizle; paylaşımlı veya oyun asset'lerine dokunma
        if (_primaryFontAsset != null &&
            _primaryFontAsset.name.StartsWith("RaftSimplified_", StringComparison.Ordinal))
        {
            DestroyDynamicTmpFont(_primaryFontAsset);
        }

        _primaryFontAsset = null;
        SupportsWarningGlyph = false;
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

    private static TMP_FontAsset? FindExistingCleanGameTmpFont()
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

            TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (all != null)
            {
                for (int n = 0; n < preferredTmpNames.Length; n++)
                {
                    string wanted = preferredTmpNames[n];
                    for (int i = 0; i < all.Length; i++)
                    {
                        TMP_FontAsset candidate = all[i];
                        if (candidate != null &&
                            string.Equals(candidate.name, wanted, StringComparison.OrdinalIgnoreCase))
                        {
                            return candidate;
                        }
                    }
                }
            }

            CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
            if (ch != null && ch.notebookHotkeyText != null && ch.notebookHotkeyText.font != null)
            {
                return ch.notebookHotkeyText.font;
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }
        }
        catch
        {
            // Başlangıç sahnesinde TMP_Settings henüz yüklenmemişse sessizce geç
        }

        return null;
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

    private static Material? CreateCrispUnderlayShadowMaterial(Material? baseMaterial)
    {
        if (baseMaterial == null || baseMaterial.shader == null)
        {
            return baseMaterial;
        }

        ShaderUtilities.GetShaderPropertyIDs();
        var mat = new Material(baseMaterial)
        {
            name = "RaftSimplified_PlayerCompass_SDF_Shadow",
            hideFlags = HideFlags.HideAndDontSave,
        };

        // Outline KULLANILMAZ (küçük puntoda harf gövdelerini bulandırır).
        // Bunun yerine SDF shader içinde tek geçişli, 0 ek-üçgen maliyetli ince Underlay gölge açılır:
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.04f, 0.03f, 0.02f, 0.82f));
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.42f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.52f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.08f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.24f);
        }

        return mat;
    }

    private static void MarkFontAssetDontSave(TMP_FontAsset asset, string assetName)
    {
        asset.name = assetName;
        asset.hideFlags |= HideFlags.HideAndDontSave;
        if (asset.material != null)
        {
            asset.material.hideFlags |= HideFlags.HideAndDontSave;
        }

        if (asset.atlasTextures != null)
        {
            for (int i = 0; i < asset.atlasTextures.Length; i++)
            {
                if (asset.atlasTextures[i] != null)
                {
                    asset.atlasTextures[i].hideFlags |= HideFlags.HideAndDontSave;
                }
            }
        }
    }

    private static void DestroyDynamicTmpFont(TMP_FontAsset asset)
    {
        if (asset.atlasTextures != null)
        {
            for (int i = 0; i < asset.atlasTextures.Length; i++)
            {
                if (asset.atlasTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(asset.atlasTextures[i]);
                }
            }
        }

        if (asset.material != null)
        {
            UnityEngine.Object.Destroy(asset.material);
        }

        UnityEngine.Object.Destroy(asset);
    }
}
