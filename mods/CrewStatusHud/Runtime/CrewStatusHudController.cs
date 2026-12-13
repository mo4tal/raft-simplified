using System;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.CrewStatusHud.Configuration;
using RaftSimplified.CrewStatusHud.Core;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Ekran uzayı yansıtmalı (<c>Screen-Space Overlay</c>, <c>sortingOrder = -9</c>), sabit <c>8</c> widget havuzlu,
/// <c>0 B/frame</c> tahsisatlı co-op ekip durum HUD ve ağ senkronizasyon yöneticisi.
/// </summary>
[DefaultExecutionOrder(-20)]
internal sealed class CrewStatusHudController : MonoBehaviour
{
    private struct SelectedCandidate
    {
        public TrackedCrewMember Member;
        public CrewEvaluationResult Eval;
        public float SpatialAlpha;
        public float EnvelopeHeight;
        public bool ShowNumericReadout;
    }

    private static readonly float[] HandshakeRetryDelays = { 0.6f, 2.2f, 5.5f };

    private static CrewStatusHudController? _instance;

    private static bool _seaChartChecked;
    private static Func<bool>? _seaChartModalOpenFn;

    private readonly CrewWidgetSlotPool _slotPool = new(CrewStatusHudConfig.AbsoluteMaxPoolSize);
    private readonly CrewStatusWidget[] _widgets = new CrewStatusWidget[CrewStatusHudConfig.AbsoluteMaxPoolSize];
    private readonly SelectedCandidate[] _selectedBuffer = new SelectedCandidate[CrewStatusHudConfig.AbsoluteMaxPoolSize];
    private readonly CrewScreenPlacement[] _placementBuffer = new CrewScreenPlacement[CrewStatusHudConfig.AbsoluteMaxPoolSize];
    private readonly CrewAdaptiveSyncScheduler _syncScheduler = new();

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GameObject? _barsContainerGo;
    private TMP_FontAsset? _boundFontAsset;
    private bool _allHiddenState = true;
    private bool _userToggledHidden;

    private Camera? _cachedCamera;
    private float _nextCameraResolveTime;
    private float _nextBootstrapAttemptTime;
    private float _nextJoinReqAllowedTime;
    private int _cachedOcclusionMask;
    private bool _occlusionMaskResolved;

    public static void EnsureInitialized()
    {
        if (_instance != null)
        {
            return;
        }

        var hostGo = new GameObject("RaftSimplified_CrewStatusHud");
        hostGo.hideFlags |= HideFlags.HideAndDontSave;
        DontDestroyOnLoad(hostGo);
        _instance = hostGo.AddComponent<CrewStatusHudController>();
    }

    public static void NotifyPlayerUnregistered(int entityInstanceId)
    {
        if (_instance != null && entityInstanceId != 0)
        {
            _instance._slotPool.ReleaseEntity(entityInstanceId);
        }
    }

    public static void NotifyIncomingSyncRequest(ulong senderSteamId)
    {
        if (_instance == null || senderSteamId == 0uL)
        {
            return;
        }

        Network_Player? local = ResolveLocalPlayer();
        if (local != null && local.steamID.Id == senderSteamId)
        {
            return;
        }

        _instance._syncScheduler.MarkRequestedFullSync();
    }

    public static void NotifyIncomingSyncState(ulong senderSteamId, in CrewSyncMessage msg)
    {
        if (_instance == null || senderSteamId == 0uL)
        {
            return;
        }

        Network_Player? local = ResolveLocalPlayer();
        if (local != null && local.steamID.Id == senderSteamId)
        {
            return;
        }

        Plugin.Registry.TryApplyIncomingSyncPacket(senderSteamId, in msg, Time.unscaledTime);
    }

    public static void NotifyRemotePlayerJoined(Network_Player? joinedPlayer)
    {
        if (joinedPlayer != null && !joinedPlayer.IsLocalPlayer)
        {
            Plugin.Registry.RegisterOrUpdatePlayer(joinedPlayer);
            SyncSinglePlayerVanillaNameTag(joinedPlayer);
        }

        if (_instance == null || Raft_Network.InSinglePlayerMode)
        {
            return;
        }

        CrewStatusHudConfig? settings = Plugin.Settings;
        if (settings == null || !settings.HudSettings.Enabled || !settings.HudSettings.EnableNetworkSync)
        {
            return;
        }

        _instance._syncScheduler.MarkRequestedFullSync();
        float now = Time.unscaledTime;
        if (now >= _instance._nextJoinReqAllowedTime)
        {
            _instance._nextJoinReqAllowedTime = now + 1.0f;
            TrySendWireMessage(CrewSyncProtocol.EncodeRequest());
        }
    }

