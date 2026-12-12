using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaftSimplified.PlayerCompass.Runtime;

/// <summary>
/// Pusula arka plan vinyet şeridi, merkez aşağı ok (▼), 5° ara kadran çizgisi ve
/// hedef işaretçileri (oyuncu ▲, Sal ◆, Radar ◉) için başlangıçta yalnızca bir kez üretilen,
/// kenar yumuşatmalı (anti-aliased) prosedürel Sprite önbelleği.
/// </summary>
internal static class CompassProceduralSprites
{
    private static readonly List<UnityEngine.Object> OwnedAssets = new(16);

    public static Sprite? VignetteStrip { get; private set; }
    public static Sprite? DownwardPointer { get; private set; }
    public static Sprite? MinorTick { get; private set; }
    public static Sprite? PlayerChevron { get; private set; }
    public static Sprite? RaftDiamond { get; private set; }
    public static Sprite? RadarRing { get; private set; }
    public static Sprite? PinFlag { get; private set; }
    public static Sprite? PinAnchor { get; private set; }
    public static Sprite? PinWarning { get; private set; }
    public static Sprite? PinStar { get; private set; }

    public static void EnsureInitialized()
    {
        if (DownwardPointer != null)
        {
            return;
        }

        VignetteStrip = BuildVignetteStripSprite();
        DownwardPointer = BuildDownwardTriangleSprite();
        MinorTick = BuildRoundedBarSprite(width: 8, height: 16, barHalfWidth: 1.15f, barHalfHeight: 5.5f);
        PlayerChevron = BuildUpwardTriangleSprite(width: 20, height: 16);
        RaftDiamond = BuildDiamondSprite(size: 20);
        RadarRing = BuildRadarTargetSprite(size: 20);
        PinFlag = BuildPinFlagSprite(size: 20);
        PinAnchor = BuildPinAnchorSprite(size: 20);
        PinWarning = BuildPinWarningSprite(size: 20);
        PinStar = BuildPinStarSprite(size: 20);
    }

    public static Sprite? GetCustomPinSprite(byte iconVariant)
    {
        return iconVariant switch
        {
            1 => PinAnchor ?? RaftDiamond,
            2 => PinStar ?? RaftDiamond,
            3 => PinWarning ?? PlayerChevron,
            4 => RadarRing,
            _ => PinFlag ?? RaftDiamond,
        };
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
        VignetteStrip = null;
        DownwardPointer = null;
        MinorTick = null;
        PlayerChevron = null;
        RaftDiamond = null;
        RadarRing = null;
        PinFlag = null;
        PinAnchor = null;
        PinWarning = null;
        PinStar = null;
    }

