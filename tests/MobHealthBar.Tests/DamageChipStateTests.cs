using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class DamageChipStateTests
{
    [Fact]
    public void BindInitial_SetsEqualPrimaryAndChipWithoutPhantomFlash()
    {
        var state = default(DamageChipState);
        state.BindInitial(80f, 100f);

        Assert.True(state.IsInitialized);
        Assert.Equal(0.80f, state.PrimaryRatio, 3);
        Assert.Equal(0.80f, state.ChipRatio, 3);
        Assert.Equal(0f, state.HoldTimer, 3);
        Assert.Equal(0f, state.FlashNormalized, 3);
        Assert.Equal(0, state.DisplayedDamageDelta);
    }

    [Fact]
    public void SingleHit_HoldsChipDuringHoldWindow_ThenGlidesSmoothlyToPrimary()
    {
        var state = default(DamageChipState);
        state.BindInitial(100f, 100f);

        state.ObserveHealth(70f, 100f, holdSeconds: 0.22f);

        Assert.Equal(0.70f, state.PrimaryRatio, 3);
        Assert.Equal(1.00f, state.ChipRatio, 3);
        Assert.Equal(0.22f, state.HoldTimer, 3);
        Assert.Equal(30, state.DisplayedDamageDelta);
        Assert.True(state.FlashNormalized > 0.9f);

        // Hold penceresi içindeyken chip bar henüz düşmemeli
        state.Step(0.15f, glideSpeedPerSecond: 1.6f);
        Assert.Equal(1.00f, state.ChipRatio, 3);
        Assert.Equal(0.07f, state.HoldTimer, 3);

        // Hold bittikten sonra kaymaya başlamalı
        state.Step(0.17f, glideSpeedPerSecond: 1.6f);
        Assert.Equal(0f, state.HoldTimer, 3);
        Assert.True(state.ChipRatio < 1.00f && state.ChipRatio > 0.70f);

        // Yeterli süre geçince tam olarak PrimaryRatio'ya oturmalı ve altına düşmemeli
        state.Step(0.50f, glideSpeedPerSecond: 1.6f);
        Assert.Equal(0.70f, state.ChipRatio, 3);
    }

    [Fact]
    public void RapidMultiHitCombo_PreservesTopChipWatermarkAndAccumulatesDamageDelta()
    {
        var state = default(DamageChipState);
        state.BindInitial(100f, 100f);

        state.ObserveHealth(85f, 100f, holdSeconds: 0.22f);
        state.Step(0.10f);
        Assert.Equal(1.00f, state.ChipRatio, 3);
        Assert.Equal(15, state.DisplayedDamageDelta);

        // İkinci hızlı darbe: chip bar hâlâ 1.00'da kalmalı, hold yenilenmeli, delta 15 + 25 = 40 olmalı
        state.ObserveHealth(60f, 100f, holdSeconds: 0.22f);
        Assert.Equal(0.60f, state.PrimaryRatio, 3);
        Assert.Equal(1.00f, state.ChipRatio, 3);
        Assert.Equal(0.22f, state.HoldTimer, 3);
        Assert.Equal(40, state.DisplayedDamageDelta);

        // Kayma sırasında gelen üçüncü darbe: mevcut kaymış chip konumunu korumalı
        state.Step(0.32f, glideSpeedPerSecond: 1.0f);
        float midGlideChip = state.ChipRatio;
        Assert.True(midGlideChip < 1.00f && midGlideChip > 0.60f);

        state.ObserveHealth(40f, 100f, holdSeconds: 0.22f);
        Assert.Equal(0.40f, state.PrimaryRatio, 3);
        Assert.Equal(midGlideChip, state.ChipRatio, 3);
        Assert.Equal(60, state.DisplayedDamageDelta);
    }

    [Fact]
    public void Healing_RaisesPrimaryImmediatelyAndNeverLeavesChipBelowPrimary()
    {
        var state = default(DamageChipState);
        state.BindInitial(40f, 100f);

        state.ObserveHealth(75f, 100f);

        Assert.Equal(0.75f, state.PrimaryRatio, 3);
        Assert.Equal(0.75f, state.ChipRatio, 3);
        Assert.Equal(0f, state.HoldTimer, 3);
    }

    [Theory]
    [InlineData(-50f, 100f, 0f)]
    [InlineData(50f, 0f, 0f)]
    [InlineData(50f, -10f, 0f)]
    [InlineData(float.NaN, 100f, 0f)]
    [InlineData(50f, float.NaN, 0f)]
    [InlineData(250f, 100f, 1f)]
    public void EdgeCaseHealthInputs_ClampSafelyWithoutNaN(float curHp, float maxHp, float expectedRatio)
    {
        var state = default(DamageChipState);
        state.BindInitial(100f, 100f);
        state.ObserveHealth(curHp, maxHp);

        Assert.False(float.IsNaN(state.PrimaryRatio));
        Assert.False(float.IsNaN(state.ChipRatio));
        Assert.Equal(expectedRatio, state.PrimaryRatio, 3);
        Assert.True(state.ChipRatio >= state.PrimaryRatio);
    }

    [Fact]
    public void LagSpikeAndNegativeDeltaTime_NeverOvershootOrCorruptState()
    {
        var state = default(DamageChipState);
        state.BindInitial(100f, 100f);
        state.ObserveHealth(25f, 100f, holdSeconds: 0.22f);

        // Negatif ve NaN dt görmezden gelinmeli
        state.Step(-1.5f);
        state.Step(float.NaN);
        Assert.Equal(1.00f, state.ChipRatio, 3);

        // Ağır kare düşüşü (lag spike) sonrası ChipRatio tam PrimaryRatio'da durmalı
        state.Step(15.0f, glideSpeedPerSecond: 1.65f);
        Assert.Equal(0.25f, state.ChipRatio, 3);
        Assert.Equal(0f, state.FlashNormalized, 3);
        Assert.Equal(0, state.DisplayedDamageDelta);
    }
}