    public static void NotifyLocalRespawnCompleted()
    {
        if (_instance == null)
        {
            return;
        }

        _instance._syncScheduler.MarkRequestedFullSync();
        CrewStatusHudConfig? settings = Plugin.Settings;
        if (settings != null &&
            settings.HudSettings.Enabled &&
            settings.HudSettings.EnableNetworkSync &&
            !Raft_Network.InSinglePlayerMode)
        {
            Raft_Network? net = ComponentManager<Raft_Network>.Value;
            if (net != null && net.remoteUsers != null && net.remoteUsers.Count > 0)
            {
                TrySendWireMessage(CrewSyncProtocol.EncodeRequest());
            }
        }
    }

    public static void NotifyWorldReceived()
    {
        if (_instance == null)
        {
            return;
        }

        Plugin.Registry.BootstrapExistingPlayers();
        SyncAllVanillaNameTags();
        _instance._syncScheduler.MarkRequestedFullSync();

        CrewStatusHudConfig? settings = Plugin.Settings;
        if (settings != null &&
            settings.HudSettings.Enabled &&
            settings.HudSettings.EnableNetworkSync &&
            !Raft_Network.InSinglePlayerMode)
        {
            Raft_Network? net = ComponentManager<Raft_Network>.Value;
            if (net != null && net.remoteUsers != null && net.remoteUsers.Count > 0)
            {
                TrySendWireMessage(CrewSyncProtocol.EncodeRequest());
            }
        }
    }

    public static void NotifySettingsChanged()
    {
        if (_instance == null)
        {
            return;
        }

        SyncAllVanillaNameTags();
        CrewStatusHudConfig? settings = Plugin.Settings;
        if (settings == null || !settings.HudSettings.Enabled)
        {
            _instance.HideAllWidgetsImmediate();
        }
    }

    public static void SyncAllVanillaNameTags()
    {
        Plugin.Registry.SyncAllVanillaNameTags(ShouldSuppressVanillaNameTags());
    }

    public static void SyncSinglePlayerVanillaNameTag(Network_Player? player)
    {
        if (player == null || player.IsLocalPlayer)
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdatePlayer(player);
        MeshRenderer? mr = player.playerNameTextMesh != null
            ? player.playerNameTextMesh.GetComponent<MeshRenderer>()
            : null;
        if (mr != null)
        {
            bool desired = !ShouldSuppressVanillaNameTags();
            if (mr.enabled != desired)
            {
                mr.enabled = desired;
            }
        }
    }

    public static bool ShouldSuppressVanillaNameTags()
    {
        CrewStatusHudConfig? settings = Plugin.Settings;
        if (settings == null)
        {
            return false;
        }

        CachedCrewHudSettings hud = settings.HudSettings;
        if (!hud.Enabled || !hud.HideVanillaNameTags)
        {
            return false;
        }

        if (_instance != null && _instance._userToggledHidden)
        {
            return false;
        }

        return !Raft_Network.InMenuScene && !GameManager.IsLeavingGame;
    }

    public static void ResetSession()
    {
        Plugin.Registry.Clear();
        if (_instance == null)
        {
            return;
        }

        _instance._syncScheduler.Reset();
        _instance._slotPool.ResetAll();
        _instance._cachedCamera = null;
        _instance._occlusionMaskResolved = false;
        _instance._nextBootstrapAttemptTime = 0f;
        _instance._nextJoinReqAllowedTime = 0f;
        _instance.HideAllWidgetsImmediate();
    }

    public static void DestroyIfQuitting()
    {
        Plugin.Registry.Clear();
        if (_instance != null)
        {
            _instance._syncScheduler.Reset();
            _instance._slotPool.ResetAll();
            if (_instance.gameObject != null)
            {
                Destroy(_instance.gameObject);
            }

            _instance = null;
        }
    }

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        Raft_Network.OnDisconnectEvent += OnNetworkDisconnect;
        Raft_Network.OnWorldReceived += OnWorldReceivedEvent;
        try
        {
            BuildCanvasAndWidgetPool();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"CrewStatusHudController baslangic kurulumu atlandi: {ex.Message}");
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        Raft_Network.OnDisconnectEvent -= OnNetworkDisconnect;
        Raft_Network.OnWorldReceived -= OnWorldReceivedEvent;
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private static void OnSceneUnloaded(Scene unloadedScene)
    {
        if (Raft_Network.InMenuScene || GameManager.IsLeavingGame)
        {
            ResetSession();
        }
    }

    private static void OnNetworkDisconnect(Network_UserId steamId, DisconnectReason reason)
    {
        Plugin.Registry.RemoveBySteamId(steamId.Id);
        if (steamId == ComponentManager<Raft_Network>.Value?.HostID)
        {
            ResetSession();
        }
    }

    private static void OnWorldReceivedEvent()
    {
        NotifyWorldReceived();
    }

