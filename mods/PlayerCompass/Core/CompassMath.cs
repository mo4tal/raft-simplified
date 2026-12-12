using System;

namespace RaftSimplified.PlayerCompass.Core;

public enum CompassTickKind : byte
{
    MinorFiveDegree = 0,
    NumericFifteenDegree = 1,
    Intercardinal = 2,
    Cardinal = 3,
    NorthCardinal = 4,
}

public readonly struct CompassCorridorLayout
{
    public CompassCorridorLayout(float safeTapeWidth, float safeScale, float availableCorridorWidth)
    {
        SafeTapeWidth = safeTapeWidth;
        SafeScale = safeScale;
        AvailableCorridorWidth = availableCorridorWidth;
    }

    public float SafeTapeWidth { get; }
    public float SafeScale { get; }
    public float AvailableCorridorWidth { get; }
}

/// <summary>
/// Unity bağımlılığı içermeyen, yüksek hassasiyetli ve sıfır bellek tahsisli pusula matematiği.
/// Raft'ın el pusulası (Handheld_Compass) ile birebir aynı koordinat düzlemini kullanır:
/// +Z = 0° (Kuzey / N), +X = 90° (Doğu / E), -Z = 180° (Güney / S), -X = 270° (Batı / W).
/// </summary>
public static class CompassMath
{
    private const float RadToDeg = 180f / MathF.PI;

    public const float DefaultLeftReservePx = 230f;
    public const float DefaultRightReservePx = 438f;
    public const float VignetteExtraWidthPx = 90f;
    public const float MinSafeTapeWidthPx = 240f;
    public const float MinReadableTapeWidthPx = 340f;

    /// <summary>
    /// Sol üst SeaChart minimap ve sağ üst BarrelLootBoost F8 rozeti / Toast alanı arasında kalan
    /// merkezi güvenli yatay koridora göre pusula şeridi genişliğini hesaplar.
    /// </summary>
    public static float ResolveSafeCompassWidth(
        float requestedWidth,
        float scale,
        float canvasWidth,
        float leftReservedPx = DefaultLeftReservePx,
        float rightReservedPx = DefaultRightReservePx,
        float vignetteExtraPx = VignetteExtraWidthPx)
    {
        return ResolveSafeCompassLayout(
            requestedWidth,
            scale,
            canvasWidth,
            leftReservedPx,
            rightReservedPx,
            vignetteExtraPx).SafeTapeWidth;
    }

    /// <summary>
    /// Tüm en-boy oranlarında (4:3, 16:10, 16:9, 21:9, 32:9) pusula şeridi ve vinyet bandının
    /// yan HUD öğelerine çarpmaması için güvenli genişlik ve gerektiğinde yumuşak ölçek döndürür.
    /// </summary>
    public static CompassCorridorLayout ResolveSafeCompassLayout(
        float requestedWidth,
        float scale,
        float canvasWidth,
        float leftReservedPx = DefaultLeftReservePx,
        float rightReservedPx = DefaultRightReservePx,
        float vignetteExtraPx = VignetteExtraWidthPx)
    {
        float safeReq = IsFinitePositive(requestedWidth) ? Math.Clamp(requestedWidth, 300f, 1200f) : 740f;
        float safeScale = IsFinitePositive(scale) ? Math.Clamp(scale, 0.70f, 1.60f) : 1.0f;
        float safeCanvasW = IsFinitePositive(canvasWidth) ? Math.Max(640f, canvasWidth) : 1920f;
        float safeVignette = !float.IsNaN(vignetteExtraPx) && !float.IsInfinity(vignetteExtraPx)
            ? Math.Max(0f, vignetteExtraPx)
            : VignetteExtraWidthPx;

        float maxSideBudget = safeCanvasW * 0.42f;
        float safeLeft = !float.IsNaN(leftReservedPx) && !float.IsInfinity(leftReservedPx)
            ? Math.Clamp(leftReservedPx, 0f, maxSideBudget)
            : Math.Min(DefaultLeftReservePx, maxSideBudget);
        float safeRight = !float.IsNaN(rightReservedPx) && !float.IsInfinity(rightReservedPx)
            ? Math.Clamp(rightReservedPx, 0f, maxSideBudget)
            : Math.Min(DefaultRightReservePx, maxSideBudget);

        // Pusula tam yatay merkezde (0.5) olduğu için her iki taraftaki en dar boşluk koridoru belirler
        float halfCanvas = safeCanvasW * 0.5f;
        float safeHalfCorridor = Math.Max(140f, halfCanvas - Math.Max(safeLeft, safeRight));
        float fullCorridorWidth = safeHalfCorridor * 2f;

        float effectiveScale = safeScale;
        float maxTapeAtScale = (fullCorridorWidth / effectiveScale) - safeVignette;

        if (maxTapeAtScale < MinReadableTapeWidthPx && effectiveScale > 0.70f)
        {
            float neededScale = fullCorridorWidth / (MinReadableTapeWidthPx + safeVignette);
            effectiveScale = Math.Clamp(neededScale, 0.70f, safeScale);
            maxTapeAtScale = (fullCorridorWidth / effectiveScale) - safeVignette;
        }

        float safeBudget = Math.Max(MinSafeTapeWidthPx, maxTapeAtScale);
        float safeWidth = MathF.Min(safeReq, safeBudget);
        return new CompassCorridorLayout(safeWidth, effectiveScale, fullCorridorWidth);
    }

