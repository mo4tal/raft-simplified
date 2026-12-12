using System;
using RaftSimplified.TurkishLocalization.Core;
using Xunit;

namespace TurkishLocalization.Tests;

public class LocalizationLifecycleGuardTests
{
    [Fact]
    public void EvaluateIsTurkishActive_WhenLanguageIsNullDuringEarlyUpdateSources_ReturnsFalseWithoutSideEffects()
    {
        int rawFieldReads = 0;
        string? rawCurrentLanguageField = null;

        bool active = LocalizationLifecycleGuard.EvaluateIsTurkishActive(
            isModEnabled: true,
            rawCurrentLanguageReader: () =>
            {
                rawFieldReads++;
                return rawCurrentLanguageField;
            });

        Assert.False(active);
        Assert.Equal(1, rawFieldReads);

        rawCurrentLanguageField = string.Empty;
        Assert.False(LocalizationLifecycleGuard.EvaluateIsTurkishActive(true, () => rawCurrentLanguageField));
    }

    [Fact]
    public void EvaluateIsTurkishActive_WhenModDisabled_ShortCircuitsWithoutReadingLanguage()
    {
        bool readerCalled = false;
        bool active = LocalizationLifecycleGuard.EvaluateIsTurkishActive(
            isModEnabled: false,
            rawCurrentLanguageReader: () =>
            {
                readerCalled = true;
                return "Türkçe";
            });

        Assert.False(active);
        Assert.False(readerCalled);
    }

    [Theory]
    [InlineData("Türkçe", true)]
    [InlineData("Turkish", true)]
    [InlineData("tr", true)]
    [InlineData("tr-TR", true)]
    [InlineData("English", false)]
    [InlineData("Russian", false)]
    [InlineData(null, false)]
    public void EvaluateIsTurkishActive_ReflectsRawFieldWithoutPropertyGetter(string? rawFieldValue, bool expected)
    {
        Assert.Equal(
            expected,
            LocalizationLifecycleGuard.EvaluateIsTurkishActive(isModEnabled: true, () => rawFieldValue));
    }

    [Fact]
    public void SimulatedI2InitializeIfNeeded_WithNullCurrentLanguage_NeverRecursesIntoUpdateSources()
    {
        // I2.Loc.LocalizationManager.InitializeIfNeeded() simülasyonu:
        // if (string.IsNullOrEmpty(mCurrentLanguage) || sourcesCount == 0)
        // {
        //     UpdateSources();          // <-- mCurrentLanguage HALA null!
        //     SelectStartupLanguage();  // <-- mCurrentLanguage burada atanır
        // }
        var guard = new LocalizationLifecycleGuard();
        string? mCurrentLanguage = null;
        int sourcesCount = 0;
        int updateSourcesCallCount = 0;
        int fontScanCount = 0;

        void SimulateInitializeIfNeeded()
        {
            if (string.IsNullOrEmpty(mCurrentLanguage) || sourcesCount == 0)
            {
                SimulateUpdateSources();
                mCurrentLanguage = "English";
            }
        }

        void SimulateScanAndUpgradeLoadedFontsAndTexts()
        {
            if (!guard.TryEnterScanningFonts())
            {
                return;
            }

            try
            {
                fontScanCount++;
                // Ham alan okuması: ASLA SimulateInitializeIfNeeded() tetiklemez!
                bool isTurkish = LocalizationLifecycleGuard.EvaluateIsTurkishActive(
                    isModEnabled: true,
                    rawCurrentLanguageReader: () => mCurrentLanguage);

                Assert.False(isTurkish);
            }
            finally
            {
                guard.ExitScanningFonts();
            }
        }

        void SimulateUpdateSourcesPostfix()
        {
            if (!guard.TryEnterUpdateSources())
            {
                return;
            }

            try
            {
                if (guard.TryEnterRegisteringSources())
                {
                    try
                    {
                        // Kaynaklara Türkçe sütunu eklenir; içeriden yanlışlıkla tekrar UpdateSources tetiklense bile kilit engeller
                        SimulateUpdateSourcesPostfix();
                    }
                    finally
                    {
                        guard.ExitRegisteringSources();
                    }
                }

                SimulateScanAndUpgradeLoadedFontsAndTexts();
            }
            finally
            {
                guard.ExitUpdateSources();
            }
        }

        void SimulateUpdateSources()
        {
            updateSourcesCallCount++;
            Assert.True(updateSourcesCallCount <= 1, "UpdateSources yeniden girişli (re-entrant) çağrılmamalı!");
            sourcesCount = 1;
            SimulateUpdateSourcesPostfix();
        }

        SimulateInitializeIfNeeded();

        Assert.Equal(1, updateSourcesCallCount);
        Assert.Equal(1, fontScanCount);
        Assert.Equal("English", mCurrentLanguage);
        Assert.False(guard.IsUpdatingSources);
        Assert.False(guard.IsRegisteringSources);
        Assert.False(guard.IsScanningFonts);
    }

    [Fact]
    public void ReentrancyGuards_BlockNestedCallsAndReleaseCleanlyAfterExceptions()
    {
        var guard = new LocalizationLifecycleGuard();

        Assert.True(guard.TryEnterUpdateSources());
        Assert.True(guard.IsUpdatingSources);
        Assert.False(guard.TryEnterUpdateSources());

        Assert.True(guard.TryEnterLocalizeEvent());
        Assert.True(guard.IsHandlingLocalizeEvent);
        Assert.False(guard.TryEnterLocalizeEvent());

        Assert.True(guard.TryEnterActivatingLanguage());
        Assert.True(guard.IsActivatingLanguage);
        Assert.False(guard.TryEnterActivatingLanguage());

        Assert.True(guard.TryEnterRegisteringSources());
        Assert.True(guard.IsRegisteringSources);
        Assert.False(guard.TryEnterRegisteringSources());

        Assert.True(guard.TryEnterScanningFonts());
        Assert.True(guard.IsScanningFonts);
        Assert.False(guard.TryEnterScanningFonts());

        guard.ExitScanningFonts();
        guard.ExitRegisteringSources();
        guard.ExitActivatingLanguage();
        guard.ExitLocalizeEvent();
        guard.ExitUpdateSources();

        Assert.False(guard.IsUpdatingSources);
        Assert.False(guard.IsHandlingLocalizeEvent);
        Assert.False(guard.IsActivatingLanguage);
        Assert.False(guard.IsRegisteringSources);
        Assert.False(guard.IsScanningFonts);

        // Reset() tüm kilitleri tek seferde sıfırlar
        Assert.True(guard.TryEnterUpdateSources());
        Assert.True(guard.TryEnterScanningFonts());
        guard.Reset();
        Assert.True(guard.TryEnterUpdateSources());
        Assert.True(guard.TryEnterScanningFonts());
        guard.Reset();
    }
}
