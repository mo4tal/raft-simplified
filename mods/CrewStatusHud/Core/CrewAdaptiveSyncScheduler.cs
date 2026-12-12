using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Tek oyunculuda <c>0</c> paket gönderen, çok oyunculuda ise değişim şiddetine göre uyarlanan
/// (<c>0.04s</c> bayrak geçişi / <c>0.15s</c> acil debounce / <c>0.85s</c> normal delta / <c>4.5s</c> kalp atışı) sıfır tahsisatlı gönderim zamanlayıcısı.
/// </summary>
public sealed class CrewAdaptiveSyncScheduler
{
    public const float FlagTransitionDebounceSeconds = 0.04f;
    public const float UrgentDebounceSeconds = 0.15f;
    public const float NormalDebounceSeconds = 0.85f;
    public const float HeartbeatIntervalSeconds = 4.5f;
    public const float UrgentDamageDeltaThreshold = 0.02f;
    public const float NormalStatDeltaThreshold = 0.015f;

    private bool _hasSentAny;
    private bool _forceFullSyncPending;
    private float _lastSentTime;
    private CrewSyncSnapshot _lastSentSnapshot;
    private ushort _nextSequence = 1;

    public bool HasSentAny => _hasSentAny;
    public ushort LastAssignedSequence { get; private set; }

    public void MarkRequestedFullSync()
    {
        _forceFullSyncPending = true;
    }

    public void Reset()
    {
        _hasSentAny = false;
        _forceFullSyncPending = false;
        _lastSentTime = 0f;
        _lastSentSnapshot = default;
        _nextSequence = 1;
        LastAssignedSequence = 0;
    }

    public bool ShouldBroadcast(
        float nowSeconds,
        bool isSinglePlayerMode,
        int remoteUserCount,
        in CrewSyncSnapshot current,
        out ushort sequenceToSend)
    {
        sequenceToSend = 0;

        if (isSinglePlayerMode || remoteUserCount <= 0 || float.IsNaN(nowSeconds) || float.IsInfinity(nowSeconds))
        {
            return false;
        }

        if (!_hasSentAny)
        {
            return CommitSend(nowSeconds, in current, out sequenceToSend);
        }

        float elapsed = nowSeconds - _lastSentTime;
        if (elapsed < 0f)
        {
            // Sahne veya saat sıfırlanmasına karşı koruma
            elapsed = HeartbeatIntervalSeconds;
        }

        if (_forceFullSyncPending && elapsed >= 0.05f)
        {
            return CommitSend(nowSeconds, in current, out sequenceToSend);
        }

        if (_lastSentSnapshot.Flags != current.Flags)
        {
            return elapsed >= FlagTransitionDebounceSeconds && CommitSend(nowSeconds, in current, out sequenceToSend);
        }

        bool isUrgent = IsUrgentDelta(in _lastSentSnapshot, in current);
        if (isUrgent)
        {
            return elapsed >= UrgentDebounceSeconds && CommitSend(nowSeconds, in current, out sequenceToSend);
        }

        bool isNormalChanged = IsNormalDelta(in _lastSentSnapshot, in current);
        if (isNormalChanged)
        {
            return elapsed >= NormalDebounceSeconds && CommitSend(nowSeconds, in current, out sequenceToSend);
        }

        return elapsed >= HeartbeatIntervalSeconds && CommitSend(nowSeconds, in current, out sequenceToSend);
    }

    private bool CommitSend(float nowSeconds, in CrewSyncSnapshot current, out ushort sequenceToSend)
    {
        sequenceToSend = _nextSequence;
        LastAssignedSequence = sequenceToSend;
        _nextSequence = unchecked((ushort)(_nextSequence + 1));

        _hasSentAny = true;
        _forceFullSyncPending = false;
        _lastSentTime = nowSeconds;
        _lastSentSnapshot = current;
        return true;
    }

    private static bool IsUrgentDelta(in CrewSyncSnapshot prev, in CrewSyncSnapshot cur)
    {
        return MathF.Abs(cur.Hp - prev.Hp) >= UrgentDamageDeltaThreshold ||
               MathF.Abs(cur.BonusHp - prev.BonusHp) >= UrgentDamageDeltaThreshold;
    }

    private static bool IsNormalDelta(in CrewSyncSnapshot prev, in CrewSyncSnapshot cur)
    {
        return MathF.Abs(cur.Hp - prev.Hp) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.BonusHp - prev.BonusHp) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.Thirst - prev.Thirst) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.BonusThirst - prev.BonusThirst) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.Hunger - prev.Hunger) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.BonusHunger - prev.BonusHunger) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.Oxygen - prev.Oxygen) >= NormalStatDeltaThreshold ||
               MathF.Abs(cur.Armor - prev.Armor) >= NormalStatDeltaThreshold;
    }
}
