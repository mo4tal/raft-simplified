using System;
using System.Collections.Generic;
using RaftSimplified.MobHealthBar.Core;
using UnityEngine;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Sahnede canlı olan tek bir yaratığın önbellekli bileşen referansları, 21-tür profili,
/// kalıcı hasar/iyileşme izi ve görüş hattı (LoS) durumu.
/// </summary>
internal sealed class TrackedMobEntry
{
    public const float DeathLingerDurationSeconds = 0.38f;

    public int EntityInstanceId;
    public int OwnerBehaviourInstanceId;
    public Network_Entity? Entity;
    public Stat_Health? HealthStat;
    public Transform? RootTransform;
    public Renderer? CachedRenderer;

    public AI_NetworkBehaviour? AiBehaviour;
    public AI_NetworkBehaviour_Domestic? DomesticBehaviour;
    public AI_NetworkBehaviour_Roach? RoachBehaviour;
    public AI_StateMachine? StateMachine;
    public AI_StateMachine_Shark? SharkStateMachine;
    public AI_StateMachine_HyenaBoss? HyenaBossStateMachine;
    public AI_StateMachine_Boss_Varuna? BossVarunaStateMachine;
    public AI_StateMachine_PufferFish? PufferStateMachine;
    public AI_StateMachine_StoneBird? StoneBirdStateMachine;
    public AI_StateMachine_Bear? BearStateMachine;
    public AI_StateMachine_Boar? BoarStateMachine;
    public Seagull? SeagullBehaviour;

    public CreatureDescriptor Descriptor;
    public SpeciesBehaviorProfile Profile;
    public float VerticalAnchorOffset;
    public float SmoothedAnchorY;
    public bool HasSmoothedAnchorY;
    public float SmoothedAnchorOffsetX;
    public float SmoothedAnchorOffsetZ;
    public bool HasSmoothedAnchorXZ;
    public Vector3 LastValidWorldAnchor;

    public float LastDamagedUnscaledTime = -9999f;
    public float LastObservedHp = -1f;
    public float ObservedPeakHp;
    public float SpawnFadeAlpha;
    public float DeathLingerTimer;
    public DamageChipState PersistentChipState;

    // Kademeli (round-robin) görüş hattı (Linecast) önbelleği
    public bool IsOccluded;
    public float OcclusionVisibility = 1f;
    public int LastOcclusionCheckFrame = -999;
    public int StaggerSeed;

    // Evcil hayvan özel isim etiketi önbelleği (2 saniyede bir hafif kontrol)
    public string? CustomPetName;
    public string? LastRawPetTag;
    public float NextPetNameCheckTime;

    public float ResolveEffectiveMaxHp(float statMax)
    {
        float peak = MathF.Max(statMax, ObservedPeakHp);
        return peak > 0f ? peak : 1f;
    }

    public void Reset()
    {
        EntityInstanceId = 0;
        OwnerBehaviourInstanceId = 0;
        Entity = null;
        HealthStat = null;
        RootTransform = null;
        CachedRenderer = null;
        AiBehaviour = null;
        DomesticBehaviour = null;
        RoachBehaviour = null;
        StateMachine = null;
        SharkStateMachine = null;
        HyenaBossStateMachine = null;
        BossVarunaStateMachine = null;
        PufferStateMachine = null;
        StoneBirdStateMachine = null;
        BearStateMachine = null;
        BoarStateMachine = null;
        SeagullBehaviour = null;
        Descriptor = default;
        Profile = default;
        VerticalAnchorOffset = 1.2f;
        SmoothedAnchorY = 0f;
        HasSmoothedAnchorY = false;
        SmoothedAnchorOffsetX = 0f;
        SmoothedAnchorOffsetZ = 0f;
        HasSmoothedAnchorXZ = false;
        LastValidWorldAnchor = Vector3.zero;
        LastDamagedUnscaledTime = -9999f;
        LastObservedHp = -1f;
        ObservedPeakHp = 0f;
        SpawnFadeAlpha = 0f;
        DeathLingerTimer = 0f;
        PersistentChipState = default;
        IsOccluded = false;
        OcclusionVisibility = 1f;
        LastOcclusionCheckFrame = -999;
        StaggerSeed = 0;
        CustomPetName = null;
        LastRawPetTag = null;
        NextPetNameCheckTime = 0f;
    }
}

