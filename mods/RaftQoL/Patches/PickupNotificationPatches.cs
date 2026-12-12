using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.RaftQoL.Core;
using RaftSimplified.RaftQoL.Runtime;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Patches;

[HarmonyPatch]
internal static class PickupNotificationPatches
{
    private static readonly AccessTools.FieldRef<InventoryPickup, List<InventoryPickupMenuItem>> ItemsListRef =
        AccessTools.FieldRefAccess<InventoryPickup, List<InventoryPickupMenuItem>>("items");

    private static readonly AccessTools.FieldRef<InventoryPickupMenuItem, CanvasGroup> CanvasGroupRef =
        AccessTools.FieldRefAccess<InventoryPickupMenuItem, CanvasGroup>("canvasGroup");

    // Her ShowItem çağrısında yeni List/Dictionary tahsis etmemek için yeniden kullanılan ana-iş-parçacığı tamponu
    private static readonly List<ActivePickupRowSnapshot> ReusableSnapshots = new(16);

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

            ReusableSnapshots.Clear();
            for (int i = 0; i < pool.Count; i++)
            {
                InventoryPickupMenuItem row = pool[i];
                if ((object?)row == null || row == null || row.gameObject == null)
                {
                    continue;
                }

                CanvasGroup? cg = CanvasGroupRef(row);
                bool isActive = row.gameObject.activeInHierarchy;
                float alpha = cg != null ? cg.alpha : (isActive ? 1f : 0f);
                ReusableSnapshots.Add(new ActivePickupRowSnapshot(row.GetInstanceID(), isActive, alpha, row.index));
            }

            PickupCoalesceDecision decision = Plugin.NotificationCoalescer.EvaluateIncoming(
                uniqueItemName,
                amount,
                ReusableSnapshots,
                Plugin.Settings.MinMergeableNotificationAlpha.Value);

            if (decision.MergeIntoExistingRow)
            {
                InventoryPickupMenuItem? targetRow = FindRowByInstanceId(pool, decision.TargetRowInstanceId);
                if (targetRow != null)
                {
                    targetRow.CancelInvoke("StartFade");
                    targetRow.SetItem(itemBase, decision.MergedTotalAmount);
                    return false;
                }
            }

            __state = true;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Eşya bildirimi birleştirilirken hata ({uniqueItemName}): {ex.Message}");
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
                if ((object?)row != null && row != null && row.gameObject != null && row.gameObject.activeInHierarchy && row.index == 0)
                {
                    Plugin.NotificationCoalescer.RegisterNewRow(row.GetInstanceID(), uniqueItemName, amount);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Yeni eşya bildirimi kaydedilirken hata: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void OnSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            ReusableSnapshots.Clear();
            Plugin.NotificationCoalescer.Clear();
            Plugin.DefenseEngine.ResetAll();
            PlayerInventorySorterRuntime.ResetSceneState();
        }
    }

    private static InventoryPickupMenuItem? FindRowByInstanceId(List<InventoryPickupMenuItem> pool, int targetInstanceId)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            InventoryPickupMenuItem row = pool[i];
            if ((object?)row != null && row != null && row.GetInstanceID() == targetInstanceId)
            {
                return row;
            }
        }

        return null;
    }
}
