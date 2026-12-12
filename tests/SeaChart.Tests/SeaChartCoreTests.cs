using System;
using RaftSimplified.SeaChart.Core;
using Xunit;

namespace SeaChart.Tests;

public sealed class SeaChartCoreTests
{
    [Fact]
    public void AbsoluteSeaCoordinates_RemainsInvariantAcrossMultipleWorldShifts()
    {
        var coords = new AbsoluteSeaCoordinates();

        // Başlangıç: oyuncu Unity (120, -45) konumunda
        coords.UnityToAbsolute(120f, -45f, out double pinAbsX, out double pinAbsZ);
        Assert.Equal(120.0, pinAbsX, 4);
        Assert.Equal(-45.0, pinAbsZ, 4);

        // 3 ardışık WorldShift (+1000X, -1000Z, +1000X) simülasyonu:
        // WorldShiftManager her kaydırmada tüm sahne objelerini (-shift.x, -shift.z) taşır.
        double curTime = 10.0;
        coords.RecordWorldShift(1000f, 0f, curTime);
        Assert.True(coords.IsInsideChunkDelayedShiftWindow(curTime + 0.05));
        Assert.False(coords.IsInsideChunkDelayedShiftWindow(curTime + 0.25));

        coords.RecordWorldShift(0f, -1000f, 20.0);
        coords.RecordWorldShift(1000f, 0f, 30.0);

        coords.AbsoluteToUnity(pinAbsX, pinAbsZ, out float unityX, out float unityZ);
        Assert.Equal(120f - 2000f, unityX, 2);
        Assert.Equal(-45f + 1000f, unityZ, 2);

        // Yeni Unity konumundan geri mutlak koordinata dönüşüm 0 sapma vermeli
        coords.UnityToAbsolute(unityX, unityZ, out double roundTripX, out double roundTripZ);
        Assert.Equal(pinAbsX, roundTripX, 3);
        Assert.Equal(pinAbsZ, roundTripZ, 3);
        Assert.Equal(3, coords.ShiftGeneration);
    }

    [Fact]
    public void AbsoluteSeaCoordinates_FormatsNauticalCoordinatesAndGuardsNaN()
    {
        coordsNaNCheck();
        Assert.Equal("245D  120G", AbsoluteSeaCoordinates.FormatNauticalCoordinate(245.2, -120.4, turkish: true));
        Assert.Equal("1.5km B  2.3km K", AbsoluteSeaCoordinates.FormatNauticalCoordinate(-1500.0, 2300.0, turkish: true));
        Assert.Equal("500E  300N", AbsoluteSeaCoordinates.FormatNauticalCoordinate(500.0, 300.0, turkish: false));

        static void coordsNaNCheck()
        {
            var c = new AbsoluteSeaCoordinates();
            c.RecordWorldShift(float.NaN, float.PositiveInfinity, 1.0);
            c.UnityToAbsolute(float.NaN, float.NegativeInfinity, out double ax, out double az);
            Assert.Equal(0.0, ax);
            Assert.Equal(0.0, az);
        }
    }

    [Theory]
    [InlineData(0f, 52f)]
    [InlineData(45f, 52f)]
    [InlineData(90f, 65f)]
    [InlineData(173f, 40f)]
    [InlineData(270f, 88f)]
    [InlineData(0f, 90f)]
    public void IsometricProjectionMath_RoundTripsScreenAndWorldOffsetsWithinTolerance(float yaw, float pitch)
    {
        const float dx = 142.5f;
        const float dz = -83.25f;
        const float range = 200f;
        const float halfPx = 90f;

        IsometricProjectionMath.WorldDeltaToScreenOffset(
            dx, dz, yaw, pitch, range, halfPx,
            out float sx, out float sy);

        IsometricProjectionMath.ScreenOffsetToWorldDelta(
            sx, sy, yaw, pitch, range, halfPx,
            out float rdx, out float rdz);

        Assert.InRange(rdx, dx - 0.05f, dx + 0.05f);
        Assert.InRange(rdz, dz - 0.05f, dz + 0.05f);
    }

    [Fact]
    public void IsometricProjectionMath_ClampsToCircleAndRectRimsAccurately()
    {
        IsometricProjectionMath.ClampToCircleRim(300f, 400f, 80f, out float cx, out float cy, out bool clamped);
        Assert.True(clamped);
        Assert.InRange(MathF.Sqrt(cx * cx + cy * cy), 79.9f, 80.1f);

        IsometricProjectionMath.ClampToCircleRim(20f, -30f, 80f, out float ix, out float iy, out bool inClamped);
        Assert.False(inClamped);
        Assert.Equal(20f, ix, 3);
        Assert.Equal(-30f, iy, 3);

        IsometricProjectionMath.ClampToRoundedRectRim(200f, -50f, 100f, 100f, out float rx, out float ry, out bool rClamped);
        Assert.True(rClamped);
        Assert.Equal(100f, rx, 3);
        Assert.Equal(-25f, ry, 3);
    }

    [Fact]
    public void FogOfWarGrid_RevealsCircleShiftsWindowAndSerializesLosslessly()
    {
        var fog = new FogOfWarGrid();
        Assert.Equal(0, fog.RevealedCellCount);

        bool changed = fog.RevealCircle(250.0, -350.0, 220.0);
        Assert.True(changed);
        Assert.True(fog.RevealedCellCount > 0);
        Assert.True(fog.IsRevealed(250.0, -350.0));
        Assert.False(fog.IsRevealed(2000.0, 2000.0));

        // Çok uzak bir noktaya taşındığında kayan pencere merkezlenmeli ve çökmemeli
        fog.RevealCircle(14000.0, -12500.0, 180.0);
        Assert.True(fog.IsRevealed(14000.0, -12500.0));

        string b64 = fog.SerializeCompactBase64();
        var restored = new FogOfWarGrid();
        Assert.True(restored.DeserializeCompactBase64(b64));
        Assert.Equal(fog.RevealedCellCount, restored.RevealedCellCount);
        Assert.True(restored.IsRevealed(14000.0, -12500.0));
    }

    [Fact]
    public void FogOfWarGrid_TrailRingBufferMaintainsMaxCapacityAndOrder()
    {
        var fog = new FogOfWarGrid();
        for (int i = 0; i < FogOfWarGrid.MaxTrailSamples + 40; i++)
        {
            fog.RecordRaftTrailSample(i * 40.0, i * 10.0, minStepMeters: 20.0);
        }

        Assert.Equal(FogOfWarGrid.MaxTrailSamples, fog.TrailCount);
        TrailSample oldest = fog.GetTrailSampleChronological(0);
        TrailSample newest = fog.GetTrailSampleChronological(FogOfWarGrid.MaxTrailSamples - 1);
        Assert.Equal(40 * 40.0, oldest.AbsX, 2);
        Assert.Equal((FogOfWarGrid.MaxTrailSamples + 39) * 40.0, newest.AbsX, 2);

        string trailWire = fog.SerializeTrailCompact();
        var copy = new FogOfWarGrid();
        copy.DeserializeTrailCompact(trailWire);
        Assert.Equal(FogOfWarGrid.MaxTrailSamples, copy.TrailCount);
        Assert.Equal(newest.AbsX, copy.GetTrailSampleChronological(copy.TrailCount - 1).AbsX, 1);
    }

    [Fact]
    public void WaypointRegistry_EnforcesMaxPinsSanitizesLabelsAndSupportsNearestHit()
    {
        var reg = new WaypointRegistry();
        reg.ConfigureMaxPins(3);

        SeaChartPin? p1 = reg.AddOrUpdate(100.0, 200.0, "Balboa|Adası]", PinIconKind.Anchor, colorIndex: 1);
        SeaChartPin? p2 = reg.AddOrUpdate(600.0, -400.0, "  ", PinIconKind.Star, colorIndex: 2);
        SeaChartPin? p3 = reg.AddOrUpdate(-250.0, 50.0, "Köpekbalığı Bölgesi", PinIconKind.Danger, colorIndex: 0);
        SeaChartPin? overflow = reg.AddOrUpdate(0.0, 0.0, "Fazla", PinIconKind.Flag);

        Assert.NotNull(p1);
        Assert.NotNull(p2);
        Assert.NotNull(p3);
        Assert.Null(overflow);
        Assert.Equal("Balboa/Adası)", p1!.Label);
        Assert.Equal("Hazine", p2!.Label);

        SeaChartPin? hit = reg.FindNearestWithin(115.0, 210.0, maxDistanceMeters: 30.0);
        Assert.Same(p1, hit);

        bool visAfterToggle = reg.ToggleCompassVisibility(p1.Id);
        Assert.False(visAfterToggle);

        Assert.True(reg.RemoveById(p2.Id));
        Assert.Equal(2, reg.Count);
    }

