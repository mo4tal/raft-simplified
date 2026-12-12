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
                PlayerInventorySorterRuntime.EnsureSortButtonAttached(playerInventory);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"PlayerInventory.Show Sort butonu kontrol hatasi: {ex.Message}");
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

            CachedSortRuntimeOptions sortOpts = Plugin.Settings.SortRuntimeOptions;
            if (!sortOpts.Enabled ||
                !sortOpts.EnableSortButton ||
                sortOpts.SortHotkey == KeyCode.None ||
                CanvasHelper.ActiveMenu != MenuType.Inventory ||
                ChatTextFieldController.IsChatWindowSelected ||
                KeybindInterface.AssigningKey)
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
