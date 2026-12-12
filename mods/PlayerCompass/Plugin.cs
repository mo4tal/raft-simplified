using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.PlayerCompass.Configuration;
using RaftSimplified.PlayerCompass.Runtime;
using UnityEngine;

namespace RaftSimplified.PlayerCompass;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.mo4tal.raft.crew-status-hud", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.player-compass";
    public const string PluginName = "PlayerCompass";
    public const string PluginVersion = "1.1.4";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static PlayerCompassConfig Settings { get; private set; } = null!;

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new PlayerCompassConfig(Config);

        Config.SettingChanged += OnSettingChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivateMod();
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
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
                $"Kısayol={Settings.ToggleCompassKey.Value} | " +
                $"TürkçeYönler={Settings.UseTurkishDirections.Value} | " +
                $"Salİşareti={Settings.ShowRaftMarker.Value} (>={Settings.RaftShowDistanceMeters.Value:0.#}m)");
        }

        CompassHudController.EnsureCreated();
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); PlayerCompass HUD ve yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnSettingChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        CompassHudController.DestroyIfQuitting();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
