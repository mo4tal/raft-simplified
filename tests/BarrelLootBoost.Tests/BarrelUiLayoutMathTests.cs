using System;
using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace RaftSimplified.BarrelLootBoost.Tests;

public sealed class BarrelUiLayoutMathTests
{
    [Fact]
    public void ComputeLayout_Standard1080p_UsesFullReferenceDimensions()
    {
        BarrelResponsiveLayoutResult layout = BarrelUiLayoutMath.ComputeLayout(
            canvasWidth: 1920f,
            canvasHeight: 1080f,
            hudBadgeVisible: true,
            hasOccupiedMenuRightEdge: true,
            occupiedMenuMaxXFromLeft: 1390f);

        Assert.Equal(BarrelUiLayoutMath.PreferredHudBadgeWidth, layout.HudBadge.Width);
        Assert.Equal(1.0f, layout.HudBadge.Scale);
        Assert.Equal(BarrelUiLayoutMath.PreferredGuideWidth, layout.GuideCard.Width);
        Assert.Equal(1.0f, layout.GuideCard.Scale);
        Assert.True(1920f + layout.GuideCard.X - layout.GuideCard.EffectiveWidth >= 1390f + 12f - 0.01f);
        Assert.True(layout.ToastStack.Y < layout.HudBadge.Y - layout.HudBadge.EffectiveHeight);
    }

    [Theory]
    [InlineData(1821f, 1138f, 1430f)] // Steam Deck 1280x800 (16:10)
    [InlineData(1662f, 1247f, 1360f)] // Klasik 1024x768 (4:3)
    [InlineData(1440f, 1080f, 1170f)] // Dar 4:3 pencere
    [InlineData(2217f, 935f, 1520f)]  // 2560x1080 (21:9)
    [InlineData(2715f, 764f, 1650f)]  // 3840x1080 (32:9 ultra-genis, alcak dikey yukseklik)
    public void ComputeLayout_NeverOverlapsInventoryOrClipsVerticallyAcrossAspectRatios(
        float canvasW,
        float canvasH,
        float menuMaxX)
    {
        BarrelResponsiveLayoutResult layout = BarrelUiLayoutMath.ComputeLayout(
            canvasWidth: canvasW,
            canvasHeight: canvasH,
            hudBadgeVisible: true,
            hasOccupiedMenuRightEdge: true,
            occupiedMenuMaxXFromLeft: menuMaxX);

        float guideRightX = canvasW + layout.GuideCard.X;
        float guideLeftX = guideRightX - layout.GuideCard.EffectiveWidth;
        float guideTopY = canvasH + layout.GuideCard.Y;
        float guideBottomY = guideTopY - layout.GuideCard.EffectiveHeight;

        Assert.True(guideLeftX >= menuMaxX + 11.9f, $"Rehber karti ({guideLeftX:0.#}) menuye ({menuMaxX}) carpti!");
        Assert.True(guideRightX < canvasW);
        Assert.True(guideBottomY >= 0f, $"Rehber karti ({guideBottomY:0.#}) ekranin altindan tasti!");

        float badgeLeftX = canvasW + layout.HudBadge.X - layout.HudBadge.EffectiveWidth;
        Assert.True(badgeLeftX > canvasW * 0.70f, $"F8 rozeti ({badgeLeftX:0.#}) orta pusula koridoruna girdi!");
        Assert.InRange(layout.ToastStack.Scale, 0.70f, 1.0f);
    }

    [Fact]
    public void ComputeLayout_WhenHudBadgeHidden_MovesToastStackHigher()
    {
        BarrelResponsiveLayoutResult withBadge = BarrelUiLayoutMath.ComputeLayout(1920f, 1080f, hudBadgeVisible: true, false, 0f);
        BarrelResponsiveLayoutResult withoutBadge = BarrelUiLayoutMath.ComputeLayout(1920f, 1080f, hudBadgeVisible: false, false, 0f);

        Assert.True(withoutBadge.ToastStack.Y > withBadge.ToastStack.Y);
        Assert.Equal(-16f, withoutBadge.ToastStack.Y);
    }

    [Fact]
    public void ComputeLayout_GuardsNaNAndExtremeTinySizes()
    {
        BarrelResponsiveLayoutResult res = BarrelUiLayoutMath.ComputeLayout(
            canvasWidth: float.NaN,
            canvasHeight: -100f,
            hudBadgeVisible: true,
            hasOccupiedMenuRightEdge: true,
            occupiedMenuMaxXFromLeft: float.PositiveInfinity);

        Assert.True(float.IsFinite(res.GuideCard.Width));
        Assert.True(float.IsFinite(res.GuideCard.Scale));
        Assert.True(res.GuideCard.EffectiveWidth > 0f);
        Assert.True(res.HudBadge.EffectiveWidth > 0f);
    }
}
