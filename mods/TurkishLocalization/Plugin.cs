using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.TurkishLocalization.Configuration;
using RaftSimplified.TurkishLocalization.Core;
using RaftSimplified.TurkishLocalization.Runtime;
using UnityEngine;

namespace RaftSimplified.TurkishLocalization;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.turkish-localization";
    public const string PluginName = "TurkishLocalization";
    public const string PluginVersion = "1.2.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static TurkishLocalizationConfig Settings { get; private set; } = null!;
    internal static TranslationCatalog Catalog { get; } = new();

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new TurkishLocalizationConfig(Config);

        Config.SettingChanged += OnConfigChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.CachedEnabled)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivatePlugin();
    }

    private void Update()
    {
        if (Settings == null || !Settings.CachedEnabled)
        {
            return;
        }

        if (ChatTextFieldController.IsChatWindowSelected || KeybindInterface.AssigningKey)
        {
            return;
        }

        KeyCode toggleKey = Settings.CachedToggleLanguageKey;
        if (toggleKey != KeyCode.None && Input.GetKeyDown(toggleKey))
        {
            I2IntegrationManager.ToggleTurkishLanguage();
        }

        KeyCode reloadKey = Settings.CachedReloadOverridesKey;
        if (reloadKey != KeyCode.None && Input.GetKeyDown(reloadKey))
        {
            I2IntegrationManager.ReloadOverridesAndRefresh();
        }
    }

    private static void ActivatePlugin()
    {
        EnsurePatched();
        I2IntegrationManager.Initialize();

        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi ({Catalog.Count} Türkçe terim, " +
            $"Özel geçersiz kılma: {Catalog.ActiveOverrideCount}, Kısayol: {Settings.CachedToggleLanguageKey}).");
    }

    private static void EnsurePatched()
    {
        if (_isPatched)
        {
            return;
        }

        _harmony ??= new Harmony(PluginGuid);
        _harmony.PatchAll();
        _isPatched = true;
    }

    private void OnConfigChanged(object sender, SettingChangedEventArgs e)
    {
        try
        {
            if (Settings == null)
            {
                return;
            }

            Settings.RefreshCache();
            if (!Settings.CachedEnabled)
            {
                FontFallbackManager.RestoreOriginalLegacyFonts();
                return;
            }

            if (!_isPatched)
            {
                ActivatePlugin();
                return;
            }

            I2IntegrationManager.ReloadOverridesAndRefresh();
            if (Settings.CachedEnableFontFallback)
            {
                FontFallbackManager.RefreshAfterSourceUpdate();
            }
            else
            {
                FontFallbackManager.RestoreOriginalLegacyFonts();
            }
        }
        catch (Exception ex)
        {
            Log.LogDebug($"Yapılandırma güncellemesi işlenirken hata: {ex.Message}");
        }
    }

    private void OnConfigReloaded(object sender, EventArgs e)
    {
        if (Settings == null)
        {
            return;
        }

        Settings.RefreshCache();
        if (!Settings.CachedEnabled)
        {
            FontFallbackManager.RestoreOriginalLegacyFonts();
            return;
        }

        if (!_isPatched)
        {
            ActivatePlugin();
        }
        else
        {
            I2IntegrationManager.ReloadOverridesAndRefresh();
            if (!Settings.CachedEnableFontFallback)
            {
                FontFallbackManager.RestoreOriginalLegacyFonts();
            }
        }
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("TurkishLocalization OnDestroy tetiklendi (uygulama kapanmıyor); yamalar korunuyor.");
            return;
        }

        Config.SettingChanged -= OnConfigChanged;
        Config.ConfigReloaded -= OnConfigReloaded;
        Settings?.DetachEvents();

        I2IntegrationManager.ShutdownOnQuit();
        FontFallbackManager.ShutdownOnQuit();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