    private static bool IsFinitePositive(float v) => !float.IsNaN(v) && !float.IsInfinity(v) && v > 0f;

    /// <summary>
    /// Herhangi bir açıyı (-10800..+10800, negatif sıfır, 360, NaN/Inf dahil) güvenli biçimde [0, 360) aralığına sarar.
    /// </summary>
    public static float NormalizeAngle360(float angleDegrees)
    {
        if (float.IsNaN(angleDegrees) || float.IsInfinity(angleDegrees))
        {
            return 0f;
        }

        float wrapped = angleDegrees % 360f;
        if (wrapped < 0f)
        {
            wrapped += 360f;
        }

        // -1e-7f + 360f gibi kayan nokta sınırlarında tam 360.0f oluşmasını önle
        if (wrapped >= 360f || wrapped < 0f)
        {
            wrapped = 0f;
        }

        return wrapped;
    }

    /// <summary>
    /// Mevcut bakış açısından hedef kerterize en kısa işaretli açı farkını [-180, +180] aralığında hesaplar.
    /// Pozitif değer hedefin saat yönünde (pusula şeridinin sağında), negatif değer solunda olduğunu belirtir.
    /// </summary>
    public static float ShortestSignedDeltaDegrees(float currentHeadingDegrees, float targetBearingDegrees)
    {
        if (float.IsNaN(currentHeadingDegrees) || float.IsInfinity(currentHeadingDegrees) ||
            float.IsNaN(targetBearingDegrees) || float.IsInfinity(targetBearingDegrees))
        {
            return 0f;
        }

        float current = NormalizeAngle360(currentHeadingDegrees);
        float target = NormalizeAngle360(targetBearingDegrees);
        float delta = target - current;

        if (delta > 180f)
        {
            delta -= 360f;
        }
        else if (delta < -180f)
        {
            delta += 360f;
        }

        return delta;
    }

    /// <summary>
    /// Açıyı 0..359 tam sayı gösterim kovasına yuvarlar (örn. 359.6° -> 0, 170.2° -> 170).
    /// </summary>
    public static int HeadingToDisplayBucket(float headingDegrees)
    {
        float normalized = NormalizeAngle360(headingDegrees);
        int rounded = (int)MathF.Round(normalized, MidpointRounding.AwayFromZero);
        if (rounded >= 360 || rounded < 0)
        {
            return 0;
        }

        return rounded;
    }

