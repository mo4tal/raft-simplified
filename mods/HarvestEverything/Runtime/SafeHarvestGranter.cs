using System;
using System.Collections.Generic;
using RaftSimplified.HarvestEverything.Core;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// ItemManager.GetItemByName'in her çağrıda yaptığı 584 elemanlı LINQ taramasını O(1) sözlükle önbelleğe alır
/// ve boş envanter slotlarının StackSize sınırını aşmaması için yığın-parçalı (chunked) ekleme yapar.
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

    public static int GrantItemsChunked(PlayerInventory? inventory, IReadOnlyList<HarvestYieldEntry>? entries)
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
                if (chunkAmount > 0)
                {
                    inventory.AddItem(baseItem.UniqueName, chunkAmount);
                    totalGranted += chunkAmount;
                }
            }
        }

        return totalGranted;
    }
}
