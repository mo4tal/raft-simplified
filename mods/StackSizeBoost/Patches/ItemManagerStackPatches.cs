using System;
using System.Collections;
using HarmonyLib;
using RaftSimplified.StackSizeBoost.Core;
using RaftSimplified.StackSizeBoost.Runtime;

namespace RaftSimplified.StackSizeBoost.Patches;

[HarmonyPatch]
internal static class ItemManagerStackPatches
{
    [HarmonyPatch(typeof(ItemManager), "LoadAllItems")]
    [HarmonyPostfix]
    private static void LoadAllItemsPostfix()
    {
        try
        {
            if (ItemManager.ItemsLoaded)
            {
                StackSizeApplier.EnsureApplied();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"LoadAllItems sonrası stack limiti uygulanırken hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.Initialize))]
    [HarmonyPostfix]
    private static void InitializePostfix()
    {
        try
        {
            if (ItemManager.ItemsLoaded)
            {
                StackSizeApplier.EnsureApplied();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"ItemManager.Initialize sonrası stack limiti uygulanırken hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.PreloadAllItems))]
    [HarmonyPostfix]
    private static void PreloadAllItemsPostfix(ref IEnumerator __result)
    {
        if (__result == null)
        {
            return;
        }

        __result = WrapPreload(__result);
    }

    private static IEnumerator WrapPreload(IEnumerator inner)
    {
        while (inner.MoveNext())
        {
            yield return inner.Current;
        }

        try
        {
            StackSizeApplier.EnsureApplied();
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"PreloadAllItems sonrası stack limiti uygulanırken hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(ItemInstance), MethodType.Constructor, new[] { typeof(Item_Base), typeof(int), typeof(int), typeof(string) })]
    [HarmonyPrefix]
    private static void ItemInstanceCtorPrefix()
    {
        if (!StackSizeApplier.IsApplied && ItemManager.ItemsLoaded)
        {
            try
            {
                StackSizeApplier.EnsureApplied();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"ItemInstance öncesi stack limiti uygulanırken hata: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(GameManager), "Awake")]
    [HarmonyPostfix]
    private static void GameManagerAwakePostfix()
    {
        try
        {
            if (ItemManager.ItemsLoaded)
            {
                StackSizeApplier.EnsureApplied();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"GameManager.Awake sonrası stack limiti uygulanırken hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(Slot), nameof(Slot.SetItem), new[] { typeof(ItemInstance) })]
    [HarmonyPostfix]
    private static void SlotSetItemPostfix(Slot __instance)
    {
        try
        {
            StackSizeApplier.SyncSlotInstance(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Slot.SetItem sonrası stack limiti senkronize edilirken hata: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.SendChatMessage), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool SendChatMessagePrefix(ChatManager __instance, string p_message, Network_UserId p_steamID)
    {
        try
        {
            if (!StackSizeEngine.TryParseChatCommand(p_message, out string subCommand))
            {
                return true;
            }

            Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? __instance.network?.GetLocalPlayer();
            if (localPlayer == null || p_steamID != localPlayer.steamID)
            {
                return true;
            }

            if (string.Equals(subCommand, "reload", StringComparison.OrdinalIgnoreCase))
            {
                StackSizeApplier.ReloadConfigAndNotify(__instance);
                return false;
            }

            if (string.Equals(subCommand, "help", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(subCommand, "yardim", StringComparison.OrdinalIgnoreCase))
            {
                StackSizeApplier.SendLocalHelpMessage(__instance);
                return false;
            }

            StackSizeApplier.SendLocalStatsMessage(__instance);
            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats işlenirken hata: {ex.Message}");
            return true;
        }
    }
}
