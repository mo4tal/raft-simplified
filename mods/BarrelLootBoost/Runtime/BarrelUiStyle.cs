using System;
using System.Collections.Generic;
using I2.Loc;
using RaftSimplified.BarrelLootBoost.Core;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilya Raft'in sicak ahsap/parsomen dokusuna uyumlu 9-dilimli (nine-slice) yumusak koseli
/// prosedurel cerceveler, antialiasing'li kategori ikonlari ve her cozunurlukte (800p..4K)
/// jilet gibi keskin Turkce Unicode SDF TextMeshPro font varligini tek seferde olusturup onbellege alir.
/// </summary>
internal static class BarrelUiStyle
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";

    private const string PrewarmChars =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz" +
        "ÂâÎîÛû" +
        "0123456789.,:;!?+-*/=()[]{}<>%#|'\"‹›«»•–—…“”’‘";

    private static TMP_FontAsset? _crispTmpFont;
    private static TMP_FontAsset? _ownedDynamicFont;
    private static Material? _underlayShadowMaterial;
    private static Sprite? _cardFrameSprite;
    private static Sprite? _insetBoxSprite;
    private static Sprite? _pillSprite;
    private static Sprite? _buttonSprite;
    private static Sprite? _toastCardSprite;
    private static Sprite? _accentBarSprite;
    private static Sprite? _whiteFillSprite;
    private static Sprite?[]? _toastIcons;
    private static bool _isEnsuringI2Sources;

    public static Sprite GetCardFrameSprite()
    {
        if (_cardFrameSprite == null)
        {
            // Vanilla Raft Ekran Görüntüsü 2 mat güneşte yıpranmış driftwood panel (#735334 -> #63462A) + #3E2A17 koyu kontur
            _cardFrameSprite = CreateRoundedBoxSprite(
                "RaftBarrel_CardFrame",
                size: 32,
                radius: 6f,
                fillTop: new Color32(115, 83, 52, 248),
                fillBottom: new Color32(99, 70, 42, 250),
                borderOuter: new Color32(62, 42, 23, 255),
                borderInnerHighlight: new Color32(180, 147, 103, 72));
        }

        return _cardFrameSprite;
    }

    public static Sprite GetInsetBoxSprite()
    {
        if (_insetBoxSprite == null)
        {
            // Gömülü sıcak ceviz/driftwood iç yuva (#4A331C -> #583E25) + #3E2A17 kontur
            _insetBoxSprite = CreateRoundedBoxSprite(
                "RaftBarrel_InsetBox",
                size: 28,
                radius: 5f,
                fillTop: new Color32(84, 59, 34, 240),
                fillBottom: new Color32(72, 49, 27, 244),
                borderOuter: new Color32(62, 42, 23, 235),
                borderInnerHighlight: new Color32(158, 125, 84, 38));
        }

        return _insetBoxSprite;
    }

    public static Sprite GetPillSprite()
    {
        if (_pillSprite == null)
        {
            // PlayerCompass tasarımından uyarlanan kenarsız yumuşak vinyet şeridi (#18130E, kenarlarda alpha=0)
            _pillSprite = CreateFeatheredVignetteSprite(
                "RaftBarrel_CompassVignette",
                width: 128,
                height: 36,
                maxAlphaByte: 108);
        }

        return _pillSprite;
    }

    public static Sprite GetWhiteFillSprite()
    {
        if (_whiteFillSprite == null)
        {
            // Sprite × Color çarpım hatasını önlemek için nötr beyaz yuvarlak dolgu sprite'ı
            _whiteFillSprite = CreateRoundedBoxSprite(
                "RaftBarrel_WhiteFill",
                size: 24,
                radius: 4f,
                fillTop: new Color32(255, 255, 255, 255),
                fillBottom: new Color32(232, 224, 210, 255),
                borderOuter: new Color32(235, 228, 216, 255),
                borderInnerHighlight: new Color32(255, 255, 255, 64));
        }

        return _whiteFillSprite;
    }

    public static Sprite GetNavButtonSprite()
    {
        if (_buttonSprite == null)
        {
            // Vanilla Raft sıcak kumlu-ahşap düğme (#94754D -> #7D5E38) + #3E2A17 kontur
            _buttonSprite = CreateRoundedBoxSprite(
                "RaftBarrel_NavBtn",
                size: 24,
                radius: 4.5f,
                fillTop: new Color32(148, 117, 77, 252),
                fillBottom: new Color32(125, 94, 56, 252),
                borderOuter: new Color32(62, 42, 23, 255),
                borderInnerHighlight: new Color32(202, 173, 126, 78));
        }

        return _buttonSprite;
    }

    public static Sprite GetToastCardSprite()
    {
        if (_toastCardSprite == null)
        {
            _toastCardSprite = CreateRoundedBoxSprite(
                "RaftBarrel_ToastCard",
                size: 32,
                radius: 6f,
                fillTop: new Color32(115, 83, 52, 244),
                fillBottom: new Color32(95, 67, 40, 248),
                borderOuter: new Color32(62, 42, 23, 252),
                borderInnerHighlight: new Color32(180, 147, 103, 68));
        }

        return _toastCardSprite;
    }

    public static Sprite GetAccentBarSprite()
    {
        if (_accentBarSprite == null)
        {
            _accentBarSprite = CreateRoundedBoxSprite(
                "RaftBarrel_ToastAccent",
                size: 16,
                radius: 2.5f,
                fillTop: new Color32(255, 255, 255, 255),
                fillBottom: new Color32(228, 228, 228, 255),
                borderOuter: new Color32(255, 255, 255, 255),
                borderInnerHighlight: new Color32(0, 0, 0, 0));
        }

        return _accentBarSprite;
    }

    public static Sprite GetToastIconSprite(ToastIconKind kind)
    {
        _toastIcons ??= new Sprite?[6];
        int idx = Math.Clamp((int)kind, 0, _toastIcons.Length - 1);
        Sprite? existing = _toastIcons[idx];
        if (existing != null)
        {
            return existing;
        }

        Sprite created = CreateToastCategoryIconSprite((ToastIconKind)idx);
        _toastIcons[idx] = created;
        return created;
    }

    public static Material? GetUnderlayShadowMaterial()
    {
        if (_underlayShadowMaterial == null)
        {
            TMP_FontAsset? font = GetOrCreateCrispTmpFont();
            if (font != null)
            {
                _underlayShadowMaterial = CreateCrispUnderlayShadowMaterial(font.material);
            }
        }

        return _underlayShadowMaterial;
    }

    public static void ReleaseAll()
    {
        DestroySpriteAndTexture(ref _cardFrameSprite);
        DestroySpriteAndTexture(ref _insetBoxSprite);
        DestroySpriteAndTexture(ref _pillSprite);
        DestroySpriteAndTexture(ref _buttonSprite);
        DestroySpriteAndTexture(ref _toastCardSprite);
        DestroySpriteAndTexture(ref _accentBarSprite);
        DestroySpriteAndTexture(ref _whiteFillSprite);

        if (_toastIcons != null)
        {
            for (int i = 0; i < _toastIcons.Length; i++)
            {
                DestroySpriteAndTexture(ref _toastIcons[i]);
            }

            _toastIcons = null;
        }

        if (_underlayShadowMaterial != null)
        {
            UnityEngine.Object.Destroy(_underlayShadowMaterial);
            _underlayShadowMaterial = null;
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

        _crispTmpFont = null;
    }

    private static void DestroySpriteAndTexture(ref Sprite? sprite)
    {
        if (sprite == null)
        {
            return;
        }

        Texture2D? tex = sprite.texture;
        UnityEngine.Object.Destroy(sprite);
        if (tex != null)
        {
            UnityEngine.Object.Destroy(tex);
        }

        sprite = null;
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
            if (sharedFallback.atlasPopulationMode == AtlasPopulationMode.Dynamic)
            {
                try
                {
                    sharedFallback.TryAddCharacters(PrewarmChars, out _);
                }
                catch
                {
                    // Paylasilan SDF atlas on isitma atlandi
                }
            }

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
                    _ownedDynamicFont = created;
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

    private static Sprite CreateFeatheredVignetteSprite(string name, int width, int height, byte maxAlphaByte)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = name + "_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.hideFlags |= HideFlags.HideAndDontSave;

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float ny = ((y + 0.5f) / height * 2f) - 1f;
            float ay = 1f - SmoothStep(0.18f, 1.0f, Mathf.Abs(ny));
            bool isHorizonAccent = y == 4;

            for (int x = 0; x < width; x++)
            {
                float nx = ((x + 0.5f) / width * 2f) - 1f;
                float ax = 1f - SmoothStep(0.35f, 1.0f, Mathf.Abs(nx));
                float alpha = ax * ay;

                if (isHorizonAccent)
                {
                    float lineA = Mathf.Clamp01((alpha * 0.85f) + (ax * 0.12f));
                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(26f, 84f, ax * 0.35f));
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(21f, 68f, ax * 0.35f));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(15f, 46f, ax * 0.35f));
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(lineA * maxAlphaByte), 0, 255);
                    pixels[(y * width) + x] = new Color32(r, g, b, a);
                }
                else
                {
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * maxAlphaByte), 0, 255);
                    pixels[(y * width) + x] = new Color32(24, 19, 14, a);
                }
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f);
        sprite.name = name;
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - (2f * t));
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
            name = "RaftSimplified_BarrelToast_SDF_Shadow",
            hideFlags = HideFlags.HideAndDontSave,
        };

        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.03f, 0.02f, 0.01f, 0.85f));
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
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.06f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.22f);
        }

        return mat;
    }

    private static Sprite CreateToastCategoryIconSprite(ToastIconKind kind)
    {
        const int Size = 64;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false)
        {
            name = $"RaftToastIcon_{kind}_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.hideFlags |= HideFlags.HideAndDontSave;

        var pixels = new Color32[Size * Size];
        Color primary = kind switch
        {
            ToastIconKind.ConvoyScroll => new Color(0.94f, 0.85f, 0.65f, 1f),
            ToastIconKind.LegendaryStar => new Color(0.92f, 0.72f, 0.32f, 1f),
            ToastIconKind.ArmorShield => new Color(0.76f, 0.32f, 0.24f, 1f),
            ToastIconKind.StageCompass => new Color(0.45f, 0.70f, 0.78f, 1f),
            ToastIconKind.SeaChartMap => new Color(0.84f, 0.72f, 0.48f, 1f),
            _ => new Color(0.54f, 0.68f, 0.39f, 1f),
        };
        Color detail = kind switch
        {
            ToastIconKind.ConvoyScroll => new Color(0.72f, 0.25f, 0.19f, 1f),
            ToastIconKind.LegendaryStar => new Color(0.98f, 0.92f, 0.72f, 1f),
            ToastIconKind.ArmorShield => new Color(0.95f, 0.89f, 0.76f, 1f),
            ToastIconKind.StageCompass => new Color(0.92f, 0.76f, 0.40f, 1f),
            ToastIconKind.SeaChartMap => new Color(0.28f, 0.52f, 0.58f, 1f),
            _ => new Color(0.94f, 0.82f, 0.48f, 1f),
        };
        Color outline = new Color(0.08f, 0.05f, 0.03f, 0.94f);

        float c = Size * 0.5f;
        for (int y = 0; y < Size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < Size; x++)
            {
                float px = (x + 0.5f) - c;
                Color outCol = Color.clear;

                switch (kind)
                {
                    case ToastIconKind.ConvoyScroll:
                    {
                        float box = SdRoundedBox(px, py, 16f, 19f, 4f);
                        float topRoll = SdRoundedBox(px, py - 18f, 20f, 4.5f, 4.2f);
                        float botRoll = SdRoundedBox(px, py + 18f, 20f, 4.5f, 4.2f);
                        float d = Mathf.Min(box, Mathf.Min(topRoll, botRoll));
                        outCol = ShadeIconShape(d, primary, outline);
                        float seal = Mathf.Sqrt((px - 7f) * (px - 7f) + (py + 7f) * (py + 7f)) - 5.2f;
                        if (seal < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, detail, Mathf.Clamp01(0.6f - seal));
                        }

                        if (Mathf.Abs(px) < 10f && (Mathf.Abs(py - 7f) < 1.2f || Mathf.Abs(py - 1f) < 1.2f || Mathf.Abs(py + 5f) < 1.2f))
                        {
                            outCol = Color.Lerp(outCol, outline, 0.55f);
                        }

                        break;
                    }

                    case ToastIconKind.LegendaryStar:
                    {
                        float dOuter = SdStarDiamond(px, py, 22f);
                        outCol = ShadeIconShape(dOuter, primary, outline);
                        float dInner = SdStarDiamond(px, py, 10f);
                        if (dInner < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, detail, Mathf.Clamp01(0.6f - dInner));
                        }

                        break;
                    }

                    case ToastIconKind.ArmorShield:
                    {
                        float shieldHalfW = Mathf.Lerp(19f, 2f, Mathf.Clamp01((-py + 12f) / 34f));
                        if (py > 4f)
                        {
                            shieldHalfW = 19f;
                        }

                        float d = SdRoundedBox(px, py + 1f, shieldHalfW, 20f, 5f);
                        outCol = ShadeIconShape(d, primary, outline);
                        float cross = Mathf.Min(
                            SdRoundedBox(px, py + 1f, 3.2f, 12f, 1f),
                            SdRoundedBox(px, py - 1f, 10f, 3.2f, 1f));
                        if (cross < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, detail, Mathf.Clamp01(0.6f - cross));
                        }

                        break;
                    }

                    case ToastIconKind.StageCompass:
                    case ToastIconKind.MasteryBadge:
                    {
                        float r = Mathf.Sqrt(px * px + py * py);
                        float d = r - 21f;
                        outCol = ShadeIconShape(d, primary, outline);
                        float needle = SdStarDiamond(px, py, 14f);
                        if (needle < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, detail, Mathf.Clamp01(0.6f - needle));
                        }

                        break;
                    }

                    default: // SeaChartMap
                    {
                        float d = SdRoundedBox(px, py, 21f, 16f, 3.5f);
                        outCol = ShadeIconShape(d, primary, outline);
                        float ocean = SdRoundedBox(px, py, 16f, 11.5f, 2f);
                        if (ocean < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, detail, Mathf.Clamp01(0.6f - ocean) * 0.72f);
                        }

                        float pin = Mathf.Sqrt((px - 5f) * (px - 5f) + (py - 2f) * (py - 2f)) - 3.8f;
                        if (pin < 0.8f)
                        {
                            outCol = Color.Lerp(outCol, new Color(0.95f, 0.34f, 0.24f, 1f), Mathf.Clamp01(0.6f - pin));
                        }

                        break;
                    }
                }

                pixels[y * Size + x] = outCol;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = $"RaftToastIcon_{kind}";
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Color ShadeIconShape(float sdf, Color fill, Color outline)
    {
        float cov = Mathf.Clamp01(0.6f - sdf);
        if (cov <= 0.001f)
        {
            return Color.clear;
        }

        float stroke = Mathf.Clamp01(1.4f + sdf);
        Color col = Color.Lerp(fill, outline, stroke * 0.85f);
        col.a *= cov;
        return col;
    }

    private static float SdRoundedBox(float px, float py, float halfW, float halfH, float radius)
    {
        float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
        float qx = Mathf.Abs(px) - (halfW - r);
        float qy = Mathf.Abs(py) - (halfH - r);
        float ox = Mathf.Max(qx, 0f);
        float oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static float SdStarDiamond(float px, float py, float radius)
    {
        float ax = Mathf.Abs(px);
        float ay = Mathf.Abs(py);
        float d1 = (ax * 0.35f + ay) - radius;
        float d2 = (ax + ay * 0.35f) - radius;
        return Mathf.Min(d1, d2);
    }
}
