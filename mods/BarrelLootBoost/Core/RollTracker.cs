using System;

namespace RaftSimplified.BarrelLootBoost.Core;

public readonly struct RollStatsSnapshot
{
    public int TotalBarrels { get; }
    public int TriggeredCount { get; }
    public int CooldownBlockedCount { get; }
    public int Tier1Count { get; }
    public int Tier2Count { get; }
    public int Tier3Count { get; }
    public int CooldownRemaining { get; }

    public double ObservedTriggerRate => TotalBarrels > 0 ? (double)TriggeredCount / TotalBarrels : 0.0;

    public RollStatsSnapshot(
        int totalBarrels,
        int triggeredCount,
        int cooldownBlockedCount,
        int tier1Count,
        int tier2Count,
        int tier3Count,
        int cooldownRemaining)
    {
        TotalBarrels = totalBarrels;
        TriggeredCount = triggeredCount;
        CooldownBlockedCount = cooldownBlockedCount;
        Tier1Count = tier1Count;
        Tier2Count = tier2Count;
        Tier3Count = tier3Count;
        CooldownRemaining = cooldownRemaining;
    }
}

public sealed class BarrelRollTracker
{
    private readonly object _sync = new();
    private int _totalBarrels;
    private int _triggeredCount;
    private int _cooldownBlockedCount;
    private int _tier1Count;
    private int _tier2Count;
    private int _tier3Count;
    private int _cooldownRemaining;

    public int TotalBarrels
    {
        get { lock (_sync) return _totalBarrels; }
    }

    public int TriggeredCount
    {
        get { lock (_sync) return _triggeredCount; }
    }

    public int CooldownBlockedCount
    {
        get { lock (_sync) return _cooldownBlockedCount; }
    }

    public int Tier1Count
    {
        get { lock (_sync) return _tier1Count; }
    }

    public int Tier2Count
    {
        get { lock (_sync) return _tier2Count; }
    }

    public int Tier3Count
    {
        get { lock (_sync) return _tier3Count; }
    }

    public int CooldownRemaining
    {
        get { lock (_sync) return _cooldownRemaining; }
    }

    public double ObservedTriggerRate
    {
        get
        {
            lock (_sync)
            {
                return _totalBarrels > 0 ? (double)_triggeredCount / _totalBarrels : 0.0;
            }
        }
    }

    public bool TryBeginRoll(out int cooldownRemainingBeforeDecrement)
    {
        lock (_sync)
        {
            _totalBarrels++;
            if (_cooldownRemaining > 0)
            {
                cooldownRemainingBeforeDecrement = _cooldownRemaining;
                _cooldownRemaining--;
                _cooldownBlockedCount++;
                return false;
            }

            cooldownRemainingBeforeDecrement = 0;
            return true;
        }
    }

    public void RecordTrigger(string tierId, int minBarrelsBetweenTriggers)
    {
        lock (_sync)
        {
            _triggeredCount++;
            _cooldownRemaining = Math.Max(0, minBarrelsBetweenTriggers);

            switch (tierId)
            {
                case "Tier1":
                    _tier1Count++;
                    break;
                case "Tier2":
                    _tier2Count++;
                    break;
                case "Tier3":
                    _tier3Count++;
                    break;
            }
        }
    }

    public RollStatsSnapshot GetSnapshot()
    {
        lock (_sync)
        {
            return new RollStatsSnapshot(
                _totalBarrels,
                _triggeredCount,
                _cooldownBlockedCount,
                _tier1Count,
                _tier2Count,
                _tier3Count,
                _cooldownRemaining);
        }
    }

    public void Reset()
    {
        lock (_sync)
        {
            _totalBarrels = 0;
            _triggeredCount = 0;
            _cooldownBlockedCount = 0;
            _tier1Count = 0;
            _tier2Count = 0;
            _tier3Count = 0;
            _cooldownRemaining = 0;
        }
    }
}
