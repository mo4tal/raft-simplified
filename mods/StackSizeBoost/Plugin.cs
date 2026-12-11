using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.StackSizeBoost.Configuration;
using RaftSimplified.StackSizeBoost.Core;
using RaftSimplified.StackSizeBoost.Runtime;

namespace RaftSimplified.StackSizeBoost;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.stack-size-boost";
    public const string PluginName = "StackSizeBoost";
    public const string PluginVersion = "1.0.1";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static StackSizeConfig Settings { get; private set; } = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Log = Logger;
        Settings = new StackSizeConfig(Config);
        Settings.ValidateAndLogWarnings(Log);

        Config.SettingChanged += (_, _) => OnConfigUpdated();
        Config.ConfigReloaded += (_, _) => OnConfigUpdated();

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll();

        StackBoostSettings built = Settings.BuildSettings();
        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Çarpan={built.GlobalMultiplier:0.##}x (5'e yuvarlama={built.RoundToMultipleOfFive}, tavan={built.MaxStackSize})");

        if (ItemManager.ItemsLoaded)
        {
            StackSizeApplier.ApplyToLoadedItems(forceLog: true);
        }
    }

    private void OnConfigUpdated()
    {
        Settings.InvalidateCache();
        StackSizeApplier.InvalidateAppliedState();
        if (ItemManager.ItemsLoaded)
        {
            StackSizeApplier.ApplyToLoadedItems(forceLog: true);
        }
    }

    private void OnDestroy()
    {
        StackSizeApplier.RestoreOriginalStackSizes();
        _harmony?.UnpatchSelf();
    }
}
