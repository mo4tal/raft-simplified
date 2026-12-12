using System;
using System.Collections.Generic;

namespace RaftSimplified.RaftQoL.Core;

public readonly struct ActivePickupRowSnapshot
{
    public int RowInstanceId { get; }
    public bool IsActiveInHierarchy { get; }
    public float Alpha { get; }
    public int DisplayIndex { get; }

    public ActivePickupRowSnapshot(int rowInstanceId, bool isActiveInHierarchy, float alpha, int displayIndex)
    {
        RowInstanceId = rowInstanceId;
        IsActiveInHierarchy = isActiveInHierarchy;
        Alpha = alpha;
        DisplayIndex = displayIndex;
    }
}

public readonly struct PickupCoalesceDecision
{
    public bool MergeIntoExistingRow { get; }
    public int TargetRowInstanceId { get; }
    public int MergedTotalAmount { get; }

    public PickupCoalesceDecision(bool mergeIntoExistingRow, int targetRowInstanceId, int mergedTotalAmount)
    {
        MergeIntoExistingRow = mergeIntoExistingRow;
        TargetRowInstanceId = targetRowInstanceId;
        MergedTotalAmount = mergedTotalAmount;
    }
}

/// <summary>
/// Varil, toplama agi, kanca, agac kesme veya mod bonuslari sirasinda pes pese gelen
/// "+1, +1, +1" esya kazanma bildirimlerini ayni aktif vanilla satiri uzerinde tek
/// "+3" / "+8" olarak birlestiren saf durum makinesi.
/// </summary>
public sealed class PickupNotificationCoalescer
{
    private sealed class RowEntry
    {
        public string ItemName = string.Empty;
        public int AccumulatedAmount;
    }

    private readonly object _sync = new();
    private readonly Dictionary<int, RowEntry> _rows = new();

    public PickupCoalesceDecision EvaluateIncoming(
        string? uniqueItemName,
        int amount,
        IReadOnlyList<ActivePickupRowSnapshot>? currentPoolRows,
        float minMergeableAlpha = 0.08f)
    {
        if (string.IsNullOrWhiteSpace(uniqueItemName) || amount <= 0 || currentPoolRows == null || currentPoolRows.Count == 0)
        {
            return new PickupCoalesceDecision(false, 0, Math.Max(0, amount));
        }

        string cleanName = uniqueItemName!.Trim();

        lock (_sync)
        {
            int bestRowId = 0;
            int bestDisplayIndex = int.MaxValue;
            RowEntry? bestEntry = null;

            for (int i = 0; i < currentPoolRows.Count; i++)
            {
                ActivePickupRowSnapshot snap = currentPoolRows[i];
                if (!snap.IsActiveInHierarchy)
                {
                    _rows.Remove(snap.RowInstanceId);
                    continue;
                }

                if (snap.Alpha < minMergeableAlpha)
                {
                    continue;
                }

                if (_rows.TryGetValue(snap.RowInstanceId, out RowEntry? tracked) &&
                    tracked != null &&
                    string.Equals(tracked.ItemName, cleanName, StringComparison.OrdinalIgnoreCase))
                {
                    if (snap.DisplayIndex < bestDisplayIndex)
                    {
                        bestDisplayIndex = snap.DisplayIndex;
                        bestRowId = snap.RowInstanceId;
                        bestEntry = tracked;
                    }
                }
            }

            if (bestEntry != null)
            {
                long nextTotal = (long)bestEntry.AccumulatedAmount + amount;
                int clamped = nextTotal > 99999 ? 99999 : (int)nextTotal;
                bestEntry.AccumulatedAmount = clamped;
                return new PickupCoalesceDecision(true, bestRowId, clamped);
            }

            return new PickupCoalesceDecision(false, 0, amount);
        }
    }

    public void RegisterNewRow(int rowInstanceId, string? uniqueItemName, int initialAmount)
    {
        if (string.IsNullOrWhiteSpace(uniqueItemName) || initialAmount <= 0)
        {
            return;
        }

        lock (_sync)
        {
            _rows[rowInstanceId] = new RowEntry
            {
                ItemName = uniqueItemName!.Trim(),
                AccumulatedAmount = initialAmount,
            };
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _rows.Clear();
        }
    }

    /// <summary>
    /// RandomDropper.GetRandomItems() gibi tek tek [Plank, Plank, Plastic, Plank] donen
    /// dizileri sirasini koruyarak [(Plank, 3), (Plastic, 1)] biciminde gruplar.
    /// </summary>
    public static IReadOnlyList<(string ItemName, int Amount)> AggregateSequentialDrops(IReadOnlyList<string?>? rawItemNames)
    {
        if (rawItemNames == null || rawItemNames.Count == 0)
        {
            return Array.Empty<(string, int)>();
        }

        var grouped = new List<(string ItemName, int Amount)>(4);
        for (int i = 0; i < rawItemNames.Count; i++)
        {
            string? name = rawItemNames[i];
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            string trimmed = name!.Trim();
            int existingIdx = -1;
            for (int j = 0; j < grouped.Count; j++)
            {
                if (string.Equals(grouped[j].ItemName, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    existingIdx = j;
                    break;
                }
            }

            if (existingIdx >= 0)
            {
                grouped[existingIdx] = (grouped[existingIdx].ItemName, grouped[existingIdx].Amount + 1);
            }
            else
            {
                grouped.Add((trimmed, 1));
            }
        }

        return grouped;
    }
}
