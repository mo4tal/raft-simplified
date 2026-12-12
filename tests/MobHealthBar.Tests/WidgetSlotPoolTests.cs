using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class WidgetSlotPoolTests
{
    [Fact]
    public void SlotAffinity_PreservesOngoingDamageChipAndReusesCachedHpStringWhenTupleUnchanged()
    {
        var pool = new WidgetSlotPool(capacity: 2);

        pool.BeginFrame();
        int slotA = pool.AcquireSlot(entityId: 101, currentHp: 100f, maxHp: 100f, out bool isNewA);
        Assert.Equal(0, slotA);
        Assert.True(isNewA);

        Assert.True(pool[slotA].TryRefreshHpText(100f, 100f, HpTextFormat.CurrentAndMax, MobLanguageMode.Turkish, out string initialHp));
        Assert.Equal("100 / 100", initialHp);

        // Aynı tamsayı can değerinde (99.9999 -> ceil ile değil, 100f -> 100) yeniden string üretmemeli
        Assert.False(pool[slotA].TryRefreshHpText(100f, 100f, HpTextFormat.CurrentAndMax, MobLanguageMode.Turkish, out string secondRead));
        Assert.Same(initialHp, secondRead);

        // Hasar ver ve sonraki karede aynı slotun korunduğunu doğrula
        pool[slotA].ChipState.ObserveHealth(75f, 100f);
        pool.EndFrameReleaseUnused();

        pool.BeginFrame();
        int slotNextFrame = pool.AcquireSlot(entityId: 101, currentHp: 75f, maxHp: 100f, out bool isNewNext);
        Assert.Equal(slotA, slotNextFrame);
        Assert.False(isNewNext);
        Assert.Equal(1.0f, pool[slotNextFrame].ChipState.ChipRatio, 3);
        Assert.Equal(0.75f, pool[slotNextFrame].ChipState.PrimaryRatio, 3);

        Assert.True(pool[slotNextFrame].TryRefreshHpText(75f, 100f, HpTextFormat.CurrentAndMax, MobLanguageMode.Turkish, out string damagedHp));
        Assert.Equal("75 / 100", damagedHp);
    }

    [Fact]
    public void SlotEviction_InvalidatesCachedHpTupleAndResetsPhantomChipTrail()
    {
        var pool = new WidgetSlotPool(capacity: 1);

        // Kare 1: Entity #1 (100 -> 60 hasar aldı, aktif chip izi ve "60 / 100" önbelleği var)
        pool.BeginFrame();
        int slot1 = pool.AcquireSlot(entityId: 1, currentHp: 100f, maxHp: 100f, out _);
        pool[slot1].ChipState.ObserveHealth(60f, 100f);
        Assert.True(pool[slot1].TryRefreshHpText(60f, 100f, HpTextFormat.CurrentAndMax, MobLanguageMode.Turkish, out _));
        Assert.True(pool[slot1].TryRefreshNameText("Köpekbalığı", out _));
        Assert.True(pool[slot1].TryRefreshDeltaText(40, out _));
        pool.EndFrameReleaseUnused();

        // Kare 2: Entity #1 ekrandan çıktı, AYNI (60 / 100) can değerine sahip Entity #2 aynı yuvayı devraldı!
        // Tahliye sonrası önbellek sıfırlanmazsa yeni widget güncelleme almaz (bayat cache hatası) ve hayalet hasar izi görünür.
        pool.BeginFrame();
        int slot2 = pool.AcquireSlot(entityId: 2, currentHp: 60f, maxHp: 100f, out bool isNewlyBound);
        Assert.Equal(0, slot2);
        Assert.True(isNewlyBound);

        WidgetSlotState rebound = pool[slot2];
        Assert.Equal(0.60f, rebound.ChipState.PrimaryRatio, 3);
        Assert.Equal(0.60f, rebound.ChipState.ChipRatio, 3);
        Assert.Equal(0, rebound.ChipState.DisplayedDamageDelta);

        // Aynı 60 / 100 sayısına rağmen yeni bağlanan yaratıkta TryRefreshHpText mutlaka true dönmeli!
        Assert.True(rebound.TryRefreshHpText(60f, 100f, HpTextFormat.CurrentAndMax, MobLanguageMode.Turkish, out string freshHp));
        Assert.Equal("60 / 100", freshHp);
        Assert.True(rebound.TryRefreshNameText("Yaban Domuzu", out string freshName));
        Assert.Equal("Yaban Domuzu", freshName);
    }

    [Fact]
    public void HpTextFormatter_HandlesSubIntegerAliveHpAndPercentageFormats()
    {
        // 0.25 HP kalan canlı yaratık "0 / 100" yerine "1 / 100" göstermeli
        int aliveQuantized = HpTextFormatter.QuantizeDisplayHp(0.25f);
        Assert.Equal(1, aliveQuantized);

        Assert.Equal("%75", HpTextFormatter.FormatHp(75, 100, HpTextFormat.Percentage, MobLanguageMode.Turkish));
        Assert.Equal("75%", HpTextFormatter.FormatHp(75, 100, HpTextFormat.Percentage, MobLanguageMode.English));
        Assert.Equal("75", HpTextFormatter.FormatHp(75, 100, HpTextFormat.CurrentOnly, MobLanguageMode.Turkish));
        Assert.Equal(string.Empty, HpTextFormatter.FormatHp(75, 100, HpTextFormat.Hidden, MobLanguageMode.Turkish));
        Assert.Equal("-15", HpTextFormatter.FormatDamageDelta(15));
    }
}