    /// <summary>
    /// Kamera forward ve up vektörlerinden dikey bakış (tam yukarı -90° / tam aşağı +90° pitch)
    /// kilitlenmesine (gimbal flip) uğramayan yatay pusula açısını [0, 360) aralığında hesaplar.
    /// </summary>
    public static float ComputeHeadingFromVectors(
        float forwardX,
        float forwardY,
        float forwardZ,
        float upX = 0f,
        float upZ = 1f)
    {
        if (float.IsNaN(forwardX) || float.IsNaN(forwardY) || float.IsNaN(forwardZ))
        {
            return 0f;
        }

        float horizSq = (forwardX * forwardX) + (forwardZ * forwardZ);
        float dx;
        float dz;

        if (horizSq >= 1e-5f)
        {
            dx = forwardX;
            dz = forwardZ;
        }
        else
        {
            // Oyuncu tam aşağı (+up ileri bakar) veya tam yukarı (-up ileri bakar) bakıyorsa:
            float sign = forwardY >= 0f ? -1f : 1f;
            dx = upX * sign;
            dz = upZ * sign;
            if ((dx * dx) + (dz * dz) < 1e-7f)
            {
                return 0f;
            }
        }

        float rawDegrees = MathF.Atan2(dx, dz) * RadToDeg;
        return NormalizeAngle360(rawDegrees);
    }

    /// <summary>
    /// Gözlemci konumundan hedef dünya konumuna XZ yatay düzlemindeki kerterizi [0, 360) hesaplar.
    /// </summary>
    public static float ComputeWorldBearingDegrees(
        float observerX,
        float observerZ,
        float targetX,
        float targetZ)
    {
        float dx = targetX - observerX;
        float dz = targetZ - observerZ;
        if (float.IsNaN(dx) || float.IsNaN(dz) || ((dx * dx) + (dz * dz) < 1e-6f))
        {
            return 0f;
        }

        return NormalizeAngle360(MathF.Atan2(dx, dz) * RadToDeg);
    }

    /// <summary>
    /// 3B Öklid mesafesini metre cinsinden hesaplar.
    /// </summary>
    public static float ComputeDistanceMeters(
        float ox,
        float oy,
        float oz,
        float tx,
        float ty,
        float tz)
    {
        float dx = tx - ox;
        float dy = ty - oy;
        float dz = tz - oz;
        float sq = (dx * dx) + (dy * dy) + (dz * dz);
        if (float.IsNaN(sq) || float.IsInfinity(sq) || sq <= 0f)
        {
            return 0f;
        }

        return MathF.Sqrt(sq);
    }

    /// <summary>
    /// Pusula şeridinin sol ve sağ uçlarına yaklaşan çizgi/etiketlerin yumuşakça sönümlenmesi için
    /// Hermite smoothstep pencere eğrisi uygular.
    /// normalizedOffset = |delta| / halfVisibleSpan (0 = tam merkez, 1 = şerit sınırı).
    /// </summary>
    public static float ComputeEdgeAlpha(float normalizedAbsOffset, float fadeStartNormalized = 0.66f)
    {
        if (float.IsNaN(normalizedAbsOffset))
        {
            return 0f;
        }

        float absOffset = MathF.Abs(normalizedAbsOffset);
        if (absOffset >= 1f)
        {
            return 0f;
        }

        float clampedStart = Math.Clamp(fadeStartNormalized, 0.05f, 0.95f);
        if (absOffset <= clampedStart)
        {
            return 1f;
        }

        float t = (absOffset - clampedStart) / (1f - clampedStart);
        // Hermite C1 sürekli smoothstep: 1 - (3t^2 - 2t^3)
        float smooth = t * t * (3f - (2f * t));
        return Math.Clamp(1f - smooth, 0f, 1f);
    }

    /// <summary>
    /// İşaretli açı farkını [-halfTapeWidthPx, +halfTapeWidthPx] piksel eksenine eşler.
    /// </summary>
    public static float MapDeltaToTapeX(
        float signedDeltaDegrees,
        float halfVisibleSpanDegrees,
        float halfTapeWidthPx,
        bool clampToEdges,
        out bool isClamped)
    {
        float safeHalfSpan = MathF.Max(10f, halfVisibleSpanDegrees);
        float safeHalfWidth = MathF.Max(10f, halfTapeWidthPx);
        float normalized = signedDeltaDegrees / safeHalfSpan;

        if (MathF.Abs(normalized) > 1f)
        {
            if (clampToEdges)
            {
                isClamped = true;
                return normalized < 0f ? -safeHalfWidth : safeHalfWidth;
            }

            isClamped = false;
            return normalized * safeHalfWidth;
        }

        isClamped = false;
        return normalized * safeHalfWidth;
    }

