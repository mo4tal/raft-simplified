using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewAdaptiveSyncSchedulerTests
{
    private static CrewSyncSnapshot MakeSnap(float hp = 1f, float thirst = 1f, float hunger = 1f, float oxygen = 1f, CrewStatusFlags flags = CrewStatusFlags.None) =>
        new(hp, 0f, thirst, 0f, hunger, 0f, oxygen, 0f, flags);

    [Fact]
    public void SinglePlayerOrZeroRemoteUsers_NeverSendsAnyPackets()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot snap = MakeSnap(hp: 0.4f, flags: CrewStatusFlags.Dead);

        Assert.False(scheduler.ShouldBroadcast(10f, isSinglePlayerMode: true, remoteUserCount: 0, in snap, out _));
        Assert.False(scheduler.ShouldBroadcast(20f, isSinglePlayerMode: true, remoteUserCount: 2, in snap, out _));
        Assert.False(scheduler.ShouldBroadcast(30f, isSinglePlayerMode: false, remoteUserCount: 0, in snap, out _));
        Assert.False(scheduler.HasSentAny);
    }

    [Fact]
    public void FirstMultiplayerTick_SendsImmediatelyWithSequenceOne()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot snap = MakeSnap();

        Assert.True(scheduler.ShouldBroadcast(1.0f, isSinglePlayerMode: false, remoteUserCount: 1, in snap, out ushort seq));
        Assert.Equal((ushort)1, seq);
        Assert.True(scheduler.HasSentAny);
    }

    [Fact]
    public void UrgentDamage_Respects015Debounce_WhileFlagTransitionsSyncIn004Seconds()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot initial = MakeSnap(hp: 1.0f);
        Assert.True(scheduler.ShouldBroadcast(10.0f, false, 1, in initial, out _));

        // 0.10s sonra >= %2 hasar -> 0.15s dolmadığı için bekletilmeli
        CrewSyncSnapshot damaged = MakeSnap(hp: 0.90f);
        Assert.False(scheduler.ShouldBroadcast(10.10f, false, 1, in damaged, out _));

        // 0.15s dolduğunda anında gönderilmeli
        Assert.True(scheduler.ShouldBroadcast(10.16f, false, 1, in damaged, out ushort seq2));
        Assert.Equal((ushort)2, seq2);

        // Bayrak değişimi (Dead/Revive/Carry/Sleep/Underwater) 0.04s hızlı debounce yolunu kullanmalı
        CrewSyncSnapshot downed = MakeSnap(hp: 0.0f, flags: CrewStatusFlags.Dead);
        Assert.False(scheduler.ShouldBroadcast(10.18f, false, 1, in downed, out _));
        Assert.True(scheduler.ShouldBroadcast(10.205f, false, 1, in downed, out ushort seq3));
        Assert.Equal((ushort)3, seq3);

        CrewSyncSnapshot revived = MakeSnap(hp: 0.50f, flags: CrewStatusFlags.None);
        Assert.False(scheduler.ShouldBroadcast(10.22f, false, 1, in revived, out _));
        Assert.True(scheduler.ShouldBroadcast(10.25f, false, 1, in revived, out ushort seq4));
        Assert.Equal((ushort)4, seq4);
    }

    [Fact]
    public void NormalStatChange_Respects085SecondDebounce()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot initial = MakeSnap(thirst: 1.00f);
        Assert.True(scheduler.ShouldBroadcast(5.0f, false, 2, in initial, out _));

        // %2 susuzluk düşüşü (>= %1.5 normal eşik, ancak acil değil)
        CrewSyncSnapshot slightlyThirsty = MakeSnap(thirst: 0.98f);
        Assert.False(scheduler.ShouldBroadcast(5.40f, false, 2, in slightlyThirsty, out _));
        Assert.False(scheduler.ShouldBroadcast(5.80f, false, 2, in slightlyThirsty, out _));
        Assert.True(scheduler.ShouldBroadcast(5.86f, false, 2, in slightlyThirsty, out ushort seq));
        Assert.Equal((ushort)2, seq);
    }

    [Fact]
    public void SteadyState_EmitsHeartbeatEvery45Seconds()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot steady = MakeSnap(hp: 0.80f, thirst: 0.70f, hunger: 0.65f);
        Assert.True(scheduler.ShouldBroadcast(0.0f, false, 1, in steady, out _));

        // < %1.5 küçük sapma ile 4.4s boyunca gönderilmemeli
        CrewSyncSnapshot tinyDrift = MakeSnap(hp: 0.80f, thirst: 0.695f, hunger: 0.65f);
        Assert.False(scheduler.ShouldBroadcast(2.0f, false, 1, in tinyDrift, out _));
        Assert.False(scheduler.ShouldBroadcast(4.40f, false, 1, in tinyDrift, out _));
        Assert.True(scheduler.ShouldBroadcast(4.51f, false, 1, in tinyDrift, out ushort seq));
        Assert.Equal((ushort)2, seq);
    }

    [Fact]
    public void MarkRequestedFullSync_AndReset_WorkAsExpected()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        CrewSyncSnapshot steady = MakeSnap();
        Assert.True(scheduler.ShouldBroadcast(10.0f, false, 1, in steady, out _));

        scheduler.MarkRequestedFullSync();
        Assert.True(scheduler.ShouldBroadcast(10.06f, false, 1, in steady, out ushort seq));
        Assert.Equal((ushort)2, seq);

        scheduler.Reset();
        Assert.False(scheduler.HasSentAny);
        Assert.True(scheduler.ShouldBroadcast(1.0f, false, 1, in steady, out ushort afterReset));
        Assert.Equal((ushort)1, afterReset);
    }

    [Fact]
    public void BonusHpChange_TriggersUrgentDebounce_AndTimeRewindSafe()
    {
        var scheduler = new CrewAdaptiveSyncScheduler();
        var baseSnap = new CrewSyncSnapshot(1f, 0.50f, 1f, 0f, 1f, 0f, 1f, 0f, CrewStatusFlags.None);
        Assert.True(scheduler.ShouldBroadcast(10f, false, 1, in baseSnap, out _));

        var bonusDropped = new CrewSyncSnapshot(1f, 0.45f, 1f, 0f, 1f, 0f, 1f, 0f, CrewStatusFlags.None);
        Assert.False(scheduler.ShouldBroadcast(10.10f, false, 1, in bonusDropped, out _));
        Assert.True(scheduler.ShouldBroadcast(10.16f, false, 1, in bonusDropped, out ushort seq2));
        Assert.Equal((ushort)2, seq2);

        // Saat geriye sararsa donmadan kurtulmalı
        Assert.True(scheduler.ShouldBroadcast(2.0f, false, 1, in bonusDropped, out ushort seq3));
        Assert.Equal((ushort)3, seq3);
    }
}
