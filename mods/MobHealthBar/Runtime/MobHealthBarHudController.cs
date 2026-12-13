using System;
using HarmonyLib;
using I2.Loc;
using RaftSimplified.MobHealthBar.Configuration;
using RaftSimplified.MobHealthBar.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Ekran uzayı yansıtmalı (Screen-Space Overlay), sabit havuzlu, 21 yaratık türüne özel dinamik durumlu,
/// <c>CrewStatusHud</c> ile çapraz-mod çakışma önlemeli ve kare başına <c>0 B</c> GC tahsisatlı yaratık can barı HUD yöneticisi.
/// </summary>
[DefaultExecutionOrder(-10)]
internal sealed class MobHealthBarHudController : MonoBehaviour
{
    private delegate bool TryGetCrewScreenBoxDelegate(
        int index,
        out float centerX,
        out float centerY,
        out float width,
        out float height);

    private struct SelectedCandidate
    {
        public TrackedMobEntry Entry;
        public float CurrentHp;
        public float MaxHp;
        public float DistanceMeters;
        public float Scale;
        public float Alpha;
        public float PriorityScore;
        public bool IsInvulnerable;
        public bool IsRecentlyDamaged;
        public MobDetailLod DetailLod;
        public MobDynamicTrait Traits;
    }

    private const int MaxCrewObstacles = 8;

    private static MobHealthBarHudController? _instance;

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguage");

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageCodeFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mLanguageCode");

    private readonly WidgetSlotPool _slotPool = new(MobHealthBarConfig.AbsoluteMaxPoolSize);
    private readonly MobHealthBarWidget[] _widgets = new MobHealthBarWidget[MobHealthBarConfig.AbsoluteMaxPoolSize];
    private readonly SelectedCandidate[] _selectedBuffer = new SelectedCandidate[MobHealthBarConfig.AbsoluteMaxPoolSize];
    private readonly ScreenBarPlacement[] _placementBuffer = new ScreenBarPlacement[MobHealthBarConfig.AbsoluteMaxPoolSize];
    private readonly ScreenObstacleBox[] _crewObstacleBuffer = new ScreenObstacleBox[MaxCrewObstacles];

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GameObject? _barsContainerGo;
    private bool _allHiddenState = true;
    private bool _userToggledHidden;

    // Geç yüklenen SDF font / materyal senkronizasyon önbelleği
    private TMP_FontAsset? _boundFontAsset;
    private Material? _boundShadowMaterial;
    private float _nextFontRetryTime;

    // Harici mod sıfır-tahsisatlı köprüleri (SeaChart modal + CrewStatusHud ekran kutuları)
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;
    private static bool _crewBridgeProbeDone;
    private static Func<int>? _crewBoxCountFn;
    private static TryGetCrewScreenBoxDelegate? _crewTryGetBoxFn;

    // Kamera ve katman maskesi önbellekleri
    private Camera? _cachedCamera;
    private float _nextCameraResolveTime;
    private int _cachedOcclusionMask;
    private bool _occlusionMaskResolved;

    // Oyun dili önbelleği (GameLocalized modu için 2 saniyede bir hafif kontrol)
    private MobLanguageMode _cachedEffectiveGameLanguage = MobLanguageMode.Turkish;
    private float _nextLanguageCheckTime;

    public static void EnsureInitialized()
    {
        if (_instance != null)
        {
            return;
        }

        var hostGo = new GameObject("RaftSimplified_MobHealthBarHUD");
        hostGo.hideFlags |= HideFlags.HideAndDontSave;
        DontDestroyOnLoad(hostGo);
        _instance = hostGo.AddComponent<MobHealthBarHudController>();
    }

    public static void NotifyEntityUnregistered(int entityInstanceId)
    {
        if (_instance != null && entityInstanceId != 0)
        {
            _instance._slotPool.ReleaseEntity(entityInstanceId);
        }
    }

    public static void ResetSession()
    {
        Plugin.Registry.Clear();
        if (_instance == null)
        {
            return;
        }

        _instance._slotPool.ResetAll();
        _instance._cachedCamera = null;
        _instance._occlusionMaskResolved = false;
        _instance.HideAllWidgetsImmediate();
    }

