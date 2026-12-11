using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class LootFeedbackNotifier
{
    private static readonly AccessTools.FieldRef<ChatTextFieldController, Network_Player?> ChatLocalPlayerRef =
        AccessTools.FieldRefAccess<ChatTextFieldController, Network_Player?>("localPlayer");

    public static void NotifyBonusTrigger(
        BarrelLootRollResult result,
        IReadOnlyList<string> grantedSummary,
        ProgressionEvaluation? evaluation)
    {
        try
        {
            if (result.Tier == null || !Plugin.Settings.ShowInGameChatNotification.Value)
            {
                return;
            }

            ChatManager? chat = ComponentManager<ChatManager>.Value;
            if (chat == null || chat.chatFieldController == null)
            {
                return;
            }

            string color = result.Tier.Id switch
            {
                "Tier3" => "#FFB84D",
                "Tier2" => "#C98CFF",
                _ => "#7CFF8A",
            };

            string stageTag = evaluation != null ? $" | {evaluation.StageDisplayName}" : string.Empty;
            string extras = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "yalnızca çarpan";

            if (Plugin.Settings.BroadcastLegendaryToParty.Value && result.Tier.Id == "Tier3")
            {
                Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat.network?.GetLocalPlayer();
                if (localPlayer != null && chat.network != null)
                {
                    string plainMsg = $"[BarrelLoot] {result.Tier.DisplayName} ({result.Tier.Multiplier}x){stageTag} -> {extras}";
                    chat.SendChatMessage(plainMsg, localPlayer.steamID);
                    return;
                }
            }

            if (!EnsureChatLocalPlayer(chat))
            {
                return;
            }

            string richMsg = $"<color={color}>[BarrelLoot] {result.Tier.DisplayName} ({result.Tier.Multiplier}x){stageTag}</color> -> {extras}";
            chat.chatFieldController.CreateLocalChatMessage(richMsg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet bonusu bildirimi gönderilemedi: {ex.Message}");
        }
    }

    public static void NotifyStageUnlocked(ProgressionEvaluation evaluation)
    {
        try
        {
            if (!Plugin.Settings.ShowStageUnlockNotification.Value ||
                !Plugin.Settings.EnableProgressionScaling.Value)
            {
                return;
            }

            SendLocalSystemMessage(
                $"<color=#6BE3FF>[BarrelLoot] Yeni ganimet seviyesi açıldı: {evaluation.StageDisplayName}</color> ({evaluation.Reason})");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet evre bildirimi gönderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalStatsReport()
    {
        try
        {
            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            string stageText;

            if (progOptions.EnableProgressionScaling)
            {
                ProgressionEvaluation eval = RaftProgressionReader.EvaluateCurrent(progOptions, out _);
                stageText = $"{eval.StageDisplayName} ({eval.Reason})";
            }
            else
            {
                stageText = "Klasik mod (seviyelendirme kapalı)";
            }

            string msg =
                $"<color=#6BE3FF>[BarrelLoot v{Plugin.PluginVersion} İstatistik]</color> Evre: {stageText} | " +
                $"Varil: {stats.TotalBarrels}, Bonus: {stats.TriggeredCount} ({stats.ObservedTriggerRate:P1}), " +
                $"Soğuma atlanan: {stats.CooldownBlockedCount} (5x:{stats.Tier1Count}, 7x:{stats.Tier2Count}, 10x:{stats.Tier3Count})";

            SendLocalSystemMessage(msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet istatistik mesajı gönderilemedi: {ex.Message}");
        }
    }

    public static void RunInMemorySimulationReport(int sampleCount = 1000)
    {
        try
        {
            int count = Math.Max(1, sampleCount);
            BarrelLootSettings settings = Plugin.Settings.BuildSettings();
            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation? progEval = progOptions.EnableProgressionScaling
                ? RaftProgressionReader.EvaluateCurrent(progOptions, out _)
                : null;
            IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = progOptions.EnableProgressionScaling
                ? Plugin.Settings.BuildStageCatalog()
                : null;

            var simTracker = new BarrelRollTracker();
            var simRng = SystemRandomSource.CreateIsolated();

            for (int i = 0; i < count; i++)
            {
                BarrelLootEngine.RollBonusLoot(
                    settings,
                    simRng,
                    ContainerKind.FloatingBarrel,
                    simTracker,
                    progEval,
                    progOptions,
                    stageCatalog);
            }

            RollStatsSnapshot simStats = simTracker.GetSnapshot();
            string stageTag = progEval != null ? progEval.StageDisplayName : "Klasik";
            string plainSummary =
                $"[BarrelLoot Test ({count} varil | {stageTag})] Bonus: {simStats.TriggeredCount}/{count} ({simStats.ObservedTriggerRate:P1}) | " +
                $"5x:{simStats.Tier1Count}, 7x:{simStats.Tier2Count}, 10x:{simStats.Tier3Count} | Soğuma atlanan: {simStats.CooldownBlockedCount}";

            Plugin.Log.LogInfo(plainSummary);
            SendLocalSystemMessage(
                $"<color=#6BE3FF>[BarrelLoot Test ({count} varil | {stageTag})]</color> " +
                $"Bonus: {simStats.TriggeredCount}/{count} ({simStats.ObservedTriggerRate:P1}) | " +
                $"5x:{simStats.Tier1Count}, 7x:{simStats.Tier2Count}, 10x:{simStats.Tier3Count} | Soğuma atlanan: {simStats.CooldownBlockedCount}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet simülasyon raporu gönderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalSystemMessage(string message)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        if (chat == null || string.IsNullOrEmpty(message) || !EnsureChatLocalPlayer(chat))
        {
            return;
        }

        chat.chatFieldController!.CreateLocalChatMessage(message);
    }

    private static bool EnsureChatLocalPlayer(ChatManager chat)
    {
        if (chat.chatFieldController == null)
        {
            return false;
        }

        if (ChatLocalPlayerRef(chat.chatFieldController) == null)
        {
            Network_Player? resolved = ComponentManager<Network_Player>.Value ?? chat.network?.GetLocalPlayer();
            if (resolved == null)
            {
                return false;
            }

            ChatLocalPlayerRef(chat.chatFieldController) = resolved;
        }

        return true;
    }
}
