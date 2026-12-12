using System;
using System.Globalization;

namespace RaftSimplified.PlayerCompass.Core;

/// <summary>
/// LateUpdate döngüsünde sıfır string/GC tahsisi (0 B/frame) sağlamak için
/// derece ("0".."359"), mesafe ("0m".."999m", "1.0km".."9.9km") ve yön etiketlerini
/// başlangıçta tek sefer belleğe hazırlayan sabit arama tablosu.
/// </summary>
public static class CompassStringTable
{
    public const int DegreeBucketCount = 360;
    public const int MeterBucketCount = 1000;
    public const int KilometerTenthsMin = 10; // 1.0km
    public const int KilometerTenthsMax = 99; // 9.9km

    private const string FarDistanceFallback = "10km+";

    private static readonly string[] HeadingDegrees = BuildHeadingTable();
    private static readonly string[] MeterDistances = BuildMeterTable();
    private static readonly string[] KilometerDistances = BuildKilometerTable();

    // 0°, 15°, 30° ... 345° için 24 adet ana şerit etiketi
    private static readonly string[] TurkishMajorTickLabels =
    {
        "K", "15", "30", "KD", "60", "75",
        "D", "105", "120", "GD", "150", "165",
        "G", "195", "210", "GB", "240", "255",
        "B", "285", "300", "KB", "330", "345",
    };

    private static readonly string[] EnglishMajorTickLabels =
    {
        "N", "15", "30", "NE", "60", "75",
        "E", "105", "120", "SE", "150", "165",
        "S", "195", "210", "SW", "240", "255",
        "W", "285", "300", "NW", "330", "345",
    };

    // Raft ChunkPointType enum sırasına (0..14) birebir karşılık gelen sıfır-tahsisli radar etiketleri
    private static readonly string[] TurkishRadarLabels =
    {
        "Radar Sinyali",   // 0: None
        "Küçük Ada",       // 1: Landmark_Small
        "Büyük Ada",       // 2: Landmark_Big
        "Kaptan Adası",    // 3: Landmark_Pilot
        "Radyo Kulesi",    // 4: Landmark_RadioTower
        "Enkaz Sal",       // 5: Landmark_FloatingRaft
        "Sahipsiz Tekne",  // 6: Landmark_Boat
        "Radar Hedefi",    // 7: Landmark_Test
        "Vasagatan",       // 8: Landmark_Vasagatan
        "Balboa Adası",    // 9: Landmark_Balboa
        "Karavan Kasabası",// 10: Landmark_CaravanIsland
        "Tangaroa",        // 11: Landmark_Tangaroa
        "Varuna Noktası",  // 12: Landmark_VarunaPoint
        "Temperance",      // 13: Landmark_Temperance
        "Utopia",          // 14: Landmark_Utopia
    };

    private static readonly string[] EnglishRadarLabels =
    {
        "Radar Signal",
        "Small Island",
        "Large Island",
        "Pilot Island",
        "Radio Tower",
        "Wrecked Raft",
        "Abandoned Boat",
        "Radar Target",
        "Vasagatan",
        "Balboa Island",
        "Caravan Town",
        "Tangaroa",
        "Varuna Point",
        "Temperance",
        "Utopia",
    };

    public static string GetRaftLabel(bool useTurkish) => useTurkish ? "Sal" : "Raft";

    public static string GetQuickPingLabel(bool useTurkish) => useTurkish ? "İşaret" : "Ping";

    public static string GetFallbackPlayerLabel(int slotIndex, bool useTurkish)
    {
        return (slotIndex & 7) switch
        {
            0 => useTurkish ? "Oyuncu 1" : "Player 1",
            1 => useTurkish ? "Oyuncu 2" : "Player 2",
            2 => useTurkish ? "Oyuncu 3" : "Player 3",
            3 => useTurkish ? "Oyuncu 4" : "Player 4",
            4 => useTurkish ? "Oyuncu 5" : "Player 5",
            5 => useTurkish ? "Oyuncu 6" : "Player 6",
            6 => useTurkish ? "Oyuncu 7" : "Player 7",
            _ => useTurkish ? "Oyuncu 8" : "Player 8",
        };
    }

    public static string GetRadarLandmarkLabel(int chunkPointTypeId, bool useTurkish)
    {
        string[] table = useTurkish ? TurkishRadarLabels : EnglishRadarLabels;
        if ((uint)chunkPointTypeId < (uint)table.Length)
        {
            return table[chunkPointTypeId];
        }

        return table[0];
    }

