using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.StackSizeBoost.Configuration;
using RaftSimplified.StackSizeBoost.Core;
using RaftSimplified.StackSizeBoost.Runtime;
using UnityEngine;

namespace RaftSimplified.StackSizeBoost;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.stack-size-boost";
    public const string PluginName = "StackSizeBoost";
    public const string PluginVersion = "1.3.4";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static ConfigFile? InstanceConfig { get; private set; }
    internal static StackSizeConfig Settings { get; private set; } = null!;

    private Harmony? _harmony;
    private bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        InstanceConfig = Config;
        Settings = new StackSizeConfig(Config);
        Settings.ValidateAndLogWarnings(Log);

        Config.SettingChanged += OnSettingChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll();
        _isPatched = true;

        StackBoostSettings built = Settings.BuildSettings();
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Çarpan={built.GlobalMultiplier:0.##}x (5'e yuvarlama={built.RoundToMultipleOfFive}, tavan={built.MaxStackSize})");

        if (ItemManager.ItemsLoaded)
        {
            StackSizeApplier.ApplyToLoadedItems(forceLog: true);
        }
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        OnConfigUpdated();
    }

    private void OnConfigReloaded(object sender, EventArgs e)
    {
        OnConfigUpdated();
    }

    private void OnConfigUpdated()
    {
        if (Settings.Enabled.Value && (_harmony == null || !_isPatched))
        {
            _harmony ??= new Harmony(PluginGuid);
            _harmony.PatchAll();
            _isPatched = true;
        }

        Settings.InvalidateCache();
        StackSizeApplier.InvalidateAppliedState();
        if (ItemManager.ItemsLoaded)
        {
            StackSizeApplier.ApplyToLoadedItems(forceLog: true);
        }
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log?.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); stack yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnSettingChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        StackSizeApplier.RestoreOriginalStackSizes();
        StackSizeApplier.ClearCacheOnQuit();
        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
