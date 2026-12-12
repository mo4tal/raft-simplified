using System;
using System.Collections.Generic;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilla ganimet akisina hic mudahale etmeden ("set" etmeden) yalnizca vanilla'nin
/// bu varilden ne verdigini gozlemler; ardindan mod bonuslarini saf ADD olarak eklerken
/// yeniden gozlem tetiklenmesini engeller.
/// </summary>
internal static class BarrelLootContext
{
    internal readonly struct ObservationToken
    {
        internal int Depth { get; }
        internal PlayerInventory? PreviousInventory { get; }
        internal List<VanillaLootEntry>? PreviousObserved { get; }
        internal bool PreviousGrantingExtras { get; }

        internal ObservationToken(
            int depth,
            PlayerInventory? previousInventory,
            List<VanillaLootEntry>? previousObserved,
            bool previousGrantingExtras)
        {
            Depth = depth;
            PreviousInventory = previousInventory;
            PreviousObserved = previousObserved;
            PreviousGrantingExtras = previousGrantingExtras;
        }
    }

    internal readonly struct ExtraGrantGuard : IDisposable
    {
        private readonly bool _previousFlag;

        internal ExtraGrantGuard(bool previousFlag)
        {
            _previousFlag = previousFlag;
        }

        public void Dispose()
        {
            _isGrantingExtras = _previousFlag;
        }
    }

    private static int _depth;
    private static PlayerInventory? _activeInventory;
    private static List<VanillaLootEntry>? _observedItems;
    private static bool _isGrantingExtras;

    public static bool IsGrantingExtras => _isGrantingExtras;

    public static ObservationToken EnterObservation(PlayerInventory inventory)
    {
        var token = new ObservationToken(_depth, _activeInventory, _observedItems, _isGrantingExtras);
        _depth++;
        _activeInventory = inventory;
        _observedItems = new List<VanillaLootEntry>(4);
        _isGrantingExtras = false;
        return token;
    }

    public static IReadOnlyList<VanillaLootEntry> ExitObservation(ObservationToken token)
    {
        IReadOnlyList<VanillaLootEntry> captured = _observedItems != null && _observedItems.Count > 0
            ? _observedItems
            : Array.Empty<VanillaLootEntry>();

        _depth = token.Depth;
        _activeInventory = token.PreviousInventory;
        _observedItems = token.PreviousObserved;
        _isGrantingExtras = token.PreviousGrantingExtras;
        return captured;
    }

    public static ExtraGrantGuard BeginGrantingExtras()
    {
        var guard = new ExtraGrantGuard(_isGrantingExtras);
        _isGrantingExtras = true;
        return guard;
    }

    public static void RecordVanillaAddIfObserving(
        PlayerInventory inventory,
        string uniqueItemName,
        int amount,
        bool isStackable)
    {
        if (_depth <= 0 ||
            _isGrantingExtras ||
            _observedItems == null ||
            !ReferenceEquals(_activeInventory, inventory) ||
            string.IsNullOrWhiteSpace(uniqueItemName) ||
            amount <= 0)
        {
            return;
        }

        for (int i = 0; i < _observedItems.Count; i++)
        {
            if (string.Equals(_observedItems[i].ItemName, uniqueItemName, StringComparison.OrdinalIgnoreCase))
            {
                _observedItems[i] = new VanillaLootEntry(
                    _observedItems[i].ItemName,
                    _observedItems[i].Amount + amount,
                    _observedItems[i].IsStackable && isStackable);
                return;
            }
        }

        _observedItems.Add(new VanillaLootEntry(uniqueItemName, amount, isStackable));
    }
}
