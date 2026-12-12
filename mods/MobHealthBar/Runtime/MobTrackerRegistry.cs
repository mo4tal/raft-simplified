using System;
using System.Collections.Generic;
using RaftSimplified.MobHealthBar.Core;
using UnityEngine;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Sahnede canlı olan tek bir yaratığın önbellekli bileşen referansları ve görüş hattı (LoS) durumu.
/// </summary>
internal sealed class TrackedMobEntry
{
    public int EntityInstanceId;
    public int OwnerBehaviourInstanceId;
    public Network_Entity? Entity;
    public Stat_Health? HealthStat;
    public Transform? RootTransform;
    public AI_NetworkBehaviour? AiBehaviour;
    public AI_NetworkBehaviour_Domestic? DomesticBehaviour;
    public Seagull? SeagullBehaviour;

    public CreatureDescriptor Descriptor;
    public float VerticalAnchorOffset;
    public float LastDamagedUnscaledTime = -9999f;
    public float LastObservedHp = -1f;

    // Kademeli (round-robin) görüş hattı (Linecast) önbelleği
    public bool IsOccluded;
    public float OcclusionVisibility = 1f;
    public int LastOcclusionCheckFrame = -999;
    public int StaggerSeed;

    // Evcil hayvan özel isim etiketi önbelleği (2 saniyede bir hafif kontrol)
    public string? CustomPetName;
    public string? LastRawPetTag;
    public float NextPetNameCheckTime;

    public void Reset()
    {
        EntityInstanceId = 0;
        OwnerBehaviourInstanceId = 0;
        Entity = null;
        HealthStat = null;
        RootTransform = null;
        AiBehaviour = null;
        DomesticBehaviour = null;
        SeagullBehaviour = null;
        Descriptor = default;
        VerticalAnchorOffset = 1.2f;
        LastDamagedUnscaledTime = -9999f;
        LastObservedHp = -1f;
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

        if (_indexByEntityId.TryGetValue(entityId, out int existingIdx))
        {
            TrackedMobEntry existing = _activeEntries[existingIdx];
            existing.OwnerBehaviourInstanceId = ownerId;
            existing.Entity = entity;
            existing.HealthStat = stat;
            existing.RootTransform = ai.transform;
            existing.AiBehaviour = ai;
            existing.DomesticBehaviour = ai as AI_NetworkBehaviour_Domestic;
            existing.Descriptor = descriptor;
            existing.VerticalAnchorOffset = verticalOffset;
            _entityIdByOwnerId[ownerId] = entityId;
            return;
        }

        TrackedMobEntry entry = RentEntry();
        entry.EntityInstanceId = entityId;
        entry.OwnerBehaviourInstanceId = ownerId;
        entry.Entity = entity;
        entry.HealthStat = stat;
        entry.RootTransform = ai.transform;
        entry.AiBehaviour = ai;
        entry.DomesticBehaviour = ai as AI_NetworkBehaviour_Domestic;
        entry.SeagullBehaviour = null;
        entry.Descriptor = descriptor;
        entry.VerticalAnchorOffset = verticalOffset;
        entry.LastObservedHp = stat.Value;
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

        int entityId = entity.GetInstanceID();
        int ownerId = seagull.GetInstanceID();
        float scale = seagull.transform.lossyScale.y > 0.05f ? seagull.transform.lossyScale.y : 1f;
        float measuredHeight = MeasureBodyLocalTopHeight(seagull.transform, entity);
        float verticalOffset = descriptor.ClampMeasuredHeight(measuredHeight, scale);

        if (_indexByEntityId.TryGetValue(entityId, out int existingIdx))
        {
            TrackedMobEntry existing = _activeEntries[existingIdx];
            existing.OwnerBehaviourInstanceId = ownerId;
            existing.Entity = entity;
            existing.HealthStat = stat;
            existing.RootTransform = seagull.transform;
            existing.SeagullBehaviour = seagull;
            existing.Descriptor = descriptor;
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
        entry.AiBehaviour = null;
        entry.DomesticBehaviour = null;
        entry.SeagullBehaviour = seagull;
        entry.Descriptor = descriptor;
        entry.VerticalAnchorOffset = verticalOffset;
        entry.LastObservedHp = stat.Value;
        entry.StaggerSeed = (++_staggerCounter) & 0x7FFF;

        int newIdx = _activeEntries.Count;
        _activeEntries.Add(entry);
        _indexByEntityId[entityId] = newIdx;
        _entityIdByOwnerId[ownerId] = entityId;
    }

    public void NotifyEntityDamaged(Network_Entity? entity, float damage, float unscaledNow)
    {
        if (entity == null || damage <= 0f || entity.entityType == EntityType.Player)
        {
            return;
        }

        int entityId = entity.GetInstanceID();
        if (!_indexByEntityId.TryGetValue(entityId, out int idx))
        {
            // Savunma derinliği: herhangi bir nedenle henüz kaydedilmemiş bir yaratık hasar alırsa tek seferlik kaydet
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

        _activeEntries[idx].LastDamagedUnscaledTime = unscaledNow;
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

    private static float MeasureBodyLocalTopHeight(Transform root, Network_Entity entity)
    {
        float rootY = root.position.y;
        float bestHeight = 0f;

        // 1. CharacterController varsa en kararlı fiziksel kapsül tavanını verir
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

        // 2. Fiziksel (trigger olmayan) Collider'lar (yalnızca spawn anında 1 kez ölçülür)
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

        // 3. Network_Entity ana mesh renderer yedeği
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
