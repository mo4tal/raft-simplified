using System;
using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class ScreenOverlapSolverTests
{
    [Fact]
    public void StackedMobsBehindEachOther_AreSeparatedVerticallyWithoutMovingFrontAnchor()
    {
        Span<ScreenBarPlacement> bars = stackalloc ScreenBarPlacement[3];
        bars[0] = new ScreenBarPlacement { EntityId = 10, X = 960.12f, Y = 540.23f, Width = 148f, Height = 36f, Depth = 22f, PriorityScore = 700f };
        bars[1] = new ScreenBarPlacement { EntityId = 20, X = 964.80f, Y = 542.10f, Width = 148f, Height = 36f, Depth = 8f, PriorityScore = 900f };
        bars[2] = new ScreenBarPlacement { EntityId = 30, X = 958.40f, Y = 541.00f, Width = 148f, Height = 36f, Depth = 15f, PriorityScore = 800f };

        ScreenOverlapSolver.Resolve(bars, count: 3, minScreenY: 20f, maxScreenY: 1040f, verticalPadding: 5f);

        // En öndeki (Depth = 8, EntityId = 20) ilk sıraya yerleşmeli ve kendi orijinal Y konumuna (yarım piksel yuvarlanmış) sabit kalmalı
        Assert.Equal(20, bars[0].EntityId);
        Assert.Equal(542.0f, bars[0].Y, 3);

        // Diğer iki bar üst üste binmeden en az (36 + 5) = 41px dikey aralıkla yukarı istiflenmeli
        Assert.True(bars[1].Y - bars[0].Y >= 41f - 0.5f);
        Assert.True(bars[2].Y - bars[1].Y >= 41f - 0.5f);

        // Tüm koordinatlar yarım piksele tam oturmalı (2 ile çarpımı tam sayı olmalı)
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(MathF.Round(bars[i].X * 2f), bars[i].X * 2f, 3);
            Assert.Equal(MathF.Round(bars[i].Y * 2f), bars[i].Y * 2f, 3);
        }
    }

    [Fact]
    public void HorizontallySeparatedBars_DoNotPushEachOtherVertically()
    {
        Span<ScreenBarPlacement> bars = stackalloc ScreenBarPlacement[2];
        bars[0] = new ScreenBarPlacement { EntityId = 1, X = 400f, Y = 500f, Width = 148f, Height = 36f, Depth = 10f, PriorityScore = 800f };
        bars[1] = new ScreenBarPlacement { EntityId = 2, X = 750f, Y = 500f, Width = 148f, Height = 36f, Depth = 14f, PriorityScore = 700f };

        ScreenOverlapSolver.Resolve(bars, count: 2, minScreenY: 20f, maxScreenY: 1040f);

        Assert.Equal(500f, bars[0].Y, 3);
        Assert.Equal(500f, bars[1].Y, 3);
    }

    [Fact]
    public void EdgeClampedBarsAtRightBorder_StillSeparateCleanlyWithinCanvasBounds()
    {
        Span<ScreenBarPlacement> bars = stackalloc ScreenBarPlacement[2];
        bars[0] = new ScreenBarPlacement { EntityId = 10, X = 1810f, Y = 400f, Width = 188f, Height = 30f, Depth = 12f, PriorityScore = 800f };
        bars[1] = new ScreenBarPlacement { EntityId = 20, X = 1810f, Y = 402f, Width = 128f, Height = 30f, Depth = 15f, PriorityScore = 700f };

        ScreenOverlapSolver.Resolve(bars, count: 2, minScreenY: 26f, maxScreenY: 1044f);

        Assert.Equal(400f, bars[0].Y, 3);
        Assert.True(bars[1].Y - bars[0].Y >= 35f - 0.5f);
        Assert.InRange(bars[1].Y, 26f, 1044f);
    }
}