/// <summary>
/// <c>FindObjectsOfType</c> kullanmadan yalnızca Harmony yaşam döngüsü kancalarıyla beslenen,
/// yoğun dizi (dense array) + O(1) swap-remove tabanlı sıfır tahsisatlı canlı yaratık kayıt defteri.
/// </summary>
internal sealed class MobTrackerRegistry
{
    private readonly List<TrackedMobEntry> _activeEntries = new(64);
    private readonly Stack<TrackedMobEntry> _entryPool = new(64);
    private readonly Dictionary<int, int> _indexByEntityId = new(64);
    private readonly Dictionary<int, int> _entityIdByOwnerId = new(64);
    private int _staggerCounter;

    public int Count => _activeEntries.Count;

    public TrackedMobEntry this[int index] => _activeEntries[index];

    public void RegisterOrUpdateAi(AI_NetworkBehaviour? ai)
    {
        if (ai == null || ai.networkEntity == null)
        {
            return;
        }

        if (ai is AI_NetworkBehaviour_NPC)
        {
            return;
        }

        int behaviourTypeInt = (int)ai.behaviourType;
        CreatureDescriptor descriptor = CreatureCatalog.ResolveByBehaviourType(behaviourTypeInt, ai.gameObject.name);
        if (descriptor.Category == MobCategory.Excluded)
        {
            return;
        }

        Network_Entity entity = ai.networkEntity;
        Stat_Health? stat = entity.stat_health;
        if (stat == null)
        {
            return;
        }

        int entityId = entity.GetInstanceID();
        int ownerId = ai.GetInstanceID();
        float scale = ai.scaledSize > 0.05f ? ai.scaledSize : ai.transform.lossyScale.y;
        float measuredHeight = MeasureBodyLocalTopHeight(ai.transform, entity);
        float verticalOffset = descriptor.ClampMeasuredHeight(measuredHeight, scale);
        SpeciesBehaviorProfile profile = SpeciesProfileCatalog.Resolve(descriptor.SpeciesCode);

        if (_indexByEntityId.TryGetValue(entityId, out int existingIdx))
        {
            TrackedMobEntry existing = _activeEntries[existingIdx];
            PopulateAiComponents(existing, ai, entity, stat, descriptor, profile, verticalOffset);
            existing.OwnerBehaviourInstanceId = ownerId;
            _entityIdByOwnerId[ownerId] = entityId;
            return;
        }

        TrackedMobEntry entry = RentEntry();
        entry.EntityInstanceId = entityId;
        entry.OwnerBehaviourInstanceId = ownerId;
        PopulateAiComponents(entry, ai, entity, stat, descriptor, profile, verticalOffset);

        float initialHp = stat.Value;
        float initialMax = MathF.Max(stat.Max, initialHp);
        entry.LastObservedHp = initialHp;
        entry.ObservedPeakHp = initialMax;
        entry.PersistentChipState.BindInitial(initialHp, initialMax);
        entry.StaggerSeed = (++_staggerCounter) & 0x7FFF;

        int newIdx = _activeEntries.Count;
        _activeEntries.Add(entry);
        _indexByEntityId[entityId] = newIdx;
        _entityIdByOwnerId[ownerId] = entityId;
    }

