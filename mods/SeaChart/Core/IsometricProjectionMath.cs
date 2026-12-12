using System;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Yarı-3D izometrik minimap ve etkileşimli tam ekran parşömen harita için
/// sıfır tahsisli (0 B/frame) projektif dönüşüm, ters dönüşüm ve kenar kıstırma matematiği.
/// Kuzey (+Z) = 0°, Doğu (+X) = 90°, Güney (-Z) = 180°, Batı (-X) = 270°.
/// </summary>
public static class IsometricProjectionMath
{
    public const float MinPitchDegrees = 35f;
    public const float MaxPitchDegrees = 88f;
    private const float Deg2Rad = MathF.PI / 180f;

    public static void WorldDeltaToScreenOffset(
        float deltaX,
        float deltaZ,
        float mapYawDegrees,
        float pitchDegrees,
        float metersPerHalfExtent,
        float halfExtentPx,
        out float screenX,
        out float screenY)
    {
        WorldDeltaToScreenOffset(
            deltaX,
            0f,
            deltaZ,
            mapYawDegrees,
            pitchDegrees,
            metersPerHalfExtent,
            halfExtentPx,
            out screenX,
            out screenY);
    }

    /// <summary>
    /// Gerçek 3D yükseklik (<paramref name="deltaY"/>) destekli ortografik yarı-3D izometrik projeksiyon.
    /// <c>pitch &gt;= 89.5°</c> iken tam kuş bakışı (<c>sinPitch = 1, cosPitch = 0</c>) olarak düşer.
    /// </summary>
    public static void WorldDeltaToScreenOffset(
        float deltaX,
        float deltaY,
        float deltaZ,
        float mapYawDegrees,
        float pitchDegrees,
        float metersPerHalfExtent,
        float halfExtentPx,
        out float screenX,
        out float screenY)
    {
        if (float.IsNaN(deltaX) || float.IsInfinity(deltaX) ||
            float.IsNaN(deltaY) || float.IsInfinity(deltaY) ||
            float.IsNaN(deltaZ) || float.IsInfinity(deltaZ) ||
            metersPerHalfExtent <= 0.001f || halfExtentPx <= 0.1f)
        {
            screenX = 0f;
            screenY = 0f;
            return;
        }

        float yawRad = mapYawDegrees * Deg2Rad;
        float cosYaw = MathF.Cos(yawRad);
        float sinYaw = MathF.Sin(yawRad);

        // Harita yatay eksenine (+X sağ, +Z yukarı) döndürme:
        // yaw=0 (Kuzey yukarı) iken +X sağa, +Z yukarı gider.
        // yaw=90 (Doğu yukarı) iken +Z sola (-X), +X yukarı (+Y) gider.
        float localRight = (deltaX * cosYaw) - (deltaZ * sinYaw);
        float localForward = (deltaX * sinYaw) + (deltaZ * cosYaw);

        // Yarı-3D perspektif sıkıştırması + 3D yükseklik katkısı:
        // 90° tam üstten (sin=1, cos=0), 52° eğimde sin(52°) ≈ 0.788, cos(52°) ≈ 0.616
        float sinPitch;
        float cosPitch;
        if (pitchDegrees >= 89.5f)
        {
            sinPitch = 1f;
            cosPitch = 0f;
        }
        else
        {
            float pitchRad = Math.Clamp(pitchDegrees, MinPitchDegrees, MaxPitchDegrees) * Deg2Rad;
            sinPitch = MathF.Sin(pitchRad);
            cosPitch = MathF.Cos(pitchRad);
        }

        float projectedUp = (localForward * sinPitch) + (deltaY * cosPitch);
        float scale = halfExtentPx / metersPerHalfExtent;

        screenX = localRight * scale;
        screenY = projectedUp * scale;
    }