    public static void DestroyIfQuitting()
    {
        Plugin.Registry.Clear();
        if (_instance != null)
        {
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
        try
        {
            BuildCanvasAndWidgetPool();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"MobHealthBarHudController baslangic kurulumu atlandi: {ex.Message}");
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void OnSceneUnloaded(Scene unloadedScene)
    {
        if (Raft_Network.InMenuScene || GameManager.IsLeavingGame)
        {
            ResetSession();
        }
    }

    private void BuildCanvasAndWidgetPool()
    {
        ProceduralBarSprites.EnsureCreated();
        TMP_FontAsset? fontAsset = MobBarFontProvider.GetOrCreateCrispFont();
        Material? shadowMat = MobBarFontProvider.UnderlayShadowMaterial;
        _boundFontAsset = fontAsset;
        _boundShadowMaterial = shadowMat;

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = -10;
        _canvas.pixelPerfect = false;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _barsContainerGo = new GameObject("PooledBarsRoot");
        _barsContainerGo.hideFlags |= HideFlags.HideAndDontSave;
        RectTransform containerRect = _barsContainerGo.AddComponent<RectTransform>();
        containerRect.SetParent(transform, worldPositionStays: false);
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        for (int i = 0; i < MobHealthBarConfig.AbsoluteMaxPoolSize; i++)
        {
            _widgets[i] = new MobHealthBarWidget(containerRect, i, fontAsset, shadowMat);
        }

        _barsContainerGo.SetActive(false);
        _allHiddenState = true;
    }

    private void EnsureFontReady(float now)
    {
        if (_boundFontAsset != null && _boundShadowMaterial != null)
        {
            if (MobBarFontProvider.EnsureMaterialSynced())
            {
                RebindAllWidgetsFont(_boundFontAsset, MobBarFontProvider.UnderlayShadowMaterial);
            }

            return;
        }

        if (now < _nextFontRetryTime)
        {
            return;
        }

        _nextFontRetryTime = now + 1.0f;
        TMP_FontAsset? resolved = MobBarFontProvider.GetOrCreateCrispFont();
        Material? shadowMat = MobBarFontProvider.UnderlayShadowMaterial;
        if (resolved != null && (resolved != _boundFontAsset || shadowMat != _boundShadowMaterial))
        {
            _boundFontAsset = resolved;
            _boundShadowMaterial = shadowMat;
            RebindAllWidgetsFont(resolved, shadowMat);
        }
    }

    private void RebindAllWidgetsFont(TMP_FontAsset? fontAsset, Material? shadowMat)
    {
        for (int i = 0; i < MobHealthBarConfig.AbsoluteMaxPoolSize; i++)
        {
            _widgets[i]?.RebindFont(fontAsset, shadowMat);
        }
    }

    private void LateUpdate()
    {
        MobHealthBarConfig? settings = Plugin.Settings;
        if ((object?)settings == null || (object?)_canvas == null || (object?)_barsContainerGo == null)
        {
            HideAllWidgetsImmediate();
            return;
        }

        CachedMobHudSettings hud = settings.HudSettings;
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

        float dt = Time.unscaledDeltaTime;
        float now = Time.unscaledTime;
        EnsureFontReady(now);

        KeyCode hotkey = hud.ToggleHotkey;
        if (hotkey != KeyCode.None &&
            !ChatTextFieldController.IsChatWindowSelected &&
            !KeybindInterface.AssigningKey &&
            Input.GetKeyDown(hotkey))
        {
            _userToggledHidden = !_userToggledHidden;
        }

        if (_userToggledHidden || ShouldSuppressForGameUiState(hud.HideWhenMenuOpen))
        {
            HideAllWidgetsImmediate();
            return;
        }

        MobTrackerRegistry registry = Plugin.Registry;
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

        int frameCount = Time.frameCount;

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

        MobVisibilityOptions visOpts = settings.VisibilityOptions;
        int maxVisible = hud.MaxVisibleBars;
        bool checkLos = hud.CheckLineOfSight;
        float barOpacity = hud.BarOpacity;
        bool showCustomPetNames = hud.ShowCustomPetNames;
        bool showDynamicTags = hud.ShowDynamicStateTags;
        bool showCombo = hud.ShowComboMultiplier;
        bool showKillLinger = hud.ShowKillBlowLinger;
        bool showStarvingAlert = hud.ShowStarvingDomesticAlert;
        bool showPrecisionRulerTicks = hud.ShowPrecisionRulerTicks;
        bool showTacticalTelemetry = hud.ShowTacticalTelemetry;
        HitDeltaDisplayMode deltaMode = hud.HitDeltaMode;
        float chipHold = hud.ChipHoldSeconds;
        float chipGlide = hud.ChipGlideSpeed;
        int occlusionMask = checkLos ? ResolveOcclusionLayerMask() : 0;

        int selectedCount = 0;
        int lowestScoreIndex = 0;
        float lowestScore = float.MaxValue;

        // Yoğun dizide geriye doğru 0 B/frame tarama (yok edilmiş nesneler anında O(1) temizlenir)
        for (int i = registry.Count - 1; i >= 0; i--)
        {
            TrackedMobEntry entry = registry[i];
            Network_Entity? entity = entry.Entity;
            Stat_Health? healthStat = entry.HealthStat;
            Transform? rootTransform = entry.RootTransform;

            if (entity == null || healthStat == null || rootTransform == null)
            {
                _slotPool.ReleaseEntity(entry.EntityInstanceId);
                registry.RemoveAtSwapBack(i);
                continue;
            }

            float currentHp = MathF.Max(0f, healthStat.Value);
            if (currentHp > entry.ObservedPeakHp)
            {
                entry.ObservedPeakHp = currentHp;
            }

            float maxHp = entry.ResolveEffectiveMaxHp(healthStat.Max);

            // Ölüm kalıcılığı (0.38 sn zarif boşalma) veya normal can izleme
            if (entry.LastObservedHp > 0f && currentHp < entry.LastObservedHp - 0.05f)
            {
                entry.LastDamagedUnscaledTime = now;
                if (currentHp <= 0f && showKillLinger && entry.DeathLingerTimer <= 0f)
                {
                    entry.DeathLingerTimer = TrackedMobEntry.DeathLingerDurationSeconds;
                }
            }
            else if (currentHp > 0f)
            {
                entry.DeathLingerTimer = 0f;
            }

            if (!entry.PersistentChipState.IsInitialized)
            {
                entry.PersistentChipState.BindInitial(currentHp, maxHp);
            }
            else
            {
                entry.PersistentChipState.ObserveHealth(currentHp, maxHp, holdSeconds: chipHold);
            }

            entry.PersistentChipState.Step(dt, glideSpeedPerSecond: chipGlide);
            entry.LastObservedHp = currentHp;

            bool isDeathLingering = false;
            float deathLingerNormalized = 0f;
            if (currentHp <= 0f)
            {
                if (showKillLinger && entry.DeathLingerTimer > 0f)
                {
                    entry.DeathLingerTimer = MathF.Max(0f, entry.DeathLingerTimer - dt);
                    if (entry.DeathLingerTimer > 0.001f)
                    {
                        isDeathLingering = true;
                        deathLingerNormalized = Math.Clamp(
                            entry.DeathLingerTimer / TrackedMobEntry.DeathLingerDurationSeconds,
                            0f,
                            1f);
                    }
                }

                if (!isDeathLingering)
                {
                    entry.SpawnFadeAlpha = 0f;
                    continue;
                }
            }

            bool isActiveInHierarchy = rootTransform.gameObject.activeInHierarchy;
            if (!isActiveInHierarchy && !isDeathLingering)
            {
                entry.SpawnFadeAlpha = 0f;
                continue;
            }

            bool isCarried = false;
            bool isTamedDomestic = true;
            float extraPetTagClearance = 0f;
            AI_NetworkBehaviour_Domestic? domestic = entry.DomesticBehaviour;
            if ((object?)domestic != null && domestic != null)
            {
                isTamedDomestic = domestic.IsTamed;
                if ((object?)domestic.carryScript != null &&
                    domestic.carryScript.carryingPlayer != null)
                {
                    // Hem yerel hem uzak oyuncu kucağındaki evcil hayvanlarda can barını gizle
                    isCarried = true;
                }

                RefreshDomesticCustomNameThrottled(entry, domestic, now, showCustomPetNames);
                if (!string.IsNullOrEmpty(entry.CustomPetName))
                {
                    extraPetTagClearance = 0.24f;
                }
            }

            Vector3 anchorWorld = isActiveInHierarchy
                ? ResolveSmoothedWorldAnchor(entry, rootTransform, extraPetTagClearance, dt)
                : entry.LastValidWorldAnchor;

            float dx = anchorWorld.x - camPos.x;
            float dy = anchorWorld.y - camPos.y;
            float dz = anchorWorld.z - camPos.z;
            float distSqr = dx * dx + dy * dy + dz * dz;

            SpeciesBehaviorProfile profile = entry.Profile;
            float baseMaxDist = entry.Descriptor.Category == MobCategory.Boss
                ? visOpts.BossMaxDistance
                : visOpts.MaxDistance;
            float maxAllowedDist = entry.Descriptor.Category == MobCategory.Boss
                ? MathF.Max(baseMaxDist, baseMaxDist * profile.RangeMultiplier)
                : baseMaxDist * profile.RangeMultiplier;
            if (distSqr > maxAllowedDist * maxAllowedDist)
            {
                entry.SpawnFadeAlpha = 0f;
                continue;
            }

            float invDist = distSqr > 0.0001f ? (1f / Mathf.Sqrt(distSqr)) : 0f;
            float camDot = (dx * camFwd.x + dy * camFwd.y + dz * camFwd.z) * invDist;
            if (camDot <= MobVisibilityEvaluator.MinForwardDot)
            {
                continue;
            }

            MobDynamicTrait traits = isDeathLingering
                ? MobDynamicTrait.None
                : ResolveDynamicTraits(entry, entity, showStarvingAlert);

            float secondsSinceDamaged = now - entry.LastDamagedUnscaledTime;
            bool isRecentlyDamaged = secondsSinceDamaged >= 0f && secondsSinceDamaged <= visOpts.CombatHoldSeconds;
            var candidateInput = new MobCandidateInput(
                category: entry.Descriptor.Category,
                currentHp: currentHp,
                maxHp: maxHp,
                distanceSquared: distSqr,
                cameraForwardDot: camDot,
                secondsSinceLastDamaged: secondsSinceDamaged,
                isInvulnerable: entity.IsInvurnerable,
                isCarriedByLocalPlayer: isCarried,
                speciesCode: entry.Descriptor.SpeciesCode,
                traits: traits,
                isTamedDomestic: isTamedDomestic,
                isDeathLingering: isDeathLingering,
                deathLingerNormalized: deathLingerNormalized,
                cameraVerticalFovDegrees: camVerticalFov);

            MobEvaluationResult eval = MobVisibilityEvaluator.Evaluate(in candidateInput, in visOpts);
            if (!eval.IsVisible)
            {
                entry.SpawnFadeAlpha = 0f;
                continue;
            }

            if (selectedCount >= maxVisible && eval.PriorityScore <= lowestScore)
            {
                continue;
            }

            Vector3 screenPt = cam.WorldToScreenPoint(anchorWorld);
            float cullPadX = 140f * canvasScaleFactor;
            float cullPadBottom = 80f * canvasScaleFactor;
            float cullPadTop = 100f * canvasScaleFactor;
            if (screenPt.z <= 0.05f ||
                screenPt.x < -cullPadX || screenPt.x > screenW + cullPadX ||
                screenPt.y < -cullPadBottom || screenPt.y > screenH + cullPadTop)
            {
                continue;
            }

            // 0.12 sn yumuşak giriş sönümü (ani pop-in yok)
            entry.SpawnFadeAlpha = Mathf.Min(1f, entry.SpawnFadeAlpha + dt * 8.5f);
            float finalAlpha = eval.DistanceAlpha * entry.SpawnFadeAlpha;

            if (checkLos && occlusionMask != 0 && !isDeathLingering)
            {
                int effectiveMask = eval.BypassBlockOcclusion
                    ? (occlusionMask & ~(int)LayerMasks.MASK_Block)
                    : occlusionMask;

                bool dueCheck = (frameCount - entry.LastOcclusionCheckFrame) > 12 ||
                                (((frameCount + entry.StaggerSeed) & 3) == 0);
                if (dueCheck)
                {
                    entry.LastOcclusionCheckFrame = frameCount;
                    entry.IsOccluded = effectiveMask != 0 &&
                                       CheckLineOfSightBlocked(camPos, anchorWorld, rootTransform, effectiveMask);
                }

                entry.OcclusionVisibility = MobVisibilityEvaluator.StepOcclusionVisibility(
                    entry.OcclusionVisibility,
                    entry.IsOccluded,
                    dt,
                    fadeSpeed: 9.5f);
                finalAlpha *= entry.OcclusionVisibility;
                if (finalAlpha <= 0.015f)
                {
                    continue;
                }
            }
            else
            {
                entry.IsOccluded = false;
                entry.OcclusionVisibility = 1f;
            }

            float impactPopScale = 1f + entry.PersistentChipState.ImpactPopNormalized * 0.055f;
            float finalScale = eval.DistanceScale * impactPopScale;
            float distanceMeters = distSqr > 0.0001f ? Mathf.Sqrt(distSqr) : 0f;
            MobDetailLod detailLod = eval.DetailLod;

            float baseWidth = entry.Descriptor.Category == MobCategory.Boss
                ? MobHealthBarWidget.BossWidth
                : MobHealthBarWidget.StandardWidth;
            float scaledWidth = baseWidth * eval.DistanceScale;
            bool willShowTags = showDynamicTags && detailLod != MobDetailLod.FarSilhouette && traits != MobDynamicTrait.None;
            bool willShowTelemetry = showTacticalTelemetry && detailLod == MobDetailLod.ClosePrecision;
            float envelopeH = MobHealthBarWidget.TotalEnvelopeHeight +
                              (willShowTags ? 15f : 0f) +
                              (willShowTelemetry ? 12f : 0f);
            float scaledHeight = envelopeH * eval.DistanceScale;

            var candidate = new SelectedCandidate
            {
                Entry = entry,
                CurrentHp = currentHp,
                MaxHp = maxHp,
                DistanceMeters = distanceMeters,
                Scale = finalScale,
                Alpha = finalAlpha * barOpacity,
                PriorityScore = eval.PriorityScore,
                IsInvulnerable = entity.IsInvurnerable,
                IsRecentlyDamaged = isRecentlyDamaged,
                DetailLod = detailLod,
                Traits = traits,
            };

            float rightDeltaPad = (deltaMode != HitDeltaDisplayMode.Off && detailLod != MobDetailLod.FarSilhouette)
                ? 50f * eval.DistanceScale
                : 0f;
            float minBarCenterX = (scaledWidth * 0.5f) + 12f;
            float maxBarCenterX = MathF.Max(minBarCenterX + 8f, canvasW - (scaledWidth * 0.5f) - rightDeltaPad - 10f);
            float minBarCenterY = (scaledHeight * 0.5f) + 14f;
            float maxBarCenterY = MathF.Max(minBarCenterY + 24f, canvasH - (scaledHeight * 0.5f) - 18f);

            float barCenterX = Mathf.Clamp(screenPt.x * invCanvasScale, minBarCenterX, maxBarCenterX);
            float rawCenterY = screenPt.y * invCanvasScale;
            bool insideTopCompassX = Mathf.Abs(barCenterX - (canvasW * 0.5f)) < (canvasW * 0.24f);
            float effectiveMaxY = insideTopCompassX
                ? MathF.Max(minBarCenterY + 24f, canvasH - (scaledHeight * 0.5f) - 72f)
                : maxBarCenterY;

            var placement = new ScreenBarPlacement
            {
                EntityId = entry.EntityInstanceId,
                X = barCenterX,
                Y = Mathf.Clamp(rawCenterY, minBarCenterY, effectiveMaxY),
                Width = scaledWidth,
                Height = scaledHeight,
                Depth = screenPt.z,
                PriorityScore = eval.PriorityScore,
            };

            if (selectedCount < maxVisible)
            {
                int writeIdx = selectedCount++;
                _selectedBuffer[writeIdx] = candidate;
                _placementBuffer[writeIdx] = placement;

                if (selectedCount == maxVisible)
                {
                    RecomputeLowestPriority(maxVisible, out lowestScoreIndex, out lowestScore);
                }
            }
            else
            {
                _selectedBuffer[lowestScoreIndex] = candidate;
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

        // CrewStatusHud'un aktif co-op oyuncu kutularını 0 B/frame okuyup çakışmayı önle
        int obstacleCount = CollectCrewScreenObstacles();
        ScreenOverlapSolver.ResolveWithObstacles(
            _placementBuffer.AsSpan(0, selectedCount),
            selectedCount,
            _crewObstacleBuffer.AsSpan(0, obstacleCount),
            minScreenY: 26f,
            maxScreenY: Mathf.Max(72f, canvasH - 58f));

        MobLanguageMode effectiveLanguage = ResolveEffectiveLanguage(hud.LanguageMode, now);
        HpTextFormat hpFormat = hud.HpFormat;
        HpTextPlacement hpPlacement = hud.HpPlacement;
        bool showHpText = hpFormat != HpTextFormat.Hidden;
        bool showName = hud.ShowCreatureName;
        float criticalPulse = MobVisibilityEvaluator.EvaluateCriticalPulse(now);

        _slotPool.BeginFrame();

        for (int p = 0; p < selectedCount; p++)
        {
            ref ScreenBarPlacement placement = ref _placementBuffer[p];
            int candIdx = FindCandidateIndexByEntityId(selectedCount, placement.EntityId);
            if (candIdx < 0)
            {
                continue;
            }

            ref SelectedCandidate cand = ref _selectedBuffer[candIdx];
            TrackedMobEntry entry = cand.Entry;

            int slotIdx = _slotPool.AcquireSlot(entry.EntityInstanceId, cand.CurrentHp, cand.MaxHp, out bool isNewlyBound);
            if (slotIdx < 0)
            {
                continue;
            }

            WidgetSlotState slotState = _slotPool[slotIdx];
            slotState.SyncFromPersistentChip(in entry.PersistentChipState);

            MobHealthBarWidget widget = _widgets[slotIdx];
            MobCategory category = entry.Descriptor.Category;
            MobDetailLod lod = cand.DetailLod;

            widget.ApplyCategoryStyle(
                category,
                hpPlacement,
                entry.Profile.BossPhaseTickCount,
                showName);

            widget.SetNameVisible(showName);
            if (showName)
            {
                string displayName = !string.IsNullOrEmpty(entry.CustomPetName)
                    ? entry.CustomPetName!
                    : entry.Descriptor.GetDisplayName(effectiveLanguage);
                if (slotState.TryRefreshNameText(displayName, out string cachedName) || isNewlyBound)
                {
                    widget.SetNameString(cachedName);
                }
            }

            bool showTagsForLod = showDynamicTags && lod != MobDetailLod.FarSilhouette;
            string rawTraitText = showTagsForLod
                ? SpeciesProfileCatalog.ResolveTraitLabel(cand.Traits, effectiveLanguage)
                : string.Empty;
            bool traitChanged = slotState.TryRefreshTraitText(rawTraitText, out string cachedTrait);
            widget.UpdateStateTag(showTagsForLod, cand.Traits, traitChanged || isNewlyBound, cachedTrait);

            bool showHpForLod = showHpText && lod != MobDetailLod.FarSilhouette;
            widget.SetHpVisible(showHpForLod);
            if (showHpForLod &&
                (slotState.TryRefreshHpText(cand.CurrentHp, cand.MaxHp, hpFormat, effectiveLanguage, lod, out string cachedHp) || isNewlyBound))
            {
                widget.SetHpString(cachedHp);
            }

            widget.UpdateRulerTicks(
                showPrecisionRulerTicks,
                cand.MaxHp,
                category,
                entry.Profile.BossPhaseTickCount,
                lod,
                slotState.ChipState.IsCriticalLowHp);

            bool isArmored = (cand.Traits & MobDynamicTrait.ArmoredShell) != 0;
            widget.UpdateBarRatiosAndColors(
                category,
                slotState.ChipState.PrimaryRatio,
                slotState.ChipState.ChipRatio,
                slotState.ChipState.HealOriginRatio,
                slotState.ChipState.HealHighlightAlpha,
                slotState.ChipState.FlashNormalized,
                cand.IsInvulnerable,
                isArmored,
                slotState.ChipState.IsCriticalLowHp,
                criticalPulse);

            bool showTelemetryForLod = showTacticalTelemetry && lod == MobDetailLod.ClosePrecision;
            int currentHpTenths = HpTextFormatter.QuantizeDisplayHpTenths(cand.CurrentHp);
            bool telemetryChanged = slotState.TryRefreshTelemetryText(
                cand.DistanceMeters,
                currentHpTenths,
                slotState.ChipState.LastHitDamageTenths,
                cand.IsRecentlyDamaged,
                effectiveLanguage,
                showTelemetryForLod ? lod : MobDetailLod.FarSilhouette,
                out string cachedTelemetry);
            widget.UpdateTacticalTelemetry(
                showTelemetryForLod,
                hpPlacement,
                telemetryChanged || isNewlyBound,
                cachedTelemetry);

            int dmgDeltaTenths = slotState.ChipState.DisplayedDamageTenths;
            float dmgAlpha = slotState.ChipState.DeltaAlpha;
            int healDeltaTenths = slotState.ChipState.DisplayedHealTenths;
            float healAlpha = slotState.ChipState.HealAlpha;

            bool useHealDelta = (dmgDeltaTenths <= 0 || dmgAlpha <= 0.01f) && healDeltaTenths > 0 && healAlpha > 0.01f;
            int deltaMagnitudeTenths = useHealDelta ? healDeltaTenths : dmgDeltaTenths;
            float deltaAlpha = useHealDelta ? healAlpha : dmgAlpha;
            int comboHits = (!useHealDelta && showCombo) ? slotState.ChipState.ComboHitCount : 1;

            bool deltaTextChanged = slotState.TryRefreshSignedDeltaTenthsText(
                deltaMagnitudeTenths,
                comboHits,
                useHealDelta,
                out string cachedDelta);
            HitDeltaDisplayMode effectiveDeltaMode = lod == MobDetailLod.FarSilhouette
                ? HitDeltaDisplayMode.Off
                : deltaMode;
            widget.UpdateSignedDelta(
                effectiveDeltaMode,
                deltaMagnitudeTenths,
                useHealDelta,
                deltaAlpha,
                deltaTextChanged || isNewlyBound,
                cachedDelta);

            widget.SetPlacementAndOpacity(
                placement.X,
                placement.Y,
                cand.Scale,
                cand.Alpha);
            widget.SetVisible(true);
        }

        _slotPool.EndFrameReleaseUnused();
        for (int s = 0; s < MobHealthBarConfig.AbsoluteMaxPoolSize; s++)
        {
            if (!_slotPool[s].IsBound)
            {
                _widgets[s].SetVisible(false);
            }
        }
    }

    private static Vector3 ResolveSmoothedWorldAnchor(
        TrackedMobEntry entry,
        Transform rootTransform,
        float extraPetTagClearance,
        float dt)
    {
        Vector3 rootPos = rootTransform.position;
        float fallbackY = rootPos.y + entry.VerticalAnchorOffset + extraPetTagClearance;
        float targetY = fallbackY;
        float targetOffsetX = 0f;
        float targetOffsetZ = 0f;

        Renderer? rend = entry.CachedRenderer;
        if (rend != null && rend.enabled)
        {
            Bounds b = rend.bounds;
            if (b.size.y > 0.08f && b.size.y < 8.5f)
            {
                float liveTopY = b.max.y + entry.Descriptor.HeadPadding + extraPetTagClearance;
                float clampedLiveY = Mathf.Clamp(liveTopY, fallbackY - 1.35f, fallbackY + 1.85f);
                float weight = entry.Profile.LiveBoundsWeight;
                targetY = Mathf.Lerp(fallbackY, clampedLiveY, weight);
            }

            if (b.size.x > 0.08f && b.size.x < 14.0f && b.size.z > 0.08f && b.size.z < 14.0f)
            {
                SpeciesProfileCatalog.ComputeBlendedHorizontalOffset(
                    rootPos.x,
                    rootPos.z,
                    b.center.x,
                    b.center.z,
                    blendWeight: 0.60f,
                    maxRadius: 2.0f,
                    out targetOffsetX,
                    out targetOffsetZ);
            }
        }

        if (!entry.HasSmoothedAnchorY)
        {
            entry.SmoothedAnchorY = targetY;
            entry.HasSmoothedAnchorY = true;
        }
        else
        {
            entry.SmoothedAnchorY = SpeciesProfileCatalog.SmoothVerticalAnchor(
                entry.SmoothedAnchorY,
                targetY,
                dt,
                entry.Profile.PostureSmoothingSpeed);
        }

        if (!entry.HasSmoothedAnchorXZ)
        {
            entry.SmoothedAnchorOffsetX = targetOffsetX;
            entry.SmoothedAnchorOffsetZ = targetOffsetZ;
            entry.HasSmoothedAnchorXZ = true;
        }
        else
        {
            entry.SmoothedAnchorOffsetX = SpeciesProfileCatalog.SmoothVerticalAnchor(
                entry.SmoothedAnchorOffsetX,
                targetOffsetX,
                dt,
                entry.Profile.PostureSmoothingSpeed);
            entry.SmoothedAnchorOffsetZ = SpeciesProfileCatalog.SmoothVerticalAnchor(
                entry.SmoothedAnchorOffsetZ,
                targetOffsetZ,
                dt,
                entry.Profile.PostureSmoothingSpeed);
        }

        Vector3 anchor = new(
            rootPos.x + entry.SmoothedAnchorOffsetX,
            entry.SmoothedAnchorY,
            rootPos.z + entry.SmoothedAnchorOffsetZ);
        entry.LastValidWorldAnchor = anchor;
        return anchor;
    }

    private static MobDynamicTrait ResolveDynamicTraits(
        TrackedMobEntry entry,
        Network_Entity entity,
        bool showStarvingDomesticAlert)
    {
        MobDynamicTrait traits = MobDynamicTrait.None;

        // 1. Köpekbalığı (Salı Isırıyor + Saldırıyor)
        AI_StateMachine_Shark? sharkSm = entry.SharkStateMachine;
        if ((object?)sharkSm != null && sharkSm != null)
        {
            AI_State_Attack_Block_Shark? biteState = sharkSm.biteRaftState;
            if ((object?)biteState != null && biteState != null &&
                (biteState.isBitingRaft || biteState.startedBitingBlock || sharkSm.currentState == biteState))
            {
                traits |= MobDynamicTrait.BitingRaft;
            }
            else if (sharkSm.targetToAttack != null ||
                     (sharkSm.diveState != null && sharkSm.currentState == sharkSm.diveState))
            {
                traits |= MobDynamicTrait.AggressiveTarget;
            }

            return traits;
        }

        // 2. Martı (Yuvasında sakin = PeacefulNesting, Ekin gagalıyorsa = CropRaider)
        Seagull? seagull = entry.SeagullBehaviour;
        if ((object?)seagull != null && seagull != null)
        {
            SeagullState state = seagull.currentState;
            if (state == SeagullState.Ruva)
            {
                traits |= MobDynamicTrait.PeacefulNesting;
            }
            else if (state == SeagullState.Peck ||
                     (state == SeagullState.Dive && seagull.targetCropplot != null))
            {
                traits |= MobDynamicTrait.CropRaider;
            }

            return traits;
        }

        // 3. Evcil / Ada Vahşi Hayvanları (Lama, Keçi, Tavuk)
        AI_NetworkBehaviour_Domestic? domestic = entry.DomesticBehaviour;
        if ((object?)domestic != null && domestic != null)
        {
            if (!domestic.IsTamed)
            {
                traits |= MobDynamicTrait.WildCatchable;
            }
            else if (showStarvingDomesticAlert && domestic.IsStarving)
            {
                traits |= MobDynamicTrait.StarvingPet;
            }

            RareMaterial? rare = domestic.rareMaterialScript;
            if ((object?)rare != null && rare != null &&
                rare.randomizer != null &&
                rare.randomizer.lastRandomizedIndex > 0)
            {
                traits |= MobDynamicTrait.RareVariant;
            }

            return traits;
        }

        // 4. Alfa Sırtlan (Beslenme / İyileşme fazı + Kalkan)
        AI_StateMachine_HyenaBoss? hyenaBoss = entry.HyenaBossStateMachine;
        if ((object?)hyenaBoss != null && hyenaBoss != null)
        {
            if (hyenaBoss.eatState != null && hyenaBoss.currentState == hyenaBoss.eatState)
            {
                traits |= MobDynamicTrait.HealingPhase;
            }

            if (entity.IsInvurnerable)
            {
                traits |= MobDynamicTrait.ArmoredShell;
            }

            return traits;
        }

        // 5. Gergedan Köpekbalığı (Varuna Boss)
        AI_StateMachine_Boss_Varuna? varunaBoss = entry.BossVarunaStateMachine;
        if ((object?)varunaBoss != null && varunaBoss != null)
        {
            if (entity.IsInvurnerable)
            {
                traits |= MobDynamicTrait.ArmoredShell;
            }

            if (varunaBoss.enemyTarget != null)
            {
                traits |= MobDynamicTrait.AggressiveTarget;
            }

            return traits;
        }

        // 6. Buz Böceği (Kabuk Kalkanı)
        AI_NetworkBehaviour_Roach? roach = entry.RoachBehaviour;
        if ((object?)roach != null && roach != null)
        {
            bool inProtection = roach.protectionState != null &&
                                entry.StateMachine != null &&
                                entry.StateMachine.currentState == roach.protectionState;
            if (inProtection || entity.IsInvurnerable)
            {
                traits |= MobDynamicTrait.ArmoredShell;
            }

            return traits;
        }

        // 7. Balon Balığı (Zehirli Patlama Tehlikesi)
        AI_StateMachine_PufferFish? puffer = entry.PufferStateMachine;
        if ((object?)puffer != null && puffer != null)
        {
            if (puffer.state_explode != null && puffer.currentState == puffer.state_explode)
            {
                traits |= MobDynamicTrait.ExplosiveHazard;
            }

            return traits;
        }

        // 8. Kaya Kuşu / Kervan Kaya Kuşu
        AI_StateMachine_StoneBird? stoneBird = entry.StoneBirdStateMachine;
        if ((object?)stoneBird != null && stoneBird != null)
        {
            if ((stoneBird.dropStoneState != null && stoneBird.currentState == stoneBird.dropStoneState) ||
                stoneBird.target != null)
            {
                traits |= MobDynamicTrait.AggressiveTarget;
            }

            return traits;
        }

        // 9. Ayı / Kutup Ayısı / Anne Ayı
        AI_StateMachine_Bear? bear = entry.BearStateMachine;
        if ((object?)bear != null && bear != null)
        {
            if (bear.closestTargetPlayer != null)
            {
                traits |= MobDynamicTrait.AggressiveTarget;
            }

            if (entry.Descriptor.Category == MobCategory.Boss && entity.IsInvurnerable)
            {
                traits |= MobDynamicTrait.ArmoredShell;
            }

            return traits;
        }

        // 10. Yaban Domuzu / Domuz
        AI_StateMachine_Boar? boar = entry.BoarStateMachine;
        if ((object?)boar != null && boar != null)
        {
            if (boar.enemyTarget != null || boar.IsCurrentlyFearless)
            {
                traits |= MobDynamicTrait.AggressiveTarget;
            }

            return traits;
        }

        // Genel Boss dokunulmazlık güvenliği
        if (entry.Descriptor.Category == MobCategory.Boss && entity.IsInvurnerable)
        {
            traits |= MobDynamicTrait.ArmoredShell;
        }

        return traits;
    }

    private int CollectCrewScreenObstacles()
    {
        EnsureCrewBridgeBound();
        if (_crewBoxCountFn == null || _crewTryGetBoxFn == null)
        {
            return 0;
        }

        int rawCount = _crewBoxCountFn();
        if (rawCount <= 0)
        {
            return 0;
        }

        int limit = Math.Min(rawCount, MaxCrewObstacles);
        int written = 0;
        for (int i = 0; i < limit; i++)
        {
            if (_crewTryGetBoxFn(i, out float cx, out float cy, out float w, out float h) && w > 0f && h > 0f)
            {
                _crewObstacleBuffer[written++] = new ScreenObstacleBox(cx, cy, w, h);
            }
        }

        return written;
    }

    private static void EnsureCrewBridgeBound()
    {
        if (_crewBridgeProbeDone || !Raft_Network.WorldHasBeenRecieved)
        {
            return;
        }

        _crewBridgeProbeDone = true;
        try
        {
            Type? apiType = AccessTools.TypeByName("RaftSimplified.CrewStatusHud.Runtime.CrewStatusExternalApi");
            if (apiType == null)
            {
                return;
            }

            System.Reflection.MethodInfo? countGetter = apiType.GetProperty(
                "ActiveScreenBoxCount",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                ?.GetGetMethod(nonPublic: false);

            System.Reflection.MethodInfo? tryGetMethod = apiType.GetMethod(
                "TryGetActiveScreenBox",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

            if (countGetter != null && tryGetMethod != null)
            {
                _crewBoxCountFn = Delegate.CreateDelegate(
                    typeof(Func<int>),
                    countGetter,
                    throwOnBindFailure: false) as Func<int>;

                _crewTryGetBoxFn = Delegate.CreateDelegate(
                    typeof(TryGetCrewScreenBoxDelegate),
                    tryGetMethod,
                    throwOnBindFailure: false) as TryGetCrewScreenBoxDelegate;
            }
        }
        catch
        {
            _crewBoxCountFn = null;
            _crewTryGetBoxFn = null;
        }
    }

    private void RecomputeLowestPriority(int count, out int lowestIdx, out float lowestVal)
    {
        lowestIdx = 0;
        lowestVal = _selectedBuffer[0].PriorityScore;
        for (int i = 1; i < count; i++)
        {
            float s = _selectedBuffer[i].PriorityScore;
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
            if (_selectedBuffer[i].Entry.EntityInstanceId == entityId)
            {
                return i;
            }
        }

        return -1;
    }

    private void HideAllWidgetsImmediate()
    {
        if (_allHiddenState)
        {
            return;
        }

        for (int i = 0; i < MobHealthBarConfig.AbsoluteMaxPoolSize; i++)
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
        if (Player.LocalPlayerIsDead || Dialogue_UI.IsShowingDialogue || IsSeaChartModalOpen())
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
        if (!_seaChartProbeDone && Raft_Network.WorldHasBeenRecieved)
        {
            _seaChartProbeDone = true;
            try
            {
                Type? t = AccessTools.TypeByName("RaftSimplified.SeaChart.Runtime.SeaChartHudAndModalController");
                System.Reflection.MethodInfo? getter = t?.GetProperty(
                    "IsMapModalOpen",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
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

        Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
        if (localPlayer == null)
        {
            Raft_Network? net = ComponentManager<Raft_Network>.Value;
            if (net != null)
            {
                localPlayer = net.GetLocalPlayer();
            }
        }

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
            if (defaultLayer >= 0)
            {
                mask |= 1 << defaultLayer;
            }

            if (blockLayer >= 0)
            {
                mask |= 1 << blockLayer;
            }

            if (obsLayer >= 0)
            {
                mask |= 1 << obsLayer;
            }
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

    private static bool CheckLineOfSightBlocked(Vector3 camPos, Vector3 anchorWorld, Transform mobRoot, int layerMask)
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

        if (hitTransform == mobRoot || hitTransform.IsChildOf(mobRoot))
        {
            return false;
        }

        return true;
    }

    private static void RefreshDomesticCustomNameThrottled(
        TrackedMobEntry entry,
        AI_NetworkBehaviour_Domestic domestic,
        float now,
        bool showCustomPetNames)
    {
        if (!showCustomPetNames)
        {
            entry.CustomPetName = null;
            return;
        }

        if (now < entry.NextPetNameCheckTime)
        {
            return;
        }

        entry.NextPetNameCheckTime = now + 2.0f;

        if (!domestic.IsTamed || domestic.nameTag == null)
        {
            entry.CustomPetName = null;
            return;
        }

        string? rawTag = domestic.nameTag.GetText();
        if (string.IsNullOrWhiteSpace(rawTag))
        {
            entry.CustomPetName = null;
            return;
        }

        if (!string.Equals(entry.LastRawPetTag, rawTag, StringComparison.Ordinal))
        {
            entry.LastRawPetTag = rawTag;
            entry.CustomPetName = rawTag.Trim();
        }
    }

    private MobLanguageMode ResolveEffectiveLanguage(MobLanguageMode configuredMode, float now)
    {
        if (configuredMode != MobLanguageMode.GameLocalized)
        {
            return configuredMode;
        }

        if (now >= _nextLanguageCheckTime)
        {
            _nextLanguageCheckTime = now + 2.0f;
            string? lang = CurrentLanguageFieldRef(null!);
            string? code = CurrentLanguageCodeFieldRef(null!);

            bool isTurkish =
                (!string.IsNullOrEmpty(code) && code!.StartsWith("tr", StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(lang) &&
                 (lang!.IndexOf("Turk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                  lang.IndexOf("Türk", StringComparison.OrdinalIgnoreCase) >= 0));

            _cachedEffectiveGameLanguage = isTurkish ? MobLanguageMode.Turkish : MobLanguageMode.English;
        }

        return _cachedEffectiveGameLanguage;
    }
}