    public void RegisterOrUpdateSeagull(Seagull? seagull)
    {
        if (seagull == null || seagull.entityComponent == null || seagull.entityComponent.stat_health == null)
        {
            return;
        }

        Network_Entity entity = seagull.entityComponent;
        Stat_Health stat = entity.stat_health;
        CreatureDescriptor descriptor = CreatureCatalog.ResolveSeagull();
        SpeciesBehaviorProfile profile = SpeciesProfileCatalog.Resolve(descriptor.SpeciesCode);

        int entityId = entity.GetInstanceID();
        int ownerId = seagull.GetInstanceID();
        float scale = seagull.transform.lossyScale.y > 0.05f ? seagull.transform.lossyScale.y : 1f;
        float measuredHeight = MeasureBodyLocalTopHeight(seagull.transform, entity);
        float verticalOffset = descriptor.ClampMeasuredHeight(measuredHeight, scale);
        Renderer? cachedRenderer = ResolvePrimaryRenderer(seagull.transform, entity);

        if (_indexByEntityId.TryGetValue(entityId, out int existingIdx))
        {
            TrackedMobEntry existing = _activeEntries[existingIdx];
            existing.OwnerBehaviourInstanceId = ownerId;
            existing.Entity = entity;
            existing.HealthStat = stat;
            existing.RootTransform = seagull.transform;
            existing.CachedRenderer = cachedRenderer;
            existing.SeagullBehaviour = seagull;
            existing.Descriptor = descriptor;
            existing.Profile = profile;
            existing.VerticalAnchorOffset = verticalOffset;
            _entityIdByOwnerId[ownerId] = entityId;
            return;
        }

        TrackedMobEntry entry = RentEntry();
        entry.EntityInstanceId = entityId;
        entry.OwnerBehaviourInstanceId = ownerId;
        entry.Entity = entity;
        entry.HealthStat = stat;
        entry.RootTransform = seagull.transform;
        entry.CachedRenderer = cachedRenderer;
        entry.AiBehaviour = null;
        entry.DomesticBehaviour = null;
        entry.RoachBehaviour = null;
        entry.StateMachine = null;
        entry.SeagullBehaviour = seagull;
        entry.Descriptor = descriptor;
        entry.Profile = profile;
        entry.VerticalAnchorOffset = verticalOffset;

        float initialHp = stat.Value;
        float initialMax = MathF.Max(stat.Max, initialHp);
        entry.LastObservedHp = initialHp;
        entry.ObservedPeakHp = initialMax;
        entry.PersistentChipState.BindInitial(initialHp, initialMax);
        entry.StaggerSeed = (++_staggerCounter) & 0x7FFF;

        int newIdx = _activeEntries.Count;
        _activeEntries.Add(entry);
        _indexByEntityId[entityId] = newIdx;
        _entityIdByOwnerId[ownerId] = entityId;
    }

    /// <summary>
    /// Hem pozitif hasar (<paramref name="damage"/> &gt; 0) hem negatif iyileşme (<paramref name="damage"/> &lt; 0,
    /// ör. <c>BuffManager</c> veya Boss iyileşme fazı) olaylarını anında kalıcı <see cref="DamageChipState"/> içine işler.
    /// İlk darbede dahi vuruş öncesi can değerinden tohumlama yaparak ilk-darbe chip kaybını %100 önler.
    /// </summary>
    public void NotifyEntityDamaged(Network_Entity? entity, float damage, float unscaledNow, float chipHoldSeconds)
    {
        if (entity == null || MathF.Abs(damage) <= 0.0001f || entity.entityType == EntityType.Player)
        {
            return;
        }

        int entityId = entity.GetInstanceID();
        if (!_indexByEntityId.TryGetValue(entityId, out int idx))
        {
            AI_NetworkBehaviour? ai = entity.GetComponentInParent<AI_NetworkBehaviour>();
            if (ai != null)
            {
                RegisterOrUpdateAi(ai);
            }
            else
            {
                Seagull? seagull = entity.GetComponentInParent<Seagull>();
                if (seagull != null)
                {
                    RegisterOrUpdateSeagull(seagull);
                }
            }

            if (!_indexByEntityId.TryGetValue(entityId, out idx))
            {
                return;
            }
        }

        TrackedMobEntry entry = _activeEntries[idx];
        Stat_Health? stat = entry.HealthStat;
        if (stat == null)
        {
            return;
        }

        float currentHp = MathF.Max(0f, stat.Value);
        if (currentHp > entry.ObservedPeakHp)
        {
            entry.ObservedPeakHp = currentHp;
        }

        float maxHp = entry.ResolveEffectiveMaxHp(stat.Max);

        if (damage > 0f)
        {
            entry.LastDamagedUnscaledTime = unscaledNow;
            float preHitHp = entry.LastObservedHp > currentHp
                ? entry.LastObservedHp
                : MathF.Min(maxHp, currentHp + damage);

            if (preHitHp > entry.ObservedPeakHp)
            {
                entry.ObservedPeakHp = preHitHp;
                maxHp = entry.ResolveEffectiveMaxHp(stat.Max);
            }

            entry.PersistentChipState.PreSeedAndObserveDamage(
                preHitHp,
                currentHp,
                maxHp,
                holdSeconds: chipHoldSeconds);

            if (preHitHp > 0f && currentHp <= 0f)
            {
                entry.DeathLingerTimer = TrackedMobEntry.DeathLingerDurationSeconds;
            }
            else if (currentHp > 0f)
            {
                entry.DeathLingerTimer = 0f;
            }
        }
        else
        {
            // Negatif damage = iyileşme (ör. BuffManager.HandleBuffs veya Boss beslenme)
            entry.DeathLingerTimer = 0f;
            entry.PersistentChipState.ObserveHealth(currentHp, maxHp, holdSeconds: chipHoldSeconds);
        }

        entry.LastObservedHp = currentHp;
    }

