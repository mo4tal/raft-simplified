using UnityEngine;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Vanilla Raft'ın ahşap, parşömen ve sıcak altın renk paletine %100 uyumlu, yumuşak köşeli
/// 9-slice (dokuz-dilim) prosedürel <see cref="Sprite"/> varlıklarını başlangıçta bir kez üretir ve önbelleğe alır.
/// </summary>
internal static class ProceduralBarSprites
{
    private static bool _initialized;

    public static Sprite? DropShadowSprite { get; private set; }

    public static Sprite? WoodFrameSprite { get; private set; }

    public static Sprite? BossFrameSprite { get; private set; }

    public static Sprite? RecessedWellSprite { get; private set; }

    public static Sprite? ShadedFillSprite { get; private set; }

    public static Sprite? FlatSoftFillSprite { get; private set; }

    public static Sprite? BossCrownEmblemSprite { get; private set; }

    public static Sprite? PhaseTickSprite { get; private set; }

    public static Sprite? StateTagPillSprite { get; private set; }

    public static void EnsureCreated()
    {
        if (_initialized && WoodFrameSprite != null && ShadedFillSprite != null && PhaseTickSprite != null)
        {
            return;
        }

        DropShadowSprite = CreateSoftShadowSprite(64, 32, cornerRadius: 9f);
        // Ekran Görüntüsü 1 vanilya HUD bar ahşap çerçevesi (#6E4E2E -> #5A3E22, #3E2A17 dış kontur)
        WoodFrameSprite = CreateFramedPlankSprite(
            width: 64,
            height: 24,
            cornerRadius: 4.5f,
            topBg: new Color(0.431f, 0.306f, 0.180f, 0.94f),
            bottomBg: new Color(0.353f, 0.243f, 0.133f, 0.96f),
            innerBorder: new Color(0.706f, 0.576f, 0.404f, 0.56f),
            outerEdge: new Color(0.243f, 0.165f, 0.090f, 0.98f));

        BossFrameSprite = CreateFramedPlankSprite(
            width: 64,
            height: 26,
            cornerRadius: 5.0f,
            topBg: new Color(0.471f, 0.329f, 0.192f, 0.96f),
            bottomBg: new Color(0.369f, 0.251f, 0.137f, 0.97f),
            innerBorder: new Color(0.886f, 0.706f, 0.353f, 0.84f),
            outerEdge: new Color(0.243f, 0.165f, 0.090f, 0.99f));

        RecessedWellSprite = CreateRecessedWellSprite(48, 16, cornerRadius: 2.5f);
        ShadedFillSprite = CreateOrganicFillSprite(48, 16, cornerRadius: 2.2f, withHighlightGradient: true);
        FlatSoftFillSprite = CreateOrganicFillSprite(48, 16, cornerRadius: 2.2f, withHighlightGradient: false);
        BossCrownEmblemSprite = CreateBossDiamondEmblemSprite(28, 28);
        PhaseTickSprite = CreatePhaseTickSprite(6, 20);
        StateTagPillSprite = CreateStateTagPillSprite(48, 18, cornerRadius: 7f);

        _initialized = true;
    }

    public static void ReleaseAll()
    {
        DestroySpriteAndTexture(DropShadowSprite);
        DestroySpriteAndTexture(WoodFrameSprite);
        DestroySpriteAndTexture(BossFrameSprite);
        DestroySpriteAndTexture(RecessedWellSprite);
        DestroySpriteAndTexture(ShadedFillSprite);
        DestroySpriteAndTexture(FlatSoftFillSprite);
        DestroySpriteAndTexture(BossCrownEmblemSprite);
        DestroySpriteAndTexture(PhaseTickSprite);
        DestroySpriteAndTexture(StateTagPillSprite);

        DropShadowSprite = null;
        WoodFrameSprite = null;
        BossFrameSprite = null;
        RecessedWellSprite = null;
        ShadedFillSprite = null;
        FlatSoftFillSprite = null;
        BossCrownEmblemSprite = null;
        PhaseTickSprite = null;
        StateTagPillSprite = null;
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
        var tex = CreateProtectedTexture(width, height, "MobBar_Shadow");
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
                alpha = alpha * alpha * 0.26f;
                pixels[y * width + x] = new Color(0.03f, 0.02f, 0.01f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, border: new Vector4(14f, 12f, 14f, 12f), "MobBar_ShadowSprite");
    }

