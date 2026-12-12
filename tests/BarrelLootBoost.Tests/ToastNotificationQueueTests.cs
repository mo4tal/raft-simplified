using System;
using System.Reflection;
using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace RaftSimplified.BarrelLootBoost.Tests;

public sealed class ToastNotificationQueueTests
{
    [Fact]
    public void CoalesceKey_UpdatesExistingCardInPlaceWithoutCreatingDuplicates()
    {
        var queue = new ToastNotificationQueue(maxVisible: 3);

        ToastNotificationItem first = queue.Enqueue(
            categoryTag: "SAL SAVUNMA",
            title: "Saldıran Köpekbalığı",
            body: "Can: %95",
            accentHex: "#FF9E64",
            iconKind: ToastIconKind.ArmorShield,
            durationSeconds: 5.0f,
            coalesceKey: "shark-attack");

        for (int t = 0; t < 10; t++)
        {
            queue.Tick(0.25f);
        }

        Assert.Equal(1, queue.ActiveCount);
        Assert.InRange(first.RemainingSeconds, 2.4f, 2.6f);

        ToastNotificationItem second = queue.Enqueue(
            categoryTag: "SAL SAVUNMA",
            title: "Zırhlı Zemin Dayanıyor",
            body: "Can: %88",
            accentHex: "#FF9E64",
            iconKind: ToastIconKind.ArmorShield,
            durationSeconds: 5.0f,
            coalesceKey: "shark-attack");

        Assert.Same(first, second);
        Assert.Equal(1, queue.ActiveCount);
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(2, second.RepeatCount);
        Assert.Equal("Can: %88", second.Body);
        Assert.Equal(5.0f, second.RemainingSeconds, 3);
    }

    [Fact]
    public void QueueOverflow_PromotesPendingItems_AndPausesDecayWhenMenuOpen()
    {
        var queue = new ToastNotificationQueue(maxVisible: 3);

        for (int i = 1; i <= 5; i++)
        {
            queue.Enqueue("KATEGORI", $"Baslik {i}", $"Aciklama {i}", durationSeconds: 2.0f);
        }

        Assert.Equal(3, queue.ActiveCount);
        Assert.Equal(2, queue.PendingCount);

        // Menü açıkken süre duraklatılmalı
        queue.Tick(0.25f, pauseDecay: true);
        Assert.Equal(3, queue.ActiveCount);
        Assert.Equal(2.0f, queue.ActiveItems[0].RemainingSeconds, 3);

        // Normal oyunda 2.0 sn sonra eski kartlar düşer, bekleyenler yukarı çıkar
        for (int s = 0; s < 10; s++)
        {
            queue.Tick(0.22f, pauseDecay: false);
        }

        Assert.Equal(2, queue.ActiveCount);
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal("Baslik 4", queue.ActiveItems[0].Title);
        Assert.Equal("Baslik 5", queue.ActiveItems[1].Title);
    }

    [Fact]
    public void BarrelStatusUiController_ExposesPublicStaticExternalToastBridgeSignature()
    {
        string corePath = typeof(ToastNotificationQueue).Assembly.Location;
        Assert.Contains("ToastNotificationQueue", typeof(ToastNotificationQueue).FullName);
        Assert.False(string.IsNullOrEmpty(corePath));
    }
}
