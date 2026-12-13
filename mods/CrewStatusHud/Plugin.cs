using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.CrewStatusHud.Configuration;
using RaftSimplified.CrewStatusHud.Runtime;
using UnityEngine;

namespace RaftSimplified.CrewStatusHud;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.crew-status-hud";
    public const string PluginName = "CrewStatusHud";
    public const string PluginVersion = "1.3.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static CrewStatusHudConfig Settings { get; private set; } = null!;
    internal static CrewTrackerRegistry Registry { get; } = new();

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new CrewStatusHudConfig(Config);

        Config.SettingChanged += OnSettingChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivateRuntime(scanExistingScenePlayers: false);
        LogLoadedSummary();
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        Settings?.RefreshCachedOptions();
        HandleHotActivation();
        CrewStatusHudController.NotifySettingsChanged();
    }

    private void OnConfigReloaded(object sender, EventArgs e)
    {
        Settings?.RefreshCachedOptions();
        HandleHotActivation();
        CrewStatusHudController.NotifySettingsChanged();
    }

    private static void HandleHotActivation()
    {
        if (Settings == null || !Settings.Enabled.Value || _isPatched)
        {
            return;
        }

        ActivateRuntime(scanExistingScenePlayers: !Raft_Network.InMenuScene && Raft_Network.WorldHasBeenRecieved);
        LogLoadedSummary();
    }

    private static void ActivateRuntime(bool scanExistingScenePlayers)
    {
        if (!_isPatched)
        {
            _harmony ??= new Harmony(PluginGuid);
            _harmony.PatchAll();
            _isPatched = true;
        }

        CrewStatusHudController.EnsureInitialized();
        if (scanExistingScenePlayers)
        {
            Registry.BootstrapExistingPlayers();
            CrewStatusHudController.SyncAllVanillaNameTags();
        }
    }

    private static void LogLoadedSummary()
    {
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Mesafe={Settings.MaxDistance.Value:0}m (Bar={Settings.BarMaxDistance.Value:0}m, Baygın={Settings.DownedMaxDistance.Value:0}m) | " +
            $"Ölçek={Settings.ScaleCurveMode.Value} (FOV={(Settings.EnableFovCompensation.Value ? "Açık" : "Kapalı")}) | " +
            $"Saydamlık={Settings.BarOpacity.Value:0.00} (Sakin×{Settings.IdleOpacityMultiplier.Value:0.00}) | Kısayol={Settings.ToggleHotkey.Value} | " +
            $"Senkron={(Settings.EnableNetworkSync.Value ? "[RSC|1|...]" : "Kapalı")}");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); CrewStatusHud yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnSettingChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        CrewStatusHudController.DestroyIfQuitting();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }

        CrewProceduralSprites.ReleaseAll();
        CrewFontProvider.Release();
    }
}
