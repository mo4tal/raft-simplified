using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewDynamicHealthAndNameLayoutTests
{
    [Fact]
    public void NameSafeBoxHeight_ExceedsNotoSemiCondensedLineHeight_PreventingTmpEllipsisZeroGlyphClip()
    {
        // NotoSemiCondensedRussianRegular ~1.362x satır yüksekliğine sahiptir; 12.8pt * 1.362 = 17.43px.
        // Eski 16px kutu TMP Ellipsis'te karakter 0'da unicode=3u (0 glif) kesmesine yol açıyordu.
        float notoActualLineHeight = CrewWidgetMetrics.NameFontSize * 1.362f;

        Assert.True(CrewWidgetMetrics.NameSafeRectHeight >= 26f);
        Assert.True(CrewWidgetMetrics.NameSafeRectHeight > notoActualLineHeight + 8f);
        Assert.True(CrewWidgetMetrics.ComputeSafeSingleLineBoxHeight(CrewWidgetMetrics.NameFontSize) >= 26f);
        Assert.True(CrewWidgetMetrics.BadgeSafeLabelHeight >= 18f);
        Assert.True(CrewWidgetMetrics.NameDisplayRectWidth >= CrewWidgetMetrics.WidgetWidth);
    }

    [Fact]
    public void CompositeHealth_BonusShieldDamageAndHealing_ProduceDistinctTrailsAndDeltas()
    {
        var chip = default(CrewDamageChipState);
        chip.ObserveCompositeHealth(baseHpRatio: 1.0f, bonusHpRatio: 0.5f);

        Assert.True(chip.IsInitialized);
        Assert.Equal(1.0f, chip.PrimaryRatio, 3);
        Assert.Equal(0.5f, chip.BonusPrimaryRatio, 3);
        Assert.Equal(0.5f, chip.BonusChipRatio, 3);

        // Bonus kalkan darbe alır (0.50 -> 0.15)
        chip.ObserveCompositeHealth(baseHpRatio: 1.0f, bonusHpRatio: 0.15f);
        Assert.Equal(0.15f, chip.BonusPrimaryRatio, 3);
        Assert.Equal(0.50f, chip.BonusChipRatio, 3);
        Assert.True(chip.FlashNormalized > 0.9f);
        Assert.True(chip.ImpactPopNormalized > 0.9f);
        Assert.True(chip.IsInRecentCombat);
        Assert.True(chip.DisplayedSignedDelta < 0);

        // Kayma sonrası bonus izi kapanır
        chip.Step(1.6f);
        Assert.Equal(0.15f, chip.BonusChipRatio, 3);

        // Ana can düşer sonra iyileşir
        chip.ObserveCompositeHealth(baseHpRatio: 0.60f, bonusHpRatio: 0f);
        Assert.Equal(0.60f, chip.PrimaryRatio, 3);
        Assert.Equal(1.00f, chip.ChipRatio, 3);

        chip.Step(2.0f);
        chip.ObserveCompositeHealth(baseHpRatio: 0.85f, bonusHpRatio: 0f);
        Assert.Equal(0.85f, chip.PrimaryRatio, 3);
        Assert.Equal(0.60f, chip.HealOriginRatio, 3);
        Assert.True(chip.HealHighlightAlpha > 0.25f);
        Assert.True(chip.DisplayedSignedDelta > 0);
        Assert.True(chip.DeltaAlpha > 0.9f);

        chip.Step(1.5f);
        Assert.Equal(0.85f, chip.HealOriginRatio, 3);
        Assert.Equal(0f, chip.HealHighlightAlpha, 3);
    }

    [Fact]
    public void VanillaHealthEstimator_TracksDamageRecoversOverTimeAndResetsOnRevive()
    {
        var est = default(CrewVanillaHealthEstimator);
        float initHp = est.ObserveRawVanillaSample(
            rawNormalizedHp: 1.0f,
            isDead: false,
            isSleeping: false,
            nowSeconds: 0f,
            deltaTime: 0.016f);

        Assert.True(est.IsInitialized);
        Assert.Equal(1.0f, initHp, 3);
        Assert.Equal(1.0f, est.EstimatedHp, 3);

        est.NotifyExplicitDamage(normalizedDamage: 0.35f, nowSeconds: 10f);
        Assert.Equal(0.65f, est.EstimatedHp, 3);

        // Bekleme penceresinde (< 10 sn) can henüz pasif yenilenmez
        float heldHp = est.ObserveRawVanillaSample(
            rawNormalizedHp: 0.65f,
            isDead: false,
            isSleeping: false,
            nowSeconds: 12f,
            deltaTime: 0.5f);
        Assert.Equal(0.65f, heldHp, 3);

        // Uzun süre hasar almazsa pasif toparlanma %100'e dönüp bayat ham 0.65 değerinde takılı kalmaz
        for (int i = 0; i < 80; i++)
        {
            est.ObserveRawVanillaSample(
                rawNormalizedHp: 0.65f,
                isDead: false,
                isSleeping: false,
                nowSeconds: 22f + i * 0.5f,
                deltaTime: 0.5f);
        }

        Assert.Equal(1.0f, est.EstimatedHp, 3);

        // Baygınlık ve dirilme geçişi
        float downedHp = est.ObserveRawVanillaSample(
            rawNormalizedHp: 0f,
            isDead: true,
            isSleeping: false,
            nowSeconds: 90f,
            deltaTime: 0.1f);
        Assert.Equal(0f, downedHp, 3);

        float revivedHp = est.ObserveRawVanillaSample(
            rawNormalizedHp: 0f,
            isDead: false,
            isSleeping: false,
            nowSeconds: 95f,
            deltaTime: 0.1f);
        Assert.Equal(CrewVanillaHealthEstimator.DefaultReviveHpFloor, revivedHp, 3);
    }

    [Fact]
    public void ExtendedStatusFlags_RoundTripOverWireAndResolveBadgesAndDeltas()
    {
        CrewStatusFlags flags = CrewStatusFlags.Healing | CrewStatusFlags.DeathPrevention | CrewStatusFlags.DamageOverTime;
        var snap = new CrewSyncSnapshot(
            hp: 0.72f,
            bonusHp: 0.25f,
            thirst: 0.75f,
            bonusThirst: 0f,
            hunger: 0.80f,
            bonusHunger: 0f,
            oxygen: 1.0f,
            armor: 0f,
            flags: flags);

        string wire = CrewSyncProtocol.EncodeState(42, in snap);
        Assert.True(CrewSyncProtocol.TryDecode(wire, out CrewSyncMessage decoded));
        Assert.Equal(CrewSyncPacketKind.State, decoded.Kind);
        Assert.Equal(42, decoded.Sequence);
        Assert.Equal(flags, decoded.Snapshot.Flags);

        CrewBadgeKind healKind = CrewBadgeResolver.Resolve(
            enabled: true,
            flags: flags,
            hasSyncedTelemetry: true,
            hpNormalized: 0.72f,
            oxygenNormalized: 1.0f,
            armorNormalized: 0f,
            out string healText);
        Assert.Equal(CrewBadgeKind.Healing, healKind);
        Assert.Equal(CrewBadgeResolver.LabelHealing, healText);

        CrewBadgeKind protKind = CrewBadgeResolver.Resolve(
            enabled: true,
            flags: CrewStatusFlags.DeathPrevention,
            hasSyncedTelemetry: true,
            hpNormalized: 0.98f,
            oxygenNormalized: 1.0f,
            armorNormalized: 0f,
            out string protText);
        Assert.Equal(CrewBadgeKind.Protected, protKind);
        Assert.Equal(CrewBadgeResolver.LabelProtected, protText);

        Assert.Equal("-24", CrewHitDeltaFormatter.FormatSignedDelta(-24));
        Assert.Equal("+18", CrewHitDeltaFormatter.FormatSignedDelta(18));
        Assert.Equal(string.Empty, CrewHitDeltaFormatter.FormatSignedDelta(0));
    }
}
