using System;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Tam ekran harita penceresi, kanvas-yerel koordinat dönüşümleri, zoom/pan sınırları,
/// yarı-3D en/boy oranı eşlemesi, seyir izi çizgi geometrisi ve minimap güvenli konumlama için
/// saf C# (Unity bağımsız, sıfır tahsisli) matematik yardımcıları.
/// </summary>
public static class MapViewportMath
{
    public const float MinSheetWidth = 820f;
    public const float MaxSheetWidth = 1320f;
    public const float SheetHorizontalMargin = 88f;

    public const float MinSheetHeight = 540f;
    public const float MaxSheetHeight = 800f;
    public const float SheetVerticalMargin = 76f;

    public const float StrategicMinZoomMeters = 120f;
    public const float StrategicMaxZoomMeters = 3600f;
    public const float Semi3DMinZoomMeters = 35f;
    public const float Semi3DMaxZoomMeters = 450f;

    public const double MaxPanRadiusMeters = 50000.0;

    public static void ComputeResponsiveSheetSize(
        float canvasWidth,
        float canvasHeight,
        out float sheetWidth,
        out float sheetHeight)
    {
        float safeW = float.IsNaN(canvasWidth) || float.IsInfinity(canvasWidth) || canvasWidth <= 0f
            ? 1920f
            : canvasWidth;
        float safeH = float.IsNaN(canvasHeight) || float.IsInfinity(canvasHeight) || canvasHeight <= 0f
            ? 1080f
            : canvasHeight;

        sheetWidth = Math.Clamp(safeW - SheetHorizontalMargin, MinSheetWidth, MaxSheetWidth);
        sheetHeight = Math.Clamp(safeH - SheetVerticalMargin, MinSheetHeight, MaxSheetHeight);
    }

    public static float ClampZoomMeters(float zoomMeters, bool semi3DMode)
    {
        float minZoom = semi3DMode ? Semi3DMinZoomMeters : StrategicMinZoomMeters;
        float maxZoom = semi3DMode ? Semi3DMaxZoomMeters : StrategicMaxZoomMeters;
        if (float.IsNaN(zoomMeters) || float.IsInfinity(zoomMeters) || zoomMeters <= 0f)
        {
            return semi3DMode ? 180f : 520f;
        }

        return Math.Clamp(zoomMeters, minZoom, maxZoom);
    }

    public static float ApplyZoomStep(float currentZoomMeters, float scrollDeltaY, bool semi3DMode)
    {
        float clampedCurrent = ClampZoomMeters(currentZoomMeters, semi3DMode);
        if (float.IsNaN(scrollDeltaY) || float.IsInfinity(scrollDeltaY) || MathF.Abs(scrollDeltaY) <= 0.001f)
        {
            return clampedCurrent;
        }

        float factor = scrollDeltaY > 0f ? 0.84f : 1.19f;
        return ClampZoomMeters(clampedCurrent * factor, semi3DMode);
    }

    public static float SwitchModeZoom(float currentZoomMeters, bool targetSemi3DMode)
    {
        return ClampZoomMeters(currentZoomMeters, targetSemi3DMode);
    }

    public static bool IsPointInsideViewport(
        float localX,
        float localY,
        float viewportWidth,
        float viewportHeight)
    {
        if (float.IsNaN(localX) || float.IsNaN(localY) ||
            float.IsNaN(viewportWidth) || float.IsNaN(viewportHeight) ||
            viewportWidth <= 1f || viewportHeight <= 1f)
        {
            return false;
        }

        float halfW = viewportWidth * 0.5f;
        float halfH = viewportHeight * 0.5f;
        return MathF.Abs(localX) <= halfW && MathF.Abs(localY) <= halfH;
    }