    private static Sprite BuildVignetteStripSprite()
    {
        const int w = 256;
        const int h = 48;
        var pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = ((y + 0.5f) / h * 2f) - 1f; // -1..+1
            float ay = 1f - SmoothStep(0.15f, 1.0f, MathF.Abs(ny));

            // Alt hizada ince, çok hafif sıcak parşömen ufuk çizgisi vurgusu
            bool isHorizonAccent = y == 8;

            for (int x = 0; x < w; x++)
            {
                float nx = ((x + 0.5f) / w * 2f) - 1f; // -1..+1
                float ax = 1f - SmoothStep(0.32f, 1.0f, MathF.Abs(nx));
                float alpha = ax * ay;

                if (isHorizonAccent)
                {
                    // Koyu ahşap gövde üzerine çok hafif sıcak çizgi dokunuşu
                    float lineAlpha = Math.Clamp((alpha * 0.85f) + (ax * 0.14f), 0f, 1f);
                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(26f, 84f, ax * 0.35f));
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(21f, 68f, ax * 0.35f));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(15f, 46f, ax * 0.35f));
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(lineAlpha * 112f), 0, 255);
                    pixels[(y * w) + x] = new Color32(r, g, b, a);
                }
                else
                {
                    // Sıcak koyu sal ahşabı / kömür tonu (#1A150F), kenarlarda tamamen sıfıra erir
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 96f), 0, 255);
                    pixels[(y * w) + x] = new Color32(24, 19, 14, a);
                }
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassVignette", w, h, pixels);
    }

    /// <summary>
    /// Referans görseldeki derece sayısının ("170") hemen altında yer alan keskin, pürüzsüz aşağı üçgen (▼).
    /// </summary>
    private static Sprite BuildDownwardTriangleSprite()
    {
        const int w = 32;
        const int h = 24;
        var pixels = new Color32[w * h];

        // Üst taban sol/sağ ve alt tepe noktası (piksel uzayında y=0 alt, y=h-1 üst)
        var a = new Vector2(4.5f, h - 3.5f);
        var b = new Vector2(w - 4.5f, h - 3.5f);
        var c = new Vector2(w * 0.5f, 3.5f);

        var shadowOffset = new Vector2(0.8f, -1.0f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float distMain = SignedDistanceTriangle(p, a, b, c);
                float mainAlpha = Mathf.Clamp01(0.5f - (distMain * 0.95f));

                float distShadow = SignedDistanceTriangle(p - shadowOffset, a, b, c);
                float shadowAlpha = Mathf.Clamp01(0.5f - (distShadow * 0.65f)) * 0.58f;

                float outA = mainAlpha + (shadowAlpha * (1f - mainAlpha));
                if (outA <= 0.004f)
                {
                    pixels[(y * w) + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float invA = 1f / outA;
                float r = (mainAlpha * 1f) * invA;
                float g = (mainAlpha * 1f) * invA;
                float bl = (mainAlpha * 1f) * invA;
                pixels[(y * w) + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(bl * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassPointer", w, h, pixels);
    }

    private static Sprite BuildUpwardTriangleSprite(int width, int height)
    {
        var pixels = new Color32[width * height];
        var a = new Vector2(width * 0.5f, height - 2.5f);
        var b = new Vector2(width - 3.0f, 3.0f);
        var c = new Vector2(3.0f, 3.0f);
        var shadowOffset = new Vector2(0.7f, -0.8f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float dMain = SignedDistanceTriangle(p, a, b, c);
                float mainA = Mathf.Clamp01(0.5f - dMain);
                float dSh = SignedDistanceTriangle(p - shadowOffset, a, b, c);
                float shA = Mathf.Clamp01(0.5f - (dSh * 0.7f)) * 0.55f;
                pixels[(y * width) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassChevron", width, height, pixels);
    }

    private static Sprite BuildDiamondSprite(int size)
    {
        var pixels = new Color32[size * size];
        float cx = size * 0.5f;
        float cy = size * 0.5f;
        float radius = (size * 0.5f) - 3.2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - cx;
                float py = (y + 0.5f) - cy;
                float l1 = (MathF.Abs(px) + MathF.Abs(py)) - radius;
                float mainA = Mathf.Clamp01(0.5f - (l1 * 0.9f));

                float l1Sh = (MathF.Abs(px - 0.7f) + MathF.Abs(py + 0.8f)) - radius;
                float shA = Mathf.Clamp01(0.5f - (l1Sh * 0.65f)) * 0.55f;
                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassDiamond", size, size, pixels);
    }

    private static Sprite BuildRadarTargetSprite(int size)
    {
        var pixels = new Color32[size * size];
        float cx = size * 0.5f;
        float cy = size * 0.5f;
        float outerR = (size * 0.5f) - 3.2f;
        const float ringHalfThickness = 1.05f;
        const float coreR = 2.2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - cx;
                float py = (y + 0.5f) - cy;
                float r = MathF.Sqrt((px * px) + (py * py));
                float ringDist = MathF.Abs(r - outerR) - ringHalfThickness;
                float coreDist = r - coreR;
                float d = MathF.Min(ringDist, coreDist);
                float mainA = Mathf.Clamp01(0.5f - d);

                float pxS = px - 0.7f;
                float pyS = py + 0.8f;
                float rS = MathF.Sqrt((pxS * pxS) + (pyS * pyS));
                float dS = MathF.Min(MathF.Abs(rS - outerR) - ringHalfThickness, rS - coreR);
                float shA = Mathf.Clamp01(0.5f - (dS * 0.7f)) * 0.52f;

                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassRadarPip", size, size, pixels);
    }

    private static Sprite BuildRoundedBarSprite(int width, int height, float barHalfWidth, float barHalfHeight)
    {
        var pixels = new Color32[width * height];
        float cx = width * 0.5f;
        float cy = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Max(MathF.Abs((x + 0.5f) - cx) - barHalfWidth, 0f);
                float dy = MathF.Max(MathF.Abs((y + 0.5f) - cy) - barHalfHeight, 0f);
                float dist = MathF.Sqrt((dx * dx) + (dy * dy)) - 0.45f;
                float mainA = Mathf.Clamp01(0.5f - dist);

                float dxS = MathF.Max(MathF.Abs((x + 0.5f) - (cx + 0.6f)) - barHalfWidth, 0f);
                float dyS = MathF.Max(MathF.Abs((y + 0.5f) - (cy - 0.7f)) - barHalfHeight, 0f);
                float distS = MathF.Sqrt((dxS * dxS) + (dyS * dyS)) - 0.45f;
                float shA = Mathf.Clamp01(0.5f - (distS * 0.75f)) * 0.50f;

                pixels[(y * width) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassMinorTick", width, height, pixels);
    }

    private static Color32 ComposeWhiteOverShadow(float mainAlpha, float shadowAlpha)
    {
        float outA = mainAlpha + (shadowAlpha * (1f - mainAlpha));
        if (outA <= 0.004f)
        {
            return new Color32(0, 0, 0, 0);
        }

        byte rgb = (byte)Mathf.Clamp(Mathf.RoundToInt((mainAlpha / outA) * 255f), 0, 255);
        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255);
        return new Color32(rgb, rgb, rgb, a);
    }

    private static float SignedDistanceTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0;
        Vector2 e1 = p2 - p1;
        Vector2 e2 = p0 - p2;

        Vector2 v0 = p - p0;
        Vector2 v1 = p - p1;
        Vector2 v2 = p - p2;

        Vector2 pq0 = v0 - (e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0)));
        Vector2 pq1 = v1 - (e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1)));
        Vector2 pq2 = v2 - (e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2)));

        float s = Mathf.Sign((e0.x * e2.y) - (e0.y * e2.x));
        Vector2 d = Vector2.Min(
            Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * ((v0.x * e0.y) - (v0.y * e0.x))),
                new Vector2(Vector2.Dot(pq1, pq1), s * ((v1.x * e1.y) - (v1.y * e1.x)))),
            new Vector2(Vector2.Dot(pq2, pq2), s * ((v2.x * e2.y) - (v2.y * e2.x))));

        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - (2f * t));
    }

    private static Sprite CreateManagedSprite(string name, int width, int height, Color32[] pixels)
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

        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit: 100f);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;

        OwnedAssets.Add(sprite);
        OwnedAssets.Add(tex);
        return sprite;
    }

    private static Sprite BuildPinFlagSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float pole = SdBox(px + 3.2f, py, 1.0f, 6.5f);
                float pennant = SignedDistanceTriangle(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c - 2.5f, c + 6.5f), new Vector2(c + 6.5f, c + 2.5f), new Vector2(c - 2.5f, c - 1.5f));
                float d = MathF.Min(pole, pennant);
                float mainA = Mathf.Clamp01(0.5f - d);

                float poleSh = SdBox(px + 2.5f, py + 0.8f, 1.0f, 6.5f);
                float penSh = SignedDistanceTriangle(new Vector2(x - 0.2f, y + 1.3f), new Vector2(c - 2.5f, c + 6.5f), new Vector2(c + 6.5f, c + 2.5f), new Vector2(c - 2.5f, c - 1.5f));
                float shA = Mathf.Clamp01(0.5f - (MathF.Min(poleSh, penSh) * 0.7f)) * 0.52f;
                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassPinFlag", size, size, pixels);
    }

    private static Sprite BuildPinAnchorSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float shaft = SdBox(px, py, 1.1f, 5.8f);
                float bar = SdBox(px, py - 2.8f, 3.8f, 1.0f);
                float fluke = MathF.Abs(MathF.Sqrt(px * px + (py + 1.2f) * (py + 1.2f)) - 5.2f) - 1.1f;
                if (py > -1.0f) fluke = 10f;
                float d = MathF.Min(shaft, MathF.Min(bar, fluke));
                float mainA = Mathf.Clamp01(0.5f - d);
                float shA = Mathf.Clamp01(0.5f - (d + 0.7f)) * 0.45f;
                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassPinAnchor", size, size, pixels);
    }

    private static Sprite BuildPinWarningSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float dTri = SignedDistanceTriangle(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c + 6.8f), new Vector2(c + 6.8f, c - 5.2f), new Vector2(c - 6.8f, c - 5.2f));
                float innerHole = SdBox(px, py - 0.8f, 0.85f, 2.2f);
                float dotHole = MathF.Sqrt(px * px + (py + 3.2f) * (py + 3.2f)) - 1.05f;
                float d = MathF.Max(dTri, -MathF.Min(innerHole, dotHole));
                float mainA = Mathf.Clamp01(0.5f - d);
                float shA = Mathf.Clamp01(0.5f - (dTri + 0.7f)) * 0.48f;
                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassPinWarning", size, size, pixels);
    }

    private static Sprite BuildPinStarSprite(int size)
    {
        var pixels = new Color32[size * size];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) - c;
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - c;
                float ax = MathF.Abs(px);
                float ay = MathF.Abs(py);
                float d = MathF.Min((ax * 0.35f + ay) - 6.8f, (ax + ay * 0.35f) - 6.8f);
                float mainA = Mathf.Clamp01(0.5f - d);
                float shA = Mathf.Clamp01(0.5f - (d + 0.7f)) * 0.48f;
                pixels[(y * size) + x] = ComposeWhiteOverShadow(mainA, shA);
            }
        }

        return CreateManagedSprite("RaftSimplified_CompassPinStar", size, size, pixels);
    }

    private static float SdBox(float px, float py, float halfW, float halfH)
    {
        float dx = MathF.Max(MathF.Abs(px) - halfW, 0f);
        float dy = MathF.Max(MathF.Abs(py) - halfH, 0f);
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }
}
