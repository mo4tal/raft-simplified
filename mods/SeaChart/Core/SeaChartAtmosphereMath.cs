using System;
using System.Globalization;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Saf C# (Unity bağımsız) RGB deniz rengi çıktısı.
/// </summary>
public readonly struct SeaColorRgb
{
    public SeaColorRgb(float r, float g, float b)
    {
        R = Math.Clamp(r, 0f, 1f);
        G = Math.Clamp(g, 0f, 1f);
        B = Math.Clamp(b, 0f, 1f);
    }

    public float R { get; }
    public float G { get; }
    public float B { get; }
}

/// <summary>
/// Günün saatine göre deniz paleti, 0..1 kesintisiz UV kaydırma, sal sürüklenme vektörü,
/// telemetri biçimlendirme ve acil durum nabız rengi için saf C# (0 B/frame) yardımcıları.
/// </summary>
public static class SeaChartAtmosphereMath
{
    private readonly struct SeaColorKeyframe
    {
        public readonly float Hour;
        public readonly float R;
        public readonly float G;
        public readonly float B;

        public SeaColorKeyframe(float hour, float r, float g, float b)
        {
            Hour = hour;
            R = r;
            G = g;
            B = b;
        }
    }

    // 24 saatlik döngü boyunca kesintisiz (0 == 24) şafak/gündüz/günbatımı/gece deniz paleti
    private static readonly SeaColorKeyframe[] SeaKeyframes =
    {
        new(0.00f, 0.055f, 0.115f, 0.185f),  // Gece yarısı (derin lacivert-arduvaz)
        new(5.00f, 0.065f, 0.132f, 0.205f),  // Tan öncesi
        new(6.50f, 0.168f, 0.236f, 0.286f),  // Şafak (sıcak gül-turkuaz)
        new(9.00f, 0.115f, 0.275f, 0.340f),  // Sabah (berrak camgöbeği-okyanus)
        new(13.00f, 0.105f, 0.265f, 0.325f), // Öğle (güneşli derin deniz)
        new(17.50f, 0.115f, 0.245f, 0.300f), // İkindi
        new(19.00f, 0.188f, 0.214f, 0.264f), // Günbatımı (kehribar-arduvaz)
        new(20.75f, 0.085f, 0.155f, 0.225f), // Alacakaranlık
        new(24.00f, 0.055f, 0.115f, 0.185f), // Gece yarısı kapanış
    };

    /// <summary>
    /// Saat değerini güvenli biçimde [0, 24) aralığına sarar; NaN/Infinity için öğle (12.0) döndürür.
    /// </summary>
    public static float WrapHour24(float hourOfDay)
    {
        if (float.IsNaN(hourOfDay) || float.IsInfinity(hourOfDay))
        {
            return 12f;
        }

        float wrapped = hourOfDay % 24f;
        if (wrapped < 0f)
        {
            wrapped += 24f;
        }

        return wrapped >= 24f || wrapped < 0f ? 0f : wrapped;
    }

    /// <summary>
    /// Günün saatine göre (0..24) C1 sürekli smoothstep enterpolasyonuyla deniz arka plan rengini hesaplar.
    /// </summary>
    public static SeaColorRgb EvaluateSeaColor(float hourOfDay)
    {
        float h = WrapHour24(hourOfDay);

        for (int i = 0; i < SeaKeyframes.Length - 1; i++)
        {
            SeaColorKeyframe a = SeaKeyframes[i];
            SeaColorKeyframe b = SeaKeyframes[i + 1];
            if (h <= b.Hour || i == SeaKeyframes.Length - 2)
            {
                float span = MathF.Max(0.001f, b.Hour - a.Hour);
                float t = Math.Clamp((h - a.Hour) / span, 0f, 1f);
                float smooth = t * t * (3f - (2f * t));
                return new SeaColorRgb(
                    a.R + ((b.R - a.R) * smooth),
                    a.G + ((b.G - a.G) * smooth),
                    a.B + ((b.B - a.B) * smooth));
            }
        }

        return new SeaColorRgb(0.105f, 0.265f, 0.325f);
    }

    /// <summary>
    /// Herhangi bir UV koordinatını kesintisiz [0, 1) aralığına sarar (NaN/Infinity/negatif güvenli).
    /// </summary>
    public static float WrapUv01(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return 0f;
        }

        double frac = value - Math.Floor(value);
        if (frac < 0.0)
        {
            frac += 1.0;
        }

