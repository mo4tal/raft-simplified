using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewWidgetSlotPoolTests
{
    [Fact]
    public void BadgeResolver_RespectsContextualPriorityAndArmorCache()
    {
        // Taşınıyor > BAYGIN > Uyuyor > Nefes > Zırh %
        Assert.Equal(
            CrewBadgeKind.BeingCarried,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.Dead | CrewStatusFlags.BeingCarried, true, 0.2f, 0.8f, out string carried));
        Assert.Equal("Taşınıyor", carried);

        Assert.Equal(
            CrewBadgeKind.Downed,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.Dead | CrewStatusFlags.Sleeping, true, 1f, 0.5f, out string downed));
        Assert.Equal("BAYGIN", downed);

        Assert.Equal(
            CrewBadgeKind.Sleeping,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.Sleeping | CrewStatusFlags.Underwater, true, 0.5f, 0.5f, out string sleep));
        Assert.Equal("Uyuyor", sleep);

        Assert.Equal(
            CrewBadgeKind.Underwater,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.Underwater, true, 0.99f, 0.5f, out string breath));
        Assert.Equal("Nefes", breath);

        Assert.Equal(
            CrewBadgeKind.Armor,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.None, true, 1.0f, 0.45f, out string armor1));
        Assert.Equal("Zırh %45", armor1);

        Assert.Equal(
            CrewBadgeKind.Armor,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.None, true, 1.0f, 0.45f, out string armor2));
        Assert.Same(armor1, armor2);

        // Aktif hiçbir durum yokken rozet gizli kalmalı
        Assert.Equal(
            CrewBadgeKind.None,
            CrewBadgeResolver.Resolve(true, CrewStatusFlags.None, true, 1.0f, 0f, out string empty));
        Assert.Equal(string.Empty, empty);
    }

    [Fact]
    public void SlotPool_MaintainsAffinityAndClearsCachesOnEviction()
    {
        var pool = new CrewWidgetSlotPool(capacity: 2);

        pool.BeginFrame();
        int slotA = pool.AcquireSlot(entityId: 10, normalizedHp: 0.90f, out bool isNewA);
        Assert.Equal(0, slotA);
        Assert.True(isNewA);
        Assert.True(pool[slotA].TryRefreshNameText("Kaptan", out string n1));
        Assert.False(pool[slotA].TryRefreshNameText("Kaptan", out string n2));
        Assert.Same(n1, n2);
        pool[slotA].ChipState.ObserveHealth(0.55f);

        int slotB = pool.AcquireSlot(entityId: 20, normalizedHp: 1.0f, out bool isNewB);
        Assert.Equal(1, slotB);
        Assert.True(isNewB);
        pool.EndFrameReleaseUnused();

        // Sonraki karede entity 10 aynı slotta kalmalı ve chip izini korumalı; entity 20 düştü, yerine entity 30 gelmeli
        pool.BeginFrame();
        int slotA2 = pool.AcquireSlot(entityId: 10, normalizedHp: 0.55f, out bool isNewA2);
        Assert.Equal(0, slotA2);
        Assert.False(isNewA2);
        Assert.Equal(0.90f, pool[slotA2].ChipState.ChipRatio, 3);

        int slotC = pool.AcquireSlot(entityId: 30, normalizedHp: 0.70f, out bool isNewC);
        Assert.Equal(1, slotC);
        Assert.True(isNewC);
        Assert.Equal(0.70f, pool[slotC].ChipState.ChipRatio, 3);
        Assert.True(pool[slotC].TryRefreshNameText("Denizci", out _));
        pool.EndFrameReleaseUnused();

        pool.ReleaseEntity(10);
        Assert.False(pool[0].IsBound);
        Assert.Equal(CrewStatusVisibilityEvaluator.DefaultBarOpacity, pool[0].FocusAlphaFactor, 3);
        pool.ResetAll();
        Assert.False(pool[1].IsBound);
    }

    [Fact]
    public void BadgeDisabledAndPoolCapacity8_BehaveAsContracted()
    {
        Assert.Equal(
            CrewBadgeKind.None,
            CrewBadgeResolver.Resolve(false, CrewStatusFlags.Dead, true, 0.1f, 0.9f, out string disabledText));
        Assert.Equal(string.Empty, disabledText);

        Assert.Equal("Zırh %0", CrewBadgeResolver.FormatArmorPercent(-10));
        Assert.Equal("Zırh %100", CrewBadgeResolver.FormatArmorPercent(250));

        var pool = new CrewWidgetSlotPool();
        Assert.Equal(8, pool.Capacity);

        pool.BeginFrame();
        Assert.Equal(-1, pool.AcquireSlot(0, 1f, out bool unbound));
        Assert.False(unbound);
        for (int id = 1; id <= 8; id++)
        {
            Assert.True(pool.AcquireSlot(id, 1f, out _) >= 0);
        }

        // Havuz tamamen doluyken 9. oyuncu aktif çerçevede yer bulamamalı
        Assert.Equal(-1, pool.AcquireSlot(9, 1f, out _));
        pool.EndFrameReleaseUnused();
    }
}
