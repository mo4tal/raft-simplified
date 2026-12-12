using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// Denizci Parşömen Haritası ve Yarı-3D HUD Minimap için tam opak kartografik deniz zemini,
/// 9-dilimli yıpranmış parşömen kağıdı, pirinç perçinli çerçeve, ahşap paneller,
/// pusula gülü filigranı, yön/ada/pin ikonları ve 64x64 envanter ikonu üreten varlık deposu.
/// </summary>
internal static class ParchmentProceduralArt
{
    private static readonly List<UnityEngine.Object> OwnedAssets = new(40);

    public static Sprite? ParchmentScrollSheet { get; private set; }
    public static Sprite? CartographicSeaBackdropSprite { get; private set; }
    public static Sprite? CartographicGridOverlaySprite { get; private set; }
    public static Sprite? BrassBezelFrame { get; private set; }
    public static Sprite? MinimapInnerVignetteSprite { get; private set; }
    public static Sprite? ScrollingNauticalGridSprite { get; private set; }
    public static Sprite? FovConeSprite { get; private set; }
    public static Sprite? DriftVectorSprite { get; private set; }
    public static Sprite? MinimapCircularMask { get; private set; }
    public static Sprite? WoodInsetPanel { get; private set; }
    public static Sprite? WoodWellSprite { get; private set; }
    public static Sprite? WoodButtonSprite { get; private set; }
    public static Sprite? TerracottaButtonSprite { get; private set; }
    public static Sprite? ColorSwatchSprite { get; private set; }
    public static Sprite? TelemetryVignetteSprite { get; private set; }
    public static Sprite? CompassRoseWatermark { get; private set; }
    public static Sprite? SolidPixelSprite { get; private set; }
    public static Sprite? CircleMarkerSprite { get; private set; }
    public static Sprite? PlayerArrowSprite { get; private set; }
    public static Sprite? IslandMarkerSprite { get; private set; }
    public static Sprite?[] PinSprites { get; } = new Sprite?[6];
    public static Texture2D? ProceduralWaterSurfaceTexture { get; private set; }

    public static void EnsureInitialized()
    {
        if (ParchmentScrollSheet != null)
        {
            return;
        }

        ParchmentScrollSheet = BuildParchmentSheetSprite();
        CartographicSeaBackdropSprite = BuildCartographicSeaBackdropSprite();
        CartographicGridOverlaySprite = BuildCartographicGridOverlaySprite();
        BrassBezelFrame = BuildBrassBezelSprite();
        MinimapInnerVignetteSprite = BuildMinimapInnerVignetteSprite();
        ScrollingNauticalGridSprite = BuildScrollingNauticalGridSprite();
        FovConeSprite = BuildFovConeSprite(128);
        DriftVectorSprite = BuildDriftVectorSprite(40);
        MinimapCircularMask = BuildCircleMaskSprite(128);
        // Ekran Görüntüsü 2 mat güneşte yıpranmış driftwood panel (#735334 -> #63462A, #3E2A17 koyu kontur)
        WoodInsetPanel = BuildBeveledWoodPanelSprite("SeaChart_WoodInset", 32, 6f,
            new Color32(115, 83, 52, 250), new Color32(99, 70, 42, 252),
            new Color32(62, 42, 23, 255), new Color32(174, 140, 96, 76));
        WoodWellSprite = BuildBeveledWoodPanelSprite("SeaChart_WoodWell", 28, 5f,
            new Color32(84, 59, 34, 244), new Color32(72, 49, 27, 246),
            new Color32(62, 42, 23, 240), new Color32(154, 122, 82, 36));
        WoodButtonSprite = BuildBeveledWoodPanelSprite("SeaChart_WoodBtn", 28, 5f,
            new Color32(148, 117, 77, 252), new Color32(125, 94, 56, 252),
            new Color32(62, 42, 23, 255), new Color32(202, 173, 126, 78));
        TerracottaButtonSprite = BuildBeveledWoodPanelSprite("SeaChart_TerracottaBtn", 28, 5f,
            new Color32(188, 78, 59, 252), new Color32(154, 57, 43, 252),
            new Color32(62, 42, 23, 255), new Color32(226, 132, 108, 72));
        ColorSwatchSprite = BuildBeveledWoodPanelSprite("SeaChart_ColorSwatch", 24, 4.5f,
            new Color32(255, 255, 255, 255), new Color32(236, 230, 220, 255),
            new Color32(62, 42, 23, 255), new Color32(255, 255, 255, 85));
        TelemetryVignetteSprite = BuildFeatheredVignetteSprite("SeaChart_TelemetryVignette", 128, 28, 106);
        CompassRoseWatermark = BuildCompassRoseSprite(128);
        SolidPixelSprite = BuildSolidPixelSprite();
        CircleMarkerSprite = BuildCircleMaskSprite(32);
        PlayerArrowSprite = BuildPlayerArrowSprite(32);
        IslandMarkerSprite = BuildIslandContourSprite(48);

        for (int i = 0; i < 6; i++)
        {
            PinSprites[i] = BuildPinGlyphSprite(i, 36);
        }

        ProceduralWaterSurfaceTexture = BuildProceduralWaterSurfaceTexture();
    }

