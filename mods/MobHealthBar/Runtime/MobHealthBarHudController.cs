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
/// Ekran uzayı yansıtmalı (Screen-Space Overlay), sabit havuzlu ve kare başına <c>0 B</c> GC tahsisatlı
/// yaratık can barı HUD yöneticisi.
/// </summary>
internal sealed class MobHealthBarHudController : MonoBehaviour
{
    private struct SelectedCandidate
    {
        public TrackedMobEntry Entry;
        public float CurrentHp;
        public float MaxHp;
        public float Scale;
        public float Alpha;
        public float PriorityScore;
        public bool IsInvulnerable;
    }

    private static MobHealthBarHudController? _instance;

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguage");

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageCodeFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mLanguageCode");

    private readonly WidgetSlotPool _slotPool = new(MobHealthBarConfig.AbsoluteMaxPoolSize);
    private readonly MobHealthBarWidget[] _widgets = new MobHealthBarWidget[MobHealthBarConfig.AbsoluteMaxPoolSize];
    private readonly SelectedCandidate[] _selectedBuffer = new SelectedCandidate[MobHealthBarConfig.AbsoluteMaxPoolSize];
    private readonly ScreenBarPlacement[] _placementBuffer = new ScreenBarPlacement[MobHealthBarConfig.AbsoluteMaxPoolSize];

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GameObject? _barsContainerGo;
    private bool _allHiddenState = true;
    private bool _userToggledHidden;

