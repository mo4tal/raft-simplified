using System;

namespace RaftSimplified.RaftQoL.Core;

/// <summary>
/// Panel-yerel koordinat uzayında dikdörtgen sınırları (+X sağa, +Y yukarı; Unity UI ile birebir).
/// </summary>
public readonly struct HeaderRectBounds
{
    public HeaderRectBounds(float minX, float minY, float maxX, float maxY)
    {
        if (maxX < minX)
        {
            (minX, maxX) = (maxX, minX);
        }

        if (maxY < minY)
        {
            (minY, maxY) = (maxY, minY);
        }

        MinX = minX;
        MinY = minY;
        MaxX = maxX;
        MaxY = maxY;
    }

    public float MinX { get; }
    public float MinY { get; }
    public float MaxX { get; }
    public float MaxY { get; }

    public float Width => MaxX - MinX;
    public float Height => MaxY - MinY;

    public bool IsValid =>
        !float.IsNaN(MinX) && !float.IsNaN(MinY) &&
        !float.IsNaN(MaxX) && !float.IsNaN(MaxY) &&
        !float.IsInfinity(MinX) && !float.IsInfinity(MinY) &&
        !float.IsInfinity(MaxX) && !float.IsInfinity(MaxY) &&
        Width > 0.5f &&
        Height > 0.5f;

    public static HeaderRectBounds FromSizeTopLeftOrigin(float width, float height)
    {
        float safeW = Math.Max(0f, width);
        float safeH = Math.Max(0f, height);
        return new HeaderRectBounds(0f, -safeH, safeW, 0f);
    }

    public static HeaderRectBounds FromCenteredSize(float width, float height)
    {
        float halfW = Math.Max(0f, width) * 0.5f;
        float halfH = Math.Max(0f, height) * 0.5f;
        return new HeaderRectBounds(-halfW, -halfH, halfW, halfH);
    }
}

public readonly struct InventoryHeaderLayoutInput
{
    public InventoryHeaderLayoutInput(
        HeaderRectBounds panelBounds,
        float buttonWidth,
        float buttonHeight,
        bool hasTitleBounds = false,
        float titleRightX = 0f,
        float titleMinY = 0f,
        float titleMaxY = 0f,
        bool hasSlotGridTopY = false,
        float slotGridTopY = 0f,
        float desiredRightMargin = 10f,
        float desiredTopMargin = 8f,
        bool hasMeasuredChestMargins = false,
        float minEdgeMargin = 6f,
        float titleGap = 8f,
        float slotGridGap = 4f)
    {
        PanelBounds = panelBounds;
        ButtonWidth = buttonWidth;
        ButtonHeight = buttonHeight;
        HasTitleBounds = hasTitleBounds;
        TitleRightX = titleRightX;
        TitleMinY = titleMinY;
        TitleMaxY = titleMaxY;
        HasSlotGridTopY = hasSlotGridTopY;
        SlotGridTopY = slotGridTopY;
        DesiredRightMargin = desiredRightMargin;
        DesiredTopMargin = desiredTopMargin;
        HasMeasuredChestMargins = hasMeasuredChestMargins;
        MinEdgeMargin = minEdgeMargin;
        TitleGap = titleGap;
        SlotGridGap = slotGridGap;
    }

    public HeaderRectBounds PanelBounds { get; }
    public float ButtonWidth { get; }
    public float ButtonHeight { get; }
    public bool HasTitleBounds { get; }
    public float TitleRightX { get; }
    public float TitleMinY { get; }
    public float TitleMaxY { get; }
    public bool HasSlotGridTopY { get; }
    public float SlotGridTopY { get; }
    public float DesiredRightMargin { get; }
    public float DesiredTopMargin { get; }
    public bool HasMeasuredChestMargins { get; }
    public float MinEdgeMargin { get; }
    public float TitleGap { get; }
    public float SlotGridGap { get; }
}

