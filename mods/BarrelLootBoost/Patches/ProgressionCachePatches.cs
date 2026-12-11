using System;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;

namespace RaftSimplified.BarrelLootBoost.Patches;

[HarmonyPatch]
internal static class ProgressionCachePatches
{
    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.Research), new[] { typeof(Item_Base), typeof(bool) })]
    [HarmonyPostfix]
    private static void ResearchPostfix(bool __result)
    {
        if (__result)
        {
            RefreshAndNotifyIfUpgraded();
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.LearnItem))]
    [HarmonyPostfix]
    private static void LearnItemPostfix(bool __result)
    {
        if (__result)
        {
            RefreshAndNotifyIfUpgraded();
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.ResearchBlueprint), new[] { typeof(Item_Base) })]
    [HarmonyPostfix]
    private static void ResearchBlueprintPostfix(bool __result)
    {
        if (__result)
        {
            RefreshAndNotifyIfUpgraded();
        }
    }

    [HarmonyPatch(typeof(NoteBook), nameof(NoteBook.UnlockFrequency), new[] { typeof(ChunkPointType) })]
    [HarmonyPostfix]
    private static void UnlockFrequencyPostfix()
    {
        RefreshAndNotifyIfUpgraded();
    }

    [HarmonyPatch(typeof(RGD_ResearchTableWorld), nameof(RGD_ResearchTableWorld.RestoreResearchTableWorld), new[] { typeof(Inventory_ResearchTable) })]
    [HarmonyPostfix]
    private static void RestoreResearchTableWorldPostfix()
    {
        try
        {
            RaftProgressionReader.InvalidateCache();
            if (Plugin.Settings.Enabled.Value && Plugin.Settings.EnableProgressionScaling.Value)
            {
                RaftProgressionReader.EvaluateCurrent(Plugin.Settings.BuildProgressionOptions(), out _);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Dünya araştırma durumu ısıtılırken hata: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void PickupSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            RaftProgressionReader.ResetSession();
            Plugin.RollTracker.Reset();
            Plugin.ChannelSessionTracker.Clear();
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.SendChatMessage), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool SendChatMessagePrefix(ChatManager __instance, string p_message, Network_UserId p_steamID)
    {
        try
        {
            if (!Plugin.Settings.Enabled.Value ||
                !BarrelLootEngine.TryParseChatCommand(p_message, out string subCommand))
            {
                return true;
            }

            Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? __instance?.network?.GetLocalPlayer();
            if (localPlayer == null || p_steamID != localPlayer.steamID)
            {
                return true;
            }

            switch (subCommand)
            {
                case "test":
                    LootFeedbackNotifier.RunInMemorySimulationReport(1000);
                    break;
                case "reset":
                    Plugin.RollTracker.Reset();
                    LootFeedbackNotifier.SendLocalSystemMessage(
                        "<color=#6BE3FF>[BarrelLoot]</color> Oturum varil istatistikleri sıfırlandı.");
                    break;
                default:
                    LootFeedbackNotifier.SendLocalStatsReport();
                    break;
            }

            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/barrelstats işlenirken hata: {ex.Message}");
            return true;
        }
    }

    private static void RefreshAndNotifyIfUpgraded()
    {
        try
        {
            RaftProgressionReader.InvalidateCache();
            if (!Plugin.Settings.Enabled.Value || !Plugin.Settings.EnableProgressionScaling.Value)
            {
                return;
            }

            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation evaluation = RaftProgressionReader.EvaluateCurrent(progOptions, out bool upgraded);
            if (upgraded)
            {
                Plugin.Log.LogInfo($"[Progression] Yeni seviye açıldı -> {evaluation.StageDisplayName} ({evaluation.Reason})");
                LootFeedbackNotifier.NotifyStageUnlocked(evaluation);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"İlerleme önbelleği güncellenirken hata: {ex.Message}");
        }
    }
}
