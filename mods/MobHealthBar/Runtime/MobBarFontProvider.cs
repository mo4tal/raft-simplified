using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Windows ve Linux/Proton üzerinde Türkçe karakterleri (<c>ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü</c>)
/// ve küçük puntolu metinleri bulanıklık olmadan jilet keskinliğinde çizen dinamik SDF
/// <see cref="TMP_FontAsset"/> sağlayıcısı.
/// Raft'ın tamamı büyük harfli, küçük boyutta dağılan başlık fontunu ASLA kullanmaz.
/// </summary>
internal static class MobBarFontProvider
{
    private const string PrewarmGlyphSet =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /%+-().,:'\"!?" +
        "çğıİöşüÇĞÖŞÜ";

    private static readonly string[] PreferredSansFonts =
    {
        "Segoe UI",
        "Segoe UI Semibold",
        "Noto Sans",
        "Liberation Sans",
        "DejaVu Sans",
        "Arial",
        "Calibri",
        "Ubuntu",
        "Cantarell",
        "Tahoma",
        "FreeSans",
    };

    private static TMP_FontAsset? _primaryFontAsset;
    private static Font? _underlyingFont;

    public static TMP_FontAsset? GetOrCreateCrispFont()
    {
        if (_primaryFontAsset != null)
        {
            return _primaryFontAsset;
        }

        _underlyingFont = ResolveCleanSystemOrBuiltinFont();
        if (_underlyingFont == null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        try
        {
            _primaryFontAsset = TMP_FontAsset.CreateFontAsset(
                _underlyingFont,
                samplingPointSize: 44,
                atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);
        }
        catch (Exception)
        {
            _primaryFontAsset = TMP_FontAsset.CreateFontAsset(_underlyingFont);
        }

        if (_primaryFontAsset == null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        _primaryFontAsset.name = "MobHealthBar_CrispTurkishSDF";
        _primaryFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        ProtectTmpFontAsset(_primaryFontAsset);

        // İlk çatışma karesinde glif rasterizasyon takılması olmaması için Türkçe karakter setini önceden ısıt
        _primaryFontAsset.TryAddCharacters(PrewarmGlyphSet, out _);

        return _primaryFontAsset;
    }

    private static Font? ResolveCleanSystemOrBuiltinFont()
    {
        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            if (installed != null && installed.Length > 0)
            {
                var matchedCandidates = new List<string>(6);
                for (int p = 0; p < PreferredSansFonts.Length; p++)
                {
                    string wanted = PreferredSansFonts[p];
                    for (int i = 0; i < installed.Length; i++)
                    {
                        if (string.Equals(installed[i], wanted, StringComparison.OrdinalIgnoreCase))
                        {
                            matchedCandidates.Add(installed[i]);
                            break;
                        }
                    }
                }

                if (matchedCandidates.Count > 0)
                {
                    Font osFont = Font.CreateDynamicFontFromOSFont(matchedCandidates.ToArray(), 24);
                    if (osFont != null)
                    {
                        osFont.name = "MobHealthBar_DynamicOSFont";
                        osFont.hideFlags |= HideFlags.HideAndDontSave;
                        return osFont;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Sistem font taramasi atlandi, yerlesik Arial.ttf kullanilacak: {ex.Message}");
        }

        Font? builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (builtin != null)
        {
            return builtin;
        }

        try
        {
            Font fallbackOs = Font.CreateDynamicFontFromOSFont(PreferredSansFonts, 24);
            if (fallbackOs != null)
            {
                fallbackOs.hideFlags |= HideFlags.HideAndDontSave;
                return fallbackOs;
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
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
