using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.RaftQoL.Configuration;
using RaftSimplified.RaftQoL.Core;
using RaftSimplified.RaftQoL.Runtime;
using UnityEngine;

namespace RaftSimplified.RaftQoL;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.mo4tal.raft.barrel-loot-boost", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.raft-qol";
    public const string PluginName = "RaftQoL";
    public const string PluginVersion = "1.3.3";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static RaftQoLConfig Settings { get; private set; } = null!;
    internal static PickupNotificationCoalescer NotificationCoalescer { get; } = new();
    internal static ArmoredDefenseEngine DefenseEngine { get; } = new();

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new RaftQoLConfig(Config);

        Config.SettingChanged += OnConfigChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        EnsurePatched();
        LogLoadedSummary();
    }

    private void OnConfigChanged(object sender, SettingChangedEventArgs e)
    {
        HandleConfigUpdate();
    }

    private void OnConfigReloaded(object sender, EventArgs e)
    {
        HandleConfigUpdate();
    }

    private static void HandleConfigUpdate()
    {
        if (Settings == null)
        {
            return;
        }

        Settings.InvalidateCache();
        PlayerInventorySorterRuntime.RefreshLiveButtonState();

        if (!Settings.Enabled.Value || _isPatched)
        {
            return;
        }

        EnsurePatched();
        LogLoadedSummary();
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

    private static void LogLoadedSummary()
    {
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"BildirimBirleştirici={Settings.MergePickupNotifications.Value} | " +
            $"ZırhDayanıklılığı={Settings.ArmoredEffectiveHealthMultiplier.Value:0.#}x (Aktif={Settings.EnableArmoredBlockDefense.Value}) | " +
            $"EnvanterSıralaButonu={Settings.EnablePlayerInventorySortButton.Value}");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); RaftQoL yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnConfigChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        PlayerInventorySorterRuntime.ResetSceneState();
        PlayerInventorySorterRuntime.ReleaseAssets();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
