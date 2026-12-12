using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public sealed class ChannelLootSession
{
    private readonly List<VanillaLootEntry> _observedVanilla = new();

    public int ContainerInstanceId { get; }
    public ContainerKind ContainerKind { get; }
    public BarrelLootRollResult RollResult { get; }
    public ProgressionEvaluation? ProgressionEvaluation { get; }
    public string ContainerName { get; }
    public bool ExtrasGranted { get; set; }
    public bool InitialRollLogged { get; set; }
    public IReadOnlyList<VanillaLootEntry> ObservedVanillaLoot => _observedVanilla;

    public ChannelLootSession(
        int containerInstanceId,
        BarrelLootRollResult rollResult,
        ProgressionEvaluation? progressionEvaluation,
        string containerName,
        ContainerKind containerKind = ContainerKind.LandmarkCrate)
    {
        ContainerInstanceId = containerInstanceId;
        ContainerKind = containerKind;
        RollResult = rollResult ?? throw new ArgumentNullException(nameof(rollResult));
        ProgressionEvaluation = progressionEvaluation;
        ContainerName = containerName ?? string.Empty;
    }

    public void RecordObservedVanillaItems(IReadOnlyList<VanillaLootEntry> entries)
    {
        if (entries == null || entries.Count == 0)
        {
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            VanillaLootEntry entry = entries[i];
            if (entry.Amount <= 0 || string.IsNullOrWhiteSpace(entry.ItemName))
            {
                continue;
            }

            bool merged = false;
            for (int j = 0; j < _observedVanilla.Count; j++)
            {
                if (string.Equals(_observedVanilla[j].ItemName, entry.ItemName, StringComparison.OrdinalIgnoreCase))
                {
                    _observedVanilla[j] = new VanillaLootEntry(
                        _observedVanilla[j].ItemName,
                        _observedVanilla[j].Amount + entry.Amount,
                        _observedVanilla[j].IsStackable && entry.IsStackable);
                    merged = true;
                    break;
                }
            }

            if (!merged)
            {
                _observedVanilla.Add(entry);
            }
        }
    }
}

public sealed class ChannelLootSessionTracker
{
    private readonly object _sync = new();
    private readonly int _maxEntries;
    private readonly Dictionary<int, ChannelLootSession> _sessions = new();
    private readonly Queue<int> _insertionOrder = new();

    public ChannelLootSessionTracker(int maxEntries = 256)
    {
        _maxEntries = Math.Max(1, maxEntries);
    }

    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _sessions.Count;
            }
        }
    }

    public ChannelLootSession GetOrCreateSession(
        int containerId,
        string containerName,
        Func<(BarrelLootRollResult Result, ProgressionEvaluation? Eval)> roller,
        out bool createdNew,
        ContainerKind containerKind = ContainerKind.LandmarkCrate)
    {
        if (roller == null)
        {
            throw new ArgumentNullException(nameof(roller));
        }

        lock (_sync)
        {
            if (_sessions.TryGetValue(containerId, out ChannelLootSession? existing))
            {
                createdNew = false;
                return existing;
            }

            (BarrelLootRollResult result, ProgressionEvaluation? eval) = roller();

            while (_sessions.Count >= _maxEntries && _insertionOrder.Count > 0)
            {
                int oldestId = _insertionOrder.Dequeue();
                _sessions.Remove(oldestId);
            }

            var session = new ChannelLootSession(containerId, result, eval, containerName, containerKind);
            _sessions[containerId] = session;
            _insertionOrder.Enqueue(containerId);
            createdNew = true;
            return session;
        }
    }

    public void AppendObservedVanillaLoot(int containerId, IReadOnlyList<VanillaLootEntry> entries)
    {
        if (entries == null || entries.Count == 0)
        {
            return;
        }

        lock (_sync)
        {
            if (_sessions.TryGetValue(containerId, out ChannelLootSession? existing))
            {
                existing.RecordObservedVanillaItems(entries);
            }
        }
    }

    public bool TryGetSession(int containerId, out ChannelLootSession? session)
    {
        lock (_sync)
        {
            return _sessions.TryGetValue(containerId, out session);
        }
    }

    public bool TryMarkExtrasGranted(int containerId, out ChannelLootSession? session)
    {
        lock (_sync)
        {
            if (_sessions.TryGetValue(containerId, out ChannelLootSession? existing) && !existing.ExtrasGranted)
            {
                existing.ExtrasGranted = true;
                _sessions.Remove(containerId);
                session = existing;
                return true;
            }

            session = null;
            return false;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _sessions.Clear();
            _insertionOrder.Clear();
        }
    }
}
