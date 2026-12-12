using System;

namespace RaftSimplified.BarrelLootBoost.Core;

public readonly struct BarrelLayoutRect
{
    public BarrelLayoutRect(float x, float y, float width, float height, float scale)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Scale = scale;
    }

    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
    public float Scale { get; }

    public float EffectiveWidth => Width * Scale;
    public float EffectiveHeight => Height * Scale;
}

public readonly struct BarrelResponsiveLayoutResult
{
    public BarrelResponsiveLayoutResult(
        BarrelLayoutRect hudBadge,
        BarrelLayoutRect toastStack,
        BarrelLayoutRect guideCard,
        float toastSlotPitch)
    {
        HudBadge = hudBadge;
        ToastStack = toastStack;
        GuideCard = guideCard;
        ToastSlotPitch = toastSlotPitch;
    }

    public BarrelLayoutRect HudBadge { get; }
    public BarrelLayoutRect ToastStack { get; }
    public BarrelLayoutRect GuideCard { get; }
    public float ToastSlotPitch { get; }
}

/// <summary>
/// Farklı çözünürlükler ve en-boy oranları (4:3, 16:10 Steam Deck, 16:9, 21:9, 32:9) için
/// sağ üst F8 rozetini, bildirim yığınını (Toast) ve Tab envanter rehber kartını
/// PlayerInventory/CraftingMenu ile asla çakışmayacak şekilde hesaplayan saf C# yerleşim motoru.
/// </summary>
public static class BarrelUiLayoutMath
{
    public const float PreferredHudBadgeWidth = 384f;
    public const float PreferredHudBadgeHeight = 48f;

    public const float PreferredToastWidth = 404f;
    public const float PreferredToastStackHeight = 300f;
    public const float PreferredToastPitch = 92f;

    public const float PreferredGuideWidth = 416f;
    public const float MinGuideWidth = 310f;
    public const float PreferredGuideHeight = 306f;

    public static BarrelResponsiveLayoutResult ComputeLayout(
        float canvasWidth,
        float canvasHeight,
        bool hudBadgeVisible,
        bool hasOccupiedMenuRightEdge,
        float occupiedMenuMaxXFromLeft)
    {
        float safeCanvasW = IsFinitePositive(canvasWidth) ? Math.Max(640f, canvasWidth) : 1920f;
        float safeCanvasH = IsFinitePositive(canvasHeight) ? Math.Max(480f, canvasHeight) : 1080f;

        bool isCompactHorizontal = safeCanvasW < 1700f;
        bool isShortVertical = safeCanvasH < 860f;

        float hudMarginX = isCompactHorizontal ? 12f : 18f;
        float hudMarginY = isShortVertical ? 10f : 16f;

        // 1) Sağ üst F8 rozeti ve Toast stack:
        // Üst-orta pusula (PlayerCompass) ve sol-üst minimap (SeaChart) için orta koridoru koru
        float maxTopRightFootprint = Math.Max(230f, (safeCanvasW * 0.255f) - hudMarginX);
        float badgeScale = 1f;
        float badgeWidth = PreferredHudBadgeWidth;
        if (badgeWidth > maxTopRightFootprint)
        {
            badgeWidth = Math.Clamp(maxTopRightFootprint, 300f, PreferredHudBadgeWidth);
            if (badgeWidth > maxTopRightFootprint)
            {
                badgeScale = Math.Clamp(maxTopRightFootprint / badgeWidth, 0.72f, 1f);
            }
        }

        if (isShortVertical)
        {
            badgeScale = Math.Min(badgeScale, Math.Clamp(safeCanvasH / 860f, 0.82f, 1f));
        }

        var hudBadge = new BarrelLayoutRect(
            x: -hudMarginX,
            y: -hudMarginY,
            width: badgeWidth,
            height: PreferredHudBadgeHeight,
            scale: badgeScale);

        // 2) Toast Stack: rozetin hemen altında konumlanır, dikey taşmayı önlemek için sığdırılır
        float toastMarginX = hudMarginX;
        float toastMaxFootprintW = Math.Max(240f, (safeCanvasW * 0.265f) - toastMarginX);
        float toastScaleX = toastMaxFootprintW < PreferredToastWidth
            ? Math.Clamp(toastMaxFootprintW / PreferredToastWidth, 0.72f, 1f)
            : 1f;

        float toastTopY = hudBadgeVisible
            ? hudMarginY + (PreferredHudBadgeHeight * badgeScale) + 8f
            : hudMarginY;

        float maxToastBottomRoom = Math.Max(180f, safeCanvasH - toastTopY - 96f);
        float toastScaleY = PreferredToastStackHeight > maxToastBottomRoom
            ? Math.Clamp(maxToastBottomRoom / PreferredToastStackHeight, 0.70f, 1f)
            : 1f;

        float toastScale = Math.Min(toastScaleX, toastScaleY);
        var toastStack = new BarrelLayoutRect(
            x: -toastMarginX,
            y: -toastTopY,
            width: PreferredToastWidth,
            height: PreferredToastStackHeight,
            scale: toastScale);

        // 3) Tab Envanter Rehber Kartı (InventoryConvoyGuideCard):
        // Envanter / Üretim menüsünün bittiği sağ kenar ile ekran sağ kenarı arasındaki boşluğa sıkıştırılır
        float guideMarginX = isCompactHorizontal ? 12f : 20f;
        float guideMarginY = isShortVertical ? 12f : 22f;
        const float menuGap = 12f;

        float availableRightPx;
        if (hasOccupiedMenuRightEdge && IsFiniteNonNegative(occupiedMenuMaxXFromLeft))
        {
            availableRightPx = safeCanvasW - occupiedMenuMaxXFromLeft - menuGap - guideMarginX;
        }
        else
        {
            // Menü sınırları henüz ölçülmediyse ekran genişliğine göre güvenli sağ şerit tahmini
            availableRightPx = (safeCanvasW * 0.26f) - guideMarginX;
        }

        float guideWidth = PreferredGuideWidth;
        float guideScale = 1f;

        if (availableRightPx < PreferredGuideWidth)
        {
            float clampedAvailable = Math.Max(180f, availableRightPx);
            guideWidth = Math.Clamp(clampedAvailable, MinGuideWidth, PreferredGuideWidth);
            if (clampedAvailable < guideWidth)
            {
                guideScale = Math.Clamp(clampedAvailable / guideWidth, 0.58f, 1f);
            }
        }

        float maxVerticalHeight = Math.Max(200f, safeCanvasH - guideMarginY - 18f);
        if (PreferredGuideHeight * guideScale > maxVerticalHeight)
        {
            guideScale = Math.Min(guideScale, Math.Clamp(maxVerticalHeight / PreferredGuideHeight, 0.58f, 1f));
        }

        var guideCard = new BarrelLayoutRect(
            x: -guideMarginX,
            y: -guideMarginY,
            width: guideWidth,
            height: PreferredGuideHeight,
            scale: guideScale);

        return new BarrelResponsiveLayoutResult(
            hudBadge: hudBadge,
            toastStack: toastStack,
            guideCard: guideCard,
            toastSlotPitch: PreferredToastPitch);
    }

    private static bool IsFinitePositive(float v) => !float.IsNaN(v) && !float.IsInfinity(v) && v > 0f;
    private static bool IsFiniteNonNegative(float v) => !float.IsNaN(v) && !float.IsInfinity(v) && v >= 0f;
}
