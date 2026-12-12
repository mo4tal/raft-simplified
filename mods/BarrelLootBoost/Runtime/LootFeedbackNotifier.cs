using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;
using RaftSimplified.BarrelLootBoost.Core;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class LootFeedbackNotifier
{
    private const string TurkishLocalizationGuid = "com.mo4tal.raft.turkish-localization";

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

            // 1) Yeni Konvoy Seyir Kaydı keşfedildiyse -> Global (veya yerel) özel hikâye duyurusu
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
                // Kişisel 15'li ustalık seviyesi artışı: sağ üst şık bildirim kartı + isteğe bağlı sohbet yedeği
                string masteryTitle = $"Seviye {plan.MasteryAfter.Level}/15 • {plan.MasteryAfter.LevelTitle}";
                string masteryBody = $"Bereket bonusu +%{(plan.MasteryAfter.RelativeLuckBonus * 100f):0.#} oldu. İlerlemeyi [Tab] kartında gör.";

                BarrelStatusUiController.EnqueueToast(
                    categoryTag: "USTALIK • SEVİYE ATLADI",
                    title: masteryTitle,
                    body: masteryBody,
                    accentHex: "#9BB86F",
                    iconKind: ToastIconKind.MasteryBadge,
                    durationSeconds: 5.2f,
                    coalesceKey: "mastery-level");

                if (Plugin.Settings.MirrorAutomaticEventsToChat.Value)
                {
                    SendLocalSystemMessage(
                        $"<color=#C7DCA3>[Ustalık]</color> Seviye yükseldi -> <b>Sv. {plan.MasteryAfter.Level}/15 ({plan.MasteryAfter.LevelTitle})</b> " +
                        $"• Bereket: +%{plan.MasteryAfter.RelativeLuckBonus * 100f:0.#}");
                }
            }

            // 2) Normal varillerde ve sıradan olasılıklı ek eşyalarda ASLA bildirim spam yapılmaz!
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

            // Tier 3 (Efsanevi) -> Global duyuru + sağ üst zengin bildirim kartı
            if (tier.Id == "Tier3")
            {
                Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
                Network_UserId localId = localPlayer != null ? localPlayer.steamID : (Network_UserId)0uL;

                var legendPayload = new GlobalSyncPayload(
                    kind: GlobalSyncEventKind.LegendaryLoot,
                    stage: evaluation?.Stage ?? ProgressionStage.Stage0_EarlyRaft,
                    salvageXp: plan.MasteryAfter.SalvageXp,
                    loreMask: plan.UpdatedLoreMask,
                    detailText: summaryText);

                HandleIncomingGlobalSync(legendPayload, localId);
                if (Plugin.Settings.BroadcastLegendaryToParty.Value && !Raft_Network.InSinglePlayerMode)
                {
                    BroadcastGlobalPayload(legendPayload);
                }

                return;
            }

            // Tier 1 ve Tier 2 yalnızca kullanıcı özellikle AllTiers seçtiyse bildirim üretir
            if (chatMode == ChatNotificationMode.AllTiers)
            {
                string hex = tier.Id == "Tier2" ? "#D6A85A" : "#9BB86F";
                BarrelStatusUiController.EnqueueToast(
                    categoryTag: $"OKYANUS GANİMETİ • {tier.Id.ToUpperInvariant()}",
                    title: tier.DisplayName,
                    body: $"Ek kazanım: {summaryText}",
                    accentHex: hex,
                    iconKind: ToastIconKind.LegendaryStar,
                    durationSeconds: 4.5f,
                    coalesceKey: "tier-loot");

                if (Plugin.Settings.MirrorAutomaticEventsToChat.Value)
                {
                    SendLocalSystemMessage(
                        $"<color={hex}>[Okyanus Ganimeti] {tier.DisplayName}</color> -> {summaryText}");
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Ganimet bildirimi gönderilemedi: {ex.Message}");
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
            Plugin.Log.LogDebug($"Sohbet evre bildirimi gönderilemedi: {ex.Message}");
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
            Plugin.Log.LogDebug($"Dünya senkron paketi gönderilemedi: {ex.Message}");
        }
    }

    public static void HandleIncomingGlobalSync(GlobalSyncPayload payload, Network_UserId senderSteamId)
    {
        try
        {
            Network_Player? local = ComponentManager<Network_Player>.Value;
            bool isFromRemote = local != null && senderSteamId != 0uL && senderSteamId != local.steamID;

            // Başka bir oyuncudan gelen paketler yalnız ortak Konvoy Lore maskesini birleştirir;
            // yerel oyuncunun kişisel Kurtarma XP ve varil sayacının üzerine ASLA yazmaz.
            Plugin.RollTracker.RestorePersistentProgress(
                totalBarrels: 0,
                salvageXp: isFromRemote ? 0 : payload.SalvageXp,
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
            ShowPayloadToast(payload, senderName);

            if (Plugin.Settings.MirrorAutomaticEventsToChat.Value)
            {
                string formatted = GlobalSyncProtocol.FormatGlobalChatAnnouncement(payload, senderName);
                if (!string.IsNullOrEmpty(formatted))
                {
                    SendLocalSystemMessage(formatted);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Global senkron mesajı işlenemedi: {ex.Message}");
        }
    }

    private static void ShowPayloadToast(GlobalSyncPayload payload, string senderName)
    {
        if (Plugin.Settings == null || !Plugin.Settings.ShowTopRightToastNotifications.Value)
        {
            return;
        }

        string who = string.IsNullOrWhiteSpace(senderName) ? "Ekip" : senderName.Trim();
        switch (payload.Kind)
        {
            case GlobalSyncEventKind.LoreUnlocked:
            {
                LoreChapter? ch = LoreCatalog.GetById(payload.ChapterId);
                string title = ch != null ? ch.Title : $"Mühürlü Kayıt #{payload.ChapterId}";
                string excerpt = ch != null
                    ? $"{ch.StoryText}"
                    : "Yeni bir konvoy şişesi açıldı.";
                BarrelStatusUiController.EnqueueToast(
                    categoryTag: $"KONVOY #{payload.ChapterId}/{LoreCatalog.TotalChapters} • {who}",
                    title: title,
                    body: excerpt,
                    accentHex: "#F2C66D",
                    iconKind: ToastIconKind.ConvoyScroll,
                    durationSeconds: 7.0f,
                    coalesceKey: $"lore-{payload.ChapterId}");
                break;
            }

            case GlobalSyncEventKind.StageUnlocked:
            {
                string stageName = ProgressionEvaluator.GetStageDisplayName(payload.Stage);
                string detail = string.IsNullOrEmpty(payload.DetailText)
                    ? "Yeni varil ganimet havuzları açıldı."
                    : $"Tetikleyici: {payload.DetailText} • Yeni ganimetler aktif";
                BarrelStatusUiController.EnqueueToast(
                    categoryTag: "SAL • YENİ EVRE",
                    title: stageName,
                    body: detail,
                    accentHex: "#7FB9C8",
                    iconKind: ToastIconKind.StageCompass,
                    durationSeconds: 6.2f,
                    coalesceKey: $"stage-{(int)payload.Stage}");
                break;
            }

            case GlobalSyncEventKind.LegendaryLoot:
            {
                string summary = string.IsNullOrEmpty(payload.DetailText) ? "Büyük ikmal paketi" : payload.DetailText;
                BarrelStatusUiController.EnqueueToast(
                    categoryTag: $"EFSANEVİ TUFAN KASASI (10x) • {who}",
                    title: "Nadir Okyanus Ganimeti",
                    body: summary,
                    accentHex: "#FFB84D",
                    iconKind: ToastIconKind.LegendaryStar,
                    durationSeconds: 6.0f,
                    coalesceKey: null);
                break;
            }

            case GlobalSyncEventKind.RaftAttackAlert:
            {
                string armorTag = GlobalSyncProtocol.ResolveAttackArmorTag(payload.DetailText);
                int hpPct = payload.BlockHealthPercent;
                string title = payload.IsArmoredBlock
                    ? $"Zırhlı Temel Dayanıyor ({armorTag})"
                    : "Sal Temeline Saldırı!";
                string body = payload.IsArmoredBlock
                    ? $"Köpekbalığı saldırısı • Dayanıklılık: %{hpPct}"
                    : $"Köpekbalığı temeli ısırıyor • Can: %{hpPct}";
                BarrelStatusUiController.EnqueueToast(
                    categoryTag: "SAL SAVUNMASI",
                    title: title,
                    body: body,
                    accentHex: payload.IsArmoredBlock ? "#D9944A" : "#C95B44",
                    iconKind: ToastIconKind.ArmorShield,
                    durationSeconds: 5.0f,
                    coalesceKey: "shark-raft-attack");
                break;
            }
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
                $"<color=#E6B86A>[BarrelLoot v{Plugin.PluginVersion}]</color> Sal: {eval.StageDisplayName} • " +
                $"Ustalık: {mastery.ProgressSummaryLine} • Konvoy: {loreCount}/{LoreCatalog.TotalChapters} • " +
                $"Varil: {stats.TotalBarrels}, Ek Eşya: {stats.EverydayBonusCount}, Nadir: {stats.RareSalvageCount}, " +
                $"Kademe: {stats.TriggeredCount} (5x:{stats.Tier1Count}, 7x:{stats.Tier2Count}, 10x:{stats.Tier3Count})";

            SendLocalSystemMessage(msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Sohbet istatistik mesajı gönderilemedi: {ex.Message}");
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
                    "<color=#FFD27D>[Konvoy]</color> Henüz açılmış kayıt yok. Varil toplayarak ilk mühürlü kaydı keşfet (3 XP).");
                return;
            }

            string nextInfo = next != null
                ? $" • Sıradaki (#{next.Id}): Sv. {next.RequiredLevel}, {next.RequiredSalvageXp} XP"
                : " • Tüm bölümler tamamlandı!";

            SendLocalSystemMessage(
                $"<color=#FFD27D>[Konvoy #{latest.Id}/{LoreCatalog.TotalChapters} — {latest.Title}]</color> " +
                $"\"{latest.StoryText}\"{nextInfo}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Seyir defteri özeti gönderilemedi: {ex.Message}");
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
            string summary =
                $"[BarrelLoot Test ({count} varil • {progEval.StageDisplayName})] " +
                $"Olasılıklı Ek: {simStats.EverydayBonusCount}/{count} • Nadir: {simStats.RareSalvageCount} • " +
                $"Kademe: {simStats.TriggeredCount}/{count} ({simStats.ObservedTriggerRate:P1}) " +
                $"[5x:{simStats.Tier1Count}, 7x:{simStats.Tier2Count}, 10x:{simStats.Tier3Count}]";

            Plugin.Log.LogInfo(summary);
            SendLocalSystemMessage($"<color=#E6B86A>{summary}</color>");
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

        string safeChatText = CanChatRenderTurkishUnicode(chat)
            ? message
            : AsciiTurkish.Sanitize(message);

        chat.chatFieldController!.CreateLocalChatMessage(safeChatText);
    }

    private static bool CanChatRenderTurkishUnicode(ChatManager chat)
    {
        try
        {
            if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(TurkishLocalizationGuid))
            {
                return true;
            }

            Text? sampleChatText = chat.chatFieldController != null
                ? chat.chatFieldController.GetComponentInChildren<Text>(includeInactive: true)
                : null;

            if (sampleChatText != null && sampleChatText.font != null)
            {
                Font f = sampleChatText.font;
                if (f.dynamic)
                {
                    f.RequestCharactersInTexture("ğşİı", 14, FontStyle.Normal);
                }

                return f.HasCharacter('ğ') && f.HasCharacter('ş') && f.HasCharacter('İ');
            }
        }
        catch
        {
            // Güvenli ASCII yedeğine düş
        }

        return false;
    }

    private static void BroadcastOrShowMilestone(GlobalSyncPayload payload)
    {
        Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
        Network_UserId localId = localPlayer != null ? localPlayer.steamID : (Network_UserId)0uL;

        // İstemciler dahil gönderici oyuncunun kendi ekranında bildirimi hemen göster;
        // BroadcastGlobalPayload yalnız diğer co-op oyunculara iletim yapar (echo döngüsüz).
        HandleIncomingGlobalSync(payload, localId);
        if (Plugin.Settings.BroadcastGlobalMilestones.Value && !Raft_Network.InSinglePlayerMode)
        {
            BroadcastGlobalPayload(payload);
        }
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
        var netMsg = new Message_IngameChat(Messages.Ingame_Chat_Message, chat, localPlayer.steamID, wire);
        if (Raft_Network.IsHost)
        {
            chat.network.RPC(netMsg, Target.Other, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
        }
        else
        {
            chat.network.SendP2P(chat.network.HostID, netMsg, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
        }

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
                return player.characterSettings.Name.Trim();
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
