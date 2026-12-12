using System;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>RaftTurkishFallback_DynamicSDF</c> paylaşımıyla Windows ve Linux/Proton'da jilet netliğinde
/// SDF metin ve tek geçişli Underlay gölge materyali sağlar.
/// </summary>
internal static class SeaChartFontProvider
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string PrewarmChars =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz" +
        "âîûÂÎÛ0123456789.,:;!?+-*/=()[]{}<>%#|'\"°±•→✓–—…";

    private static TMP_FontAsset? _fontAsset;
    private static TMP_FontAsset? _ownedDynamicFont;
    private static Material? _underlayMaterial;
    private static bool _isEnsuringI2;

    public static Material? UnderlayMaterial => _underlayMaterial;
    public static bool SupportsWarningGlyph { get; private set; }

    public static TMP_FontAsset? GetOrCreateFont()
    {
        if (_fontAsset != null)
        {
            if (_underlayMaterial == null)
            {
                _underlayMaterial = CreateUnderlay(_fontAsset.material);
            }

            return _fontAsset;
        }

        TMP_FontAsset? shared = FindTmpAssetByName(SharedTurkishSdfAssetName);
        if (shared != null)
        {
            shared.TryAddCharacters(PrewarmChars, out _);
            _fontAsset = shared;
            _underlayMaterial = CreateUnderlay(shared.material);
            ProbeWarningGlyph(_fontAsset);
            return _fontAsset;
        }

        Font? bundled = FindBundledFont();
        if (bundled != null)
        {
            try
            {
                TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                    bundled,
                    44,
                    5,
                    GlyphRenderMode.SDFAA,
                    1024,
                    1024,
                    AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (created != null)
                {
                    created.name = "SeaChart_CrispTurkishSDF";
                    created.hideFlags |= HideFlags.HideAndDontSave;
                    if (created.material != null) created.material.hideFlags |= HideFlags.HideAndDontSave;
                    if (created.atlasTextures != null)
                    {
                        for (int i = 0; i < created.atlasTextures.Length; i++)
                        {
                            if (created.atlasTextures[i] != null) created.atlasTextures[i].hideFlags |= HideFlags.HideAndDontSave;
                        }
                    }

                    created.TryAddCharacters(PrewarmChars, out _);
                    _ownedDynamicFont = created;
                    _fontAsset = created;
                    _underlayMaterial = CreateUnderlay(created.material);
                    ProbeWarningGlyph(_fontAsset);
                    return _fontAsset;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogDebug($"SeaChart SDF font olusturma uyarisi: {ex.Message}");
            }
        }

        _fontAsset = FindTmpAssetByName("NotoSans-ExtraCondensedSemiBold SDF")
                     ?? FindTmpAssetByName("calibrib SDF 2")
                     ?? TMP_Settings.defaultFontAsset;
        if (_fontAsset != null)
        {
            _underlayMaterial = CreateUnderlay(_fontAsset.material);
            ProbeWarningGlyph(_fontAsset);
        }

        return _fontAsset;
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

    public static void Release()
    {
        if (_underlayMaterial != null)
        {
            UnityEngine.Object.Destroy(_underlayMaterial);
            _underlayMaterial = null;
        }

        if (_ownedDynamicFont != null)
        {
            if (_ownedDynamicFont.atlasTextures != null)
            {
                for (int i = 0; i < _ownedDynamicFont.atlasTextures.Length; i++)
                {
                    if (_ownedDynamicFont.atlasTextures[i] != null)
                    {
                        UnityEngine.Object.Destroy(_ownedDynamicFont.atlasTextures[i]);
                    }
                }
            }

            if (_ownedDynamicFont.material != null)
            {
                UnityEngine.Object.Destroy(_ownedDynamicFont.material);
            }

            UnityEngine.Object.Destroy(_ownedDynamicFont);
            _ownedDynamicFont = null;
        }

        _fontAsset = null;
        SupportsWarningGlyph = false;
    }

    private static TMP_FontAsset? FindTmpAssetByName(string name)
    {
        try
        {
            List<TMP_FontAsset>? fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks != null)
            {
                for (int i = 0; i < fallbacks.Count; i++)
                {
                    if (fallbacks[i] != null && string.Equals(fallbacks[i].name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        return fallbacks[i];
                    }
                }
            }

            TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && string.Equals(loaded[i].name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return loaded[i];
                }
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static Font? FindBundledFont()
    {
        try
        {
            if (!_isEnsuringI2 && (LocalizationManager.Sources == null || LocalizationManager.Sources.Count == 0))
            {
                _isEnsuringI2 = true;
                try { LocalizationManager.InitializeIfNeeded(); }
                catch { }
                finally { _isEnsuringI2 = false; }
            }

            string[] names = { "NotoSemiCondensedRussianRegular", "NotoSemiCondensedRussianBold", "Roboto-Regular" };
            Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
            for (int n = 0; n < names.Length; n++)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    Font f = loaded[i];
                    if (f != null && f.dynamic && string.Equals(f.name, names[n], StringComparison.OrdinalIgnoreCase))
                    {
                        return f;
                    }
                }
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static Material? CreateUnderlay(Material? baseMat)
    {
        if (baseMat == null || baseMat.shader == null)
        {
            return baseMat;
        }

        ShaderUtilities.GetShaderPropertyIDs();
        var mat = new Material(baseMat)
        {
            name = "RaftSimplified_SeaChart_Underlay",
            hideFlags = HideFlags.HideAndDontSave,
        };

        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.03f, 0.02f, 0.01f, 0.84f));
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.42f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.50f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.22f);
        }

        return mat;
    }
}
