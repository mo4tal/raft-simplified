using RaftSimplified.CrewStatusHud.Core;
using UnityEngine;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Vanilla Raft ahşap oyuk çerçeve (<c>#3E2816</c> / <c>#593B21</c> / <c>#2B1B0E</c>),
/// parşömen kulakçıklar (<c>#B59B67</c> / <c>#3F2613</c>) ve <c>%15</c> kritik çentik çizgisi için
/// başlangıçta bir kez üretilen 9-slice ve SDF prosedürel doku/sprite önbelleği.
/// </summary>
internal static class CrewProceduralSprites
{
    private enum ParchmentIconKind
    {
        Heart,
        WaterDroplet,
        Drumstick,
    }

    // Ekran Görüntüsü 1 vanilya HUD bar ahşap/ceviz paleti (#3E2A17 / #6E4E2E / #4A331C)
    private static readonly Color WoodContourColor = new(0.243f, 0.165f, 0.090f, 0.98f);   // #3E2A17
    private static readonly Color WoodBevelColor = new(0.431f, 0.306f, 0.180f, 0.96f);     // #6E4E2E
    private static readonly Color WoodWellColor = new(0.290f, 0.200f, 0.110f, 0.92f);      // #4A331C

    private static readonly Color RescueContourColor = new(0.32f, 0.08f, 0.05f, 0.98f);
    private static readonly Color RescueBevelColor = new(0.85f, 0.36f, 0.19f, 0.96f);

    private static readonly Color ParchmentFillTop = new(0.76f, 0.655f, 0.445f, 1.0f);
    private static readonly Color ParchmentFillBottom = new(0.655f, 0.550f, 0.355f, 1.0f); // ~#B59B67
    private static readonly Color ParchmentInkColor = new(0.247f, 0.149f, 0.075f, 1.0f);     // #3F2613

    private static bool _initialized;

    public static Sprite? DropShadowSprite { get; private set; }
    public static Sprite? WoodFrameSprite { get; private set; }
    public static Sprite? RescueFrameSprite { get; private set; }
    public static Sprite? RecessedWellSprite { get; private set; }
    public static Sprite? ShadedFillSprite { get; private set; }
    public static Sprite? FlatSoftFillSprite { get; private set; }
    public static Sprite? BadgePillSprite { get; private set; }
    public static Sprite? CriticalTickSprite { get; private set; }
    public static Sprite? PrecisionTickSprite { get; private set; }
    public static Sprite? HeartTabSprite { get; private set; }
    public static Sprite? DropletTabSprite { get; private set; }
    public static Sprite? DrumstickTabSprite { get; private set; }

    public static void EnsureCreated()
    {
        if (_initialized && WoodFrameSprite != null && HeartTabSprite != null)
        {
            return;
        }

        DropShadowSprite = CreateSoftShadowSprite(64, 32, cornerRadius: 8f);
        WoodFrameSprite = CreateWoodFrameSprite(64, 24, cornerRadius: 4.5f, WoodContourColor, WoodBevelColor);
        RescueFrameSprite = CreateWoodFrameSprite(64, 24, cornerRadius: 4.5f, RescueContourColor, RescueBevelColor);
        RecessedWellSprite = CreateRecessedWellSprite(48, 16, cornerRadius: 2.5f);
        ShadedFillSprite = CreateOrganicFillSprite(48, 16, cornerRadius: 2.0f, withHighlightGradient: true);
        FlatSoftFillSprite = CreateOrganicFillSprite(48, 16, cornerRadius: 2.0f, withHighlightGradient: false);
        BadgePillSprite = CreateBadgePillSprite(40, 20, cornerRadius: 5.5f);
        CriticalTickSprite = CreateCriticalTickSprite(4, 16);
        PrecisionTickSprite = CreatePrecisionTickSprite(2, 12);

        HeartTabSprite = CreateParchmentBadgeSprite(36, 36, ParchmentIconKind.Heart, "Crew_HeartTab");
        DropletTabSprite = CreateParchmentBadgeSprite(32, 32, ParchmentIconKind.WaterDroplet, "Crew_DropletTab");
        DrumstickTabSprite = CreateParchmentBadgeSprite(32, 32, ParchmentIconKind.Drumstick, "Crew_DrumstickTab");

        _initialized = true;
    }

    public static void ReleaseAll()
    {
        DestroySpriteAndTexture(DropShadowSprite);
        DestroySpriteAndTexture(WoodFrameSprite);
        DestroySpriteAndTexture(RescueFrameSprite);
        DestroySpriteAndTexture(RecessedWellSprite);
        DestroySpriteAndTexture(ShadedFillSprite);
        DestroySpriteAndTexture(FlatSoftFillSprite);
        DestroySpriteAndTexture(BadgePillSprite);
        DestroySpriteAndTexture(CriticalTickSprite);
        DestroySpriteAndTexture(PrecisionTickSprite);
        DestroySpriteAndTexture(HeartTabSprite);
        DestroySpriteAndTexture(DropletTabSprite);
        DestroySpriteAndTexture(DrumstickTabSprite);

        DropShadowSprite = null;
        WoodFrameSprite = null;
        RescueFrameSprite = null;
        RecessedWellSprite = null;
        ShadedFillSprite = null;
        FlatSoftFillSprite = null;
        BadgePillSprite = null;
        CriticalTickSprite = null;
        PrecisionTickSprite = null;
        HeartTabSprite = null;
        DropletTabSprite = null;
        DrumstickTabSprite = null;
        _initialized = false;
    }

    private static void DestroySpriteAndTexture(Sprite? sprite)
    {
        if (sprite == null)
        {
            return;
        }

        Texture2D? tex = sprite.texture;
        Object.Destroy(sprite);
        if (tex != null)
        {
            Object.Destroy(tex);
        }
    }

    private static Sprite CreateSoftShadowSprite(int width, int height, float cornerRadius)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_Shadow");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 5f;
        float boxHalfH = halfH - 5f;

        for (int y = 0; y < height; y++)
        {
            float py = (y + 0.5f) - halfH;
            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float sdf = SignedDistanceRoundedBox(px, py, boxHalfW, boxHalfH, cornerRadius);
                float alpha = Mathf.Clamp01(1f - Mathf.InverseLerp(-2f, 4.8f, sdf));
                alpha = alpha * alpha * CrewWidgetMetrics.DropShadowMaxAlpha;
                pixels[y * width + x] = new Color(0.03f, 0.02f, 0.01f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, new Vector4(14f, 10f, 14f, 10f), "CrewHud_ShadowSprite");
    }

    private static Sprite CreateWoodFrameSprite(int width, int height, float cornerRadius, Color contour, Color bevel)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_WoodFrame");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 1.0f;
        float boxHalfH = halfH - 1.0f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;
            float woodGrain = Mathf.Sin(y * 1.85f) * 0.014f;

            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float sdf = SignedDistanceRoundedBox(px, py, boxHalfW, boxHalfH, cornerRadius);
                float edgeCoverage = Mathf.Clamp01(0.5f - sdf);
                if (edgeCoverage <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                // Dış kontur (#3E2816) -> iç ahşap pah (#593B21) -> iç koyu oyuk tabanı (#2B1B0E)
                Color bevelShaded = new(
                    Mathf.Clamp01(bevel.r * Mathf.Lerp(0.86f, 1.12f, v) + woodGrain),
                    Mathf.Clamp01(bevel.g * Mathf.Lerp(0.86f, 1.12f, v) + woodGrain * 0.85f),
                    Mathf.Clamp01(bevel.b * Mathf.Lerp(0.86f, 1.12f, v) + woodGrain * 0.65f),
                    bevel.a);

                float outerStroke = 1f - Mathf.Clamp01((-sdf - 0.25f) / 0.90f);
                float innerBevel = Mathf.Clamp01(1f - Mathf.Abs((-sdf) - 1.55f) / 0.85f);

                Color c = Color.Lerp(WoodWellColor, bevelShaded, innerBevel);
                c = Color.Lerp(c, contour, outerStroke * 0.92f);
                c.a = Mathf.Max(bevel.a, contour.a) * edgeCoverage;

                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, new Vector4(8f, 8f, 8f, 8f), "CrewHud_WoodFrameSprite");
    }

    private static Sprite CreateRecessedWellSprite(int width, int height, float cornerRadius)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_Well");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 0.5f;
        float boxHalfH = halfH - 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;
            float topShadow = v > 0.68f ? Mathf.InverseLerp(0.68f, 1.0f, v) * 0.045f : 0f;

            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float sdf = SignedDistanceRoundedBox(px, py, boxHalfW, boxHalfH, cornerRadius);
                float coverage = Mathf.Clamp01(0.5f - sdf);
                if (coverage <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                pixels[y * width + x] = new Color(
                    Mathf.Clamp01(WoodWellColor.r - topShadow),
                    Mathf.Clamp01(WoodWellColor.g - topShadow * 0.8f),
                    Mathf.Clamp01(WoodWellColor.b - topShadow * 0.6f),
                    WoodWellColor.a * coverage);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, new Vector4(5f, 5f, 5f, 5f), "CrewHud_WellSprite");
    }

    private static Sprite CreateOrganicFillSprite(int width, int height, float cornerRadius, bool withHighlightGradient)
    {
        var tex = CreateProtectedTexture(width, height, withHighlightGradient ? "CrewHud_ShadedFill" : "CrewHud_FlatFill");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 0.5f;
        float boxHalfH = halfH - 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;

            float shade = 1f;
            float highlight = 0f;
            if (withHighlightGradient)
            {
                if (v >= 0.60f)
                {
                    float t = Mathf.InverseLerp(0.60f, 0.95f, v);
                    shade = Mathf.Lerp(1.0f, 1.08f, t);
                    highlight = Mathf.Sin(t * Mathf.PI) * 0.14f;
                }
                else if (v <= 0.34f)
                {
                    float t = Mathf.InverseLerp(0.34f, 0.0f, v);
                    shade = Mathf.Lerp(1.0f, 0.78f, t);
                }
            }
            else
            {
                shade = Mathf.Lerp(0.92f, 1.04f, v);
            }

            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float sdf = SignedDistanceRoundedBox(px, py, boxHalfW, boxHalfH, cornerRadius);
                float coverage = Mathf.Clamp01(0.5f - sdf);
                if (coverage <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                float c = Mathf.Clamp01(shade + highlight);
                pixels[y * width + x] = new Color(c, c, c, coverage);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, new Vector4(4f, 4f, 4f, 4f), "CrewHud_FillSprite");
    }

    private static Sprite CreateBadgePillSprite(int width, int height, float cornerRadius)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_BadgePill");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 1f;
        float boxHalfH = halfH - 1f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;
            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float sdf = SignedDistanceRoundedBox(px, py, boxHalfW, boxHalfH, cornerRadius);
                float coverage = Mathf.Clamp01(0.5f - sdf);
                if (coverage <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                // Nötr beyaz + dış kenar vurgusu (Image.color ile renklendirilir)
                float outer = 1f - Mathf.Clamp01((-sdf - 0.1f) / 1.1f);
                float lum = Mathf.Lerp(0.84f, 1.0f, v);
                float rimBoost = Mathf.Lerp(lum, 1.0f, outer * 0.6f);
                pixels[y * width + x] = new Color(rimBoost, rimBoost, rimBoost, coverage * 0.94f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, new Vector4(7f, 6f, 7f, 6f), "CrewHud_BadgePillSprite");
    }

    private static Sprite CreateCriticalTickSprite(int width, int height)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_CriticalTick");
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // Merkez koyu/fildişi kontrastlı %15 kritik çizgisi
                Color col = (x == 1 || x == 2)
                    ? new Color(0.96f, 0.92f, 0.84f, 0.86f)
                    : new Color(0.18f, 0.11f, 0.05f, 0.72f);
                pixels[y * width + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, Vector4.zero, "CrewHud_CriticalTickSprite");
    }

    private static Sprite CreatePrecisionTickSprite(int width, int height)
    {
        var tex = CreateProtectedTexture(width, height, "CrewHud_PrecisionTick");
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // İnce koyu ahşap gölge + sıcak fildişi kılavuz çizgisi (%25/%50/%75)
                pixels[y * width + x] = x == 0
                    ? new Color(0.16f, 0.10f, 0.05f, 0.72f)
                    : new Color(0.96f, 0.92f, 0.84f, 0.88f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, Vector4.zero, "CrewHud_PrecisionTickSprite");
    }

    private static Sprite CreateParchmentBadgeSprite(int width, int height, ParchmentIconKind kind, string name)
    {
        var tex = CreateProtectedTexture(width, height, name);
        var pixels = new Color[width * height];
        float cx = width * 0.5f;
        float cy = height * 0.5f;
        float outerRadius = Mathf.Min(cx, cy) - 1.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float dy = (y + 0.5f) - cy;
            float ny = dy / outerRadius;

            for (int x = 0; x < width; x++)
            {
                float dx = (x + 0.5f) - cx;
                float nx = dx / outerRadius;

                // Hafif yuvarlatılmış madalyon (daire + yumuşak kare karışımı)
                float discSdf = SignedDistanceRoundedBox(dx, dy, outerRadius, outerRadius, outerRadius * 0.82f);
                float discCov = Mathf.Clamp01(0.55f - discSdf);
                if (discCov <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                float borderFactor = 1f - Mathf.Clamp01((-discSdf - 0.35f) / 1.45f);
                Color body = Color.Lerp(ParchmentFillBottom, ParchmentFillTop, v);
                Color c = Color.Lerp(body, ParchmentInkColor, borderFactor);

                float iconSdf = kind switch
                {
                    ParchmentIconKind.Heart => SignedDistanceHeart(nx, ny),
                    ParchmentIconKind.WaterDroplet => SignedDistanceDroplet(nx, ny),
                    _ => SignedDistanceDrumstick(nx, ny),
                };

                float iconCov = Mathf.Clamp01(0.06f - iconSdf * 8.5f);
                if (iconCov > 0.001f)
                {
                    c = Color.Lerp(c, ParchmentInkColor, iconCov);
                }

                c.a = discCov;
                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, Vector4.zero, name + "Sprite");
    }

    private static float SignedDistanceHeart(float nx, float ny)
    {
        // Kalp merkezleme ve ölçekleme (y yukarı)
        float px = Mathf.Abs(nx * 1.65f);
        float py = (ny + 0.50f) * 1.38f;
        if (py + px > 1.0f)
        {
            float dx = px - 0.25f;
            float dy = py - 0.75f;
            return Mathf.Sqrt(dx * dx + dy * dy) - 0.35355339f;
        }

        float ax = px;
        float ay = py - 1.0f;
        float m = 0.5f * Mathf.Max(px + py, 0f);
        float bx = px - m;
        float by = py - m;
        float d2 = Mathf.Min(ax * ax + ay * ay, bx * bx + by * by);
        float sign = px - py >= 0f ? 1f : -1f;
        return Mathf.Sqrt(d2) * sign;
    }

    private static float SignedDistanceDroplet(float nx, float ny)
    {
        // Alt yuvarlak hazne + üst sivri su damlası ucu
        float bottomDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.17f)) - 0.33f;

        // Üst koni: y in [-0.14 .. 0.52] arasında yarı-genişlik 0.33 -> 0.01
        float coneSdf = 1f;
        if (ny >= -0.20f && ny <= 0.54f)
        {
            float t = Mathf.Clamp01((ny - (-0.17f)) / 0.68f);
            float halfW = Mathf.Lerp(0.35f, 0.045f, t);
            float absX = Mathf.Abs(nx);
            coneSdf = absX - halfW;
            if (ny > 0.50f)
            {
                coneSdf = Mathf.Max(coneSdf, ny - 0.52f);
            }
        }
        else if (ny > 0.54f)
        {
            coneSdf = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.52f)) - 0.035f;
        }

        return Mathf.Min(bottomDist, coneSdf);
    }

    private static float SignedDistanceDrumstick(float nx, float ny)
    {
        // -45 derece döndürülmüş et budu (üst-sağda etli kısım, alt-solda kemik sapı)
        const float cos45 = 0.70710678f;
        float u = (nx + ny) * cos45;
        float v = (-nx + ny) * cos45;

        // Etli kısım (eliptik dolgu u in [0.00..0.46])
        float meatX = (u - 0.21f) / 0.26f;
        float meatY = v / 0.24f;
        float meatSdf = (Mathf.Sqrt(meatX * meatX + meatY * meatY) - 1f) * 0.24f;

        // Küçük çözünürlüklerde de keskin kalan kemik sapı (u in [-0.38..0.05])
        float shaftSdf = SignedDistanceRoundedBox(u + 0.16f, v, 0.22f, 0.082f, 0.045f);

        // Kemik ucundaki iki yumru
        float knob1 = Vector2.Distance(new Vector2(u, v), new Vector2(-0.39f, 0.095f)) - 0.092f;
        float knob2 = Vector2.Distance(new Vector2(u, v), new Vector2(-0.39f, -0.095f)) - 0.092f;

        return Mathf.Min(meatSdf, Mathf.Min(shaftSdf, Mathf.Min(knob1, knob2)));
    }

    private static float SignedDistanceRoundedBox(float px, float py, float halfW, float halfH, float radius)
    {
        float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
        float qx = Mathf.Abs(px) - (halfW - r);
        float qy = Mathf.Abs(py) - (halfH - r);
        float outX = Mathf.Max(qx, 0f);
        float outY = Mathf.Max(qy, 0f);
        float outsideDist = Mathf.Sqrt(outX * outX + outY * outY);
        float insideDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
        return outsideDist + insideDist - r;
    }

    private static Texture2D CreateProtectedTexture(int width, int height, string name)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 0,
        };
        tex.hideFlags |= HideFlags.HideAndDontSave;
        return tex;
    }

    private static Sprite CreateProtectedSprite(Texture2D tex, Vector4 border, string name)
    {
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit: 100f,
            extrude: 0u,
            meshType: SpriteMeshType.FullRect,
            border: border);
        sprite.name = name;
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }
}