    public static CompassTickKind ClassifyTickKind(int degree)
    {
        int norm = ((degree % 360) + 360) % 360;
        if (norm == 0)
        {
            return CompassTickKind.NorthCardinal;
        }

        if (norm % 90 == 0)
        {
            return CompassTickKind.Cardinal;
        }

        if (norm % 45 == 0)
        {
            return CompassTickKind.Intercardinal;
        }

        if (norm % 15 == 0)
        {
            return CompassTickKind.NumericFifteenDegree;
        }

        return CompassTickKind.MinorFiveDegree;
    }

    /// <summary>
    /// Baygın (isDowned) veya kritik (isCritical) co-op arkadaşları için nabız yapan kırmızı-kehribar renk üretir.
    /// </summary>
    public static void EvaluateEmergencyPulseColor(
        float unscaledTimeSeconds,
        bool isDowned,
        bool isCritical,
        out byte r,
        out byte g,
        out byte b,
        out float alphaScale)
    {
        if (!isDowned && !isCritical)
        {
            r = 250;
            g = 245;
            b = 233;
            alphaScale = 1f;
            return;
        }

        float safeTime = float.IsNaN(unscaledTimeSeconds) || float.IsInfinity(unscaledTimeSeconds)
            ? 0f
            : unscaledTimeSeconds;

        float freq = isDowned ? 4.8f : 3.0f;
        float phase = 0.5f + (0.5f * MathF.Sin(safeTime * freq));

        float r0 = isDowned ? 236f : 226f;
        float g0 = isDowned ? 54f : 86f;
        float b0 = isDowned ? 44f : 52f;

        float r1 = 250f;
        float g1 = isDowned ? 174f : 192f;
        float b1 = isDowned ? 52f : 68f;

        r = (byte)Math.Clamp((int)MathF.Round(r0 + ((r1 - r0) * phase)), 0, 255);
        g = (byte)Math.Clamp((int)MathF.Round(g0 + ((g1 - g0) * phase)), 0, 255);
        b = (byte)Math.Clamp((int)MathF.Round(b0 + ((b1 - b0) * phase)), 0, 255);
        alphaScale = (isDowned ? 0.86f : 0.88f) + ((isDowned ? 0.14f : 0.12f) * phase);
    }

    /// <summary>
    /// Acil durum co-op arkadaşı etiketi üretir (yalnızca önbellek dolumunda çağrılmalıdır).
    /// </summary>
    public static string FormatEmergencyPlayerLabel(string? playerName, bool supportsWarningGlyph = true)
    {
        string clean = string.IsNullOrWhiteSpace(playerName) ? "Arkadaş" : playerName.Trim();
        return supportsWarningGlyph ? string.Concat("⚠ ", clean) : string.Concat("[!] ", clean);
    }

    /// <summary>
    /// CrewStatusHud kurulu değilken uzak oyuncunun vanilla baygınlık/kritik durumunu güvenli biçimde hesaplar.
    /// Raft pasif HP yenilenmesini uzak istemcilere senkronlamadığı için hayattaki (!vanillaDead) oyuncunun
    /// bayat &lt;= 0 HP değeri asla baygın veya kritik sayılmaz.
    /// </summary>
    public static void EvaluateVanillaRemotePlayerEmergency(
        bool vanillaDead,
        float vanillaHealthNormalized,
        float criticalThreshold,
        out float hpNormalized,
        out bool isDowned,
        out bool isCritical)
    {
        float safeHp = float.IsNaN(vanillaHealthNormalized) || float.IsInfinity(vanillaHealthNormalized)
            ? (vanillaDead ? 0f : 1f)
            : Math.Clamp(vanillaHealthNormalized, 0f, 1f);

        isDowned = vanillaDead;
        if (vanillaDead)
        {
            hpNormalized = 0f;
            isCritical = false;
            return;
        }

        if (safeHp <= 0f)
        {
            hpNormalized = 1f;
            isCritical = false;
            return;
        }

        hpNormalized = safeHp;
        isCritical = safeHp <= criticalThreshold;
    }
}
