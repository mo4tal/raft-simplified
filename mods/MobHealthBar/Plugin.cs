using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.MobHealthBar.Configuration;
using RaftSimplified.MobHealthBar.Runtime;
using UnityEngine;

namespace RaftSimplified.MobHealthBar;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.mob-health-bar";
    public const string PluginName = "MobHealthBar";
    public const string PluginVersion = "1.3.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static MobHealthBarConfig Settings { get; private set; } = null!;
    internal static MobTrackerRegistry Registry { get; } = new();

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new MobHealthBarConfig(Config);

        Config.SettingChanged += OnSettingChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivateRuntime(scanExistingSceneEntities: false);
        LogLoadedSummary();
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        Settings?.RefreshCachedOptions();
        HandleHotActivation();
    }

    private void OnConfigReloaded(object sender, System.EventArgs e)
    {
        Settings?.RefreshCachedOptions();
        HandleHotActivation();
    }

    private static void HandleHotActivation()
    {
        if (Settings == null || !Settings.Enabled.Value || _isPatched)
        {
            return;
        }

        ActivateRuntime(scanExistingSceneEntities: !Raft_Network.InMenuScene && Raft_Network.WorldHasBeenRecieved);
        LogLoadedSummary();
    }

    private static void ActivateRuntime(bool scanExistingSceneEntities)
    {
        if (!_isPatched)
        {
            _harmony ??= new Harmony(PluginGuid);
            _harmony.PatchAll();
            _isPatched = true;
        }

        MobHealthBarHudController.EnsureInitialized();
        if (scanExistingSceneEntities)
        {
            Registry.BootstrapExistingSceneEntitiesOnce();
        }
    }

    private static void LogLoadedSummary()
    {
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Dil={Settings.LanguageMode.Value} | ÖlçekModu={Settings.ScaleCurveMode.Value} (FOV={Settings.EnableFovCompensation.Value}) | " +
            $"MaksBar={Settings.MaxVisibleBars.Value} | " +
            $"Mesafe={Settings.MaxDistance.Value:0}m (Boss={Settings.BossMaxDistance.Value:0}m) | " +
            $"Saydamlık={Settings.BarOpacity.Value:0.00} | TamCanEvcilGizle={Settings.HideFullHpDomestic.Value} | Kısayol={Settings.ToggleHotkey.Value}");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); MobHealthBar yamaları aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnSettingChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        MobHealthBarHudController.DestroyIfQuitting();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }

        ProceduralBarSprites.ReleaseAll();
        MobBarFontProvider.Release();
    }
}
