using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.HarvestEverything.Configuration;
using RaftSimplified.HarvestEverything.Runtime;
using UnityEngine;

namespace RaftSimplified.HarvestEverything;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.harvest-everything";
    public const string PluginName = "HarvestEverything";
    public const string PluginVersion = "1.1.1";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static HarvestEverythingConfig Settings { get; private set; } = null!;

    private static Harmony? _harmony;
    private static bool _isPatched;

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;

        Log = Logger;
        Settings = new HarvestEverythingConfig(Config);

        Config.SettingChanged += OnConfigChanged;
        Config.ConfigReloaded += OnConfigReloaded;

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        ActivateMod();
    }

    private void OnConfigChanged(object sender, SettingChangedEventArgs e)
    {
        Settings.RebuildCachedOptions();
        HarvestRuntimeController.OnConfigUpdated();
        if (Settings.Enabled.Value && !_isPatched)
        {
            ActivateMod();
        }
    }

    private void OnConfigReloaded(object sender, System.EventArgs e)
    {
        Settings.RebuildCachedOptions();
        HarvestRuntimeController.OnConfigUpdated();
        if (Settings.Enabled.Value && !_isPatched)
        {
            ActivateMod();
        }
    }

    private static void ActivateMod()
    {
        if (!_isPatched)
        {
            _harmony ??= new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Plugin).Assembly);
            _isPatched = true;
        }

        HarvestHudController.EnsureCreated();
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"GüvenlikTuşu={Settings.ToggleSafetyModeKey.Value} | " +
            $"HikayeKoruması={Settings.ProtectStoryObjects.Value} | " +
            $"AletKipi={Settings.ToolMode.Value} | " +
            $"VuruşAralığı={Settings.MinHits.Value}..{Settings.MaxHits.Value} | " +
            $"VerimÇarpanı={Settings.YieldMultiplier.Value:0.##}x");
    }

    private void OnDestroy()
    {
        if (!GameManager.IsQuittingApplication)
        {
            Log.LogDebug("Plugin GameObject OnDestroy tetiklendi (uygulama kapanmıyor); HarvestEverything aktif tutuluyor.");
            return;
        }

        Config.SettingChanged -= OnConfigChanged;
        Config.ConfigReloaded -= OnConfigReloaded;

        HarvestHudController.DestroyInstance();
        HarvestRuntimeController.ResetWorldSession();
        SafeHarvestGranter.ClearCache();

        if (_isPatched)
        {
            _harmony?.UnpatchSelf();
            _isPatched = false;
        }
    }
}
