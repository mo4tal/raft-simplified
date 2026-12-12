using System;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilya Raft'in sicak ahsap/parsomen dokusuna uyumlu 9-dilimli (nine-slice) yumusak koseli
/// prosedurel cerceveler ve her cozunurlukte (800p..4K) jilet gibi keskin Turkce Unicode
/// SDF TextMeshPro font varligini tek seferde olusturup onbellege alir.
/// </summary>
internal static class BarrelUiStyle
{
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";

    private const string PrewarmChars =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz" +
        "0123456789.,:;!?+-*/=()[]{}<>%#|'\"‹›«»•–—…“”";

    private static readonly string[] PreferredOsFonts =
    {
        "Segoe UI",
        "Calibri",
        "Noto Sans",
        "Liberation Sans",
        "DejaVu Sans",
        "Arial",
        "Tahoma",
        "Ubuntu",
    };

    private static TMP_FontAsset? _crispTmpFont;
    private static Sprite? _cardFrameSprite;
    private static Sprite? _insetBoxSprite;
    private static Sprite? _pillSprite;
    private static Sprite? _buttonSprite;

    public static Sprite GetCardFrameSprite()
    {
        if (_cardFrameSprite == null)
        {
            _cardFrameSprite = CreateRoundedBoxSprite(
                "RaftBarrel_CardFrame",
                size: 32,
                radius: 6f,
                fillTop: new Color32(43, 31, 22, 242),
                fillBottom: new Color32(28, 20, 14, 246),
                borderOuter: new Color32(164, 130, 82, 196),
                borderInnerHighlight: new Color32(220, 186, 132, 42));
        }

        return _cardFrameSprite;
    }

    public static Sprite GetInsetBoxSprite()
    {
        if (_insetBoxSprite == null)
        {
            _insetBoxSprite = CreateRoundedBoxSprite(
                "RaftBarrel_InsetBox",
                size: 28,
                radius: 5f,
                fillTop: new Color32(22, 16, 11, 212),
                fillBottom: new Color32(18, 13, 9, 224),
                borderOuter: new Color32(124, 98, 63, 128),
                borderInnerHighlight: new Color32(0, 0, 0, 0));
        }

        return _insetBoxSprite;
    }

    public static Sprite GetPillSprite()
    {
        if (_pillSprite == null)
        {
            _pillSprite = CreateRoundedBoxSprite(
                "RaftBarrel_HudPill",
                size: 28,
                radius: 7f,
                fillTop: new Color32(34, 25, 18, 198),
                fillBottom: new Color32(23, 17, 12, 212),
                borderOuter: new Color32(158, 126, 79, 140),
                borderInnerHighlight: new Color32(220, 188, 136, 26));
        }

        return _pillSprite;
    }

    public static Sprite GetNavButtonSprite()
    {
        if (_buttonSprite == null)
        {
            _buttonSprite = CreateRoundedBoxSprite(
                "RaftBarrel_NavBtn",
                size: 24,
                radius: 4.5f,
                fillTop: new Color32(72, 54, 36, 245),
                fillBottom: new Color32(50, 37, 25, 245),
                borderOuter: new Color32(186, 150, 96, 195),
                borderInnerHighlight: new Color32(235, 205, 152, 45));
        }

        return _buttonSprite;
    }

    public static TMP_FontAsset? GetOrCreateCrispTmpFont()
    {
        if (_crispTmpFont != null)
        {
            return _crispTmpFont;
        }

        // 1) TurkishLocalization modu zaten dinamik SDF fallback olusturduysa dogrudan paylas
        TMP_FontAsset[] loadedTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < loadedTmp.Length; i++)
        {
            TMP_FontAsset candidate = loadedTmp[i];
            if (candidate != null &&
                string.Equals(candidate.name, "RaftTurkishFallback_DynamicSDF", StringComparison.Ordinal))
            {
                _crispTmpFont = candidate;
                return _crispTmpFont;
            }
        }

        // 2) Raft'in kendi gomulu dinamik Unicode TTF fontunu veya OS / Builtin Arial.ttf fontunu bul
        Font? sourceFont = TryFindBundledRaftDynamicFont()
                           ?? TryCreateOsDynamicFont()
                           ?? TryGetBuiltinArial();

