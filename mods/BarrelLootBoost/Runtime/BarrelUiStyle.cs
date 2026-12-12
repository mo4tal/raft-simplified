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
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";

    private const string PrewarmChars =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz" +
        "0123456789.,:;!?+-*/=()[]{}<>%#|'\"‹›«»•–—…“”";

    private static TMP_FontAsset? _crispTmpFont;
    private static Sprite? _cardFrameSprite;
    private static Sprite? _insetBoxSprite;
    private static Sprite? _pillSprite;
    private static Sprite? _buttonSprite;
    private static bool _isEnsuringI2Sources;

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

        // Oncelik 1: TurkishLocalization zaten paylasimli RaftTurkishFallback_DynamicSDF olusturduysa dogrudan kullan
        TMP_FontAsset? sharedFallback = TryFindSharedTurkishTmpFallback();
        if (sharedFallback != null)
        {
            _crispTmpFont = sharedFallback;
            return _crispTmpFont;
        }

        // Oncelik 2: Raft'in gomulu font verisi ("Include Font Data") tasiyan Noto/Roboto TTF fontundan SDF olustur.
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

        // Oncelik 3: Gomulu dinamik TTF bulunamazsa mevcut paketli Raft TMP_FontAsset varligini yeniden kullan
        _crispTmpFont = TryFindBundledRaftTmpFontAsset();
        return _crispTmpFont;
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
                // Kaynaklar hazir degilse Resources uzerinden devam et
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
