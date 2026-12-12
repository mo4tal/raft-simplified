using System;
using System.Collections.Generic;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class SafeInventoryGranter
{
    public static int GrantItemChunked(PlayerInventory inventory, Item_Base baseItem, int totalAmount)
    {
        if (inventory == null || baseItem == null || totalAmount <= 0)
        {
            return 0;
        }

        bool isStackable = baseItem.settings_Inventory != null && baseItem.settings_Inventory.Stackable;
        int effectiveAmount;
        int maxChunkSize;

        if (isStackable)
        {
            effectiveAmount = totalAmount;
            maxChunkSize = baseItem.settings_Inventory != null
                ? Math.Max(1, baseItem.settings_Inventory.StackSize)
                : 1;
        }
        else
        {
            effectiveAmount = Plugin.Settings.MultiplyNonStackableItems.Value
                ? totalAmount
                : Math.Min(totalAmount, 1);
            maxChunkSize = 1;
        }

        IReadOnlyList<int> chunks = BarrelLootEngine.SplitIntoStackChunks(effectiveAmount, maxChunkSize);
        for (int i = 0; i < chunks.Count; i++)
        {
            inventory.AddItem(baseItem.UniqueName, chunks[i]);
        }

        return effectiveAmount;
    }
}
