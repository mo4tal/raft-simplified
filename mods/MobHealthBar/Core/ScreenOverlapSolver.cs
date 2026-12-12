using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Ekran uzayında tek bir can barının yerleşim kutusu (önceden ayrılmış dizide yerinde işlenir).
/// </summary>
public struct ScreenBarPlacement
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
/// Üst üste binen ekran uzayı can barlarını dikey eksende nazikçe ayrıştıran ve
/// alt-piksel bulanıklığını önlemek için yarım/tam piksele oturtan sıfır tahsisatlı çözücü.
/// </summary>
public static class ScreenOverlapSolver
{
    public const float DefaultVerticalPadding = 5f;
    public const float DefaultHorizontalPadding = 8f;
    public const float DefaultMaxVerticalShift = 96f;

    public static float SnapHalfPixel(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return MathF.Round(value * 2f) * 0.5f;
    }

    public static float SnapWholePixel(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return MathF.Round(value);
    }

    /// <summary>
    /// <paramref name="placements"/> dizisinin ilk <paramref name="count"/> elemanını yerinde (0 B tahsisat)
    /// işleyerek çakışan barları dikeyde ayrıştırır ve yarım piksele hizalar.
    /// Daha yakın (veya daha yüksek öncelikli) yaratığın barı kendi baş üstü konumunda sabit kalır,
    /// arkadaki bar yukarı doğru kaydırılır.
    /// </summary>
    public static void Resolve(
        Span<ScreenBarPlacement> placements,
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

        // Küçük N (<= 24) için yerinde insertion sort: önce yüksek öncelik / yakın derinlik sabitlenir
        for (int i = 1; i < n; i++)
        {
            ScreenBarPlacement key = placements[i];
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

            // 2 geçişli çakışma giderme: sabitlenmiş önceki kutularla (0..i-1) dikey çakışma varsa yukarı ötele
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

    private static bool ComesAfterAnchorOrder(in ScreenBarPlacement left, in ScreenBarPlacement right)
    {
        // Daha yakın (Depth küçük) olan altta sabit kalır; eşit mesafede yüksek öncelikli ve kararlı EntityId kazanır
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
