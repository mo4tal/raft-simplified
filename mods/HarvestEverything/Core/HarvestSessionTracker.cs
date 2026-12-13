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
        public HarvestPropArchetype Archetype { get; }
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
            HarvestPropArchetype archetype,
            int totalHitsRequired,
            IReadOnlyList<HarvestYieldEntry>[] perHitDrops,
            float createdAtSeconds)
        {
            TargetInstanceId = targetInstanceId;
            MaterialKind = materialKind;
            SubSpecies = subSpecies;
            Archetype = archetype;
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
        float nowSeconds) =>
        RegisterHit(
            targetInstanceId,
            classification,
            yieldMultiplier,
            deterministicSeed,
            nowSeconds,
            hitPower: 1);

    public HarvestHitOutcome RegisterHit(
        int targetInstanceId,
        HarvestClassificationResult classification,
        float yieldMultiplier,
        uint deterministicSeed,
        float nowSeconds,
        int hitPower)
    {
        if (classification == null || !classification.IsHarvestable)
        {
            return new HarvestHitOutcome(
                targetInstanceId,
                HarvestMaterialKind.None,
                TreeSubSpecies.None,
                HarvestPropArchetype.Generic,
                totalHitsRequired: 1,
                currentHits: 0,
                remainingHits: 1,
                damageDealt: 0,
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
                classification.Archetype,
                requiredHits,
                perHit,
                nowSeconds);

            StoreSession(targetInstanceId, session);
        }

        int clampedPower = Math.Clamp(hitPower, 1, session.TotalHitsRequired);
        int startIndex = Math.Clamp(session.CurrentHits, 0, session.TotalHitsRequired - 1);
        int newHits = Math.Min(session.TotalHitsRequired, session.CurrentHits + clampedPower);
        int actualDamage = Math.Max(1, newHits - session.CurrentHits);
        int endExclusive = Math.Clamp(newHits, startIndex + 1, session.PerHitDrops.Length);

        session.CurrentHits = newHits;
        session.LastHitTimeSeconds = nowSeconds;

        IReadOnlyList<HarvestYieldEntry> drops = CollectDropsInRange(session.PerHitDrops, startIndex, endExclusive);

        bool broken = session.CurrentHits >= session.TotalHitsRequired;
        if (broken)
        {
            session.IsBroken = true;
            _sessions.Remove(targetInstanceId);
        }

        return new HarvestHitOutcome(
            targetInstanceId,
            session.MaterialKind,
            session.SubSpecies,
            session.Archetype,
            session.TotalHitsRequired,
            session.CurrentHits,
            session.RemainingHits,
            actualDamage,
            broken,
            drops);
    }

    private static IReadOnlyList<HarvestYieldEntry> CollectDropsInRange(
        IReadOnlyList<HarvestYieldEntry>[] perHitDrops,
        int startIndex,
        int endExclusive)
    {
        if (startIndex >= perHitDrops.Length || startIndex >= endExclusive)
        {
            return Array.Empty<HarvestYieldEntry>();
        }

        if (endExclusive - startIndex == 1)
        {
            return perHitDrops[startIndex];
        }

        var merged = new List<HarvestYieldEntry>(4);
        for (int idx = startIndex; idx < endExclusive && idx < perHitDrops.Length; idx++)
        {
            IReadOnlyList<HarvestYieldEntry> slice = perHitDrops[idx];
            for (int j = 0; j < slice.Count; j++)
            {
                HarvestYieldEntry entry = slice[j];
                if (entry.Amount <= 0 || string.IsNullOrEmpty(entry.ItemUniqueName))
                {
                    continue;
                }

                bool found = false;
                for (int k = 0; k < merged.Count; k++)
                {
                    if (string.Equals(merged[k].ItemUniqueName, entry.ItemUniqueName, StringComparison.Ordinal))
                    {
                        merged[k] = new HarvestYieldEntry(entry.ItemUniqueName, merged[k].Amount + entry.Amount);
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    merged.Add(entry);
                }
            }
        }

        return merged.Count > 0 ? merged.ToArray() : Array.Empty<HarvestYieldEntry>();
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
