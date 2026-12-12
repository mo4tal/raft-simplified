using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class ItemResolver
{
    private static readonly object Sync = new();
    private static Dictionary<string, Item_Base>? _caseInsensitiveMap;
    private static int _cachedCount = -1;

    public static Item_Base? Resolve(string? itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return null;
        }

        string trimmed = itemName!.Trim();
        Item_Base? exact = ItemManager.GetItemByName(trimmed);
        if (exact != null)
        {
            return exact;
        }

        List<Item_Base>? all = ItemManager.GetAllItems();
        if (all == null || all.Count == 0)
        {
            return null;
        }

        lock (Sync)
        {
            if (_caseInsensitiveMap == null || _cachedCount != all.Count)
            {
                var built = new Dictionary<string, Item_Base>(all.Count, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < all.Count; i++)
                {
                    Item_Base candidate = all[i];
                    if (candidate != null && !string.IsNullOrEmpty(candidate.UniqueName))
                    {
                        built[candidate.UniqueName] = candidate;
                    }
                }

                _caseInsensitiveMap = built;
                _cachedCount = all.Count;
            }

            return _caseInsensitiveMap.TryGetValue(trimmed, out Item_Base? resolved) ? resolved : null;
        }
    }
}