    [Fact]
    public void SeaChartSyncProtocol_RoundTripsAllEventsWithPureAsciiWire()
    {
        var msg = new SeaChartSyncMessage
        {
            Kind = SeaChartSyncKind.PinUpsert,
            RecipeLearned = true,
            ChartCrafted = true,
            PinId = 7,
            AbsX = 1234.56,
            AbsZ = -789.12,
            IconKind = 2,
            ColorIndex = 4,
            WorldOriginX = 2000.0,
            WorldOriginZ = -1000.0,
            Label = "Şehir Kulesi|Girişi",
        };

        string wire = SeaChartSyncProtocol.Encode(msg);
        Assert.StartsWith(SeaChartSyncProtocol.Prefix, wire);
        foreach (char ch in wire)
        {
            Assert.True(ch >= 32 && ch <= 126, $"Tel formatında ASCII dışı karakter: {ch}");
        }

        Assert.True(SeaChartSyncProtocol.TryDecode(wire, out SeaChartSyncMessage? decoded));
        Assert.NotNull(decoded);
        Assert.Equal(SeaChartSyncKind.PinUpsert, decoded!.Kind);
        Assert.Equal(7, decoded.PinId);
        Assert.InRange(decoded.AbsX, 1234.5, 1234.6);
        Assert.InRange(decoded.AbsZ, -789.2, -789.1);
        Assert.Equal("Sehir Kulesi/Girisi", decoded.Label);
    }

    [Fact]
    public void SeaChartSyncProtocol_HandlesAllKindsAndRejectsMalformedPayloads()
    {
        foreach (SeaChartSyncKind kind in Enum.GetValues<SeaChartSyncKind>())
        {
            var payload = new SeaChartSyncMessage
            {
                Kind = kind,
                RecipeLearned = kind == SeaChartSyncKind.LearnRecipe || kind == SeaChartSyncKind.StateSnapshot,
                ChartCrafted = kind == SeaChartSyncKind.CraftChart,
                PinId = 12,
                AbsX = -432.15,
                AbsZ = 987.65,
                IconKind = 3,
                ColorIndex = 5,
                WorldOriginX = 1000.0,
                WorldOriginZ = 2000.0,
                Label = "Test-Pin",
            };

            string wire = SeaChartSyncProtocol.Encode(payload);
            Assert.True(SeaChartSyncProtocol.TryDecode(wire, out SeaChartSyncMessage? parsed));
            Assert.NotNull(parsed);
            Assert.Equal(kind, parsed!.Kind);
            Assert.Equal(payload.RecipeLearned, parsed.RecipeLearned);
            Assert.Equal(payload.ChartCrafted, parsed.ChartCrafted);
        }

        Assert.False(SeaChartSyncProtocol.TryDecode(null, out _));
        Assert.False(SeaChartSyncProtocol.TryDecode("", out _));
        Assert.False(SeaChartSyncProtocol.TryDecode("[RSG|1|SYNC|0|0|0|0|0|0|0|ok]", out _));
        Assert.False(SeaChartSyncProtocol.TryDecode("[RSM|1|UNKNOWN|0|0|0|0|0|0|0|0|0|x]", out _));
        Assert.False(SeaChartSyncProtocol.TryDecode("[RSM|1|LEARN|1|0]", out _));
    }

    [Fact]
    public void IsometricProjectionMath_Fuzz500RandomPoints_PreservesInvertibility()
    {
        var rng = new Random(20261212);
        for (int i = 0; i < 500; i++)
        {
            float dx = (float)(rng.NextDouble() * 4000.0 - 2000.0);
            float dz = (float)(rng.NextDouble() * 4000.0 - 2000.0);
            float yaw = (float)(rng.NextDouble() * 360.0);
            float pitch = (float)(IsometricProjectionMath.MinPitchDegrees + rng.NextDouble() * (IsometricProjectionMath.MaxPitchDegrees - IsometricProjectionMath.MinPitchDegrees));
            float range = (float)(40.0 + rng.NextDouble() * 2000.0);
            float halfPx = (float)(50.0 + rng.NextDouble() * 400.0);

            IsometricProjectionMath.WorldDeltaToScreenOffset(dx, dz, yaw, pitch, range, halfPx, out float sx, out float sy);
            IsometricProjectionMath.ScreenOffsetToWorldDelta(sx, sy, yaw, pitch, range, halfPx, out float rdx, out float rdz);

            Assert.InRange(rdx, dx - 0.1f, dx + 0.1f);
            Assert.InRange(rdz, dz - 0.1f, dz + 0.1f);
        }
    }

    [Theory]
    [InlineData(1920f, 1080f, 1320f, 800f)]
    [InlineData(1366f, 768f, 1278f, 692f)]
    [InlineData(800f, 600f, 820f, 540f)]
    [InlineData(3840f, 2160f, 1320f, 800f)]
    [InlineData(float.NaN, -100f, 1320f, 800f)]
    public void MapViewportMath_ComputesResponsiveSheetSizeWithinBounds(
        float canvasW,
        float canvasH,
        float expectedW,
        float expectedH)
    {
        MapViewportMath.ComputeResponsiveSheetSize(canvasW, canvasH, out float w, out float h);
        Assert.Equal(expectedW, w, 2);
        Assert.Equal(expectedH, h, 2);
    }

    [Fact]
    public void MapViewportMath_ZoomClampingAndModeSwitchingRespectLimits()
    {
        Assert.Equal(MapViewportMath.StrategicMinZoomMeters, MapViewportMath.ClampZoomMeters(10f, semi3DMode: false), 2);
        Assert.Equal(MapViewportMath.StrategicMaxZoomMeters, MapViewportMath.ClampZoomMeters(9999f, semi3DMode: false), 2);
        Assert.Equal(MapViewportMath.Semi3DMinZoomMeters, MapViewportMath.ClampZoomMeters(5f, semi3DMode: true), 2);
        Assert.Equal(MapViewportMath.Semi3DMaxZoomMeters, MapViewportMath.ClampZoomMeters(2000f, semi3DMode: true), 2);

        float zoomedIn = MapViewportMath.ApplyZoomStep(500f, +1f, semi3DMode: false);
        float zoomedOut = MapViewportMath.ApplyZoomStep(500f, -1f, semi3DMode: false);
        Assert.True(zoomedIn < 500f);
        Assert.True(zoomedOut > 500f);

        float switchedTo3D = MapViewportMath.SwitchModeZoom(2200f, targetSemi3DMode: true);
        Assert.Equal(MapViewportMath.Semi3DMaxZoomMeters, switchedTo3D, 2);
    }

    [Fact]
    public void MapViewportMath_ViewportLocalToWorldRejectsOutsidePointsAndRoundTripsInside()
    {
        const float vpW = 860f;
        const float vpH = 640f;
        const double panX = 1250.0;
        const double panZ = -640.0;

        // Viewport dışındaki koordinatlar kesinlikle reddedilmeli (yan panel / başlık tıklamaları)
        Assert.False(MapViewportMath.IsPointInsideViewport(431f, 0f, vpW, vpH));
        Assert.False(MapViewportMath.IsPointInsideViewport(0f, -325f, vpW, vpH));
        Assert.False(MapViewportMath.TryViewportLocalToAbsWorld(
            450f, 100f, vpW, vpH, panX, panZ, 0f, 90f, 520f, out _, out _));

        // Merkez tıklaması tam pan merkezini vermeli
        Assert.True(MapViewportMath.TryViewportLocalToAbsWorld(
            0f, 0f, vpW, vpH, panX, panZ, 0f, 90f, 520f, out double centerX, out double centerZ));
        Assert.Equal(panX, centerX, 4);
        Assert.Equal(panZ, centerZ, 4);

        // Kanvas-yerel dönüşüm ve ters projeksiyon tutarlı olmalı (Yarı-3D ve Stratejik)
        Assert.True(MapViewportMath.TryViewportLocalToAbsWorld(
            215f, -110f, vpW, vpH, panX, panZ, 35f, 52f, 240f, out double worldX, out double worldZ));
        IsometricProjectionMath.WorldDeltaToScreenOffset(
            (float)(worldX - panX), (float)(worldZ - panZ), 35f, 52f, 240f, vpW * 0.5f,
            out float backLocalX, out float backLocalY);
        Assert.InRange(backLocalX, 214.5f, 215.5f);
        Assert.InRange(backLocalY, -110.5f, -109.5f);
    }

    [Fact]
    public void MapViewportMath_PanDeltaAndClampKeepCoordinatesFiniteAndBounded()
    {
        MapViewportMath.ComputeModalPanWorldDelta(
            prevLocalX: 10f, prevLocalY: 20f,
            currLocalX: 110f, currLocalY: 20f,
            viewYawDegrees: 0f, viewPitchDegrees: 90f,
            zoomMeters: 400f, viewportHalfW: 400f,
            out float deltaX, out float deltaZ);

        // Haritayı 100px sağa sürükleyince odak 100m sola (-X) kaymalı
        Assert.Equal(-100f, deltaX, 2);
        Assert.Equal(0f, deltaZ, 2);

        MapViewportMath.ClampPanOffset(
            panAbsX: 120000.0, panAbsZ: 0.0,
            anchorAbsX: 0.0, anchorAbsZ: 0.0,
            maxRadiusMeters: 50000.0,
            out double cx, out double cz);
        Assert.Equal(50000.0, cx, 2);
        Assert.Equal(0.0, cz, 2);

        MapViewportMath.ClampPanOffset(
            double.NaN, double.PositiveInfinity,
            anchorAbsX: 320.0, anchorAbsZ: -150.0,
            maxRadiusMeters: 50000.0,
            out double rx, out double rz);
        Assert.Equal(320.0, rx, 2);
        Assert.Equal(-150.0, rz, 2);
    }

