using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.RaftQoL.Configuration;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;

namespace RaftSimplified.RaftQoL;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.raft-qol";
    public const string PluginName = "RaftQoL";
    public const string PluginVersion = "1.0.0";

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
            Log.LogInfo($"{PluginName} v{PluginVersion} yapilandirma ile devre disi birakildi.");
            return;
        }

        EnsurePatched();
        LogLoadedSummary();
    }

    private void OnConfigChanged(object sender, SettingChangedEventArgs e)
    {
        HandleActivation();
    }

    private void OnConfigReloaded(object sender, System.EventArgs e)
    {
        HandleActivation();
    }

    private static void HandleActivation()
    {
        if (Settings == null || !Settings.Enabled.Value || _isPatched)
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
            $"{PluginName} v{PluginVersion} yuklendi. " +
            $"BildirimBirlestirici={Settings.MergePickupNotifications.Value} | " +
            $"ZirhDayanikliligi={Settings.ArmoredEffectiveHealthMultiplier.Value:0.#}x (Aktif={Settings.EnableArmoredBlockDefense.Value}) | " +
            $"EnvanterSortButonu={Settings.EnablePlayerInventorySortButton.Value}");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmiyor); RaftQoL yamalari aktif tutuluyor.");
            return;
        }

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
