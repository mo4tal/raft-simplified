using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public sealed class ChannelLootSession
{
    public int ContainerInstanceId { get; }
    public BarrelLootRollResult RollResult { get; }
    public ProgressionEvaluation? ProgressionEvaluation { get; }
    public string ContainerName { get; }
    public bool ExtrasGranted { get; set; }
    public bool InitialRollLogged { get; set; }

    public ChannelLootSession(
        int containerInstanceId,
        BarrelLootRollResult rollResult,
        ProgressionEvaluation? progressionEvaluation,
        string containerName)
    {
        ContainerInstanceId = containerInstanceId;
        RollResult = rollResult ?? throw new ArgumentNullException(nameof(rollResult));
        ProgressionEvaluation = progressionEvaluation;
        ContainerName = containerName ?? string.Empty;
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
        out bool createdNew)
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

            var session = new ChannelLootSession(containerId, result, eval, containerName);
            _sessions[containerId] = session;
            _insertionOrder.Enqueue(containerId);
            createdNew = true;
            return session;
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
