using System;
using System.Globalization;
using BepInEx.Bootstrap;
using HarmonyLib;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Patches;

[HarmonyPatch]
internal static class ArmoredBlockDefensePatches
{
    private const string BarrelLootPluginGuid = "com.mo4tal.raft.barrel-loot-boost";
    private const string AttackSyncPrefix = "[RSG|1|ATTACK|";

    private static readonly AccessTools.FieldRef<ChatTextFieldController, Network_Player?> ChatLocalPlayerRef =
        AccessTools.FieldRefAccess<ChatTextFieldController, Network_Player?>("localPlayer");

    [HarmonyPatch(typeof(Block), nameof(Block.Damage), new[] { typeof(int) })]
    [HarmonyPrefix]
    private static bool BlockDamagePrefix(Block __instance, ref int damage)
    {
        try
        {
            if (__instance == null || damage <= 0)
            {
                return true;
            }

            ArmoredDefenseOptions opts = Plugin.Settings.BuildDefenseOptions();
            if (!opts.Enabled)
            {
                return true;
            }

            int uniqueIndex = __instance.buildableItem != null ? __instance.buildableItem.UniqueIndex : -1;
            int mitigated = Plugin.DefenseEngine.ComputeMitigatedDamage(
                blockInstanceId: __instance.GetInstanceID(),
                incomingDamage: damage,
                isReinforced: __instance.Reinforced,
                buildableUniqueIndex: uniqueIndex,
                options: opts);

            if (mitigated <= 0)
            {
                // Kesirli hasar bir sonraki vurusa devredildi; bu tikte can azalmaz.
                return false;
            }

            damage = mitigated;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Zirhli blok hasar azaltma sirasinda hata: {ex}");
            return true;
        }
    }

    [HarmonyPatch(typeof(Block), nameof(Block.Repair), new[] { typeof(int) })]
    [HarmonyPostfix]
    private static void BlockRepairPostfix(Block __instance)
    {
        if (__instance != null)
        {
            Plugin.DefenseEngine.ClearBlockState(__instance.GetInstanceID());
        }
    }

    [HarmonyPatch(typeof(AI_State_Attack_Block_Shark), nameof(AI_State_Attack_Block_Shark.InitiateAttackOnBlock), new[] { typeof(Block) })]
    [HarmonyPostfix]
    private static void InitiateAttackOnBlockPostfix(Block p_targetBlock)
    {
        try
        {
            if (!Raft_Network.IsHost ||
                p_targetBlock == null ||
                p_targetBlock is SharkBait ||
                !Plugin.Settings.Enabled.Value ||
                !Plugin.Settings.BroadcastGlobalAttackAlerts.Value)
            {
                return;
            }

            ArmoredDefenseOptions opts = Plugin.Settings.BuildDefenseOptions();
            if (!Plugin.DefenseEngine.TryAcquireAttackAlertSlot(Time.unscaledTime, opts.GlobalAlertCooldownSeconds))
            {
                return;
            }

            int uniqueIndex = p_targetBlock.buildableItem != null ? p_targetBlock.buildableItem.UniqueIndex : -1;
            bool isArmored = ArmoredDefenseEngine.IsArmoredOrFortifiedBlock(
                p_targetBlock.Reinforced,
                uniqueIndex,
                opts);
            int hpPct = Mathf.Clamp(Mathf.RoundToInt(p_targetBlock.NormalizedHealth * 100f), 0, 100);

            BroadcastAttackAlert(isArmored, hpPct, opts.EffectiveHealthMultiplier);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Saldiri uyarisi gonderilemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.Low)]
    private static bool StandaloneAttackSyncFallbackPrefix(string text)
    {
        try
        {
            if (string.IsNullOrEmpty(text) || !text.TrimStart().StartsWith(AttackSyncPrefix, StringComparison.Ordinal))
            {
                return true;
            }

            // BarrelLootBoost yukluyse [RSG|1|...] paketini hem HUD'a hem sohbete zaten isler; cift yazdirmayi onle.
            if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(BarrelLootPluginGuid))
            {
                return true;
            }

            string trimmed = text.Trim();
            if (!trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                return true;
            }

            string[] parts = trimmed.Substring(1, trimmed.Length - 2).Split('|');
            if (parts.Length >= 9 &&
                int.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int armoredFlag) &&
                int.TryParse(parts[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hpPct))
            {
                string msg = armoredFlag != 0
                    ? $"<color=#FF9E64>[Sal Savunma]</color> Kopekbaligi guclendirilmis zemine saldiriyor! (2x Zirh Aktif | Can: %{hpPct})"
                    : $"<color=#FF7A7A>[Sal Savunma]</color> Dikkat: Kopekbaligi sal temelini isiriyor! (Can: %{hpPct})";
                SendLocalChat(msg);
                return false;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Standalone saldiri senkronu hatasi: {ex.Message}");
        }

        return true;
    }

    private static void BroadcastAttackAlert(bool isArmored, int hpPercent, float mult)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
        if (chat == null || chat.network == null || localPlayer == null)
        {
            return;
        }

        string wire = string.Format(
            CultureInfo.InvariantCulture,
            "[RSG|1|ATTACK|0|0|0|0|{0}|{1}|{2:0.#}x Zirh]",
            isArmored ? 1 : 0,
            hpPercent,
            mult);

        chat.SendChatMessage(wire, localPlayer.steamID);
    }

    private static void SendLocalChat(string message)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        if (chat == null || chat.chatFieldController == null)
        {
            return;
        }

        if (ChatLocalPlayerRef(chat.chatFieldController) == null)
        {
            Network_Player? resolved = ComponentManager<Network_Player>.Value ?? chat.network?.GetLocalPlayer();
            if (resolved == null)
            {
                return;
            }

            ChatLocalPlayerRef(chat.chatFieldController) = resolved;
        }

        chat.chatFieldController.CreateLocalChatMessage(AsciiText.Sanitize(message));
    }
}
