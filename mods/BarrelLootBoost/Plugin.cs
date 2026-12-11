using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.mo4tal.raft.barrel-loot-boost";
    public const string PluginName = "BarrelLootBoost";
    public const string PluginVersion = "1.1.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static BarrelLootConfig Settings { get; private set; } = null!;
    internal static BarrelRollTracker RollTracker { get; } = new();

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

        BarrelLootSettings built = Settings.BuildSettings();
        ProgressionOptions prog = Settings.BuildProgressionOptions();

        Log.LogInfo(
            $"{PluginName} v{PluginVersion} yüklendi. " +
            $"Oranlar -> 5x: {built.Tier1.Chance:P1}, 7x: {built.Tier2.Chance:P1}, 10x: {built.Tier3.Chance:P1} | " +
            $"Soğuma={built.MinBarrelsBetweenTriggers} | " +
            $"İlerleme={(prog.EnableProgressionScaling ? $"Açık ({prog.Mode})" : "Klasik")} | " +
            $"Kapsam -> Varil={Settings.IncludeFloatingBarrels.Value}, Kasa={Settings.IncludeFloatingCrates.Value}, AdaKasası={Settings.IncludeLandmarkCrates.Value}");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}
