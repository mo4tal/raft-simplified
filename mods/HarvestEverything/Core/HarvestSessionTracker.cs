using System;
using System.Collections.Generic;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Sınırlı kapasiteli (bounded) O(1) sınıflandırma önbelleği ve aktif nesne vuruş oturumu izleyicisi.
/// Sahne ve ada (Landmark) boşaltmalarında sızıntı yapmaması için üst sınır korumalıdır.
/// </summary>
public sealed class HarvestSessionTracker
{
    public sealed class ActiveSession
    {
        public int TargetInstanceId { get; }
        public HarvestMaterialKind MaterialKind { get; }
        public TreeSubSpecies SubSpecies { get; }
        public int TotalHitsRequired { get; }
        public int CurrentHits { get; internal set; }
        public float LastHitTimeSeconds { get; internal set; }
        public bool IsBroken { get; internal set; }
        public IReadOnlyList<HarvestYieldEntry>[] PerHitDrops { get; }

        public int RemainingHits => Math.Max(0, TotalHitsRequired - CurrentHits);

        public ActiveSession(
            int targetInstanceId,
            HarvestMaterialKind materialKind,
            TreeSubSpecies subSpecies,
            int totalHitsRequired,
            IReadOnlyList<HarvestYieldEntry>[] perHitDrops,
            float createdAtSeconds)
        {
            TargetInstanceId = targetInstanceId;
            MaterialKind = materialKind;
            SubSpecies = subSpecies;
            TotalHitsRequired = Math.Max(1, totalHitsRequired);
            PerHitDrops = perHitDrops;
            LastHitTimeSeconds = createdAtSeconds;
        }
    }

    private readonly int _maxClassificationCacheEntries;
    private readonly int _maxActiveSessions;
    private readonly float _sessionTimeoutSeconds;

    private readonly Dictionary<int, HarvestClassificationResult> _classificationCache;
    private readonly Queue<int> _classificationOrder;

    private readonly Dictionary<int, ActiveSession> _sessions;
    private readonly Queue<int> _sessionOrder;

    public int CachedClassificationCount => _classificationCache.Count;
    public int ActiveSessionCount => _sessions.Count;

    public HarvestSessionTracker(
        int maxClassificationCacheEntries = 2048,
        int maxActiveSessions = 512,
        float sessionTimeoutSeconds = 180f)
    {
        _maxClassificationCacheEntries = Math.Clamp(maxClassificationCacheEntries, 16, 16384);
        _maxActiveSessions = Math.Clamp(maxActiveSessions, 8, 4096);
        _sessionTimeoutSeconds = (!float.IsNaN(sessionTimeoutSeconds) && !float.IsInfinity(sessionTimeoutSeconds))
            ? Math.Clamp(sessionTimeoutSeconds, 5f, 3600f)
            : 180f;

        _classificationCache = new Dictionary<int, HarvestClassificationResult>(Math.Min(_maxClassificationCacheEntries, 256));
        _classificationOrder = new Queue<int>(Math.Min(_maxClassificationCacheEntries, 256));

        _sessions = new Dictionary<int, ActiveSession>(Math.Min(_maxActiveSessions, 64));
        _sessionOrder = new Queue<int>(Math.Min(_maxActiveSessions, 64));
    }

    public bool TryGetCachedClassification(int targetInstanceId, out HarvestClassificationResult? result) =>
        _classificationCache.TryGetValue(targetInstanceId, out result);

    public void StoreClassification(int targetInstanceId, HarvestClassificationResult result)
    {
        if (result == null)
        {
            return;
        }

        if (_classificationCache.ContainsKey(targetInstanceId))
        {
            _classificationCache[targetInstanceId] = result;
            return;
        }

        while (_classificationCache.Count >= _maxClassificationCacheEntries && _classificationOrder.Count > 0)
        {
            int oldest = _classificationOrder.Dequeue();
            _classificationCache.Remove(oldest);
        }

        _classificationCache[targetInstanceId] = result;
        _classificationOrder.Enqueue(targetInstanceId);
    }