    private static Sprite CreateFramedPlankSprite(
        int width,
        int height,
        float cornerRadius,
        Color topBg,
        Color bottomBg,
        Color innerBorder,
        Color outerEdge)
    {
        var tex = CreateProtectedTexture(width, height, "MobBar_WoodFrame");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 1.0f;
        float boxHalfH = halfH - 1.0f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;
            // Hafif yatay ahşap dokusu dalgası
            float woodGrain = Mathf.Sin(y * 1.9f) * 0.012f;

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

                Color body = Color.Lerp(bottomBg, topBg, v);
                body.r = Mathf.Clamp01(body.r + woodGrain);
                body.g = Mathf.Clamp01(body.g + woodGrain * 0.85f);
                body.b = Mathf.Clamp01(body.b + woodGrain * 0.65f);

                // En dış 1px koyu kontur (-1.0 .. 0.0)
                float outerStrokeFactor = 1f - Mathf.Clamp01((-sdf - 0.15f) / 0.95f);
                // Hemen içindeki 1px sıcak parşömen/altın çerçeve (-2.15 .. -0.95)
                float innerDist = Mathf.Abs((-sdf) - 1.55f);
                float innerBorderFactor = Mathf.Clamp01(1f - innerDist / 0.80f);
                // Üst kenarda biraz daha parlak ışık vurgusu
                float topRimBoost = Mathf.Lerp(0.72f, 1.15f, v);

                Color c = Color.Lerp(body, innerBorder, innerBorderFactor * innerBorder.a * topRimBoost);
                c = Color.Lerp(c, outerEdge, outerStrokeFactor * 0.94f);
                c.a = Mathf.Max(body.a, outerEdge.a * outerStrokeFactor) * edgeCoverage;

                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, border: new Vector4(8f, 8f, 8f, 8f), "MobBar_FrameSprite");
    }

    private static Sprite CreateRecessedWellSprite(int width, int height, float cornerRadius)
    {
        var tex = CreateProtectedTexture(width, height, "MobBar_Well");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 0.5f;
        float boxHalfH = halfH - 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;
            // Üstten hafif gömülü iç gölge etkisi
            float innerShadow = v > 0.72f ? Mathf.InverseLerp(0.72f, 1.0f, v) * 0.045f : 0f;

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

                // Ekran Görüntüsü 1 vanilya bar gömülü kanalı (#4A331C)
                float shade = Mathf.Clamp01(1.0f - ((v - 0.5f) * 0.12f) - innerShadow);
                pixels[y * width + x] = new Color(0.290f * shade, 0.200f * shade, 0.110f * shade, 0.88f * coverage);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, border: new Vector4(5f, 5f, 5f, 5f), "MobBar_WellSprite");
    }

    private static Sprite CreateOrganicFillSprite(int width, int height, float cornerRadius, bool withHighlightGradient)
    {
        var tex = CreateProtectedTexture(width, height, withHighlightGradient ? "MobBar_ShadedFill" : "MobBar_ChipFill");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 0.5f;
        float boxHalfH = halfH - 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float py = (y + 0.5f) - halfH;

            // Nötr beyaz taban üzerinde organik dikey derinlik (Image.color ile çarpıldığında canlı ton üretir)
            float shade = 1f;
            float highlightAdd = 0f;
            if (withHighlightGradient)
            {
                if (v >= 0.62f)
                {
                    float t = Mathf.InverseLerp(0.62f, 0.95f, v);
                    shade = Mathf.Lerp(1.0f, 1.08f, t);
                    highlightAdd = Mathf.Sin(t * Mathf.PI) * 0.14f;
                }
                else if (v <= 0.32f)
                {
                    float t = Mathf.InverseLerp(0.32f, 0.0f, v);
                    shade = Mathf.Lerp(1.0f, 0.76f, t);
                }
            }
            else
            {
                shade = Mathf.Lerp(0.90f, 1.04f, v);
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

                float channel = Mathf.Clamp01(shade + highlightAdd);
                pixels[y * width + x] = new Color(channel, channel, channel, coverage);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, border: new Vector4(4f, 4f, 4f, 4f), "MobBar_FillSprite");
    }

    /// <summary>
    /// Boss ve Alfa yaratıklar için zarif altın eşkenar elmas/arma madalyonu üretir.
    /// </summary>
    private static Sprite CreateBossDiamondEmblemSprite(int width, int height)
    {
        var tex = CreateProtectedTexture(width, height, "MobBar_BossEmblem");
        var pixels = new Color[width * height];
        float cx = width * 0.5f;
        float cy = height * 0.5f;
        float radius = Mathf.Min(cx, cy) - 2.2f;

        Color darkRim = new(0.11f, 0.07f, 0.04f, 0.96f);
        Color warmGoldBottom = new(0.79f, 0.53f, 0.18f, 1f);
        Color brightGoldTop = new(0.99f, 0.88f, 0.52f, 1f);
        Color innerRuby = new(0.86f, 0.27f, 0.20f, 1f);

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float dy = Mathf.Abs((y + 0.5f) - cy);
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) - cx);
                // L1 (Manhattan) mesafesi = keskin eşkenar elmas
                float manhattan = dx + dy;
                float sdf = manhattan - radius;
                float coverage = Mathf.Clamp01(0.6f - sdf);
                if (coverage <= 0.001f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                Color gold = Color.Lerp(warmGoldBottom, brightGoldTop, v);
                float outerBorder = Mathf.Clamp01(1f - (-sdf) / 1.5f);
                float innerGem = Mathf.Clamp01((radius * 0.42f - manhattan) / 1.1f);

                Color c = Color.Lerp(gold, innerRuby, innerGem * 0.92f);
                c = Color.Lerp(c, darkRim, outerBorder * 0.88f);
                c.a = coverage;
                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, Vector4.zero, "MobBar_BossEmblemSprite");
    }

    /// <summary>
    /// Boss can barındaki %25 / %50 / %75 faz ayrım çentikleri için keskin dikey ayraç üretir.
    /// </summary>
    private static Sprite CreatePhaseTickSprite(int width, int height)
    {
        var tex = CreateProtectedTexture(width, height, "MobBar_PhaseTick");
        var pixels = new Color[width * height];
        float cx = width * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = height > 1 ? (float)y / (height - 1) : 0.5f;
            float verticalFade = Mathf.Sin(v * Mathf.PI);
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) - cx);
                float core = Mathf.Clamp01(1f - dx / 1.15f);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(dx - 1.35f) / 0.85f);
                Color c = Color.Lerp(
                    new Color(0.96f, 0.84f, 0.56f, 0.45f * rim * verticalFade),
                    new Color(0.16f, 0.10f, 0.05f, 0.72f * core * verticalFade),
                    core);
                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, Vector4.zero, "MobBar_PhaseTickSprite");
    }

    /// <summary>
    /// Dinamik durum etiketleri ("Salı Isırıyor", "Kalkanlı", "İyileşiyor", "★ Nadir") için yumuşak yarı saydam hap zemin.
    /// </summary>
    private static Sprite CreateStateTagPillSprite(int width, int height, float cornerRadius)
    {
        var tex = CreateProtectedTexture(width, height, "MobBar_StateTagPill");
        var pixels = new Color[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float boxHalfW = halfW - 1.0f;
        float boxHalfH = halfH - 1.0f;

        for (int y = 0; y < height; y++)
        {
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

                float border = 1f - Mathf.Clamp01((-sdf - 0.1f) / 1.1f);
                float luminance = Mathf.Lerp(0.92f, 1.0f, border);
                float alpha = Mathf.Lerp(0.76f, 0.94f, border) * coverage;
                pixels[y * width + x] = new Color(luminance, luminance, luminance, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return CreateProtectedSprite(tex, border: new Vector4(8f, 6f, 8f, 6f), "MobBar_StateTagPillSprite");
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
