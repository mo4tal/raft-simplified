using System;
using System.Collections.Generic;
using RaftSimplified.HarvestEverything.Core;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// ItemManager.GetItemByName'in her çağrıda yaptığı 584 elemanlı LINQ taramasını O(1) sözlükle önbelleğe alır,
/// boş envanter slotlarının StackSize sınırını aşmaması için yığın-parçalı (chunked) ekleme yapar ve
/// envanter doluyken taşan eşyaları vanilla Raft ile aynı biçimde oyuncunun önüne güvenle düşürür.
/// </summary>
internal static class SafeHarvestGranter
{
    private static readonly Dictionary<string, Item_Base> ItemCache = new(StringComparer.Ordinal);
    private static readonly HashSet<string> MissingItemWarnings = new(StringComparer.Ordinal);

    public static void ClearCache()
    {
        ItemCache.Clear();
    }

    public static Item_Base? ResolveItem(string uniqueName)
    {
        if (string.IsNullOrEmpty(uniqueName))
        {
            return null;
        }

        if (ItemCache.TryGetValue(uniqueName, out Item_Base? cached) && cached != null)
        {
            return cached;
        }

        Item_Base? resolved = ItemManager.GetItemByName(uniqueName);
        if (resolved != null)
        {
            ItemCache[uniqueName] = resolved;
        }
        else if (MissingItemWarnings.Add(uniqueName))
        {
            Plugin.Log.LogDebug($"Eşya bulunamadı ve atlandı: '{uniqueName}'.");
        }

        return resolved;
    }

    public static int GrantItemsChunked(PlayerInventory? inventory, IReadOnlyList<HarvestYieldEntry>? entries) =>
        GrantItemsChunked(inventory, entries, localPlayer: null);

    public static int GrantItemsChunked(
        PlayerInventory? inventory,
        IReadOnlyList<HarvestYieldEntry>? entries,
        Network_Player? localPlayer)
    {
        if (inventory == null || entries == null || entries.Count == 0)
        {
            return 0;
        }

        int totalGranted = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            HarvestYieldEntry entry = entries[i];
            if (entry.Amount <= 0 || string.IsNullOrEmpty(entry.ItemUniqueName))
            {
                continue;
            }

            Item_Base? baseItem = ResolveItem(entry.ItemUniqueName);
            if (baseItem == null)
            {
                continue;
            }

            int maxStackSize = (baseItem.settings_Inventory != null && baseItem.settings_Inventory.Stackable)
                ? Math.Max(1, baseItem.settings_Inventory.StackSize)
                : 1;

            IReadOnlyList<int> chunks = HarvestYieldCalculator.SplitIntoStackChunks(entry.Amount, maxStackSize);
            for (int c = 0; c < chunks.Count; c++)
            {
                int chunkAmount = chunks[c];
                if (chunkAmount <= 0)
                {
                    continue;
                }

                // Vanilla Inventory.AddItem: localPlayerInventory == this iken dolunca otomatik DropItem çağırır ve 0 döner.
                // Sahne geçişi sonrası localPlayerInventory eşleşmezse leftover > 0 döner; bu durumda eşyanın kaybolmaması
                // için doğrudan vanilla PlayerInventory.DropItem / Helper.DropItem ile oyuncunun önüne düşürürüz.
                int leftover = inventory.AddItem(baseItem.UniqueName, chunkAmount);
                if (leftover > 0)
                {
                    DropOverflowItemSafely(inventory, localPlayer, baseItem, leftover);
                }

                totalGranted += chunkAmount;
            }
        }

        return totalGranted;
    }

    private static void DropOverflowItemSafely(
        PlayerInventory inventory,
        Network_Player? localPlayer,
        Item_Base baseItem,
        int amount)
    {
        try
        {
            if (inventory.hotbar != null && inventory.hotbar.playerNetwork != null)
            {
                inventory.DropItem(baseItem, amount);
                return;
            }

            Network_Player? player = localPlayer ?? ComponentManager<Network_Player>.Value;
            if (player != null)
            {
                Vector3 dropPos = player.transform.position;
                Vector3 dropDir = player.CameraTransform != null ? player.CameraTransform.forward : player.transform.forward;
                bool onRaft = player.PersonController != null && player.PersonController.HasRaftAsParent;
                Helper.DropItem(new ItemInstance(baseItem, amount, baseItem.MaxUses), dropPos, dropDir, onRaft);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Envanter taşma eşyası düşürülürken uyarı ({baseItem.UniqueName}x{amount}): {ex.Message}");
        }
    }
}
