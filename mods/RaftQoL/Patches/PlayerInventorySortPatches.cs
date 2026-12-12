using System;
using HarmonyLib;
using RaftSimplified.RaftQoL.Configuration;
using RaftSimplified.RaftQoL.Runtime;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Patches;

[HarmonyPatch]
internal static class PlayerInventorySortPatches
{
    [HarmonyPatch(typeof(PlayerInventory), "Start")]
    [HarmonyPostfix]
    private static void PlayerInventoryStartPostfix(PlayerInventory __instance)
    {
        try
        {
            PlayerInventorySorterRuntime.EnsureSortButtonAttached(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"PlayerInventory.Start Sort butonu eklenemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.Show))]
    [HarmonyPostfix]
    private static void InventoryShowPostfix(Inventory __instance)
    {
        try
        {
            if (__instance is PlayerInventory playerInventory)
            {
                PlayerInventorySorterRuntime.OnInventoryOpenedOrResized(playerInventory);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"PlayerInventory.Show Sort butonu kontrol hatasi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(CanvasHelper), nameof(CanvasHelper.OpenMenu), new[] { typeof(MenuType), typeof(bool) })]
    [HarmonyPostfix]
    private static void CanvasHelperOpenMenuPostfix(MenuType menuType, bool __result)
    {
        try
        {
            if (__result && menuType == MenuType.Inventory)
            {
                PlayerInventory? playerInventory = ComponentManager<PlayerInventory>.Value;
                if (playerInventory != null)
                {
                    PlayerInventorySorterRuntime.OnInventoryOpenedOrResized(playerInventory);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"CanvasHelper.OpenMenu Sort butonu hizalama hatasi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.SetBackpackActiveSlots), new[] { typeof(int) })]
    [HarmonyPostfix]
    private static void SetBackpackActiveSlotsPostfix(PlayerInventory __instance)
    {
        try
        {
            PlayerInventorySorterRuntime.OnInventoryOpenedOrResized(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"SetBackpackActiveSlots Sort butonu kontrol hatasi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), "Update")]
    [HarmonyPostfix]
    private static void PlayerInventoryUpdatePostfix(PlayerInventory __instance)
    {
        try
        {
            if ((object?)__instance == null || Plugin.Settings == null)
            {
                return;
            }

            PlayerInventorySorterRuntime.SyncLayoutIfScreenOrPanelChanged(__instance);

            CachedSortRuntimeOptions sortOpts = Plugin.Settings.SortRuntimeOptions;
            if (!sortOpts.Enabled ||
                !sortOpts.EnableSortButton ||
                sortOpts.SortHotkey == KeyCode.None ||
                CanvasHelper.ActiveMenu != MenuType.Inventory ||
                ChatTextFieldController.IsChatWindowSelected ||
                KeybindInterface.AssigningKey ||
                PlayerInventorySorterRuntime.IsUiOverlayBlockingSort())
            {
                return;
            }

            if (Input.GetKeyDown(sortOpts.SortHotkey))
            {
                PlayerInventorySorterRuntime.ExecuteSafePlayerSort(__instance);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Envanter siralama kisayol kontrol hatasi: {ex.Message}");
        }
    }
}
