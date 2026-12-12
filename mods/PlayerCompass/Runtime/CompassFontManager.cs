using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.PlayerCompass.Runtime;

/// <summary>
/// Windows ve Linux/Proton ortamlarında Türkçe karakterleri (ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü)
/// eksiksiz ve jilet netliğinde (SDFAA + tek geçişli ince Underlay gölge) çizen TMP font yöneticisi.
/// Raft'ın küçük puntoda bulanıklaşan ALL-CAPS ekran fontunu ASLA kullanmaz.
/// </summary>
internal static class CompassFontManager
{
    private static readonly string[] PreferredRegularFilePrefixes =
    {
        "segoeui",
        "arial",
        "liberationsans-regular",
        "liberationsans",
        "dejavusans",
        "notosans-regular",
        "notosans",
        "calibri",
        "ubuntu-r",
        "roboto-regular",
        "tahoma",
    };

    private static readonly string[] ExcludedFontTokens =
    {
        "bold",
        "italic",
        "oblique",
        "mono",
        "condensed",
        "narrow",
        "symbol",
        "emoji",
        "dingbat",
        "math",
        "light",
        "thin",
        "black",
    };

    private static TMP_FontAsset? _primaryFontAsset;
    private static TMP_FontAsset? _fallbackFontAsset;
    private static Material? _shadowedMaterial;
    private static Font? _loadedNativeFont;

