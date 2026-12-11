using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;

namespace RaftSimplified.BarrelLootBoost;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.barrel-loot-boost";
    public const string PluginName = "BarrelLootBoost";
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static BarrelLootConfig Settings { get; private set; } = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Log = Logger;
        Settings = new BarrelLootConfig(Config);
        Settings.ValidateAndLogWarnings(Log);

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} v{PluginVersion} yapılandırma ile devre dışı bırakıldı.");
            return;
        }

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll();

        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Oranlar -> 5x: {Settings.Tier1.Chance.Value:P1}, 7x: {Settings.Tier2.Chance.Value:P1}, 10x: {Settings.Tier3.Chance.Value:P1} | " +
            $"Kapsam -> Varil={Settings.IncludeFloatingBarrels.Value}, Kasa={Settings.IncludeFloatingCrates.Value}, AdaKasası={Settings.IncludeLandmarkCrates.Value}");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}
