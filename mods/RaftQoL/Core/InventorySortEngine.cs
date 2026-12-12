using System;
using System.Collections.Generic;

namespace RaftSimplified.RaftQoL.Core;

public enum InventorySortCategory
{
    Resource = 0,
    FoodAndConsumable = 1,
    ToolAndWeapon = 2,
    Ammunition = 3,
    PlaceableAndBlock = 4,
    BlueprintAndSpecial = 5,
}

public sealed class SortableItemPayload
{
    public int UniqueIndex { get; }
    public string UniqueName { get; }
    public string DisplayName { get; }
    public InventorySortCategory Category { get; }
    public int Amount { get; }
    public int MaxStackSize { get; }
    public int Uses { get; }
    public int BaseMaxUses { get; }
    public string ExclusiveString { get; }
    public object? OriginalTag { get; }

    public bool CanMergeStacks =>
        MaxStackSize > 1 &&
        BaseMaxUses <= 1 &&
        string.IsNullOrEmpty(ExclusiveString);

    public long TotalUsesValue =>
        BaseMaxUses <= 1
            ? Amount
            : (long)Uses + (long)Math.Max(0, Amount - 1) * BaseMaxUses;

    public SortableItemPayload(
        int uniqueIndex,
        string uniqueName,
        string? displayName,
        InventorySortCategory category,
        int amount,
        int maxStackSize,
        int uses = 1,
        int baseMaxUses = 1,
        string? exclusiveString = null,
        object? originalTag = null)
    {
        UniqueIndex = uniqueIndex;
        UniqueName = uniqueName ?? throw new ArgumentNullException(nameof(uniqueName));
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? UniqueName : displayName!;
        Category = category;
        Amount = Math.Max(0, amount);
        MaxStackSize = Math.Max(1, maxStackSize);
        BaseMaxUses = Math.Max(1, baseMaxUses);
        Uses = Math.Clamp(uses, 0, BaseMaxUses);
        ExclusiveString = exclusiveString ?? string.Empty;
        OriginalTag = originalTag;
    }

    public SortableItemPayload WithAmount(int newAmount)
    {
        return new SortableItemPayload(
            UniqueIndex,
            UniqueName,
            DisplayName,
            Category,
            newAmount,
            MaxStackSize,
            uses: BaseMaxUses,
            baseMaxUses: BaseMaxUses,
            exclusiveString: ExclusiveString,
            originalTag: OriginalTag);
    }
}

public sealed class SortableSlotSnapshot
{
    public int SlotIndex { get; }
    public bool IsHotbar { get; }
    public bool IsActiveSlot { get; }
    public SortableItemPayload? Item { get; }

    public SortableSlotSnapshot(
        int slotIndex,
        bool isHotbar,
        bool isActiveSlot,
        SortableItemPayload? item)
    {
        SlotIndex = slotIndex;
        IsHotbar = isHotbar;
        IsActiveSlot = isActiveSlot;
        Item = (item != null && item.Amount > 0) ? item : null;
    }
}

public sealed class InventorySortPlan
{
    public bool Succeeded { get; }
    public bool ChangedAnySlot { get; }
    public string FailureReason { get; }
    public IReadOnlyDictionary<int, SortableItemPayload?> UpdatedSlotsByIndex { get; }
    public int MergedStackCount { get; }
    public int SortedItemSlotCount { get; }

    public InventorySortPlan(
        bool succeeded,
        bool changedAnySlot,
        string failureReason,
        IReadOnlyDictionary<int, SortableItemPayload?> updatedSlotsByIndex,
        int mergedStackCount = 0,
        int sortedItemSlotCount = 0)
    {
        Succeeded = succeeded;
        ChangedAnySlot = changedAnySlot;
        FailureReason = failureReason ?? string.Empty;
        UpdatedSlotsByIndex = updatedSlotsByIndex ?? new Dictionary<int, SortableItemPayload?>();
        MergedStackCount = mergedStackCount;
        SortedItemSlotCount = sortedItemSlotCount;
    }
}

