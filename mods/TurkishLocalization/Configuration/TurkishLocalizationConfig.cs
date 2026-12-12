using BepInEx.Configuration;
using UnityEngine;

namespace RaftSimplified.TurkishLocalization.Configuration;

internal sealed class TurkishLocalizationConfig
{
    private readonly ConfigFile _configFile;
    private bool _eventsAttached;

    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<bool> AutoSelectTurkishOnStartup { get; }
    public ConfigEntry<bool> EnableFontFallback { get; }
    public ConfigEntry<KeyCode> ToggleLanguageKey { get; }
    public ConfigEntry<KeyCode> ReloadOverridesKey { get; }
    public ConfigEntry<string> CustomOverridesFileName { get; }
    public ConfigEntry<bool> ExportTemplateOverridesFile { get; }

    public bool CachedEnabled { get; private set; }
    public bool CachedAutoSelectTurkishOnStartup { get; private set; }
    public bool CachedEnableFontFallback { get; private set; }
    public KeyCode CachedToggleLanguageKey { get; private set; }
    public KeyCode CachedReloadOverridesKey { get; private set; }

    public TurkishLocalizationConfig(ConfigFile config)
    {
        _configFile = config;
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Türkçe yerelleştirme ve tipografi motorunu etkinleştirir.");

        AutoSelectTurkishOnStartup = config.Bind(
            "General",
            "AutoSelectTurkishOnStartup",
            true,
            "Oyun açıldığında aktif dili otomatik olarak Türkçe seçer.");

        EnableFontFallback = config.Bind(
            "Typography",
            "EnableFontFallback",
            true,
            "Windows ve Linux (Proton) üzerinde tüm TextMeshPro ve klasik Unity UI metinleri için keskin Türkçe Unicode (ç, ğ, ı, İ, ö, ş, ü) font yedeğini etkinleştirir.");

        ToggleLanguageKey = config.Bind(
            "Hotkeys",
            "ToggleLanguageKey",
            KeyCode.Insert,
            "Oyun içinde Türkçe ve önceki dil (İngilizce) arasında anlık geçiş tuşu (varsayılan: Insert — hiçbir vanilla veya mod kısayoluyla çakışmaz).");

        ReloadOverridesKey = config.Bind(
            "Hotkeys",
            "ReloadOverridesKey",
            KeyCode.None,
            "BepInEx/config altındaki özel çeviri dosyasını oyun içinde yeniden yükleme tuşu (isteğe bağlı).");

        CustomOverridesFileName = config.Bind(
            "Overrides",
            "CustomOverridesFileName",
            "TurkishLocalization.overrides.tsv",
            "BepInEx/config/ dizinindeki isteğe bağlı UTF-8 özel çeviri geçersiz kılma dosyası (.tsv veya .json).");

        ExportTemplateOverridesFile = config.Bind(
            "Overrides",
            "ExportTemplateOverridesFile",
            true,
            "Özel çeviri dosyası mevcut değilse açıklamalı örnek bir UTF-8 şablon dosyası oluşturur.");

        RefreshCache();
        _configFile.SettingChanged += OnSettingChanged;
        _eventsAttached = true;
    }

    public void DetachEvents()
    {
        if (!_eventsAttached)
        {
            return;
        }

        _configFile.SettingChanged -= OnSettingChanged;
        _eventsAttached = false;
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        RefreshCache();
    }

    public void RefreshCache()
    {
        CachedEnabled = Enabled.Value;
        CachedAutoSelectTurkishOnStartup = AutoSelectTurkishOnStartup.Value;
        CachedEnableFontFallback = EnableFontFallback.Value;
        CachedToggleLanguageKey = ToggleLanguageKey.Value;
        CachedReloadOverridesKey = ReloadOverridesKey.Value;
    }
}