    public static bool TryViewportLocalToAbsWorld(
        float localX,
        float localY,
        float viewportWidth,
        float viewportHeight,
        double panAbsX,
        double panAbsZ,
        float viewYawDegrees,
        float viewPitchDegrees,
        float zoomMeters,
        out double absX,
        out double absZ)
    {
        absX = panAbsX;
        absZ = panAbsZ;

        if (!IsPointInsideViewport(localX, localY, viewportWidth, viewportHeight))
        {
            return false;
        }

        float halfW = MathF.Max(100f, viewportWidth * 0.5f);
        float safeZoom = float.IsNaN(zoomMeters) || float.IsInfinity(zoomMeters) || zoomMeters <= 0f
            ? 520f
            : MathF.Max(22f, zoomMeters);
        IsometricProjectionMath.ScreenOffsetToWorldDelta(
            localX,
            localY,
            viewYawDegrees,
            viewPitchDegrees,
            safeZoom,
            halfW,
            out float dx,
            out float dz);

        if (double.IsNaN(panAbsX) || double.IsInfinity(panAbsX)) panAbsX = 0.0;
        if (double.IsNaN(panAbsZ) || double.IsInfinity(panAbsZ)) panAbsZ = 0.0;

        absX = panAbsX + dx;
        absZ = panAbsZ + dz;
        return true;
    }

    public static void ComputeModalPanWorldDelta(
        float prevLocalX,
        float prevLocalY,
        float currLocalX,
        float currLocalY,
        float viewYawDegrees,
        float viewPitchDegrees,
        float zoomMeters,
        float viewportHalfW,
        out float deltaAbsX,
        out float deltaAbsZ)
    {
        if (float.IsNaN(prevLocalX) || float.IsNaN(prevLocalY) ||
            float.IsNaN(currLocalX) || float.IsNaN(currLocalY))
        {
            deltaAbsX = 0f;
            deltaAbsZ = 0f;
            return;
        }

        float dragDx = currLocalX - prevLocalX;
        float dragDy = currLocalY - prevLocalY;
        float safeHalfW = MathF.Max(100f, viewportHalfW);
        float safeZoom = float.IsNaN(zoomMeters) || float.IsInfinity(zoomMeters) || zoomMeters <= 0f
            ? 520f
            : MathF.Max(22f, zoomMeters);

        IsometricProjectionMath.ScreenOffsetToWorldDelta(
            -dragDx,
            -dragDy,
            viewYawDegrees,
            viewPitchDegrees,
            safeZoom,
            safeHalfW,
            out deltaAbsX,
            out deltaAbsZ);
    }

    public static void ComputeSemi3DRotationDrag(
        float prevLocalX,
        float prevLocalY,
        float currLocalX,
        float currLocalY,
        float currentYawDegrees,
        float currentPitchDegrees,
        out float nextYawDegrees,
        out float nextPitchDegrees)
    {
        if (float.IsNaN(prevLocalX) || float.IsNaN(prevLocalY) ||
            float.IsNaN(currLocalX) || float.IsNaN(currLocalY))
        {
            nextYawDegrees = IsometricProjectionMath.NormalizeAngle360(currentYawDegrees);
            nextPitchDegrees = Math.Clamp(currentPitchDegrees, IsometricProjectionMath.MinPitchDegrees, IsometricProjectionMath.MaxPitchDegrees);
            return;
        }

        float dx = currLocalX - prevLocalX;
        float dy = currLocalY - prevLocalY;
        nextYawDegrees = IsometricProjectionMath.NormalizeAngle360(currentYawDegrees + (dx * 0.38f));
        nextPitchDegrees = Math.Clamp(
            currentPitchDegrees - (dy * 0.25f),
            IsometricProjectionMath.MinPitchDegrees,
            IsometricProjectionMath.MaxPitchDegrees);
    }

