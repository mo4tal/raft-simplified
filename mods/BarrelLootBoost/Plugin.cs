using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;
using UnityEngine;

namespace RaftSimplified.BarrelLootBoost;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.barrel-loot-boost";
    public const string PluginName = "BarrelLootBoost";
    public const string PluginVersion = "3.1.4";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static BarrelLootConfig Settings { get; private set; } = null!;
    internal static BarrelRollTracker RollTracker { get; } = new();
    internal static ChannelLootSessionTracker ChannelSessionTracker { get; } = new();

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new BarrelLootConfig(Config);
        Settings.ValidateAndLogWarnings(Log);

        Config.SettingChanged += OnConfigUpdated;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        EnsurePatched();
        BarrelStatusUiController.EnsureInitialized();
        LogLoadedSummary();
    }

    private void OnConfigUpdated(object sender, SettingChangedEventArgs e)
    {
        HandleConfigActivation();
        BarrelStatusUiController.RequestImmediateRefresh();
    }

    private void OnConfigReloaded(object sender, System.EventArgs e)
    {
        HandleConfigActivation();
        BarrelStatusUiController.RequestImmediateRefresh();
    }

    private static void HandleConfigActivation()
    {
        if (Settings == null || !Settings.Enabled.Value || _isPatched)
        {
            return;
        }

        EnsurePatched();
        BarrelStatusUiController.EnsureInitialized();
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
        BarrelLootSettings built = Settings.BuildSettings();
        ProbabilisticLootOptions prob = Settings.BuildProbabilisticOptions();
        ProgressionOptions prog = Settings.BuildProgressionOptions();

        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi (Saf ADD + 15 Seviye + Konvoy Seyir Defteri). " +
            $"Olasılıklar -> Yapı:{prob.BaseSupplyChance:P0}, Bileşen:{prob.ComponentChance:P0}, Erzak:{prob.ProvisionChance:P0}, Nadir:{prob.RareSalvageChance:P1} | " +
            $"Kademe -> 5x:{built.Tier1.Chance:P1}, 7x:{built.Tier2.Chance:P1}, 10x:{built.Tier3.Chance:P1} (Soğuma={built.MinBarrelsBetweenTriggers}, Pity={prob.SoftPityThreshold}) | " +
            $"İlerleme={(prog.EnableProgressionScaling ? $"Açık ({prog.Mode})" : "Klasik")}");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); Harmony yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnConfigUpdated;
        Config.ConfigReloaded -= OnConfigReloaded;
        Settings?.DetachEvents();

        BarrelStatusUiController.DestroyIfQuitting();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }

        BarrelUiStyle.ReleaseAll();
    }
}