    [Fact]
    public void MapViewportMath_Semi3DCameraAspectMatchesViewportAndTrailSegmentsConnect()
    {
        MapViewportMath.ComputeSemi3DCameraParams(
            viewportWidth: 840f,
            viewportHeight: 560f,
            orthoHalfHorizontalMeters: 300f,
            out float aspect,
            out float orthoVert,
            out int rtW,
            out int rtH);

        Assert.Equal(1.5f, aspect, 3);
        Assert.Equal(200f, orthoVert, 3); // orthoVert * aspect == 300m == horizontal half-extent
        Assert.Equal(768, rtW);
        Assert.Equal(512, rtH);

        MapViewportMath.ComputeTrailSegmentGeometry(10f, 20f, 40f, 60f, out float cx, out float cy, out float len, out float ang);
        Assert.Equal(25f, cx, 2);
        Assert.Equal(40f, cy, 2);
        Assert.Equal(50f, len, 2);
        Assert.InRange(ang, 53.0f, 53.3f);
    }

    [Fact]
    public void MapViewportMath_FogOverlayAndMinimapSafePositionsAreAccurate()
    {
        var fog = new FogOfWarGrid();
        fog.RevealCircle(0.0, 0.0, 150.0);
        fog.GetGridWorldCenter(out double gcx, out double gcz);
        Assert.Equal(0.0, gcx, 2);
        Assert.Equal(0.0, gcz, 2);

        MapViewportMath.ComputeFogOverlayLayout(
            gcx, gcz, FogOfWarGrid.GridSize * FogOfWarGrid.CellSizeMeters,
            panAbsX: 0.0, panAbsZ: 0.0,
            viewYawDegrees: 0f, viewPitchDegrees: 90f,
            zoomMeters: 640f, viewportHalfW: 400f,
            out float fx, out float fy, out float fw, out float fh);
        Assert.Equal(0f, fx, 2);
        Assert.Equal(0f, fy, 2);
        Assert.Equal(8000f, fw, 1); // 12800m * (400 / 640) = 8000px
        Assert.Equal(8000f, fh, 1);

        MapViewportMath.ComputeMinimapSafePosition(
            anchorCorner: 0, minimapSize: 220f,
            canvasWidth: 1920f, canvasHeight: 1080f,
            out float mx, out float my, out float maskSize, out float bezelSize, out float teleW);
        Assert.Equal(22f, mx, 1);
        Assert.Equal(-22f, my, 1);
        Assert.Equal(200f, maskSize, 1);
        Assert.Equal(212f, bezelSize, 1);
        Assert.Equal(214f, teleW, 1);

        MapViewportMath.ComputeMinimapSafePosition(
            anchorCorner: 1, minimapSize: 196f,
            canvasWidth: 1920f, canvasHeight: 1080f,
            out float blX, out float blY, out _, out _, out _);
        Assert.Equal(22f, blX, 1);
        Assert.Equal(152f, blY, 1);

        MapViewportMath.ComputeMinimapSafePosition(
            anchorCorner: 2, minimapSize: 196f,
            canvasWidth: 1920f, canvasHeight: 1080f,
            out float brX, out float brY, out _, out _, out _);
        Assert.Equal(-22f, brX, 1);
        Assert.Equal(24f, brY, 1);
    }

    [Fact]
    public void SeaChartAtmosphereMath_EvaluateSeaColor_DistinguishesPhasesWraps24hAndGuardsNaN()
    {
        SeaColorRgb night0 = SeaChartAtmosphereMath.EvaluateSeaColor(0f);
        SeaColorRgb night24 = SeaChartAtmosphereMath.EvaluateSeaColor(24f);
        SeaColorRgb dawn = SeaChartAtmosphereMath.EvaluateSeaColor(6.5f);
        SeaColorRgb day = SeaChartAtmosphereMath.EvaluateSeaColor(12.5f);
        SeaColorRgb sunset = SeaChartAtmosphereMath.EvaluateSeaColor(19.0f);

        Assert.Equal(night0.R, night24.R, 4);
        Assert.Equal(night0.G, night24.G, 4);
        Assert.Equal(night0.B, night24.B, 4);

        // Gece, gün ışığından belirgin şekilde koyu olmalı; şafak/günbatımı kırmızı kanalı öğleden sıcak olmalı
        Assert.True(night0.G < day.G);
        Assert.True(night0.B < day.B);
        Assert.True(dawn.R > day.R);
        Assert.True(sunset.R > day.R);

        // Gece yarısı geçişi sürekli olmalı (23.95 vs 0.05)
        SeaColorRgb late = SeaChartAtmosphereMath.EvaluateSeaColor(23.95f);
        SeaColorRgb early = SeaChartAtmosphereMath.EvaluateSeaColor(0.05f);
        Assert.InRange(MathF.Abs(late.R - early.R), 0f, 0.02f);
        Assert.InRange(MathF.Abs(late.G - early.G), 0f, 0.02f);

        // Negatif, >24 ve NaN/Infinity güvenli sarılmalı
        SeaColorRgb neg = SeaChartAtmosphereMath.EvaluateSeaColor(-11.5f);
        Assert.Equal(day.R, neg.R, 3);
        SeaColorRgb nan = SeaChartAtmosphereMath.EvaluateSeaColor(float.NaN);
        SeaColorRgb noon = SeaChartAtmosphereMath.EvaluateSeaColor(12f);
        Assert.Equal(noon.R, nan.R, 4);
        Assert.Equal(noon.G, nan.G, 4);
        Assert.Equal(noon.B, nan.B, 4);
    }

    [Fact]
    public void SeaChartAtmosphereMath_WrapUv01AndScrollingOceanUv_ArePeriodicAndSafe()
    {
        Assert.Equal(0f, SeaChartAtmosphereMath.WrapUv01(0.0), 5);
        Assert.Equal(0f, SeaChartAtmosphereMath.WrapUv01(1.0), 5);
        Assert.Equal(0.25f, SeaChartAtmosphereMath.WrapUv01(3.25), 5);
        Assert.Equal(0.75f, SeaChartAtmosphereMath.WrapUv01(-0.25), 5);
        Assert.Equal(0f, SeaChartAtmosphereMath.WrapUv01(double.NaN));
        Assert.Equal(0f, SeaChartAtmosphereMath.WrapUv01(float.PositiveInfinity));

        SeaChartAtmosphereMath.ComputeScrollingOceanUv(120.0, -60.0, 120.0, 3.2f, out float u1, out float v1);
        SeaChartAtmosphereMath.ComputeScrollingOceanUv(240.0, -180.0, 120.0, 3.2f, out float u2, out float v2);
        Assert.InRange(u1, 0f, 0.999999f);
        Assert.InRange(v1, 0f, 0.999999f);
        Assert.Equal(u1, u2, 4); // Tam 1 karo (120m) kaymada UV özdeş olmalı
        Assert.Equal(v1, v2, 4);

        // Dünya kaymasıyla çok büyük mutlak koordinatlarda bile [0, 1) aralığı korunmalı
        SeaChartAtmosphereMath.ComputeScrollingOceanUv(-48723.5, 49123.25, 120.0, 3.2f, out float uBig, out float vBig);
        Assert.InRange(uBig, 0f, 0.999999f);
        Assert.InRange(vBig, 0f, 0.999999f);
    }

    [Fact]
    public void SeaChartAtmosphereMath_TryComputeRaftDriftVector_ComputesCardinalsAndFiltersAnchorOrLowSpeed()
    {
        Assert.False(SeaChartAtmosphereMath.TryComputeRaftDriftVector(2.5f, 0f, isAnchored: true, 0.14f, out _, out _));
        Assert.False(SeaChartAtmosphereMath.TryComputeRaftDriftVector(0.05f, 0.05f, isAnchored: false, 0.14f, out _, out _));
        Assert.False(SeaChartAtmosphereMath.TryComputeRaftDriftVector(float.NaN, 1f, isAnchored: false, 0.14f, out _, out _));

        Assert.True(SeaChartAtmosphereMath.TryComputeRaftDriftVector(0f, 2.0f, isAnchored: false, 0.14f, out float northDeg, out float northSpd));
        Assert.InRange(northDeg, 0f, 0.01f);
        Assert.Equal(2.0f, northSpd, 3);

        Assert.True(SeaChartAtmosphereMath.TryComputeRaftDriftVector(3.0f, 0f, isAnchored: false, 0.14f, out float eastDeg, out _));
        Assert.InRange(eastDeg, 89.9f, 90.1f);

        Assert.True(SeaChartAtmosphereMath.TryComputeRaftDriftVector(-1.5f, -1.5f, isAnchored: false, 0.14f, out float swDeg, out _));
        Assert.InRange(swDeg, 224.9f, 225.1f);
    }

