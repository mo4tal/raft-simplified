using RaftSimplified.CrewStatusHud.Core;
using Xunit;

namespace RaftSimplified.CrewStatusHud.Tests;

public sealed class CrewDamageChipStateTests
{
    [Fact]
    public void BindInitial_SetsEqualPrimaryAndChipWithZeroFlash()
    {
        var chip = default(CrewDamageChipState);
        chip.BindInitial(0.82f);

        Assert.True(chip.IsInitialized);
        Assert.Equal(0.82f, chip.PrimaryRatio, 3);
        Assert.Equal(0.82f, chip.ChipRatio, 3);
        Assert.Equal(0f, chip.HoldTimer, 3);
        Assert.Equal(0f, chip.FlashNormalized, 3);
    }

    [Fact]
    public void DamageHit_HoldsIvoryTrailFor022sThenGlidesDown()
    {
        var chip = default(CrewDamageChipState);
        chip.BindInitial(1.0f);

        chip.ObserveHealth(0.65f, holdSeconds: 0.22f);
        Assert.Equal(0.65f, chip.PrimaryRatio, 3);
        Assert.Equal(1.00f, chip.ChipRatio, 3);
        Assert.Equal(0.22f, chip.HoldTimer, 3);
        Assert.True(chip.FlashNormalized > 0.9f);

        chip.Step(0.15f, glideSpeedPerSecond: 1.65f);
        Assert.Equal(1.00f, chip.ChipRatio, 3);

        chip.Step(0.20f, glideSpeedPerSecond: 1.65f);
        Assert.True(chip.ChipRatio < 1.00f && chip.ChipRatio > 0.65f);

        chip.Step(1.50f, glideSpeedPerSecond: 1.65f);
        Assert.Equal(0.65f, chip.ChipRatio, 3);
        Assert.Equal(0f, chip.FlashNormalized, 3);
    }

    [Fact]
    public void ComboHitAndHealing_PreserveWatermarkAndSnapUpward()
    {
        var chip = default(CrewDamageChipState);
        chip.BindInitial(1.0f);
        chip.ObserveHealth(0.80f);
        chip.Step(0.10f);
        chip.ObserveHealth(0.50f);

        Assert.Equal(0.50f, chip.PrimaryRatio, 3);
        Assert.Equal(1.00f, chip.ChipRatio, 3);

        // İyileşme esnasında iz asla PrimaryRatio'nun altında kalmamalı
        chip.Step(1.50f);
        Assert.Equal(0.50f, chip.ChipRatio, 3);

        chip.ObserveHealth(0.90f);
        Assert.Equal(0.90f, chip.PrimaryRatio, 3);
        Assert.Equal(0.90f, chip.ChipRatio, 3);
        Assert.Equal(0f, chip.HoldTimer, 3);
    }

    [Theory]
    [InlineData(-0.5f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(1.8f, 1f)]
    public void InvalidInputs_ClampSafelyWithoutNaN(float raw, float expected)
    {
        var chip = default(CrewDamageChipState);
        chip.BindInitial(1.0f);
        chip.ObserveHealth(raw);

        Assert.False(float.IsNaN(chip.PrimaryRatio));
        Assert.False(float.IsNaN(chip.ChipRatio));
        Assert.Equal(expected, chip.PrimaryRatio, 3);
        Assert.True(chip.ChipRatio >= chip.PrimaryRatio);
    }

    [Fact]
    public void ObserveHealthBeforeBindInitial_AndLagSpike_WorkCleanly()
    {
        var chip = default(CrewDamageChipState);
        chip.ObserveHealth(0.75f);
        Assert.True(chip.IsInitialized);
        Assert.Equal(0.75f, chip.PrimaryRatio, 3);
        Assert.Equal(0.75f, chip.ChipRatio, 3);

        chip.ObserveHealth(0.20f, holdSeconds: 0.22f);
        chip.Step(-0.5f);
        chip.Step(float.NaN);
        Assert.Equal(0.75f, chip.ChipRatio, 3);

        chip.Step(10.0f);
        Assert.Equal(0.20f, chip.ChipRatio, 3);
        Assert.Equal(0f, chip.FlashNormalized, 3);
    }
}