    /// <summary>
    /// 0..359 derece kovası için önceden oluşturulmuş metni döndürür (0 B tahsis).
    /// </summary>
    public static string GetHeadingByBucket(int degreeBucket)
    {
        int normalized = ((degreeBucket % DegreeBucketCount) + DegreeBucketCount) % DegreeBucketCount;
        return HeadingDegrees[normalized];
    }

    /// <summary>
    /// Ham açı değerini en yakın tam dereceye (0..359) yuvarlayıp önbellekten döndürür.
    /// </summary>
    public static string FormatHeading(float headingDegrees)
    {
        int bucket = CompassMath.HeadingToDisplayBucket(headingDegrees);
        return HeadingDegrees[bucket];
    }

    /// <summary>
    /// Mesafeyi bir tamsayı kova anahtarına dönüştürür:
    /// 0..999 => metre kovası (0m..999m)
    /// 1010..1099 => kilometre onda-bir kovası (1.0km..9.9km)
    /// 2000 => 10km+
    /// Böylece UI bileşeni yalnızca kova değiştiğinde TMP_Text referansını günceller.
    /// </summary>
    public static int DistanceToBucketKey(float distanceMeters)
    {
        if (float.IsNaN(distanceMeters) || distanceMeters <= 0f)
        {
            return 0;
        }

        if (float.IsPositiveInfinity(distanceMeters) || distanceMeters >= 9950f)
        {
            return 2000;
        }

        int roundedMeters = (int)MathF.Round(distanceMeters, MidpointRounding.AwayFromZero);
        if (roundedMeters < MeterBucketCount)
        {
            return roundedMeters;
        }

        int tenthsKm = (int)MathF.Round(distanceMeters / 100f, MidpointRounding.AwayFromZero);
        if (tenthsKm < KilometerTenthsMin)
        {
            tenthsKm = KilometerTenthsMin;
        }

        if (tenthsKm > KilometerTenthsMax)
        {
            return 2000;
        }

        return 1000 + tenthsKm;
    }

    public static string GetDistanceByBucketKey(int bucketKey)
    {
        if (bucketKey <= 0)
        {
            return MeterDistances[0];
        }

        if (bucketKey < MeterBucketCount)
        {
            return MeterDistances[bucketKey];
        }

        int tenthsKm = bucketKey - 1000;
        if (tenthsKm >= KilometerTenthsMin && tenthsKm <= KilometerTenthsMax)
        {
            return KilometerDistances[tenthsKm - KilometerTenthsMin];
        }

        return FarDistanceFallback;
    }

    public static string FormatDistance(float distanceMeters)
    {
        return GetDistanceByBucketKey(DistanceToBucketKey(distanceMeters));
    }

    /// <summary>
    /// 15° adımlı ana pusula şeridi etiketini döndürür (degree = 0, 15, 30, ..., 345).
    /// </summary>
    public static string GetMajorTickLabel(int degreeMultipleOfFifteen, bool useTurkish)
    {
        int normalized = ((degreeMultipleOfFifteen % 360) + 360) % 360;
        int index = (normalized / 15) % 24;
        return useTurkish ? TurkishMajorTickLabels[index] : EnglishMajorTickLabels[index];
    }

    private static string[] BuildHeadingTable()
    {
        var table = new string[DegreeBucketCount];
        for (int i = 0; i < DegreeBucketCount; i++)
        {
            table[i] = i.ToString(CultureInfo.InvariantCulture);
        }

        return table;
    }

    private static string[] BuildMeterTable()
    {
        var table = new string[MeterBucketCount];
        for (int i = 0; i < MeterBucketCount; i++)
        {
            table[i] = string.Concat(i.ToString(CultureInfo.InvariantCulture), "m");
        }

        return table;
    }

    private static string[] BuildKilometerTable()
    {
        int count = KilometerTenthsMax - KilometerTenthsMin + 1;
        var table = new string[count];
        for (int i = 0; i < count; i++)
        {
            int tenths = KilometerTenthsMin + i;
            int whole = tenths / 10;
            int frac = tenths % 10;
            table[i] = string.Format(
                CultureInfo.InvariantCulture,
                "{0}.{1}km",
                whole,
                frac);
        }

        return table;
    }
}