    [Fact]
    public void SeaChartAtmosphereMath_EmergencyPulseAndTelemetryFormatting_BehaveDeterministically()
    {
        SeaChartAtmosphereMath.EvaluateEmergencyPulseColor(0f, isDowned: true, isCritical: false, out byte r0, out byte g0, out _, out float a0);
        SeaChartAtmosphereMath.EvaluateEmergencyPulseColor(0.33f, isDowned: true, isCritical: false, out byte r1, out byte g1, out _, out float a1);
        Assert.True(r0 >= 220 && r1 >= 220);
        Assert.NotEqual(g0, g1);
        Assert.InRange(a0, 0.85f, 1.0f);
        Assert.InRange(a1, 0.85f, 1.0f);

        SeaChartAtmosphereMath.EvaluateEmergencyPulseColor(float.NaN, isDowned: false, isCritical: true, out byte cr, out byte cg, out byte cb, out _);
        Assert.True(cr > cb && cg >= 80);

        Assert.Equal("⚠ Ahmet", SeaChartAtmosphereMath.FormatEmergencyPlayerLabel("Ahmet", supportsWarningGlyph: true));
        Assert.Equal("[!] Ahmet", SeaChartAtmosphereMath.FormatEmergencyPlayerLabel("Ahmet", supportsWarningGlyph: false));
        Assert.Equal("⚠ Oyuncu", SeaChartAtmosphereMath.FormatEmergencyPlayerLabel("  ", supportsWarningGlyph: true));

        Assert.Equal("14:05 • Çapa • Alıcı 640m", SeaChartAtmosphereMath.FormatTelemetryText(true, 14, 5, true, -1, true, 640));
        Assert.Equal("06:30 • 2.4 m/s • Alıcı 1.4km", SeaChartAtmosphereMath.FormatTelemetryText(true, 6, 30, false, 24, true, 1400));
        Assert.Equal("21:15 • 1.8 m/s • [M]", SeaChartAtmosphereMath.FormatTelemetryText(true, 21, 15, false, 18, false, -1));
        Assert.Equal("Çapa İnik • [M] Harita", SeaChartAtmosphereMath.FormatTelemetryText(false, 0, 0, true, -1, false, -1));
    }

    [Fact]
    public void WaypointRegistry_NamespaceSeedsPreventCoopPinIdCollisions_AndAbsoluteOriginRestoresCleanly()
    {
        var playerA = new WaypointRegistry();
        playerA.SetIdNamespaceSeed(0x1234);

        var playerB = new WaypointRegistry();
        playerB.SetIdNamespaceSeed(0x2345);

        SeaChartPin? pinA1 = playerA.AddOrUpdate(100.0, 200.0, "Ada A", PinIconKind.Anchor, 1);
        SeaChartPin? pinB1 = playerB.AddOrUpdate(300.0, 400.0, "Ada B", PinIconKind.Star, 2);

        Assert.NotNull(pinA1);
        Assert.NotNull(pinB1);
        Assert.True(pinA1!.Id > 0);
        Assert.True(pinB1!.Id > 0);
        Assert.NotEqual(pinA1.Id, pinB1.Id);

        // Uzak forcedId hem korunmali hem yerel siradaki ID uretimini bozmamali
        SeaChartPin? syncedB = playerA.AddOrUpdate(300.0, 400.0, "Ada B", PinIconKind.Star, 2, forcedId: pinB1.Id);
        Assert.NotNull(syncedB);
        Assert.Equal(pinB1.Id, syncedB!.Id);

        SeaChartPin? pinA2 = playerA.AddOrUpdate(150.0, 250.0, "Ada A2");
        Assert.NotNull(pinA2);
        Assert.NotEqual(pinA1.Id, pinA2!.Id);

        var coords = new AbsoluteSeaCoordinates();
        coords.RestoreSavedOrigin(1200.5, -840.25, generation: 4);
        Assert.Equal(1200.5, coords.WorldOriginAbsX, 3);
        Assert.Equal(-840.25, coords.WorldOriginAbsZ, 3);
        Assert.Equal(4, coords.ShiftGeneration);
        coords.UnityToAbsolute(10f, -20f, out double absX, out double absZ);
        Assert.Equal(1210.5, absX, 3);
        Assert.Equal(-860.25, absZ, 3);
    }

    [Fact]
    public void WorldKeyResolver_ResolvesAuthoritativeGuidKeys_HashesDeterministically_AndBuildsLegacyCandidates()
    {
        Guid guidA = Guid.Parse("a1b2c3d4-e5f6-4789-abcd-0123456789ef");
        Guid guidB = Guid.Parse("11111111-2222-3333-4444-555555555555");

        string authKey = WorldKeyResolver.ResolveCanonicalKey(guidA, "My Save!", isHost: false, hostSteamId: 76561198000000001uL, out bool isAuth);
        Assert.True(isAuth);
        Assert.Equal("world_a1b2c3d4e5f64789abcd0123456789ef", authKey);

        string tempHostKey = WorldKeyResolver.ResolveCanonicalKey(Guid.Empty, "Ada Kaydi 1!", isHost: true, hostSteamId: 0uL, out bool isHostAuth);
        Assert.False(isHostAuth);
        Assert.Equal("Ada_Kaydi_1_", tempHostKey);

        string tempClientKey = WorldKeyResolver.ResolveCanonicalKey(Guid.Empty, null, isHost: false, hostSteamId: 76561198000000042uL, out bool isClientAuth);
        Assert.False(isClientAuth);
        Assert.Equal("coop_client_world_76561198000000042", tempClientKey);

        Assert.Equal(0, WorldKeyResolver.ComputeWorldGuidHash32(Guid.Empty));
        int hashA1 = WorldKeyResolver.ComputeWorldGuidHash32(guidA);
        int hashA2 = WorldKeyResolver.ComputeWorldGuidHash32(guidA);
        int hashB = WorldKeyResolver.ComputeWorldGuidHash32(guidB);
        Assert.True(hashA1 > 0);
        Assert.Equal(hashA1, hashA2);
        Assert.NotEqual(hashA1, hashB);

        var hostLegacy = WorldKeyResolver.BuildLegacyCandidateKeys("BizimSal", isHost: true, hostSteamId: 76561198000000099uL);
        Assert.Contains("BizimSal", hostLegacy);
        Assert.Contains("BizimSal_76561198000000099", hostLegacy);
        Assert.Contains("local_host_world", hostLegacy);
        Assert.Contains("coop_client_world_76561198000000099", hostLegacy);
        Assert.Contains("coop_client_world", hostLegacy);
        Assert.Equal(5, hostLegacy.Count);

        // Tekrarsızlık garantisi (saveName == local_host_world)
        var deduped = WorldKeyResolver.BuildLegacyCandidateKeys("local_host_world", isHost: true, hostSteamId: 0uL);
        Assert.Equal(2, deduped.Count);
        Assert.Equal("local_host_world", deduped[0]);
        Assert.Equal("coop_client_world", deduped[1]);
    }

    [Fact]
    public void SeaChartSyncProtocol_RoundTripsReqAndTelemWithGuidHashAndNegativeSentinels()
    {
        int guidHash = WorldKeyResolver.ComputeWorldGuidHash32(Guid.Parse("0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0"));

        var req = new SeaChartSyncMessage
        {
            Kind = SeaChartSyncKind.StateRequest,
            RecipeLearned = true,
            ChartCrafted = true,
            PinId = guidHash,
            WorldOriginX = 3000.5,
            WorldOriginZ = -2000.25,
        };
        string reqWire = SeaChartSyncProtocol.Encode(req);
        Assert.StartsWith("[RSM|1|REQ|", reqWire);
        Assert.True(SeaChartSyncProtocol.TryDecode(reqWire, out SeaChartSyncMessage? parsedReq));
        Assert.NotNull(parsedReq);
        Assert.Equal(SeaChartSyncKind.StateRequest, parsedReq!.Kind);
        Assert.True(parsedReq.RecipeLearned);
        Assert.True(parsedReq.ChartCrafted);
        Assert.Equal(guidHash, parsedReq.PinId);

        var telemMoving = new SeaChartSyncMessage
        {
            Kind = SeaChartSyncKind.TelemetrySync,
            RecipeLearned = true,
            ChartCrafted = true,
            PinId = 26, // 2.6 m/s
            AbsX = 142.5, // drift heading deg
            AbsZ = 845, // 14:05
            WorldOriginX = 1000.0,
            WorldOriginZ = -500.0,
        };
        string telemMovingWire = SeaChartSyncProtocol.Encode(telemMoving);
        Assert.StartsWith("[RSM|1|TELEM|", telemMovingWire);
        Assert.True(SeaChartSyncProtocol.TryDecode(telemMovingWire, out SeaChartSyncMessage? parsedMoving));
        Assert.NotNull(parsedMoving);
        Assert.Equal(SeaChartSyncKind.TelemetrySync, parsedMoving!.Kind);
        Assert.Equal(26, parsedMoving.PinId);
        Assert.Equal(142.5, parsedMoving.AbsX, 2);
        Assert.Equal(845.0, parsedMoving.AbsZ, 2);

        var telemAnchored = new SeaChartSyncMessage
        {
            Kind = SeaChartSyncKind.TelemetrySync,
            PinId = -1, // anchored
            AbsX = 0.0,
            AbsZ = -1.0, // unknown clock
        };
        string telemAnchoredWire = SeaChartSyncProtocol.Encode(telemAnchored);
        Assert.True(SeaChartSyncProtocol.TryDecode(telemAnchoredWire, out SeaChartSyncMessage? parsedAnchored));
        Assert.NotNull(parsedAnchored);
        Assert.Equal(-1, parsedAnchored!.PinId);
        Assert.Equal(-1.0, parsedAnchored.AbsZ, 2);
    }

