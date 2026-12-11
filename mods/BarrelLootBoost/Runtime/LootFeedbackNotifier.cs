using System;
using System.Collections.Generic;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class LootFeedbackNotifier
{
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
                Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
                if (localPlayer != null && chat.network != null)
                {
                    string plainMsg = $"[BarrelLoot] {result.Tier.DisplayName} ({result.Tier.Multiplier}x){stageTag} -> {extras}";
                    chat.SendChatMessage(plainMsg, localPlayer.steamID);
                    return;
                }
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
                $"<color=#6BE3FF>[BarrelLoot İstatistik]</color> Evre: {stageText} | " +
                $"Varil: {stats.TotalBarrels}, Bonus: {stats.TriggeredCount} ({stats.ObservedTriggerRate:P1}), " +
                $"Soğuma atlanan: {stats.CooldownBlockedCount} (5x:{stats.Tier1Count}, 7x:{stats.Tier2Count}, 10x:{stats.Tier3Count})";

            SendLocalSystemMessage(msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet istatistik mesajı gönderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalSystemMessage(string message)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        if (chat == null || chat.chatFieldController == null || string.IsNullOrEmpty(message))
        {
            return;
        }

        chat.chatFieldController.CreateLocalChatMessage(message);
    }
}
