using System;
using System.Globalization;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using RaftSimplified.RaftQoL.Configuration;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.RaftQoL.Patches;

[HarmonyPatch]
internal static class ArmoredBlockDefensePatches
{
    private const string BarrelLootPluginGuid = "com.mo4tal.raft.barrel-loot-boost";
    private const string TurkishLocalizationPluginGuid = "com.mo4tal.raft.turkish-localization";
    private const string AttackSyncPrefix = "[RSG|1|ATTACK|";

    private static readonly AccessTools.FieldRef<ChatTextFieldController, Network_Player?> ChatLocalPlayerRef =
        AccessTools.FieldRefAccess<ChatTextFieldController, Network_Player?>("localPlayer");

    private static MethodInfo? _externalToastMethod;
    private static bool _externalToastLookupDone;

    [HarmonyPatch(typeof(Block), nameof(Block.Damage), new[] { typeof(int) })]
    [HarmonyPrefix]
    private static bool BlockDamagePrefix(Block __instance, ref int damage)
    {
        try
        {
            if ((object?)__instance == null || damage <= 0)
            {
                return true;
            }

            ArmoredDefenseOptions opts = Plugin.Settings.GetDefenseOptions();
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
                // Kesirli hasar bir sonraki vuruşa devredildi; bu tikte can azalmaz.
                return false;
            }

            damage = mitigated;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Zırhlı blok hasar azaltma sırasında hata: {ex}");
            return true;
        }
    }

    [HarmonyPatch(typeof(Block), nameof(Block.Repair), new[] { typeof(int) })]
    [HarmonyPostfix]
    private static void BlockRepairPostfix(Block __instance)
    {
        if ((object?)__instance != null)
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

            ArmoredDefenseOptions opts = Plugin.Settings.GetDefenseOptions();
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
            Plugin.Log.LogDebug($"Saldırı uyarısı gönderilemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.Low)]
    private static bool StandaloneAttackSyncFallbackPrefix(string text, bool __runOriginal)
    {
        try
        {
            if (string.IsNullOrEmpty(text) || text[0] != '[')
            {
                return true;
            }

            if (!text.StartsWith(AttackSyncPrefix, StringComparison.Ordinal))
            {
                return true;
            }

            // Aktif BarrelLootBoost [RSG|1|ATTACK|...] paketini zaten işleyip __runOriginal = false yaptıysa çift yazdırma!
            // BarrelLootBoost kurulu değilse veya Enabled=false durumundaysa (__runOriginal == true) burada devral.
            if (!__runOriginal)
            {
                return false;
            }

            string trimmed = text.Trim();
            if (!trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                return false;
            }

            string[] parts = trimmed.Substring(1, trimmed.Length - 2).Split('|');
            if (parts.Length >= 9 &&
                int.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int armoredFlag) &&
                int.TryParse(parts[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hpPct))
            {
                string armorTag = (parts.Length >= 10 && !string.IsNullOrWhiteSpace(parts[9]))
                    ? parts[9].Trim().Replace("Zirh", "Zırh", StringComparison.Ordinal)
                    : string.Format(CultureInfo.InvariantCulture, "{0:0.#}x Zırh", Plugin.Settings.ArmoredEffectiveHealthMultiplier.Value);

                string toastTitle = armoredFlag != 0
                    ? $"Güçlendirilmiş Zemin Dayanıyor ({armorTag})"
                    : "Sal Temeline Saldırı Başladı";
                string toastBody = armoredFlag != 0
                    ? $"Köpekbalığı zırhlı bloğu ısırıyor • Blok Canı: %{hpPct}"
                    : $"Köpekbalığı sal kenarına saldırıyor • Blok Canı: %{hpPct}";

                bool pushedToast = TryPushExternalToast(
                    categoryTag: "SAL SAVUNMA UYARISI",
                    title: toastTitle,
                    body: toastBody,
                    accentHex: armoredFlag != 0 ? "#D9944A" : "#C95B44",
                    iconKind: 2,
                    durationSeconds: 5.0f,
                    coalesceKey: "shark-raft-attack");

                if (!pushedToast || Plugin.Settings.MirrorAttackAlertsToChat.Value)
                {
                    string msg = armoredFlag != 0
                        ? $"<color=#E6A85C>[Sal Savunma]</color> Köpekbalığı güçlendirilmiş zemine saldırıyor! ({armorTag} Aktif | Can: %{hpPct})"
                        : $"<color=#E07A68>[Sal Savunma]</color> Dikkat: Köpekbalığı sal temelini ısırıyor! (Can: %{hpPct})";
                    SendLocalChat(msg);
                }

                return false;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Bağımsız saldırı senkronu hatası: {ex.Message}");
        }

        return false;
    }

    private static void BroadcastAttackAlert(bool isArmored, int hpPercent, float mult)
    {
        ChatManager? chat = ComponentManager<ChatManager>.Value;
        Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
        if (chat == null || chat.network == null || localPlayer == null)
        {
            return;
        }

        // Ağ teli formatı geriye dönük uyumluluk için her zaman kompakt ASCII kalır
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

        ChatTextFieldController controller = chat.chatFieldController;
        if (ChatLocalPlayerRef(controller) == null)
        {
            Network_Player? resolved = ComponentManager<Network_Player>.Value ?? chat.network?.GetLocalPlayer();
            if (resolved == null)
            {
                return;
            }

            ChatLocalPlayerRef(controller) = resolved;
        }

        bool supportsUnicode = DetectChatTurkishUnicodeSupport(controller);
        controller.CreateLocalChatMessage(AsciiText.FormatForDisplay(message, supportsUnicode));
    }

    internal static bool DetectChatTurkishUnicodeSupport(ChatTextFieldController? controller)
    {
        if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(TurkishLocalizationPluginGuid))
        {
            return true;
        }

        Text? inputText = controller != null && controller.chatInputField != null
            ? controller.chatInputField.textComponent
            : null;
        Font? font = inputText != null ? inputText.font : null;
        if (font == null)
        {
            return false;
        }

        if (font.dynamic)
        {
            return true;
        }

        return font.HasCharacter('ş') &&
               font.HasCharacter('ğ') &&
               font.HasCharacter('ı') &&
               font.HasCharacter('İ');
    }

    private static bool TryPushExternalToast(
        string categoryTag,
        string title,
        string body,
        string accentHex,
        int iconKind,
        float durationSeconds,
        string coalesceKey)
    {
        try
        {
            if (!_externalToastLookupDone)
            {
                _externalToastLookupDone = true;
                Type? uiType = AccessTools.TypeByName("RaftSimplified.BarrelLootBoost.Runtime.BarrelStatusUiController");
                _externalToastMethod = uiType?.GetMethod("EnqueueExternalToast", BindingFlags.Public | BindingFlags.Static);
            }

            if (_externalToastMethod == null)
            {
                return false;
            }

            _externalToastMethod.Invoke(null, new object[]
            {
                categoryTag,
                title,
                body,
                accentHex,
                iconKind,
                durationSeconds,
                coalesceKey,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
