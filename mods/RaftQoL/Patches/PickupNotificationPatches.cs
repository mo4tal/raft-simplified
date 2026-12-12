using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Patches;

[HarmonyPatch]
internal static class PickupNotificationPatches
{
    private static readonly AccessTools.FieldRef<InventoryPickup, List<InventoryPickupMenuItem>> ItemsListRef =
        AccessTools.FieldRefAccess<InventoryPickup, List<InventoryPickupMenuItem>>("items");

    private static readonly AccessTools.FieldRef<InventoryPickupMenuItem, CanvasGroup> CanvasGroupRef =
        AccessTools.FieldRefAccess<InventoryPickupMenuItem, CanvasGroup>("canvasGroup");

    [HarmonyPatch(typeof(InventoryPickup), nameof(InventoryPickup.ShowItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPrefix]
    private static bool ShowItemPrefix(
        InventoryPickup __instance,
        string uniqueItemName,
        int amount,
        out bool __state)
    {
        __state = false;

        try
        {
            if (__instance == null ||
                !Plugin.Settings.Enabled.Value ||
                !Plugin.Settings.MergePickupNotifications.Value ||
                string.IsNullOrEmpty(uniqueItemName) ||
                amount <= 0)
            {
                return true;
            }

            List<InventoryPickupMenuItem>? pool = ItemsListRef(__instance);
            if (pool == null || pool.Count == 0)
            {
                return true;
            }

            Item_Base? itemBase = ItemManager.GetItemByName(uniqueItemName);
            if (itemBase == null)
            {
                return true;
            }

            var snapshots = new List<ActivePickupRowSnapshot>(pool.Count);
            var lookup = new Dictionary<int, InventoryPickupMenuItem>(pool.Count);

            for (int i = 0; i < pool.Count; i++)
            {
                InventoryPickupMenuItem row = pool[i];
                if (row == null || row.gameObject == null)
                {
                    continue;
                }

                int rowId = row.GetInstanceID();
                lookup[rowId] = row;
                CanvasGroup? cg = CanvasGroupRef(row);
                float alpha = cg != null ? cg.alpha : (row.gameObject.activeInHierarchy ? 1f : 0f);
                snapshots.Add(new ActivePickupRowSnapshot(rowId, row.gameObject.activeInHierarchy, alpha, row.index));
            }

            PickupCoalesceDecision decision = Plugin.NotificationCoalescer.EvaluateIncoming(
                uniqueItemName,
                amount,
                snapshots,
                Plugin.Settings.MinMergeableNotificationAlpha.Value);

            if (decision.MergeIntoExistingRow &&
                lookup.TryGetValue(decision.TargetRowInstanceId, out InventoryPickupMenuItem? targetRow) &&
                targetRow != null)
            {
                targetRow.CancelInvoke("StartFade");
                targetRow.SetItem(itemBase, decision.MergedTotalAmount);
                return false;
            }

            __state = true;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Esya bildirimi birlestirilirken hata ({uniqueItemName}): {ex.Message}");
            return true;
        }
    }

    [HarmonyPatch(typeof(InventoryPickup), nameof(InventoryPickup.ShowItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPostfix]
    private static void ShowItemPostfix(
        InventoryPickup __instance,
        string uniqueItemName,
        int amount,
        bool __state)
    {
        if (!__state || __instance == null || string.IsNullOrEmpty(uniqueItemName) || amount <= 0)
        {
            return;
        }

        try
        {
            List<InventoryPickupMenuItem>? pool = ItemsListRef(__instance);
            if (pool == null)
            {
                return;
            }

            for (int i = 0; i < pool.Count; i++)
            {
                InventoryPickupMenuItem row = pool[i];
                if (row != null && row.gameObject != null && row.gameObject.activeInHierarchy && row.index == 0)
                {
                    Plugin.NotificationCoalescer.RegisterNewRow(row.GetInstanceID(), uniqueItemName, amount);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Yeni esya bildirimi kaydedilirken hata: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void OnSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            Plugin.NotificationCoalescer.Clear();
            Plugin.DefenseEngine.ResetAll();
        }
    }
}