/// <summary>
/// Oyuncu envanterini ekipman slotlarina (zirh, sirt cantasi, palet) ve hotbar arac sirasina
/// zarar vermeden, sifir esya kaybi matematiksel garantisiyle birlestirip siralayan motor.
/// </summary>
public static class InventorySortEngine
{
    public static InventorySortPlan ComputePlayerInventorySortPlan(
        IReadOnlyList<SortableSlotSnapshot>? allSlots,
        bool includeHotbarInFullSort = false,
        bool topUpExistingHotbarStacks = true)
    {
        if (allSlots == null || allSlots.Count == 0)
        {
            return new InventorySortPlan(true, false, string.Empty, new Dictionary<int, SortableItemPayload?>());
        }

        // 1) Baslangic kutle/dayaniklilik korunum muhasebesi (tum aktif slotlar uzerinden)
        Dictionary<int, long> expectedAmounts = MeasureTotalAmounts(allSlots);
        Dictionary<int, long> expectedUses = MeasureTotalUses(allSlots);

        var hotbarSlots = new List<SortableSlotSnapshot>();
        var sortableStorageSlots = new List<SortableSlotSnapshot>();

        for (int i = 0; i < allSlots.Count; i++)
        {
            SortableSlotSnapshot snap = allSlots[i];
            if (!snap.IsActiveSlot)
            {
                // Pasif sirt cantasi slotlarina asla dokunma!
                continue;
            }

            if (snap.IsHotbar && !includeHotbarInFullSort)
            {
                hotbarSlots.Add(snap);
            }
            else
            {
                sortableStorageSlots.Add(snap);
            }
        }

        if (sortableStorageSlots.Count == 0)
        {
            return new InventorySortPlan(true, false, string.Empty, new Dictionary<int, SortableItemPayload?>());
        }

        // 2) Toplanabilir yiginlar vs tekil/dayaniklilikli/isimli ornekler
        var aggregatedCounts = new Dictionary<int, (SortableItemPayload Template, int TotalAmount)>();
        var individualInstances = new List<SortableItemPayload>();
        int initialStackFragments = 0;

        for (int i = 0; i < sortableStorageSlots.Count; i++)
        {
            SortableItemPayload? item = sortableStorageSlots[i].Item;
            if (item == null || item.Amount <= 0)
            {
                continue;
            }

            if (item.CanMergeStacks && item.Amount <= item.MaxStackSize)
            {
                initialStackFragments++;
                if (aggregatedCounts.TryGetValue(item.UniqueIndex, out var existing))
                {
                    int maxStack = Math.Max(existing.Template.MaxStackSize, item.MaxStackSize);
                    SortableItemPayload tpl = existing.Template.MaxStackSize >= maxStack
                        ? existing.Template
                        : item;
                    aggregatedCounts[item.UniqueIndex] = (tpl, existing.TotalAmount + item.Amount);
                }
                else
                {
                    aggregatedCounts[item.UniqueIndex] = (item, item.Amount);
                }
            }
            else
            {
                // Coklu kullanimli (su sisesi, pil, mizrak), ismi olan hayvan veya asiri yiginlar birebir korunur
                individualInstances.Add(item);
            }
        }

        var updatedMap = new Dictionary<int, SortableItemPayload?>(hotbarSlots.Count + sortableStorageSlots.Count);

        // 3) Opsiyonel: Hotbar'daki yarim istiflenebilir yiginlari (yerini hic degistirmeden!) tamamla
        if (!includeHotbarInFullSort)
        {
            for (int i = 0; i < hotbarSlots.Count; i++)
            {
                SortableSlotSnapshot hSlot = hotbarSlots[i];
                SortableItemPayload? hItem = hSlot.Item;

                if (topUpExistingHotbarStacks &&
                    hItem != null &&
                    hItem.CanMergeStacks &&
                    hItem.Amount < hItem.MaxStackSize &&
                    aggregatedCounts.TryGetValue(hItem.UniqueIndex, out var poolEntry) &&
                    poolEntry.TotalAmount > 0)
                {
                    int space = hItem.MaxStackSize - hItem.Amount;
                    int transfer = Math.Min(space, poolEntry.TotalAmount);
                    if (transfer > 0)
                    {
                        updatedMap[hSlot.SlotIndex] = hItem.WithAmount(hItem.Amount + transfer);
                        int remaining = poolEntry.TotalAmount - transfer;
                        if (remaining > 0)
                        {
                            aggregatedCounts[hItem.UniqueIndex] = (poolEntry.Template, remaining);
                        }
                        else
                        {
                            aggregatedCounts.Remove(hItem.UniqueIndex);
                        }

                        continue;
                    }
                }

                updatedMap[hSlot.SlotIndex] = hItem;
            }
        }

        // 4) Tum istiflenebilirleri temiz yiginlara bol ve tekil esyalarla birlikte deterministik sirala
        var packedItems = new List<SortableItemPayload>(sortableStorageSlots.Count);
        int postMergeStackSlots = 0;

        foreach (var kv in aggregatedCounts.Values)
        {
            if (kv.TotalAmount <= 0)
            {
                continue;
            }

            int stackLimit = Math.Max(1, kv.Template.MaxStackSize);
            int fullStacks = kv.TotalAmount / stackLimit;
            int rem = kv.TotalAmount % stackLimit;

            for (int s = 0; s < fullStacks; s++)
            {
                packedItems.Add(kv.Template.WithAmount(stackLimit));
                postMergeStackSlots++;
            }

            if (rem > 0)
            {
                packedItems.Add(kv.Template.WithAmount(rem));
                postMergeStackSlots++;
            }
        }

        packedItems.AddRange(individualInstances);
        packedItems.Sort(CompareSortablePayloads);
        List<SortableItemPayload> sortedItems = packedItems;

        // 5) Kapasite guvenligi: Cikti asla mevcut aktif yuva sayisini asamaz
        if (sortedItems.Count > sortableStorageSlots.Count)
        {
            return new InventorySortPlan(
                succeeded: false,
                changedAnySlot: false,
                failureReason: "Aktif envanter yuvasi sayisi siralanmis yiginlar icin yetersiz; guvenlik icin islem iptal edildi.",
                updatedSlotsByIndex: new Dictionary<int, SortableItemPayload?>());
        }

        for (int i = 0; i < sortableStorageSlots.Count; i++)
        {
            int slotIdx = sortableStorageSlots[i].SlotIndex;
            updatedMap[slotIdx] = i < sortedItems.Count ? sortedItems[i] : null;
        }

        // 6) Kesin kutle ve dayaniklilik korunum dogrulamasi (1 adet bile fark varsa uygulanmaz!)
        var simulatedAfter = new List<SortableSlotSnapshot>(allSlots.Count);
        for (int i = 0; i < allSlots.Count; i++)
        {
            SortableSlotSnapshot before = allSlots[i];
            if (updatedMap.TryGetValue(before.SlotIndex, out SortableItemPayload? newPayload))
            {
                simulatedAfter.Add(new SortableSlotSnapshot(before.SlotIndex, before.IsHotbar, before.IsActiveSlot, newPayload));
            }
            else
            {
                simulatedAfter.Add(before);
            }
        }

        Dictionary<int, long> afterAmounts = MeasureTotalAmounts(simulatedAfter);
        Dictionary<int, long> afterUses = MeasureTotalUses(simulatedAfter);

        if (!DictionariesEqual(expectedAmounts, afterAmounts) ||
            !DictionariesEqual(expectedUses, afterUses))
        {
            return new InventorySortPlan(
                succeeded: false,
                changedAnySlot: false,
                failureReason: "Esya korunum dogrulamasi eslesmedi; envantere dokunulmadi.",
                updatedSlotsByIndex: new Dictionary<int, SortableItemPayload?>());
        }

        bool changed = HasAnyVisualChange(allSlots, updatedMap);
        int mergedStacks = Math.Max(0, initialStackFragments - postMergeStackSlots);

        return new InventorySortPlan(
            succeeded: true,
            changedAnySlot: changed,
            failureReason: string.Empty,
            updatedSlotsByIndex: updatedMap,
            mergedStackCount: mergedStacks,
            sortedItemSlotCount: sortedItems.Count);
    }