    public int UnregisterByOwnerId(int ownerInstanceId)
    {
        if (!_entityIdByOwnerId.TryGetValue(ownerInstanceId, out int entityId))
        {
            return 0;
        }

        _entityIdByOwnerId.Remove(ownerInstanceId);
        RemoveByEntityId(entityId);
        return entityId;
    }

    public void RemoveAtSwapBack(int index)
    {
        if ((uint)index >= (uint)_activeEntries.Count)
        {
            return;
        }

        TrackedMobEntry victim = _activeEntries[index];
        int victimEntityId = victim.EntityInstanceId;
        int victimOwnerId = victim.OwnerBehaviourInstanceId;

        _indexByEntityId.Remove(victimEntityId);
        if (victimOwnerId != 0)
        {
            _entityIdByOwnerId.Remove(victimOwnerId);
        }

        int lastIdx = _activeEntries.Count - 1;
        if (index != lastIdx)
        {
            TrackedMobEntry moved = _activeEntries[lastIdx];
            _activeEntries[index] = moved;
            _indexByEntityId[moved.EntityInstanceId] = index;
        }

        _activeEntries.RemoveAt(lastIdx);
        ReturnEntry(victim);
    }

    public void RemoveByEntityId(int entityId)
    {
        if (_indexByEntityId.TryGetValue(entityId, out int index))
        {
            RemoveAtSwapBack(index);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < _activeEntries.Count; i++)
        {
            ReturnEntry(_activeEntries[i]);
        }

        _activeEntries.Clear();
        _indexByEntityId.Clear();
        _entityIdByOwnerId.Clear();
    }