        float result = (float)frac;
        return result >= 1f || result < 0f ? 0f : result;
    }

    /// <summary>
    /// Float UV koordinatını kesintisiz [0, 1) aralığına sarar.
    /// </summary>
    public static float WrapUv01(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value) ? 0f : WrapUv01((double)value);
    }

    /// <summary>
    /// Oyuncunun mutlak dünya konumuna göre tekrarlı deniz ızgarasının [0, 1) UV başlangıç ofsetini hesaplar.
    /// </summary>
    public static void ComputeScrollingOceanUv(
        double playerAbsX,
        double playerAbsZ,
        double metersPerTile,
        float tileSpan,
        out float u,
        out float v)
    {
        double safeScale = double.IsNaN(metersPerTile) || double.IsInfinity(metersPerTile) || metersPerTile <= 0.001
            ? 120.0
            : metersPerTile;
        float safeSpan = float.IsNaN(tileSpan) || float.IsInfinity(tileSpan) || tileSpan <= 0.01f
            ? 1f
            : tileSpan;
        double safeX = double.IsNaN(playerAbsX) || double.IsInfinity(playerAbsX) ? 0.0 : playerAbsX;
        double safeZ = double.IsNaN(playerAbsZ) || double.IsInfinity(playerAbsZ) ? 0.0 : playerAbsZ;

        u = WrapUv01((safeX / safeScale) - (safeSpan * 0.5));
        v = WrapUv01((safeZ / safeScale) - (safeSpan * 0.5));
    }

    /// <summary>
    /// Salın yatay hız vektöründen sürüklenme yönünü (0° = +Z Kuzey, 90° = +X Doğu) hesaplar.
    /// Çapa inikse veya hız eşik altındaysa false döner.
    /// </summary>
    public static bool TryComputeRaftDriftVector(
        float velX,
        float velZ,
        bool isAnchored,
        float minSpeedMetersPerSec,
        out float headingDegrees,
        out float speedMetersPerSec)
    {
        if (float.IsNaN(velX) || float.IsInfinity(velX) ||
            float.IsNaN(velZ) || float.IsInfinity(velZ))
        {
            headingDegrees = 0f;
            speedMetersPerSec = 0f;
            return false;
        }

        float speedSq = (velX * velX) + (velZ * velZ);
        speedMetersPerSec = MathF.Sqrt(speedSq);
        float safeMin = float.IsNaN(minSpeedMetersPerSec) || float.IsInfinity(minSpeedMetersPerSec)
            ? 0.12f
            : MathF.Max(0.01f, minSpeedMetersPerSec);

        if (isAnchored || speedMetersPerSec < safeMin)
        {
            headingDegrees = 0f;
            return false;
        }

        headingDegrees = IsometricProjectionMath.NormalizeAngle360(MathF.Atan2(velX, velZ) * (180f / MathF.PI));
        return true;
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
            r = 118;
            g = 224;
            b = 245;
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
    /// Alt telemetri hapı metnini biçimlendirir (yalnızca tamsayı/durum değişiminde çağrılmalıdır).
    /// </summary>
    public static string FormatTelemetryText(
        bool hasTime,
        int clockHour,
        int clockMinute,
        bool isAnchored,
        int speedTenths,
        bool hasNearestRadar,
        int nearestRadarMeters)
    {
        string motionPart = isAnchored
            ? "Çapa"
            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} m/s", Math.Max(0, speedTenths) / 10.0);

        string tailPart;
        if (hasNearestRadar)
        {
            int m = Math.Max(0, nearestRadarMeters);
            tailPart = m >= 1000
                ? string.Format(CultureInfo.InvariantCulture, "Alıcı {0:0.0}km", m / 1000.0)
                : string.Format(CultureInfo.InvariantCulture, "Alıcı {0}m", m);
        }
        else
        {
            tailPart = "[M]";
        }

        if (!hasTime)
        {
            return isAnchored
                ? string.Concat("Çapa İnik • ", hasNearestRadar ? tailPart : "[M] Harita")
                : string.Concat(motionPart, " • ", hasNearestRadar ? tailPart : "[M] Harita");
        }

        int h = ((clockHour % 24) + 24) % 24;
        int min = Math.Clamp(clockMinute, 0, 59);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:00}:{1:00} • {2} • {3}",
            h,
            min,
            motionPart,
            tailPart);
    }
}
