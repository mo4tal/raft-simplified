using System;

namespace RaftSimplified.TurkishLocalization.Core;

/// <summary>
/// <c>I2.Loc.LocalizationManager.InitializeIfNeeded()</c> başlangıç akışında <c>mCurrentLanguage</c> henüz
/// <c>null</c> iken <c>UpdateSources()</c> tetiklendiğinde yeniden girişli (re-entrant) sonsuz özyinelemeyi
/// (<see cref="StackOverflowException"/>) engelleyen saf C# durum ve koruma yardımcısı.
/// </summary>
public sealed class LocalizationLifecycleGuard
{
    private bool _isUpdatingSources;
    private bool _isHandlingLocalizeEvent;
    private bool _isActivatingLanguage;
    private bool _isRegisteringSources;
    private bool _isScanningFonts;

    public bool IsUpdatingSources => _isUpdatingSources;
    public bool IsHandlingLocalizeEvent => _isHandlingLocalizeEvent;
    public bool IsActivatingLanguage => _isActivatingLanguage;
    public bool IsRegisteringSources => _isRegisteringSources;
    public bool IsScanningFonts => _isScanningFonts;

    /// <summary>
    /// <c>LocalizationManager.CurrentLanguage</c> property getter'ını ASLA çağırmadan, doğrudan ham
    /// <c>mCurrentLanguage</c> alan okuyucusu üzerinden Türkçe dilinin aktif olup olmadığını değerlendirir.
    /// </summary>
    public static bool EvaluateIsTurkishActive(bool isModEnabled, Func<string?> rawCurrentLanguageReader)
    {
        if (!isModEnabled || rawCurrentLanguageReader == null)
        {
            return false;
        }

        string? rawLanguage = rawCurrentLanguageReader();
        return TranslationCatalog.IsTurkishLanguageName(rawLanguage);
    }

    public bool TryEnterUpdateSources()
    {
        if (_isUpdatingSources)
        {
            return false;
        }

        _isUpdatingSources = true;
        return true;
    }

    public void ExitUpdateSources()
    {
        _isUpdatingSources = false;
    }

    public bool TryEnterLocalizeEvent()
    {
        if (_isHandlingLocalizeEvent)
        {
            return false;
        }

        _isHandlingLocalizeEvent = true;
        return true;
    }

    public void ExitLocalizeEvent()
    {
        _isHandlingLocalizeEvent = false;
    }

    public bool TryEnterActivatingLanguage()
    {
        if (_isActivatingLanguage)
        {
            return false;
        }

        _isActivatingLanguage = true;
        return true;
    }

    public void ExitActivatingLanguage()
    {
        _isActivatingLanguage = false;
    }

    public bool TryEnterRegisteringSources()
    {
        if (_isRegisteringSources)
        {
            return false;
        }

        _isRegisteringSources = true;
        return true;
    }

    public void ExitRegisteringSources()
    {
        _isRegisteringSources = false;
    }

    public bool TryEnterScanningFonts()
    {
        if (_isScanningFonts)
        {
            return false;
        }

        _isScanningFonts = true;
        return true;
    }

    public void ExitScanningFonts()
    {
        _isScanningFonts = false;
    }

    public void Reset()
    {
        _isUpdatingSources = false;
        _isHandlingLocalizeEvent = false;
        _isActivatingLanguage = false;
        _isRegisteringSources = false;
        _isScanningFonts = false;
    }
}
