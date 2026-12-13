using System;
using System.Collections.Generic;
using FMODUnity;
using HarmonyLib;
using RaftSimplified.HarvestEverything.Core;
using Steamworks;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Çevre nesnesi vuruş işleme, bileşen tabanlı alet/seviye çözümü, doğal FMOD ses ve parçacık havuzu,
/// sıfır-tahsisli (0 B/frame) vuruş/küçülme animasyonları, ada sıfırlama geri yükleyicisi ve co-op kırılma eşleyicisi.
/// </summary>
internal static class HarvestRuntimeController
{
    public const float CloseHookScrapeMaxRange = 3.35f;

    private enum TweenKind : byte
    {
        None = 0,
        HitPulse = 1,
        BreakShrink = 2,
    }

    private struct PropTween
    {
        public TweenKind Kind;
        public int TargetId;
        public Transform? Target;
        public Landmark? OwningLandmark;
        public Vector3 OriginalScale;
        public float Elapsed;
        public float Duration;
    }

    private readonly struct DeactivatedPropRecord
    {
        public readonly GameObject TargetObject;
        public readonly Transform TargetTransform;
        public readonly Vector3 OriginalScale;
        public readonly int InstanceId;

        public DeactivatedPropRecord(GameObject targetObject, Transform targetTransform, Vector3 originalScale, int instanceId)
        {
            TargetObject = targetObject;
            TargetTransform = targetTransform;
            OriginalScale = originalScale;
            InstanceId = instanceId;
        }
    }

    private readonly struct CachedToolIdentity
    {
        public readonly HarvestToolKind Kind;
        public readonly HarvestToolTier Tier;

        public CachedToolIdentity(HarvestToolKind kind, HarvestToolTier tier)
        {
            Kind = kind;
            Tier = tier;
        }
    }

    private static readonly AccessTools.FieldRef<UseItemController, ItemConnection?> UseItemActiveObjectRef =
        AccessTools.FieldRefAccess<UseItemController, ItemConnection?>("activeObject");

    private static readonly AccessTools.FieldRef<Axe, StudioEventEmitter?> AxeSoundEmitterRef =
        AccessTools.FieldRefAccess<Axe, StudioEventEmitter?>("axeSoundEmitter");

    private static readonly AccessTools.FieldRef<Hook, StudioEventEmitter?> HookGatherEmitterRef =
        AccessTools.FieldRefAccess<Hook, StudioEventEmitter?>("eventEmitter_gather");

    private static readonly AccessTools.FieldRef<Shovel, ParticleSystem?> ShovelDirtParticlesRef =
        AccessTools.FieldRefAccess<Shovel, ParticleSystem?>("dirtParticles");

    private const int MaxActiveTweens = 24;
    private const float HitPulseDuration = 0.11f;
    private const float BreakShrinkDuration = 0.16f;

    private static readonly PropTween[] ActiveTweens = new PropTween[MaxActiveTweens];
    private static int _activeTweenCount;

    private static readonly Dictionary<int, List<DeactivatedPropRecord>> DeactivatedByLandmark = new(16);
    private static readonly List<DeactivatedPropRecord> UnparentedDeactivatedProps = new(32);
    private static readonly Collider[] RemoteSyncColliderBuffer = new Collider[24];
    private static readonly Dictionary<int, CachedToolIdentity> ToolIdentityCache = new(16);

    private static bool _harvestModeInitialized;
    private static bool _harvestModeActive = true;
    private static int _cachedHarvestMask;
    private static bool _cachedHarvestMaskInitialized;

    // Doğrulanmış vanilla FMOD EventReference ve PoolManager önbellekleri (oturum başına tek seferlik çözüm)
    private static bool _audioRefsProbed;
    private static EventReference _cachedAxeHitSound;
    private static EventReference _cachedHookGatherSound;
    private static EventReference _cachedShovelDigSound;
    private static EventReference _cachedShearSnipSound;
    private static EventReference _cachedImpactSound;

    private static bool _particlePoolsProbed;
    private static bool _hasReefPickPool;
    private static bool _hasTreeBreakPool;
    private static bool _hasStoneBreakPool;
    private static bool _hasDeflectPool;

    public static HarvestSessionTracker SessionTracker { get; } = new(
        maxClassificationCacheEntries: 2048,
        maxActiveSessions: 512,
        sessionTimeoutSeconds: 180f);

    public static bool IsHarvestModeActive
    {
        get
        {
            if (!_harvestModeInitialized && Plugin.Settings != null)
            {
                _harvestModeActive = Plugin.Settings.CachedDefaultHarvestModeActive;
                _harvestModeInitialized = true;
            }

            return _harvestModeActive;
        }
    }

    public static bool ToggleHarvestMode()
    {
        _harvestModeActive = !IsHarvestModeActive;
        _harvestModeInitialized = true;
        return _harvestModeActive;
    }

