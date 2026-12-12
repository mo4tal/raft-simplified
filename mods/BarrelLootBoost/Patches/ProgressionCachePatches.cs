using System;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;
using Steamworks;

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
            WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);
            if (Plugin.Settings.Enabled.Value && Plugin.Settings.EnableProgressionScaling.Value)
            {
                RaftProgressionReader.EvaluateCurrent(Plugin.Settings.BuildProgressionOptions(), out _);
            }

            BarrelStatusUiController.RequestImmediateRefresh();
            LootFeedbackNotifier.BroadcastWorldStateSync();
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Dunya arastirma durumu isitilirken hata: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ChatTextFieldController), nameof(ChatTextFieldController.CreatePlayerJoinText), new[] { typeof(Network_Player) })]
    [HarmonyPostfix]
    private static void CreatePlayerJoinTextPostfix()
    {
        // Yeni bir oyuncu odaya katildiginda Host ortak Evre + Konvoy Lore durumunu senkronlar.
        LootFeedbackNotifier.BroadcastWorldStateSync();
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void PickupSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            RaftProgressionReader.ResetSession();
            WorldProgressStore.ResetSessionKey();
            Plugin.RollTracker.Reset(preserveWorldProgress: false);
            Plugin.ChannelSessionTracker.Clear();
            BarrelStatusUiController.ResetSessionState();
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool HandleChatMessageInputPrefix(ChatManager __instance, string text, Network_UserId textWriterSteamID)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '[')
        {
            return true;
        }

        try
        {
            if (GlobalSyncProtocol.TryDecode(text, out GlobalSyncPayload? payload) && payload != null)
            {
                if (!Plugin.Settings.Enabled.Value)
                {
                    return payload.Kind == GlobalSyncEventKind.RaftAttackAlert;
                }

                Network_Player? local = ComponentManager<Network_Player>.Value ?? __instance?.network?.GetLocalPlayer();
                bool isFromRemote = local == null || textWriterSteamID != local.steamID;

                // RaftAttackAlert RaftQoL üzerinden chat.SendChatMessage ile geldiği için Host kendi mesajını da burada işler;
                // BarrelLoot milatları kendi ekranında zaten gösterildiğinden yalnız uzaktan gelenler işlenir.
                if (isFromRemote || payload.Kind == GlobalSyncEventKind.RaftAttackAlert)
                {
                    LootFeedbackNotifier.HandleIncomingGlobalSync(payload, textWriterSteamID);
                }

                // 3+ kişilik co-op oturumlarında Host bir Client paketini aldığında diğer Client'lara da iletsin
                if (isFromRemote && Raft_Network.IsHost && __instance != null && __instance.network != null)
                {
                    var relay = new Message_IngameChat(Messages.Ingame_Chat_Message, __instance, textWriterSteamID, text);
                    __instance.network.RPCExclude(
                        relay,
                        Target.Other,
                        textWriterSteamID,
                        EP2PSend.k_EP2PSendReliable,
                        NetworkChannel.Channel_Game);
                }

                return false;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Global senkron paketi ayristirilamadi: {ex.Message}");
        }

        return true;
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
                case "lore":
                    LootFeedbackNotifier.SendLocalLoreSummary();
                    break;
                case "reset":
                    WorldProgressStore.ResetActiveWorldProgress(Plugin.RollTracker);
                    BarrelStatusUiController.ResetSessionState();
                    LootFeedbackNotifier.SendLocalSystemMessage(
                        "<color=#E6B86A>[BarrelLoot]</color> Bu dunya icin varil sayaci, XP ve Lore kayitlari sifirlandi.");
                    break;
                default:
                    LootFeedbackNotifier.SendLocalStatsReport();
                    break;
            }

            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/barrelstats islenirken hata: {ex.Message}");
            return true;
        }
    }

    private static void RefreshAndNotifyIfUpgraded()
    {
        try
        {
            RaftProgressionReader.InvalidateCache();
            BarrelStatusUiController.RequestImmediateRefresh();
            if (!Plugin.Settings.Enabled.Value || !Plugin.Settings.EnableProgressionScaling.Value)
            {
                return;
            }

            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation evaluation = RaftProgressionReader.EvaluateCurrent(progOptions, out bool upgraded);
            if (upgraded)
            {
                Plugin.Log.LogInfo($"[Progression] Yeni evre acildi -> {evaluation.StageDisplayName} ({evaluation.Reason})");
                LootFeedbackNotifier.NotifyStageUnlocked(evaluation);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Ilerleme onbellegi guncellenirken hata: {ex.Message}");
        }
    }
}
