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
}