    public static bool CanHarvestRightNow()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled)
        {
            return false;
        }

        if (Raft_Network.InMenuScene || SaveAndLoad.IsGameLoading || CanvasHelper.ActiveMenu != MenuType.None)
        {
            return false;
        }

        if (!IsHarvestModeActive)
        {
            return false;
        }

        KeyCode modifier = Plugin.Settings.CachedRequireModifierKey;
        if (modifier != KeyCode.None && !Input.GetKey(modifier))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Eldeki aleti önce aktif Unity bileşeninden (Axe, Machete, Shovel, Hook, ResourceCollector_Shear),
    /// yedek olarak Item_Base.UniqueName üzerinden çözer ve UniqueIndex bazında önbelleğe alır (0 B/frame).
    /// </summary>
    public static bool TryResolveHeldTool(
        Network_Player? localPlayer,
        out HarvestToolKind toolKind,
        out HarvestToolTier toolTier)
    {
        toolKind = HarvestToolKind.None;
        toolTier = HarvestToolTier.Standard;

        if (localPlayer == null)
        {
            return false;
        }

        PlayerItemManager? itemMgr = localPlayer.PlayerItemManager;
        if ((object?)itemMgr == null || itemMgr.useItemController == null)
        {
            return false;
        }

        UseItemController controller = itemMgr.useItemController;
        Item_Base? heldItem = controller.GetCurrentItemInHand();
        if ((object?)heldItem == null || heldItem == null)
        {
            return false;
        }

        int uniqueIndex = heldItem.UniqueIndex;
        if (ToolIdentityCache.TryGetValue(uniqueIndex, out CachedToolIdentity cached))
        {
            toolKind = cached.Kind;
            toolTier = cached.Tier;
            return toolKind != HarvestToolKind.None;
        }

        HarvestToolKind resolvedKind = HarvestToolKind.None;
        ItemConnection? activeConn = UseItemActiveObjectRef(controller);
        GameObject? activeObj = activeConn != null ? activeConn.obj : null;
        if (activeObj != null)
        {
            if (activeObj.GetComponent<Axe>() != null || activeObj.GetComponentInChildren<Axe>(true) != null)
            {
                resolvedKind = HarvestToolKind.Axe;
            }
            else if (activeObj.GetComponent<Machete>() != null || activeObj.GetComponentInChildren<Machete>(true) != null)
            {
                resolvedKind = HarvestToolKind.Machete;
            }
            else if (activeObj.GetComponent<Shovel>() != null || activeObj.GetComponentInChildren<Shovel>(true) != null)
            {
                resolvedKind = HarvestToolKind.Shovel;
            }
            else if (activeObj.GetComponent<Hook>() != null || activeObj.GetComponentInChildren<Hook>(true) != null)
            {
                resolvedKind = HarvestToolKind.Hook;
            }
            else if (activeObj.GetComponent<ResourceCollector_Shear>() != null ||
                     activeObj.GetComponentInChildren<ResourceCollector_Shear>(true) != null)
            {
                resolvedKind = HarvestToolKind.Shears;
            }
        }

        string uniqueName = heldItem.UniqueName ?? string.Empty;
        if (resolvedKind == HarvestToolKind.None)
        {
            if (uniqueName.StartsWith("Axe", StringComparison.OrdinalIgnoreCase))
            {
                resolvedKind = HarvestToolKind.Axe;
            }
            else if (string.Equals(uniqueName, "Machete", StringComparison.OrdinalIgnoreCase))
            {
                resolvedKind = HarvestToolKind.Machete;
            }
            else if (uniqueName.StartsWith("Shovel", StringComparison.OrdinalIgnoreCase))
            {
                resolvedKind = HarvestToolKind.Shovel;
            }
            else if (uniqueName.StartsWith("Hook_", StringComparison.OrdinalIgnoreCase))
            {
                resolvedKind = HarvestToolKind.Hook;
            }
            else if (uniqueName.StartsWith("Shear", StringComparison.OrdinalIgnoreCase))
            {
                resolvedKind = HarvestToolKind.Shears;
            }
        }

        HarvestToolTier resolvedTier = HarvestYieldCalculator.ResolveToolTierFromUniqueName(uniqueName);
        ToolIdentityCache[uniqueIndex] = new CachedToolIdentity(resolvedKind, resolvedTier);

        toolKind = resolvedKind;
        toolTier = resolvedTier;
        return resolvedKind != HarvestToolKind.None;
    }

    public static HarvestToolTier ResolveHeldToolTier(Network_Player? localPlayer)
    {
        if (TryResolveHeldTool(localPlayer, out _, out HarvestToolTier tier))
        {
            return tier;
        }

        return HarvestToolTier.Standard;
    }

    public static float GetEffectiveCloseHookRange()
    {
        if (Plugin.Settings == null)
        {
            return CloseHookScrapeMaxRange;
        }

        return Mathf.Min(CloseHookScrapeMaxRange, Plugin.Settings.CachedHarvestRange);
    }

    public static bool TryInspectCollider(
        Collider? hitCollider,
        HarvestToolKind heldTool,
        out Transform? propRoot,
        out HarvestClassificationResult? classification,
        out int remainingHits,
        out int totalHits)
    {
        propRoot = null;
        classification = null;
        remainingHits = 0;
        totalHits = 0;

        if (hitCollider == null || Plugin.Settings == null)
        {
            return false;
        }

        propRoot = TargetHierarchyResolver.ResolvePropRoot(hitCollider);
        if (propRoot == null || !propRoot.gameObject.activeInHierarchy)
        {
            return false;
        }

        int targetId = propRoot.GetInstanceID();
        if (IsBreakingTweenActive(targetId))
        {
            return false;
        }

        classification = GetOrClassifyTarget(propRoot, hitCollider);
        if (classification == null || !classification.IsHarvestable)
        {
            return false;
        }

        ToolCompatibilityMode toolMode = Plugin.Settings.CachedBalanceOptions.ToolMode;
        if (!HarvestYieldCalculator.IsToolCompatible(heldTool, classification.MaterialKind, toolMode))
        {
            return false;
        }

        SessionTracker.GetTargetProgress(
            targetId,
            classification,
            Time.unscaledTime,
            out remainingHits,
            out totalHits);

        return true;
    }

    public static bool TryProcessToolHit(
        Network_Player? localPlayer,
        HarvestToolKind toolKind,
        RaycastHit hit,
        bool vanillaAlreadyConsumedDurability,
        Axe? axeInstance = null,
        Shovel? shovelInstance = null,
        Hook? hookInstance = null,
        ResourceCollector_Shear? shearInstance = null,
        HarvestToolTier? explicitTier = null)
    {
        if (localPlayer == null || !localPlayer.IsLocalPlayer || localPlayer.Inventory == null)
        {
            return false;
        }

        if (!CanHarvestRightNow())
        {
            return false;
        }

        Collider? hitCollider = hit.collider;
        if (!TryInspectCollider(
                hitCollider,
                toolKind,
                out Transform? propRoot,
                out HarvestClassificationResult? classification,
                out _,
                out int totalHits) ||
            propRoot == null ||
            classification == null)
        {
            return false;
        }

        HarvestToolTier tier = explicitTier ?? ResolveHeldToolTier(localPlayer);
        int hitPower = HarvestYieldCalculator.CalculateHitPower(
            toolKind,
            tier,
            classification.MaterialKind,
            totalHits,
            Plugin.Settings.CachedEnableToolTierScaling);

        int targetId = propRoot.GetInstanceID();
        Vector3 localSeedPos = propRoot.localPosition;
        uint deterministicSeed = ComputePropSeed(propRoot.name, localSeedPos);

        HarvestHitOutcome outcome = SessionTracker.RegisterHit(
            targetId,
            classification,
            Plugin.Settings.CachedBalanceOptions.YieldMultiplier,
            deterministicSeed,
            Time.unscaledTime,
            hitPower);

        if (outcome.GrantedItems.Count > 0)
        {
            SafeHarvestGranter.GrantItemsChunked(localPlayer.Inventory, outcome.GrantedItems, localPlayer);
        }

        HandleToolDurability(localPlayer.Inventory, vanillaAlreadyConsumedDurability);
        PlayTactileHitFeedback(
            localPlayer,
            toolKind,
            classification.MaterialKind,
            hit,
            outcome.IsBroken,
            axeInstance,
            shovelInstance,
            hookInstance,
            shearInstance);

        Landmark? owningLandmark = propRoot.GetComponentInParent<Landmark>();
        if (outcome.IsBroken)
        {
            DeactivateOrShrinkBrokenProp(propRoot, owningLandmark);
            TryBroadcastPropBreakSync(localPlayer, propRoot, owningLandmark);
        }
        else if (Plugin.Settings.CachedEnableHitPulseAndShrink)
        {
            StartHitPulse(propRoot);
        }

        HarvestHudController.NotifyTargetHit(targetId, outcome);
        return true;
    }

    public static void TickTweens(float unscaledDeltaTime)
    {
        if (_activeTweenCount <= 0)
        {
            return;
        }

        float dt = Mathf.Clamp(unscaledDeltaTime, 0f, 0.1f);
        for (int i = _activeTweenCount - 1; i >= 0; i--)
        {
            ref PropTween tw = ref ActiveTweens[i];
            if (tw.Target == null || tw.Kind == TweenKind.None)
            {
                RemoveTweenAt(i);
                continue;
            }

            tw.Elapsed += dt;
            float t = tw.Duration > 0.0001f ? Mathf.Clamp01(tw.Elapsed / tw.Duration) : 1f;

            if (tw.Kind == TweenKind.HitPulse)
            {
                if (t >= 1f)
                {
                    tw.Target.localScale = tw.OriginalScale;
                    RemoveTweenAt(i);
                }
                else
                {
                    float pulse = 1f - 0.065f * Mathf.Sin(t * Mathf.PI);
                    tw.Target.localScale = tw.OriginalScale * pulse;
                }
            }
            else if (tw.Kind == TweenKind.BreakShrink)
            {
                if (t >= 1f)
                {
                    FinalizePropDeactivation(tw.Target, tw.OwningLandmark, tw.OriginalScale);
                    RemoveTweenAt(i);
                }
                else
                {
                    float eased = 1f - (t * t);
                    float scaleFactor = Mathf.Lerp(0.12f, 1f, eased);
                    tw.Target.localScale = tw.OriginalScale * scaleFactor;
                }
            }
        }
    }

    public static void OnLandmarkReset(Landmark? landmark)
    {
        if (landmark == null)
        {
            return;
        }

        int landmarkId = landmark.GetInstanceID();
        if (!DeactivatedByLandmark.TryGetValue(landmarkId, out List<DeactivatedPropRecord>? records) || records == null)
        {
            return;
        }

        for (int i = 0; i < records.Count; i++)
        {
            DeactivatedPropRecord rec = records[i];
            SessionTracker.RemoveTarget(rec.InstanceId);
            if (rec.TargetObject != null && rec.TargetTransform != null)
            {
                rec.TargetTransform.localScale = rec.OriginalScale;
                rec.TargetObject.SetActive(true);
            }
        }

        records.Clear();
    }

    public static void OnLandmarkRemoved(Landmark? landmark)
    {
        if (landmark == null)
        {
            return;
        }

        int landmarkId = landmark.GetInstanceID();
        if (DeactivatedByLandmark.TryGetValue(landmarkId, out List<DeactivatedPropRecord>? records) && records != null)
        {
            for (int i = 0; i < records.Count; i++)
            {
                SessionTracker.RemoveTarget(records[i].InstanceId);
            }

            DeactivatedByLandmark.Remove(landmarkId);
        }
    }

    public static void ResetWorldSession()
    {
        for (int i = 0; i < _activeTweenCount; i++)
        {
            ref PropTween tw = ref ActiveTweens[i];
            if (tw.Target != null)
            {
                tw.Target.localScale = tw.OriginalScale;
            }

            tw = default;
        }

        _activeTweenCount = 0;
        DeactivatedByLandmark.Clear();
        UnparentedDeactivatedProps.Clear();
        ToolIdentityCache.Clear();
        SessionTracker.ClearAll();
        TargetHierarchyResolver.ClearCache();
        HarvestHudController.ResetHudState();
        _harvestModeInitialized = false;
        _cachedHarvestMask = 0;
        _cachedHarvestMaskInitialized = false;
        _audioRefsProbed = false;
        _cachedAxeHitSound = default;
        _cachedHookGatherSound = default;
        _cachedShovelDigSound = default;
        _cachedShearSnipSound = default;
        _cachedImpactSound = default;
        _particlePoolsProbed = false;
        _hasReefPickPool = false;
        _hasTreeBreakPool = false;
        _hasStoneBreakPool = false;
        _hasDeflectPool = false;
    }

    public static void OnConfigUpdated()
    {
        SessionTracker.ClearClassificationCache();
        TargetHierarchyResolver.ClearCache();
    }

    public static LayerMask GetHarvestRaycastMask()
    {
        if (_cachedHarvestMaskInitialized && _cachedHarvestMask != 0)
        {
            return _cachedHarvestMask;
        }

        int baseMask = LayerMasks.MASK_IgnorePlayer.value;
        if (baseMask == 0)
        {
            baseMask = ~((1 << 2) | (1 << 4));
        }

        // LayerMasks.MASK_IgnorePlayer (0x000b7e33) Tree (15) ve Debris (27) katmanlarını
        // içermez; dekoratif ağaçlar ve sal/enkaz parçaları için bunları açıkça ekle.
        int treeLayer = LayerMask.NameToLayer("Tree");
        int debrisLayer = LayerMask.NameToLayer("Debris");
        int obstructionLayer = LayerMask.NameToLayer("Obstruction");
        baseMask |= (1 << 0) | (1 << 15) | (1 << 16) | (1 << 27);
        if (treeLayer >= 0) baseMask |= 1 << treeLayer;
        if (debrisLayer >= 0) baseMask |= 1 << debrisLayer;
        if (obstructionLayer >= 0) baseMask |= 1 << obstructionLayer;

        int uiLayer = LayerMask.NameToLayer("UI");
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        int excludeMask =
            LayerMasks.MASK_Water.value |
            LayerMasks.MASK_TransparentFX.value |
            LayerMasks.MASK_Players.value |
            LayerMasks.MASK_RemotePlayer.value |
            (1 << 2) |
            (1 << 4) |
            (1 << 5);
        if (uiLayer >= 0) excludeMask |= 1 << uiLayer;
        if (ignoreRaycastLayer >= 0) excludeMask |= 1 << ignoreRaycastLayer;

        _cachedHarvestMask = baseMask & ~excludeMask;
        _cachedHarvestMaskInitialized = _cachedHarvestMask != 0;
        return _cachedHarvestMask;
    }

    public static void ApplyRemotePropBreak(PropBreakSyncMessage msg)
    {
        if (WorldManager.AllLandmarks == null)
        {
            return;
        }

        Landmark? targetLandmark = null;
        for (int i = 0; i < WorldManager.AllLandmarks.Count; i++)
        {
            Landmark lm = WorldManager.AllLandmarks[i];
            if (lm != null && lm.isSpawned && lm.uniqueLandmarkIndex == msg.LandmarkUniqueIndex && lm.gameObject.activeInHierarchy)
            {
                targetLandmark = lm;
                break;
            }
        }

        if (targetLandmark == null)
        {
            return;
        }

        Vector3 approxLocal = new(
            msg.QuantizedLocalX * 0.01f,
            msg.QuantizedLocalY * 0.01f,
            msg.QuantizedLocalZ * 0.01f);

        Vector3 approxWorld = targetLandmark.transform.TransformPoint(approxLocal);
        int hitCount = Physics.OverlapSphereNonAlloc(
            approxWorld,
            2.5f,
            RemoteSyncColliderBuffer,
            GetHarvestRaycastMask(),
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = RemoteSyncColliderBuffer[i];
            RemoteSyncColliderBuffer[i] = null!;
            if (col == null)
            {
                continue;
            }

            Transform? candidateRoot = TargetHierarchyResolver.ResolvePropRoot(col);
            if (candidateRoot == null || !candidateRoot.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector3 candidateLocal = Helper.GetLocalPositionComparedToRoot(targetLandmark.transform, candidateRoot);
            if (!HarvestSyncProtocol.MatchesLocalPosition(
                    msg,
                    candidateRoot.name,
                    candidateLocal.x,
                    candidateLocal.y,
                    candidateLocal.z))
            {
                continue;
            }

            HarvestClassificationResult classification = GetOrClassifyTarget(candidateRoot, col);
            if (classification.IsHarvestable)
            {
                for (int clearIdx = i + 1; clearIdx < hitCount; clearIdx++)
                {
                    RemoteSyncColliderBuffer[clearIdx] = null!;
                }

                DeactivateOrShrinkBrokenProp(candidateRoot, targetLandmark);
                return;
            }
        }
    }

    private static HarvestClassificationResult GetOrClassifyTarget(Transform propRoot, Collider? hitCollider)
    {
        int targetId = propRoot.GetInstanceID();
        if (SessionTracker.TryGetCachedClassification(targetId, out HarvestClassificationResult? cached) &&
            cached != null)
        {
            return cached;
        }

        TargetInspectionSnapshot snapshot = TargetHierarchyResolver.BuildSnapshot(propRoot, hitCollider);
        HarvestClassificationResult evaluated = HarvestSafetyClassifier.Classify(
            snapshot,
            Plugin.Settings.CachedSafetyOptions,
            Plugin.Settings.CachedBalanceOptions);

        SessionTracker.StoreClassification(targetId, evaluated);
        return evaluated;
    }

    private static void HandleToolDurability(PlayerInventory inventory, bool vanillaAlreadyConsumedDurability)
    {
        bool shouldConsume = Plugin.Settings.CachedConsumeToolDurability;
        if (shouldConsume)
        {
            if (!vanillaAlreadyConsumedDurability)
            {
                inventory.RemoveDurabillityFromHotSlot(1);
            }
        }
        else if (vanillaAlreadyConsumedDurability)
        {
            Slot? selectedSlot = inventory.GetSelectedHotbarSlot();
            if (selectedSlot != null &&
                !selectedSlot.IsEmpty &&
                selectedSlot.itemInstance != null &&
                selectedSlot.itemInstance.BaseItemMaxUses > 1 &&
                selectedSlot.itemInstance.Uses < selectedSlot.itemInstance.BaseItemMaxUses)
            {
                selectedSlot.IncrementUses(1);
            }
        }
    }

    private static void EnsureAudioAndParticleCaches(Network_Player localPlayer)
    {
        if (!_audioRefsProbed)
        {
            _audioRefsProbed = true;
            try
            {
                UseItemController? ctrl = localPlayer.PlayerItemManager != null
                    ? localPlayer.PlayerItemManager.useItemController
                    : null;
                if (ctrl != null && ctrl.allConnections != null)
                {
                    for (int i = 0; i < ctrl.allConnections.Count; i++)
                    {
                        ItemConnection? conn = ctrl.allConnections[i];
                        GameObject? obj = conn != null ? conn.obj : null;
                        if (obj == null)
                        {
                            continue;
                        }

                        if (_cachedAxeHitSound.IsNull)
                        {
                            Axe? axe = obj.GetComponent<Axe>() ?? obj.GetComponentInChildren<Axe>(true);
                            if (axe != null)
                            {
                                StudioEventEmitter? emitter = AxeSoundEmitterRef(axe);
                                if (emitter != null && !emitter.EventReference.IsNull)
                                {
                                    _cachedAxeHitSound = emitter.EventReference;
                                }
                            }
                        }

                        if (_cachedHookGatherSound.IsNull || _cachedImpactSound.IsNull)
                        {
                            Hook? hook = obj.GetComponent<Hook>() ?? obj.GetComponentInChildren<Hook>(true);
                            if (hook != null)
                            {
                                if (_cachedHookGatherSound.IsNull)
                                {
                                    StudioEventEmitter? emitter = HookGatherEmitterRef(hook);
                                    if (emitter != null && !emitter.EventReference.IsNull)
                                    {
                                        _cachedHookGatherSound = emitter.EventReference;
                                    }
                                }

                                if (_cachedImpactSound.IsNull && hook.throwable != null && !hook.throwable.er_Impact.IsNull)
                                {
                                    _cachedImpactSound = hook.throwable.er_Impact;
                                }
                            }
                        }

                        if (_cachedShovelDigSound.IsNull)
                        {
                            Shovel? shovel = obj.GetComponent<Shovel>() ?? obj.GetComponentInChildren<Shovel>(true);
                            if (shovel != null && !shovel.er_DigDown.IsNull)
                            {
                                _cachedShovelDigSound = shovel.er_DigDown;
                            }
                        }

                        if (_cachedShearSnipSound.IsNull)
                        {
                            ResourceCollector_Shear? shear =
                                obj.GetComponent<ResourceCollector_Shear>() ??
                                obj.GetComponentInChildren<ResourceCollector_Shear>(true);
                            if (shear != null && !shear.er_shearUse.IsNull)
                            {
                                _cachedShearSnipSound = shear.er_shearUse;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogDebug($"Doğal FMOD ses referansı önbellekleme uyarısı: {ex.Message}");
            }
        }

        if (!_particlePoolsProbed)
        {
            PoolManager? poolMgr = ComponentManager<PoolManager>.Value;
            if (poolMgr != null)
            {
                _particlePoolsProbed = true;
                _hasReefPickPool = poolMgr.GetPoolByName("ReefPick") != null;
                _hasTreeBreakPool = poolMgr.GetPoolByName("Particle_TreeBreak") != null;
                _hasStoneBreakPool = poolMgr.GetPoolByName("Vulture_StoneBreak") != null;
                _hasDeflectPool = poolMgr.GetPoolByName("Particle_DamageDeflect") != null;
            }
        }
    }

    private static void PlayTactileHitFeedback(
        Network_Player localPlayer,
        HarvestToolKind toolKind,
        HarvestMaterialKind materialKind,
        RaycastHit hit,
        bool isBroken,
        Axe? axeInstance,
        Shovel? shovelInstance,
        Hook? hookInstance,
        ResourceCollector_Shear? shearInstance)
    {
        EnsureAudioAndParticleCaches(localPlayer);

        CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
        if (canvas != null)
        {
            canvas.SetAimCircleAnimationPulse();
        }

        HapticManager? haptics = SimpleMonoBehaviourSingleton<HapticManager>.Instance;
        if (haptics != null)
        {
            haptics.PlayOneShot(HapticEvent.Hit);
        }

        Quaternion hitRot = hit.normal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(hit.normal)
            : Quaternion.identity;

        // 1. Alet & malzeme uyumlu vuruş sesi + parçacığı (hiçbir alet sessiz kalmaz)
        switch (toolKind)
        {
            case HarvestToolKind.Axe:
                if (axeInstance != null &&
                    (materialKind == HarvestMaterialKind.Wood ||
                     materialKind == HarvestMaterialKind.Crate ||
                     materialKind == HarvestMaterialKind.Foliage ||
                     materialKind == HarvestMaterialKind.Fabric))
                {
                    axeInstance.PlayEffect(localPlayer.transform.parent, hit.point, hit.normal);
                }
                else
                {
                    if (axeInstance != null && _cachedHookGatherSound.IsNull)
                    {
                        axeInstance.PlayEffect(localPlayer.transform.parent, hit.point, hit.normal);
                    }
                    else
                    {
                        PlayMaterialImpactSound(materialKind, hit.point);
                    }

                    PlayMaterialHitParticles(materialKind, hit.point, hitRot);
                }

                break;

            case HarvestToolKind.Machete:
                PlayMaterialImpactSound(materialKind, hit.point);
                PlayMaterialHitParticles(materialKind, hit.point, hitRot);
                break;

            case HarvestToolKind.Shovel:
                if (shovelInstance != null && !shovelInstance.er_DigDown.IsNull)
                {
                    RuntimeManager.PlayOneShot(shovelInstance.er_DigDown, hit.point);
                }
                else
                {
                    PlayMaterialImpactSound(materialKind, hit.point);
                }

                bool playedShovelDirt = false;
                if (shovelInstance != null)
                {
                    ParticleSystem? dirtPs = ShovelDirtParticlesRef(shovelInstance);
                    if (dirtPs != null)
                    {
                        dirtPs.transform.position = hit.point;
                        dirtPs.transform.rotation = hitRot;
                        dirtPs.Play(withChildren: true);
                        playedShovelDirt = true;
                    }
                }

                if (!playedShovelDirt || materialKind == HarvestMaterialKind.Stone)
                {
                    PlayMaterialHitParticles(materialKind, hit.point, hitRot);
                }

                break;

            case HarvestToolKind.Hook:
                bool playedHookSound = false;
                if (hookInstance != null)
                {
                    StudioEventEmitter? gatherEmitter = HookGatherEmitterRef(hookInstance);
                    if (gatherEmitter != null)
                    {
                        gatherEmitter.Play();
                        playedHookSound = true;
                    }
                }

                if (!playedHookSound)
                {
                    PlayMaterialImpactSound(materialKind, hit.point);
                }

                PlayMaterialHitParticles(materialKind, hit.point, hitRot);
                break;

            case HarvestToolKind.Shears:
                if (shearInstance != null && !shearInstance.er_shearUse.IsNull)
                {
                    RuntimeManager.PlayOneShot(shearInstance.er_shearUse, hit.point);
                }
                else if (!_cachedShearSnipSound.IsNull)
                {
                    RuntimeManager.PlayOneShot(_cachedShearSnipSound, hit.point);
                }
                else
                {
                    PlayMaterialImpactSound(materialKind, hit.point);
                }

                PlayMaterialHitParticles(materialKind, hit.point, hitRot);
                break;
        }

        // 2. Kırılma anında malzeme uyumlu doğal kırılma sesi ve parçacık patlaması
        if (isBroken)
        {
            PlayMaterialBreakParticles(materialKind, hit.point, hitRot);

            if ((materialKind == HarvestMaterialKind.Foliage || materialKind == HarvestMaterialKind.Fabric) &&
                !_cachedShearSnipSound.IsNull)
            {
                RuntimeManager.PlayOneShot(_cachedShearSnipSound, hit.point);
            }
            else
            {
                SoundManager? soundMgr = ComponentManager<SoundManager>.Value;
                if (soundMgr != null)
                {
                    soundMgr.PlayBlockBreak(hit.point, withWaterSound: false);
                }
            }
        }
    }

    private static void PlayMaterialImpactSound(HarvestMaterialKind materialKind, Vector3 position)
    {
        EventReference primary = materialKind switch
        {
            HarvestMaterialKind.Wood or HarvestMaterialKind.Crate => _cachedAxeHitSound,
            HarvestMaterialKind.Foliage or HarvestMaterialKind.Fabric =>
                !_cachedShearSnipSound.IsNull ? _cachedShearSnipSound : _cachedAxeHitSound,
            HarvestMaterialKind.ClayAndCeramic =>
                !_cachedShovelDigSound.IsNull ? _cachedShovelDigSound : _cachedHookGatherSound,
            HarvestMaterialKind.Stone or HarvestMaterialKind.Metal or HarvestMaterialKind.TechScrap or
                HarvestMaterialKind.Glass or HarvestMaterialKind.Plastic =>
                !_cachedHookGatherSound.IsNull ? _cachedHookGatherSound : _cachedAxeHitSound,
            _ => _cachedAxeHitSound,
        };

        if (!primary.IsNull)
        {
            RuntimeManager.PlayOneShot(primary, position);
            return;
        }

        if (!_cachedAxeHitSound.IsNull)
        {
            RuntimeManager.PlayOneShot(_cachedAxeHitSound, position);
        }
        else if (!_cachedImpactSound.IsNull)
        {
            RuntimeManager.PlayOneShot(_cachedImpactSound, position);
        }
    }

    private static void PlayMaterialHitParticles(HarvestMaterialKind materialKind, Vector3 position, Quaternion rotation)
    {
        string? poolName = materialKind switch
        {
            HarvestMaterialKind.Metal or HarvestMaterialKind.TechScrap or HarvestMaterialKind.Glass =>
                _hasDeflectPool ? "Particle_DamageDeflect" : (_hasReefPickPool ? "ReefPick" : null),
            HarvestMaterialKind.Stone or HarvestMaterialKind.ClayAndCeramic =>
                _hasReefPickPool ? "ReefPick" : (_hasStoneBreakPool ? "Vulture_StoneBreak" : null),
            _ => _hasReefPickPool ? "ReefPick" : null,
        };

        if (!string.IsNullOrEmpty(poolName))
        {
            try
            {
                ParticleManager.PlaySystem(poolName!, position, rotation);
            }
            catch
            {
                // Havuz sahnede aktif değilse sessizce atla
            }
        }
    }

    private static void PlayMaterialBreakParticles(HarvestMaterialKind materialKind, Vector3 position, Quaternion rotation)
    {
        string? poolName = materialKind switch
        {
            HarvestMaterialKind.Wood or HarvestMaterialKind.Crate or HarvestMaterialKind.Foliage or HarvestMaterialKind.Fabric =>
                _hasTreeBreakPool ? "Particle_TreeBreak" : (_hasReefPickPool ? "ReefPick" : null),
            HarvestMaterialKind.Stone or HarvestMaterialKind.ClayAndCeramic =>
                _hasStoneBreakPool ? "Vulture_StoneBreak" : (_hasReefPickPool ? "ReefPick" : null),
            HarvestMaterialKind.Metal or HarvestMaterialKind.TechScrap or HarvestMaterialKind.Glass =>
                _hasDeflectPool ? "Particle_DamageDeflect" : (_hasReefPickPool ? "ReefPick" : null),
            _ => _hasReefPickPool ? "ReefPick" : null,
        };

        if (!string.IsNullOrEmpty(poolName))
        {
            try
            {
                ParticleManager.PlaySystem(poolName!, position, rotation);
            }
            catch
            {
                // Havuz sahnede aktif değilse sessizce atla
            }
        }
    }

    private static void StartHitPulse(Transform propRoot)
    {
        if (TargetHierarchyResolver.HasStaticBatchedRenderer(propRoot))
        {
            return;
        }

        int targetId = propRoot.GetInstanceID();
        for (int i = 0; i < _activeTweenCount; i++)
        {
            ref PropTween existing = ref ActiveTweens[i];
            if (existing.TargetId == targetId)
            {
                if (existing.Kind == TweenKind.HitPulse)
                {
                    existing.Elapsed = 0f;
                }

                return;
            }
        }

        if (_activeTweenCount >= MaxActiveTweens)
        {
            return;
        }

        ActiveTweens[_activeTweenCount++] = new PropTween
        {
            Kind = TweenKind.HitPulse,
            TargetId = targetId,
            Target = propRoot,
            OwningLandmark = null,
            OriginalScale = propRoot.localScale,
            Elapsed = 0f,
            Duration = HitPulseDuration,
        };
    }

    private static void DeactivateOrShrinkBrokenProp(Transform propRoot, Landmark? owningLandmark)
    {
        int targetId = propRoot.GetInstanceID();
        Vector3 originalScale = propRoot.localScale;

        for (int i = _activeTweenCount - 1; i >= 0; i--)
        {
            if (ActiveTweens[i].TargetId == targetId)
            {
                originalScale = ActiveTweens[i].OriginalScale;
                RemoveTweenAt(i);
            }
        }

        if (!Plugin.Settings.CachedEnableHitPulseAndShrink ||
            TargetHierarchyResolver.HasStaticBatchedRenderer(propRoot) ||
            _activeTweenCount >= MaxActiveTweens)
        {
            FinalizePropDeactivation(propRoot, owningLandmark, originalScale);
            return;
        }

        ActiveTweens[_activeTweenCount++] = new PropTween
        {
            Kind = TweenKind.BreakShrink,
            TargetId = targetId,
            Target = propRoot,
            OwningLandmark = owningLandmark,
            OriginalScale = originalScale,
            Elapsed = 0f,
            Duration = BreakShrinkDuration,
        };
    }

    private static void FinalizePropDeactivation(Transform propRoot, Landmark? owningLandmark, Vector3 originalScale)
    {
        if (propRoot == null)
        {
            return;
        }

        GameObject go = propRoot.gameObject;
        int instanceId = propRoot.GetInstanceID();
        propRoot.localScale = originalScale;
        go.SetActive(false);

        var record = new DeactivatedPropRecord(go, propRoot, originalScale, instanceId);
        if (owningLandmark != null)
        {
            int landmarkId = owningLandmark.GetInstanceID();
            if (!DeactivatedByLandmark.TryGetValue(landmarkId, out List<DeactivatedPropRecord>? list) || list == null)
            {
                list = new List<DeactivatedPropRecord>(16);
                DeactivatedByLandmark[landmarkId] = list;
            }

            list.Add(record);
        }
        else if (UnparentedDeactivatedProps.Count < 256)
        {
            UnparentedDeactivatedProps.Add(record);
        }
    }

    private static void TryBroadcastPropBreakSync(Network_Player localPlayer, Transform propRoot, Landmark? owningLandmark)
    {
        if (!Plugin.Settings.CachedSyncPropBreakInMultiplayer ||
            Raft_Network.InSinglePlayerMode ||
            owningLandmark == null)
        {
            return;
        }

        ChatManager? chatManager = ComponentManager<ChatManager>.Value;
        if (chatManager == null || chatManager.network == null)
        {
            return;
        }

        Vector3 localPos = Helper.GetLocalPositionComparedToRoot(owningLandmark.transform, propRoot);
        PropBreakSyncMessage msg = PropBreakSyncMessage.FromLocalPosition(
            owningLandmark.uniqueLandmarkIndex,
            propRoot.name,
            localPos.x,
            localPos.y,
            localPos.z);

        string wire = HarvestSyncProtocol.Encode(msg);
        var netMsg = new Message_IngameChat(Messages.Ingame_Chat_Message, chatManager, localPlayer.steamID, wire);
        if (Raft_Network.IsHost)
        {
            chatManager.network.RPC(netMsg, Target.Other, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
        }
        else
        {
            chatManager.network.SendP2P(chatManager.network.HostID, netMsg, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
        }
    }

    private static bool IsBreakingTweenActive(int targetId)
    {
        for (int i = 0; i < _activeTweenCount; i++)
        {
            if (ActiveTweens[i].TargetId == targetId && ActiveTweens[i].Kind == TweenKind.BreakShrink)
            {
                return true;
            }
        }

        return false;
    }

    private static void RemoveTweenAt(int index)
    {
        int last = _activeTweenCount - 1;
        if (index < last)
        {
            ActiveTweens[index] = ActiveTweens[last];
        }

        ActiveTweens[last] = default;
        _activeTweenCount = last;
    }

    private static uint ComputePropSeed(string? name, Vector3 pos)
    {
        uint h = HarvestSyncProtocol.ComputeFnv1aIgnoreCase(name);
        h ^= (uint)HarvestSyncProtocol.QuantizeCentimeters(pos.x) * 73856093u;
        h ^= (uint)HarvestSyncProtocol.QuantizeCentimeters(pos.y) * 19349663u;
        h ^= (uint)HarvestSyncProtocol.QuantizeCentimeters(pos.z) * 83492791u;
        return h;
    }
}
