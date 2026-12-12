using System;
using System.Collections.Generic;
using FMODUnity;
using RaftSimplified.HarvestEverything.Core;
using Steamworks;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Çevre nesnesi vuruş işleme, sıfır-tahsisli (0 B/frame) vuruş/küçülme animasyon havuzu,
/// ada sıfırlama (OnLandmarkReset) geri yükleyicisi ve isteğe bağlı co-op kırılma eşleyicisi.
/// </summary>
internal static class HarvestRuntimeController
{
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

    private const int MaxActiveTweens = 24;
    private const float HitPulseDuration = 0.11f;
    private const float BreakShrinkDuration = 0.16f;

    private static readonly PropTween[] ActiveTweens = new PropTween[MaxActiveTweens];
    private static int _activeTweenCount;

    private static readonly Dictionary<int, List<DeactivatedPropRecord>> DeactivatedByLandmark = new(16);
    private static readonly List<DeactivatedPropRecord> UnparentedDeactivatedProps = new(32);
    private static readonly Collider[] RemoteSyncColliderBuffer = new Collider[24];

    private static bool _harvestModeInitialized;
    private static bool _harvestModeActive = true;
    private static int _cachedHarvestMask;
    private static bool _cachedHarvestMaskInitialized;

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
        Shovel? shovelInstance = null)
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
                out _) ||
            propRoot == null ||
            classification == null)
        {
            return false;
        }

        int targetId = propRoot.GetInstanceID();
        Vector3 localSeedPos = propRoot.localPosition;
        uint deterministicSeed = ComputePropSeed(propRoot.name, localSeedPos);

        HarvestHitOutcome outcome = SessionTracker.RegisterHit(
            targetId,
            classification,
            Plugin.Settings.CachedBalanceOptions.YieldMultiplier,
            deterministicSeed,
            Time.unscaledTime);

        if (outcome.GrantedItems.Count > 0)
        {
            SafeHarvestGranter.GrantItemsChunked(localPlayer.Inventory, outcome.GrantedItems);
        }

        HandleToolDurability(localPlayer.Inventory, vanillaAlreadyConsumedDurability);
        PlayTactileHitFeedback(localPlayer, toolKind, hit, outcome.IsBroken, axeInstance, shovelInstance);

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
                    // Sönümlü doğal vuruş esnemesi: 1.0 -> 0.94 -> 1.0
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
        SessionTracker.ClearAll();
        TargetHierarchyResolver.ClearCache();
        HarvestHudController.ResetHudState();
        _harvestModeInitialized = false;
        _cachedHarvestMask = 0;
        _cachedHarvestMaskInitialized = false;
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
            // Vanilla Axe.OnAxeHit dayanıklılığı zaten düşürdüyse ve kullanıcı kapatmışsa 1 kullanımı geri yükle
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

    private static void PlayTactileHitFeedback(
        Network_Player localPlayer,
        HarvestToolKind toolKind,
        RaycastHit hit,
        bool isBroken,
        Axe? axeInstance,
        Shovel? shovelInstance)
    {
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

        if (axeInstance != null && toolKind == HarvestToolKind.Axe)
        {
            axeInstance.PlayEffect(localPlayer.transform.parent, hit.point, hit.normal);
        }
        else if (shovelInstance != null && toolKind == HarvestToolKind.Shovel && shovelInstance.shovelHead != null)
        {
            if (!shovelInstance.er_DigDown.IsNull)
            {
                RuntimeManager.PlayOneShot(shovelInstance.er_DigDown, hit.point);
            }
        }

        if (isBroken)
        {
            SoundManager? soundMgr = ComponentManager<SoundManager>.Value;
            if (soundMgr != null)
            {
                soundMgr.PlayBlockBreak(hit.point, withWaterSound: false);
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
