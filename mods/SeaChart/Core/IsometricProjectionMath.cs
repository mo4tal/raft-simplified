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
        if (float.IsNaN(deltaX) || float.IsNaN(deltaZ) || metersPerHalfExtent <= 0.001f || halfExtentPx <= 0.1f)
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

        // Yarı-3D perspektif sıkıştırması: 90° tam üstten (1.0x), 52° eğimde sin(52°) ≈ 0.788x
        float sinPitch = pitchDegrees >= 89.5f
            ? 1f
            : MathF.Sin(Math.Clamp(pitchDegrees, MinPitchDegrees, MaxPitchDegrees) * Deg2Rad);
        float scale = halfExtentPx / metersPerHalfExtent;

        screenX = localRight * scale;
        screenY = localForward * scale * sinPitch;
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
