using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class LootFeedbackNotifier
{
    private static readonly AccessTools.FieldRef<ChatTextFieldController, Network_Player?> ChatLocalPlayerRef =
        AccessTools.FieldRefAccess<ChatTextFieldController, Network_Player?>("localPlayer");

    public static void NotifyPlanOutcome(
        AdditiveBarrelLootPlan plan,
        IReadOnlyList<string> grantedSummary,
        ProgressionEvaluation? evaluation)
    {
        try
        {
            BarrelStatusUiController.RequestImmediateRefresh(
                focusLoreChapterId: plan.UnlockedLoreChapter?.Id ?? 0);

            // 1) Yeni Konvoy Lore Kaydi kesfedildiyse -> Global (veya yerel) ozel hikaye duyurusu
            if (plan.UnlockedLoreChapter != null)
            {
                var lorePayload = new GlobalSyncPayload(
                    kind: GlobalSyncEventKind.LoreUnlocked,
                    stage: evaluation?.Stage ?? ProgressionStage.Stage0_EarlyRaft,
                    salvageXp: plan.MasteryAfter.SalvageXp,
                    loreMask: plan.UpdatedLoreMask,
                    chapterId: plan.UnlockedLoreChapter.Id,
                    detailText: plan.UnlockedLoreChapter.Title);

                BroadcastOrShowMilestone(lorePayload);
            }
            else if (plan.LevelUpgraded && Plugin.Settings.ResolveChatMode() != ChatNotificationMode.None)
            {
                // Kisisel 15'li ustalik seviyesi artisi: yalnizca oyuncunun kendisine tek satirlik temiz bilgi
                SendLocalSystemMessage(
                    $"<color=#A9E59B>[Kurtarma Seviyesi]</color> Ustalik yukseldi -> <b>Sv.{plan.MasteryAfter.Level}/15 ({plan.MasteryAfter.LevelTitle})</b> " +
                    $"| Bereket: +%{plan.MasteryAfter.RelativeLuckBonus * 100f:0.#}");
            }

            // 2) Normal varillerde ve siradan olasilikli ek esyalarda ASLA chat spam yapilmaz!
            LootTierDefinition? tier = plan.SurgeRoll.Tier;
            if (tier == null)
            {
                return;
            }

            ChatNotificationMode chatMode = Plugin.Settings.ResolveChatMode();
            if (chatMode == ChatNotificationMode.None)
            {
                return;
            }

            string summaryText = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "ek ganimet";

            // Tier 3 (Efsanevi) -> Global duyuru
            if (tier.Id == "Tier3")
            {
                var legendPayload = new GlobalSyncPayload(
                    kind: GlobalSyncEventKind.LegendaryLoot,
                    stage: evaluation?.Stage ?? ProgressionStage.Stage0_EarlyRaft,
                    salvageXp: plan.MasteryAfter.SalvageXp,
                    loreMask: plan.UpdatedLoreMask,
                    detailText: summaryText);

                if (Plugin.Settings.BroadcastLegendaryToParty.Value)
                {
                    BroadcastGlobalPayload(legendPayload);
                }
                else
                {
                    SendLocalSystemMessage(GlobalSyncProtocol.FormatGlobalChatAnnouncement(legendPayload, ResolveLocalPlayerName()));
                }

                return;
            }

            // Tier 1 ve Tier 2 yalnizca kullanici ozellikle AllTiers sectiyse yerel sohbette yazilir
            if (chatMode == ChatNotificationMode.AllTiers)
            {
                string color = tier.Id == "Tier2" ? "#C98CFF" : "#7CFF8A";
                SendLocalSystemMessage(
                    $"<color={color}>[Okyanus Ganimeti] {tier.DisplayName}</color> -> {summaryText}");
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Ganimet bildirimi gonderilemedi: {ex.Message}");
        }
    }

    public static void NotifyStageUnlocked(ProgressionEvaluation evaluation)
    {
        try
        {
            BarrelStatusUiController.RequestImmediateRefresh();

            if (!Plugin.Settings.ShowStageUnlockNotification.Value ||
                !Plugin.Settings.EnableProgressionScaling.Value)
            {
                return;
            }

            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
            var payload = new GlobalSyncPayload(
                kind: GlobalSyncEventKind.StageUnlocked,
                stage: evaluation.Stage,
                salvageXp: stats.SalvageXp,
                loreMask: stats.UnlockedLoreMask,
                detailText: evaluation.Reason);

            BroadcastOrShowMilestone(payload);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet evre bildirimi gonderilemedi: {ex.Message}");
        }
    }

    public static void BroadcastWorldStateSync()
    {
        try
        {
            if (!Raft_Network.IsHost || !Plugin.Settings.BroadcastGlobalMilestones.Value)
            {
                return;
            }

            WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);
            ProgressionOptions progOpts = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation eval = progOpts.EnableProgressionScaling
                ? RaftProgressionReader.EvaluateCurrent(progOpts, out _)
                : ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, progOpts);
            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();

            var syncPayload = new GlobalSyncPayload(
                kind: GlobalSyncEventKind.StateSync,
                stage: eval.Stage,
                salvageXp: stats.SalvageXp,
                loreMask: stats.UnlockedLoreMask);

            BroadcastGlobalPayload(syncPayload);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Dunya senkron paketi gonderilemedi: {ex.Message}");
        }
    }

    public static void HandleIncomingGlobalSync(GlobalSyncPayload payload, Network_UserId senderSteamId)
    {
        try
        {
            Plugin.RollTracker.RestorePersistentProgress(
                totalBarrels: 0,
                salvageXp: payload.SalvageXp,
                unlockedLoreMask: payload.LoreMask);
            WorldProgressStore.SaveCurrentProgress(Plugin.RollTracker);
            BarrelStatusUiController.NotifyGlobalSync(payload);

            if (payload.Kind == GlobalSyncEventKind.StateSync)
            {
                return;
            }

            if (Plugin.Settings.ResolveChatMode() == ChatNotificationMode.None &&
                payload.Kind != GlobalSyncEventKind.RaftAttackAlert)
            {
                return;
            }

            string senderName = ResolvePlayerName(senderSteamId);
            string formatted = GlobalSyncProtocol.FormatGlobalChatAnnouncement(payload, senderName);
            if (!string.IsNullOrEmpty(formatted))
            {
                SendLocalSystemMessage(formatted);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Global senkron mesaji islenemedi: {ex.Message}");
        }
    }

    public static void SendLocalStatsReport()
    {
        try
        {
            WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);
            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation eval = RaftProgressionReader.EvaluateCurrent(progOptions, out _);
            DetailedMasteryInfo mastery = ProgressionEvaluator.EvaluateMastery(eval.Stage, stats.SalvageXp, progOptions);
            int loreCount = LoreCatalog.CountUnlocked(stats.UnlockedLoreMask);

            string msg =
                $"<color=#6BE3FF>[BarrelLoot v{Plugin.PluginVersion}]</color> {eval.StageDisplayName} | " +
                $"{mastery.ProgressSummaryLine} | Konvoy Kaydi: {loreCount}/{LoreCatalog.TotalChapters} | " +
                $"Varil: {stats.TotalBarrels}, EkEsya: {stats.EverydayBonusCount}, Nadir: {stats.RareSalvageCount}, " +
                $"Kademe: {stats.TriggeredCount} (5x:{stats.Tier1Count}, 7x:{stats.Tier2Count}, 10x:{stats.Tier3Count})";

            SendLocalSystemMessage(msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet istatistik mesaji gonderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalLoreSummary()
    {
        try
        {
            WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);
            uint mask = Plugin.RollTracker.UnlockedLoreMask;
            LoreChapter? latest = LoreCatalog.GetLatestUnlocked(mask);
            LoreChapter? next = LoreCatalog.GetNextLocked(mask);

            if (latest == null)
            {
                SendLocalSystemMessage(
                    "<color=#FFD27D>[Konvoy Gunlugu]</color> Henuz acilmis kayit yok. Varil toplayarak ilk muhurlu kaydi kesfet (3 XP).");
                return;
            }

            string nextInfo = next != null
                ? $" | Siradaki (#{next.Id}): Sv.{next.RequiredLevel}, {next.RequiredSalvageXp} XP"
                : " | Tum bolumler tamamlandi!";

            SendLocalSystemMessage(
                $"<color=#FFD27D>[Konvoy Kaydi #{latest.Id}/{LoreCatalog.TotalChapters} - {latest.Title}]</color> " +
                $"\"{latest.StoryText}\"{nextInfo}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Lore ozeti gonderilemedi: {ex.Message}");
        }
    }

    public static void RunInMemorySimulationReport(int sampleCount = 1000)
    {
        try
        {
            int count = Math.Max(1, sampleCount);
            BarrelLootSettings settings = Plugin.Settings.BuildSettings();
            ProbabilisticLootOptions probOpts = Plugin.Settings.BuildProbabilisticOptions();
            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation progEval = progOptions.EnableProgressionScaling
                ? RaftProgressionReader.EvaluateCurrent(progOptions, out _)
                : ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, progOptions);
            IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = progOptions.EnableProgressionScaling
                ? Plugin.Settings.BuildStageCatalog()
                : null;

            var simTracker = new BarrelRollTracker();
            var simRng = SystemRandomSource.CreateIsolated();
            var dummyVanilla = new[] { new VanillaLootEntry("Plank", 2), new VanillaLootEntry("Plastic", 2) };

            for (int i = 0; i < count; i++)
            {
                BarrelLootEngine.BuildCompleteAdditiveLootPlan(
                    settings,
                    probOpts,
                    simRng,
                    ContainerKind.FloatingBarrel,
                    dummyVanilla,
                    Plugin.Settings.MultiplyNonStackableItems.Value,
                    simTracker,
                    progEval,
                    progOptions,
                    stageCatalog);
            }

            RollStatsSnapshot simStats = simTracker.GetSnapshot();
            string plainSummary = AsciiTurkish.Sanitize(
                $"[BarrelLoot Test ({count} varil | {progEval.StageDisplayName})] " +
                $"Olasilikli Ek: {simStats.EverydayBonusCount}/{count} | Nadir: {simStats.RareSalvageCount} | " +
                $"Kademe: {simStats.TriggeredCount}/{count} ({simStats.ObservedTriggerRate:P1}) " +
                $"[5x:{simStats.Tier1Count}, 7x:{simStats.Tier2Count}, 10x:{simStats.Tier3Count}]");

            Plugin.Log.LogInfo(plainSummary);
            SendLocalSystemMessage($"<color=#6BE3FF>{plainSummary}</color>");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet simulasyon raporu gonderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalSystemMessage(string message)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        if (chat == null || string.IsNullOrEmpty(message) || !EnsureChatLocalPlayer(chat))
        {
            return;
        }

        chat.chatFieldController!.CreateLocalChatMessage(AsciiTurkish.Sanitize(message));
    }

    private static void BroadcastOrShowMilestone(GlobalSyncPayload payload)
    {
        if (Plugin.Settings.BroadcastGlobalMilestones.Value && BroadcastGlobalPayload(payload))
        {
            return;
        }

        HandleIncomingGlobalSync(payload, 0uL);
    }

    private static bool BroadcastGlobalPayload(GlobalSyncPayload payload)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        if (chat == null || chat.network == null)
        {
            return false;
        }

        Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat.network.GetLocalPlayer();
        if (localPlayer == null)
        {
            return false;
        }

        string wire = GlobalSyncProtocol.Encode(payload);
        chat.SendChatMessage(wire, localPlayer.steamID);
        return true;
    }

    private static string ResolveLocalPlayerName()
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        Network_Player? local = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
        return local != null ? ResolvePlayerName(local.steamID) : "Kaptan";
    }

    private static string ResolvePlayerName(Network_UserId steamId)
    {
        try
        {
            ChatManager? chat = ComponentManager<ChatManager>.Value;
            Network_Player? player = chat?.network?.GetPlayerFromID(steamId);
            if (player != null && player.characterSettings != null && !string.IsNullOrWhiteSpace(player.characterSettings.Name))
            {
                return AsciiTurkish.Sanitize(player.characterSettings.Name);
            }
        }
        catch
        {
            // Fallback
        }

        return "Kaptan";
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