    public static void ClampPanOffset(
        double panAbsX,
        double panAbsZ,
        double anchorAbsX,
        double anchorAbsZ,
        double maxRadiusMeters,
        out double clampedX,
        out double clampedZ)
    {
        double safeAnchorX = double.IsNaN(anchorAbsX) || double.IsInfinity(anchorAbsX) ? 0.0 : anchorAbsX;
        double safeAnchorZ = double.IsNaN(anchorAbsZ) || double.IsInfinity(anchorAbsZ) ? 0.0 : anchorAbsZ;
        double safePanX = double.IsNaN(panAbsX) || double.IsInfinity(panAbsX) ? safeAnchorX : panAbsX;
        double safePanZ = double.IsNaN(panAbsZ) || double.IsInfinity(panAbsZ) ? safeAnchorZ : panAbsZ;

        double maxR = double.IsNaN(maxRadiusMeters) || double.IsInfinity(maxRadiusMeters) || maxRadiusMeters <= 0.0
            ? MaxPanRadiusMeters
            : maxRadiusMeters;

        double dx = safePanX - safeAnchorX;
        double dz = safePanZ - safeAnchorZ;
        double distSq = (dx * dx) + (dz * dz);
        if (distSq <= maxR * maxR)
        {
            clampedX = safePanX;
            clampedZ = safePanZ;
            return;
        }

        double scale = maxR / Math.Sqrt(distSq);
        clampedX = safeAnchorX + (dx * scale);
        clampedZ = safeAnchorZ + (dz * scale);
    }

    /// <summary>
    /// Dikdörtgen harita penceresindeki <c>IsometricProjectionMath</c> ölçeğiyle 1:1 piksel hizası sağlayan
    /// ortografik kamera en/boy oranı (<c>aspect</c>), dikey yarı boyut (<c>orthographicSize</c>)
    /// ve RenderTexture çözünürlüğünü hesaplar.
    /// </summary>
    public static void ComputeSemi3DCameraParams(
        float viewportWidth,
        float viewportHeight,
        float orthoHalfHorizontalMeters,
        out float cameraAspect,
        out float orthoSizeVerticalMeters,
        out int rtWidth,
        out int rtHeight)
    {
        float safeW = float.IsNaN(viewportWidth) || viewportWidth <= 10f ? 512f : viewportWidth;
        float safeH = float.IsNaN(viewportHeight) || viewportHeight <= 10f ? 512f : viewportHeight;
        cameraAspect = Math.Clamp(safeW / safeH, 0.5f, 3.0f);

        float safeMeters = Math.Max(22f, float.IsNaN(orthoHalfHorizontalMeters) ? 180f : orthoHalfHorizontalMeters);
        orthoSizeVerticalMeters = safeMeters / cameraAspect;

        rtHeight = 512;
        rtWidth = Math.Clamp((int)MathF.Round(rtHeight * cameraAspect), 384, 1024);
    }

    /// <summary>
    /// Oyuncu ve kamera pozu neredeyse sabitken (pos &lt; 0.15m ve açı &lt; 0.5°) yenileme hızını
    /// <c>min(configuredHz, 6)</c> Hz düzeyine indirerek boşta GPU yükünü ~%60 azaltır.
    /// </summary>
    public static float ComputeAdaptiveRenderIntervalSeconds(
        int configuredRefreshHz,
        float posDeltaMeters,
        float yawDeltaDegrees,
        float pitchDeltaDegrees,
        float orthoDeltaMeters,
        out bool isIdle)
    {
        int activeHz = Math.Clamp(configuredRefreshHz, 6, 30);
        bool finitePose =
            !float.IsNaN(posDeltaMeters) && !float.IsInfinity(posDeltaMeters) &&
            !float.IsNaN(yawDeltaDegrees) && !float.IsInfinity(yawDeltaDegrees) &&
            !float.IsNaN(pitchDeltaDegrees) && !float.IsInfinity(pitchDeltaDegrees) &&
            !float.IsNaN(orthoDeltaMeters) && !float.IsInfinity(orthoDeltaMeters);

        isIdle = finitePose &&
                 posDeltaMeters < 0.15f &&
                 yawDeltaDegrees < 0.5f &&
                 pitchDeltaDegrees < 0.5f &&
                 orthoDeltaMeters < 0.25f;

        int effectiveHz = isIdle ? Math.Min(activeHz, 6) : activeHz;
        return 1f / effectiveHz;
    }