        if (sourceFont != null)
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
                    created = TMP_FontAsset.CreateFontAsset(sourceFont);
                }

                if (created != null)
                {
                    created.name = "RaftBarrelUI_CrispDynamicSDF";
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

                    created.TryAddCharacters(PrewarmChars, out _);
                    _crispTmpFont = created;
                    return _crispTmpFont;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogDebug($"BarrelUI SDF font olusturma uyarisi: {ex.Message}");
            }
        }

        // 3) Son emniyet yedegi: TMP varsayilan font varligi
        _crispTmpFont = TMP_Settings.defaultFontAsset;
        return _crispTmpFont;
    }

    private static Font? TryFindBundledRaftDynamicFont()
    {
        try
        {
            for (int i = 0; i < LocalizationManager.Sources.Count; i++)
            {
                LanguageSourceData? src = LocalizationManager.Sources[i];
                if (src != null && src.FindAsset("NotoSemiCondensedRussianRegular") is Font noto && SupportsTurkish(noto))
                {
                    return noto;
                }
            }

            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < fonts.Length; i++)
            {
                Font f = fonts[i];
                if (f != null &&
                    f.dynamic &&
                    (string.Equals(f.name, "NotoSemiCondensedRussianRegular", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(f.name, "Roboto-Regular", StringComparison.OrdinalIgnoreCase)) &&
                    SupportsTurkish(f))
                {
                    return f;
                }
            }
        }
        catch
        {
            // OS font yedegine gec
        }

        return null;
    }

    private static Font? TryCreateOsDynamicFont()
    {
        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            if (installed != null && installed.Length > 0)
            {
                var matched = new List<string>(4);
                for (int p = 0; p < PreferredOsFonts.Length; p++)
                {
                    for (int i = 0; i < installed.Length; i++)
                    {
                        if (string.Equals(installed[i], PreferredOsFonts[p], StringComparison.OrdinalIgnoreCase) &&
                            !matched.Contains(installed[i]))
                        {
                            matched.Add(installed[i]);
                            break;
                        }
                    }
                }

                if (matched.Count > 0)
                {
                    Font? f = Font.CreateDynamicFontFromOSFont(matched.ToArray(), 16);
                    if (f != null)
                    {
                        f.hideFlags |= HideFlags.HideAndDontSave;
                        if (SupportsTurkish(f))
                        {
                            return f;
                        }
                    }
                }
            }

            Font? direct = Font.CreateDynamicFontFromOSFont(PreferredOsFonts, 16);
            if (direct != null)
            {
                direct.hideFlags |= HideFlags.HideAndDontSave;
                if (SupportsTurkish(direct))
                {
                    return direct;
                }
            }
        }
        catch
        {
            // Builtin Arial yedegine gec
        }

        return null;
    }

    private static Font? TryGetBuiltinArial()
    {
        try
        {
            Font? arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null)
            {
                arial.RequestCharactersInTexture(RequiredTurkishGlyphs, 16, FontStyle.Normal);
            }

            return arial;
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

    private static Sprite CreateRoundedBoxSprite(
        string name,
        int size,
        float radius,
        Color32 fillTop,
        Color32 fillBottom,
        Color32 borderOuter,
        Color32 borderInnerHighlight)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = name + "_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.hideFlags |= HideFlags.HideAndDontSave;

        var pixels = new Color32[size * size];
        float half = size * 0.5f;
        float halfMinusRadius = half - radius - 0.5f;

        for (int y = 0; y < size; y++)
        {
            float v = size > 1 ? (float)y / (size - 1) : 0f;
            Color fill = Color.Lerp(fillBottom, fillTop, v);

            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs((x + 0.5f) - half) - halfMinusRadius;
                float py = Mathf.Abs((y + 0.5f) - half) - halfMinusRadius;
                float ox = Mathf.Max(px, 0f);
                float oy = Mathf.Max(py, 0f);
                float sdf = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                if (sdf > 0.6f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float outerCoverage = Mathf.Clamp01(0.5f - sdf);
                float borderMix = Mathf.Clamp01(1.35f + sdf);
                Color col = Color.Lerp(fill, borderOuter, borderMix);

                // Ust ic kenarda cok hafif sicak ahsap yansimasi
                if (y == size - 2 && sdf < -0.8f && borderInnerHighlight.a > 0)
                {
                    Color hi = borderInnerHighlight;
                    col = Color.Lerp(col, new Color(hi.r, hi.g, hi.b, col.a), hi.a);
                }

                col.a *= outerCoverage;
                pixels[y * size + x] = col;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        int slice = Mathf.Max(6, Mathf.CeilToInt(radius + 2f));
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(slice, slice, slice, slice));
        sprite.name = name;
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }
}
