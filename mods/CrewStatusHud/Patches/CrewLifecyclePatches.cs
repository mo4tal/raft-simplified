using HarmonyLib;
using RaftSimplified.CrewStatusHud.Core;
using RaftSimplified.CrewStatusHud.Runtime;
using Steamworks;

namespace RaftSimplified.CrewStatusHud.Patches;

/// <summary>
/// Oyuncu yaşam döngüsü, vanilla 3B isim etiketi görünürlük geri yükleme, <c>[RSC|1|...]</c> sohbet
/// yakalama ve oturum temizliği için hafif HarmonyX kancaları.
/// </summary>
[HarmonyPatch]
internal static class CrewLifecyclePatches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    private static bool HandleChatMessageInputPrefix(ChatManager __instance, string text, Network_UserId textWriterSteamID)
    {
        // O(1) hızlı çıkış: '[' ile başlamayan hiçbir normal sohbet mesajına dokunma
        if (string.IsNullOrEmpty(text) || text[0] != '[')
        {
            return true;
        }

        if (!CrewSyncProtocol.IsCrewWireMessage(text))
        {
            return true;
        }

        if (Plugin.Settings == null || !Plugin.Settings.HudSettings.Enabled || !Plugin.Settings.HudSettings.EnableNetworkSync)
        {
            // Mod veya ağ senkronu kapalı olsa bile [RSC|1|...] paketini sohbet penceresine sızdırma
            return false;
        }

        if (Raft_Network.InSinglePlayerMode)
        {
            return false;
        }

        Network_Player? local = ComponentManager<Network_Player>.Value ?? __instance?.network?.GetLocalPlayer();
        bool isFromRemote = local == null || textWriterSteamID != local.steamID;

        if (isFromRemote && CrewSyncProtocol.TryDecode(text, out CrewSyncMessage msg))
        {
            ulong senderId = (ulong)textWriterSteamID;
            if (msg.Kind == CrewSyncPacketKind.Request)
            {
                CrewStatusHudController.NotifyIncomingSyncRequest(senderId);
            }
            else if (msg.Kind == CrewSyncPacketKind.State)
            {
                CrewStatusHudController.NotifyIncomingSyncState(senderId, in msg);
            }
        }

        // 3+ kişilik co-op oyunlarda bir istemcinin gönderdiği durumu diğer istemcilere rölele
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

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ChatTextFieldController), nameof(ChatTextFieldController.CreatePlayerJoinText), new[] { typeof(Network_Player) })]
    private static void CreatePlayerJoinTextPostfix(Network_Player p_player)
    {
        if (Plugin.Settings == null || !Plugin.Settings.HudSettings.Enabled)
        {
            return;
        }

        CrewStatusHudController.NotifyRemotePlayerJoined(p_player);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Network_Player), nameof(Network_Player.OnPlayerCreated), new[] { typeof(Raft_Network), typeof(Network_UserId), typeof(RGD_Settings_Character) })]
    private static void OnPlayerCreatedPostfix(Network_Player __instance)
    {
        if (__instance == null || Plugin.Settings == null || !Plugin.Settings.HudSettings.Enabled)
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdatePlayer(__instance);
        CrewStatusHudController.SyncSinglePlayerVanillaNameTag(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Network_Player), "OnDestroy")]
    private static void NetworkPlayerOnDestroyPostfix(Network_Player __instance)
    {
        if (__instance == null)
        {
            return;
        }

        int entityId = Plugin.Registry.UnregisterByEntityId(__instance.GetInstanceID());
        if (entityId != 0)
        {
            CrewStatusHudController.NotifyPlayerUnregistered(entityId);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Network_Player), nameof(Network_Player.SetNameTagVisibility), new[] { typeof(bool) })]
    private static void SetNameTagVisibilityPostfix(Network_Player __instance)
    {
        if (__instance == null || __instance.IsLocalPlayer)
        {
            return;
        }

        CrewStatusHudController.SyncSinglePlayerVanillaNameTag(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GeneralSettingsBox), "ApplyNameTagSettingToGame")]
    private static void ApplyNameTagSettingToGamePostfix()
    {
        CrewStatusHudController.SyncAllVanillaNameTags();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Player), nameof(Player.OnRespawnComplete))]
    private static void OnRespawnCompletePostfix(Player __instance)
    {
        if (__instance == null)
        {
            return;
        }

        __instance.IsDead = false;

        Network_Player? owner = __instance.GetComponent<Network_Player>();
        if (owner != null && owner.IsLocalPlayer)
        {
            CrewStatusHudController.NotifyLocalRespawnCompleted();
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Network_Entity), nameof(Network_Entity.Damage))]
    private static void NetworkEntityDamagePostfix(Network_Entity __instance, float damage)
    {
        if (__instance == null || damage <= 0f || __instance.entityType != EntityType.Player)
        {
            return;
        }

        if (Plugin.Settings == null || !Plugin.Settings.HudSettings.Enabled)
        {
            return;
        }

        Plugin.Registry.NotifyPlayerEntityDamaged(__instance, damage, UnityEngine.Time.unscaledTime);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    private static void OnSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            CrewStatusHudController.ResetSession();
        }
    }
}