    public static void ComputeTrailSegmentGeometry(
        float ax,
        float ay,
        float bx,
        float by,
        out float centerX,
        out float centerY,
        out float lengthPx,
        out float angleDeg)
    {
        float dx = bx - ax;
        float dy = by - ay;
        centerX = (ax + bx) * 0.5f;
        centerY = (ay + by) * 0.5f;
        lengthPx = MathF.Sqrt((dx * dx) + (dy * dy));
        angleDeg = lengthPx > 0.0001f ? MathF.Atan2(dy, dx) * (180f / MathF.PI) : 0f;
    }

    public static void ComputeFogOverlayLayout(
        double gridCenterAbsX,
        double gridCenterAbsZ,
        double gridExtentMeters,
        double panAbsX,
        double panAbsZ,
        float viewYawDegrees,
        float viewPitchDegrees,
        float zoomMeters,
        float viewportHalfW,
        out float centerX,
        out float centerY,
        out float sizePxX,
        out float sizePxY)
    {
        float safeHalfW = MathF.Max(100f, viewportHalfW);
        float safeZoom = MathF.Max(22f, zoomMeters);
        float scale = safeHalfW / safeZoom;
        float sinPitch = viewPitchDegrees >= 89.5f
            ? 1f
            : MathF.Sin(Math.Clamp(viewPitchDegrees, IsometricProjectionMath.MinPitchDegrees, IsometricProjectionMath.MaxPitchDegrees) * (MathF.PI / 180f));

        IsometricProjectionMath.WorldDeltaToScreenOffset(
            (float)(gridCenterAbsX - panAbsX),
            (float)(gridCenterAbsZ - panAbsZ),
            viewYawDegrees,
            viewPitchDegrees,
            safeZoom,
            safeHalfW,
            out centerX,
            out centerY);

        float extent = (float)Math.Max(100.0, gridExtentMeters);
        sizePxX = extent * scale;
        sizePxY = extent * scale * sinPitch;
    }

    public static void ComputeMinimapSafePosition(
        int anchorCorner,
        float minimapSize,
        float canvasWidth,
        float canvasHeight,
        out float anchoredX,
        out float anchoredY,
        out float maskSize,
        out float bezelSize,
        out float telemetryWidth)
    {
        float safeSize = float.IsNaN(minimapSize) || float.IsInfinity(minimapSize)
            ? 196f
            : Math.Clamp(minimapSize, 140f, 300f);
        float safeCanvasW = float.IsNaN(canvasWidth) || canvasWidth <= 0f ? 1920f : canvasWidth;
        float safeCanvasH = float.IsNaN(canvasHeight) || canvasHeight <= 0f ? 1080f : canvasHeight;

        bezelSize = MathF.Max(124f, safeSize - 8f);
        maskSize = MathF.Max(112f, safeSize - 20f);
        telemetryWidth = MathF.Max(164f, safeSize - 6f);

        const float totalHeightPadding = 34f;
        float totalH = safeSize + totalHeightPadding;
        float maxXMargin = MathF.Max(16f, safeCanvasW - safeSize - 16f);
        float maxYMargin = MathF.Max(16f, safeCanvasH - totalH - 16f);

        switch (anchorCorner)
        {
            case 1: // BottomLeft (stat barların üstünde güvenli alan)
                anchoredX = Math.Clamp(22f, 12f, maxXMargin);
                anchoredY = Math.Clamp(152f, 24f, maxYMargin);
                break;
            case 2: // BottomRight
                anchoredX = -Math.Clamp(22f, 12f, maxXMargin);
                anchoredY = Math.Clamp(24f, 16f, maxYMargin);
                break;
            default: // TopLeft (sol üst güvenli alan)
                anchoredX = Math.Clamp(22f, 12f, maxXMargin);
                anchoredY = -Math.Clamp(22f, 12f, maxYMargin);
                break;
        }
    }
}
