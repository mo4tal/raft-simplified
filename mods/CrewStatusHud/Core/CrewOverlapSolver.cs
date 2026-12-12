using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Ekran uzayında tek bir co-op oyuncu widget yerleşim kutusu.
/// </summary>
public struct CrewScreenPlacement
{
    public int EntityId;
    public float X;
    public float Y;
    public float Width;
    public float Height;
    public float Depth;
    public float PriorityScore;
}

/// <summary>
/// Üst üste binen ekip durumu widget'larını dikey eksende ayrıştıran, <c>_canvasRect.rect</c>
/// sınırlarına kırpan ve alt-piksel bulanıklığını önlemek için yarım piksele oturtan sıfır tahsisatlı çözücü.
/// </summary>
public static class CrewOverlapSolver
{
    public const float DefaultVerticalPadding = 6f;
    public const float DefaultHorizontalPadding = 12f;
    public const float DefaultMaxVerticalShift = 132f;

    public static float SnapHalfPixel(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return MathF.Round(value * 2f) * 0.5f;
    }

    public static void ClampToCanvasRect(
        ref float x,
        ref float y,
        float halfWidth,
        float halfHeight,
        float rectWidth,
        float rectHeight,
        float leftMargin = 18f,
        float rightMargin = 18f,
        float bottomMargin = 14f,
        float topMargin = 20f)
    {
        float safeW = Math.Max(64f, rectWidth);
        float safeH = Math.Max(64f, rectHeight);

        float minX = halfWidth + Math.Max(0f, leftMargin);
        float maxX = Math.Max(minX, safeW - halfWidth - Math.Max(0f, rightMargin));

        float minY = halfHeight + Math.Max(0f, bottomMargin);
        float maxY = Math.Max(minY, safeH - halfHeight - Math.Max(0f, topMargin));

        x = Math.Clamp(x, minX, maxX);
        y = Math.Clamp(y, minY, maxY);
    }

    public static void Resolve(
        Span<CrewScreenPlacement> placements,
        int count,
        float minScreenY,
        float maxScreenY,
        float verticalPadding = DefaultVerticalPadding,
        float horizontalPadding = DefaultHorizontalPadding,
        float maxVerticalShift = DefaultMaxVerticalShift)
    {
        int n = Math.Min(count, placements.Length);
        if (n <= 0)
        {
            return;
        }

        for (int i = 1; i < n; i++)
        {
            CrewScreenPlacement key = placements[i];
            int j = i - 1;
            while (j >= 0 && ComesAfterAnchorOrder(in placements[j], in key))
            {
                placements[j + 1] = placements[j];
                j--;
            }

            placements[j + 1] = key;
        }

        float safeMaxY = Math.Max(minScreenY + 16f, maxScreenY);
        for (int i = 0; i < n; i++)
        {
            float baseY = placements[i].Y;
            float candidateY = baseY;
            float maxAllowedY = Math.Min(safeMaxY, baseY + Math.Max(12f, maxVerticalShift));

            for (int pass = 0; pass < 2; pass++)
            {
                bool moved = false;
                for (int j = 0; j < i; j++)
                {
                    float halfWidthSum = (placements[i].Width + placements[j].Width) * 0.5f + horizontalPadding;
                    if (MathF.Abs(placements[i].X - placements[j].X) >= halfWidthSum)
                    {
                        continue;
                    }

                    float minGapY = (placements[i].Height + placements[j].Height) * 0.5f + verticalPadding;
                    float dy = candidateY - placements[j].Y;
                    if (MathF.Abs(dy) < minGapY)
                    {
                        candidateY = placements[j].Y + minGapY;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            candidateY = Math.Clamp(candidateY, minScreenY, maxAllowedY);
            placements[i].X = SnapHalfPixel(placements[i].X);
            placements[i].Y = SnapHalfPixel(candidateY);
        }
    }

    private static bool ComesAfterAnchorOrder(in CrewScreenPlacement left, in CrewScreenPlacement right)
    {
        float depthDiff = left.Depth - right.Depth;
        if (MathF.Abs(depthDiff) > 0.35f)
        {
            return depthDiff > 0f;
        }

        if (MathF.Abs(left.PriorityScore - right.PriorityScore) > 0.01f)
        {
            return left.PriorityScore < right.PriorityScore;
        }

        return left.EntityId > right.EntityId;
    }
}