public readonly struct InventoryHeaderLayoutResult
{
    public InventoryHeaderLayoutResult(
        float anchoredPositionX,
        float anchoredPositionY,
        float resolvedButtonWidth,
        float resolvedButtonHeight,
        bool clampedByTitle,
        bool clampedBySlotGrid,
        bool clampedByPanelEdge)
    {
        AnchoredPositionX = anchoredPositionX;
        AnchoredPositionY = anchoredPositionY;
        ResolvedButtonWidth = resolvedButtonWidth;
        ResolvedButtonHeight = resolvedButtonHeight;
        ClampedByTitle = clampedByTitle;
        ClampedBySlotGrid = clampedBySlotGrid;
        ClampedByPanelEdge = clampedByPanelEdge;
    }

    /// <summary>anchorMin=(1,1), anchorMax=(1,1), pivot=(1,1) için X anchoredPosition.</summary>
    public float AnchoredPositionX { get; }

    /// <summary>anchorMin=(1,1), anchorMax=(1,1), pivot=(1,1) için Y anchoredPosition.</summary>
    public float AnchoredPositionY { get; }

    public float ResolvedButtonWidth { get; }
    public float ResolvedButtonHeight { get; }
    public bool ClampedByTitle { get; }
    public bool ClampedBySlotGrid { get; }
    public bool ClampedByPanelEdge { get; }
}

/// <summary>
/// Oyuncu envanterinin kahverengi "Envanter" arka plan paneli içinde,
/// başlık metni ve slot ızgarası arasında sağ-üst iç başlık köşesine
/// (<c>anchorMin=(1,1)</c>, <c>anchorMax=(1,1)</c>, <c>pivot=(1,1)</c>)
/// milimetrik oturan kare Sırala butonu konumunu hesaplayan saf C# yerleşim matematiği.
/// </summary>
public static class InventoryHeaderLayoutMath
{
    public const float DefaultButtonSize = 28f;
    public const float MinButtonSize = 18f;
    public const float MaxButtonSize = 44f;