    public static TMP_FontAsset? GetOrCreateCrispFont(out Material? sharedShadowMaterial)
    {
        if (_primaryFontAsset != null)
        {
            sharedShadowMaterial = _shadowedMaterial != null ? _shadowedMaterial : _primaryFontAsset.material;
            return _primaryFontAsset;
        }

        // 1) SDF gölgelendirici referansını hazırla (gerekirse oyundaki mevcut bir TMP_FontAsset'ten kurtar)
        TMP_FontAsset? existingGameTmp = FindExistingCleanGameTmpFont();

        // 2) İşletim sisteminden (Windows/Linux/Proton) okunaklı Unicode sans-serif TTF yükle; yoksa builtin Arial.ttf
        Font? sourceFont = TryLoadCleanOsSansSerifFont() ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (sourceFont != null)
        {
            sourceFont.hideFlags |= HideFlags.HideAndDontSave;
            _loadedNativeFont = sourceFont;

            try
            {
                TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    samplingPointSize: 64,
                    atlasPadding: 6,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 1024,
                    atlasHeight: 1024,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (created != null && created.material != null)
                {
                    MarkFontAssetDontSave(created, "RaftSimplified_PlayerCompass_SDF");

                    // Eğer özel bir ortamda Shader.Find null döndüyse oyunun kendi SDF shader'ını bağla
                    if (created.material.shader == null && existingGameTmp != null && existingGameTmp.material != null)
                    {
                        created.material.shader = existingGameTmp.material.shader;
                    }

                    // Builtin Arial.ttf ikinci kademe yedek olarak ekle (özel Steam sembolleri vb. için)
                    Font? builtinArial = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (builtinArial != null && !ReferenceEquals(builtinArial, sourceFont))
                    {
                        TMP_FontAsset? builtinFallback = TMP_FontAsset.CreateFontAsset(
                            builtinArial,
                            samplingPointSize: 56,
                            atlasPadding: 5,
                            renderMode: GlyphRenderMode.SDFAA,
                            atlasWidth: 1024,
                            atlasHeight: 1024,
                            atlasPopulationMode: AtlasPopulationMode.Dynamic,
                            enableMultiAtlasSupport: true);

                        if (builtinFallback != null)
                        {
                            MarkFontAssetDontSave(builtinFallback, "RaftSimplified_PlayerCompass_FallbackSDF");
                            created.fallbackFontAssetTable ??= new List<TMP_FontAsset>(2);
                            created.fallbackFontAssetTable.Add(builtinFallback);
                            _fallbackFontAsset = builtinFallback;
                        }
                    }

                    // Temel Türkçe karakterleri ve rakamları başlangıçta atlasa ısıt (oyun içi ilk karede takılma sıfırlanır)
                    created.TryAddCharacters("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzçğıİöşüÇĞÖŞÜ.,+-/() ");

                    _primaryFontAsset = created;
                    _shadowedMaterial = CreateCrispUnderlayShadowMaterial(created.material);
                    sharedShadowMaterial = _shadowedMaterial ?? created.material;
                    return _primaryFontAsset;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogDebug($"Dinamik SDF TMP_FontAsset oluşturulamadı, yedek yol deneniyor: {ex.Message}");
            }
        }

        // 3) Son emniyet kemeri: oyunun yerleşik TMP_FontAsset'i
        if (existingGameTmp != null)
        {
            _primaryFontAsset = existingGameTmp;
            _shadowedMaterial = existingGameTmp.material;
            sharedShadowMaterial = _shadowedMaterial;
            return _primaryFontAsset;
        }

        sharedShadowMaterial = null;
        return null;
    }

    public static void ReleaseOnApplicationQuit()
    {
        if (_shadowedMaterial != null)
        {
            UnityEngine.Object.Destroy(_shadowedMaterial);
            _shadowedMaterial = null;
        }

        // Yalnızca bizim oluşturduğumuz dinamik font varlıklarını temizle; oyunun kendi asset'ine dokunma
        if (_fallbackFontAsset != null)
        {
            DestroyDynamicTmpFont(_fallbackFontAsset);
            _fallbackFontAsset = null;
        }

        if (_primaryFontAsset != null &&
            _primaryFontAsset.name.StartsWith("RaftSimplified_", StringComparison.Ordinal))
        {
            DestroyDynamicTmpFont(_primaryFontAsset);
            _primaryFontAsset = null;
        }

        if (_loadedNativeFont != null &&
            !string.Equals(_loadedNativeFont.name, "Arial", StringComparison.OrdinalIgnoreCase))
        {
            UnityEngine.Object.Destroy(_loadedNativeFont);
        }

        _loadedNativeFont = null;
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

    private static Font? TryLoadCleanOsSansSerifFont()
    {
        try
        {
            string[]? paths = Font.GetPathsToOSFonts();
            if (paths == null || paths.Length == 0)
            {
                return null;
            }

            string? bestPath = null;
            int bestRank = int.MaxValue;

            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                string ext = Path.GetExtension(path);
                if (!string.Equals(ext, ".ttf", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ext, ".otf", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string stem = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (ContainsExcludedToken(stem))
                {
                    continue;
                }

                for (int p = 0; p < PreferredRegularFilePrefixes.Length && p < bestRank; p++)
                {
                    string pref = PreferredRegularFilePrefixes[p];
                    if (string.Equals(stem, pref, StringComparison.Ordinal) ||
                        stem.StartsWith(pref, StringComparison.Ordinal))
                    {
                        bestRank = p;
                        bestPath = path;
                        break;
                    }
                }

                if (bestRank == 0)
                {
                    break;
                }
            }

            if (!string.IsNullOrEmpty(bestPath) && File.Exists(bestPath))
            {
                return new Font(bestPath);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"İşletim sistemi TTF font taraması atlandı: {ex.Message}");
        }

        return null;
    }

    private static bool ContainsExcludedToken(string lowerStem)
    {
        for (int i = 0; i < ExcludedFontTokens.Length; i++)
        {
            if (lowerStem.IndexOf(ExcludedFontTokens[i], StringComparison.Ordinal) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static TMP_FontAsset? FindExistingCleanGameTmpFont()
    {
        try
        {
            CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
            if (ch != null && ch.notebookHotkeyText != null && ch.notebookHotkeyText.font != null)
            {
                return ch.notebookHotkeyText.font;
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (all != null && all.Length > 0)
            {
                return all[0];
            }
        }
        catch
        {
            // Başlangıç sahnesinde TMP_Settings henüz yüklenmemişse sessizce geç
        }

        return null;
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
