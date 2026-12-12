using System;

namespace RaftSimplified.PlayerCompass.Core;

public enum CompassMarkerKind : byte
{
    RemotePlayer = 0,
    Raft = 1,
    QuickPing = 2,
    ReceiverTarget = 3,
    CustomPin = 4,
}

/// <summary>
/// Sabit boyutlu dizi üzerinde yığın (heap) tahsisi yapmadan işlenen hedef işaretleyici verisi.
/// </summary>
public struct MarkerLayoutItem
{
    public int StableId;
    public CompassMarkerKind Kind;
    public string Label;
    public int DistanceBucketKey;
    public float DistanceMeters;

    /// <summary>Pusula şeridi üzerindeki gerçek kerteriz X konumu (ok/pip her zaman buraya oturur).</summary>
    public float AnchorX;

    /// <summary>Çakışma çözücü sonrası isim+mesafe etiketinin yatay merkezi.</summary>
    public float ResolvedLabelX;

    /// <summary>Çakışma çözücü sonrası dikey basamak indeksi (0 = üst satır, 1 = ikinci satır, 2 = üçüncü satır).</summary>
    public int RowIndex;

    /// <summary>Çakışma çözücü sonrası dikey piksel ofseti (0 veya negatif).</summary>
    public float ResolvedLabelOffsetY;

    public float Alpha;
    public bool IsEdgeClamped;

    // Harici mod pinleri (örn. SeaChart) için saf C# renk & ikon meta verisi
    public byte CustomIconVariant;
    public bool HasCustomTint;
    public byte TintR;
    public byte TintG;
    public byte TintB;
    public byte TintA;
}

/// <summary>
/// Aynı yönde bulunan birden fazla takım arkadaşı veya hedef etiketinin üst üste binip
/// okunmaz hale gelmesini önleyen, sıfır GC tahsisli (0 B/frame) yatay yayma + dikey kademelendirme çözücüsü.
/// </summary>
public static class CompassMarkerLayoutSolver
{
    public const int MaxSupportedRows = 3;

    /// <summary>
    /// <paramref name="items"/> dizisinin ilk <paramref name="count"/> elemanını yerinde (in-place)
    /// soldan sağa sıralar, yakın etiketleri nazikçe yatayda ayırır ve hala çakışanları alt satıra kademelendirir.
    /// </summary>
    public static void Solve(
        MarkerLayoutItem[] items,
        int count,
        float minHorizontalSeparationPx = 68f,
        float maxHorizontalNudgePx = 18f,
        float verticalRowStepPx = 30f,
        float halfTapeWidthPx = 370f)
    {
        if (items == null || count <= 0)
        {
            return;
        }

        int n = Math.Min(count, items.Length);
        float safeMinSep = MathF.Max(16f, minHorizontalSeparationPx);
        float safeMaxNudge = MathF.Max(0f, maxHorizontalNudgePx);
        float safeRowStep = MathF.Max(12f, verticalRowStepPx);
        float safeBound = MathF.Max(40f, halfTapeWidthPx + safeMaxNudge);

        // 1) Yerinde kararlı eklemeli sıralama (n <= 16 için ~20ns, 0 B heap tahsisi)
        for (int i = 1; i < n; i++)
        {
            MarkerLayoutItem key = items[i];
            int j = i - 1;
            while (j >= 0 && CompareByAnchorThenStableId(items[j], key) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }

            items[j + 1] = key;
        }

        for (int i = 0; i < n; i++)
        {
            items[i].ResolvedLabelX = Math.Clamp(items[i].AnchorX, -safeBound, safeBound);
            items[i].RowIndex = 0;
            items[i].ResolvedLabelOffsetY = 0f;
        }

        if (n == 1)
        {
            return;
        }

        // 2) Nazik yatay yayma (2 geçişli simetrik itme, her etiket kendi AnchorX'inden en fazla ±safeMaxNudge kayar)
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < n - 1; i++)
            {
                float gap = items[i + 1].ResolvedLabelX - items[i].ResolvedLabelX;
                if (gap >= safeMinSep)
                {
                    continue;
                }

                float push = (safeMinSep - gap) * 0.5f;
                float leftCandidate = items[i].ResolvedLabelX - push;
                float rightCandidate = items[i + 1].ResolvedLabelX + push;

                items[i].ResolvedLabelX = ClampAroundAnchor(leftCandidate, items[i].AnchorX, safeMaxNudge, safeBound);
                items[i + 1].ResolvedLabelX = ClampAroundAnchor(rightCandidate, items[i + 1].AnchorX, safeMaxNudge, safeBound);
            }
        }

        // 3) Yatay yaymaya rağmen hala birbirine çok yakın olan (neredeyse aynı kerterizdeki) etiketleri dikeyde kademelendir
        // Yığın üzerinde sabit 3 elemanlı son-X takibi (0 B tahsis!)
        float rowLastX0 = -1e9f;
        float rowLastX1 = -1e9f;
        float rowLastX2 = -1e9f;
        float rowClearance = safeMinSep * 0.88f;

        for (int i = 0; i < n; i++)
        {
            float x = items[i].ResolvedLabelX;
            int chosenRow;

            if (x - rowLastX0 >= rowClearance)
            {
                chosenRow = 0;
                rowLastX0 = x;
            }
            else if (x - rowLastX1 >= rowClearance)
            {
                chosenRow = 1;
                rowLastX1 = x;
            }
            else if (x - rowLastX2 >= rowClearance)
            {
                chosenRow = 2;
                rowLastX2 = x;
            }
            else
            {
                // 4+ oyuncu tam üst üste aynı derecedeyse en ferah satırı seç
                float d0 = x - rowLastX0;
                float d1 = x - rowLastX1;
                float d2 = x - rowLastX2;
                if (d0 >= d1 && d0 >= d2)
                {
                    chosenRow = 0;
                    rowLastX0 = x;
                }
                else if (d1 >= d2)
                {
                    chosenRow = 1;
                    rowLastX1 = x;
                }
                else
                {
                    chosenRow = 2;
                    rowLastX2 = x;
                }
            }

            // Üst satır dışındaki kademelerde gereksiz yatay kaymayı azaltıp ok hizasına yaklaştır
            if (chosenRow > 0)
            {
                items[i].ResolvedLabelX = ClampAroundAnchor(
                    (items[i].AnchorX * 0.65f) + (items[i].ResolvedLabelX * 0.35f),
                    items[i].AnchorX,
                    safeMaxNudge,
                    safeBound);

                if (chosenRow == 1)
                {
                    rowLastX1 = items[i].ResolvedLabelX;
                }
                else
                {
                    rowLastX2 = items[i].ResolvedLabelX;
                }
            }

            items[i].RowIndex = chosenRow;
            items[i].ResolvedLabelOffsetY = -chosenRow * safeRowStep;
        }
    }

    private static float ClampAroundAnchor(float candidateX, float anchorX, float maxNudge, float hardBound)
    {
        float minX = MathF.Max(-hardBound, anchorX - maxNudge);
        float maxX = MathF.Min(hardBound, anchorX + maxNudge);
        return Math.Clamp(candidateX, minX, maxX);
    }

    private static int CompareByAnchorThenStableId(in MarkerLayoutItem a, in MarkerLayoutItem b)
    {
        int cmp = a.AnchorX.CompareTo(b.AnchorX);
        if (cmp != 0)
        {
            return cmp;
        }

        int kindCmp = ((int)a.Kind).CompareTo((int)b.Kind);
        if (kindCmp != 0)
        {
            return kindCmp;
        }

        return a.StableId.CompareTo(b.StableId);
    }
}