    private void BuildCanvasAndWidgetPool()
    {
        CrewProceduralSprites.EnsureCreated();
        TMP_FontAsset? fontAsset = CrewFontProvider.GetOrCreateCrispFont();
        _boundFontAsset = fontAsset;

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = -9;
        _canvas.pixelPerfect = false;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _barsContainerGo = new GameObject("PooledCrewBarsRoot");
        _barsContainerGo.hideFlags |= HideFlags.HideAndDontSave;
        RectTransform containerRect = _barsContainerGo.AddComponent<RectTransform>();
        containerRect.SetParent(transform, worldPositionStays: false);
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        for (int i = 0; i < CrewStatusHudConfig.AbsoluteMaxPoolSize; i++)
        {
            _widgets[i] = new CrewStatusWidget(containerRect, i, fontAsset, CrewFontProvider.UnderlayShadowMaterial);
        }

        _barsContainerGo.SetActive(false);
        _allHiddenState = true;
    }

    private void LateUpdate()
    {
        CrewStatusHudConfig? settings = Plugin.Settings;
        if ((object?)settings == null || (object?)_canvas == null || (object?)_barsContainerGo == null)
        {
            HideAllWidgetsImmediate();
            return;
        }

        CachedCrewHudSettings hud = settings.HudSettings;
        if (!hud.Enabled)
        {
            HideAllWidgetsImmediate();
            return;
        }

        if (Raft_Network.InMenuScene || GameManager.IsLeavingGame)
        {
            if (Plugin.Registry.Count > 0)
            {
                ResetSession();
            }
            else
            {
                HideAllWidgetsImmediate();
            }

            return;
        }

        if (!Raft_Network.WorldHasBeenRecieved)
        {
            HideAllWidgetsImmediate();
            return;
        }

        EnsureFontReady();

        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        int frameCount = Time.frameCount;

        KeyCode hotkey = hud.ToggleHotkey;
        if (hotkey != KeyCode.None &&
            !ChatTextFieldController.IsChatWindowSelected &&
            !KeybindInterface.AssigningKey &&
            Input.GetKeyDown(hotkey))
        {
            _userToggledHidden = !_userToggledHidden;
            SyncAllVanillaNameTags();
        }

        CrewTrackerRegistry registry = Plugin.Registry;
        if (registry.Count == 0 && now >= _nextBootstrapAttemptTime)
        {
            _nextBootstrapAttemptTime = now + 1.0f;
            registry.BootstrapExistingPlayers();
            SyncAllVanillaNameTags();
        }

        // Yerel oyuncu adaptif senkron yayını ve eksik uzak oyuncular için sınırlı el sıkışma denemesi (tek oyunculuda 0 paket)
        BroadcastLocalStateIfDue(in hud, registry, now);
        ProcessPendingHandshakeRetries(in hud, registry, now);

        if (_userToggledHidden || ShouldSuppressForGameUiState(hud.HideWhenMenuOpen))
        {
            // HUD gizliyken bile harici API ve alt telemetri güncel kalsın
            RefreshAllRemoteTelemetryOnly(registry, dt);
            HideAllWidgetsImmediate();
            return;
        }

        if (registry.Count == 0)
        {
            HideAllWidgetsImmediate();
            return;
        }

        Camera? cam = ResolvePlayerCamera();
        if (cam == null)
        {
            HideAllWidgetsImmediate();
            return;
        }

        Transform camTransform = cam.transform;
        Vector3 camPos = camTransform.position;
        Vector3 camFwd = camTransform.forward;
        float camVerticalFov = cam.fieldOfView;

        float canvasScaleFactor = Mathf.Max(0.01f, _canvas.scaleFactor);
        float invCanvasScale = 1f / canvasScaleFactor;
        float screenW = Screen.width;
        float screenH = Screen.height;
        float canvasW = (_canvasRect != null && _canvasRect.rect.width > 10f)
            ? _canvasRect.rect.width
            : (screenW * invCanvasScale);
        float canvasH = (_canvasRect != null && _canvasRect.rect.height > 10f)
            ? _canvasRect.rect.height
            : (screenH * invCanvasScale);

        CrewVisibilityOptions visOpts = settings.VisibilityOptions;
        int maxVisible = hud.MaxVisibleBars;
        bool checkLos = hud.CheckLineOfSight;
        float barOpacity = hud.BarOpacity;
        float idleOpacityMultiplier = hud.IdleOpacityMultiplier;
        bool showBreathOption = hud.ShowBreathBar;
        bool showNumericOption = hud.ShowNumericHpOnCloseOrAim;
        int occlusionMask = checkLos ? ResolveOcclusionLayerMask() : 0;
        bool suppressVanillaTags = hud.HideVanillaNameTags;

        int selectedCount = 0;
        int lowestScoreIndex = 0;
        float lowestScore = float.MaxValue;

        for (int i = registry.Count - 1; i >= 0; i--)
        {
            TrackedCrewMember member = registry[i];
            Network_Player? player = member.Player;
            if (player == null)
            {
                _slotPool.ReleaseEntity(member.EntityInstanceId);
                registry.RemoveAtSwapBack(i);
                continue;
            }

            if (!player.gameObject.activeInHierarchy)
            {
                continue;
            }

            CrewTrackerRegistry.RefreshDisplayName(member);
            registry.RefreshMemberTelemetry(member, dt);
            float bonusHpForChip = member.State.HasSyncedTelemetry ? member.State.BonusHp : 0f;
            if (!member.PersistentChipState.IsInitialized)
            {
                member.PersistentChipState.BindInitial(member.State.Hp, bonusHpForChip);
            }
            else
            {
                member.PersistentChipState.ObserveCompositeHealth(member.State.Hp, bonusHpForChip, holdSeconds: hud.ChipHoldSeconds);
            }

            member.PersistentChipState.Step(dt, glideSpeedPerSecond: hud.ChipGlideSpeed);
            if (!member.IsLocalPlayer)
            {
                CrewTrackerRegistry.SyncVanillaNameTagRenderer(member, suppressVanillaTags);
            }

            bool isThirdPerson = member.IsLocalPlayer &&
                                 player.currentModel != null &&
                                 player.currentModel.thirdPersonSettings != null &&
                                 player.currentModel.thirdPersonSettings.ThirdPersonState;

            Vector3 anchorWorld = ResolveHeadAnchorWorld(player, member.State);
            float dx = anchorWorld.x - camPos.x;
            float dy = anchorWorld.y - camPos.y;
            float dz = anchorWorld.z - camPos.z;
            float distSqr = dx * dx + dy * dy + dz * dz;
            float invDist = distSqr > 0.0001f ? (1f / Mathf.Sqrt(distSqr)) : 0f;
            float camDot = distSqr > 0.0001f
                ? (dx * camFwd.x + dy * camFwd.y + dz * camFwd.z) * invDist
                : 1f;

            var candInput = new CrewCandidateInput(
                isLocalPlayer: member.IsLocalPlayer,
                isThirdPerson: isThirdPerson,
                hasSyncedTelemetry: member.State.HasSyncedTelemetry,
                hpNormalized: member.State.Hp,
                thirstNormalized: member.State.Thirst,
                hungerNormalized: member.State.Hunger,
                oxygenNormalized: member.State.Oxygen,
                flags: member.State.Flags,
                distanceSquared: distSqr,
                cameraForwardDot: camDot,
                cameraVerticalFovDegrees: camVerticalFov);

            CrewEvaluationResult eval = CrewStatusVisibilityEvaluator.Evaluate(in candInput, in visOpts);
            if (!eval.IsVisible)
            {
                continue;
            }

            if (selectedCount >= maxVisible && eval.PriorityScore <= lowestScore)
            {
                continue;
            }

            Vector3 screenPt = cam.WorldToScreenPoint(anchorWorld);
            float cullPadX = 160f * canvasScaleFactor;
            float cullPadBottom = 90f * canvasScaleFactor;
            float cullPadTop = 110f * canvasScaleFactor;
            if (screenPt.z <= 0.05f ||
                screenPt.x < -cullPadX || screenPt.x > screenW + cullPadX ||
                screenPt.y < -cullPadBottom || screenPt.y > screenH + cullPadTop)
            {
                continue;
            }

            float finalAlpha = eval.DistanceAlpha;
            if (checkLos && !eval.BypassLineOfSight && !member.IsLocalPlayer && occlusionMask != 0)
            {
                bool dueCheck = (frameCount - member.LastOcclusionCheckFrame) > 10 ||
                                (((frameCount + member.StaggerSeed) & 3) == 0);
                if (dueCheck)
                {
                    member.LastOcclusionCheckFrame = frameCount;
                    member.IsOccluded = CheckLineOfSightBlocked(camPos, anchorWorld, player.transform, occlusionMask);
                }

                member.OcclusionVisibility = CrewStatusVisibilityEvaluator.StepOcclusionVisibility(
                    member.OcclusionVisibility,
                    member.IsOccluded,
                    dt,
                    fadeSpeed: 9.5f);
                finalAlpha *= member.OcclusionVisibility;
                if (finalAlpha <= 0.015f)
                {
                    continue;
                }
            }
            else
            {
                member.IsOccluded = false;
                member.OcclusionVisibility = 1f;
            }

            bool barsVisible = eval.BarsDistanceAlpha > 0.005f;
            bool showBreath = showBreathOption && eval.ShowBreathBar;
            bool showNumericReadout = showNumericOption && barsVisible && eval.DetailLod == CrewDetailLod.ClosePrecision;
            CrewWidgetMetrics.ComputeScaledScreenBox(
                eval.DistanceScale,
                barsVisible,
                member.State.HasSyncedTelemetry,
                eval.IsDownedRescueMode,
                showBreath,
                showNumericReadout,
                out float envHeight,
                out float boxWidth,
                out float boxHeight);

            float clampedX = screenPt.x * invCanvasScale;
            float clampedY = screenPt.y * invCanvasScale;
            CrewOverlapSolver.ClampToCanvasRect(
                ref clampedX,
                ref clampedY,
                halfWidth: (boxWidth * 0.5f) + (4f * eval.DistanceScale),
                halfHeight: boxHeight * 0.5f,
                rectWidth: canvasW,
                rectHeight: canvasH);

            // Üst orta PlayerCompass pusula koridorunda çakışmayı önle
            if (Mathf.Abs(clampedX - (canvasW * 0.5f)) < (canvasW * 0.24f))
            {
                float maxCompassClearY = Mathf.Max((boxHeight * 0.5f) + 28f, canvasH - (boxHeight * 0.5f) - 74f);
                if (clampedY > maxCompassClearY)
                {
                    clampedY = maxCompassClearY;
                }
            }

            var placement = new CrewScreenPlacement
            {
                EntityId = member.EntityInstanceId,
                X = clampedX,
                Y = clampedY,
                Width = boxWidth,
                Height = boxHeight,
                Depth = screenPt.z,
                PriorityScore = eval.PriorityScore,
            };

            var selected = new SelectedCandidate
            {
                Member = member,
                Eval = eval,
                SpatialAlpha = finalAlpha,
                EnvelopeHeight = envHeight,
                ShowNumericReadout = showNumericReadout,
            };

            if (selectedCount < maxVisible)
            {
                int idx = selectedCount++;
                _selectedBuffer[idx] = selected;
                _placementBuffer[idx] = placement;

                if (selectedCount == maxVisible)
                {
                    RecomputeLowestPriority(maxVisible, out lowestScoreIndex, out lowestScore);
                }
            }
            else
            {
                _selectedBuffer[lowestScoreIndex] = selected;
                _placementBuffer[lowestScoreIndex] = placement;
                RecomputeLowestPriority(maxVisible, out lowestScoreIndex, out lowestScore);
            }
        }

        if (selectedCount == 0)
        {
            HideAllWidgetsImmediate();
            return;
        }

        if (_allHiddenState)
        {
            _barsContainerGo.SetActive(true);
            _allHiddenState = false;
        }

        CrewOverlapSolver.Resolve(
            _placementBuffer.AsSpan(0, selectedCount),
            selectedCount,
            minScreenY: 32f,
            maxScreenY: Mathf.Max(80f, canvasH - 64f));

        float pulseAlpha = CrewStatusVisibilityEvaluator.EvaluateCriticalPulseAlpha(now);
        float chipHold = hud.ChipHoldSeconds;
        float chipGlide = hud.ChipGlideSpeed;
        bool showName = hud.ShowPlayerName;
        bool showBadges = hud.ShowStatusBadges;

        _slotPool.BeginFrame();
        CrewStatusExternalApi.BeginPublishScreenBoxes();

        for (int p = 0; p < selectedCount; p++)
        {
            ref CrewScreenPlacement placement = ref _placementBuffer[p];
            int candIdx = FindCandidateIndexByEntityId(selectedCount, placement.EntityId);
            if (candIdx < 0)
            {
                continue;
            }

            ref SelectedCandidate cand = ref _selectedBuffer[candIdx];
            TrackedCrewMember member = cand.Member;
            CrewInterpolatedState state = member.State;

            int slotIdx = _slotPool.AcquireSlot(member.EntityInstanceId, state.Hp, out bool isNewlyBound);
            if (slotIdx < 0)
            {
                continue;
            }

            CrewSlotState slotState = _slotPool[slotIdx];
            slotState.SyncFromPersistentChip(in member.PersistentChipState);

            float targetExpand = cand.Eval.ShouldCompactSubBars ? 0f : 1f;
            float targetOpacity = CrewStatusVisibilityEvaluator.ComputeTargetOpacity(
                in cand.Eval,
                barOpacity,
                idleOpacityMultiplier);
            if (member.PersistentChipState.IsInRecentCombat && !cand.Eval.IsDownedRescueMode)
            {
                targetOpacity = Mathf.Max(targetOpacity, barOpacity);
            }

            if (!member.HasInitializedRuntimeMotion)
            {
                member.HasInitializedRuntimeMotion = true;
                member.SubBarsExpandFactor = targetExpand;
                member.FocusAlphaFactor = targetOpacity;
            }
            else
            {
                member.SubBarsExpandFactor = Mathf.MoveTowards(member.SubBarsExpandFactor, targetExpand, dt * 6.5f);
                member.FocusAlphaFactor = Mathf.MoveTowards(member.FocusAlphaFactor, targetOpacity, dt * 3.2f);
            }

            slotState.SubBarsExpandFactor = member.SubBarsExpandFactor;
            slotState.FocusAlphaFactor = member.FocusAlphaFactor;

            CrewStatusWidget widget = _widgets[slotIdx];
            widget.SetNameVisible(showName);
            if (showName && slotState.TryRefreshNameText(member.CachedDisplayName, out string cachedName))
            {
                widget.SetNameString(cachedName);
            }

            CrewBadgeKind badgeKind = CrewBadgeResolver.Resolve(
                showBadges,
                state.Flags,
                state.HasSyncedTelemetry,
                state.Hp,
                state.Oxygen,
                state.Armor,
                out string rawBadge);
            bool badgeChanged = slotState.TryRefreshBadge(badgeKind, rawBadge, out CrewBadgeKind outKind, out string outBadge);
            widget.ApplyBadge(outKind, outBadge, badgeChanged);

            bool isInvuln = (state.Flags & CrewStatusFlags.Invulnerable) != 0;
            bool hasDoT = (state.Flags & CrewStatusFlags.DamageOverTime) != 0;
            widget.UpdateMainHealthBar(
                slotState.ChipState.PrimaryRatio,
                slotState.ChipState.ChipRatio,
                slotState.ChipState.HealOriginRatio,
                slotState.ChipState.HealHighlightAlpha,
                state.HasSyncedTelemetry ? slotState.ChipState.BonusPrimaryRatio : 0f,
                state.HasSyncedTelemetry ? slotState.ChipState.BonusChipRatio : 0f,
                slotState.ChipState.FlashNormalized,
                cand.Eval.IsDownedRescueMode,
                isInvuln,
                hasDoT,
                pulseAlpha);

            int signedDelta = slotState.ChipState.DisplayedSignedDelta;
            bool deltaTextChanged = slotState.TryRefreshDeltaText(signedDelta, out string cachedDelta);
            widget.UpdateHitDelta(
                signedDelta,
                slotState.ChipState.DeltaAlpha,
                deltaTextChanged || isNewlyBound,
                cachedDelta);

            widget.UpdateSubBars(
                state.HasSyncedTelemetry && !cand.Eval.IsDownedRescueMode,
                state.Thirst,
                state.BonusThirst,
                state.Hunger,
                state.BonusHunger,
                slotState.SubBarsExpandFactor,
                pulseAlpha);

            widget.UpdateBreathBar(
                showBreathOption && cand.Eval.ShowBreathBar,
                state.Oxygen,
                pulseAlpha);

            widget.UpdatePrecisionTicks(cand.Eval.PrecisionTickAlpha);

            if (cand.ShowNumericReadout)
            {
                float bonusForReadout = state.HasSyncedTelemetry ? state.BonusHp : 0f;
                bool hpReadoutChanged = slotState.TryRefreshHpReadout(
                    state.Hp,
                    bonusForReadout,
                    cand.Eval.IsDownedRescueMode,
                    out string hpReadoutText,
                    out bool hasShield);
                bool distReadoutChanged = slotState.TryRefreshDistanceText(
                    cand.Eval.DistanceMeters,
                    out string distReadoutText);
                widget.UpdateNumericMicroReadout(
                    show: true,
                    hpText: hpReadoutText,
                    hpChanged: hpReadoutChanged || isNewlyBound,
                    hasShield: hasShield,
                    isDowned: cand.Eval.IsDownedRescueMode,
                    distanceText: distReadoutText,
                    distanceChanged: distReadoutChanged || isNewlyBound);
            }
            else
            {
                widget.UpdateNumericMicroReadout(
                    show: false,
                    hpText: string.Empty,
                    hpChanged: false,
                    hasShield: false,
                    isDowned: false,
                    distanceText: string.Empty,
                    distanceChanged: false);
            }

            float popRatio = 1f + slotState.ChipState.ImpactPopNormalized * 0.045f;
            float popScale = cand.Eval.DistanceScale * popRatio;
            widget.SetBarsAlpha(cand.Eval.BarsDistanceAlpha);
            widget.SetPlacementAndOpacity(
                placement.X,
                placement.Y,
                popScale,
                cand.SpatialAlpha * slotState.FocusAlphaFactor);
            widget.SetVisible(true);

            CrewStatusExternalApi.PublishScreenBox(
                placement.X,
                placement.Y,
                placement.Width * popRatio,
                placement.Height * popRatio);
        }

        _slotPool.EndFrameReleaseUnused();
        for (int s = 0; s < CrewStatusHudConfig.AbsoluteMaxPoolSize; s++)
        {
            if (!_slotPool[s].IsBound)
            {
                _widgets[s].SetVisible(false);
            }
        }
    }