    public static Texture2D BuildProceduralWaterSurfaceTexture()
    {
        const int size = 128;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / size;
            float tauY = 2f * MathF.PI * ny;

            for (int x = 0; x < size; x++)
            {
                float nx = (float)x / size;
                float tauX = 2f * MathF.PI * nx;

                // 128x128 tam döngüsel (seamless) dalga ve kostik okyanus dokusu
                float w1 = MathF.Sin((tauX * 2f) + (tauY * 1f) + (0.65f * MathF.Cos(tauY * 3f)));
                float w2 = MathF.Cos((tauX * 3f) - (tauY * 2f) + (0.55f * MathF.Sin(tauX * 2f)));
                float w3 = MathF.Sin((tauX * 5f) + (tauY * 4f));
                float caustic = MathF.Abs(w1 + (w2 * 0.72f));
                float crest = caustic < 0.34f ? (1f - (caustic / 0.34f)) : 0f;
                float sparkle = MathF.Max(0f, w3) * 0.14f;

                float shade = 0.78f + (0.14f * (0.5f + (0.5f * w1))) + (0.08f * (0.5f + (0.5f * w2)));
                float r = Mathf.Clamp01((shade * 0.86f) + (crest * 0.30f) + sparkle);
                float g = Mathf.Clamp01((shade * 0.96f) + (crest * 0.34f) + sparkle);
                float b = Mathf.Clamp01((shade * 1.02f) + (crest * 0.32f) + sparkle);
                float a = Mathf.Clamp01(0.84f + (crest * 0.16f));

                pixels[(y * size) + x] = new Color(r, g, b, a);
            }
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "SeaChart_WaterSurface3D_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave,
        };
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        OwnedAssets.Add(tex);
        return tex;
    }

    public static Sprite CreateSeaChartItemIconSprite()
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        float c = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float paper = SdRoundedBox(px, py, 21f, 18f, 3.5f);
                float leftRoll = SdRoundedBox(px + 20f, py, 4.2f, 22f, 3.8f);
                float rightRoll = SdRoundedBox(px - 20f, py, 4.2f, 22f, 3.8f);
                float d = MathF.Min(paper, MathF.Min(leftRoll, rightRoll));
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float v = (float)y / (size - 1);
                Color col = Color.Lerp(new Color(0.84f, 0.72f, 0.49f, 1f), new Color(0.96f, 0.89f, 0.71f, 1f), v);
                if (leftRoll < 0.4f || rightRoll < 0.4f)
                {
                    col = Color.Lerp(new Color(0.38f, 0.25f, 0.14f, 1f), new Color(0.62f, 0.43f, 0.25f, 1f), v);
                }
                else
                {
                    float sea = SdRoundedBox(px, py, 14f, 12f, 2f);
                    if (sea < 0f)
                    {
                        col = Color.Lerp(col, new Color(0.20f, 0.48f, 0.58f, 1f), 0.45f);
                    }

                    float pin = MathF.Sqrt((px - 5f) * (px - 5f) + (py - 3f) * (py - 3f)) - 3.6f;
                    if (pin < 0.6f)
                    {
                        col = Color.Lerp(col, new Color(0.86f, 0.24f, 0.18f, 1f), Mathf.Clamp01(0.6f - pin));
                    }
                }

                float rim = Mathf.Clamp01(1.3f + d);
                col = Color.Lerp(col, new Color(0.12f, 0.08f, 0.04f, 1f), rim * 0.85f);
                col.a = cov;
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_InventoryIcon", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildParchmentSheetSprite()
    {
        const int w = 96;
        const int h = 96;
        var pixels = new Color32[w * h];
        float halfW = w * 0.5f;
        float halfH = h * 0.5f;

        for (int y = 0; y < h; y++)
        {
            float py = (y + 0.5f) - halfH;
            float ny = py / halfH;
            for (int x = 0; x < w; x++)
            {
                float px = (x + 0.5f) - halfW;
                float nx = px / halfW;

                float edgeWave = Mathf.Sin(x * 0.42f) * 0.5f + Mathf.Cos(y * 0.37f) * 0.5f;
                float d = SdRoundedBox(px, py, halfW - 3.0f, halfH - 3.0f, 9f) + edgeWave * 0.3f;
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // %100 opak sıcak yaşlandırılmış denizci parşömen kağıdı
                float radial = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.72f);
                float grain = (Mathf.Sin(x * 0.65f + y * 0.21f) * 0.015f) + (Mathf.Cos(y * 0.53f) * 0.010f);
                Color center = new(0.90f + grain, 0.82f + grain, 0.65f + grain * 0.8f, 1.0f);
                Color agedEdge = new(0.68f, 0.54f, 0.35f, 1.0f);
                Color col = Color.Lerp(center, agedEdge, radial * radial);

                float innerLine = Mathf.Abs((-d) - 5.2f);
                if (innerLine < 0.8f)
                {
                    col = Color.Lerp(col, new Color(0.28f, 0.19f, 0.11f, 1f), (1f - innerLine / 0.8f) * 0.65f);
                }

                float outerRim = Mathf.Clamp01(1.6f + d);
                col = Color.Lerp(col, new Color(0.14f, 0.09f, 0.05f, 1f), outerRim * 0.90f);
                col.a = cov;
                pixels[y * w + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_ParchmentSheet", w, h, pixels, new Vector4(22f, 22f, 22f, 22f));
    }

    private static Sprite BuildCartographicSeaBackdropSprite()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        float half = size * 0.5f;

        Color deepSeaCenter = new(0.12f, 0.30f, 0.37f, 1.0f);
        Color midSea = new(0.09f, 0.23f, 0.29f, 1.0f);
        Color parchmentRim = new(0.22f, 0.27f, 0.25f, 1.0f);
        Color gridLine = new(0.42f, 0.66f, 0.70f, 1.0f);
        Color borderBrass = new(0.68f, 0.54f, 0.32f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - half;
            float ny = py / half;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float nx = px / half;

                float r = Mathf.Clamp01(Mathf.Sqrt((nx * nx) + (ny * ny)) * 0.76f);
                float wave = Mathf.Sin((x * 0.09f) + Mathf.Cos(y * 0.06f) * 1.4f) * 0.012f
                           + Mathf.Cos((y * 0.11f) - Mathf.Sin(x * 0.05f) * 1.2f) * 0.010f;
                float contour = Mathf.Abs(Mathf.Sin((x * 0.045f) + (y * 0.035f) + Mathf.Sin(x * 0.02f) * 2.1f));

                Color col = Color.Lerp(deepSeaCenter, midSea, r);
                col = Color.Lerp(col, parchmentRim, Mathf.Pow(r, 3.0f) * 0.36f);
                col.r = Mathf.Clamp01(col.r + wave);
                col.g = Mathf.Clamp01(col.g + wave * 1.1f);
                col.b = Mathf.Clamp01(col.b + wave * 1.2f);

                // İnce batimetrik eşyükselti deniz akıntısı çizgileri
                if (contour < 0.05f)
                {
                    col = Color.Lerp(col, gridLine, (1f - contour / 0.05f) * 0.12f);
                }

                // Enlem / Boylam kartografik ızgara (her 32 px ana çizgi, 16 px ince işaret)
                int gx = x % 32;
                int gy = y % 32;
                if (gx == 0 || gy == 0)
                {
                    col = Color.Lerp(col, gridLine, 0.22f);
                }
                else if (x % 16 == 0 && y % 4 < 2)
                {
                    col = Color.Lerp(col, gridLine, 0.08f);
                }
                else if (y % 16 == 0 && x % 4 < 2)
                {
                    col = Color.Lerp(col, gridLine, 0.08f);
                }

                // Süslü çift çizgili kartografik kenar çerçevesi
                float edgeDist = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                if (edgeDist <= 2f)
                {
                    col = Color.Lerp(col, borderBrass, 0.72f);
                }
                else if (Mathf.Abs(edgeDist - 6f) <= 0.75f)
                {
                    col = Color.Lerp(col, borderBrass, 0.45f);
                }

                col.a = 1.0f; // %100 opak garantisi
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_CartographicSeaBackdrop", size, size, pixels, new Vector4(12f, 12f, 12f, 12f));
    }

    private static Sprite BuildCartographicGridOverlaySprite()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        Color gridCol = new(0.86f, 0.78f, 0.58f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alpha = 0f;
                if (x % 64 == 0 || y % 64 == 0)
                {
                    alpha = 0.14f;
                }

                float edgeDist = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                if (edgeDist <= 1.5f)
                {
                    alpha = Mathf.Max(alpha, 0.65f);
                }
                else if (Mathf.Abs(edgeDist - 5f) <= 0.6f)
                {
                    alpha = Mathf.Max(alpha, 0.35f);
                }

                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                }
                else
                {
                    Color c = gridCol;
                    c.a = alpha;
                    pixels[y * size + x] = c;
                }
            }
        }

        return CreateManagedSprite("SeaChart_CartographicGridOverlay", size, size, pixels, new Vector4(10f, 10f, 10f, 10f));
    }

    private static Sprite BuildBrassBezelSprite()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        float outerR = c - 1.5f;         // 126.5
        float outerWoodInnerR = 119.0f;  // #3E2816 dış sal ahşabı bandı
        float bevelInnerR = 114.2f;      // #593B21 iç ahşap pah bandı
        float grooveInnerR = 112.8f;     // #2A190C koyu pah oluğu
        float dialInnerR = 105.0f;       // #C4AA72 parşömen derece kadranı
        float innerR = 103.8f;           // İç koyu kontur sınırı

        Color outerContour = new(0.145f, 0.086f, 0.043f, 1f);
        Color darkRaftWood = new(0.243f, 0.157f, 0.086f, 1f);   // #3E2816
        Color innerWoodBevel = new(0.349f, 0.231f, 0.129f, 1f); // #593B21
        Color bevelHighlight = new(0.455f, 0.314f, 0.184f, 1f);
        Color grooveDark = new(0.157f, 0.094f, 0.047f, 1f);
        Color parchmentDial = new(0.769f, 0.667f, 0.447f, 1f);  // #C4AA72
        Color parchmentRimShade = new(0.643f, 0.533f, 0.337f, 1f);
        Color tickBrown = new(0.200f, 0.122f, 0.059f, 1f);
        Color bronzeStud = new(0.686f, 0.561f, 0.341f, 1f);

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float r = MathF.Sqrt((px * px) + (py * py));
                if (r > outerR + 1.0f || r < innerR - 1.0f)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float covOuter = Mathf.Clamp01((outerR + 0.5f) - r);
                float covInner = Mathf.Clamp01(r - (innerR - 0.5f));
                float cov = Mathf.Min(covOuter, covInner);

                // İnce ahşap damarı varyasyonu (dönerken titreşim yapmaması için radyal simetrik)
                float grain = Mathf.Sin(r * 2.1f) * 0.015f;
                Color col;

                if (r >= outerWoodInnerR)
                {
                    float edgeFactor = Mathf.Clamp01((r - (outerR - 2.6f)) / 2.6f);
                    col = Color.Lerp(darkRaftWood, outerContour, edgeFactor);
                    col.r = Mathf.Clamp01(col.r + grain);
                    col.g = Mathf.Clamp01(col.g + (grain * 0.8f));
                    col.b = Mathf.Clamp01(col.b + (grain * 0.5f));
                }
                else if (r >= bevelInnerR)
                {
                    float midBevel = (outerWoodInnerR + bevelInnerR) * 0.5f;
                    float crest = 1f - Mathf.Clamp01(MathF.Abs(r - midBevel) / 2.4f);
                    col = Color.Lerp(innerWoodBevel, bevelHighlight, crest * 0.72f);
                    col.r = Mathf.Clamp01(col.r + grain);
                    col.g = Mathf.Clamp01(col.g + (grain * 0.8f));
                }
                else if (r >= grooveInnerR)
                {
                    col = grooveDark;
                }
                else if (r >= dialInnerR)
                {
                    float dialNorm = Mathf.Clamp01((r - dialInnerR) / (grooveInnerR - dialInnerR));
                    float dialEdge = MathF.Abs(dialNorm - 0.5f) * 2f;
                    col = Color.Lerp(parchmentDial, parchmentRimShade, dialEdge * 0.45f);

                    // 15° ve 45° koyu kahve derece çentikleri (0° = +Y Kuzey)
                    float thetaRad = MathF.Atan2(px, py);
                    float thetaDeg = thetaRad * (180f / MathF.PI);

                    float step15 = ((thetaDeg % 15f) + 15f) % 15f;
                    if (step15 > 7.5f) step15 = 15f - step15;
                    float arc15 = step15 * (MathF.PI / 180f) * r;

                    float step45 = ((thetaDeg % 45f) + 45f) % 45f;
                    if (step45 > 22.5f) step45 = 45f - step45;
                    float arc45 = step45 * (MathF.PI / 180f) * r;

                    float tick45Alpha = 0f;
                    if (r >= 105.6f && r <= 112.5f)
                    {
                        tick45Alpha = Mathf.Clamp01(1.35f - arc45);
                    }

                    float tick15Alpha = 0f;
                    if (r >= 108.3f && r <= 112.5f)
                    {
                        tick15Alpha = Mathf.Clamp01(0.95f - arc15);
                    }

                    float tickAlpha = MathF.Max(tick45Alpha, tick15Alpha * 0.88f);
                    if (tickAlpha > 0.002f)
                    {
                        col = Color.Lerp(col, tickBrown, tickAlpha * 0.92f);
                    }
                }
                else
                {
                    col = darkRaftWood;
                }

                // 90° ana yönlerde dış ahşap pah üzerinde sade pirinç-bronz yön perçini (sarı patlama olmadan)
                float distToMidWood = MathF.Abs(r - 117.6f);
                if (distToMidWood < 2.2f && (MathF.Abs(px) < 2.2f || MathF.Abs(py) < 2.2f))
                {
                    float studCov = Mathf.Clamp01(1.8f - distToMidWood) * Mathf.Clamp01(1.8f - MathF.Min(MathF.Abs(px), MathF.Abs(py)));
                    col = Color.Lerp(col, bronzeStud, studCov * 0.78f);
                }

                col.a = cov * 0.99f;
                pixels[(y * size) + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_WoodDialBezel", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildMinimapInnerVignetteSprite()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        float startR = 68f;
        float endR = 124f;

        Color innerParchmentTint = new(0.46f, 0.35f, 0.20f, 1f);
        Color deepEdgeShadow = new(0.14f, 0.09f, 0.05f, 1f);

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float r = MathF.Sqrt((px * px) + (py * py));
                if (r <= startR)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float t = Mathf.Clamp01((r - startR) / (endR - startR));
                float smooth = t * t * (3f - (2f * t));
                float alpha = smooth * 0.58f;
                Color col = Color.Lerp(innerParchmentTint, deepEdgeShadow, smooth);
                col.a = alpha;
                pixels[(y * size) + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_MinimapInnerVignette", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildScrollingNauticalGridSprite()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        Color gridInk = new(0.84f, 0.92f, 0.90f, 1f);
        Color flowFoam = new(0.68f, 0.86f, 0.88f, 1f);

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / size;
            float gyMain = MathF.Abs(MathF.Sin(MathF.PI * y / 64f));
            float gyHalf = MathF.Abs(MathF.Cos(MathF.PI * y / 64f));

            for (int x = 0; x < size; x++)
            {
                float nx = (float)x / size;
                float gxMain = MathF.Abs(MathF.Sin(MathF.PI * x / 64f));
                float gxHalf = MathF.Abs(MathF.Cos(MathF.PI * x / 64f));

                // 64px ana kartografik enlem-boylam çizgileri (0..256 tam periyodik)
                float lineX = Mathf.Clamp01(1f - (gxMain / 0.048f));
                float lineY = Mathf.Clamp01(1f - (gyMain / 0.048f));
                float mainLine = MathF.Max(lineX, lineY);

                // 32px kesik ikincil kartografik meridyeni
                float dashX = MathF.Sin(2f * MathF.PI * ny * 16f) > 0.25f ? Mathf.Clamp01(1f - (gxHalf / 0.036f)) : 0f;
                float dashY = MathF.Sin(2f * MathF.PI * nx * 16f) > 0.25f ? Mathf.Clamp01(1f - (gyHalf / 0.036f)) : 0f;
                float minorLine = MathF.Max(dashX, dashY) * 0.45f;

                // İnce akıntı akış dokusu (256x256 tam döngüsel harmonikler)
                float c1 = MathF.Sin(2f * MathF.PI * ((nx * 2f) + (0.26f * MathF.Sin(2f * MathF.PI * ny * 2f))));
                float c2 = MathF.Cos(2f * MathF.PI * ((ny * 3f) - (0.20f * MathF.Cos(2f * MathF.PI * nx * 2f))));
                float contour = MathF.Abs(c1 + (c2 * 0.65f));
                float flowAlpha = contour < 0.28f ? (1f - (contour / 0.28f)) * 0.34f : 0f;
                float shimmer = (0.5f + (0.5f * MathF.Sin(2f * MathF.PI * ((nx * 4f) - (ny * 3f))))) * 0.12f;

                float gridA = MathF.Max(mainLine * 0.78f, minorLine);
                float totalA = Mathf.Clamp01(MathF.Max(gridA, flowAlpha + shimmer));

                if (totalA <= 0.002f)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float gridWeight = gridA / MathF.Max(0.001f, totalA);
                Color col = Color.Lerp(flowFoam, gridInk, Mathf.Clamp01(gridWeight));
                col.a = totalA;
                pixels[(y * size) + x] = col;
            }
        }

        return CreateManagedSprite(
            "SeaChart_ScrollingNauticalGrid",
            size,
            size,
            pixels,
            Vector4.zero,
            TextureWrapMode.Repeat);
    }

    private static Sprite BuildFovConeSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        float maxR = c - 2f;
        const float halfConeRad = 36f * (MathF.PI / 180f);

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                if (py <= 0f)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float r = MathF.Sqrt((px * px) + (py * py));
                if (r < 4f || r > maxR)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float angFromNorth = MathF.Abs(MathF.Atan2(px, py));
                if (angFromNorth > halfConeRad + 0.08f)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float angNorm = Mathf.Clamp01(angFromNorth / halfConeRad);
                float angFade = 1f - (angNorm * angNorm * (3f - (2f * angNorm)));

                float innerFade = Mathf.Clamp01((r - 4f) / 6f);
                float radialNorm = Mathf.Clamp01((r - 4f) / (maxR - 4f));
                float radialFade = (1f - radialNorm) * (1f - (radialNorm * 0.45f));

                float alpha = innerFade * radialFade * angFade;
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                pixels[(y * size) + x] = new Color32(255, 255, 255, a);
            }
        }

        return CreateManagedSprite("SeaChart_FovCone", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildDriftVectorSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        var tip = new Vector2(c, size - 3.5f);
        var right = new Vector2(c + 7.5f, c + 1.5f);
        var left = new Vector2(c - 7.5f, c + 1.5f);

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float dHead = SdTriangle(p, tip, right, left);
                float dShaft = SdRoundedBox(px, py + 5.0f, 2.2f, 9.0f, 0.8f);
                float d = MathF.Min(dHead, dShaft);
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[(y * size) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rim = Mathf.Clamp01(1.35f + d);
                Color col = Color.Lerp(Color.white, new Color(0.12f, 0.07f, 0.02f, 1f), rim * 0.88f);
                col.a = cov;
                pixels[(y * size) + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_DriftVector", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildCircleMaskSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        float radius = c - 1.5f;

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float r = MathF.Sqrt(px * px + py * py);
                float cov = Mathf.Clamp01(radius + 0.5f - r);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(cov * 255f), 0, 255);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        return CreateManagedSprite($"SeaChart_Circle_{size}", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildBeveledWoodPanelSprite(
        string name,
        int size,
        float radius,
        Color32 fillTop,
        Color32 fillBottom,
        Color32 borderOuter,
        Color32 innerHighlight)
    {
        var pixels = new Color32[size * size];
        float half = size * 0.5f;
        float boxHalf = half - 1f;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            Color fill = Color.Lerp(fillBottom, fillTop, v);
            float py = (y + 0.5f) - half;

            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float d = SdRoundedBox(px, py, boxHalf, boxHalf, radius);
                float cov = Mathf.Clamp01(0.5f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rim = Mathf.Clamp01(1.3f + d);
                Color col = Color.Lerp(fill, borderOuter, rim);
                if (y >= size - 3 && d < -0.9f && innerHighlight.a > 0)
                {
                    Color hi = innerHighlight;
                    col = Color.Lerp(col, new Color(hi.r, hi.g, hi.b, col.a), hi.a);
                }

                col.a *= cov;
                pixels[y * size + x] = col;
            }
        }

        int s = Mathf.CeilToInt(radius + 2f);
        return CreateManagedSprite(name, size, size, pixels, new Vector4(s, s, s, s));
    }

    private static Sprite BuildFeatheredVignetteSprite(string name, int width, int height, byte maxAlphaByte)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float ny = ((y + 0.5f) / height * 2f) - 1f;
            float tY = Mathf.Clamp01((Mathf.Abs(ny) - 0.16f) / 0.84f);
            float ay = 1f - (tY * tY * (3f - (2f * tY)));

            for (int x = 0; x < width; x++)
            {
                float nx = ((x + 0.5f) / width * 2f) - 1f;
                float tX = Mathf.Clamp01((Mathf.Abs(nx) - 0.30f) / 0.70f);
                float ax = 1f - (tX * tX * (3f - (2f * tX)));
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(ax * ay * maxAlphaByte), 0, 255);
                pixels[(y * width) + x] = new Color32(24, 19, 14, a);
            }
        }

        return CreateManagedSprite(name, width, height, pixels, Vector4.zero);
    }

    private static Sprite BuildCompassRoseSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float r = MathF.Sqrt(px * px + py * py);
                float ring = MathF.Abs(r - 42f) - 1.1f;
                float ax = MathF.Abs(px);
                float ay = MathF.Abs(py);
                float starMain = MathF.Min((ax * 4.5f + ay) - 54f, (ax + ay * 4.5f) - 54f);
                float rx = (px + py) * 0.7071f;
                float ry = (px - py) * 0.7071f;
                float starDiag = MathF.Min((MathF.Abs(rx) * 4.5f + MathF.Abs(ry)) - 38f, (MathF.Abs(rx) + MathF.Abs(ry) * 4.5f) - 38f);

                float d = MathF.Min(ring, MathF.Min(starMain, starDiag));
                float cov = Mathf.Clamp01(0.6f - d);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(cov * 110f), 0, 255);
                pixels[y * size + x] = new Color32(236, 212, 160, a);
            }
        }

        return CreateManagedSprite("SeaChart_CompassRose", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildPlayerArrowSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        var tip = new Vector2(c, size - 3f);
        var right = new Vector2(size - 5f, 5f);
        var notch = new Vector2(c, 10.5f);
        var left = new Vector2(5f, 5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d1 = SdTriangle(p, tip, right, notch);
                float d2 = SdTriangle(p, tip, notch, left);
                float d = MathF.Min(d1, d2);
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rim = Mathf.Clamp01(1.3f + d);
                Color col = Color.Lerp(Color.white, new Color(0.08f, 0.05f, 0.02f, 1f), rim * 0.85f);
                col.a = cov;
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_PlayerArrow", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildIslandContourSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float ang = MathF.Atan2(py, px);
                float wobble = 1f + 0.16f * MathF.Sin(ang * 3f + 0.6f) + 0.09f * MathF.Cos(ang * 5f);
                float r = MathF.Sqrt(px * px + py * py);
                float d = r - (16f * wobble);
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float inner = Mathf.Clamp01((-d) / 14f);
                Color col = Color.Lerp(new Color(0.84f, 0.74f, 0.50f, 1f), new Color(0.40f, 0.66f, 0.36f, 1f), inner);
                float rim = Mathf.Clamp01(1.3f + d);
                col = Color.Lerp(col, new Color(0.14f, 0.10f, 0.06f, 1f), rim * 0.85f);
                col.a = cov * 0.96f;
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_IslandContour", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildPinGlyphSprite(int variant, int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float d;
                switch (variant)
                {
                    case 1: // Anchor
                        d = MathF.Min(SdRoundedBox(px, py, 1.8f, 10f, 0.5f), SdRoundedBox(px, py - 4.5f, 6.5f, 1.6f, 0.5f));
                        if (py < -1f) d = MathF.Min(d, MathF.Abs(MathF.Sqrt(px * px + (py + 2f) * (py + 2f)) - 8.5f) - 1.7f);
                        break;
                    case 2: // Star / Treasure
                        d = MathF.Min((MathF.Abs(px) * 0.42f + MathF.Abs(py)) - 11.5f, (MathF.Abs(px) + MathF.Abs(py) * 0.42f) - 11.5f);
                        break;
                    case 3: // Danger triangle
                        d = SdTriangle(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, size - 4f), new Vector2(size - 4f, 5f), new Vector2(4f, 5f));
                        break;
                    case 4: // Radar circle
                        d = MathF.Min(MathF.Abs(MathF.Sqrt(px * px + py * py) - 9.5f) - 1.8f, MathF.Sqrt(px * px + py * py) - 3.6f);
                        break;
                    default: // Flag / Compass diamond
                        float pole = SdRoundedBox(px + 5.5f, py, 1.5f, 11f, 0.4f);
                        float flag = SdTriangle(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c - 4.5f, size - 5f), new Vector2(size - 4f, c + 3f), new Vector2(c - 4.5f, c - 3f));
                        d = variant == 5 ? (MathF.Abs(px) + MathF.Abs(py)) - 11f : MathF.Min(pole, flag);
                        break;
                }

                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rim = Mathf.Clamp01(1.3f + d);
                Color col = Color.Lerp(Color.white, new Color(0.08f, 0.05f, 0.02f, 1f), rim * 0.85f);
                col.a = cov;
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite($"SeaChart_Pin_{variant}", size, size, pixels, Vector4.zero);
    }

    private static Sprite BuildSolidPixelSprite()
    {
        var pixels = new Color32[]
        {
            new(255, 255, 255, 255),
            new(255, 255, 255, 255),
            new(255, 255, 255, 255),
            new(255, 255, 255, 255),
        };
        return CreateManagedSprite("SeaChart_SolidPixel", 2, 2, pixels, Vector4.zero);
    }

    private static float SdRoundedBox(float px, float py, float halfW, float halfH, float radius)
    {
        float r = MathF.Min(radius, MathF.Min(halfW, halfH));
        float qx = MathF.Abs(px) - (halfW - r);
        float qy = MathF.Abs(py) - (halfH - r);
        float ox = MathF.Max(qx, 0f);
        float oy = MathF.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(qx, qy), 0f) - r;
    }

    private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private static Sprite CreateManagedSprite(
        string name,
        int width,
        int height,
        Color32[] pixels,
        Vector4 border,
        TextureWrapMode wrapMode = TextureWrapMode.Clamp)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = name + "_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = wrapMode,
            hideFlags = HideFlags.HideAndDontSave,
        };
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            border);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        OwnedAssets.Add(sprite);
        OwnedAssets.Add(tex);
        return sprite;
    }

    public static void ReleaseAll()
    {
        for (int i = 0; i < OwnedAssets.Count; i++)
        {
            if (OwnedAssets[i] != null)
            {
                UnityEngine.Object.Destroy(OwnedAssets[i]);
            }
        }

        OwnedAssets.Clear();
        ParchmentScrollSheet = null;
        CartographicSeaBackdropSprite = null;
        CartographicGridOverlaySprite = null;
        BrassBezelFrame = null;
        MinimapInnerVignetteSprite = null;
        ScrollingNauticalGridSprite = null;
        FovConeSprite = null;
        DriftVectorSprite = null;
        MinimapCircularMask = null;
        WoodInsetPanel = null;
        WoodWellSprite = null;
        WoodButtonSprite = null;
        TerracottaButtonSprite = null;
        ColorSwatchSprite = null;
        TelemetryVignetteSprite = null;
        CompassRoseWatermark = null;
        SolidPixelSprite = null;
        CircleMarkerSprite = null;
        PlayerArrowSprite = null;
        IslandMarkerSprite = null;
        ProceduralWaterSurfaceTexture = null;
        Array.Clear(PinSprites, 0, PinSprites.Length);
    }
}