    /// <summary>
    /// Oyuncu zıplarken veya yüksek kule/ada tepesine tırmandığında kayan deniz ızgarasının
    /// deniz düzlemine kilitli kalması için yükseklik paralaksı UV düzeltmesini hesaplar.
    /// </summary>
    public static void ComputeElevationParallaxUvOffset(
        float seaLevelMinusFocusY,
        float mapYawDegrees,
        float pitchDegrees,
        double metersPerTile,
        out float du,
        out float dv)
    {
        if (float.IsNaN(seaLevelMinusFocusY) || float.IsInfinity(seaLevelMinusFocusY) ||
            float.IsNaN(mapYawDegrees) || float.IsInfinity(mapYawDegrees) ||
            float.IsNaN(pitchDegrees) || float.IsInfinity(pitchDegrees) ||
            double.IsNaN(metersPerTile) || double.IsInfinity(metersPerTile) ||
            metersPerTile <= 0.001 || pitchDegrees >= 89.5f)
        {
            du = 0f;
            dv = 0f;
            return;
        }

        float pitchRad = Math.Clamp(pitchDegrees, MinPitchDegrees, MaxPitchDegrees) * Deg2Rad;
        float sinPitch = MathF.Max(0.25f, MathF.Sin(pitchRad));
        float cosPitch = MathF.Cos(pitchRad);
        float cotPitch = cosPitch / sinPitch;

        // Odak (focusY) deniz seviyesinin üstündeyken (seaLevelMinusFocusY < 0),
        // kamera bakış doğrusu deniz düzlemini bakış yönünde +(|dy| * cot(pitch)) ileride keser.
        float forwardShiftMeters = -seaLevelMinusFocusY * cotPitch;
        float yawRad = mapYawDegrees * Deg2Rad;
        float shiftX = forwardShiftMeters * MathF.Sin(yawRad);
        float shiftZ = forwardShiftMeters * MathF.Cos(yawRad);

        du = (float)(shiftX / metersPerTile);
        dv = (float)(shiftZ / metersPerTile);
    }

    public static void ScreenOffsetToWorldDelta(
        float screenX,
        float screenY,
        float mapYawDegrees,
        float pitchDegrees,
        float metersPerHalfExtent,
        float halfExtentPx,
        out float deltaX,
        out float deltaZ)
    {
        if (float.IsNaN(screenX) || float.IsNaN(screenY) || halfExtentPx <= 0.1f || metersPerHalfExtent <= 0.001f)
        {
            deltaX = 0f;
            deltaZ = 0f;
            return;
        }

        float sinPitch = pitchDegrees >= 89.5f
            ? 1f
            : Math.Max(0.25f, MathF.Sin(Math.Clamp(pitchDegrees, MinPitchDegrees, MaxPitchDegrees) * Deg2Rad));
        float invScale = metersPerHalfExtent / halfExtentPx;

        float localRight = screenX * invScale;
        float localForward = (screenY * invScale) / sinPitch;

        float yawRad = mapYawDegrees * Deg2Rad;
        float cosYaw = MathF.Cos(yawRad);
        float sinYaw = MathF.Sin(yawRad);

        deltaX = (localRight * cosYaw) + (localForward * sinYaw);
        deltaZ = (-localRight * sinYaw) + (localForward * cosYaw);
    }

    public static void ClampToCircleRim(
        float x,
        float y,
        float maxRadiusPx,
        out float clampedX,
        out float clampedY,
        out bool wasClamped)
    {
        float r = MathF.Max(1f, maxRadiusPx);
        float sq = (x * x) + (y * y);
        if (sq <= r * r)
        {
            clampedX = x;
            clampedY = y;
            wasClamped = false;
            return;
        }

        float inv = r / MathF.Sqrt(sq);
        clampedX = x * inv;
        clampedY = y * inv;
        wasClamped = true;
    }

    public static void ClampToRoundedRectRim(
        float x,
        float y,
        float halfW,
        float halfH,
        out float clampedX,
        out float clampedY,
        out bool wasClamped)
    {
        float safeW = MathF.Max(1f, halfW);
        float safeH = MathF.Max(1f, halfH);

        float rx = MathF.Abs(x) / safeW;
        float ry = MathF.Abs(y) / safeH;
        float maxScale = MathF.Max(rx, ry);
        if (maxScale <= 1f)
        {
            clampedX = x;
            clampedY = y;
            wasClamped = false;
            return;
        }

        clampedX = x / maxScale;
        clampedY = y / maxScale;
        wasClamped = true;
    }

    public static float NormalizeAngle360(float angleDegrees)
    {
        if (float.IsNaN(angleDegrees) || float.IsInfinity(angleDegrees))
        {
            return 0f;
        }

        float m = angleDegrees % 360f;
        if (m < 0f)
        {
            m += 360f;
        }

        return m >= 359.9999f ? 0f : m;
    }
}
