using System.Globalization;
using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewSyncProtocolTests
{
    [Fact]
    public void Prefix_IsPureAsciiAndDisjointFromOtherSuiteProtocols()
    {
        Assert.Equal("[RSC|1|", CrewSyncProtocol.Prefix);
        Assert.StartsWith("[RS", CrewSyncProtocol.Prefix, StringComparison.Ordinal);
        foreach (char c in CrewSyncProtocol.Prefix)
        {
            Assert.True(c >= 32 && c <= 126);
        }

        string[] otherPrefixes = { "[RSG|1|", "[RSH|1|BREAK|", "[RSM|1|" };
        foreach (string other in otherPrefixes)
        {
            Assert.False(CrewSyncProtocol.Prefix.StartsWith(other, StringComparison.Ordinal));
            Assert.False(other.StartsWith(CrewSyncProtocol.Prefix, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void EncodeDecodeState_RoundtripsAllQuantizedStatsAndFlags()
    {
        var snapshot = new CrewSyncSnapshot(
            hp: 0.742f,
            bonusHp: 0.315f,
            thirst: 0.618f,
            bonusThirst: 0.125f,
            hunger: 0.489f,
            bonusHunger: 0.050f,
            oxygen: 0.875f,
            armor: 0.450f,
            flags: CrewStatusFlags.Underwater | CrewStatusFlags.Consuming | CrewStatusFlags.Ziplining);

        string wire = CrewSyncProtocol.EncodeState(42, in snapshot);
        Assert.Equal("[RSC|1|S|42|742|315|618|125|489|50|875|450|112]", wire);
        Assert.True(CrewSyncProtocol.IsCrewWireMessage(wire));

        Assert.True(CrewSyncProtocol.TryDecode(wire, out CrewSyncMessage decoded));
        Assert.Equal(CrewSyncPacketKind.State, decoded.Kind);
        Assert.Equal((ushort)42, decoded.Sequence);
        Assert.Equal(0.742f, decoded.Snapshot.Hp, 3);
        Assert.Equal(0.315f, decoded.Snapshot.BonusHp, 3);
        Assert.Equal(0.618f, decoded.Snapshot.Thirst, 3);
        Assert.Equal(0.125f, decoded.Snapshot.BonusThirst, 3);
        Assert.Equal(0.489f, decoded.Snapshot.Hunger, 3);
        Assert.Equal(0.050f, decoded.Snapshot.BonusHunger, 3);
        Assert.Equal(0.875f, decoded.Snapshot.Oxygen, 3);
        Assert.Equal(0.450f, decoded.Snapshot.Armor, 3);
        Assert.Equal(CrewStatusFlags.Underwater | CrewStatusFlags.Consuming | CrewStatusFlags.Ziplining, decoded.Snapshot.Flags);
    }

    [Fact]
    public void EncodeDecodeRequest_RoundtripsWithWhitespaceTolerance()
    {
        string req = CrewSyncProtocol.EncodeRequest();
        Assert.Equal("[RSC|1|REQ]", req);
        Assert.True(CrewSyncProtocol.TryDecode("  " + req + "  ", out CrewSyncMessage decoded));
        Assert.Equal(CrewSyncPacketKind.Request, decoded.Kind);
    }

    [Fact]
    public void EncodeDecode_IsInvariantUnderTurkishLocale()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            var snap = new CrewSyncSnapshot(0.5f, 0.25f, 0.8f, 0.1f, 0.7f, 0.0f, 0.9f, 0.33f, CrewStatusFlags.Carrying);
            string wire = CrewSyncProtocol.EncodeState(65535, in snap);
            Assert.True(CrewSyncProtocol.TryDecode(wire, out CrewSyncMessage msg));
            Assert.Equal((ushort)65535, msg.Sequence);
            Assert.Equal(snap, msg.Snapshot);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Selam ekip!")]
    [InlineData("[RSM|1|STATE|1|0|0|0|0|0|0|0|0|]")]
    [InlineData("[RSC|1|S|1|500]")]
    [InlineData("[RSC|1|S|70000|500|0|500|0|500|0|1000|0|0]")]
    [InlineData("[RSC|1|S|1|-5|0|500|0|500|0|1000|0|0]")]
    [InlineData("[RSC|1|S|1|1001|0|500|0|500|0|1000|0|0]")]
    [InlineData("[RSC|1|X|1|500|0|500|0|500|0|1000|0|0]")]
    public void TryDecode_RejectsMalformedOrForeignMessages(string? wire)
    {
        Assert.False(CrewSyncProtocol.TryDecode(wire, out _));
    }

    [Fact]
    public void IsNewerSequence_ProtectsAgainstDuplicatesStaleAndUShortWrapAround()
    {
        Assert.True(CrewSyncProtocol.IsNewerSequence(2, 1));
        Assert.False(CrewSyncProtocol.IsNewerSequence(2, 2));
        Assert.False(CrewSyncProtocol.IsNewerSequence(1, 2));

        // ushort wrap-around: 65534 -> 65535 -> 0 -> 1 -> 2
        Assert.True(CrewSyncProtocol.IsNewerSequence(65535, 65534));
        Assert.True(CrewSyncProtocol.IsNewerSequence(0, 65535));
        Assert.True(CrewSyncProtocol.IsNewerSequence(1, 65535));
        Assert.True(CrewSyncProtocol.IsNewerSequence(2, 65534));

        // Eski paket wrap-around sınırının gerisinde kalmışsa reddedilmeli
        Assert.False(CrewSyncProtocol.IsNewerSequence(65535, 0));
        Assert.False(CrewSyncProtocol.IsNewerSequence(65530, 5));
    }

    [Theory]
    [InlineData(-0.25f, 0)]
    [InlineData(0f, 0)]
    [InlineData(0.3333f, 333)]
    [InlineData(1.0f, 1000)]
    [InlineData(1.8f, 1000)]
    [InlineData(float.NaN, 0)]
    [InlineData(float.NegativeInfinity, 0)]
    [InlineData(float.PositiveInfinity, 1000)]
    public void Quantize01_ClampsAndHandlesEdgeFloatsSafely(float raw, int expected)
    {
        Assert.Equal(expected, CrewSyncSnapshot.Quantize01(raw));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Normal chat message", false)]
    [InlineData("[RSM|1|STATE|1|0]", false)]
    [InlineData("[RSG|1|SYNC|0|0]", false)]
    [InlineData("[RSC|1|REQ]", true)]
    [InlineData("[RSC|1|S|1|1000|0|1000|0|1000|0|1000|0|0]", true)]
    public void IsCrewWireMessage_MatchesOnlyCrewPrefix(string? raw, bool expected)
    {
        Assert.Equal(expected, CrewSyncProtocol.IsCrewWireMessage(raw));
    }
}
