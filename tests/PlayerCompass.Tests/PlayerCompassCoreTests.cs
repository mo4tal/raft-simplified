using RaftSimplified.PlayerCompass.Core;
using Xunit;

namespace PlayerCompass.Tests;

public class PlayerCompassCoreTests
{
    [Theory]
    [InlineData(-1080f, 0f)]
    [InlineData(-725f, 355f)]
    [InlineData(-360f, 0f)]
    [InlineData(-180f, 180f)]
    [InlineData(-45f, 315f)]
    [InlineData(-0.25f, 359.75f)]
    [InlineData(0f, 0f)]
    [InlineData(170f, 170f)]
    [InlineData(360f, 0f)]
    [InlineData(720f, 0f)]
    [InlineData(1080f, 0f)]
    [InlineData(1250f, 170f)]
    public void NormalizeAngle360_WrapsMultiTurnNegativeAndPositiveAnglesIntoZeroTo360(
        float input,
        float expected)
    {
        float actual = CompassMath.NormalizeAngle360(input);

        Assert.InRange(actual, 0f, 359.9999f);
        Assert.InRange(actual, expected - 0.001f, expected + 0.001f);
    }

    [Fact]
    public void NormalizeAngle360_GuardsNaNInfinityAndFloatingBoundaryNear360()
    {
        Assert.Equal(0f, CompassMath.NormalizeAngle360(float.NaN));
        Assert.Equal(0f, CompassMath.NormalizeAngle360(float.PositiveInfinity));
        Assert.Equal(0f, CompassMath.NormalizeAngle360(float.NegativeInfinity));

        // -1e-8f + 360f float hassasiyetinde tam 360f üretebileceği için 0f'a katlanmalı
        float tinyNegative = CompassMath.NormalizeAngle360(-1e-8f);
        Assert.True(tinyNegative >= 0f && tinyNegative < 360f);

        for (int deg = -1080; deg <= 1080; deg++)
        {
            float norm = CompassMath.NormalizeAngle360(deg);
            Assert.True(norm >= 0f && norm < 360f, $"Açı aralık dışı: {deg} -> {norm}");
        }
    }

    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(350f, 10f, 20f)]
    [InlineData(10f, 350f, -20f)]
    [InlineData(170f, 90f, -80f)]   // Referans görsel: 170 bakışında E (90) solda (-80°)
    [InlineData(170f, 180f, 10f)]   // Referans görsel: 170 bakışında S (180) hafif sağda (+10°)
    [InlineData(170f, 270f, 100f)]  // Referans görsel: 170 bakışında W (270) sağda (+100°)
    [InlineData(90f, 270f, 180f)]
    [InlineData(-350f, 710f, -20f)]
    public void ShortestSignedDeltaDegrees_ComputesExactSignedShortestArc(
        float currentHeading,
        float targetBearing,
        float expectedDelta)
    {
        float actual = CompassMath.ShortestSignedDeltaDegrees(currentHeading, targetBearing);

        Assert.InRange(actual, -180f, 180f);
        Assert.InRange(actual, expectedDelta - 0.001f, expectedDelta + 0.001f);
    }

    [Fact]
    public void ComputeHeadingFromVectors_MatchesRaftCoordinateAxesAndHandlesVerticalPitch()
    {
        // +Z = 0° (Kuzey), +X = 90° (Doğu), -Z = 180° (Güney), -X = 270° (Batı)
        Assert.InRange(CompassMath.ComputeHeadingFromVectors(0f, 0f, 1f), 0f, 0.001f);
        Assert.InRange(CompassMath.ComputeHeadingFromVectors(1f, 0f, 0f), 89.999f, 90.001f);
        Assert.InRange(CompassMath.ComputeHeadingFromVectors(0f, 0f, -1f), 179.999f, 180.001f);
        Assert.InRange(CompassMath.ComputeHeadingFromVectors(-1f, 0f, 0f), 269.999f, 270.001f);

        // Tam aşağı (+90° pitch: forward = (0, -1, 0), up = Doğu (+1, 0, 0)) -> gimbal flip olmadan 90° döner
        float downEast = CompassMath.ComputeHeadingFromVectors(0f, -1f, 0f, upX: 1f, upZ: 0f);
        Assert.InRange(downEast, 89.999f, 90.001f);

        // Tam yukarı (-90° pitch: forward = (0, +1, 0), up = Batı (-1, 0, 0) iken gerçek yön Doğu (+1, 0, 0))
        float upEast = CompassMath.ComputeHeadingFromVectors(0f, 1f, 0f, upX: -1f, upZ: 0f);
        Assert.InRange(upEast, 89.999f, 90.001f);
    }

    [Fact]
    public void ComputeEdgeAlpha_IsOneInCenterSmoothlyMonotonicInFadeBandAndZeroAtEdges()
    {
        Assert.Equal(1f, CompassMath.ComputeEdgeAlpha(0f, 0.66f));
        Assert.Equal(1f, CompassMath.ComputeEdgeAlpha(0.50f, 0.66f));
        Assert.Equal(1f, CompassMath.ComputeEdgeAlpha(-0.66f, 0.66f));
        Assert.Equal(0f, CompassMath.ComputeEdgeAlpha(1.0f, 0.66f));
        Assert.Equal(0f, CompassMath.ComputeEdgeAlpha(-1.25f, 0.66f));
        Assert.Equal(0f, CompassMath.ComputeEdgeAlpha(float.NaN, 0.66f));

        // Simetri ve kesin monoton azalma kontrolü
        float prev = 1f;
        for (int step = 67; step <= 100; step++)
        {
            float x = step / 100f;
            float right = CompassMath.ComputeEdgeAlpha(x, 0.66f);
            float left = CompassMath.ComputeEdgeAlpha(-x, 0.66f);

            Assert.Equal(right, left, precision: 5);
            Assert.True(right <= prev + 1e-6f, $"Monotonluk bozuldu: x={x}, prev={prev}, cur={right}");
            prev = right;
        }

        // Orta noktada Hermite smoothstep tam 0.5 olmalı
        float mid = CompassMath.ComputeEdgeAlpha(0.83f, 0.66f);
        Assert.InRange(mid, 0.499f, 0.501f);
    }

    [Fact]
    public void CompassStringTable_ReturnsPreCachedZeroAllocationStringsForAllHeadingsAndDistances()
    {
        // 359.6° -> "0" yuvarlanmalı ("360" olmamalı!)
        Assert.Equal("0", CompassStringTable.FormatHeading(359.6f));
        Assert.Equal("0", CompassStringTable.FormatHeading(0.2f));
        Assert.Equal("170", CompassStringTable.FormatHeading(170.3f));
        Assert.Equal("359", CompassStringTable.FormatHeading(359.4f));

        // Aynı derece/mesafe tekrar istendiğinde birebir AYNI string referansı dönmeli (0 B heap tahsisi kanıtı)
        Assert.Same(CompassStringTable.FormatHeading(170.1f), CompassStringTable.FormatHeading(170.4f));
        Assert.Same(CompassStringTable.FormatDistance(24.1f), CompassStringTable.FormatDistance(24.4f));
        Assert.Same(CompassStringTable.FormatDistance(1420f), CompassStringTable.FormatDistance(1440f));

        Assert.Equal("0m", CompassStringTable.FormatDistance(0f));
        Assert.Equal("0m", CompassStringTable.FormatDistance(-15f));
        Assert.Equal("24m", CompassStringTable.FormatDistance(24.2f));
        Assert.Equal("101m", CompassStringTable.FormatDistance(101.1f));
        Assert.Equal("999m", CompassStringTable.FormatDistance(999.4f));
        Assert.Equal("1.0km", CompassStringTable.FormatDistance(999.6f));
        Assert.Equal("1.0km", CompassStringTable.FormatDistance(1040f));
        Assert.Equal("2.5km", CompassStringTable.FormatDistance(2510f));
        Assert.Equal("9.9km", CompassStringTable.FormatDistance(9920f));
        Assert.Equal("10km+", CompassStringTable.FormatDistance(10500f));
    }

    [Fact]
    public void CompassStringTable_SupportsTurkishAndEnglishCardinalsAndRadarLandmarks()
    {
        Assert.Equal("K", CompassStringTable.GetMajorTickLabel(0, useTurkish: true));
        Assert.Equal("KD", CompassStringTable.GetMajorTickLabel(45, useTurkish: true));
        Assert.Equal("D", CompassStringTable.GetMajorTickLabel(90, useTurkish: true));
        Assert.Equal("GD", CompassStringTable.GetMajorTickLabel(135, useTurkish: true));
        Assert.Equal("G", CompassStringTable.GetMajorTickLabel(180, useTurkish: true));
        Assert.Equal("GB", CompassStringTable.GetMajorTickLabel(225, useTurkish: true));
        Assert.Equal("B", CompassStringTable.GetMajorTickLabel(270, useTurkish: true));
        Assert.Equal("KB", CompassStringTable.GetMajorTickLabel(315, useTurkish: true));
        Assert.Equal("195", CompassStringTable.GetMajorTickLabel(195, useTurkish: true));

        Assert.Equal("N", CompassStringTable.GetMajorTickLabel(0, useTurkish: false));
        Assert.Equal("NE", CompassStringTable.GetMajorTickLabel(45, useTurkish: false));
        Assert.Equal("E", CompassStringTable.GetMajorTickLabel(90, useTurkish: false));
        Assert.Equal("S", CompassStringTable.GetMajorTickLabel(180, useTurkish: false));
        Assert.Equal("W", CompassStringTable.GetMajorTickLabel(270, useTurkish: false));

        Assert.Equal("Radar Sinyali", CompassStringTable.GetRadarLandmarkLabel(0, useTurkish: true));
        Assert.Equal("Radyo Kulesi", CompassStringTable.GetRadarLandmarkLabel(4, useTurkish: true));
        Assert.Equal("Enkaz Sal", CompassStringTable.GetRadarLandmarkLabel(5, useTurkish: true));
        Assert.Equal("Sahipsiz Tekne", CompassStringTable.GetRadarLandmarkLabel(6, useTurkish: true));
        Assert.Equal("Radar Hedefi", CompassStringTable.GetRadarLandmarkLabel(7, useTurkish: true));
        Assert.Equal("Balboa Adası", CompassStringTable.GetRadarLandmarkLabel(9, useTurkish: true));
        Assert.Equal("Karavan Kasabası", CompassStringTable.GetRadarLandmarkLabel(10, useTurkish: true));
        Assert.Equal("Tangaroa", CompassStringTable.GetRadarLandmarkLabel(11, useTurkish: true));
        Assert.Equal("Varuna Noktası", CompassStringTable.GetRadarLandmarkLabel(12, useTurkish: true));
        Assert.Equal("Utopia", CompassStringTable.GetRadarLandmarkLabel(14, useTurkish: true));
        Assert.Equal("Radar Sinyali", CompassStringTable.GetRadarLandmarkLabel(999, useTurkish: true));
        Assert.Equal("Radio Tower", CompassStringTable.GetRadarLandmarkLabel(4, useTurkish: false));
        Assert.Equal("Balboa Island", CompassStringTable.GetRadarLandmarkLabel(9, useTurkish: false));
        Assert.Equal("Caravan Town", CompassStringTable.GetRadarLandmarkLabel(10, useTurkish: false));
    }

    [Fact]
    public void RaftMarkerHysteresis_PreventsBoundaryFlickerBetween19Point9And20Point1Meters()
    {
        var hysteresis = new RaftMarkerHysteresis();

        // 19.9m'de henüz 20m eşiği geçilmediği için kapalı kalmalı
        for (int i = 0; i < 10; i++)
        {
            float a = hysteresis.Update(19.9f, isStandingOnRaft: false, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
            Assert.False(hysteresis.IsLatchedVisible);
            Assert.Equal(0f, a);
        }

        // 20.1m'ye çıkıldığında kilitlenmeli (latched = true) ve yumuşakça alfa artmalı
        hysteresis.Update(20.1f, isStandingOnRaft: false, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
        Assert.True(hysteresis.IsLatchedVisible);
        Assert.True(hysteresis.CurrentAlpha > 0f);

        // 19.9m <-> 20.1m hatta 17.5m arasında dalgalansa bile ASLA titreşip kapanmamalı (kapanma eşiği = 16.0m)!
        float[] oscillatingDistances = { 19.9f, 20.1f, 19.8f, 18.5f, 19.95f, 16.5f };
        foreach (float d in oscillatingDistances)
        {
            hysteresis.Update(d, isStandingOnRaft: false, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
            Assert.True(hysteresis.IsLatchedVisible, $"Mesafe {d}m iken histerezis kilidi erken düştü!");
        }

        Assert.Equal(1f, hysteresis.CurrentAlpha, precision: 4);

        // Oyuncu sala yaklaşıp 16.0m veya altına indiğinde kilit düşmeli ve yumuşakça sönümlenmeli
        hysteresis.Update(15.9f, isStandingOnRaft: false, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
        Assert.False(hysteresis.IsLatchedVisible);
        Assert.InRange(hysteresis.CurrentAlpha, 0.01f, 0.99f); // Aniden kesilmek yerine kademeli fade-out!

        for (int i = 0; i < 10; i++)
        {
            hysteresis.Update(12f, isStandingOnRaft: false, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
        }

        Assert.Equal(0f, hysteresis.CurrentAlpha);

        // Dev bir 60m salın üzerinde yürürken (merkezden 28m uzakta olsa bile isStandingOnRaft=true) asla açılmamalı
        hysteresis.Update(28f, isStandingOnRaft: true, showThresholdMeters: 20f, deltaTimeSeconds: 0.1f);
        Assert.False(hysteresis.IsLatchedVisible);
        Assert.Equal(0f, hysteresis.CurrentAlpha);
    }

    [Fact]
    public void MapDeltaToTapeX_SupportsBothUnclampedAndEdgeClampedFovMapping()
    {
        float xInside = CompassMath.MapDeltaToTapeX(45f, halfVisibleSpanDegrees: 90f, halfTapeWidthPx: 360f, clampToEdges: true, out bool clampedInside);
        Assert.False(clampedInside);
        Assert.Equal(180f, xInside, precision: 3);

        float xClampedRight = CompassMath.MapDeltaToTapeX(135f, halfVisibleSpanDegrees: 90f, halfTapeWidthPx: 360f, clampToEdges: true, out bool clampedRight);
        Assert.True(clampedRight);
        Assert.Equal(360f, xClampedRight, precision: 3);

        float xClampedLeft = CompassMath.MapDeltaToTapeX(-150f, halfVisibleSpanDegrees: 90f, halfTapeWidthPx: 360f, clampToEdges: true, out bool clampedLeft);
        Assert.True(clampedLeft);
        Assert.Equal(-360f, xClampedLeft, precision: 3);

        float xUnclamped = CompassMath.MapDeltaToTapeX(135f, halfVisibleSpanDegrees: 90f, halfTapeWidthPx: 360f, clampToEdges: false, out bool clampedOff);
        Assert.False(clampedOff);
        Assert.Equal(540f, xUnclamped, precision: 3);
    }

    [Fact]
    public void CompassMarkerLayoutSolver_SpreadsNearbyMarkersAndStaggersIdenticalBearingsWithoutOverlap()
    {
        // 3 hedef neredeyse aynı kerterizde (X = 40, 42, 43) ve 1 hedef uzakta (X = -180)
        var buffer = new MarkerLayoutItem[]
        {
            new() { StableId = 1, Kind = CompassMarkerKind.RemotePlayer, Label = "Tromb", AnchorX = 42f },
            new() { StableId = 2, Kind = CompassMarkerKind.RemotePlayer, Label = "foot", AnchorX = -180f },
            new() { StableId = 3, Kind = CompassMarkerKind.Raft, Label = "Sal", AnchorX = 40f },
            new() { StableId = 4, Kind = CompassMarkerKind.RemotePlayer, Label = "Ahmet", AnchorX = 43f },
        };

        CompassMarkerLayoutSolver.Solve(
            buffer,
            count: 4,
            minHorizontalSeparationPx: 70f,
            maxHorizontalNudgePx: 18f,
            verticalRowStepPx: 32f,
            halfTapeWidthPx: 370f);

        // 1) Soldan sağa sıralanmış olmalı ve AnchorX değerleri ASLA bozulmamalı (ok/pip tam kerterizde kalır)
        Assert.Equal("foot", buffer[0].Label);
        Assert.Equal(-180f, buffer[0].AnchorX);
        Assert.Equal(-180f, buffer[0].ResolvedLabelX);
        Assert.Equal(0, buffer[0].RowIndex);

        // 2) X=40..43 kümesindeki 3 hedef farklı satırlara (0, 1, 2) kademelendirilmiş olmalı ki hiçbiri üst üste binmesin!
        int[] clusterRows = { buffer[1].RowIndex, buffer[2].RowIndex, buffer[3].RowIndex };
        Assert.Equal(3, clusterRows.Distinct().Count());
        Assert.Contains(0, clusterRows);
        Assert.Contains(1, clusterRows);
        Assert.Contains(2, clusterRows);

        // 3) Aynı satırdaki herhangi iki etiketin yatay mesafesi çakışma eşiğinin altına düşmemeli
        for (int i = 0; i < 4; i++)
        {
            for (int j = i + 1; j < 4; j++)
            {
                if (buffer[i].RowIndex == buffer[j].RowIndex)
                {
                    float dx = MathF.Abs(buffer[j].ResolvedLabelX - buffer[i].ResolvedLabelX);
                    Assert.True(dx >= 60f, $"Aynı satırdaki ({buffer[i].RowIndex}) iki etiket çakıştı: dx={dx}");
                }
            }
        }

        // 4) İki yakın hedef (örn. 36px aralıklı: X = 0 ve X = 36) yalnızca yatayda nazikçe itilerek tek satırda (Row 0) çözülebilmeli
        var pair = new MarkerLayoutItem[]
        {
            new() { StableId = 10, Kind = CompassMarkerKind.RemotePlayer, Label = "A", AnchorX = 0f },
            new() { StableId = 11, Kind = CompassMarkerKind.RemotePlayer, Label = "B", AnchorX = 36f },
        };

        CompassMarkerLayoutSolver.Solve(pair, count: 2, minHorizontalSeparationPx: 70f, maxHorizontalNudgePx: 18f);
        Assert.Equal(0, pair[0].RowIndex);
        Assert.Equal(0, pair[1].RowIndex);
        Assert.True(pair[1].ResolvedLabelX - pair[0].ResolvedLabelX >= 69.9f);
    }

    [Fact]
    public void ComputeWorldBearingAndDistance_HandlesCardinalsCoincidentPointsAndNaN()
    {
        // Gözlemci (10, 0, 20) noktasından Kuzey (+Z), Doğu (+X), Güney (-Z), Batı (-X)
        Assert.InRange(CompassMath.ComputeWorldBearingDegrees(10f, 20f, 10f, 120f), 0f, 0.001f);
        Assert.InRange(CompassMath.ComputeWorldBearingDegrees(10f, 20f, 110f, 20f), 89.999f, 90.001f);
        Assert.InRange(CompassMath.ComputeWorldBearingDegrees(10f, 20f, 10f, -80f), 179.999f, 180.001f);
        Assert.InRange(CompassMath.ComputeWorldBearingDegrees(10f, 20f, -90f, 20f), 269.999f, 270.001f);

        // Aynı noktada (dx=0, dz=0) ve NaN durumunda çökmeden 0 döner
        Assert.Equal(0f, CompassMath.ComputeWorldBearingDegrees(5f, 5f, 5f, 5f));
        Assert.Equal(0f, CompassMath.ComputeWorldBearingDegrees(float.NaN, 0f, 10f, 10f));

        // 3-4-5 dik üçgeni (3D)
        Assert.Equal(13f, CompassMath.ComputeDistanceMeters(0f, 0f, 0f, 3f, 4f, 12f), precision: 4);
        Assert.Equal(0f, CompassMath.ComputeDistanceMeters(float.NaN, 0f, 0f, 1f, 2f, 3f));
    }

    [Fact]
    public void CompassMarkerLayoutSolver_RandomizedFuzz200Layouts_PreservesAnchorsAndBounds()
    {
        var rng = new Random(20261212);
        var buffer = new MarkerLayoutItem[16];

        for (int trial = 0; trial < 200; trial++)
        {
            int count = rng.Next(1, 13);
            for (int i = 0; i < count; i++)
            {
                float anchor = (float)((rng.NextDouble() * 740.0) - 370.0);
                buffer[i] = new MarkerLayoutItem
                {
                    StableId = i + 1,
                    Kind = (CompassMarkerKind)(i % 4),
                    Label = "P" + i,
                    AnchorX = anchor,
                };
            }

            CompassMarkerLayoutSolver.Solve(
                buffer,
                count,
                minHorizontalSeparationPx: 70f,
                maxHorizontalNudgePx: 18f,
                verticalRowStepPx: 32f,
                halfTapeWidthPx: 370f);

            for (int i = 0; i < count; i++)
            {
                Assert.InRange(buffer[i].RowIndex, 0, CompassMarkerLayoutSolver.MaxSupportedRows - 1);
                Assert.Equal(-buffer[i].RowIndex * 32f, buffer[i].ResolvedLabelOffsetY, precision: 3);
                Assert.InRange(buffer[i].ResolvedLabelX, -388.01f, 388.01f);
                Assert.True(MathF.Abs(buffer[i].ResolvedLabelX - buffer[i].AnchorX) <= 18.01f);
            }
        }
    }

    [Fact]
    public void CompassMarkerLayoutSolver_SupportsCustomPinsWithDistinctColorsAndIcons()
    {
        var buffer = new MarkerLayoutItem[]
        {
            new()
            {
                StableId = 200_001,
                Kind = CompassMarkerKind.CustomPin,
                Label = "Balboa Üssü",
                AnchorX = 12f,
                CustomIconVariant = 1,
                HasCustomTint = true,
                TintR = 240,
                TintG = 160,
                TintB = 64,
                TintA = 255,
            },
            new()
            {
                StableId = 200_002,
                Kind = CompassMarkerKind.CustomPin,
                Label = "Batık Sandık",
                AnchorX = 16f,
                CustomIconVariant = 2,
                HasCustomTint = true,
                TintR = 96,
                TintG = 220,
                TintB = 240,
                TintA = 255,
            },
        };

        CompassMarkerLayoutSolver.Solve(buffer, count: 2, minHorizontalSeparationPx: 70f, maxHorizontalNudgePx: 18f);

        Assert.Equal(CompassMarkerKind.CustomPin, buffer[0].Kind);
        Assert.Equal(CompassMarkerKind.CustomPin, buffer[1].Kind);
        Assert.True(buffer[0].HasCustomTint);
        Assert.NotEqual(buffer[0].RowIndex, buffer[1].RowIndex);
    }

    [Theory]
    [InlineData(1920f, 740f, 1.0f, 230f, 438f, 740f)]   // 16:9 1080p -> tam genislik sigar
    [InlineData(1821f, 740f, 1.0f, 230f, 438f, 740f)]   // 16:10 Steam Deck (1280x800) -> tam genislik sigar
    [InlineData(1662f, 740f, 1.0f, 230f, 438f, 696f)]   // 4:3 (1024x768) -> sag ust toast/rozete carpmamak icin 696px'e sikisir
    [InlineData(2217f, 740f, 1.0f, 230f, 438f, 740f)]   // 21:9 (2560x1080) -> tam genislik
    [InlineData(2715f, 740f, 1.0f, 230f, 438f, 740f)]   // 32:9 (3840x1080) -> tam genislik
    [InlineData(1920f, 1200f, 1.35f, 230f, 438f, 683.33f)] // Asiri kullanici genisligi+olcek -> sag ust koridoru korur
    public void ResolveSafeCompassWidth_RespectsSeaChartAndBarrelLootCorridorsAcrossAspectRatios(
        float canvasW,
        float requestedWidth,
        float scale,
        float leftReserve,
        float rightReserve,
        float expectedApproxWidth)
    {
        CompassCorridorLayout layout = CompassMath.ResolveSafeCompassLayout(
            requestedWidth,
            scale,
            canvasW,
            leftReserve,
            rightReserve);

        Assert.InRange(layout.SafeTapeWidth, expectedApproxWidth - 1.5f, expectedApproxWidth + 1.5f);

        float halfTotalVisual = ((layout.SafeTapeWidth + CompassMath.VignetteExtraWidthPx) * 0.5f) * layout.SafeScale;
        float center = canvasW * 0.5f;
        float leftEdge = center - halfTotalVisual;
        float rightEdge = center + halfTotalVisual;

        Assert.True(leftEdge >= leftReserve - 0.5f, $"Pusula sol kenari ({leftEdge:0.#}) SeaChart ({leftReserve}) icine girdi!");
        Assert.True(canvasW - rightEdge >= rightReserve - 0.5f, $"Pusula sag kenari ({rightEdge:0.#}) BarrelLoot ({canvasW - rightReserve:0.#}) icine girdi!");
    }

    [Fact]
    public void ResolveSafeCompassLayout_ScalesDownGracefullyWhenBothScaleHighAndScreenNarrow_AndGuardsNaN()
    {
        CompassCorridorLayout cramped = CompassMath.ResolveSafeCompassLayout(
            requestedWidth: 740f,
            scale: 1.6f,
            canvasWidth: 1280f,
            leftReservedPx: 230f,
            rightReservedPx: 410f);

        Assert.True(cramped.SafeScale < 1.6f);
        Assert.True(cramped.SafeTapeWidth >= CompassMath.MinSafeTapeWidthPx);

        CompassCorridorLayout nanSafe = CompassMath.ResolveSafeCompassLayout(
            float.NaN,
            float.PositiveInfinity,
            -50f,
            float.NaN,
            float.NegativeInfinity);

        Assert.True(float.IsFinite(nanSafe.SafeTapeWidth));
        Assert.True(float.IsFinite(nanSafe.SafeScale));
        Assert.InRange(nanSafe.SafeScale, 0.70f, 1.60f);
    }

    [Fact]
    public void EmergencyPulseAndLabel_ProducesRedAmberPulseAndWarningPrefixWithoutThrowingOnNaN()
    {
        CompassMath.EvaluateEmergencyPulseColor(0f, isDowned: true, isCritical: false, out byte dr0, out byte dg0, out byte db0, out float da0);
        CompassMath.EvaluateEmergencyPulseColor(0.32f, isDowned: true, isCritical: false, out byte dr1, out byte dg1, out byte db1, out float da1);
        Assert.True(dr0 >= 230 && dr1 >= 230);
        Assert.True(db0 < 80 && db1 < 80);
        Assert.NotEqual(dg0, dg1);
        Assert.InRange(da0, 0.85f, 1.0f);
        Assert.InRange(da1, 0.85f, 1.0f);

        CompassMath.EvaluateEmergencyPulseColor(float.NaN, isDowned: false, isCritical: true, out byte cr, out byte cg, out byte cb, out float ca);
        Assert.True(cr >= 220 && cg >= 80 && cb < 100);
        Assert.InRange(ca, 0.85f, 1.0f);

        CompassMath.EvaluateEmergencyPulseColor(1.0f, isDowned: false, isCritical: false, out byte hr, out byte hg, out byte hb, out float ha);
        Assert.Equal(250, hr);
        Assert.Equal(245, hg);
        Assert.Equal(233, hb);
        Assert.Equal(1f, ha);

        Assert.Equal("⚠ Tromb", CompassMath.FormatEmergencyPlayerLabel("Tromb", supportsWarningGlyph: true));
        Assert.Equal("[!] Tromb", CompassMath.FormatEmergencyPlayerLabel("Tromb", supportsWarningGlyph: false));
        Assert.Equal("⚠ Oyuncu", CompassMath.FormatEmergencyPlayerLabel("", supportsWarningGlyph: true));
    }

    [Fact]
    public void EvaluateVanillaRemotePlayerEmergency_NeverFlagsAliveZeroHpAsDownedOrCritical()
    {
        // Hayattaki uzak oyuncuda bayat 0 HP asla BAYGIN veya kritik sayılmamalı (hp=1f olarak düzeltilir)
        CompassMath.EvaluateVanillaRemotePlayerEmergency(
            vanillaDead: false,
            vanillaHealthNormalized: 0f,
            criticalThreshold: 0.15f,
            out float hpAliveZero,
            out bool downedAliveZero,
            out bool criticalAliveZero);
        Assert.Equal(1f, hpAliveZero, precision: 3);
        Assert.False(downedAliveZero);
        Assert.False(criticalAliveZero);

        // Hayattaki uzak oyuncuda düşük pozitif HP (%10) -> baygın değil, kritik
        CompassMath.EvaluateVanillaRemotePlayerEmergency(
            vanillaDead: false,
            vanillaHealthNormalized: 0.10f,
            criticalThreshold: 0.15f,
            out float hpLow,
            out bool downedLow,
            out bool criticalLow);
        Assert.Equal(0.10f, hpLow, precision: 3);
        Assert.False(downedLow);
        Assert.True(criticalLow);

        // Gerçek baygın (vanillaDead=true) -> hp=0, downed=true, critical=false
        CompassMath.EvaluateVanillaRemotePlayerEmergency(
            vanillaDead: true,
            vanillaHealthNormalized: 0.60f,
            criticalThreshold: 0.15f,
            out float hpDead,
            out bool downedDead,
            out bool criticalDead);
        Assert.Equal(0f, hpDead, precision: 3);
        Assert.True(downedDead);
        Assert.False(criticalDead);
    }
}
