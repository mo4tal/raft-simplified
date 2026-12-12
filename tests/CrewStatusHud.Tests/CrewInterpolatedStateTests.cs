using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewInterpolatedStateTests
{
    [Fact]
    public void SyncedPackets_InterpolateSmoothlyAndSnapOnInitialOrDeath()
    {
        var state = new CrewInterpolatedState();
        var msg1 = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            sequence: 1,
            new CrewSyncSnapshot(0.90f, 0.20f, 0.80f, 0f, 0.70f, 0f, 1.0f, 0.50f, CrewStatusFlags.None));

        Assert.True(state.TryApplySyncedPacket(in msg1, 10f));
        Assert.True(state.HasSyncedTelemetry);
        Assert.Equal(0.90f, state.Hp, 3);
        Assert.Equal(0.80f, state.Thirst, 3);
        Assert.Equal(0.50f, state.Armor, 3);

        // Yumuşak susuzluk artışı paketler arası ara değere kaymalı
        var msg2 = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            sequence: 2,
            new CrewSyncSnapshot(0.90f, 0.20f, 0.40f, 0f, 0.70f, 0f, 1.0f, 0.50f, CrewStatusFlags.None));
        Assert.True(state.TryApplySyncedPacket(in msg2, 11f));
        state.Step(0.05f, lerpSpeed: 10f);
        Assert.True(state.Thirst < 0.80f && state.Thirst > 0.40f);

        state.Step(0.50f, lerpSpeed: 10f);
        state.Step(0.50f, lerpSpeed: 10f);
        Assert.Equal(0.40f, state.Thirst, 2);

        // Baygınlığa geçiş anında 0 HP'ye oturmalı
        var msgDead = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            sequence: 3,
            new CrewSyncSnapshot(0f, 0f, 0.40f, 0f, 0.70f, 0f, 1.0f, 0.50f, CrewStatusFlags.Dead));
        Assert.True(state.TryApplySyncedPacket(in msgDead, 12f));
        Assert.Equal(0f, state.Hp, 3);
        Assert.True((state.Flags & CrewStatusFlags.Dead) != 0);
    }

    [Fact]
    public void StaleAndDuplicatePackets_AreRejected_WhileWrapAroundAndReconnectAreAccepted()
    {
        var state = new CrewInterpolatedState();
        var s = new CrewSyncSnapshot(0.8f, 0f, 0.8f, 0f, 0.8f, 0f, 1f, 0f, CrewStatusFlags.None);

        Assert.True(state.TryApplySyncedPacket(new CrewSyncMessage(CrewSyncPacketKind.State, 65534, s), 10f));
        Assert.False(state.TryApplySyncedPacket(new CrewSyncMessage(CrewSyncPacketKind.State, 65534, s), 10.5f));
        Assert.False(state.TryApplySyncedPacket(new CrewSyncMessage(CrewSyncPacketKind.State, 65533, s), 10.6f));
        Assert.True(state.TryApplySyncedPacket(new CrewSyncMessage(CrewSyncPacketKind.State, 0, s), 11f));

        // 18s üzeri sessizlikten sonra yeniden bağlanan arkadaşın seq=1 paketi kabul edilmeli
        Assert.True(state.TryApplySyncedPacket(new CrewSyncMessage(CrewSyncPacketKind.State, 1, s), 35f));
    }

    [Fact]
    public void ModlessFallback_NeverFabricatesHungerOrThirstAndReportsVanillaFlags()
    {
        var state = new CrewInterpolatedState();
        state.ApplyVanillaFallback(
            healthNormalized: 0.42f,
            isDead: false,
            beingCarried: false,
            sleeping: true);

        Assert.Equal(CrewTelemetrySource.VanillaFallback, state.TelemetrySource);
        Assert.False(state.HasSyncedTelemetry);
        Assert.Equal(0.42f, state.Hp, 3);
        Assert.Equal(0f, state.BonusHp, 3);
        Assert.Equal(1f, state.Thirst, 3);
        Assert.Equal(1f, state.Hunger, 3);
        Assert.Equal(1f, state.Oxygen, 3);
        Assert.Equal(0f, state.Armor, 3);
        Assert.Equal(CrewStatusFlags.Sleeping, state.Flags);
    }

    [Fact]
    public void EvaluateSummary_ComputesDownedAndCriticalCorrectly()
    {
        var state = new CrewInterpolatedState();
        state.ApplyVanillaFallback(healthNormalized: 0.12f, isDead: false, beingCarried: false, sleeping: false);
        state.EvaluateSummary(out float hp, out bool downed, out bool critical);
        Assert.Equal(0.12f, hp, 3);
        Assert.False(downed);
        Assert.True(critical);

        state.ApplyVanillaFallback(healthNormalized: 0.50f, isDead: true, beingCarried: true, sleeping: false);
        state.EvaluateSummary(out hp, out downed, out critical);
        Assert.Equal(0f, hp, 3);
        Assert.True(downed);
        Assert.False(critical);

        // Senkronlu oksijen < %15 iken de kritik kabul edilmeli
        var lowOxy = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            1,
            new CrewSyncSnapshot(0.85f, 0f, 0.80f, 0f, 0.80f, 0f, 0.10f, 0f, CrewStatusFlags.Underwater));
        Assert.True(state.TryApplySyncedPacket(in lowOxy, 1f));
        state.EvaluateSummary(out hp, out downed, out critical);
        Assert.Equal(0.85f, hp, 3);
        Assert.False(downed);
        Assert.True(critical);
    }

    [Fact]
    public void EvaluateSummary_NeverInfersDownedFromZeroHpWithoutDeadFlag()
    {
        var state = new CrewInterpolatedState();
        state.ApplyVanillaFallback(healthNormalized: 0f, isDead: false, beingCarried: false, sleeping: false);
        state.EvaluateSummary(out float hp, out bool downed, out bool critical);
        Assert.Equal(0f, hp, 3);
        Assert.False(downed);
        Assert.True(critical);

        // Senkron pakette 0 HP ancak Dead bayrağı yoksa da asla baygın sayılmamalı
        var aliveZeroHp = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            1,
            new CrewSyncSnapshot(0f, 0f, 0.9f, 0f, 0.9f, 0f, 1f, 0f, CrewStatusFlags.None));
        Assert.True(state.TryApplySyncedPacket(in aliveZeroHp, 2f));
        state.EvaluateSummary(out hp, out downed, out critical);
        Assert.False(downed);
        Assert.True(critical);
    }

    [Fact]
    public void SyncedState_RejectsVanillaFallbackLatching_AndClearsReviveAndCarryImmediately()
    {
        var state = new CrewInterpolatedState();
        var aliveMsg = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            5,
            new CrewSyncSnapshot(0.80f, 0.10f, 0.70f, 0f, 0.60f, 0f, 1.0f, 0.25f, CrewStatusFlags.None));
        Assert.True(state.TryApplySyncedPacket(in aliveMsg, 1f));

        // ApplyVanillaFallback senkronlu durumdayken ASLA yapışkan bayrak kitlememeli
        state.ApplyVanillaFallback(0f, isDead: true, beingCarried: true, sleeping: true);
        Assert.True(state.HasSyncedTelemetry);
        Assert.Equal(CrewStatusFlags.None, state.Flags);
        Assert.Equal(0.80f, state.Hp, 3);

        // Bayat vanillaPlayerDead=true sinyali hayattaki senkronlu oyuncuyu sahte BAYGIN yapmamalı
        state.ObserveVanillaImmediateSignals(vanillaPlayerDead: true, vanillaBeingCarried: false, vanillaSleeping: false);
        Assert.Equal(CrewStatusFlags.None, state.Flags);

        // Gerçek baygınlık paketi geldikten sonra taşınma canlı izlenmeli ve bırakıldığında anında temizlenmeli
        var deadMsg = new CrewSyncMessage(
            CrewSyncPacketKind.State,
            6,
            new CrewSyncSnapshot(0f, 0f, 0.70f, 0f, 0.60f, 0f, 1.0f, 0.25f, CrewStatusFlags.Dead));
        Assert.True(state.TryApplySyncedPacket(in deadMsg, 2f));
        Assert.True((state.Flags & CrewStatusFlags.Dead) != 0);
        Assert.Equal(0f, state.Hp, 3);

        state.ObserveVanillaImmediateSignals(vanillaPlayerDead: true, vanillaBeingCarried: true, vanillaSleeping: false);
        Assert.True((state.Flags & CrewStatusFlags.BeingCarried) != 0);

        state.ObserveVanillaImmediateSignals(vanillaPlayerDead: true, vanillaBeingCarried: false, vanillaSleeping: false);
        Assert.False((state.Flags & CrewStatusFlags.BeingCarried) != 0);
        Assert.True((state.Flags & CrewStatusFlags.Dead) != 0);

        // Yatakta canlanma / yeniden doğma (vanillaPlayerDead: true -> false): Dead & BeingCarried anında silinmeli, HP >= 0.25f olmalı
        state.ObserveVanillaImmediateSignals(vanillaPlayerDead: true, vanillaBeingCarried: true, vanillaSleeping: false);
        state.ObserveVanillaImmediateSignals(vanillaPlayerDead: false, vanillaBeingCarried: false, vanillaSleeping: false);
        Assert.False((state.Flags & CrewStatusFlags.Dead) != 0);
        Assert.False((state.Flags & CrewStatusFlags.BeingCarried) != 0);
        Assert.True(state.Hp >= 0.25f);

        // Sonraki paket gelene kadar Step() canı tekrar 0'a çekmemeli
        state.Step(0.5f, lerpSpeed: 14f);
        Assert.True(state.Hp >= 0.25f);

        state.EvaluateSummary(out float revivedHp, out bool revivedDowned, out _);
        Assert.False(revivedDowned);
        Assert.True(revivedHp >= 0.25f);

        state.Reset();
        Assert.Equal(CrewTelemetrySource.None, state.TelemetrySource);
        Assert.False(state.HasSyncedTelemetry);
        Assert.Equal(1f, state.Hp, 3);
        Assert.Equal(CrewStatusFlags.None, state.Flags);
    }
}
