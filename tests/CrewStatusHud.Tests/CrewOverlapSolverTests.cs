using System;
using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewOverlapSolverTests
{
    [Theory]
    [InlineData(100.1f, 100.0f)]
    [InlineData(100.26f, 100.5f)]
    [InlineData(100.74f, 100.5f)]
    [InlineData(100.80f, 101.0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    public void SnapHalfPixel_RoundsPredictably(float input, float expected)
    {
        Assert.Equal(expected, CrewOverlapSolver.SnapHalfPixel(input), 3);
    }

    [Fact]
    public void ClampToCanvasRect_KeepsWidgetsInsideUltrawideAnd4By3Bounds()
    {
        float x = -40f;
        float y = 2000f;
        CrewOverlapSolver.ClampToCanvasRect(ref x, ref y, halfWidth: 90f, halfHeight: 26f, rectWidth: 2560f, rectHeight: 1080f);

        Assert.Equal(108f, x, 2);   // 90 + 18 leftMargin
        Assert.Equal(1034f, y, 2);  // 1080 - 26 - 20 topMargin

        float xRight = 1500f;
        float yBottom = 5f;
        CrewOverlapSolver.ClampToCanvasRect(ref xRight, ref yBottom, halfWidth: 90f, halfHeight: 26f, rectWidth: 1440f, rectHeight: 1080f);
        Assert.Equal(1332f, xRight, 2); // 1440 - 90 - 18
        Assert.Equal(40f, yBottom, 2);  // 26 + 14
    }

    [Fact]
    public void Resolve_SeparatesOverlappingCrewWidgetsAndSnapsHalfPixel()
    {
        Span<CrewScreenPlacement> placements = stackalloc CrewScreenPlacement[2];
        placements[0] = new CrewScreenPlacement
        {
            EntityId = 1,
            X = 960.2f,
            Y = 540.3f,
            Width = 172f,
            Height = 52f,
            Depth = 5.0f,
            PriorityScore = 500f,
        };
        placements[1] = new CrewScreenPlacement
        {
            EntityId = 2,
            X = 965.7f,
            Y = 542.1f,
            Width = 172f,
            Height = 52f,
            Depth = 12.0f,
            PriorityScore = 400f,
        };

        CrewOverlapSolver.Resolve(placements, 2, minScreenY: 32f, maxScreenY: 1044f);

        // Daha yakın olan Entity #1 sabitlenir, arkadaki Entity #2 dikeyde yukarı kayar
        Assert.Equal(1, placements[0].EntityId);
        Assert.Equal(540.5f, placements[0].Y, 2);
        Assert.True(placements[1].Y - placements[0].Y >= 52f + CrewOverlapSolver.DefaultVerticalPadding - 0.5f);

        // Yarım piksel hizalaması
        Assert.Equal(0f, (placements[0].X * 2f) % 1f, 3);
        Assert.Equal(0f, (placements[1].Y * 2f) % 1f, 3);
    }

    [Fact]
    public void Resolve_LeavesHorizontallySeparatedWidgetsAtOriginalHeight()
    {
        Span<CrewScreenPlacement> placements = stackalloc CrewScreenPlacement[2];
        placements[0] = new CrewScreenPlacement { EntityId = 1, X = 400f, Y = 500f, Width = 160f, Height = 50f, Depth = 5f, PriorityScore = 100f };
        placements[1] = new CrewScreenPlacement { EntityId = 2, X = 900f, Y = 500f, Width = 160f, Height = 50f, Depth = 8f, PriorityScore = 100f };

        CrewOverlapSolver.Resolve(placements, 2, minScreenY: 32f, maxScreenY: 1044f);
        Assert.Equal(500f, placements[0].Y, 2);
        Assert.Equal(500f, placements[1].Y, 2);
    }
}