    [Fact]
    public void SeaChartTelemetryKinematics_HostFusion_SuppressesAnchorAndPhantomIslandCollision()
    {
        var kin = new SeaChartTelemetryKinematics();

        // 1) Çapa inikken fizik hızı olsa bile kesin 0.0 m/s ve SpeedTenths == -1 dönmeli
        SeaChartTelemetrySnapshot anchored = kin.UpdateHost(
            raftAbsX: 100.0, raftAbsZ: 200.0,
            physVx: 2.0f, physVz: 0f,
            isAnchored: true, unscaledTime: 1.0f,
            hasClock: true, clockHour: 10, clockMinute: 15);
        Assert.True(anchored.IsAnchored);
        Assert.Equal(0f, anchored.SpeedMetersPerSec, 3);
        Assert.Equal(-1, anchored.SpeedTenths);
        Assert.False(anchored.HasDriftHeading);

        // 2) Gerçek 2.0 m/s kuzey (+Z) hareketi boyunca hız 2.0 m/s'ye yakınsamalı ve yön ~0° olmalı
        kin.Reset();
        SeaChartTelemetrySnapshot moving = default;
        for (int step = 0; step <= 10; step++)
        {
            float t = step * 0.20f;
            moving = kin.UpdateHost(
                raftAbsX: 0.0, raftAbsZ: t * 2.0,
                physVx: 0f, physVz: 2.0f,
                isAnchored: false, unscaledTime: t,
                hasClock: true, clockHour: 12, clockMinute: 30);
        }

        Assert.False(moving.IsAnchored);
        Assert.InRange(moving.SpeedMetersPerSec, 1.85f, 2.15f);
        Assert.InRange(moving.SpeedTenths, 19, 21);
        Assert.True(moving.HasDriftHeading);
        Assert.InRange(moving.DriftHeadingDegrees, 0f, 1.0f);

        // 3) Hayalet ada çarpışması: fizik 2.5 m/s bildirirken gerçek konum >0.35s boyunca kıpırdamıyor -> 0.0 m/s bastırma
        kin.Reset();
        SeaChartTelemetrySnapshot stuck = default;
        for (int step = 0; step <= 4; step++)
        {
            float t = step * 0.15f; // 0.0, 0.15, 0.30, 0.45, 0.60 (> 0.35s stationary)
            stuck = kin.UpdateHost(
                raftAbsX: 500.0, raftAbsZ: 500.0,
                physVx: 2.5f, physVz: 0f,
                isAnchored: false, unscaledTime: t,
                hasClock: false, clockHour: 0, clockMinute: 0);
        }

        Assert.False(stuck.IsAnchored);
        Assert.Equal(0f, stuck.SpeedMetersPerSec, 3);
        Assert.Equal(0, stuck.SpeedTenths);
        Assert.False(stuck.HasDriftHeading);
    }

    [Fact]
    public void SeaChartTelemetryKinematics_ClientPrefersFreshHostTelem_AndFallsBackToSqrtNetworkVelocity()
    {
        var kin = new SeaChartTelemetryKinematics();

        // Taze Host TELEM paketi geldiğinde tam olarak Host hızını, yönünü ve saatini kullanmalı
        kin.ApplyHostTelemetryPacket(speedTenths: 23, driftHeadingDeg: 90f, clockTotalMinutes: (15 * 60) + 42, unscaledTime: 10.0f);
        SeaChartTelemetrySnapshot fromHost = kin.UpdateClient(
            raftAbsX: 0.0, raftAbsZ: 0.0,
            networkVelocitySqrMag: 0f, fallbackDirX: 0f, fallbackDirZ: 0f,
            localIsAnchored: true, unscaledTime: 12.0f,
            hasLocalClock: false, localClockHour: 0, localClockMinute: 0);

        Assert.True(fromHost.IsFromAuthoritativeHost);
        Assert.False(fromHost.IsAnchored);
        Assert.Equal(23, fromHost.SpeedTenths);
        Assert.Equal(2.3f, fromHost.SpeedMetersPerSec, 2);
        Assert.True(fromHost.HasDriftHeading);
        Assert.InRange(fromHost.DriftHeadingDegrees, 89.9f, 90.1f);
        Assert.True(fromHost.HasClockTime);
        Assert.Equal(15, fromHost.ClockHour);
        Assert.Equal(42, fromHost.ClockMinute);

        // 4.0 sn eşiği aşılınca (>14.0s) sqrt(networkVelocity) yedeğine düşmeli (sqrMag=4.0 -> 2.0 m/s)
        SeaChartTelemetrySnapshot fallback = kin.UpdateClient(
            raftAbsX: 10.0, raftAbsZ: 0.0,
            networkVelocitySqrMag: 4.0f, fallbackDirX: 1f, fallbackDirZ: 0f,
            localIsAnchored: false, unscaledTime: 14.5f,
            hasLocalClock: true, localClockHour: 8, localClockMinute: 20);

        Assert.False(fallback.IsFromAuthoritativeHost);
        Assert.False(fallback.IsAnchored);
        Assert.InRange(fallback.SpeedMetersPerSec, 1.9f, 2.1f);
        Assert.Equal(20, fallback.SpeedTenths);
        Assert.Equal(8, fallback.ClockHour);
        Assert.Equal(20, fallback.ClockMinute);

        // Host yayın kısıtlaması (ilk çağrı true, 0.2s sonra false, 0.55s delta true, 2.55s heartbeat true)
        var hostKin = new SeaChartTelemetryKinematics();
        var snapA = new SeaChartTelemetrySnapshot(false, 1.5f, 15, true, 45f, true, 12, 0, true);
        var snapB = new SeaChartTelemetrySnapshot(false, 1.8f, 18, true, 45f, true, 12, 0, true);
        Assert.True(hostKin.ShouldHostBroadcastTelemetry(in snapA, 1.0f));
        Assert.False(hostKin.ShouldHostBroadcastTelemetry(in snapB, 1.25f)); // < 0.50s
        Assert.True(hostKin.ShouldHostBroadcastTelemetry(in snapB, 1.55f));  // >= 0.50s ve hız değişti
        Assert.False(hostKin.ShouldHostBroadcastTelemetry(in snapB, 3.0f));  // değişiklik yok ve < 2.5s
        Assert.True(hostKin.ShouldHostBroadcastTelemetry(in snapB, 4.10f));  // >= 2.5s heartbeat
    }