    // Kamera, oyuncu ve katman maskesi önbellekleri
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;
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

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Envanter, duraklatma ve diğer oyun menülerinin altında kalması için düşük sortingOrder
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
            _widgets[i] = new MobHealthBarWidget(containerRect, i, fontAsset, MobBarFontProvider.UnderlayShadowMaterial);
        }

        _barsContainerGo.SetActive(false);
        _allHiddenState = true;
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
            // Dünya ve ek landmark sahneleri yüklenirken erken spawn olan AI kayıtlarını silmeden yalnızca UI'ı gizli tut
            HideAllWidgetsImmediate();
            return;
        }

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

        float dt = Time.unscaledDeltaTime;
        float now = Time.unscaledTime;
        int frameCount = Time.frameCount;

        Transform camTransform = cam.transform;
        Vector3 camPos = camTransform.position;
        Vector3 camFwd = camTransform.forward;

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
        HitDeltaDisplayMode deltaMode = hud.HitDeltaMode;
        int occlusionMask = checkLos ? ResolveOcclusionLayerMask() : 0;

        int selectedCount = 0;
        int lowestScoreIndex = 0;
        float lowestScore = float.MaxValue;

        // Yoğun dizide geriye doğru sıfır-tahsisatlı tarama (yok edilmiş nesneler anında O(1) temizlenir)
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

            if (!rootTransform.gameObject.activeInHierarchy)
            {
                continue;
            }

            float currentHp = healthStat.Value;
            float maxHp = healthStat.Max;

            if (entry.LastObservedHp > 0f && currentHp < entry.LastObservedHp - 0.05f)
            {
                entry.LastDamagedUnscaledTime = now;
            }

            entry.LastObservedHp = currentHp;

            if (currentHp <= 0f || maxHp <= 0f)
            {
                continue;
            }

            bool carriedByLocal = false;
            float extraPetTagClearance = 0f;
            AI_NetworkBehaviour_Domestic? domestic = entry.DomesticBehaviour;
            if ((object?)domestic != null && domestic != null)
            {
                if ((object?)domestic.carryScript != null &&
                    domestic.carryScript.carryingPlayer != null &&
                    domestic.carryScript.carryingPlayer.IsLocalPlayer)
                {
                    carriedByLocal = true;
                }

                RefreshDomesticCustomNameThrottled(entry, domestic, now, showCustomPetNames);
                if (!string.IsNullOrEmpty(entry.CustomPetName))
                {
                    extraPetTagClearance = 0.22f;
                }
            }

            Vector3 anchorWorld = rootTransform.position;
            anchorWorld.y += entry.VerticalAnchorOffset + extraPetTagClearance;

            float dx = anchorWorld.x - camPos.x;
            float dy = anchorWorld.y - camPos.y;
            float dz = anchorWorld.z - camPos.z;
            float distSqr = dx * dx + dy * dy + dz * dz;

            float maxAllowedDist = entry.Descriptor.Category == MobCategory.Boss
                ? visOpts.BossMaxDistance
                : visOpts.MaxDistance;
            if (distSqr > maxAllowedDist * maxAllowedDist)
            {
                continue;
            }

            float invDist = distSqr > 0.0001f ? (1f / Mathf.Sqrt(distSqr)) : 0f;
            float camDot = (dx * camFwd.x + dy * camFwd.y + dz * camFwd.z) * invDist;
            if (camDot <= MobVisibilityEvaluator.MinForwardDot)
            {
                continue;
            }

            float secondsSinceDamaged = now - entry.LastDamagedUnscaledTime;
            var candidateInput = new MobCandidateInput(
                category: entry.Descriptor.Category,
                currentHp: currentHp,
                maxHp: maxHp,
                distanceSquared: distSqr,
                cameraForwardDot: camDot,
                secondsSinceLastDamaged: secondsSinceDamaged,
                isInvulnerable: entity.IsInvurnerable,
                isCarriedByLocalPlayer: carriedByLocal);

            MobEvaluationResult eval = MobVisibilityEvaluator.Evaluate(in candidateInput, in visOpts);
            if (!eval.IsVisible)
            {
                continue;
            }

            // Dolmuş aday tamponunda en düşük öncelikli adaydan bile düşükse WorldToScreenPoint ve Linecast yapmadan ele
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

            float finalAlpha = eval.DistanceAlpha;
            if (checkLos && occlusionMask != 0)
            {
                bool dueCheck = (frameCount - entry.LastOcclusionCheckFrame) > 12 ||
                                (((frameCount + entry.StaggerSeed) & 3) == 0);
                if (dueCheck)
                {
                    entry.LastOcclusionCheckFrame = frameCount;
                    entry.IsOccluded = CheckLineOfSightBlocked(camPos, anchorWorld, rootTransform, occlusionMask);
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

            float baseWidth = entry.Descriptor.Category == MobCategory.Boss
                ? MobHealthBarWidget.BossWidth
                : MobHealthBarWidget.StandardWidth;
            float scaledWidth = baseWidth * eval.DistanceScale;
            float scaledHeight = MobHealthBarWidget.TotalEnvelopeHeight * eval.DistanceScale;

            var candidate = new SelectedCandidate
            {
                Entry = entry,
                CurrentHp = currentHp,
                MaxHp = maxHp,
                Scale = eval.DistanceScale,
                Alpha = finalAlpha * barOpacity,
                PriorityScore = eval.PriorityScore,
                IsInvulnerable = entity.IsInvurnerable,
            };

            float rightDeltaPad = deltaMode != HitDeltaDisplayMode.Off ? 34f * eval.DistanceScale : 0f;
            float minBarCenterX = (scaledWidth * 0.5f) + 10f;
            float maxBarCenterX = MathF.Max(minBarCenterX + 8f, canvasW - (scaledWidth * 0.5f) - rightDeltaPad - 10f);
            float minBarCenterY = (scaledHeight * 0.5f) + 12f;
            float maxBarCenterY = MathF.Max(minBarCenterY + 24f, canvasH - (scaledHeight * 0.5f) - 18f);

            float barCenterX = Mathf.Clamp(screenPt.x * invCanvasScale, minBarCenterX, maxBarCenterX);
            float rawCenterY = screenPt.y * invCanvasScale;
            // Üst orta pusula (PlayerCompass) koridorunda martı/yaratık barlarının çakışmasını önle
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

        // Ekran uzayında üst üste binen barları dikeyde nazikçe ayrıştır ve yarım piksele oturt
        ScreenOverlapSolver.Resolve(
            _placementBuffer.AsSpan(0, selectedCount),
            selectedCount,
            minScreenY: 26f,
            maxScreenY: Mathf.Max(72f, canvasH - 58f));

        MobLanguageMode effectiveLanguage = ResolveEffectiveLanguage(hud.LanguageMode, now);
        HpTextFormat hpFormat = hud.HpFormat;
        bool showHpText = hpFormat != HpTextFormat.Hidden;
        bool showName = hud.ShowCreatureName;
        float chipHold = hud.ChipHoldSeconds;
        float chipGlide = hud.ChipGlideSpeed;

        _slotPool.BeginFrame();

        // ScreenOverlapSolver sıralamayı yerinde değiştirdiği için EntityId üzerinden seçili adayı eşle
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
            if (!isNewlyBound)
            {
                slotState.ChipState.ObserveHealth(cand.CurrentHp, cand.MaxHp, holdSeconds: chipHold);
            }

            slotState.ChipState.Step(dt, glideSpeedPerSecond: chipGlide);

            MobHealthBarWidget widget = _widgets[slotIdx];
            MobCategory category = entry.Descriptor.Category;

            widget.ApplyCategoryStyle(category, showHpText);
            widget.SetNameVisible(showName);
            if (showName)
            {
                string displayName = !string.IsNullOrEmpty(entry.CustomPetName)
                    ? entry.CustomPetName!
                    : entry.Descriptor.GetDisplayName(effectiveLanguage);
                if (slotState.TryRefreshNameText(displayName, out string cachedName))
                {
                    widget.SetNameString(cachedName);
                }
            }

            widget.SetHpVisible(showHpText);
            if (showHpText && slotState.TryRefreshHpText(cand.CurrentHp, cand.MaxHp, hpFormat, effectiveLanguage, out string cachedHp))
            {
                widget.SetHpString(cachedHp);
            }

            widget.UpdateBarRatiosAndColors(
                category,
                slotState.ChipState.PrimaryRatio,
                slotState.ChipState.ChipRatio,
                slotState.ChipState.FlashNormalized,
                cand.IsInvulnerable);

            int dmgDelta = slotState.ChipState.DisplayedDamageDelta;
            bool deltaTextChanged = slotState.TryRefreshDeltaText(dmgDelta, out string cachedDelta);
            widget.UpdateHitDelta(
                deltaMode,
                dmgDelta,
                slotState.ChipState.DeltaAlpha,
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
            // Oyuncu vanilla F2 (UIState) ile HUD'u gizlediğinde barlar da %100 vanilla gibi gizlenir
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

        // Suda yüzen köpekbalığı / balon balığı için su yüzeyi, oyuncu ve eşya katmanlarını hariç tut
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
