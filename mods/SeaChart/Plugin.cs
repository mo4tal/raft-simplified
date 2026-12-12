using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.SeaChart.Configuration;
using RaftSimplified.SeaChart.Runtime;
using UnityEngine;

namespace RaftSimplified.SeaChart;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.mo4tal.raft.barrel-loot-boost", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.mo4tal.raft.player-compass", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.mo4tal.raft.crew-status-hud", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.sea-chart";
    public const string PluginName = "SeaChart";
    public const string PluginVersion = "1.4.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static SeaChartConfig Settings { get; private set; } = null!;

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new SeaChartConfig(Config);

        Config.SettingChanged += OnConfigUpdated;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivateMod();
    }

    private void OnConfigUpdated(object sender, SettingChangedEventArgs e)
    {
        Settings?.RefreshCache();
        if (Settings != null && Settings.Enabled.Value)
        {
            ActivateMod();
        }
    }

    private void OnConfigReloaded(object sender, EventArgs e)
    {
        Settings?.RefreshCache();
        if (Settings != null && Settings.Enabled.Value)
        {
            ActivateMod();
        }
    }

    private static void ActivateMod()
    {
        if (!_isPatched)
        {
            _harmony ??= new Harmony(PluginGuid);
            _harmony.PatchAll();
            _isPatched = true;
            Log.LogInfo(
                $"{PluginName} v{PluginVersion} yüklendi. " +
                $"HaritaTuşu={Settings.ToggleMapKey.Value} | MinimapTuşu={Settings.MinimapCycleKey.Value} | " +
                $"MinimapKipi={Settings.MinimapDisplayModeEntry.Value} | " +
                $"AraştırmaGerekli={Settings.RequireResearchAndCraft.Value} | Yarı3DEğim={Settings.Semi3DPitchDegrees.Value:0}° ({Settings.RenderRefreshHz.Value}Hz)");
        }

        SeaChartHudAndModalController.EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); SeaChart yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnConfigUpdated;
        Config.ConfigReloaded -= OnConfigReloaded;

        SeaChartHudAndModalController.DestroyIfQuitting();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