    public static InventoryHeaderLayoutResult ComputeTopRightAnchoredPosition(in InventoryHeaderLayoutInput input)
    {
        HeaderRectBounds panel = input.PanelBounds;
        if (!panel.IsValid)
        {
            float fallbackW = SanitizePositive(input.ButtonWidth, DefaultButtonSize, MinButtonSize, MaxButtonSize);
            float fallbackH = SanitizePositive(input.ButtonHeight, DefaultButtonSize, MinButtonSize, MaxButtonSize);
            return new InventoryHeaderLayoutResult(-10f, -8f, fallbackW, fallbackH, false, false, true);
        }

        float edgeMin = SanitizeNonNegative(input.MinEdgeMargin, 6f, 0f, 32f);
        float titleGap = SanitizeNonNegative(input.TitleGap, 8f, 0f, 32f);
        float slotGap = SanitizeNonNegative(input.SlotGridGap, 4f, 0f, 24f);

        float maxAllowableW = Math.Max(MinButtonSize, panel.Width - (2f * edgeMin));
        float maxAllowableH = Math.Max(MinButtonSize, panel.Height - (2f * edgeMin));
        float btnW = Math.Min(maxAllowableW, SanitizePositive(input.ButtonWidth, DefaultButtonSize, MinButtonSize, MaxButtonSize));
        float btnH = Math.Min(maxAllowableH, SanitizePositive(input.ButtonHeight, DefaultButtonSize, MinButtonSize, MaxButtonSize));

        float desiredRight = SanitizeNonNegative(input.DesiredRightMargin, 10f, edgeMin, Math.Max(edgeMin, panel.Width * 0.35f));
        float desiredTop = SanitizeNonNegative(input.DesiredTopMargin, 8f, edgeMin, Math.Max(edgeMin, panel.Height * 0.35f));

        // 1) Yatay yerleşim: sağ-üst köşeye desiredRight içeride başla, başlıkla çakışmayı ve taşmayı engelle
        float minSafeRightX = panel.MinX + edgeMin + btnW;
        float maxSafeRightX = panel.MaxX - edgeMin;
        if (minSafeRightX > maxSafeRightX)
        {
            minSafeRightX = maxSafeRightX;
        }

        float targetRightX = panel.MaxX - desiredRight;
        bool clampedByTitle = false;
        bool clampedByPanelEdge = false;

        if (input.HasTitleBounds && IsFinite(input.TitleRightX))
        {
            float titleClearMinRightX = input.TitleRightX + titleGap + btnW;
            if (targetRightX < titleClearMinRightX)
            {
                targetRightX = Math.Min(maxSafeRightX, titleClearMinRightX);
                clampedByTitle = true;
            }
        }

        if (targetRightX < minSafeRightX)
        {
            targetRightX = minSafeRightX;
            clampedByPanelEdge = true;
        }
        else if (targetRightX > maxSafeRightX)
        {
            targetRightX = maxSafeRightX;
            clampedByPanelEdge = true;
        }

        // 2) Dikey yerleşim: başlık bandı içinde (panelMaxY üst sınırı ile slotGridTopY alt sınırı arasında) hizala
        float effectiveTopMarginMin = edgeMin;
        float effectiveSlotGap = slotGap;

        if (input.HasSlotGridTopY && IsFinite(input.SlotGridTopY))
        {
            float headerSpan = panel.MaxY - input.SlotGridTopY;
            // Başlık şeridi buton yüksekliğinden çok az fazlaysa kenar boşluklarını daraltarak slotlara taşmayı önle
            if (headerSpan >= btnH + 4f && headerSpan < btnH + effectiveTopMarginMin + effectiveSlotGap)
            {
                float slack = headerSpan - btnH;
                effectiveTopMarginMin = Math.Max(2f, slack * 0.5f);
                effectiveSlotGap = Math.Max(2f, slack - effectiveTopMarginMin);
            }
        }

        float maxSafeTopY = panel.MaxY - effectiveTopMarginMin;
        float minSafeTopY = panel.MinY + edgeMin + btnH;
        bool clampedBySlotGrid = false;

        if (input.HasSlotGridTopY && IsFinite(input.SlotGridTopY))
        {
            float slotClearTopY = input.SlotGridTopY + effectiveSlotGap + btnH;
            if (slotClearTopY <= maxSafeTopY)
            {
                minSafeTopY = Math.Max(minSafeTopY, slotClearTopY);
            }
            else if (panel.MaxY - input.SlotGridTopY >= btnH)
            {
                // Başlık bandı dar ama buton sığıyorsa üst sınırı slotları koruyacak şekilde yukarı çek
                maxSafeTopY = Math.Min(panel.MaxY - 2f, Math.Max(maxSafeTopY, slotClearTopY));
                minSafeTopY = maxSafeTopY;
                clampedBySlotGrid = true;
            }
        }

        if (minSafeTopY > maxSafeTopY)
        {
            minSafeTopY = maxSafeTopY;
        }

        float idealTopY;
        if (input.HasTitleBounds && IsFinite(input.TitleMinY) && IsFinite(input.TitleMaxY) && input.TitleMaxY >= input.TitleMinY)
        {
            // Başlık ("Envanter") sınırları ölçülebiliyorsa sandık kenar boşluğu gelse bile
            // dikeyde başlık metniyle tam hizala (yatayda desiredRight korunur).
            float titleCenterY = (input.TitleMinY + input.TitleMaxY) * 0.5f;
            idealTopY = titleCenterY + (btnH * 0.5f);
        }
        else if (input.HasMeasuredChestMargins)
        {
            idealTopY = panel.MaxY - desiredTop;
        }
        else if (input.HasSlotGridTopY && IsFinite(input.SlotGridTopY))
        {
            float bandTop = panel.MaxY - effectiveTopMarginMin;
            float bandBottom = Math.Max(input.SlotGridTopY + effectiveSlotGap, bandTop - 44f);
            float bandCenterY = (bandTop + bandBottom) * 0.5f;
            idealTopY = bandCenterY + (btnH * 0.5f);
        }
        else
        {
            idealTopY = panel.MaxY - desiredTop;
        }

        float targetTopY = idealTopY;
        if (targetTopY < minSafeTopY)
        {
            targetTopY = minSafeTopY;
            if (input.HasSlotGridTopY && IsFinite(input.SlotGridTopY))
            {
                clampedBySlotGrid = true;
            }
            else
            {
                clampedByPanelEdge = true;
            }
        }
        else if (targetTopY > maxSafeTopY)
        {
            targetTopY = maxSafeTopY;
            clampedByPanelEdge = true;
        }

        float anchoredX = targetRightX - panel.MaxX;
        float anchoredY = targetTopY - panel.MaxY;

        return new InventoryHeaderLayoutResult(
            anchoredPositionX: RoundHalfPixel(anchoredX),
            anchoredPositionY: RoundHalfPixel(anchoredY),
            resolvedButtonWidth: btnW,
            resolvedButtonHeight: btnH,
            clampedByTitle: clampedByTitle,
            clampedBySlotGrid: clampedBySlotGrid,
            clampedByPanelEdge: clampedByPanelEdge);
    }

    private static float RoundHalfPixel(float value) => MathF.Round(value * 2f) * 0.5f;

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static float SanitizePositive(float value, float fallback, float min, float max)
    {
        if (!IsFinite(value) || value <= 0f)
        {
            return fallback;
        }

        return Math.Clamp(value, min, max);
    }

    private static float SanitizeNonNegative(float value, float fallback, float min, float max)
    {
        if (!IsFinite(value) || value < 0f)
        {
            return Math.Clamp(fallback, min, max);
        }

        return Math.Clamp(value, min, max);
    }
}
