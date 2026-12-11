using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class BarrelLootContext
{
    internal readonly struct ScopeToken
    {
        internal int Depth { get; }
        internal PlayerInventory? PreviousInventory { get; }
        internal int PreviousMultiplier { get; }
        internal bool PreviousGrantingExtras { get; }

        internal ScopeToken(
            int depth,
            PlayerInventory? previousInventory,
            int previousMultiplier,
            bool previousGrantingExtras)
        {
            Depth = depth;
            PreviousInventory = previousInventory;
            PreviousMultiplier = previousMultiplier;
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
    private static int _activeMultiplier = 1;
    private static bool _isGrantingExtras;

    public static ScopeToken Enter(PlayerInventory inventory, int multiplier)
    {
        var token = new ScopeToken(_depth, _activeInventory, _activeMultiplier, _isGrantingExtras);
        _depth++;
        _activeInventory = inventory;
        _activeMultiplier = multiplier;
        _isGrantingExtras = false;
        return token;
    }

    public static void Exit(ScopeToken token)
    {
        _depth = token.Depth;
        _activeInventory = token.PreviousInventory;
        _activeMultiplier = token.PreviousMultiplier;
        _isGrantingExtras = token.PreviousGrantingExtras;
    }

    public static ExtraGrantGuard BeginGrantingExtras()
    {
        var guard = new ExtraGrantGuard(_isGrantingExtras);
        _isGrantingExtras = true;
        return guard;
    }

    public static bool TryGetActiveMultiplier(PlayerInventory inventory, out int multiplier)
    {
        if (_depth > 0 &&
            !_isGrantingExtras &&
            ReferenceEquals(_activeInventory, inventory) &&
            _activeMultiplier > 1)
        {
            multiplier = _activeMultiplier;
            return true;
        }

        multiplier = 1;
        return false;
    }
}