    [Fact]
    public void IsometricProjectionMath_3DHeightAndElevationParallaxUvOffset_MatchGeometry()
    {
        // 1) 2D aşırı yükleme 3D (deltaY=0) ile özdeş olmalı
        IsometricProjectionMath.WorldDeltaToScreenOffset(50f, -30f, 30f, 52f, 200f, 100f, out float sx2, out float sy2);
        IsometricProjectionMath.WorldDeltaToScreenOffset(50f, 0f, -30f, 30f, 52f, 200f, 100f, out float sx3, out float sy3);
        Assert.Equal(sx2, sx3, 4);
        Assert.Equal(sy2, sy3, 4);

        // 2) Pozitif deltaY, 52° eğimde ekran Y eksenini deltaY * cos(52°) * scale kadar yukarı taşımalı
        IsometricProjectionMath.WorldDeltaToScreenOffset(0f, 20f, 0f, 0f, 52f, 100f, 100f, out float hx, out float hy);
        float expectedHy = 20f * MathF.Cos(52f * (MathF.PI / 180f));
        Assert.Equal(0f, hx, 4);
        Assert.InRange(hy, expectedHy - 0.01f, expectedHy + 0.01f);

        // 3) Kuş bakışında (90°) deltaY'nin ekran Y'ye katkısı 0 olmalı
        IsometricProjectionMath.WorldDeltaToScreenOffset(0f, 40f, 0f, 0f, 90f, 100f, 100f, out float topX, out float topY);
        Assert.Equal(0f, topX, 4);
        Assert.Equal(0f, topY, 4);

        // 4) Yükseklik paralaks UV kaydırması: focusY=+10m (seaLevelMinusFocusY=-10m), yaw=0°, pitch=52°, tile=120m
        IsometricProjectionMath.ComputeElevationParallaxUvOffset(-10f, 0f, 52f, 120.0, out float du0, out float dv0);
        float expectedShift = (10f * (MathF.Cos(52f * MathF.PI / 180f) / MathF.Sin(52f * MathF.PI / 180f))) / 120f;
        Assert.InRange(du0, -0.0001f, 0.0001f);
        Assert.InRange(dv0, expectedShift - 0.0005f, expectedShift + 0.0005f);

        // yaw=90° iken aynı kaydırma +U eksenine gitmeli
        IsometricProjectionMath.ComputeElevationParallaxUvOffset(-10f, 90f, 52f, 120.0, out float du90, out float dv90);
        Assert.InRange(du90, expectedShift - 0.0005f, expectedShift + 0.0005f);
        Assert.InRange(dv90, -0.0001f, 0.0001f);

        // pitch >= 89.5° veya seaLevelMinusFocusY == 0 iken sıfır
        IsometricProjectionMath.ComputeElevationParallaxUvOffset(-10f, 45f, 90f, 120.0, out float duTop, out float dvTop);
        Assert.Equal(0f, duTop, 5);
        Assert.Equal(0f, dvTop, 5);
    }

    [Fact]
    public void RaftElevationGridMath_BinsMultiTierAndStationsWithoutStrideHoles()
    {
        var samples = new System.Collections.Generic.List<RaftBlockSample>(1024);
        var output = new System.Collections.Generic.List<RaftDeckCell>(256);
        var scratch = new System.Collections.Generic.Dictionary<long, int>(256);

        // Dalga salınımı ofsetini test etmek için taban yüksekliği -2.25f olsun (5 katlı sal: Tier 0..4)
        const float waveBaseY = -2.25f;
        for (int x = 0; x < 30; x++)
        {
            for (int z = 0; z < 30; z++)
            {
                samples.Add(new RaftBlockSample(x * 1.5f, waveBaseY, z * 1.5f));
            }
        }

        // Üst katlar (Tier 1, 2, 3, 4) ve özel istasyon blokları
        samples.Add(new RaftBlockSample(3.0f, waveBaseY + 2.0f, 3.0f, RaftStationHint.Sail));
        samples.Add(new RaftBlockSample(6.0f, waveBaseY + 4.5f, 6.0f, RaftStationHint.Receiver));
        samples.Add(new RaftBlockSample(9.0f, waveBaseY + 7.2f, 9.0f, RaftStationHint.Engine));
        samples.Add(new RaftBlockSample(12.0f, waveBaseY + 10.0f, 12.0f, RaftStationHint.Steering));

        float chosenCellMeters = RaftElevationGridMath.BinBlocksToGrid(samples, output, scratch, maxCells: 256, baseCellMeters: 1.5f);

        Assert.True(output.Count > 0 && output.Count <= 256);
        Assert.True(chosenCellMeters > 1.5f); // 900 hücre -> adaptif genişleme ile <=256 bitişik hücre

        byte maxTierFound = 0;
        bool hasSteering = false;
        bool hasEngine = false;
        bool hasReceiver = false;
        for (int i = 0; i < output.Count; i++)
        {
            if (output[i].Tier > maxTierFound) maxTierFound = output[i].Tier;
            if (output[i].Station == RaftStationHint.Steering) hasSteering = true;
            if (output[i].Station == RaftStationHint.Engine) hasEngine = true;
            if (output[i].Station == RaftStationHint.Receiver) hasReceiver = true;
        }

        Assert.Equal(4, maxTierFound);
        Assert.True(hasSteering);
        Assert.True(hasEngine);
        Assert.True(hasReceiver);

        Assert.Equal(RaftStationHint.Steering, RaftElevationGridMath.ClassifyBuildableName("Placeable_SteeringWheel"));
        Assert.Equal(RaftStationHint.Engine, RaftElevationGridMath.ClassifyBuildableName("Placeable_MotorWheel"));
        Assert.Equal(RaftStationHint.Anchor, RaftElevationGridMath.ClassifyBuildableName("Placeable_Anchor_Stationary"));
        Assert.Equal(RaftStationHint.Receiver, RaftElevationGridMath.ClassifyBuildableName("Placeable_Reciever"));
        Assert.Equal(RaftStationHint.Sail, RaftElevationGridMath.ClassifyBuildableName("Placeable_Sail"));
    }

    [Fact]
    public void MapViewportMath_AdaptiveRenderCadence_RelaxesWhenIdleAndRestoresOnMotion()
    {
        float idleInterval = MapViewportMath.ComputeAdaptiveRenderIntervalSeconds(
            configuredRefreshHz: 15,
            posDeltaMeters: 0.04f,
            yawDeltaDegrees: 0.1f,
            pitchDeltaDegrees: 0.0f,
            orthoDeltaMeters: 0.0f,
            out bool isIdle);
        Assert.True(isIdle);
        Assert.Equal(1f / 6f, idleInterval, 4);

        float activeMoveInterval = MapViewportMath.ComputeAdaptiveRenderIntervalSeconds(
            configuredRefreshHz: 15,
            posDeltaMeters: 0.35f,
            yawDeltaDegrees: 0.0f,
            pitchDeltaDegrees: 0.0f,
            orthoDeltaMeters: 0.0f,
            out bool isIdleMove);
        Assert.False(isIdleMove);
        Assert.Equal(1f / 15f, activeMoveInterval, 4);

        float activeTurnInterval = MapViewportMath.ComputeAdaptiveRenderIntervalSeconds(
            configuredRefreshHz: 24,
            posDeltaMeters: 0.0f,
            yawDeltaDegrees: 1.2f,
            pitchDeltaDegrees: 0.0f,
            orthoDeltaMeters: 0.0f,
            out bool isIdleTurn);
        Assert.False(isIdleTurn);
        Assert.Equal(1f / 24f, activeTurnInterval, 4);
    }

    [Fact]
    public void FogOfWarGrid_MergeFrom_PreservesBothInMemoryAndDiskDiscoveryMonotonically()
    {
        var a = new FogOfWarGrid();
        a.RevealCircle(0.0, 0.0, 150.0);
        int countA = a.RevealedCellCount;

        var b = new FogOfWarGrid();
        b.RevealCircle(600.0, -400.0, 150.0);
        b.RecordRaftTrailSample(100.0, 200.0, 0.0);

        Assert.True(a.MergeFrom(b));
        Assert.True(a.RevealedCellCount > countA);
        Assert.True(a.IsRevealed(0.0, 0.0));
        Assert.True(a.IsRevealed(600.0, -400.0));
        Assert.Equal(1, a.TrailCount);
    }

    [Fact]
    public void MinimapDisplayMode_DefaultsToStrategic()
    {
        Assert.Equal(MinimapDisplayMode.Strategic, default(MinimapDisplayMode));
        Assert.Equal(0, (int)MinimapDisplayMode.Strategic);
        Assert.Equal(1, (int)MinimapDisplayMode.Semi3D);
    }

    [Fact]
    public void Semi3DDynamicDirector_ClassifiesAllSixContextsAndComputesExpectedRangesAndPitches()
    {
        var director = new Semi3DDynamicDirector();

        // 1) RaftDeck (sal üzerinde durgun)
        Semi3DDirectorPose deck = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: 1.0f, seaLevelY: 0f,
            lookYawDeg: 0f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: true, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 2f, raftSpeedMps: 0.0f, hasRaftDrift: false, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.RaftDeck, deck.Context);
        Assert.InRange(deck.CameraPitchDeg, 47.5f, 48.5f);
        Assert.InRange(deck.EffectiveOrthoHalfMeters, 107f, 109f); // 200 * 0.54 = 108
        Assert.InRange(deck.WaterSurfaceOpacity, 0.79f, 0.81f);
        Assert.Equal(1.0f, deck.DynamicNearClipMeters, 3);