    private void BroadcastLocalStateIfDue(in CachedCrewHudSettings hud, CrewTrackerRegistry registry, float now)
    {
        if (!hud.EnableNetworkSync || Raft_Network.InSinglePlayerMode)
        {
            return;
        }

        Raft_Network? net = ComponentManager<Raft_Network>.Value;
        if (net == null || net.remoteUsers == null || net.remoteUsers.Count == 0)
        {
            return;
        }

        TrackedCrewMember? localMember = null;
        for (int i = 0; i < registry.Count; i++)
        {
            if (registry[i].IsLocalPlayer)
            {
                localMember = registry[i];
                break;
            }
        }

        if (localMember == null || localMember.Player == null)
        {
            return;
        }

        CrewSyncSnapshot snapshot = CrewTrackerRegistry.CaptureLiveSnapshot(localMember);
        if (_syncScheduler.ShouldBroadcast(now, Raft_Network.InSinglePlayerMode, net.remoteUsers.Count, in snapshot, out ushort seq))
        {
            string wire = CrewSyncProtocol.EncodeState(seq, in snapshot);
            TrySendWireMessage(wire);
        }
    }

    private void ProcessPendingHandshakeRetries(in CachedCrewHudSettings hud, CrewTrackerRegistry registry, float now)
    {
        if (!hud.EnableNetworkSync || Raft_Network.InSinglePlayerMode)
        {
            return;
        }

        bool shouldSendReq = false;
        for (int i = 0; i < registry.Count; i++)
        {
            TrackedCrewMember member = registry[i];
            if (member.IsLocalPlayer || member.Player == null || !member.Player.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (member.State.HasSyncedTelemetry)
            {
                member.HandshakeRetryCount = HandshakeRetryDelays.Length;
                continue;
            }

            if (member.HandshakeRetryCount >= HandshakeRetryDelays.Length)
            {
                continue;
            }

            if (member.JoinTimeUnscaled < 0f)
            {
                member.JoinTimeUnscaled = now;
                continue;
            }

            float requiredElapsed = HandshakeRetryDelays[member.HandshakeRetryCount];
            if (now - member.JoinTimeUnscaled >= requiredElapsed)
            {
                member.HandshakeRetryCount++;
                shouldSendReq = true;
            }
        }

        if (shouldSendReq)
        {
            TrySendWireMessage(CrewSyncProtocol.EncodeRequest());
        }
    }

    private static void RefreshAllRemoteTelemetryOnly(CrewTrackerRegistry registry, float dt)
    {
        for (int i = registry.Count - 1; i >= 0; i--)
        {
            TrackedCrewMember m = registry[i];
            if (m.Player == null)
            {
                registry.RemoveAtSwapBack(i);
                continue;
            }

            if (!m.IsLocalPlayer && m.Player.gameObject.activeInHierarchy)
            {
                registry.RefreshMemberTelemetry(m, dt);
            }
        }
    }

    private static void TrySendWireMessage(string wire)
    {
        try
        {
            if (Raft_Network.InSinglePlayerMode)
            {
                return;
            }

            ChatManager? chat = ComponentManager<ChatManager>.Value;
            Network_Player? local = ResolveLocalPlayer();
            if (chat == null || chat.network == null || local == null || !local.steamID.IsValid())
            {
                return;
            }

            var msg = new Message_IngameChat(Messages.Ingame_Chat_Message, chat, local.steamID, wire);
            if (Raft_Network.IsHost)
            {
                chat.network.RPC(msg, Target.Other, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
            }
            else
            {
                chat.network.SendP2P(chat.network.HostID, msg, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
            }
        }
        catch
        {
            // Sohbet henüz hazır değilse yoksay
        }
    }

    private static Vector3 ResolveHeadAnchorWorld(Network_Player player, CrewInterpolatedState state)
    {
        bool isDowned = (state.Flags & CrewStatusFlags.Dead) != 0;
        if (player.currentModel != null && player.currentModel.headBone != null)
        {
            return player.currentModel.headBone.position + Vector3.up * (isDowned ? 0.55f : 0.48f);
        }

        return player.transform.position + Vector3.up * (isDowned ? 0.90f : 2.05f);
    }

    private void RecomputeLowestPriority(int count, out int lowestIdx, out float lowestVal)
    {
        lowestIdx = 0;
        lowestVal = _selectedBuffer[0].Eval.PriorityScore;
        for (int i = 1; i < count; i++)
        {
            float s = _selectedBuffer[i].Eval.PriorityScore;
            if (s < lowestVal)
            {
                lowestVal = s;
                lowestIdx = i;
            }
        }
    }

    private int FindCandidateIndexByEntityId(int count, int entityId)
    {
        for (int i = 0; i < count; i++)
        {
            if (_selectedBuffer[i].Member.EntityInstanceId == entityId)
            {
                return i;
            }
        }

        return -1;
    }

    private void EnsureFontReady()
    {
        if (_boundFontAsset != null)
        {
            CrewFontProvider.EnsureMaterialSynced();
            return;
        }

        TMP_FontAsset? resolved = CrewFontProvider.GetOrCreateCrispFont();
        if (resolved == null)
        {
            return;
        }

        _boundFontAsset = resolved;
        Material? mat = CrewFontProvider.UnderlayShadowMaterial;
        for (int i = 0; i < _widgets.Length; i++)
        {
            _widgets[i]?.RebindFont(resolved, mat);
        }
    }

    private void HideAllWidgetsImmediate()
    {
        CrewStatusExternalApi.ClearScreenBoxes();
        if (_allHiddenState)
        {
            return;
        }

        for (int i = 0; i < CrewStatusHudConfig.AbsoluteMaxPoolSize; i++)
        {
            _widgets[i]?.SetVisible(false);
        }

        _slotPool.ResetAll();
        if (_barsContainerGo != null)
        {
            _barsContainerGo.SetActive(false);
        }

        _allHiddenState = true;
    }

    private static bool ShouldSuppressForGameUiState(bool hideWhenMenuOpen)
    {
        if (Dialogue_UI.IsShowingDialogue || IsSeaChartModalOpen())
        {
            return true;
        }

        CanvasHelper? canvasHelper = ComponentManager<CanvasHelper>.Value;
        if (canvasHelper != null && !canvasHelper.UIState)
        {
            return true;
        }

        MenuType activeMenu = CanvasHelper.ActiveMenu;
        if (activeMenu == MenuType.PauseMenu || activeMenu == MenuType.Cutscene || activeMenu == MenuType.DeathMenu)
        {
            return true;
        }

        if (hideWhenMenuOpen && activeMenu != MenuType.None && activeMenu != MenuType.ChatField)
        {
            return true;
        }

        return false;
    }

    private static bool IsSeaChartModalOpen()
    {
        if (!_seaChartChecked)
        {
            _seaChartChecked = true;
            try
            {
                Type? t = AccessTools.TypeByName("RaftSimplified.SeaChart.Runtime.SeaChartHudAndModalController");
                MethodInfo? getter = t?.GetProperty(
                    "IsMapModalOpen",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    ?.GetGetMethod(nonPublic: true);
                if (getter != null)
                {
                    _seaChartModalOpenFn = Delegate.CreateDelegate(
                        typeof(Func<bool>),
                        getter,
                        throwOnBindFailure: false) as Func<bool>;
                }
            }
            catch
            {
                _seaChartModalOpenFn = null;
            }
        }

        return _seaChartModalOpenFn != null && _seaChartModalOpenFn();
    }

    private static Network_Player? ResolveLocalPlayer()
    {
        Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
        if (localPlayer != null)
        {
            return localPlayer;
        }

        Raft_Network? net = ComponentManager<Raft_Network>.Value;
        return net != null ? net.GetLocalPlayer() : null;
    }

    private Camera? ResolvePlayerCamera()
    {
        if (_cachedCamera != null && _cachedCamera.isActiveAndEnabled)
        {
            return _cachedCamera;
        }

        if (Time.unscaledTime < _nextCameraResolveTime)
        {
            return null;
        }

        _nextCameraResolveTime = Time.unscaledTime + 0.5f;

        Network_Player? localPlayer = ResolveLocalPlayer();
        if (localPlayer != null && localPlayer.Camera != null && localPlayer.Camera.isActiveAndEnabled)
        {
            _cachedCamera = localPlayer.Camera;
            return _cachedCamera;
        }

        _cachedCamera = Camera.main;
        return _cachedCamera;
    }

    private int ResolveOcclusionLayerMask()
    {
        if (_occlusionMaskResolved && _cachedOcclusionMask != 0)
        {
            return _cachedOcclusionMask;
        }

        int mask = (int)LayerMasks.MASK_GroundMask |
                   (int)LayerMasks.MASK_Obstruction |
                   (int)LayerMasks.MASK_Block;

        if (mask == 0)
        {
            int defaultLayer = LayerMask.NameToLayer("Default");
            int blockLayer = LayerMask.NameToLayer("Block");
            int obsLayer = LayerMask.NameToLayer("Obstruction");
            if (defaultLayer >= 0) mask |= 1 << defaultLayer;
            if (blockLayer >= 0) mask |= 1 << blockLayer;
            if (obsLayer >= 0) mask |= 1 << obsLayer;
        }

        int exclude = (int)LayerMasks.MASK_Water |
                      (int)LayerMasks.MASK_TransparentFX |
                      (int)LayerMasks.MASK_Item |
                      (int)LayerMasks.MASK_DroppedItem |
                      (int)LayerMasks.MASK_Players |
                      (int)LayerMasks.MASK_RemotePlayer;

        mask &= ~exclude;
        _cachedOcclusionMask = mask;
        _occlusionMaskResolved = mask != 0;
        return mask;
    }

    private static bool CheckLineOfSightBlocked(Vector3 camPos, Vector3 anchorWorld, Transform playerRoot, int layerMask)
    {
        if (!Physics.Linecast(camPos, anchorWorld, out RaycastHit hit, layerMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Transform? hitTransform = hit.transform;
        if (hitTransform == null)
        {
            return false;
        }

        if (hitTransform == playerRoot || hitTransform.IsChildOf(playerRoot))
        {
            return false;
        }

        return true;
    }
}