    private static Dictionary<int, long> MeasureTotalAmounts(IReadOnlyList<SortableSlotSnapshot> slots)
    {
        var totals = new Dictionary<int, long>();
        for (int i = 0; i < slots.Count; i++)
        {
            SortableItemPayload? item = slots[i].Item;
            if (item == null || item.Amount <= 0)
            {
                continue;
            }

            totals.TryGetValue(item.UniqueIndex, out long current);
            totals[item.UniqueIndex] = current + item.Amount;
        }

        return totals;
    }

    private static Dictionary<int, long> MeasureTotalUses(IReadOnlyList<SortableSlotSnapshot> slots)
    {
        var totals = new Dictionary<int, long>();
        for (int i = 0; i < slots.Count; i++)
        {
            SortableItemPayload? item = slots[i].Item;
            if (item == null || item.Amount <= 0)
            {
                continue;
            }

            totals.TryGetValue(item.UniqueIndex, out long current);
            totals[item.UniqueIndex] = current + item.TotalUsesValue;
        }

        return totals;
    }

    private static bool DictionariesEqual(Dictionary<int, long> a, Dictionary<int, long> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        foreach (KeyValuePair<int, long> kv in a)
        {
            if (!b.TryGetValue(kv.Key, out long other) || other != kv.Value)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAnyVisualChange(
        IReadOnlyList<SortableSlotSnapshot> beforeSlots,
        Dictionary<int, SortableItemPayload?> updatedMap)
    {
        for (int i = 0; i < beforeSlots.Count; i++)
        {
            SortableSlotSnapshot before = beforeSlots[i];
            if (!updatedMap.TryGetValue(before.SlotIndex, out SortableItemPayload? afterItem))
            {
                continue;
            }

            SortableItemPayload? beforeItem = before.Item;
            if (beforeItem == null && afterItem == null)
            {
                continue;
            }

            if (beforeItem == null || afterItem == null)
            {
                return true;
            }

            if (beforeItem.UniqueIndex != afterItem.UniqueIndex ||
                beforeItem.Amount != afterItem.Amount ||
                beforeItem.Uses != afterItem.Uses ||
                !string.Equals(beforeItem.ExclusiveString, afterItem.ExclusiveString, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static int CompareSortablePayloads(SortableItemPayload a, SortableItemPayload b)
    {
        if (ReferenceEquals(a, b))
        {
            return 0;
        }

        int catCmp = ((int)a.Category).CompareTo((int)b.Category);
        if (catCmp != 0)
        {
            return catCmp;
        }

        int nameCmp = StringComparer.OrdinalIgnoreCase.Compare(a.DisplayName, b.DisplayName);
        if (nameCmp != 0)
        {
            return nameCmp;
        }

        int idxCmp = a.UniqueIndex.CompareTo(b.UniqueIndex);
        if (idxCmp != 0)
        {
            return idxCmp;
        }

        int amtCmp = b.Amount.CompareTo(a.Amount);
        if (amtCmp != 0)
        {
            return amtCmp;
        }

        int usesCmp = b.Uses.CompareTo(a.Uses);
        if (usesCmp != 0)
        {
            return usesCmp;
        }

        return StringComparer.Ordinal.Compare(a.ExclusiveString, b.ExclusiveString);
    }
}