    /// <summary>
    /// Yalnızca mod çalışma zamanında sonradan etkinleştirildiğinde bir kez çağrılır (Update/LateUpdate içinde ASLA çağrılmaz).
    /// </summary>
    public void BootstrapExistingSceneEntitiesOnce()
    {
        try
        {
            AI_NetworkBehaviour[] existingAis = UnityEngine.Object.FindObjectsOfType<AI_NetworkBehaviour>();
            if (existingAis != null)
            {
                for (int i = 0; i < existingAis.Length; i++)
                {
                    RegisterOrUpdateAi(existingAis[i]);
                }
            }

            Seagull[] existingSeagulls = UnityEngine.Object.FindObjectsOfType<Seagull>();
            if (existingSeagulls != null)
            {
                for (int i = 0; i < existingSeagulls.Length; i++)
                {
                    RegisterOrUpdateSeagull(existingSeagulls[i]);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Mevcut yaratiklar taranirken hata: {ex.Message}");
        }
    }

    private static void PopulateAiComponents(
        TrackedMobEntry target,
        AI_NetworkBehaviour ai,
        Network_Entity entity,
        Stat_Health stat,
        CreatureDescriptor descriptor,
        SpeciesBehaviorProfile profile,
        float verticalOffset)
    {
        target.Entity = entity;
        target.HealthStat = stat;
        target.RootTransform = ai.transform;
        target.AiBehaviour = ai;
        target.DomesticBehaviour = ai as AI_NetworkBehaviour_Domestic;
        target.RoachBehaviour = ai as AI_NetworkBehaviour_Roach;
        target.SeagullBehaviour = null;
        target.Descriptor = descriptor;
        target.Profile = profile;
        target.VerticalAnchorOffset = verticalOffset;

        // Tüm durum makinesi referansları YALNIZCA kayıt anında 1 kez önbelleklenir (LateUpdate = 0 GetComponent)
        AI_StateMachine? sm = ai.GetComponent<AI_StateMachine>() ?? ai.GetComponentInChildren<AI_StateMachine>();
        target.StateMachine = sm;
        target.SharkStateMachine = sm as AI_StateMachine_Shark;
        target.HyenaBossStateMachine = sm as AI_StateMachine_HyenaBoss;
        target.BossVarunaStateMachine = sm as AI_StateMachine_Boss_Varuna;
        target.PufferStateMachine = sm as AI_StateMachine_PufferFish;
        target.StoneBirdStateMachine = sm as AI_StateMachine_StoneBird;
        target.BearStateMachine = sm as AI_StateMachine_Bear;
        target.BoarStateMachine = sm as AI_StateMachine_Boar;

        Renderer? renderer = ResolvePrimaryRenderer(ai.transform, entity);
        if (renderer == null && sm is AI_StateMachine_AnglerFish angler && angler.rend != null)
        {
            renderer = angler.rend;
        }

        target.CachedRenderer = renderer;
    }

    private static Renderer? ResolvePrimaryRenderer(Transform root, Network_Entity entity)
    {
        if (entity.renderer != null)
        {
            return entity.renderer;
        }

        SkinnedMeshRenderer? skinned = root.GetComponentInChildren<SkinnedMeshRenderer>();
        if (skinned != null)
        {
            return skinned;
        }

        return root.GetComponentInChildren<MeshRenderer>();
    }

    private static float MeasureBodyLocalTopHeight(Transform root, Network_Entity entity)
    {
        float rootY = root.position.y;
        float bestHeight = 0f;

        CharacterController? cc = root.GetComponentInChildren<CharacterController>();
        if (cc != null && cc.enabled)
        {
            float scaleY = Mathf.Abs(cc.transform.lossyScale.y);
            float topWorldY = cc.transform.position.y + (cc.center.y + cc.height * 0.5f) * scaleY;
            float h = topWorldY - rootY;
            if (h > bestHeight && h < 6.0f)
            {
                bestHeight = h;
            }
        }

        Collider[]? colliders = root.GetComponentsInChildren<Collider>();
        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col == null || !col.enabled || col.isTrigger)
                {
                    continue;
                }

                Bounds b = col.bounds;
                if (b.size.y <= 0.05f || b.size.x > 12f || b.size.z > 12f || b.size.y > 6.5f)
                {
                    continue;
                }

                float top = b.max.y - rootY;
                if (top > bestHeight && top <= 5.5f)
                {
                    bestHeight = top;
                }
            }
        }

        if (bestHeight <= 0.1f && entity.renderer != null)
        {
            Bounds rb = entity.renderer.bounds;
            float top = rb.max.y - rootY;
            if (top > 0.1f && top <= 5.5f)
            {
                bestHeight = top;
            }
        }

        return bestHeight;
    }

    private TrackedMobEntry RentEntry()
    {
        if (_entryPool.Count > 0)
        {
            TrackedMobEntry pooled = _entryPool.Pop();
            pooled.Reset();
            return pooled;
        }

        return new TrackedMobEntry();
    }

    private void ReturnEntry(TrackedMobEntry entry)
    {
        entry.Reset();
        if (_entryPool.Count < 128)
        {
            _entryPool.Push(entry);
        }
    }
}
