using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// Denizci Parşömen Haritası ve Yarı-3D HUD Minimap için 9-dilimli yıpranmış parşömen kağıdı,
/// pirinç perçinli çerçeve, ahşap rulo başlıkları, pusula gülü filigranı, rüzgar oku,
/// çapa/yelken ikonları ve 64x64 envanter/üretim ikonu üreten ve çıkışta serbest bırakan varlık deposu.
/// </summary>
internal static class ParchmentProceduralArt
{
    private static readonly List<UnityEngine.Object> OwnedAssets = new(32);

    public static Sprite? ParchmentScrollSheet { get; private set; }
    public static Sprite? BrassBezelFrame { get; private set; }
    public static Sprite? MinimapCircularMask { get; private set; }
    public static Sprite? WoodInsetPanel { get; private set; }
    public static Sprite? WoodButtonSprite { get; private set; }
    public static Sprite? CompassRoseWatermark { get; private set; }
    public static Sprite? SolidPixelSprite { get; private set; }
    public static Sprite? CircleMarkerSprite { get; private set; }
    public static Sprite? PlayerArrowSprite { get; private set; }
    public static Sprite? IslandMarkerSprite { get; private set; }
    public static Sprite?[] PinSprites { get; } = new Sprite?[6];

    public static void EnsureInitialized()
    {
        if (ParchmentScrollSheet != null)
        {
            return;
        }

        ParchmentScrollSheet = BuildParchmentSheetSprite();
        BrassBezelFrame = BuildBrassBezelSprite();
        MinimapCircularMask = BuildCircleMaskSprite(128);
        WoodInsetPanel = BuildRoundedPanelSprite("SeaChart_WoodInset", 32, 6f, new Color32(34, 24, 17, 232), new Color32(23, 16, 11, 240), new Color32(158, 125, 76, 195));
        WoodButtonSprite = BuildRoundedPanelSprite("SeaChart_WoodBtn", 28, 5f, new Color32(74, 54, 34, 245), new Color32(48, 35, 22, 245), new Color32(194, 156, 98, 210));
        CompassRoseWatermark = BuildCompassRoseSprite(128);
        SolidPixelSprite = BuildSolidPixelSprite();
        CircleMarkerSprite = BuildCircleMaskSprite(32);
        PlayerArrowSprite = BuildPlayerArrowSprite(32);
        IslandMarkerSprite = BuildIslandContourSprite(48);

        for (int i = 0; i < 6; i++)
        {
            PinSprites[i] = BuildPinGlyphSprite(i, 36);
        }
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
                    // Harita üzerinde mavi deniz ve kırmızı X/pin işareti
                    float sea = SdRoundedBox(px, py, 14f, 12f, 2f);
                    if (sea < 0f)
                    {
                        col = Color.Lerp(col, new Color(0.24f, 0.52f, 0.60f, 1f), 0.35f);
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

                // Hafif dalgalı yıpranmış parşömen kenarı
                float edgeWave = Mathf.Sin(x * 0.42f) * 0.6f + Mathf.Cos(y * 0.37f) * 0.6f;
                float d = SdRoundedBox(px, py, halfW - 3.0f, halfH - 3.0f, 9f) + edgeWave * 0.35f;
                float cov = Mathf.Clamp01(0.6f - d);
                if (cov <= 0.002f)
                {
                    pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // Sıcak parşömen kağıdı + denizci haritası kartografik yaşlandırma gradyanı
                float radial = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.72f);
                float grain = (Mathf.Sin(x * 0.65f + y * 0.21f) * 0.015f) + (Mathf.Cos(y * 0.53f) * 0.010f);
                Color center = new(0.89f + grain, 0.81f + grain, 0.64f + grain * 0.8f, 0.985f);
                Color agedEdge = new(0.66f, 0.52f, 0.34f, 0.99f);
                Color col = Color.Lerp(center, agedEdge, radial * radial);

                // İnce iç mürekkep çerçeve çizgisi
                float innerLine = Mathf.Abs((-d) - 5.2f);
                if (innerLine < 0.8f)
                {
                    col = Color.Lerp(col, new Color(0.28f, 0.19f, 0.11f, 1f), (1f - innerLine / 0.8f) * 0.65f);
                }

                float outerRim = Mathf.Clamp01(1.6f + d);
                col = Color.Lerp(col, new Color(0.14f, 0.09f, 0.05f, 1f), outerRim * 0.90f);
                col.a *= cov;
                pixels[y * w + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_ParchmentSheet", w, h, pixels, new Vector4(22f, 22f, 22f, 22f));
    }

    private static Sprite BuildBrassBezelSprite()
    {
        const int size = 128;
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        float outerR = c - 2f;
        float innerR = c - 10.5f;

        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            float v = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float r = MathF.Sqrt(px * px + py * py);
                if (r > outerR + 0.8f || r < innerR - 0.8f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float covOuter = Mathf.Clamp01(outerR + 0.5f - r);
                float covInner = Mathf.Clamp01(r - (innerR - 0.5f));
                float cov = Mathf.Min(covOuter, covInner);

                float midRing = 1f - Mathf.Clamp01(MathF.Abs(r - ((outerR + innerR) * 0.5f)) / 4.2f);
                Color brassDark = new(0.28f, 0.20f, 0.11f, 1f);
                Color brassLight = new(0.84f, 0.66f, 0.34f, 1f);
                Color col = Color.Lerp(brassDark, brassLight, midRing * (0.68f + 0.32f * v));

                // 4 ana yön perçin vurgusu
                if (MathF.Abs(px) < 2.2f || MathF.Abs(py) < 2.2f)
                {
                    float distToMid = MathF.Abs(r - ((outerR + innerR) * 0.5f));
                    if (distToMid < 1.9f)
                    {
                        col = Color.Lerp(col, new Color(0.98f, 0.88f, 0.56f, 1f), 0.72f);
                    }
                }

                col.a = cov * 0.96f;
                pixels[y * size + x] = col;
            }
        }

        return CreateManagedSprite("SeaChart_BrassBezel", size, size, pixels, Vector4.zero);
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

    private static Sprite BuildRoundedPanelSprite(string name, int size, float radius, Color32 fillTop, Color32 fillBottom, Color32 border)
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
                Color col = Color.Lerp(fill, border, rim);
                col.a *= cov;
                pixels[y * size + x] = col;
            }
        }

        int s = Mathf.CeilToInt(radius + 2f);
        return CreateManagedSprite(name, size, size, pixels, new Vector4(s, s, s, s));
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
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(cov * 115f), 0, 255);
                pixels[y * size + x] = new Color32(62, 42, 24, a);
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
                Color col = Color.Lerp(new Color(0.78f, 0.68f, 0.45f, 1f), new Color(0.36f, 0.58f, 0.34f, 1f), inner);
                float rim = Mathf.Clamp01(1.3f + d);
                col = Color.Lerp(col, new Color(0.18f, 0.13f, 0.08f, 1f), rim * 0.85f);
                col.a = cov * 0.92f;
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

    private static Sprite CreateManagedSprite(string name, int width, int height, Color32[] pixels, Vector4 border)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = name + "_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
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
        BrassBezelFrame = null;
        MinimapCircularMask = null;
        WoodInsetPanel = null;
        WoodButtonSprite = null;
        CompassRoseWatermark = null;
        SolidPixelSprite = null;
        CircleMarkerSprite = null;
        PlayerArrowSprite = null;
        IslandMarkerSprite = null;
        Array.Clear(PinSprites, 0, PinSprites.Length);
    }
}