        // 2) OpenSeaSailing (sal üzerinde hızlı seyir -> eğim 39..45° arası düşer, menzil açılır)
        director.Reset();
        Semi3DDirectorPose sailing = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: 1.0f, seaLevelY: 0f,
            lookYawDeg: 90f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: true, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 1f, raftSpeedMps: 4.5f, hasRaftDrift: true, raftDriftHeadingDeg: 90f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.OpenSeaSailing, sailing.Context);
        Assert.InRange(sailing.CameraPitchDeg, 39.0f, 45.0f);
        Assert.True(sailing.EffectiveOrthoHalfMeters > deck.EffectiveOrthoHalfMeters);

        // 3) SurfaceSwim (su yüzeyinde yüzme)
        director.Reset();
        Semi3DDirectorPose swim = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: -0.1f, seaLevelY: 0f,
            lookYawDeg: 180f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: false, isInWater: true, isSubmerged: false, isSprinting: false, isMoving: true,
            raftDistMeters: 25f, raftSpeedMps: 0f, hasRaftDrift: false, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.SurfaceSwim, swim.Context);
        Assert.InRange(swim.CameraPitchDeg, 49.5f, 50.5f);
        Assert.InRange(swim.EffectiveOrthoHalfMeters, 119f, 121f); // 200 * 0.60 = 120

        // 4) UnderwaterDive (derin dalış -> dik eğim 56..65°, dar menzil 0.45x, su yüzeyi 0, nearClip aktif)
        director.Reset();
        Semi3DDirectorPose dive = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: -12.0f, seaLevelY: 0f,
            lookYawDeg: 45f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: false, isInWater: true, isSubmerged: true, isSprinting: false, isMoving: true,
            raftDistMeters: 40f, raftSpeedMps: 0f, hasRaftDrift: false, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.UnderwaterDive, dive.Context);
        Assert.InRange(dive.CameraPitchDeg, 56.0f, 65.0f);
        Assert.InRange(dive.EffectiveOrthoHalfMeters, 89f, 91f); // 200 * 0.45 = 90
        Assert.Equal(0f, dive.WaterSurfaceOpacity, 3);
        Assert.True(dive.DynamicNearClipMeters > 1.0f);
        Assert.True(dive.UnderwaterBlend01 >= 0.75f);
        Assert.Equal(-12, dive.DepthOrAltitudeMetersRounded);

        // 5) IslandExploration (adada saldan >=16m uzakta)
        director.Reset();
        Semi3DDirectorPose island = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: 3.0f, seaLevelY: 0f,
            lookYawDeg: 0f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: false, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: true,
            raftDistMeters: 32f, raftSpeedMps: 0f, hasRaftDrift: false, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.IslandExploration, island.Context);
        Assert.InRange(island.CameraPitchDeg, 51.5f, 52.5f);
        Assert.InRange(island.EffectiveOrthoHalfMeters, 135f, 137f); // 200 * 0.68 = 136

        // 6) HighAltitude (yüksek tepe/kule >= 7.5m)
        director.Reset();
        Semi3DDirectorPose highAlt = director.Update(new Semi3DDirectorInput(
            playerAbsX: 0, playerAbsZ: 0, playerWorldY: 18.4f, seaLevelY: 0f,
            lookYawDeg: 270f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: false, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 50f, raftSpeedMps: 0f, hasRaftDrift: false, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(Semi3DContextKind.HighAltitude, highAlt.Context);
        Assert.InRange(highAlt.CameraPitchDeg, 55.5f, 56.5f);
        Assert.InRange(highAlt.EffectiveOrthoHalfMeters, 163f, 165f); // 200 * 0.82 = 164
        Assert.True(highAlt.AltitudeBlend01 > 0.5f);
        Assert.Equal(18, highAlt.DepthOrAltitudeMetersRounded);
    }

    [Fact]
    public void Semi3DDynamicDirector_UnderwaterSurfaceCutawayNearClipClearanceAndBathymetricBlend()
    {
        var director = new Semi3DDynamicDirector();

        // Su üstü (-0.1m): su opaklığı 0.80, nearClip 1.0, underwaterBlend 0
        Semi3DDirectorPose above = director.Update(new Semi3DDirectorInput(
            0, 0, -0.1f, 0f, 0f, 0f, true, false, true, false, false, false,
            10f, 0f, false, 0f, 90f, 52f, 1.0f));
        Assert.Equal(0.80f, above.WaterSurfaceOpacity, 3);
        Assert.Equal(1.0f, above.DynamicNearClipMeters, 3);
        Assert.Equal(0f, above.UnderwaterBlend01, 3);

        // Yarı dalış (-1.25m, tam batmamış): su yüzeyi 0.80 ile 0.0 arasında pürüzsüz erimeli, nearClip hâlâ 1.0 (> -2.0m)
        director.Reset();
        Semi3DDirectorPose midFade = director.Update(new Semi3DDirectorInput(
            0, 0, -1.25f, 0f, 0f, 0f, true, false, true, false, false, false,
            10f, 0f, false, 0f, 90f, 52f, 1.0f));
        Assert.InRange(midFade.WaterSurfaceOpacity, 0.30f, 0.50f);
        Assert.Equal(1.0f, midFade.DynamicNearClipMeters, 3);

        // Derin dalış (-15.0m): su yüzeyi tamamen 0, nearClip yükselir ama oyuncunun üstünde >= 5.5m boşluk bırakır
        director.Reset();
        Semi3DDirectorPose deep = director.Update(new Semi3DDirectorInput(
            0, 0, -15.0f, 0f, 0f, 0f, true, false, true, true, false, true,
            30f, 0f, false, 0f, 90f, 52f, 1.0f));
        Assert.Equal(0f, deep.WaterSurfaceOpacity, 3);
        Assert.InRange(deep.DynamicNearClipMeters, 50f, 214f);
        float sinPitch = MathF.Sin(deep.CameraPitchDeg * (MathF.PI / 180f));
        float verticalClearanceAbovePlayer = (220f - deep.DynamicNearClipMeters) * sinPitch;
        Assert.True(verticalClearanceAbovePlayer >= 5.5f,
            $"Su altı nearClip oyuncu üstünde >= 5.5m boşluk bırakmalı (hesaplanan={verticalClearanceAbovePlayer:0.00}m)");
        Assert.InRange(deep.UnderwaterBlend01, 0.9f, 1.0f);
    }

    [Fact]
    public void Semi3DDynamicDirector_EmaSmoothingIsFramerateIndependentAndBanksSafelyOnTurn()
    {
        // 60 FPS vs 20 FPS aynı 0.6s geçiş süresinde neredeyse özdeş eğim/menzil üretmeli
        var dir60 = new Semi3DDynamicDirector();
        var dir20 = new Semi3DDynamicDirector();

        Semi3DDirectorInput StartInput(float t) => new(
            0, 0, 1.0f, 0f, 0f, 0f, true, true, false, false, false, false,
            0f, 0f, false, 0f, 200f, 52f, t);

        Semi3DDirectorInput SailInput(float t) => new(
            0, t * 4.0, 1.0f, 0f, 40f, -15f, true, true, false, false, false, false,
            0f, 4.0f, true, 40f, 200f, 52f, t);

        dir60.Update(StartInput(0f));
        dir20.Update(StartInput(0f));

        Semi3DDirectorPose pose60 = default;
        for (int i = 1; i <= 36; i++)
        {
            pose60 = dir60.Update(SailInput(i / 60f));
        }

        Semi3DDirectorPose pose20 = default;
        for (int i = 1; i <= 12; i++)
        {
            pose20 = dir20.Update(SailInput(i / 20f));
        }

        Assert.InRange(MathF.Abs(pose60.CameraPitchDeg - pose20.CameraPitchDeg), 0f, 0.35f);
        Assert.InRange(MathF.Abs(pose60.EffectiveOrthoHalfMeters - pose20.EffectiveOrthoHalfMeters), 0f, 1.2f);
        Assert.InRange(pose60.HorizonBankDeg, -4.5f, 4.5f);
        Assert.InRange(pose60.FovConePerspectiveScaleY, 0.58f, 1.0f);

        // Hızlı sağa dönüşte horizon bank sıfır dışı ve [-4.5, +4.5] aralığında olmalı
        var turnDir = new Semi3DDynamicDirector();
        turnDir.Update(StartInput(0f));
        float maxAbsBank = 0f;
        for (int i = 1; i <= 15; i++)
        {
            float t = i * 0.03f;
            float yaw = i * 12f; // 400°/s dönüş
            Semi3DDirectorPose p = turnDir.Update(new Semi3DDirectorInput(
                0, 0, 1.0f, 0f, yaw, 0f, true, true, false, false, false, false,
                0f, 0f, false, 0f, 200f, 52f, t));
            Assert.InRange(p.HorizonBankDeg, -4.5f, 4.5f);
            maxAbsBank = MathF.Max(maxAbsBank, MathF.Abs(p.HorizonBankDeg));
        }

        Assert.True(maxAbsBank > 0.5f, "Hızlı dönüşte ufuk yatışı tepki vermeli");
    }

    [Fact]
    public void Semi3DDynamicDirector_CourseLeadForwardLookAheadAndOneToOneMarkerAlignment()
    {
        var director = new Semi3DDynamicDirector();

        // Kuzey-yukarı (RotateWithHeading=false) iken kamera yaw kesin 0° kalmalı
        Semi3DDirectorPose northUp = director.Update(new Semi3DDirectorInput(
            0, 0, 1.0f, 0f, 135f, 0f, rotateWithHeading: false,
            isOnRaft: true, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 0f, raftSpeedMps: 3.5f, hasRaftDrift: true, raftDriftHeadingDeg: 90f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.Equal(0f, northUp.CameraYawDeg, 3);
        Assert.Equal(0f, northUp.HorizonBankDeg, 3);

        // RotateWithHeading=true: oyuncu 0° (Kuzey) bakarken sal 60° (KD) yönüne 4.0 m/s sürükleniyor -> pozitif ama <=18° ön-takip
        director.Reset();
        Semi3DDirectorPose leading = director.Update(new Semi3DDirectorInput(
            0, 0, 1.0f, 0f, 0f, 0f, rotateWithHeading: true,
            isOnRaft: true, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 0f, raftSpeedMps: 4.0f, hasRaftDrift: true, raftDriftHeadingDeg: 60f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.InRange(leading.CameraYawDeg, 1.0f, 18.0f);

        // Dikey bakış açısı modülasyonu: aşağı (+60°) bakış pitch'i artırır, yukarı (-60°) bakış azaltır
        director.Reset();
        Semi3DDirectorPose lookDown = director.Update(new Semi3DDirectorInput(
            0, 0, 1.0f, 0f, 0f, +60f, true, true, false, false, false, false,
            0f, 0f, false, 0f, 200f, 52f, 1.0f));
        director.Reset();
        Semi3DDirectorPose lookUp = director.Update(new Semi3DDirectorInput(
            0, 0, 1.0f, 0f, 0f, -60f, true, true, false, false, false, false,
            0f, 0f, false, 0f, 200f, 52f, 1.0f));
        Assert.True(lookDown.CameraPitchDeg > lookUp.CameraPitchDeg + 6f);

        // İleri bakış odak kaydırması + 1:1 piksel kilitli işaretçi hizalama doğrulaması:
        // Odak ileri kaydığında, oyuncu ekran pozisyonu aşağı (-Y) kayar ama (hedef - oyuncu) göreceli ekran vektörü birebir korunur!
        director.Reset();
        Semi3DDirectorPose aheadPose = director.Update(new Semi3DDirectorInput(
            playerAbsX: 100, playerAbsZ: 200, playerWorldY: 1.0f, seaLevelY: 0f,
            lookYawDeg: 0f, lookPitchDeg: 0f, rotateWithHeading: true,
            isOnRaft: true, isInWater: false, isSubmerged: false, isSprinting: false, isMoving: false,
            raftDistMeters: 0f, raftSpeedMps: 4.5f, hasRaftDrift: true, raftDriftHeadingDeg: 0f,
            basePresetRangeMeters: 200f, configuredBasePitchDeg: 52f, unscaledTime: 1.0f));
        Assert.True(aheadPose.FocusOffsetWorldZ > 25f, "Seyir halinde odak öne (+Z) kaymalı");

        float focusX = 100f + aheadPose.FocusOffsetWorldX;
        float focusY = 1.0f + aheadPose.FocusOffsetWorldY;
        float focusZ = 200f + aheadPose.FocusOffsetWorldZ;

        // Oyuncu ve +40m ilerideki bir ada hedefi aynı odak referansıyla projekte edildiğinde
        IsometricProjectionMath.WorldDeltaToScreenOffset(
            100f - focusX, 1.0f - focusY, 200f - focusZ,
            aheadPose.CameraYawDeg, aheadPose.CameraPitchDeg, aheadPose.EffectiveOrthoHalfMeters, 90f,
            out float pSx, out float pSy);
        IsometricProjectionMath.WorldDeltaToScreenOffset(
            125f - focusX, 1.0f - focusY, 240f - focusZ,
            aheadPose.CameraYawDeg, aheadPose.CameraPitchDeg, aheadPose.EffectiveOrthoHalfMeters, 90f,
            out float tSx, out float tSy);
        IsometricProjectionMath.WorldDeltaToScreenOffset(
            25f, 0f, 40f,
            aheadPose.CameraYawDeg, aheadPose.CameraPitchDeg, aheadPose.EffectiveOrthoHalfMeters, 90f,
            out float relSx, out float relSy);

        Assert.True(pSy < -10f, "İleri odak kaymasında oyuncu kadranın alt yarısında konumlanıp önümüzü açmalı");
        Assert.Equal(relSx, tSx - pSx, 3);
        Assert.Equal(relSy, tSy - pSy, 3);
    }

    [Fact]
    public void Semi3DDynamicDirector_SurvivesNaNInfinityNegativeDtAndWorldShiftSpikes()
    {
        var director = new Semi3DDynamicDirector();

        Semi3DDirectorPose nanPose = director.Update(new Semi3DDirectorInput(
            playerAbsX: double.NaN, playerAbsZ: double.PositiveInfinity,
            playerWorldY: float.NaN, seaLevelY: float.NegativeInfinity,
            lookYawDeg: float.NaN, lookPitchDeg: float.PositiveInfinity,
            rotateWithHeading: true, isOnRaft: true, isInWater: false, isSubmerged: false,
            isSprinting: true, isMoving: true,
            raftDistMeters: float.NaN, raftSpeedMps: float.PositiveInfinity,
            hasRaftDrift: true, raftDriftHeadingDeg: float.NaN,
            basePresetRangeMeters: float.NaN, configuredBasePitchDeg: float.NaN,
            unscaledTime: float.NaN));

        AssertPoseFinite(in nanPose);

        // Normal hareket ardından WorldShift sıçraması (+5000m tek karede) ve zaman geri sarması
        Semi3DDirectorPose p1 = director.Update(new Semi3DDirectorInput(
            10, 20, 1f, 0f, 30f, 5f, true, true, false, false, false, true,
            1f, 2f, true, 30f, 200f, 52f, 10.0f));
        AssertPoseFinite(in p1);

        Semi3DDirectorPose spike = director.Update(new Semi3DDirectorInput(
            5010, -4980, 1f, 0f, 30f, 5f, true, true, false, false, false, true,
            1f, 2f, true, 30f, 200f, 52f, 10.016f));
        AssertPoseFinite(in spike);
        Assert.True(MathF.Abs(spike.FocusOffsetWorldX) < 150f);
        Assert.True(MathF.Abs(spike.FocusOffsetWorldZ) < 150f);

        Semi3DDirectorPose timeRewind = director.Update(new Semi3DDirectorInput(
            5010, -4980, 1f, 0f, 120f, 0f, true, true, false, false, false, false,
            1f, 0f, false, 0f, 200f, 52f, 5.0f));
        AssertPoseFinite(in timeRewind);
    }

    private static void AssertPoseFinite(in Semi3DDirectorPose pose)
    {
        Assert.False(float.IsNaN(pose.CameraYawDeg) || float.IsInfinity(pose.CameraYawDeg));
        Assert.False(float.IsNaN(pose.CameraPitchDeg) || float.IsInfinity(pose.CameraPitchDeg));
        Assert.False(float.IsNaN(pose.EffectiveOrthoHalfMeters) || float.IsInfinity(pose.EffectiveOrthoHalfMeters));
        Assert.False(float.IsNaN(pose.FocusOffsetWorldX) || float.IsInfinity(pose.FocusOffsetWorldX));
        Assert.False(float.IsNaN(pose.FocusOffsetWorldY) || float.IsInfinity(pose.FocusOffsetWorldY));
        Assert.False(float.IsNaN(pose.FocusOffsetWorldZ) || float.IsInfinity(pose.FocusOffsetWorldZ));
        Assert.False(float.IsNaN(pose.HorizonBankDeg) || float.IsInfinity(pose.HorizonBankDeg));
        Assert.False(float.IsNaN(pose.FovConePerspectiveScaleY) || float.IsInfinity(pose.FovConePerspectiveScaleY));
        Assert.False(float.IsNaN(pose.WaterSurfaceOpacity) || float.IsInfinity(pose.WaterSurfaceOpacity));
        Assert.False(float.IsNaN(pose.DynamicNearClipMeters) || float.IsInfinity(pose.DynamicNearClipMeters));
        Assert.False(float.IsNaN(pose.UnderwaterBlend01) || float.IsInfinity(pose.UnderwaterBlend01));
        Assert.False(float.IsNaN(pose.AltitudeBlend01) || float.IsInfinity(pose.AltitudeBlend01));

        Assert.InRange(pose.CameraPitchDeg, IsometricProjectionMath.MinPitchDegrees, IsometricProjectionMath.MaxPitchDegrees);
        Assert.InRange(pose.EffectiveOrthoHalfMeters, 28f, 420f);
        Assert.InRange(pose.HorizonBankDeg, -4.5f, 4.5f);
        Assert.InRange(pose.FovConePerspectiveScaleY, 0.58f, 1.0f);
        Assert.InRange(pose.WaterSurfaceOpacity, 0f, 0.80f);
        Assert.InRange(pose.DynamicNearClipMeters, 1.0f, 520.0f);
        Assert.InRange(pose.UnderwaterBlend01, 0f, 1f);
        Assert.InRange(pose.AltitudeBlend01, 0f, 1f);
    }
}