    public void GetTargetProgress(
        int targetInstanceId,
        HarvestClassificationResult classification,
        float nowSeconds,
        out int remainingHits,
        out int totalHits)
    {
        totalHits = Math.Max(1, classification.RecommendedHits);
        if (_sessions.TryGetValue(targetInstanceId, out ActiveSession? session) && session != null)
        {
            if (IsSessionExpired(session, nowSeconds))
            {
                _sessions.Remove(targetInstanceId);
                remainingHits = totalHits;
                return;
            }

            totalHits = session.TotalHitsRequired;
            remainingHits = session.RemainingHits;
            return;
        }

        remainingHits = totalHits;
    }

    public HarvestHitOutcome RegisterHit(
        int targetInstanceId,
        HarvestClassificationResult classification,
        float yieldMultiplier,
        uint deterministicSeed,
        float nowSeconds)
    {
        if (classification == null || !classification.IsHarvestable)
        {
            return new HarvestHitOutcome(
                targetInstanceId,
                HarvestMaterialKind.None,
                totalHitsRequired: 1,
                currentHits: 0,
                remainingHits: 1,
                isBroken: false,
                grantedItems: Array.Empty<HarvestYieldEntry>());
        }

        if (!_sessions.TryGetValue(targetInstanceId, out ActiveSession? session) ||
            session == null ||
            session.IsBroken ||
            IsSessionExpired(session, nowSeconds))
        {
            int requiredHits = Math.Max(1, classification.RecommendedHits);
            IReadOnlyList<HarvestYieldEntry> totalPlan = HarvestYieldCalculator.BuildTotalYieldPlan(
                classification.MaterialKind,
                classification.SubSpecies,
                requiredHits,
                yieldMultiplier,
                deterministicSeed);

            IReadOnlyList<HarvestYieldEntry>[] perHit = HarvestYieldCalculator.DistributeYieldAcrossHits(
                totalPlan,
                requiredHits);

            session = new ActiveSession(
                targetInstanceId,
                classification.MaterialKind,
                classification.SubSpecies,
                requiredHits,
                perHit,
                nowSeconds);

            StoreSession(targetInstanceId, session);
        }

        int hitIndex = Math.Clamp(session.CurrentHits, 0, session.TotalHitsRequired - 1);
        session.CurrentHits = Math.Min(session.TotalHitsRequired, session.CurrentHits + 1);
        session.LastHitTimeSeconds = nowSeconds;

        IReadOnlyList<HarvestYieldEntry> drops = hitIndex < session.PerHitDrops.Length
            ? session.PerHitDrops[hitIndex]
            : Array.Empty<HarvestYieldEntry>();

        bool broken = session.CurrentHits >= session.TotalHitsRequired;
        if (broken)
        {
            session.IsBroken = true;
            _sessions.Remove(targetInstanceId);
        }

        return new HarvestHitOutcome(
            targetInstanceId,
            session.MaterialKind,
            session.TotalHitsRequired,
            session.CurrentHits,
            session.RemainingHits,
            broken,
            drops);
    }

    public void RemoveTarget(int targetInstanceId)
    {
        _sessions.Remove(targetInstanceId);
        _classificationCache.Remove(targetInstanceId);
    }

    public void ClearClassificationCache()
    {
        _classificationCache.Clear();
        _classificationOrder.Clear();
    }

    public void ClearAll()
    {
        _classificationCache.Clear();
        _classificationOrder.Clear();
        _sessions.Clear();
        _sessionOrder.Clear();
    }

    private void StoreSession(int targetInstanceId, ActiveSession session)
    {
        if (!_sessions.ContainsKey(targetInstanceId))
        {
            while (_sessions.Count >= _maxActiveSessions && _sessionOrder.Count > 0)
            {
                int oldest = _sessionOrder.Dequeue();
                _sessions.Remove(oldest);
            }

            _sessionOrder.Enqueue(targetInstanceId);
        }

        _sessions[targetInstanceId] = session;
    }

    private bool IsSessionExpired(ActiveSession session, float nowSeconds)
    {
        if (float.IsNaN(nowSeconds) || float.IsInfinity(nowSeconds))
        {
            return false;
        }

        float elapsed = nowSeconds - session.LastHitTimeSeconds;
        return elapsed > _sessionTimeoutSeconds;
    }
}
