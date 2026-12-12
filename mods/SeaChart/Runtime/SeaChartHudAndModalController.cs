using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.SeaChart.Configuration;
using RaftSimplified.SeaChart.Core;
using RaftSimplified.SeaChart.Patches;
using TMPro;
using UnityEngine;
using UnityEngine.AzureSky;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <para>
/// İki katmanlı denizci seyir arayüzü:
/// 1) <b>Entegre Yarı-3D HUD Minimap (<c>F10</c>)</b>: Güvenli köşe alanında pirinç/parşömen dairesel çerçeve,
///    %100 opak kartografik deniz zemini üzerinde 15 Hz yarı-3D izometrik kabartma görünümü, dönen K/D/G/B kerteriz halkası,
///    rüzgar oku, co-op arkadaşlar, aktif alıcı sinyalleri ve kenar-kıstırmalı pinler.
/// 2) <b>Tam Ekran Etkileşimli Parşömen Harita (<c>M</c> / <c>Esc</c>)</b>: Çözünürlüğe uyumlu parşömen rulosu
///    üzerinde kanvas-yerel koordinatla sürükle/kaydır, yakınlaştır (<c>35m..3600m</c>), Stratejik Keşif Haritası
///    (%100 opak kartografik deniz + pürüzsüz keşif sisi + sürekli mürekkep seyir çizgisi + 2.5D sal kat planı + adalar)
///    ↔ Yarı-3D Canlı İzometrik Yakın Plan (360° döndürme, eğim ve en/boy 1:1 hizalı render),
///    sol tıkla pin ekleme ve sağ tıkla/listeden silme + pusula senkronu.
/// </para>
/// </summary>
internal sealed class SeaChartHudAndModalController : MonoBehaviour
{
    private const int MaxOverlayMarkers = 32;
    private const int MaxRadarBlips = 16;
    private const int MaxTrailSegments = 128;
    private const int MaxDeckDotWidgets = 256;
    private const int MaxMinimapDeckDotWidgets = 128;
    private const int MaxMinimapTrailSegments = 24;
    private const int PinRowPoolCount = 16;

    private static readonly float[] MinimapRangePresets = { 90f, 200f, 420f };
    private static readonly float[] ClientHandshakeRetryDelays = { 0.4f, 1.8f, 4.5f, 9.0f };
    private static readonly string[] LayerToggleNames = { "Yarı-3D", "Su", "Detay", "Izgara", "Akıntı", "Bilgi" };
    private static readonly string[] LayerToggleOnTexts =
    {
        "Yarı-3D: Açık",
        "Su: Açık",
        "Detay: Açık",
        "Izgara: Açık",
        "Akıntı: Açık",
        "Bilgi: Açık",
    };
    private static readonly string[] LayerToggleOffTexts =
    {
        "Yarı-3D: Kapalı",
        "Su: Kapalı",
        "Detay: Kapalı",
        "Izgara: Kapalı",
        "Akıntı: Kapalı",
        "Bilgi: Kapalı",
    };
    private const string CompassPinOnText = "Pusula ✓";
    private const string CompassPinOffText = "Pusula —";

    private sealed class MarkerDotSlot
    {
        public GameObject Root = null!;
        public RectTransform Rect = null!;
        public Image Icon = null!;
        public TextMeshProUGUI Label = null!;
        public bool Active;
        public float LastX = float.NaN;
        public float LastY = float.NaN;
        public string? LastText;
        public Color32 LastColor;
    }

    private sealed class PinListRowSlot
    {
        public GameObject Root = null!;
        public Image ColorDot = null!;
        public TextMeshProUGUI Title = null!;
        public TextMeshProUGUI Distance = null!;
        public Button FocusButton = null!;
        public Button CompassToggleButton = null!;
        public TextMeshProUGUI CompassToggleText = null!;
        public Button DeleteButton = null!;
        public int BoundPinId;
    }

    private sealed class DiscoveredChunkIsland
    {
        public double AbsX;
        public double AbsZ;
        public ChunkPointType PointType;
        public string Label = string.Empty;
    }

    private struct CachedRadarBlip
    {
        public double AbsX;
        public double AbsZ;
        public bool Targeted;
        public string Label;
    }

    private static readonly AccessTools.FieldRef<ChunkManager, Dictionary<ChunkPointType, List<ChunkPoint>>?> ChunkPointsRef =
        AccessTools.FieldRefAccess<ChunkManager, Dictionary<ChunkPointType, List<ChunkPoint>>?>("chunkPoints");

    private static readonly AccessTools.FieldRef<Raft, float> RaftNetworkVelocityRef =
        AccessTools.FieldRefAccess<Raft, float>("networkVelocity");

    private static readonly AccessTools.FieldRef<Raft, Vector3> RaftNetworkPositionRef =
        AccessTools.FieldRefAccess<Raft, Vector3>("networkPosition");

    private static readonly AccessTools.FieldRef<Raft, Rigidbody> RaftBodyRef =
        AccessTools.FieldRefAccess<Raft, Rigidbody>("body");

    public static SeaChartHudAndModalController? Instance { get; private set; }
    public static bool IsMapModalOpen => Instance != null && Instance._modalOpen;
    public static bool IsPinInputFocused => IsMapModalOpen && Instance != null && Instance._pinNameInput != null && Instance._pinNameInput.isFocused;
    public static int LastEscCloseFrame { get; private set; } = -1;

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GraphicRaycaster? _raycaster;
    private TMP_FontAsset? _font;
    private Material? _underlayMat;

    private readonly Semi3DReliefRenderer _reliefRenderer = new();
    private readonly Semi3DDynamicDirector _semi3DDirector = new();
    private readonly RaftFootprintScanner _footprintScanner = new();
    private readonly SeaChartTelemetryKinematics _telemetryKinematics = new();
    private SeaChartTelemetrySnapshot _latestTelemetry;
    private readonly List<DiscoveredChunkIsland> _discoveredIslands = new(32);
    private readonly CachedRadarBlip[] _cachedRadarBlips = new CachedRadarBlip[MaxRadarBlips];
    private int _cachedRadarBlipCount;
    private readonly int[] _pinLabelCacheIds = new int[PinRowPoolCount];
    private readonly int[] _pinLabelCacheDist = new int[PinRowPoolCount];
    private readonly string?[] _pinLabelCacheBase = new string?[PinRowPoolCount];
    private readonly string?[] _pinLabelCacheFormatted = new string?[PinRowPoolCount];
    private readonly List<RaycastResult> _raycastResults = new(16);
    private PointerEventData? _pointerEventData;

    // --- 1) HUD Minimap ---
    private GameObject? _minimapRoot;
    private RectTransform? _minimapRect;
    private RectTransform? _minimapMaskRect;
    private RectTransform? _minimapTelemetryRect;
    private CanvasGroup? _minimapCg;
    private Image? _minimapSeaBgImage;
    private RawImage? _minimapReliefImage;
    private RawImage? _minimapScrollingSeaImage;
    private RectTransform? _minimapScrollingSeaRect;
    private Image? _minimapInnerVignetteImage;
    private RectTransform? _minimapFovConeRect;
    private RectTransform? _minimapPlayerArrowRect;
    private RectTransform? _minimapDriftArrowRect;
    private RectTransform? _minimapRingRect;
    private RectTransform? _minimapBezelDialRect;
    private readonly TextMeshProUGUI?[] _minimapCardinalLabels = new TextMeshProUGUI?[4];
    private RectTransform? _minimapWindArrowRect;
    private TextMeshProUGUI? _minimapTelemetryText;
    private TextMeshProUGUI? _minimapZoomPillText;
    private readonly RectTransform?[] _minimapTrailSegments = new RectTransform?[MaxMinimapTrailSegments];
    private readonly Image?[] _minimapDeckDots = new Image?[MaxMinimapDeckDotWidgets];
    private readonly MarkerDotSlot[] _minimapMarkers = new MarkerDotSlot[MaxOverlayMarkers];
    private int _minimapRangeIndex = 1;
    private bool _minimapHiddenByUser;
    private bool _wasMinimapVisible;
    private float _lastScrollingOceanSize = -1f;
    private float _lastBezelSizePx = 188f;

    // --- 2) Tam Ekran Parşömen Harita ---
    private GameObject? _modalRoot;
    private RectTransform? _sheetRect;
    private RectTransform? _headerBarRect;
    private RectTransform? _sidePanelRect;
    private RawImage? _modalReliefImage;
    private RectTransform? _modalMapViewportRect;
    private GameObject? _modalReliefLayerGo;
    private GameObject? _modalStrategicLayerGo;
    private RawImage? _fogOverlayImage;
    private Texture2D? _fogTexture;
    private Color32[]? _fogPixels;
    private int _lastFogDirtyVersion = -1;
    private Image? _modalWatermarkImage;
    private RectTransform? _modalPlayerArrowRect;
    private TextMeshProUGUI? _modalModeButtonText;
    private TextMeshProUGUI? _headerMinimapModeBtnText;
    private Image? _sideMinimapStrategicBg;
    private TextMeshProUGUI? _sideMinimapStrategicLabel;
    private Image? _sideMinimapSemi3DBg;
    private TextMeshProUGUI? _sideMinimapSemi3DLabel;
    private TextMeshProUGUI? _modalCursorCoordText;
    private TextMeshProUGUI? _modalRaftStatsText;
    private TextMeshProUGUI? _modalYawPitchText;
    private TMP_InputField? _pinNameInput;
    private RectTransform? _pinListContentRect;
    private readonly Image?[] _colorSwatchBorders = new Image?[6];
    private readonly Image?[] _iconChoiceBorders = new Image?[6];
    private readonly Image?[] _layerToggleBgs = new Image?[6];
    private readonly TextMeshProUGUI?[] _layerToggleLabels = new TextMeshProUGUI?[6];
    private readonly PinListRowSlot[] _pinRows = new PinListRowSlot[PinRowPoolCount];
    private readonly MarkerDotSlot[] _modalMarkers = new MarkerDotSlot[MaxOverlayMarkers];
    private readonly RectTransform?[] _trailSegments = new RectTransform?[MaxTrailSegments];
    private readonly Image?[] _deckDots = new Image?[MaxDeckDotWidgets];

    private bool _modalOpen;
    private bool _modalSemi3DMode; // false = Stratejik Parşömen, true = Yarı-3D Canlı Kabartma
    private double _panOffsetAbsX;
    private double _panOffsetAbsZ;
    private float _modalZoomMeters = 520f;
    private float _modal3DYaw;
    private float _modal3DPitch = 52f;
    private bool _isDraggingMap;
    private int _dragButton = -1;
    private bool _dragMoved;
    private Vector2 _dragStartLocalPt;
    private Vector2 _lastDragLocalPt;

    private bool _ownsPlayerBusyFlag;
    private bool _ownsMovementLock;
    private bool _forceModalRenderNextFrame;
    private bool _forceMinimapRenderNextFrame;

    private byte _selectedPinColor;
    private PinIconKind _selectedPinIcon = PinIconKind.Flag;

    private float _nextFogRevealTime;
    private float _nextAutosaveTime;
    private float _nextTelemetryRefreshTime;
    private float _nextCompassSyncTime;
    private float _nextIslandScanTime;
    private float _nextRadarScanTime;
    private float _nextSkySampleTime;
    private float _nextStreamerSearchTime;
    private Streamer? _cachedStreamer;
    private float _cachedWindHeadingDeg = 180f;
    private float _cachedHourOfDay = 12f;
    private int _cachedClockHour = 12;
    private int _cachedClockMinute;
    private bool _hasSkyTime;
    private bool _clientHandshakeCompleted;
    private bool _clientHandshakeArmed;
    private float _clientWorldReceivedTime;
    private int _clientHandshakeAttemptsSent;
    private bool _hasNearestActiveRadar;
    private int _nearestRadarMeters;
    private bool _hasZoomPillCache;
    private bool _lastZoomPillSemi3D;
    private Semi3DContextKind _lastZoomPillContext;
    private int _lastZoomPillBucket = int.MinValue;
    private bool _hasInitializedTelemetry;
    private bool _lastTelemetryHasTime;
    private int _lastTelemetryHour = -1;
    private int _lastTelemetryMinute = -1;
    private bool _lastTelemetryAnchored;
    private int _lastTelemetrySpeedTenths = -1;
    private bool _lastTelemetryHasRadar;
    private int _lastTelemetryRadarMeters = -1;
    private int _lastSyncedPinVersion = -1;
    private int _lastShiftGeneration = -1;
    private bool _unlockedToastShownThisWorld;
    private float _lastSheetCanvasW = -1f;
    private float _lastSheetCanvasH = -1f;
    private bool? _renderedModeBtnSemi3D;
    private bool? _renderedHintSemi3D;
    private int _renderedHintYaw = int.MinValue;
    private int _renderedHintPitch = int.MinValue;
    private int _renderedHintZoom = int.MinValue;
    private int _lastCursorHoverX = int.MinValue;
    private int _lastCursorHoverZ = int.MinValue;
    private int _lastCursorDist = int.MinValue;

    public static void EnsureInitialized()
    {
        if (Instance != null)
        {
            return;
        }

        var host = new GameObject("RaftSimplified_SeaChart_UI")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<SeaChartHudAndModalController>();
        Instance.hideFlags |= HideFlags.HideAndDontSave;
    }

    public static void DestroyIfQuitting()
    {
        if (Instance != null)
        {
            Instance.ReleaseLocalTextures();
            Instance._reliefRenderer.ReleaseAll();
            Destroy(Instance.gameObject);
            Instance = null;
        }

        ParchmentProceduralArt.ReleaseAll();
        SeaChartRecipeRegistrar.ReleaseAssets();
        SeaChartFontProvider.Release();
    }

    public void MarkRaftStructureDirty() => _footprintScanner.MarkDirty();

    public void OnWorldShift(Vector3 shift)
    {
        SeaChartWorldStore.EnsureLoadedForCurrentWorld();
        SeaChartWorldStore.ActiveState.Coordinates.RecordWorldShift(shift.x, shift.z, Time.unscaledTime);
        _lastSyncedPinVersion = -1;
    }

    public void OnLeaveGame()
    {
        if (_modalOpen)
        {
            SetModalOpen(false);
        }
        else
        {
            ReleaseInputOwnership(ResolveLocalPlayer());
        }

        SeaChartWorldStore.SaveCurrentWorld();
        SeaChartWorldStore.ResetSession();
        SeaChartBridge.ClearCompassPins();
        CrewEmergencyBridge.ResetSession();
        _footprintScanner.Reset();
        _telemetryKinematics.Reset();
        _semi3DDirector.Reset();
        _latestTelemetry = default;
        _discoveredIslands.Clear();
        _cachedRadarBlipCount = 0;
        _cachedStreamer = null;
        _cachedWindHeadingDeg = 180f;
        _clientHandshakeCompleted = false;
        _clientHandshakeArmed = false;
        _clientWorldReceivedTime = 0f;
        _clientHandshakeAttemptsSent = 0;
        _nextStreamerSearchTime = 0f;
        _nextIslandScanTime = 0f;
        _nextRadarScanTime = 0f;
        _nextSkySampleTime = 0f;
        _hasSkyTime = false;
        _cachedHourOfDay = 12f;
        _hasNearestActiveRadar = false;
        _nearestRadarMeters = 0;
        _hasZoomPillCache = false;
        _lastZoomPillBucket = int.MinValue;
        _hasInitializedTelemetry = false;
        _lastSyncedPinVersion = -1;
        _lastShiftGeneration = -1;
        _lastFogDirtyVersion = -1;
        _unlockedToastShownThisWorld = false;
        _panOffsetAbsX = 0.0;
        _panOffsetAbsZ = 0.0;
        _wasMinimapVisible = false;

        if (_minimapReliefImage != null)
        {
            _minimapReliefImage.rectTransform.localRotation = Quaternion.identity;
        }

        if (_minimapRoot != null) _minimapRoot.SetActive(false);
    }

    public void NotifyRecipeLearnedOrCrafted(bool craftedNow)
    {
        SeaChartWorldStore.EnsureLoadedForCurrentWorld();
        SeaChartWorldState state = SeaChartWorldStore.ActiveState;
        state.RecipeLearned = true;
        if (craftedNow)
        {
            state.ChartCrafted = true;
        }

        SeaChartRecipeRegistrar.SyncLearnedStateToMenu(true);
        SeaChartWorldStore.SaveCurrentWorld();

        if (craftedNow && !_unlockedToastShownThisWorld)
        {
            _unlockedToastShownThisWorld = true;
            SeaChartBridge.PushToast(
                categoryTag: "DENİZ HARİTASI HAZIR",
                title: "Deniz Haritası Açıldı",
                body: "[M] Deniz haritası • [F10] Mini harita",
                accentHex: "#F2C66D",
                iconKind: 4,
                durationSeconds: 7.5f,
                coalesceKey: "seachart-unlocked");
        }
    }

    public void NotifyHostHandshakePacketReceived()
    {
        _clientHandshakeCompleted = true;
    }

    public void OnRemoteTelemetryReceived(SeaChartSyncMessage msg)
    {
        if (msg == null)
        {
            return;
        }

        int clockMinutes = (int)Math.Round(msg.AbsZ);
        _telemetryKinematics.ApplyHostTelemetryPacket(
            speedTenths: msg.PinId,
            driftHeadingDeg: (float)msg.AbsX,
            clockTotalMinutes: clockMinutes,
            unscaledTime: Time.unscaledTime);
    }

    public void RefreshPinListIfOpen()
    {
        if (_modalOpen)
        {
            RefreshPinListRows(SeaChartWorldStore.ActiveState);
        }
    }

    public void HandleEscapeKeyFromPatch()
    {
        if (!_modalOpen)
        {
            return;
        }

        if (_pinNameInput != null && _pinNameInput.isFocused)
        {
            ClearPinInputFocus();
            LastEscCloseFrame = Time.frameCount;
            return;
        }

        CloseModalFromEsc();
    }

    public void CloseModalFromEsc()
    {
        if (_modalOpen)
        {
            LastEscCloseFrame = Time.frameCount;
            SetModalOpen(false);
        }
    }

    private void Awake()
    {
        if (Instance != null && !ReferenceEquals(Instance, this))
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        try
        {
            BuildUiHierarchy();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"SeaChart arayüz kurulumu ertelendi: {ex.Message}");
        }
    }

    private void OnDestroy()
    {
        ReleaseInputOwnership(ResolveLocalPlayer());
        ReleaseLocalTextures();
        _reliefRenderer.ReleaseAll();
        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
    }

    private void ReleaseLocalTextures()
    {
        if (_minimapScrollingSeaImage != null)
        {
            _minimapScrollingSeaImage.texture = null;
        }

        if (_fogOverlayImage != null)
        {
            _fogOverlayImage.texture = null;
        }

        if (_fogTexture != null)
        {
            Destroy(_fogTexture);
            _fogTexture = null;
        }

        _fogPixels = null;
        _lastFogDirtyVersion = -1;
    }

    private void Update()
    {
        SeaChartConfig? cfgObj = Plugin.Settings;
        if (cfgObj == null)
        {
            return;
        }

        CachedSeaChartSettings cfg = cfgObj.Cached;
        if (!cfg.Enabled ||
            Raft_Network.InMenuScene ||
            GameManager.IsLeavingGame ||
            LoadSceneManager.IsLoadingScene ||
            (!Raft_Network.WorldHasBeenRecieved && !GameManager.IsInNewGame))
        {
            if (_modalOpen) SetModalOpen(false);
            if (_minimapRoot != null && _minimapRoot.activeSelf) _minimapRoot.SetActive(false);
            _wasMinimapVisible = false;
            return;
        }

        SeaChartWorldStore.EnsureLoadedForCurrentWorld();
        SeaChartWorldState state = SeaChartWorldStore.ActiveState;

        float now = Time.unscaledTime;
        TickClientHandshake(state, now);
        RefreshSkyTimeThrottled(now);
        UpdateUnifiedTelemetry(in cfg, state, now);

        bool creativeAuto = IsCreativeAutoUnlocked();
        bool isUnlocked = !cfg.RequireResearchAndCraft || state.ChartCrafted || creativeAuto;

        HandleHotkeys(in cfg, state, isUnlocked);

        if (!isUnlocked)
        {
            if (_modalOpen) SetModalOpen(false);
            if (_minimapRoot != null && _minimapRoot.activeSelf) _minimapRoot.SetActive(false);
            _wasMinimapVisible = false;
            return;
        }

        Network_Player? localPlayer = ResolveLocalPlayer();
        Transform? camTransform = ResolveCameraTransform(localPlayer);
        if (localPlayer == null || camTransform == null || Player.LocalPlayerIsDead)
        {
            if (_modalOpen) SetModalOpen(false);
            if (_minimapRoot != null && _minimapRoot.activeSelf) _minimapRoot.SetActive(false);
            _wasMinimapVisible = false;
            return;
        }

        SyncMovementLockForPinInput(localPlayer);

        Vector3 playerPos = localPlayer.transform.position;
        state.Coordinates.UnityToAbsolute(playerPos.x, playerPos.z, out double playerAbsX, out double playerAbsZ);

        // Keşif sisini ve seyir rotasını sabit aralıkta güncelle (0 B/frame sıcak yol)
        if (now >= _nextFogRevealTime)
        {
            _nextFogRevealTime = now + 0.50f;
            bool fogChanged = state.Fog.RevealCircle(playerAbsX, playerAbsZ, radiusMeters: 180.0);
            Vector3 raftPos = _footprintScanner.GetCachedRaftCenterOrTransform();
            state.Coordinates.UnityToAbsolute(raftPos.x, raftPos.z, out double raftAbsX, out double raftAbsZ);
            bool trailChanged = state.Fog.RecordRaftTrailSample(raftAbsX, raftAbsZ, minStepMeters: 30.0);
            if ((fogChanged || trailChanged) && now >= _nextAutosaveTime)
            {
                _nextAutosaveTime = now + 18.0f;
                SeaChartWorldStore.SaveCurrentWorld();
            }
        }

        // PlayerCompass üst pusula pin senkronizasyonu (yalnızca pin değiştiğinde veya WorldShift sonrası)
        int pinVer = state.Waypoints.Version;
        int shiftGen = state.Coordinates.ShiftGeneration;
        if (pinVer != _lastSyncedPinVersion || shiftGen != _lastShiftGeneration || now >= _nextCompassSyncTime)
        {
            _lastSyncedPinVersion = pinVer;
            _lastShiftGeneration = shiftGen;
            _nextCompassSyncTime = now + 4.0f;
            SeaChartBridge.SyncAllPinsToCompass(state);
        }

        _footprintScanner.RefreshIfDirty();

        CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
        bool vanillaHudVisible = ch == null || ch.UIState;
        float heading = ComputeCameraHeading(camTransform);
        float lookPitchDeg = Mathf.Asin(Mathf.Clamp(-camTransform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

        // 1) HUD Minimap güncellemesi
        bool showMinimap = vanillaHudVisible &&
                           !_modalOpen &&
                           !_minimapHiddenByUser &&
                           CanvasHelper.ActiveMenu == MenuType.None;
        UpdateMinimap(in cfg, state, localPlayer, playerPos, playerAbsX, playerAbsZ, heading, lookPitchDeg, showMinimap, now);

        // 2) Tam ekran Parşömen Harita etkileşimi ve güncellemesi
        if (_modalOpen)
        {
            ApplyResponsiveSheetLayout();
            UpdateModalInteractions(in cfg, state, playerAbsX, playerAbsZ);
            UpdateModalVisuals(in cfg, state, localPlayer, playerPos, playerAbsX, playerAbsZ, heading, now);
        }
    }

    private void TickClientHandshake(SeaChartWorldState state, float now)
    {
        if (Raft_Network.IsHost || Raft_Network.InSinglePlayerMode || !Raft_Network.WorldHasBeenRecieved)
        {
            return;
        }

        if (_clientHandshakeCompleted || _clientHandshakeAttemptsSent >= ClientHandshakeRetryDelays.Length)
        {
            return;
        }

        if (!_clientHandshakeArmed)
        {
            _clientHandshakeArmed = true;
            _clientWorldReceivedTime = now;
        }

        float dueAt = _clientWorldReceivedTime + ClientHandshakeRetryDelays[_clientHandshakeAttemptsSent];
        if (now < dueAt)
        {
            return;
        }

        _clientHandshakeAttemptsSent++;
        SeaChartPatches.BroadcastSyncMessage(new SeaChartSyncMessage
        {
            Kind = SeaChartSyncKind.StateRequest,
            RecipeLearned = state.RecipeLearned,
            ChartCrafted = state.ChartCrafted,
            PinId = SeaChartWorldStore.CurrentWorldGuidHash32,
            WorldOriginX = state.Coordinates.WorldOriginAbsX,
            WorldOriginZ = state.Coordinates.WorldOriginAbsZ,
        });
    }

    private void UpdateUnifiedTelemetry(in CachedSeaChartSettings cfg, SeaChartWorldState state, float now)
    {
        Raft? raft = ComponentManager<Raft>.Value;
        bool isAlwaysAnchored = IsRaftAlwaysAnchored();
        bool localAnchored = raft == null || raft.IsAnchored || EngineControls.AnchorsAreDown || isAlwaysAnchored;

        if (Raft_Network.IsHost || Raft_Network.InSinglePlayerMode)
        {
            double raftAbsX = 0.0;
            double raftAbsZ = 0.0;
            float physVx = 0f;
            float physVz = 0f;

            if (raft != null)
            {
                Rigidbody? body = RaftBodyRef(raft);
                Vector3 pos = body != null ? body.transform.position : raft.transform.position;
                state.Coordinates.UnityToAbsolute(pos.x, pos.z, out raftAbsX, out raftAbsZ);
                Vector3 vel = body != null ? body.velocity : raft.Velocity;
                physVx = vel.x;
                physVz = vel.z;
            }

            _latestTelemetry = _telemetryKinematics.UpdateHost(
                raftAbsX,
                raftAbsZ,
                physVx,
                physVz,
                localAnchored,
                now,
                _hasSkyTime,
                _cachedClockHour,
                _cachedClockMinute);

            if (!Raft_Network.InSinglePlayerMode && Raft_Network.IsHost)
            {
                Raft_Network? net = ComponentManager<Raft_Network>.Value;
                if (net != null &&
                    net.remoteUsers != null &&
                    net.remoteUsers.Count > 0 &&
                    _telemetryKinematics.ShouldHostBroadcastTelemetry(in _latestTelemetry, now))
                {
                    SeaChartPatches.BroadcastSyncMessage(new SeaChartSyncMessage
                    {
                        Kind = SeaChartSyncKind.TelemetrySync,
                        RecipeLearned = state.RecipeLearned,
                        ChartCrafted = state.ChartCrafted && cfg.ShareCraftWithCrew,
                        PinId = _latestTelemetry.SpeedTenths,
                        AbsX = _latestTelemetry.HasDriftHeading ? _latestTelemetry.DriftHeadingDegrees : 0.0,
                        AbsZ = _latestTelemetry.ClockTotalMinutes,
                        WorldOriginX = state.Coordinates.WorldOriginAbsX,
                        WorldOriginZ = state.Coordinates.WorldOriginAbsZ,
                    });
                }
            }
        }
        else
        {
            double raftAbsX = 0.0;
            double raftAbsZ = 0.0;
            float netVelSqr = 0f;
            Vector3 fallbackDir = Raft.direction;

            if (raft != null)
            {
                Vector3 netPos = RaftNetworkPositionRef(raft);
                Vector3 samplePos = (netPos.sqrMagnitude > 0.0001f && !float.IsNaN(netPos.x) && !float.IsNaN(netPos.z))
                    ? netPos
                    : raft.transform.position;
                state.Coordinates.UnityToAbsolute(samplePos.x, samplePos.z, out raftAbsX, out raftAbsZ);
                netVelSqr = RaftNetworkVelocityRef(raft);
            }

            _latestTelemetry = _telemetryKinematics.UpdateClient(
                raftAbsX,
                raftAbsZ,
                netVelSqr,
                fallbackDir.x,
                fallbackDir.z,
                localAnchored,
                now,
                _hasSkyTime,
                _cachedClockHour,
                _cachedClockMinute);
        }
    }

    private void HandleHotkeys(in CachedSeaChartSettings cfg, SeaChartWorldState state, bool isUnlocked)
    {
        if (ChatTextFieldController.IsChatWindowSelected || KeybindInterface.AssigningKey)
        {
            return;
        }

        if (_modalOpen && _pinNameInput != null && _pinNameInput.isFocused)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClearPinInputFocus();
                LastEscCloseFrame = Time.frameCount;
            }

            return;
        }

        if (_modalOpen && Time.frameCount != LastEscCloseFrame && Input.GetKeyDown(KeyCode.Escape))
        {
            LastEscCloseFrame = Time.frameCount;
            SetModalOpen(false);
            return;
        }

        if (cfg.ToggleMapKey != KeyCode.None && Input.GetKeyDown(cfg.ToggleMapKey))
        {
            if (CanvasHelper.ActiveMenu == MenuType.PauseMenu ||
                CanvasHelper.ActiveMenu == MenuType.ChatField ||
                CanvasHelper.ActiveMenu == MenuType.TextWriter)
            {
                return;
            }

            if (!isUnlocked)
            {
                string statusHint = state.RecipeLearned
                    ? "Tarif hazır! Üretim [Tab] → Seyir sekmesinden üret (2 Yosun Yapışkanı, 1 Bakır Külçe, 2 Tüy, 4 Halat)."
                    : "Önce Araştırma Masasında Yosun Yapışkanı, Bakır Külçe, Tüy ve Halat araştır.";
                SeaChartBridge.PushToast(
                    categoryTag: "DENİZ HARİTASI KİLİTLİ",
                    title: "Deniz Haritası Üretilmedi",
                    body: statusHint,
                    accentHex: "#6BE3FF",
                    iconKind: 4,
                    durationSeconds: 6.5f,
                    coalesceKey: "seachart-locked");
                return;
            }

            if (CanvasHelper.ActiveMenu == MenuType.None || _modalOpen)
            {
                SetModalOpen(!_modalOpen);
            }
        }

        if (isUnlocked &&
            cfg.MinimapCycleKey != KeyCode.None &&
            !_modalOpen &&
            CanvasHelper.ActiveMenu == MenuType.None &&
            Input.GetKeyDown(cfg.MinimapCycleKey))
        {
            if (_minimapHiddenByUser)
            {
                _minimapHiddenByUser = false;
                _minimapRangeIndex = 0;
                _forceMinimapRenderNextFrame = true;
            }
            else if (_minimapRangeIndex < MinimapRangePresets.Length - 1)
            {
                _minimapRangeIndex++;
                _forceMinimapRenderNextFrame = true;
            }
            else
            {
                _minimapHiddenByUser = true;
            }
        }
    }

    private void SetModalOpen(bool open)
    {
        if (_modalOpen == open)
        {
            return;
        }

        _modalOpen = open;
        if (_modalRoot != null)
        {
            _modalRoot.SetActive(open);
        }

        if (_raycaster != null)
        {
            _raycaster.enabled = open;
        }

        Network_Player? local = ResolveLocalPlayer();

        if (open)
        {
            ApplyResponsiveSheetLayout();

            if (local != null)
            {
                Vector3 p = local.transform.position;
                SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(p.x, p.z, out _panOffsetAbsX, out _panOffsetAbsZ);
            }

            _modal3DYaw = 0f;
            _modal3DPitch = Plugin.Settings?.Cached.Semi3DPitchDegrees ?? 52f;
            _modalZoomMeters = MapViewportMath.ClampZoomMeters(_modalZoomMeters, _modalSemi3DMode);
            _forceModalRenderNextFrame = true;
            _nextIslandScanTime = 0f;

            if (!PlayerItemManager.IsBusy)
            {
                PlayerItemManager.IsBusy = true;
                _ownsPlayerBusyFlag = true;
            }

            RefreshPinListRows(SeaChartWorldStore.ActiveState);
            RefreshLayerToggleVisuals();
            RefreshMinimapModeVisuals();
            Helper.SetCursorVisibleAndLockState(true, CursorLockMode.None);
            SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance?.SwitchCurrentActionMap("UI");
            ComponentManager<SoundManager>.Value?.PlayUI_OpenMenu();
        }
        else
        {
            _isDraggingMap = false;
            _dragButton = -1;
            ClearPinInputFocus();
            ReleaseInputOwnership(local);
            _forceMinimapRenderNextFrame = true;

            SeaChartWorldStore.SaveCurrentWorld();
            if (CanvasHelper.ActiveMenu == MenuType.None)
            {
                Helper.SetCursorVisibleAndLockState(false, CursorLockMode.Locked);
                SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance?.SwitchCurrentActionMap("Player");
            }

            ComponentManager<SoundManager>.Value?.PlayUI_Click();
        }
    }

    private void ClearPinInputFocus()
    {
        if (_pinNameInput != null && _pinNameInput.isFocused)
        {
            _pinNameInput.DeactivateInputField();
        }

        EventSystem? es = EventSystem.current;
        if (es != null && _pinNameInput != null && ReferenceEquals(es.currentSelectedGameObject, _pinNameInput.gameObject))
        {
            es.SetSelectedGameObject(null);
        }
    }

    private void SyncMovementLockForPinInput(Network_Player? localPlayer)
    {
        bool shouldLock = _modalOpen && _pinNameInput != null && _pinNameInput.isFocused;
        PersonController? pc = localPlayer != null ? localPlayer.PersonController : null;

        if (shouldLock)
        {
            if (pc != null && pc.IsMovementFree)
            {
                pc.IsMovementFree = false;
                _ownsMovementLock = true;
            }
        }
        else if (_ownsMovementLock)
        {
            _ownsMovementLock = false;
            if (pc != null)
            {
                pc.IsMovementFree = true;
            }
        }
    }

    private void ReleaseInputOwnership(Network_Player? localPlayer)
    {
        if (_ownsMovementLock)
        {
            _ownsMovementLock = false;
            if (localPlayer != null && localPlayer.PersonController != null)
            {
                localPlayer.PersonController.IsMovementFree = true;
            }
        }

        if (_ownsPlayerBusyFlag)
        {
            _ownsPlayerBusyFlag = false;
            if (!PlayerItemManager.ShouldItBeBusy())
            {
                PlayerItemManager.IsBusy = false;
            }
        }
    }

    private void UpdateMinimap(
        in CachedSeaChartSettings cfg,
        SeaChartWorldState state,
        Network_Player localPlayer,
        Vector3 playerPos,
        double playerAbsX,
        double playerAbsZ,
        float playerHeadingDeg,
        float lookPitchDeg,
        bool visible,
        float now)
    {
        if (_minimapRoot == null)
        {
            return;
        }

        if (_minimapRoot.activeSelf != visible)
        {
            _minimapRoot.SetActive(visible);
        }

        if (!visible)
        {
            _wasMinimapVisible = false;
            return;
        }

        bool justOpened = !_wasMinimapVisible;
        _wasMinimapVisible = true;
        bool forceImmediate = justOpened || _forceMinimapRenderNextFrame;
        _forceMinimapRenderNextFrame = false;

        if (justOpened)
        {
            RefreshSkyTimeThrottled(now, force: true);
        }

        ApplyMinimapCornerAndSize(in cfg, out float maskSize);
        float basePresetRange = MinimapRangePresets[Math.Clamp(_minimapRangeIndex, 0, MinimapRangePresets.Length - 1)];
        bool semi3DEnabled = cfg.MinimapMode == MinimapDisplayMode.Semi3D && cfg.EnableSemi3DRelief;

        // Rüzgar yönü önbelleğini güncelle (3D su akışı ve rüzgar oku için ortak)
        if (_cachedStreamer == null && now >= _nextStreamerSearchTime)
        {
            _nextStreamerSearchTime = now + 8.0f;
            _cachedStreamer = UnityEngine.Object.FindObjectOfType<Streamer>();
        }

        if (_cachedStreamer != null)
        {
            Vector3 fwd = _cachedStreamer.transform.forward;
            _cachedWindHeadingDeg = IsometricProjectionMath.NormalizeAngle360(Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg);
        }

        Vector3 raftCenter = _footprintScanner.GetCachedRaftCenterOrTransform();
        SeaColorRgb targetSea = SeaChartAtmosphereMath.EvaluateSeaColor(_cachedHourOfDay);

        float scaleRadiusPx = MathF.Max(40f, maskSize * 0.5f);
        float bezelLabelRadiusPx = MathF.Max(42f, (_lastBezelSizePx * 0.5f) * (117.5f / 128f));
        float rimClampRadiusPx = MathF.Max(16f, (_lastBezelSizePx * 0.5f * (103.8f / 128f)) - 7f);

        Vector3 focusWorldPos = playerPos;
        double focusAbsX = playerAbsX;
        double focusAbsZ = playerAbsZ;
        float mapYaw = cfg.RotateWithHeading ? playerHeadingDeg : 0f;
        float effectivePitch = 90f;
        float orthoHalfMeters = basePresetRange;
        Semi3DDirectorPose pose = default;

        if (semi3DEnabled)
        {
            PersonController? pc = localPlayer.PersonController;
            bool isOnRaft = pc != null && pc.HasRaftAsParent;
            bool isInWater = pc != null && pc.controllerType == ControllerType.Water;
            bool isSubmerged = pc != null && pc.SubmersionState == UltimateWater.SubmersionState.Full;
            bool isSprinting = pc != null && pc.sprinting;
            bool isMoving = pc != null && pc.moving;
            float rdx0 = raftCenter.x - playerPos.x;
            float rdz0 = raftCenter.z - playerPos.z;
            float raftDistMeters = MathF.Sqrt((rdx0 * rdx0) + (rdz0 * rdz0));

            var directorInput = new Semi3DDirectorInput(
                playerAbsX: playerAbsX,
                playerAbsZ: playerAbsZ,
                playerWorldY: playerPos.y,
                seaLevelY: 0f,
                lookYawDeg: playerHeadingDeg,
                lookPitchDeg: lookPitchDeg,
                rotateWithHeading: cfg.RotateWithHeading,
                isOnRaft: isOnRaft,
                isInWater: isInWater,
                isSubmerged: isSubmerged,
                isSprinting: isSprinting,
                isMoving: isMoving,
                raftDistMeters: raftDistMeters,
                raftSpeedMps: _latestTelemetry.IsAnchored ? 0f : _latestTelemetry.SpeedMetersPerSec,
                hasRaftDrift: !_latestTelemetry.IsAnchored && _latestTelemetry.HasDriftHeading,
                raftDriftHeadingDeg: _latestTelemetry.DriftHeadingDegrees,
                basePresetRangeMeters: basePresetRange,
                configuredBasePitchDeg: cfg.Semi3DPitchDegrees,
                unscaledTime: now);

            pose = _semi3DDirector.Update(in directorInput);

            focusWorldPos = new Vector3(
                playerPos.x + pose.FocusOffsetWorldX,
                playerPos.y + pose.FocusOffsetWorldY,
                playerPos.z + pose.FocusOffsetWorldZ);
            state.Coordinates.UnityToAbsolute(focusWorldPos.x, focusWorldPos.z, out focusAbsX, out focusAbsZ);

            mapYaw = pose.CameraYawDeg;
            effectivePitch = pose.CameraPitchDeg;
            orthoHalfMeters = pose.EffectiveOrthoHalfMeters;

            Color surfaceSea = new(targetSea.R, targetSea.G, targetSea.B, 1f);
            Color bathySea = new(0.035f, 0.145f, 0.215f, 1f);
            Color blendedSea = Color.Lerp(surfaceSea, bathySea, pose.UnderwaterBlend01);
            _reliefRenderer.SetTargetSeaColor(blendedSea, Time.unscaledDeltaTime, immediate: justOpened);

            if (_minimapInnerVignetteImage != null)
            {
                Color vigTint = Color.white;
                if (pose.UnderwaterBlend01 > 0.01f)
                {
                    vigTint = Color.Lerp(vigTint, new Color(0.76f, 0.96f, 1.00f, 1f), pose.UnderwaterBlend01);
                }
                else if (pose.AltitudeBlend01 > 0.01f)
                {
                    vigTint = Color.Lerp(vigTint, new Color(1.00f, 0.96f, 0.88f, 1f), pose.AltitudeBlend01);
                }

                _minimapInnerVignetteImage.color = vigTint;
            }

            _reliefRenderer.RenderMinimapIfDue(
                focusWorldPos: focusWorldPos,
                yawDegrees: pose.CameraYawDeg,
                pitchDegrees: pose.CameraPitchDeg,
                orthoHalfExtentMeters: pose.EffectiveOrthoHalfMeters,
                refreshHz: cfg.RenderRefreshHz,
                includeDetailModels: cfg.EnableDetailModels,
                enableWaterRender: cfg.EnableWaterRender,
                seaLevelY: 0f,
                windHeadingDeg: _cachedWindHeadingDeg,
                forceImmediate: forceImmediate,
                waterOpacityOverride: pose.WaterSurfaceOpacity,
                dynamicNearClip: pose.DynamicNearClipMeters,
                underwaterBlend01: pose.UnderwaterBlend01);

            if (_minimapReliefImage != null)
            {
                if (!_minimapReliefImage.gameObject.activeSelf) _minimapReliefImage.gameObject.SetActive(true);
                if (!ReferenceEquals(_minimapReliefImage.texture, _reliefRenderer.MinimapTexture))
                {
                    _minimapReliefImage.texture = _reliefRenderer.MinimapTexture;
                }

                _minimapReliefImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, pose.HorizonBankDeg);
            }

            if (_minimapSeaBgImage != null)
            {
                _minimapSeaBgImage.color = Color.white;
            }

            HideMinimapDeckDots(0);
            HideMinimapTrailSegments(0);
        }
        else
        {
            // Stratejik varsayılan kip: Camera.Render() tamamen atlanır -> 0 B/frame 2.5D güverte + seyir izi
            _reliefRenderer.SetTargetSeaColor(new Color(targetSea.R, targetSea.G, targetSea.B, 1f), Time.unscaledDeltaTime, immediate: justOpened);

            if (_minimapReliefImage != null)
            {
                if (_minimapReliefImage.gameObject.activeSelf) _minimapReliefImage.gameObject.SetActive(false);
                _minimapReliefImage.rectTransform.localRotation = Quaternion.identity;
            }

            if (_minimapInnerVignetteImage != null)
            {
                _minimapInnerVignetteImage.color = Color.white;
            }

            if (_minimapSeaBgImage != null)
            {
                Color sea = _reliefRenderer.CurrentSeaColor;
                _minimapSeaBgImage.color = new Color(
                    Mathf.Clamp01(sea.r * 2.1f + 0.25f),
                    Mathf.Clamp01(sea.g * 2.1f + 0.25f),
                    Mathf.Clamp01(sea.b * 2.1f + 0.25f),
                    1f);
            }

            RenderMinimapStrategicTrail(state, playerAbsX, playerAbsZ, mapYaw, orthoHalfMeters, scaleRadiusPx, rimClampRadiusPx);
            RenderMinimap25DRaftDeck(state, playerPos, mapYaw, orthoHalfMeters, scaleRadiusPx, rimClampRadiusPx);
        }

        // Dinamik kayan deniz/enlem-boylam katmanı (yükseklik paralaks kilitli, 0 B/frame)
        if (_minimapScrollingSeaImage != null && _minimapScrollingSeaRect != null)
        {
            bool showGridAndFov = cfg.EnableOceanGridAndFov;
            if (_minimapScrollingSeaImage.gameObject.activeSelf != showGridAndFov)
            {
                _minimapScrollingSeaImage.gameObject.SetActive(showGridAndFov);
            }

            if (showGridAndFov)
            {
                float oceanQuadSize = maskSize * 1.48f;
                if (MathF.Abs(oceanQuadSize - _lastScrollingOceanSize) > 0.5f)
                {
                    _lastScrollingOceanSize = oceanQuadSize;
                    _minimapScrollingSeaRect.sizeDelta = new Vector2(oceanQuadSize, oceanQuadSize);
                }

                double tileMeters = orthoHalfMeters <= 120f ? 60.0 : (orthoHalfMeters <= 260f ? 120.0 : 240.0);
                const float tileSpan = 3.2f;
                SeaChartAtmosphereMath.ComputeScrollingOceanUv(focusAbsX, focusAbsZ, tileMeters, tileSpan, out float u, out float v);
                if (semi3DEnabled)
                {
                    IsometricProjectionMath.ComputeElevationParallaxUvOffset(
                        seaLevelMinusFocusY: 0f - focusWorldPos.y,
                        mapYawDegrees: mapYaw,
                        pitchDegrees: effectivePitch,
                        metersPerTile: tileMeters,
                        out float du,
                        out float dv);
                    u = SeaChartAtmosphereMath.WrapUv01(u + du);
                    v = SeaChartAtmosphereMath.WrapUv01(v + dv);
                }

                _minimapScrollingSeaImage.uvRect = new Rect(u, v, tileSpan, tileSpan);
                _minimapScrollingSeaRect.localRotation = Quaternion.Euler(0f, 0f, mapYaw);
            }
        }

        // Oyuncu oku ve yarı-saydam görüş açısı yelpazesi (1:1 odak hizalı)
        Vector2 playerScreenPos = Vector2.zero;
        if (semi3DEnabled)
        {
            IsometricProjectionMath.WorldDeltaToScreenOffset(
                playerPos.x - focusWorldPos.x,
                playerPos.y - focusWorldPos.y,
                playerPos.z - focusWorldPos.z,
                mapYaw,
                effectivePitch,
                orthoHalfMeters,
                scaleRadiusPx,
                out float psx,
                out float psy);
            IsometricProjectionMath.ClampToCircleRim(psx, psy, MathF.Max(12f, rimClampRadiusPx * 0.78f), out float pcx, out float pcy, out _);
            playerScreenPos = new Vector2(pcx, pcy);
        }

        Quaternion relHeadingRot = Quaternion.Euler(0f, 0f, -(playerHeadingDeg - mapYaw));
        if (_minimapPlayerArrowRect != null)
        {
            _minimapPlayerArrowRect.anchoredPosition = playerScreenPos;
            _minimapPlayerArrowRect.localRotation = relHeadingRot;
        }

        if (_minimapFovConeRect != null)
        {
            bool showFov = cfg.EnableOceanGridAndFov;
            if (_minimapFovConeRect.gameObject.activeSelf != showFov)
            {
                _minimapFovConeRect.gameObject.SetActive(showFov);
            }

            if (showFov)
            {
                float coneSize = maskSize * 0.88f;
                if (MathF.Abs(_minimapFovConeRect.sizeDelta.x - coneSize) > 0.5f)
                {
                    _minimapFovConeRect.sizeDelta = new Vector2(coneSize, coneSize);
                }

                _minimapFovConeRect.anchoredPosition = playerScreenPos;
                _minimapFovConeRect.localRotation = relHeadingRot;
                _minimapFovConeRect.localScale = semi3DEnabled
                    ? new Vector3(1f, pose.FovConePerspectiveScaleY, 1f)
                    : Vector3.one;
            }
        }

        if (_minimapBezelDialRect != null)
        {
            _minimapBezelDialRect.localRotation = Quaternion.Euler(0f, 0f, mapYaw);
        }

        // K/D/G/B dönen kerteriz halkası
        for (int i = 0; i < 4; i++)
        {
            TextMeshProUGUI? lbl = _minimapCardinalLabels[i];
            if (lbl == null) continue;
            float cardinalDeg = i * 90f;
            float angleRad = (cardinalDeg - mapYaw) * Mathf.Deg2Rad;
            float rx = Mathf.Sin(angleRad) * bezelLabelRadiusPx;
            float ry = Mathf.Cos(angleRad) * bezelLabelRadiusPx;
            lbl.rectTransform.anchoredPosition = new Vector2(rx, ry);
        }

        // Rüzgar yönü oku (EnableWindAndDriftArrows toggle'ına bağlı)
        if (_minimapWindArrowRect != null)
        {
            bool showArrows = cfg.EnableWindAndDriftArrows;
            if (_minimapWindArrowRect.gameObject.activeSelf != showArrows)
            {
                _minimapWindArrowRect.gameObject.SetActive(showArrows);
            }

            if (showArrows)
            {
                _minimapWindArrowRect.localRotation = Quaternion.Euler(0f, 0f, -(_cachedWindHeadingDeg - mapYaw));
            }
        }

        // Sal sürüklenme vektörü (birleşik senkronize telemetriden beslenir, 1:1 odak hizalı)
        if (_minimapDriftArrowRect != null)
        {
            if (cfg.EnableWindAndDriftArrows && !_latestTelemetry.IsAnchored && _latestTelemetry.HasDriftHeading)
            {
                float driftDeg = _latestTelemetry.DriftHeadingDegrees;
                IsometricProjectionMath.WorldDeltaToScreenOffset(
                    raftCenter.x - focusWorldPos.x,
                    raftCenter.y - focusWorldPos.y,
                    raftCenter.z - focusWorldPos.z,
                    mapYaw,
                    effectivePitch,
                    orthoHalfMeters,
                    scaleRadiusPx,
                    out float rsx,
                    out float rsy);
                IsometricProjectionMath.ClampToCircleRim(rsx, rsy, MathF.Max(12f, rimClampRadiusPx - 14f), out float rcx, out float rcy, out _);

                float relDriftRad = (driftDeg - mapYaw) * Mathf.Deg2Rad;
                float arrowX = rcx + (MathF.Sin(relDriftRad) * 18f);
                float arrowY = rcy + (MathF.Cos(relDriftRad) * 18f);
                IsometricProjectionMath.ClampToCircleRim(arrowX, arrowY, rimClampRadiusPx, out arrowX, out arrowY, out _);

                if (!_minimapDriftArrowRect.gameObject.activeSelf)
                {
                    _minimapDriftArrowRect.gameObject.SetActive(true);
                }

                _minimapDriftArrowRect.anchoredPosition = new Vector2(arrowX, arrowY);
                _minimapDriftArrowRect.localRotation = Quaternion.Euler(0f, 0f, -(driftDeg - mapYaw));
            }
            else if (_minimapDriftArrowRect.gameObject.activeSelf)
            {
                _minimapDriftArrowRect.gameObject.SetActive(false);
            }
        }

        RefreshDiscoveredIslandsThrottled(state, now);
        RefreshActiveReceiverBlipsThrottled(state, playerPos, now, force: justOpened);

        // İşaretçiler: Co-op oyuncular, Aktif Alıcı Radar Sinyalleri, Sal (uzaktaysa), Pinler, Keşfedilen Adalar
        int count = 0;
        Raft_Network? net = localPlayer.Network ?? ComponentManager<Raft_Network>.Value;
        if (net != null && net.remoteUsers != null)
        {
            foreach (KeyValuePair<Network_UserId, Network_Player> kv in net.remoteUsers)
            {
                if (count >= MaxOverlayMarkers) break;
                Network_Player? remote = kv.Value;
                if (remote == null || remote.IsLocalPlayer || !remote.gameObject.activeInHierarchy) continue;
                Vector3 rPos = remote.transform.position;

                CrewEmergencyBridge.TryResolveRemotePlayerState(remote, out _, out bool isDowned, out bool isCritical);
                if (isDowned || isCritical)
                {
                    SeaChartAtmosphereMath.EvaluateEmergencyPulseColor(now, isDowned, isCritical, out byte pr, out byte pg, out byte pb, out float pAlpha);
                    string? baseName = !string.IsNullOrEmpty(remote.visualName)
                        ? remote.visualName
                        : (remote.characterSettings != null && !string.IsNullOrEmpty(remote.characterSettings.Name)
                            ? remote.characterSettings.Name
                            : "Oyuncu");
                    string emergencyLabel = CrewEmergencyBridge.GetCachedEmergencyLabel(
                        remote.steamID.Id,
                        baseName,
                        SeaChartFontProvider.SupportsWarningGlyph);

                    PlotMinimapMarker(
                        ref count,
                        rPos.x - focusWorldPos.x,
                        rPos.y - focusWorldPos.y,
                        rPos.z - focusWorldPos.z,
                        mapYaw,
                        effectivePitch,
                        orthoHalfMeters,
                        scaleRadiusPx,
                        rimClampRadiusPx,
                        ParchmentProceduralArt.PinSprites[3],
                        new Color32(pr, pg, pb, (byte)Math.Clamp((int)MathF.Round(pAlpha * 255f), 0, 255)),
                        emergencyLabel);
                }
                else
                {
                    PlotMinimapMarker(
                        ref count,
                        rPos.x - focusWorldPos.x,
                        rPos.y - focusWorldPos.y,
                        rPos.z - focusWorldPos.z,
                        mapYaw,
                        effectivePitch,
                        orthoHalfMeters,
                        scaleRadiusPx,
                        rimClampRadiusPx,
                        ParchmentProceduralArt.PlayerArrowSprite,
                        new Color32(118, 224, 245, 255),
                        string.Empty);
                }
            }
        }

        for (int b = 0; b < _cachedRadarBlipCount && count < MaxOverlayMarkers; b++)
        {
            ref CachedRadarBlip blip = ref _cachedRadarBlips[b];
            state.Coordinates.AbsoluteToUnity(blip.AbsX, blip.AbsZ, out float bux, out float buz);
            Color32 sigColor = blip.Targeted ? new Color32(102, 240, 255, 255) : new Color32(82, 192, 220, 232);
            PlotMinimapMarker(
                ref count,
                bux - focusWorldPos.x,
                0f - focusWorldPos.y,
                buz - focusWorldPos.z,
                mapYaw,
                effectivePitch,
                orthoHalfMeters,
                scaleRadiusPx,
                rimClampRadiusPx,
                ParchmentProceduralArt.PinSprites[4],
                sigColor,
                string.Empty);
        }

        if (count < MaxOverlayMarkers)
        {
            float pRdx = raftCenter.x - playerPos.x;
            float pRdz = raftCenter.z - playerPos.z;
            if ((pRdx * pRdx) + (pRdz * pRdz) > 250f)
            {
                PlotMinimapMarker(
                    ref count,
                    raftCenter.x - focusWorldPos.x,
                    raftCenter.y - focusWorldPos.y,
                    raftCenter.z - focusWorldPos.z,
                    mapYaw,
                    effectivePitch,
                    orthoHalfMeters,
                    scaleRadiusPx,
                    rimClampRadiusPx,
                    ParchmentProceduralArt.PinSprites[1],
                    new Color32(246, 200, 92, 255),
                    "Sal");
            }
        }

        IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
        for (int i = 0; i < pins.Count && count < MaxOverlayMarkers; i++)
        {
            SeaChartPin p = pins[i];
            state.Coordinates.AbsoluteToUnity(p.AbsX, p.AbsZ, out float ux, out float uz);
            PinPaletteColor pal = WaypointRegistry.GetColor(p.ColorIndex);
            PlotMinimapMarker(
                ref count,
                ux - focusWorldPos.x,
                0f - focusWorldPos.y,
                uz - focusWorldPos.z,
                mapYaw,
                effectivePitch,
                orthoHalfMeters,
                scaleRadiusPx,
                rimClampRadiusPx,
                ParchmentProceduralArt.PinSprites[(int)p.Icon % 6],
                new Color32(pal.R, pal.G, pal.B, 255),
                string.Empty);
        }

        for (int i = 0; i < _discoveredIslands.Count && count < MaxOverlayMarkers; i++)
        {
            DiscoveredChunkIsland isl = _discoveredIslands[i];
            state.Coordinates.AbsoluteToUnity(isl.AbsX, isl.AbsZ, out float iux, out float iuz);
            PlotMinimapMarker(
                ref count,
                iux - focusWorldPos.x,
                0f - focusWorldPos.y,
                iuz - focusWorldPos.z,
                mapYaw,
                effectivePitch,
                orthoHalfMeters,
                scaleRadiusPx,
                rimClampRadiusPx,
                ParchmentProceduralArt.IslandMarkerSprite,
                new Color32(142, 206, 134, 255),
                string.Empty);
        }

        for (int i = count; i < MaxOverlayMarkers; i++)
        {
            if (_minimapMarkers[i].Active)
            {
                _minimapMarkers[i].Root.SetActive(false);
                _minimapMarkers[i].Active = false;
            }
        }

        UpdateMinimapZoomPillBadge(semi3DEnabled, pose.Context, pose.DepthOrAltitudeMetersRounded, orthoHalfMeters);

        if (_minimapTelemetryRect != null && _minimapTelemetryRect.gameObject.activeSelf != cfg.EnableTelemetryPill)
        {
            _minimapTelemetryRect.gameObject.SetActive(cfg.EnableTelemetryPill);
        }

        if (cfg.EnableTelemetryPill && _minimapTelemetryText != null && (now >= _nextTelemetryRefreshTime || justOpened))
        {
            _nextTelemetryRefreshTime = now + 0.35f;
            bool isAnchored = _latestTelemetry.IsAnchored;
            int speedTenths = _latestTelemetry.SpeedTenths;
            bool hasClock = _latestTelemetry.HasClockTime;
            int clockHour = _latestTelemetry.ClockHour;
            int clockMinute = _latestTelemetry.ClockMinute;
            bool hasRadar = _hasNearestActiveRadar;
            int radarMeters = hasRadar ? _nearestRadarMeters : -1;

            if (!_hasInitializedTelemetry ||
                hasClock != _lastTelemetryHasTime ||
                (hasClock && (clockHour != _lastTelemetryHour || clockMinute != _lastTelemetryMinute)) ||
                isAnchored != _lastTelemetryAnchored ||
                speedTenths != _lastTelemetrySpeedTenths ||
                hasRadar != _lastTelemetryHasRadar ||
                radarMeters != _lastTelemetryRadarMeters)
            {
                _hasInitializedTelemetry = true;
                _lastTelemetryHasTime = hasClock;
                _lastTelemetryHour = clockHour;
                _lastTelemetryMinute = clockMinute;
                _lastTelemetryAnchored = isAnchored;
                _lastTelemetrySpeedTenths = speedTenths;
                _lastTelemetryHasRadar = hasRadar;
                _lastTelemetryRadarMeters = radarMeters;

                _minimapTelemetryText.text = SeaChartAtmosphereMath.FormatTelemetryText(
                    hasClock,
                    clockHour,
                    clockMinute,
                    isAnchored,
                    speedTenths,
                    hasRadar,
                    radarMeters);
            }
        }
    }

    private void UpdateMinimapZoomPillBadge(
        bool semi3DEnabled,
        Semi3DContextKind context,
        int depthOrAltitudeRounded,
        float orthoHalfMeters)
    {
        if (_minimapZoomPillText == null)
        {
            return;
        }

        int bucket;
        if (semi3DEnabled)
        {
            bucket = context switch
            {
                Semi3DContextKind.UnderwaterDive => Math.Min(-1, depthOrAltitudeRounded),
                Semi3DContextKind.HighAltitude => Math.Max(1, depthOrAltitudeRounded),
                _ => 0,
            };
        }
        else
        {
            bucket = (int)MathF.Round(orthoHalfMeters);
        }

        if (_hasZoomPillCache &&
            _lastZoomPillSemi3D == semi3DEnabled &&
            _lastZoomPillContext == context &&
            _lastZoomPillBucket == bucket)
        {
            return;
        }

        _hasZoomPillCache = true;
        _lastZoomPillSemi3D = semi3DEnabled;
        _lastZoomPillContext = context;
        _lastZoomPillBucket = bucket;

        if (!semi3DEnabled)
        {
            _minimapZoomPillText.text = bucket switch
            {
                90 => "90m",
                200 => "200m",
                420 => "420m",
                _ => $"{bucket}m",
            };
            return;
        }

        _minimapZoomPillText.text = context switch
        {
            Semi3DContextKind.RaftDeck => "3D Güverte",
            Semi3DContextKind.OpenSeaSailing => "3D Seyir",
            Semi3DContextKind.SurfaceSwim => "3D Yüzüş",
            Semi3DContextKind.UnderwaterDive => $"Dalış {bucket}m",
            Semi3DContextKind.IslandExploration => "3D Ada",
            Semi3DContextKind.HighAltitude => $"Rakım +{bucket}m",
            _ => "3D Güverte",
        };
    }

    private void RenderMinimapStrategicTrail(
        SeaChartWorldState state,
        double playerAbsX,
        double playerAbsZ,
        float mapYaw,
        float orthoHalfMeters,
        float scaleRadiusPx,
        float rimClampRadiusPx)
    {
        int segIdx = 0;
        int total = state.Fog.TrailCount;
        if (total >= 2)
        {
            int startIdx = Math.Max(0, total - (MaxMinimapTrailSegments + 1));
            TrailSample first = state.Fog.GetTrailSampleChronological(startIdx);
            IsometricProjectionMath.WorldDeltaToScreenOffset(
                (float)(first.AbsX - playerAbsX),
                0f,
                (float)(first.AbsZ - playerAbsZ),
                mapYaw,
                90f,
                orthoHalfMeters,
                scaleRadiusPx,
                out float prevSx,
                out float prevSy);

            float cullR = rimClampRadiusPx + 14f;
            float cullRSq = cullR * cullR;
            for (int t = startIdx + 1; t < total && segIdx < MaxMinimapTrailSegments; t++)
            {
                TrailSample s = state.Fog.GetTrailSampleChronological(t);
                IsometricProjectionMath.WorldDeltaToScreenOffset(
                    (float)(s.AbsX - playerAbsX),
                    0f,
                    (float)(s.AbsZ - playerAbsZ),
                    mapYaw,
                    90f,
                    orthoHalfMeters,
                    scaleRadiusPx,
                    out float currSx,
                    out float currSy);

                bool bothOut = (((prevSx * prevSx) + (prevSy * prevSy)) > cullRSq) &&
                               (((currSx * currSx) + (currSy * currSy)) > cullRSq);
                if (!bothOut)
                {
                    MapViewportMath.ComputeTrailSegmentGeometry(
                        prevSx, prevSy, currSx, currSy,
                        out float cx, out float cy, out float lenPx, out float angleDeg);

                    if (lenPx >= 0.8f)
                    {
                        RectTransform? segRt = _minimapTrailSegments[segIdx++];
                        if (segRt != null)
                        {
                            if (!segRt.gameObject.activeSelf) segRt.gameObject.SetActive(true);
                            segRt.anchoredPosition = new Vector2(cx, cy);
                            segRt.sizeDelta = new Vector2(lenPx, 2.0f);
                            segRt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                        }
                    }
                }

                prevSx = currSx;
                prevSy = currSy;
            }
        }

        HideMinimapTrailSegments(segIdx);
    }

    private void HideMinimapTrailSegments(int startIndex)
    {
        for (int i = startIndex; i < MaxMinimapTrailSegments; i++)
        {
            if (_minimapTrailSegments[i] != null && _minimapTrailSegments[i]!.gameObject.activeSelf)
            {
                _minimapTrailSegments[i]!.gameObject.SetActive(false);
            }
        }
    }

    private void RenderMinimap25DRaftDeck(
        SeaChartWorldState state,
        Vector3 playerPos,
        float mapYaw,
        float orthoHalfMeters,
        float scaleRadiusPx,
        float rimClampRadiusPx)
    {
        int used = 0;
        Raft? raft = ComponentManager<Raft>.Value;
        if (raft != null)
        {
            Vector3 rp = raft.transform.position;
            float rYaw = raft.transform.eulerAngles.y;
            float rRad = rYaw * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rRad);
            float sinR = Mathf.Sin(rRad);
            IReadOnlyList<RaftDeckCell> cells = _footprintScanner.Cells;
            int stride = cells.Count > MaxMinimapDeckDotWidgets ? Math.Max(1, cells.Count / MaxMinimapDeckDotWidgets) : 1;
            float cellPx = Mathf.Clamp(((_footprintScanner.CellSizeMeters / orthoHalfMeters) * scaleRadiusPx) + 0.5f, 2.8f, 9.5f);
            float maxSq = rimClampRadiusPx * rimClampRadiusPx;

            for (int i = 0; i < cells.Count && used < MaxMinimapDeckDotWidgets; i += stride)
            {
                RaftDeckCell c = cells[i];
                float wx = (c.LocalX * cosR) + (c.LocalZ * sinR);
                float wz = (-c.LocalX * sinR) + (c.LocalZ * cosR);
                IsometricProjectionMath.WorldDeltaToScreenOffset(
                    (rp.x + wx) - playerPos.x,
                    0f,
                    (rp.z + wz) - playerPos.z,
                    mapYaw,
                    90f,
                    orthoHalfMeters,
                    scaleRadiusPx,
                    out float sx,
                    out float sy);

                if (((sx * sx) + (sy * sy)) > maxSq)
                {
                    continue;
                }

                Image? dot = _minimapDeckDots[used++];
                if (dot == null) continue;
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = new Vector2(sx, sy);
                dot.rectTransform.sizeDelta = new Vector2(cellPx, cellPx);
                dot.color = ResolveDeckCellColor(c.Tier, c.Station);
            }
        }

        HideMinimapDeckDots(used);
    }

    private void HideMinimapDeckDots(int startIndex)
    {
        for (int i = startIndex; i < MaxMinimapDeckDotWidgets; i++)
        {
            if (_minimapDeckDots[i] != null && _minimapDeckDots[i]!.gameObject.activeSelf)
            {
                _minimapDeckDots[i]!.gameObject.SetActive(false);
            }
        }
    }

    private void PlotMinimapMarker(
        ref int count,
        float dx,
        float dy,
        float dz,
        float mapYaw,
        float pitchDeg,
        float orthoHalfMeters,
        float scaleRadiusPx,
        float rimClampRadiusPx,
        Sprite? sprite,
        Color32 color,
        string label)
    {
        if (count >= MaxOverlayMarkers) return;

        IsometricProjectionMath.WorldDeltaToScreenOffset(
            dx, dy, dz, mapYaw, pitchDeg, orthoHalfMeters, scaleRadiusPx,
            out float sx, out float sy);
        IsometricProjectionMath.ClampToCircleRim(sx, sy, MathF.Max(16f, rimClampRadiusPx), out float cx, out float cy, out _);

        MarkerDotSlot slot = _minimapMarkers[count++];
        if (!slot.Active)
        {
            slot.Root.SetActive(true);
            slot.Active = true;
        }

        if (sprite != null && slot.Icon.sprite != sprite)
        {
            slot.Icon.sprite = sprite;
        }

        if (slot.LastColor.r != color.r || slot.LastColor.g != color.g || slot.LastColor.b != color.b || slot.LastColor.a != color.a)
        {
            slot.LastColor = color;
            slot.Icon.color = color;
            slot.Label.color = color;
        }

        if (float.IsNaN(slot.LastX) || MathF.Abs(cx - slot.LastX) > 0.1f || MathF.Abs(cy - slot.LastY) > 0.1f)
        {
            slot.LastX = cx;
            slot.LastY = cy;
            slot.Rect.anchoredPosition = new Vector2(cx, cy);
        }

        if (!string.Equals(slot.LastText, label, StringComparison.Ordinal))
        {
            slot.LastText = label;
            slot.Label.text = label;
        }
    }

    private bool IsPointerDirectlyOverMapViewport(Vector2 mouseScreenPos, out Vector2 localPt)
    {
        localPt = Vector2.zero;
        if (_modalMapViewportRect == null || !_modalOpen)
        {
            return false;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_modalMapViewportRect, mouseScreenPos, null, out localPt))
        {
            return false;
        }

        Rect vpRect = _modalMapViewportRect.rect;
        if (!MapViewportMath.IsPointInsideViewport(localPt.x, localPt.y, vpRect.width, vpRect.height))
        {
            return false;
        }

        EventSystem? es = EventSystem.current;
        if (es != null)
        {
            if (_pointerEventData == null || !ReferenceEquals(_pointerEventData.currentInputModule, es.currentInputModule))
            {
                _pointerEventData = new PointerEventData(es);
            }

            _pointerEventData.Reset();
            _pointerEventData.position = mouseScreenPos;
            _raycastResults.Clear();
            es.RaycastAll(_pointerEventData, _raycastResults);

            if (_raycastResults.Count > 0)
            {
                GameObject topHit = _raycastResults[0].gameObject;
                if (!ReferenceEquals(topHit, _modalMapViewportRect.gameObject))
                {
                    return false;
                }
            }
        }
        else if (_sidePanelRect != null &&
                 RectTransformUtility.RectangleContainsScreenPoint(_sidePanelRect, mouseScreenPos, null))
        {
            return false;
        }

        return true;
    }

    private void UpdateModalInteractions(in CachedSeaChartSettings cfg, SeaChartWorldState state, double playerAbsX, double playerAbsZ)
    {
        if (_modalMapViewportRect == null || _canvas == null)
        {
            return;
        }

        Vector2 mousePos = Input.mousePosition;
        bool insideViewportCleanly = IsPointerDirectlyOverMapViewport(mousePos, out Vector2 localPt);

        if (insideViewportCleanly)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (MathF.Abs(scroll) > 0.01f)
            {
                float nextZoom = MapViewportMath.ApplyZoomStep(_modalZoomMeters, scroll, _modalSemi3DMode);
                if (MathF.Abs(nextZoom - _modalZoomMeters) > 0.01f)
                {
                    _modalZoomMeters = nextZoom;
                    _forceModalRenderNextFrame = true;
                }
            }
        }

        if (insideViewportCleanly && !_isDraggingMap)
        {
            if (Input.GetMouseButtonDown(0))
            {
                ClearPinInputFocus();
                _isDraggingMap = true;
                _dragButton = 0;
                _dragMoved = false;
                _dragStartLocalPt = localPt;
                _lastDragLocalPt = localPt;
            }
            else if (Input.GetMouseButtonDown(2))
            {
                ClearPinInputFocus();
                _isDraggingMap = true;
                _dragButton = 2;
                _dragMoved = false;
                _dragStartLocalPt = localPt;
                _lastDragLocalPt = localPt;
            }
        }

        if (_isDraggingMap && _dragButton >= 0 && Input.GetMouseButton(_dragButton))
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_modalMapViewportRect, mousePos, null, out Vector2 currLocal))
            {
                if ((currLocal - _dragStartLocalPt).sqrMagnitude > 25f)
                {
                    _dragMoved = true;
                }

                Vector2 deltaLocal = currLocal - _lastDragLocalPt;
                if (deltaLocal.sqrMagnitude > 0.01f)
                {
                    float halfW = MathF.Max(100f, _modalMapViewportRect.rect.width * 0.5f);
                    if (_modalSemi3DMode && _dragButton == 0)
                    {
                        MapViewportMath.ComputeSemi3DRotationDrag(
                            _lastDragLocalPt.x,
                            _lastDragLocalPt.y,
                            currLocal.x,
                            currLocal.y,
                            _modal3DYaw,
                            _modal3DPitch,
                            out _modal3DYaw,
                            out _modal3DPitch);
                        _forceModalRenderNextFrame = true;
                    }
                    else
                    {
                        float viewYaw = _modalSemi3DMode ? _modal3DYaw : 0f;
                        float viewPitch = _modalSemi3DMode ? _modal3DPitch : 90f;
                        MapViewportMath.ComputeModalPanWorldDelta(
                            _lastDragLocalPt.x,
                            _lastDragLocalPt.y,
                            currLocal.x,
                            currLocal.y,
                            viewYaw,
                            viewPitch,
                            _modalZoomMeters,
                            halfW,
                            out float dx,
                            out float dz);
                        MapViewportMath.ClampPanOffset(
                            _panOffsetAbsX + dx,
                            _panOffsetAbsZ + dz,
                            playerAbsX,
                            playerAbsZ,
                            MapViewportMath.MaxPanRadiusMeters,
                            out _panOffsetAbsX,
                            out _panOffsetAbsZ);
                        if (_modalSemi3DMode)
                        {
                            _forceModalRenderNextFrame = true;
                        }
                    }

                    _lastDragLocalPt = currLocal;
                }
            }
        }

        if (_isDraggingMap && _dragButton >= 0 && Input.GetMouseButtonUp(_dragButton))
        {
            int releasedButton = _dragButton;
            bool wasDrag = _dragMoved;
            _isDraggingMap = false;
            _dragButton = -1;

            if (releasedButton == 0 && !wasDrag && insideViewportCleanly && TryViewportLocalToAbsWorld(localPt, out double clickAbsX, out double clickAbsZ))
            {
                string rawName = _pinNameInput != null ? _pinNameInput.text : string.Empty;
                SeaChartPin? added = state.Waypoints.AddOrUpdate(
                    clickAbsX,
                    clickAbsZ,
                    rawName,
                    _selectedPinIcon,
                    _selectedPinColor,
                    showOnCompass: true);

                if (added != null)
                {
                    if (_pinNameInput != null) _pinNameInput.text = string.Empty;
                    RefreshPinListRows(state);
                    SeaChartWorldStore.SaveCurrentWorld();
                    SeaChartBridge.SyncAllPinsToCompass(state);
                    SeaChartPatches.BroadcastSyncMessage(new SeaChartSyncMessage
                    {
                        Kind = SeaChartSyncKind.PinUpsert,
                        PinId = added.Id,
                        AbsX = added.AbsX,
                        AbsZ = added.AbsZ,
                        IconKind = (byte)added.Icon,
                        ColorIndex = added.ColorIndex,
                        Label = added.Label,
                    });
                }
            }
        }

        if (insideViewportCleanly && Input.GetMouseButtonDown(1) && TryViewportLocalToAbsWorld(localPt, out double rAbsX, out double rAbsZ))
        {
            double hitRadius = _modalZoomMeters * 0.08;
            SeaChartPin? hit = state.Waypoints.FindNearestWithin(rAbsX, rAbsZ, hitRadius);
            if (hit != null && state.Waypoints.RemoveById(hit.Id))
            {
                RefreshPinListRows(state);
                SeaChartWorldStore.SaveCurrentWorld();
                SeaChartBridge.SyncAllPinsToCompass(state);
                SeaChartPatches.BroadcastSyncMessage(new SeaChartSyncMessage
                {
                    Kind = SeaChartSyncKind.PinDelete,
                    PinId = hit.Id,
                });
            }
        }

        if (_modalCursorCoordText != null && insideViewportCleanly && TryViewportLocalToAbsWorld(localPt, out double hoverX, out double hoverZ))
        {
            double dist = AbsoluteSeaCoordinates.Distance2D(playerAbsX, playerAbsZ, hoverX, hoverZ);
            int hx = (int)Math.Round(hoverX);
            int hz = (int)Math.Round(hoverZ);
            int dInt = (int)Math.Round(dist);
            if (hx != _lastCursorHoverX || hz != _lastCursorHoverZ || dInt != _lastCursorDist)
            {
                _lastCursorHoverX = hx;
                _lastCursorHoverZ = hz;
                _lastCursorDist = dInt;
                _modalCursorCoordText.text = $"{AbsoluteSeaCoordinates.FormatNauticalCoordinate(hoverX, hoverZ)}  •  {dist:0}m";
            }
        }
    }

    private void UpdateModalVisuals(
        in CachedSeaChartSettings cfg,
        SeaChartWorldState state,
        Network_Player localPlayer,
        Vector3 playerPos,
        double playerAbsX,
        double playerAbsZ,
        float headingDeg,
        float now)
    {
        if (_modalMapViewportRect == null) return;

        Rect vpRect = _modalMapViewportRect.rect;
        float halfW = Mathf.Max(140f, vpRect.width * 0.5f);
        float halfH = Mathf.Max(120f, vpRect.height * 0.5f);

        if (!cfg.EnableSemi3DRelief && _modalSemi3DMode)
        {
            _modalSemi3DMode = false;
            _modalZoomMeters = MapViewportMath.SwitchModeZoom(_modalZoomMeters, targetSemi3DMode: false);
        }

        if (_modalReliefLayerGo != null && _modalReliefLayerGo.activeSelf != _modalSemi3DMode)
            _modalReliefLayerGo.SetActive(_modalSemi3DMode);
        if (_modalStrategicLayerGo != null && _modalStrategicLayerGo.activeSelf == _modalSemi3DMode)
            _modalStrategicLayerGo.SetActive(!_modalSemi3DMode);

        if (_modalSemi3DMode && cfg.EnableSemi3DRelief)
        {
            bool forceRender = _forceModalRenderNextFrame;
            _forceModalRenderNextFrame = false;

            SeaColorRgb targetSea = SeaChartAtmosphereMath.EvaluateSeaColor(_cachedHourOfDay);
            _reliefRenderer.SetTargetSeaColor(new Color(targetSea.R, targetSea.G, targetSea.B, 1f), Time.unscaledDeltaTime, immediate: forceRender);

            state.Coordinates.AbsoluteToUnity(_panOffsetAbsX, _panOffsetAbsZ, out float focusUx, out float focusUz);
            _reliefRenderer.RenderModalIfDue(
                focusWorldPos: new Vector3(focusUx, 0f, focusUz),
                yawDegrees: _modal3DYaw,
                pitchDegrees: _modal3DPitch,
                orthoHalfExtentMeters: _modalZoomMeters,
                viewportWidth: vpRect.width,
                viewportHeight: vpRect.height,
                refreshHz: cfg.RenderRefreshHz,
                includeDetailModels: cfg.EnableDetailModels,
                enableWaterRender: cfg.EnableWaterRender,
                seaLevelY: 0f,
                windHeadingDeg: _cachedWindHeadingDeg,
                forceImmediate: forceRender);

            if (_modalReliefImage != null && !ReferenceEquals(_modalReliefImage.texture, _reliefRenderer.ModalTexture))
            {
                _modalReliefImage.texture = _reliefRenderer.ModalTexture;
            }
        }

        if (_modalModeButtonText != null && _renderedModeBtnSemi3D != _modalSemi3DMode)
        {
            _renderedModeBtnSemi3D = _modalSemi3DMode;
            _modalModeButtonText.text = _modalSemi3DMode ? "Görünüm: Yarı-3D" : "Görünüm: Stratejik";
        }

        if (_modalYawPitchText != null)
        {
            int yawBucket = (int)MathF.Round(_modal3DYaw);
            int pitchBucket = (int)MathF.Round(_modal3DPitch);
            int zoomBucket = (int)MathF.Round(_modalZoomMeters);
            if (_renderedHintSemi3D != _modalSemi3DMode ||
                zoomBucket != _renderedHintZoom ||
                (_modalSemi3DMode && (yawBucket != _renderedHintYaw || pitchBucket != _renderedHintPitch)))
            {
                _renderedHintSemi3D = _modalSemi3DMode;
                _renderedHintYaw = yawBucket;
                _renderedHintPitch = pitchBucket;
                _renderedHintZoom = zoomBucket;
                _modalYawPitchText.text = _modalSemi3DMode
                    ? $"Sol Sürükle: Döndür ({_modal3DYaw:0}°) • Eğim ({_modal3DPitch:0}°) • Orta: Gez • ±{_modalZoomMeters:0}m"
                    : $"Sürükle: Gez • Tekerlek: Yakınlaş (±{_modalZoomMeters:0}m) • Sol Tık: İşaret • Sağ Tık: Sil";
            }
        }

        float viewYaw = _modalSemi3DMode ? _modal3DYaw : 0f;
        float viewPitch = _modalSemi3DMode ? _modal3DPitch : 90f;

        // 1) Keşif Sisi (Stratejik modda tüm 128x128 ızgarayı 0 B/frame sıcak yolla pürüzsüz kaplar)
        if (!_modalSemi3DMode && _fogOverlayImage != null)
        {
            SyncFogOverlayTexture(state.Fog);
            state.Fog.GetGridWorldCenter(out double gridCenterX, out double gridCenterZ);
            double gridExtent = FogOfWarGrid.GridSize * FogOfWarGrid.CellSizeMeters;
            MapViewportMath.ComputeFogOverlayLayout(
                gridCenterX,
                gridCenterZ,
                gridExtent,
                _panOffsetAbsX,
                _panOffsetAbsZ,
                viewYaw,
                viewPitch,
                _modalZoomMeters,
                halfW,
                out float fogX,
                out float fogY,
                out float fogW,
                out float fogH);

            RectTransform fogRt = _fogOverlayImage.rectTransform;
            fogRt.anchoredPosition = new Vector2(fogX, fogY);
            fogRt.sizeDelta = new Vector2(fogW, fogH);
        }

        // 2) Sal seyir rotası (noktaları birbirine bağlayan sürekli mürekkep çizgisi segmentleri)
        int segIdx = 0;
        if (!_modalSemi3DMode && state.Fog.TrailCount >= 2)
        {
            int total = state.Fog.TrailCount;
            int maxVertices = MaxTrailSegments + 1;
            int stride = total > maxVertices ? Math.Max(1, (total - 1) / MaxTrailSegments) : 1;

            TrailSample first = state.Fog.GetTrailSampleChronological(0);
            IsometricProjectionMath.WorldDeltaToScreenOffset(
                (float)(first.AbsX - _panOffsetAbsX), (float)(first.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, _modalZoomMeters, halfW, out float prevSx, out float prevSy);

            for (int t = stride; t < total && segIdx < MaxTrailSegments; t += stride)
            {
                int sampleIndex = (t + stride >= total) ? total - 1 : t;
                TrailSample s = state.Fog.GetTrailSampleChronological(sampleIndex);
                IsometricProjectionMath.WorldDeltaToScreenOffset(
                    (float)(s.AbsX - _panOffsetAbsX), (float)(s.AbsZ - _panOffsetAbsZ),
                    viewYaw, viewPitch, _modalZoomMeters, halfW, out float currSx, out float currSy);

                bool bothOutX = (prevSx < -halfW - 20f && currSx < -halfW - 20f) || (prevSx > halfW + 20f && currSx > halfW + 20f);
                bool bothOutY = (prevSy < -halfH - 20f && currSy < -halfH - 20f) || (prevSy > halfH + 20f && currSy > halfH + 20f);

                if (!bothOutX && !bothOutY)
                {
                    MapViewportMath.ComputeTrailSegmentGeometry(
                        prevSx, prevSy, currSx, currSy,
                        out float cx, out float cy, out float lenPx, out float angleDeg);

                    if (lenPx >= 0.8f)
                    {
                        RectTransform? segRt = _trailSegments[segIdx++];
                        if (segRt != null)
                        {
                            if (!segRt.gameObject.activeSelf) segRt.gameObject.SetActive(true);
                            segRt.anchoredPosition = new Vector2(cx, cy);
                            segRt.sizeDelta = new Vector2(lenPx, 2.6f);
                            segRt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                        }
                    }
                }

                prevSx = currSx;
                prevSy = currSy;
                if (sampleIndex == total - 1)
                {
                    break;
                }
            }
        }

        for (int i = segIdx; i < MaxTrailSegments; i++)
        {
            if (_trailSegments[i] != null && _trailSegments[i]!.gameObject.activeSelf)
            {
                _trailSegments[i]!.gameObject.SetActive(false);
            }
        }

        // 3) Sal 2.5D kat planı noktaları (yakın ölçekte detaylı güverte silueti)
        int deckUsed = 0;
        if (!_modalSemi3DMode && _modalZoomMeters <= 650f)
        {
            Raft? raft = ComponentManager<Raft>.Value;
            if (raft != null)
            {
                Vector3 rp = raft.transform.position;
                state.Coordinates.UnityToAbsolute(rp.x, rp.z, out double rAbsX, out double rAbsZ);
                float rYaw = raft.transform.eulerAngles.y;
                float rRad = rYaw * Mathf.Deg2Rad;
                float cosR = Mathf.Cos(rRad);
                float sinR = Mathf.Sin(rRad);
                IReadOnlyList<RaftDeckCell> cells = _footprintScanner.Cells;
                float cellPx = Mathf.Clamp((_footprintScanner.CellSizeMeters / _modalZoomMeters) * halfW, 3.5f, 14f);

                for (int i = 0; i < cells.Count && deckUsed < MaxDeckDotWidgets; i++)
                {
                    RaftDeckCell c = cells[i];
                    float wx = (c.LocalX * cosR) + (c.LocalZ * sinR);
                    float wz = (-c.LocalX * sinR) + (c.LocalZ * cosR);
                    IsometricProjectionMath.WorldDeltaToScreenOffset(
                        (float)((rAbsX + wx) - _panOffsetAbsX),
                        0f,
                        (float)((rAbsZ + wz) - _panOffsetAbsZ),
                        viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
                    if (MathF.Abs(sx) > halfW || MathF.Abs(sy) > halfH) continue;

                    Image? dot = _deckDots[deckUsed++];
                    if (dot == null) continue;
                    if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                    dot.rectTransform.anchoredPosition = new Vector2(sx, sy);
                    dot.rectTransform.sizeDelta = new Vector2(cellPx, cellPx);
                    dot.color = ResolveDeckCellColor(c.Tier, c.Station);
                }
            }
        }

        for (int i = deckUsed; i < MaxDeckDotWidgets; i++)
        {
            if (_deckDots[i] != null && _deckDots[i]!.gameObject.activeSelf) _deckDots[i]!.gameObject.SetActive(false);
        }

        // 4) Oyuncu yön oku
        if (_modalPlayerArrowRect != null)
        {
            IsometricProjectionMath.WorldDeltaToScreenOffset(
                (float)(playerAbsX - _panOffsetAbsX),
                _modalSemi3DMode ? playerPos.y : 0f,
                (float)(playerAbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, _modalZoomMeters, halfW, out float px, out float py);
            bool inBox = MathF.Abs(px) <= halfW && MathF.Abs(py) <= halfH;
            _modalPlayerArrowRect.gameObject.SetActive(inBox);
            if (inBox)
            {
                _modalPlayerArrowRect.anchoredPosition = new Vector2(px, py);
                _modalPlayerArrowRect.localRotation = Quaternion.Euler(0f, 0f, -(headingDeg - viewYaw));
            }
        }

        // 5) Co-op Arkadaşlar, Pinler, Keşfedilen Adalar ve Aktif Alıcı Radar Sinyalleri
        int mCount = 0;
        Raft_Network? modalNet = localPlayer.Network ?? ComponentManager<Raft_Network>.Value;
        if (modalNet != null && modalNet.remoteUsers != null)
        {
            foreach (KeyValuePair<Network_UserId, Network_Player> kv in modalNet.remoteUsers)
            {
                if (mCount >= MaxOverlayMarkers) break;
                Network_Player? remote = kv.Value;
                if (remote == null || remote.IsLocalPlayer || !remote.gameObject.activeInHierarchy) continue;

                Vector3 rPos = remote.transform.position;
                state.Coordinates.UnityToAbsolute(rPos.x, rPos.z, out double rAbsX, out double rAbsZ);
                string baseName = !string.IsNullOrEmpty(remote.visualName)
                    ? remote.visualName
                    : (remote.characterSettings != null && !string.IsNullOrEmpty(remote.characterSettings.Name) ? remote.characterSettings.Name : "Oyuncu");

                CrewEmergencyBridge.TryResolveRemotePlayerState(remote, out _, out bool isDowned, out bool isCritical);
                float remoteDy = _modalSemi3DMode ? rPos.y : 0f;
                if (isDowned || isCritical)
                {
                    SeaChartAtmosphereMath.EvaluateEmergencyPulseColor(now, isDowned, isCritical, out byte pr, out byte pg, out byte pb, out float pAlpha);
                    string emLabel = CrewEmergencyBridge.GetCachedEmergencyLabel(remote.steamID.Id, baseName, SeaChartFontProvider.SupportsWarningGlyph);
                    PlotModalMarker(ref mCount, (float)(rAbsX - _panOffsetAbsX), remoteDy, (float)(rAbsZ - _panOffsetAbsZ),
                        viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PinSprites[3],
                        new Color32(pr, pg, pb, (byte)Math.Clamp((int)MathF.Round(pAlpha * 255f), 0, 255)), emLabel);
                }
                else
                {
                    PlotModalMarker(ref mCount, (float)(rAbsX - _panOffsetAbsX), remoteDy, (float)(rAbsZ - _panOffsetAbsZ),
                        viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PlayerArrowSprite,
                        new Color32(126, 198, 214, 255), baseName);
                }
            }
        }

        IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
        for (int i = 0; i < pins.Count && mCount < MaxOverlayMarkers; i++)
        {
            SeaChartPin p = pins[i];
            double dist = AbsoluteSeaCoordinates.Distance2D(playerAbsX, playerAbsZ, p.AbsX, p.AbsZ);
            PinPaletteColor pal = WaypointRegistry.GetColor(p.ColorIndex);
            string markerText = GetOrFormatPinMarkerText(i, p, dist);
            PlotModalMarker(ref mCount, (float)(p.AbsX - _panOffsetAbsX), 0f, (float)(p.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PinSprites[(int)p.Icon % 6],
                new Color32(pal.R, pal.G, pal.B, 255), markerText);
        }

        RefreshDiscoveredIslandsThrottled(state, now);
        for (int i = 0; i < _discoveredIslands.Count && mCount < MaxOverlayMarkers; i++)
        {
            DiscoveredChunkIsland isl = _discoveredIslands[i];
            Color32 islColor = IsStoryChunkPoint(isl.PointType)
                ? new Color32(236, 194, 92, 255)
                : new Color32(138, 198, 126, 255);
            PlotModalMarker(ref mCount, (float)(isl.AbsX - _panOffsetAbsX), 0f, (float)(isl.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.IslandMarkerSprite,
                islColor, isl.Label);
        }

        RefreshActiveReceiverBlipsThrottled(state, playerPos, now);
        for (int d = 0; d < _cachedRadarBlipCount && mCount < MaxOverlayMarkers; d++)
        {
            ref CachedRadarBlip blip = ref _cachedRadarBlips[d];
            Color32 sigColor = blip.Targeted ? new Color32(124, 204, 218, 255) : new Color32(94, 168, 186, 235);
            PlotModalMarker(ref mCount, (float)(blip.AbsX - _panOffsetAbsX), 0f, (float)(blip.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PinSprites[4],
                sigColor, blip.Label);
        }

        for (int i = mCount; i < MaxOverlayMarkers; i++)
        {
            if (_modalMarkers[i].Active)
            {
                _modalMarkers[i].Root.SetActive(false);
                _modalMarkers[i].Active = false;
            }
        }

        if (_modalRaftStatsText != null && now >= _nextTelemetryRefreshTime)
        {
            _nextTelemetryRefreshTime = now + 0.35f;
            string anchorStr = _latestTelemetry.IsAnchored
                ? "Çapa İnik"
                : string.Format(System.Globalization.CultureInfo.InvariantCulture, "Seyir ({0:0.0} m/s)", Math.Max(0, _latestTelemetry.SpeedTenths) / 10.0);
            int blockCount = BlockCreator.GetPlacedBlocks()?.Count ?? 0;
            _modalRaftStatsText.text =
                $"<b>Konum:</b> {AbsoluteSeaCoordinates.FormatNauticalCoordinate(playerAbsX, playerAbsZ)}\n" +
                $"<b>Durum:</b> {anchorStr} • Blok: {blockCount}\n" +
                $"<b>Keşif:</b> {state.Fog.RevealedCellCount} sektör • İşaret: {pins.Count}/{state.Waypoints.MaxPins}";
        }
    }

    private string GetOrFormatPinMarkerText(int pinIndex, SeaChartPin pin, double distanceMeters)
    {
        int roundedDist = (int)Math.Round(distanceMeters);
        if ((uint)pinIndex < (uint)_pinLabelCacheIds.Length &&
            _pinLabelCacheIds[pinIndex] == pin.Id &&
            _pinLabelCacheDist[pinIndex] == roundedDist &&
            string.Equals(_pinLabelCacheBase[pinIndex], pin.Label, StringComparison.Ordinal) &&
            _pinLabelCacheFormatted[pinIndex] != null)
        {
            return _pinLabelCacheFormatted[pinIndex]!;
        }

        string formatted = $"{pin.Label} ({roundedDist}m)";
        if ((uint)pinIndex < (uint)_pinLabelCacheIds.Length)
        {
            _pinLabelCacheIds[pinIndex] = pin.Id;
            _pinLabelCacheDist[pinIndex] = roundedDist;
            _pinLabelCacheBase[pinIndex] = pin.Label;
            _pinLabelCacheFormatted[pinIndex] = formatted;
        }

        return formatted;
    }

    private void SyncFogOverlayTexture(FogOfWarGrid fog)
    {
        if (_fogOverlayImage == null)
        {
            return;
        }

        if (_fogTexture == null)
        {
            _fogTexture = new Texture2D(FogOfWarGrid.GridSize, FogOfWarGrid.GridSize, TextureFormat.RGBA32, mipChain: false)
            {
                name = "SeaChart_FogOverlay_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _fogPixels = new Color32[FogOfWarGrid.GridSize * FogOfWarGrid.GridSize];
            _fogOverlayImage.texture = _fogTexture;
            _lastFogDirtyVersion = -1;
        }

        if (_lastFogDirtyVersion == fog.DirtyVersion || _fogPixels == null)
        {
            return;
        }

        _lastFogDirtyVersion = fog.DirtyVersion;

        for (int z = 0; z < FogOfWarGrid.GridSize; z++)
        {
            int rowOffset = z * FogOfWarGrid.GridSize;
            for (int x = 0; x < FogOfWarGrid.GridSize; x++)
            {
                if (fog.IsGridCellRevealed(x, z))
                {
                    _fogPixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                }
                else
                {
                    // Sıcak yaşlandırılmış parşömen/mürekkep keşif sisi (keşfedilmemiş okyanus sektörleri)
                    int grain = ((x * 73 + z * 139) & 15) - 8;
                    byte r = (byte)Math.Clamp(196 + grain, 170, 214);
                    byte g = (byte)Math.Clamp(172 + grain, 148, 190);
                    byte b = (byte)Math.Clamp(128 + (grain >> 1), 108, 145);
                    _fogPixels[rowOffset + x] = new Color32(r, g, b, 214);
                }
            }
        }

        _fogTexture.SetPixels32(_fogPixels);
        _fogTexture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
    }

    private void PlotModalMarker(
        ref int count,
        float dx,
        float dy,
        float dz,
        float viewYaw,
        float viewPitch,
        float halfW,
        float halfH,
        Sprite? sprite,
        Color32 color,
        string label)
    {
        if (count >= MaxOverlayMarkers) return;
        IsometricProjectionMath.WorldDeltaToScreenOffset(
            dx, dy, dz, viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
        if (MathF.Abs(sx) > halfW - 8f || MathF.Abs(sy) > halfH - 8f) return;

        MarkerDotSlot slot = _modalMarkers[count++];
        if (!slot.Active)
        {
            slot.Root.SetActive(true);
            slot.Active = true;
        }

        if (sprite != null && slot.Icon.sprite != sprite) slot.Icon.sprite = sprite;
        if (slot.LastColor.r != color.r || slot.LastColor.g != color.g || slot.LastColor.b != color.b || slot.LastColor.a != color.a)
        {
            slot.LastColor = color;
            slot.Icon.color = color;
            slot.Label.color = color;
        }

        slot.Rect.anchoredPosition = new Vector2(sx, sy);
        if (!string.Equals(slot.LastText, label, StringComparison.Ordinal))
        {
            slot.LastText = label;
            slot.Label.text = label;
        }
    }

    private bool TryViewportLocalToAbsWorld(Vector2 localPt, out double absX, out double absZ)
    {
        if (_modalMapViewportRect == null)
        {
            absX = _panOffsetAbsX;
            absZ = _panOffsetAbsZ;
            return false;
        }

        Rect vpRect = _modalMapViewportRect.rect;
        if (_modalSemi3DMode &&
            Plugin.Settings?.Cached.EnableSemi3DRelief == true &&
            vpRect.width > 10f &&
            vpRect.height > 10f &&
            MapViewportMath.IsPointInsideViewport(localPt.x, localPt.y, vpRect.width, vpRect.height))
        {
            float normU = (localPt.x / vpRect.width) + 0.5f;
            float normV = (localPt.y / vpRect.height) + 0.5f;
            if (_reliefRenderer.TryRaycastViewportToWorld(normU, normV, seaLevelY: 0f, out Vector3 worldHit))
            {
                SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(worldHit.x, worldHit.z, out absX, out absZ);
                return true;
            }
        }

        float yaw = _modalSemi3DMode ? _modal3DYaw : 0f;
        float pitch = _modalSemi3DMode ? _modal3DPitch : 90f;

        return MapViewportMath.TryViewportLocalToAbsWorld(
            localPt.x,
            localPt.y,
            vpRect.width,
            vpRect.height,
            _panOffsetAbsX,
            _panOffsetAbsZ,
            yaw,
            pitch,
            _modalZoomMeters,
            out absX,
            out absZ);
    }

    private void RefreshPinListRows(SeaChartWorldState state)
    {
        IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
        Network_Player? local = ResolveLocalPlayer();
        double pAbsX = 0.0, pAbsZ = 0.0;
        if (local != null)
        {
            state.Coordinates.UnityToAbsolute(local.transform.position.x, local.transform.position.z, out pAbsX, out pAbsZ);
        }

        int activeCount = Math.Min(pins.Count, _pinRows.Length);
        for (int i = 0; i < _pinRows.Length; i++)
        {
            PinListRowSlot row = _pinRows[i];
            if (i >= activeCount)
            {
                row.Root.SetActive(false);
                row.BoundPinId = 0;
                continue;
            }

            SeaChartPin p = pins[i];
            row.Root.SetActive(true);
            row.BoundPinId = p.Id;
            PinPaletteColor pal = WaypointRegistry.GetColor(p.ColorIndex);
            row.ColorDot.color = new Color32(pal.R, pal.G, pal.B, 255);
            row.Title.text = p.Label;
            double dist = AbsoluteSeaCoordinates.Distance2D(pAbsX, pAbsZ, p.AbsX, p.AbsZ);
            row.Distance.text = $"{dist:0}m";
            row.CompassToggleText.text = p.ShowOnCompass ? CompassPinOnText : CompassPinOffText;
        }

        if (_pinListContentRect != null)
        {
            _pinListContentRect.sizeDelta = new Vector2(0f, MathF.Max(36f, activeCount * 36f));
        }
    }

    private void ApplyResponsiveSheetLayout()
    {
        if (_sheetRect == null || _canvasRect == null)
        {
            return;
        }

        Rect cr = _canvasRect.rect;
        float cw = cr.width > 10f ? cr.width : 1920f;
        float ch = cr.height > 10f ? cr.height : 1080f;

        if (MathF.Abs(cw - _lastSheetCanvasW) < 1f && MathF.Abs(ch - _lastSheetCanvasH) < 1f)
        {
            return;
        }

        _lastSheetCanvasW = cw;
        _lastSheetCanvasH = ch;

        MapViewportMath.ComputeResponsiveSheetSize(cw, ch, out float sheetW, out float sheetH);
        _sheetRect.sizeDelta = new Vector2(sheetW, sheetH);

        if (_headerBarRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_headerBarRect);
        }
    }

    private void ApplyMinimapCornerAndSize(in CachedSeaChartSettings cfg, out float maskSize)
    {
        maskSize = 176f;
        if (_minimapRect == null) return;

        float cw = _canvasRect != null && _canvasRect.rect.width > 10f ? _canvasRect.rect.width : 1920f;
        float ch = _canvasRect != null && _canvasRect.rect.height > 10f ? _canvasRect.rect.height : 1080f;

        MapViewportMath.ComputeMinimapSafePosition(
            (int)cfg.MinimapAnchor,
            cfg.MinimapSize,
            cw,
            ch,
            out float posX,
            out float posY,
            out maskSize,
            out float bezelSize,
            out float teleW);

        _lastBezelSizePx = bezelSize;

        float s = Math.Clamp(cfg.MinimapSize, 140f, 300f);
        if (MathF.Abs(_minimapRect.sizeDelta.x - s) > 0.5f)
        {
            _minimapRect.sizeDelta = new Vector2(s, s + 34f);
        }

        if (_minimapMaskRect != null && MathF.Abs(_minimapMaskRect.sizeDelta.x - maskSize) > 0.5f)
        {
            _minimapMaskRect.sizeDelta = new Vector2(maskSize, maskSize);
        }

        if (_minimapRingRect != null && MathF.Abs(_minimapRingRect.sizeDelta.x - bezelSize) > 0.5f)
        {
            _minimapRingRect.sizeDelta = new Vector2(bezelSize, bezelSize);
        }

        if (_minimapTelemetryRect != null && MathF.Abs(_minimapTelemetryRect.sizeDelta.x - teleW) > 0.5f)
        {
            _minimapTelemetryRect.sizeDelta = new Vector2(teleW, 28f);
        }

        Vector2 anchor = cfg.MinimapAnchor switch
        {
            MinimapAnchorCorner.BottomLeft => new Vector2(0f, 0f),
            MinimapAnchorCorner.BottomRight => new Vector2(1f, 0f),
            _ => new Vector2(0f, 1f),
        };

        _minimapRect.anchorMin = anchor;
        _minimapRect.anchorMax = anchor;
        _minimapRect.pivot = anchor;
        _minimapRect.anchoredPosition = new Vector2(posX, posY);
        if (_minimapCg != null) _minimapCg.alpha = cfg.MinimapOpacity;
    }

    private void BuildUiHierarchy()
    {
        ParchmentProceduralArt.EnsureInitialized();
        _font = SeaChartFontProvider.GetOrCreateFont();
        _underlayMat = SeaChartFontProvider.UnderlayMaterial;

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 22;
        _canvas.pixelPerfect = false;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _raycaster = gameObject.AddComponent<GraphicRaycaster>();
        _raycaster.enabled = false;

        BuildMinimapWidget();
        BuildModalMapWindow();
    }

    private void BuildMinimapWidget()
    {
        _minimapRoot = new GameObject("SeaChart_MinimapRoot");
        _minimapRoot.transform.SetParent(transform, false);
        _minimapRect = _minimapRoot.AddComponent<RectTransform>();
        _minimapRect.anchorMin = new Vector2(0f, 1f);
        _minimapRect.anchorMax = new Vector2(0f, 1f);
        _minimapRect.pivot = new Vector2(0f, 1f);
        _minimapRect.anchoredPosition = new Vector2(22f, -22f);
        _minimapRect.sizeDelta = new Vector2(196f, 230f);
        _minimapCg = _minimapRoot.AddComponent<CanvasGroup>();
        _minimapCg.interactable = false;
        _minimapCg.blocksRaycasts = false;

        // Dairesel maskeli harita alanı
        var maskGo = new GameObject("MapCircleMask");
        maskGo.transform.SetParent(_minimapRect, false);
        _minimapMaskRect = maskGo.AddComponent<RectTransform>();
        _minimapMaskRect.anchorMin = new Vector2(0.5f, 1f);
        _minimapMaskRect.anchorMax = new Vector2(0.5f, 1f);
        _minimapMaskRect.pivot = new Vector2(0.5f, 1f);
        _minimapMaskRect.anchoredPosition = new Vector2(0f, -6f);
        _minimapMaskRect.sizeDelta = new Vector2(176f, 176f);
        var maskImg = maskGo.AddComponent<Image>();
        maskImg.sprite = ParchmentProceduralArt.MinimapCircularMask;
        maskImg.raycastTarget = false;
        var mask = maskGo.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        // %100 opak kartografik deniz zemini (RenderTexture gelene kadar veya 2.5D modda sıfır şeffaflık)
        var seaBgGo = new GameObject("MinimapSeaBackdrop");
        seaBgGo.transform.SetParent(_minimapMaskRect, false);
        SetStretch(seaBgGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        _minimapSeaBgImage = seaBgGo.AddComponent<Image>();
        _minimapSeaBgImage.sprite = ParchmentProceduralArt.CartographicSeaBackdropSprite;
        _minimapSeaBgImage.type = Image.Type.Simple;
        _minimapSeaBgImage.color = Color.white;
        _minimapSeaBgImage.raycastTarget = false;

        var rawGo = new GameObject("Semi3DReliefFeed");
        rawGo.transform.SetParent(_minimapMaskRect, false);
        var rawRt = rawGo.AddComponent<RectTransform>();
        SetStretch(rawRt, 0f, 0f, 0f, 0f);
        _minimapReliefImage = rawGo.AddComponent<RawImage>();
        _minimapReliefImage.raycastTarget = false;

        // Stratejik kip için 24 segmentlik havuzlu seyir izi (MinimapDeckLayer'ın hemen altında)
        var miniTrailLayer = new GameObject("MinimapTrailLayer");
        miniTrailLayer.transform.SetParent(_minimapMaskRect, false);
        SetStretch(miniTrailLayer.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        for (int i = 0; i < MaxMinimapTrailSegments; i++)
        {
            var tg = new GameObject($"MiniTrail_{i}");
            tg.transform.SetParent(miniTrailLayer.transform, false);
            var rt = tg.AddComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(6f, 2.0f);
            var img = tg.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.SolidPixelSprite;
            img.color = new Color(0.96f, 0.84f, 0.56f, 0.72f);
            img.raycastTarget = false;
            tg.SetActive(false);
            _minimapTrailSegments[i] = rt;
        }

        // Hafif 2.5D sal kat planı katmanı (Stratejik kipte etkinleşir)
        var miniDeckLayer = new GameObject("MinimapDeckLayer");
        miniDeckLayer.transform.SetParent(_minimapMaskRect, false);
        SetStretch(miniDeckLayer.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        for (int i = 0; i < MaxMinimapDeckDotWidgets; i++)
        {
            var dg = new GameObject($"MiniDeckCell_{i}");
            dg.transform.SetParent(miniDeckLayer.transform, false);
            dg.AddComponent<RectTransform>();
            var img = dg.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.SolidPixelSprite;
            img.raycastTarget = false;
            dg.SetActive(false);
            _minimapDeckDots[i] = img;
        }

        // Dinamik kayan deniz/enlem-boylam arka planı (0 B/frame yalnızca uvRect kaydırılır)
        var scrollSeaGo = new GameObject("ScrollingOceanOverlay");
        scrollSeaGo.transform.SetParent(_minimapMaskRect, false);
        _minimapScrollingSeaRect = scrollSeaGo.AddComponent<RectTransform>();
        _minimapScrollingSeaRect.anchorMin = new Vector2(0.5f, 0.5f);
        _minimapScrollingSeaRect.anchorMax = new Vector2(0.5f, 0.5f);
        _minimapScrollingSeaRect.pivot = new Vector2(0.5f, 0.5f);
        _minimapScrollingSeaRect.anchoredPosition = Vector2.zero;
        _minimapScrollingSeaRect.sizeDelta = new Vector2(260f, 260f);
        _minimapScrollingSeaImage = scrollSeaGo.AddComponent<RawImage>();
        _minimapScrollingSeaImage.texture = ParchmentProceduralArt.ScrollingNauticalGridSprite?.texture;
        _minimapScrollingSeaImage.color = new Color(0.90f, 0.96f, 1.00f, 0.16f);
        _minimapScrollingSeaImage.raycastTarget = false;

        // İç kenar parşömen/derinlik gölgesi
        var innerVigGo = new GameObject("InnerVignette");
        innerVigGo.transform.SetParent(_minimapMaskRect, false);
        SetStretch(innerVigGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        _minimapInnerVignetteImage = innerVigGo.AddComponent<Image>();
        _minimapInnerVignetteImage.sprite = ParchmentProceduralArt.MinimapInnerVignetteSprite;
        _minimapInnerVignetteImage.color = Color.white;
        _minimapInnerVignetteImage.raycastTarget = false;

        // Yarı-saydam bakış konisi (FOV Fan)
        var fovGo = new GameObject("FovCone");
        fovGo.transform.SetParent(_minimapMaskRect, false);
        _minimapFovConeRect = fovGo.AddComponent<RectTransform>();
        _minimapFovConeRect.anchorMin = new Vector2(0.5f, 0.5f);
        _minimapFovConeRect.anchorMax = new Vector2(0.5f, 0.5f);
        _minimapFovConeRect.pivot = new Vector2(0.5f, 0.5f);
        _minimapFovConeRect.anchoredPosition = Vector2.zero;
        _minimapFovConeRect.sizeDelta = new Vector2(154f, 154f);
        var fovImg = fovGo.AddComponent<Image>();
        fovImg.sprite = ParchmentProceduralArt.FovConeSprite;
        fovImg.color = new Color(0.98f, 0.92f, 0.72f, 0.24f);
        fovImg.raycastTarget = false;

        // Merkez Sal/Oyuncu üçgeni
        var centerArrowGo = new GameObject("CenterArrow");
        centerArrowGo.transform.SetParent(_minimapMaskRect, false);
        _minimapPlayerArrowRect = centerArrowGo.AddComponent<RectTransform>();
        _minimapPlayerArrowRect.sizeDelta = new Vector2(14f, 14f);
        var centerImg = centerArrowGo.AddComponent<Image>();
        centerImg.sprite = ParchmentProceduralArt.PlayerArrowSprite;
        centerImg.color = new Color(0.99f, 0.90f, 0.56f, 0.98f);
        centerImg.raycastTarget = false;

        // Sal sürüklenme vektörü (sıcak kehribar/altın rota oku)
        var driftGo = new GameObject("RaftDriftArrow");
        driftGo.transform.SetParent(_minimapMaskRect, false);
        _minimapDriftArrowRect = driftGo.AddComponent<RectTransform>();
        _minimapDriftArrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        _minimapDriftArrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        _minimapDriftArrowRect.pivot = new Vector2(0.5f, 0.5f);
        _minimapDriftArrowRect.sizeDelta = new Vector2(16f, 18f);
        var driftImg = driftGo.AddComponent<Image>();
        driftImg.sprite = ParchmentProceduralArt.DriftVectorSprite;
        driftImg.color = new Color(0.98f, 0.74f, 0.24f, 0.96f);
        driftImg.raycastTarget = false;
        driftGo.SetActive(false);

        // İşaretçi havuzu
        var markersLayer = new GameObject("MarkersLayer");
        markersLayer.transform.SetParent(_minimapMaskRect, false);
        SetStretch(markersLayer.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        for (int i = 0; i < MaxOverlayMarkers; i++)
        {
            _minimapMarkers[i] = CreateMarkerDot(markersLayer.transform, 14f, 9.5f);
        }

        // Vanilla Raft ahşap & parşömen derece kadranlı dış çerçeve
        var bezelGo = new GameObject("BrassBezel");
        bezelGo.transform.SetParent(_minimapRect, false);
        _minimapRingRect = bezelGo.AddComponent<RectTransform>();
        _minimapRingRect.anchorMin = new Vector2(0.5f, 1f);
        _minimapRingRect.anchorMax = new Vector2(0.5f, 1f);
        _minimapRingRect.pivot = new Vector2(0.5f, 1f);
        _minimapRingRect.anchoredPosition = new Vector2(0f, 0f);
        _minimapRingRect.sizeDelta = new Vector2(188f, 188f);

        var dialGo = new GameObject("BezelDial");
        dialGo.transform.SetParent(_minimapRingRect, false);
        _minimapBezelDialRect = dialGo.AddComponent<RectTransform>();
        SetStretch(_minimapBezelDialRect, 0f, 0f, 0f, 0f);
        var bezelImg = dialGo.AddComponent<Image>();
        bezelImg.sprite = ParchmentProceduralArt.BrassBezelFrame;
        bezelImg.raycastTarget = false;

        string[] cardinals = { "K", "D", "G", "B" };
        for (int i = 0; i < 4; i++)
        {
            TextMeshProUGUI lbl = CreateTmp($"Cardinal_{i}", _minimapRingRect, 11f, FontStyles.Bold,
                i == 0 ? new Color(1f, 0.84f, 0.44f, 1f) : new Color(0.95f, 0.92f, 0.85f, 0.95f),
                TextAlignmentOptions.Center, useUnderlay: true);
            lbl.rectTransform.sizeDelta = new Vector2(20f, 16f);
            lbl.text = cardinals[i];
            _minimapCardinalLabels[i] = lbl;
        }

        // Rüzgar yönü oku
        var windGo = new GameObject("WindIndicator");
        windGo.transform.SetParent(_minimapRingRect, false);
        _minimapWindArrowRect = windGo.AddComponent<RectTransform>();
        _minimapWindArrowRect.anchorMin = new Vector2(0f, 1f);
        _minimapWindArrowRect.anchorMax = new Vector2(0f, 1f);
        _minimapWindArrowRect.anchoredPosition = new Vector2(16f, -16f);
        _minimapWindArrowRect.sizeDelta = new Vector2(18f, 18f);
        var windImg = windGo.AddComponent<Image>();
        windImg.sprite = ParchmentProceduralArt.PlayerArrowSprite;
        windImg.color = new Color(0.56f, 0.78f, 0.85f, 0.94f);
        windImg.raycastTarget = false;

        // Sağ alt menzil / dinamik Yarı-3D bağlam rozeti (Vanilla driftwood)
        var zoomPill = CreatePanel("ZoomPill", _minimapRingRect, ParchmentProceduralArt.WoodWellSprite,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 4f), new Vector2(84f, 18f));
        _minimapZoomPillText = CreateTmp("ZoomText", zoomPill.transform, 9.4f, FontStyles.Bold,
            new Color(0.98f, 0.96f, 0.90f, 0.98f), TextAlignmentOptions.Center, useUnderlay: true);
        _minimapZoomPillText.enableAutoSizing = true;
        _minimapZoomPillText.fontSizeMin = 8.0f;
        _minimapZoomPillText.fontSizeMax = 9.8f;
        SetStretch(_minimapZoomPillText.rectTransform, 3f, 3f, 1f, 1f);

        // Alt telemetri şeridi (PlayerCompass stili yumuşak kenarsız vinyet)
        var telePill = CreatePanel("TelemetryPill", _minimapRect, ParchmentProceduralArt.TelemetryVignetteSprite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(204f, 28f));
        _minimapTelemetryRect = telePill.GetComponent<RectTransform>();
        _minimapTelemetryText = CreateTmp("TelemetryText", telePill.transform, 11.0f, FontStyles.Bold,
            new Color(0.98f, 0.96f, 0.91f, 0.99f), TextAlignmentOptions.Center, useUnderlay: true);
        SetStretch(_minimapTelemetryText.rectTransform, 4f, 4f, 2f, 2f);

        _minimapRoot.SetActive(false);
    }

    private void BuildModalMapWindow()
    {
        _modalRoot = new GameObject("SeaChart_ModalParchment");
        _modalRoot.transform.SetParent(transform, false);
        RectTransform modalRt = _modalRoot.AddComponent<RectTransform>();
        SetStretch(modalRt, 0f, 0f, 0f, 0f);

        var backdropGo = new GameObject("DimBackdrop");
        backdropGo.transform.SetParent(modalRt, false);
        SetStretch(backdropGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        var backdropImg = backdropGo.AddComponent<Image>();
        backdropImg.color = new Color(0.075f, 0.055f, 0.035f, 0.72f);
        backdropImg.raycastTarget = true;

        // Ana Parşömen Rulosu (%100 opak parşömen kağıdı + duyarlı boyutlandırma)
        GameObject sheet = CreatePanel("ParchmentSheet", modalRt, ParchmentProceduralArt.ParchmentScrollSheet,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 760f), raycastTarget: true);
        _sheetRect = sheet.GetComponent<RectTransform>();

        // Çakışmasız Üst Araç Çubuğu (HorizontalLayoutGroup)
        var headerGo = new GameObject("HeaderBar");
        headerGo.transform.SetParent(_sheetRect, false);
        _headerBarRect = headerGo.AddComponent<RectTransform>();
        _headerBarRect.anchorMin = new Vector2(0f, 1f);
        _headerBarRect.anchorMax = new Vector2(1f, 1f);
        _headerBarRect.offsetMin = new Vector2(22f, -54f);
        _headerBarRect.offsetMax = new Vector2(-22f, -10f);

        var headerLayout = headerGo.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 5f;
        headerLayout.childAlignment = TextAnchor.MiddleRight;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = false;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        TextMeshProUGUI titleTmp = CreateTmp("ChartTitle", _headerBarRect, 19f, FontStyles.Bold,
            new Color(0.24f, 0.14f, 0.07f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: false);
        titleTmp.rectTransform.sizeDelta = new Vector2(180f, 36f);
        titleTmp.text = "Deniz Haritası";
        var titleLe = titleTmp.gameObject.AddComponent<LayoutElement>();
        titleLe.minWidth = 100f;
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 36f;

        CreateToolbarButton("BtnToggleMode", _headerBarRect, 138f, 32f,
            "Görünüm: Stratejik", out _modalModeButtonText, () =>
            {
                if (!_modalSemi3DMode && Plugin.Settings != null && !Plugin.Settings.Cached.EnableSemi3DRelief)
                {
                    SeaChartBridge.PushToast(
                        categoryTag: "YARI-3D KAPALI",
                        title: "Yarı-3D Kabartma Katmanı Kapalı",
                        body: "Sağ paneldeki [Yarı-3D] anahtarını açarak canlı yarı-3D görünümü etkinleştirebilirsin.",
                        accentHex: "#E2B45A",
                        iconKind: 4,
                        durationSeconds: 3.8f,
                        coalesceKey: "seachart-3d-disabled");
                    return;
                }

                _modalSemi3DMode = !_modalSemi3DMode;
                _modalZoomMeters = MapViewportMath.SwitchModeZoom(_modalZoomMeters, _modalSemi3DMode);
                if (_modalSemi3DMode)
                {
                    _forceModalRenderNextFrame = true;
                }
            }, fontSize: 10.6f);
        ConfigureToolbarAutoSize(_modalModeButtonText);

        CreateToolbarButton("BtnMinimapMode", _headerBarRect, 148f, 32f,
            "Minimap: Stratejik", out _headerMinimapModeBtnText, () =>
            {
                MinimapDisplayMode cur = Plugin.Settings?.Cached.MinimapMode ?? MinimapDisplayMode.Strategic;
                bool effectiveSemi3D = cur == MinimapDisplayMode.Semi3D && (Plugin.Settings?.Cached.EnableSemi3DRelief ?? true);
                SetMinimapDisplayMode(effectiveSemi3D ? MinimapDisplayMode.Strategic : MinimapDisplayMode.Semi3D);
            }, fontSize: 10.6f);
        ConfigureToolbarAutoSize(_headerMinimapModeBtnText);

        CreateToolbarButton("BtnZoomOut", _headerBarRect, 28f, 32f, "-", out _, () =>
        {
            _modalZoomMeters = MapViewportMath.ApplyZoomStep(_modalZoomMeters, -1f, _modalSemi3DMode);
            if (_modalSemi3DMode) _forceModalRenderNextFrame = true;
        }, fontSize: 15f);

        CreateToolbarButton("BtnZoomIn", _headerBarRect, 28f, 32f, "+", out _, () =>
        {
            _modalZoomMeters = MapViewportMath.ApplyZoomStep(_modalZoomMeters, 1f, _modalSemi3DMode);
            if (_modalSemi3DMode) _forceModalRenderNextFrame = true;
        }, fontSize: 15f);

        CreateToolbarButton("BtnCenterPlayer", _headerBarRect, 102f, 32f,
            "Oyuncuya Odaklan", out TextMeshProUGUI centerPlayerLbl, () =>
            {
                Network_Player? local = ResolveLocalPlayer();
                if (local != null)
                {
                    Vector3 p = local.transform.position;
                    SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(p.x, p.z, out _panOffsetAbsX, out _panOffsetAbsZ);
                    if (_modalSemi3DMode) _forceModalRenderNextFrame = true;
                }
            }, fontSize: 10.4f);
        ConfigureToolbarAutoSize(centerPlayerLbl);

        CreateToolbarButton("BtnCenterRaft", _headerBarRect, 86f, 32f,
            "Sala Odaklan", out TextMeshProUGUI centerRaftLbl, () =>
            {
                Vector3 c = _footprintScanner.GetCachedRaftCenterOrTransform();
                SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(c.x, c.z, out _panOffsetAbsX, out _panOffsetAbsZ);
                if (_modalSemi3DMode) _forceModalRenderNextFrame = true;
            }, fontSize: 10.4f);
        ConfigureToolbarAutoSize(centerRaftLbl);

        Button closeBtn = CreateToolbarButton("BtnCloseMap", _headerBarRect, 82f, 32f,
            "Kapat [M]", out TextMeshProUGUI closeLbl, () => SetModalOpen(false), fontSize: 10.6f);
        ConfigureToolbarAutoSize(closeLbl);
        if (closeBtn.targetGraphic is Image closeImg && ParchmentProceduralArt.TerracottaButtonSprite != null)
        {
            closeImg.sprite = ParchmentProceduralArt.TerracottaButtonSprite;
        }

        // Sol Harita Görünüm Penceresi
        GameObject mapFrame = CreatePanel("MapViewportFrame", _sheetRect, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycastTarget: true);
        var vpFrameRt = mapFrame.GetComponent<RectTransform>();
        vpFrameRt.offsetMin = new Vector2(22f, 44f);
        vpFrameRt.offsetMax = new Vector2(-364f, -60f);

        var viewportGo = new GameObject("MapViewport");
        viewportGo.transform.SetParent(vpFrameRt, false);
        _modalMapViewportRect = viewportGo.AddComponent<RectTransform>();
        SetStretch(_modalMapViewportRect, 6f, 6f, 6f, 6f);

        // %100 opak kartografik deniz zemini ve harita tıklama hedefi
        var vpMaskImg = viewportGo.AddComponent<Image>();
        vpMaskImg.sprite = ParchmentProceduralArt.CartographicSeaBackdropSprite;
        vpMaskImg.type = Image.Type.Sliced;
        vpMaskImg.color = Color.white;
        vpMaskImg.raycastTarget = true;
        viewportGo.AddComponent<Mask>().showMaskGraphic = true;

        // Katman A: Yarı-3D Canlı İzometrik Yakın Plan
        _modalReliefLayerGo = new GameObject("ModalSemi3DLayer");
        _modalReliefLayerGo.transform.SetParent(_modalMapViewportRect, false);
        SetStretch(_modalReliefLayerGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        _modalReliefImage = _modalReliefLayerGo.AddComponent<RawImage>();
        _modalReliefImage.color = Color.white;
        _modalReliefImage.raycastTarget = false;

        var semi3DGridGo = new GameObject("Semi3DGridOverlay");
        semi3DGridGo.transform.SetParent(_modalReliefLayerGo.transform, false);
        SetStretch(semi3DGridGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        var semi3DGridImg = semi3DGridGo.AddComponent<Image>();
        semi3DGridImg.sprite = ParchmentProceduralArt.CartographicGridOverlaySprite;
        semi3DGridImg.type = Image.Type.Sliced;
        semi3DGridImg.color = Color.white;
        semi3DGridImg.raycastTarget = false;
        _modalReliefLayerGo.SetActive(false);

        // Katman B: Stratejik Keşif Haritası (Keşif Sisi + Filigran + Sürekli Seyir İzi + 2.5D Sal)
        _modalStrategicLayerGo = new GameObject("ModalStrategicLayer");
        _modalStrategicLayerGo.transform.SetParent(_modalMapViewportRect, false);
        SetStretch(_modalStrategicLayerGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);

        var fogGo = new GameObject("FogOfWarOverlay");
        fogGo.transform.SetParent(_modalStrategicLayerGo.transform, false);
        var fogRt = fogGo.AddComponent<RectTransform>();
        fogRt.anchorMin = new Vector2(0.5f, 0.5f);
        fogRt.anchorMax = new Vector2(0.5f, 0.5f);
        fogRt.pivot = new Vector2(0.5f, 0.5f);
        _fogOverlayImage = fogGo.AddComponent<RawImage>();
        _fogOverlayImage.color = Color.white;
        _fogOverlayImage.raycastTarget = false;

        var wmGo = new GameObject("CompassRoseWatermark");
        wmGo.transform.SetParent(_modalStrategicLayerGo.transform, false);
        var wmRt = wmGo.AddComponent<RectTransform>();
        wmRt.anchorMin = new Vector2(1f, 0f);
        wmRt.anchorMax = new Vector2(1f, 0f);
        wmRt.pivot = new Vector2(1f, 0f);
        wmRt.anchoredPosition = new Vector2(-18f, 18f);
        wmRt.sizeDelta = new Vector2(118f, 118f);
        _modalWatermarkImage = wmGo.AddComponent<Image>();
        _modalWatermarkImage.sprite = ParchmentProceduralArt.CompassRoseWatermark;
        _modalWatermarkImage.raycastTarget = false;

        for (int i = 0; i < MaxTrailSegments; i++)
        {
            var tr = new GameObject($"Trail_{i}");
            tr.transform.SetParent(_modalStrategicLayerGo.transform, false);
            var rt = tr.AddComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(8f, 2.6f);
            var img = tr.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.SolidPixelSprite;
            img.color = new Color(0.96f, 0.84f, 0.56f, 0.88f);
            img.raycastTarget = false;
            tr.SetActive(false);
            _trailSegments[i] = rt;
        }

        for (int i = 0; i < MaxDeckDotWidgets; i++)
        {
            var dg = new GameObject($"DeckCell_{i}");
            dg.transform.SetParent(_modalStrategicLayerGo.transform, false);
            dg.AddComponent<RectTransform>();
            var img = dg.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.SolidPixelSprite;
            img.raycastTarget = false;
            dg.SetActive(false);
            _deckDots[i] = img;
        }

        // Ortak İşaretçiler & Oyuncu Oku
        var markersLayer = new GameObject("ModalMarkers");
        markersLayer.transform.SetParent(_modalMapViewportRect, false);
        SetStretch(markersLayer.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        for (int i = 0; i < MaxOverlayMarkers; i++)
        {
            _modalMarkers[i] = CreateMarkerDot(markersLayer.transform, 20f, 11.2f);
        }

        var playerGo = new GameObject("ModalPlayerArrow");
        playerGo.transform.SetParent(markersLayer.transform, false);
        _modalPlayerArrowRect = playerGo.AddComponent<RectTransform>();
        _modalPlayerArrowRect.sizeDelta = new Vector2(20f, 20f);
        var playerImg = playerGo.AddComponent<Image>();
        playerImg.sprite = ParchmentProceduralArt.PlayerArrowSprite;
        playerImg.color = new Color(0.95f, 0.30f, 0.22f, 1f);
        playerImg.raycastTarget = false;

        // Alt Koordinat & Kontrol Çubuğu
        _modalYawPitchText = CreateTmp("ControlsHint", _sheetRect, 11.5f, FontStyles.Normal,
            new Color(0.24f, 0.15f, 0.08f, 0.98f), TextAlignmentOptions.MidlineLeft, useUnderlay: false);
        _modalYawPitchText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _modalYawPitchText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _modalYawPitchText.rectTransform.offsetMin = new Vector2(24f, 10f);
        _modalYawPitchText.rectTransform.offsetMax = new Vector2(-560f, 38f);

        _modalCursorCoordText = CreateTmp("CursorCoords", _sheetRect, 12f, FontStyles.Bold,
            new Color(0.24f, 0.14f, 0.07f, 1f), TextAlignmentOptions.MidlineRight, useUnderlay: false);
        _modalCursorCoordText.rectTransform.anchorMin = new Vector2(1f, 0f);
        _modalCursorCoordText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _modalCursorCoordText.rectTransform.offsetMin = new Vector2(-556f, 10f);
        _modalCursorCoordText.rectTransform.offsetMax = new Vector2(-366f, 38f);

        // Sağ Yan Panel (Telemetri, Pin Oluşturucu ve Kaydırılabilir Pin Listesi)
        GameObject sidePanel = CreatePanel("SidePanel", _sheetRect, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero, raycastTarget: true);
        _sidePanelRect = sidePanel.GetComponent<RectTransform>();
        _sidePanelRect.offsetMin = new Vector2(-348f, 22f);
        _sidePanelRect.offsetMax = new Vector2(-22f, -60f);

        _modalRaftStatsText = CreateTmp("RaftStats", _sidePanelRect, 12f, FontStyles.Normal,
            new Color(0.96f, 0.92f, 0.84f, 0.98f), TextAlignmentOptions.TopLeft, useUnderlay: true, wordWrap: true);
        _modalRaftStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _modalRaftStatsText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _modalRaftStatsText.rectTransform.offsetMin = new Vector2(14f, -86f);
        _modalRaftStatsText.rectTransform.offsetMax = new Vector2(-14f, -12f);

        BuildMinimapModeSwitcher(_sidePanelRect);
        BuildLayerToggleStrip(_sidePanelRect);
        BuildPinCreatorControls(_sidePanelRect);
        BuildPinListRows(_sidePanelRect);

        ApplyResponsiveSheetLayout();
        _modalRoot.SetActive(false);
    }

    private static void ConfigureToolbarAutoSize(TextMeshProUGUI? lbl)
    {
        if (lbl == null)
        {
            return;
        }

        lbl.enableAutoSizing = true;
        lbl.fontSizeMin = 8.8f;
        lbl.fontSizeMax = 11.2f;
    }

    private void BuildMinimapModeSwitcher(RectTransform sideRt)
    {
        TextMeshProUGUI lbl = CreateTmp("MiniMapModeLbl", sideRt, 10.6f, FontStyles.Bold,
            new Color(0.98f, 0.84f, 0.48f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: true);
        lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
        lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
        lbl.rectTransform.pivot = new Vector2(0f, 1f);
        lbl.rectTransform.anchoredPosition = new Vector2(12f, -88f);
        lbl.rectTransform.sizeDelta = new Vector2(82f, 24f);
        lbl.text = "Mini Harita:";

        Button stratBtn = CreateUiButton(
            "BtnSideMinimapStrategic",
            sideRt,
            new Vector2(0f, 1f),
            new Vector2(98f, -88f),
            new Vector2(104f, 24f),
            "Stratejik",
            out _sideMinimapStrategicLabel,
            () => SetMinimapDisplayMode(MinimapDisplayMode.Strategic),
            pivot: new Vector2(0f, 1f),
            fontSize: 10.2f);
        _sideMinimapStrategicBg = stratBtn.targetGraphic as Image;

        Button semiBtn = CreateUiButton(
            "BtnSideMinimapSemi3D",
            sideRt,
            new Vector2(0f, 1f),
            new Vector2(206f, -88f),
            new Vector2(108f, 24f),
            "Yarı-3D",
            out _sideMinimapSemi3DLabel,
            () => SetMinimapDisplayMode(MinimapDisplayMode.Semi3D),
            pivot: new Vector2(0f, 1f),
            fontSize: 10.2f);
        _sideMinimapSemi3DBg = semiBtn.targetGraphic as Image;

        RefreshMinimapModeVisuals();
    }

    private void SetMinimapDisplayMode(MinimapDisplayMode mode)
    {
        SeaChartConfig? cfg = Plugin.Settings;
        if (cfg == null)
        {
            return;
        }

        cfg.MinimapDisplayModeEntry.Value = mode;
        if (mode == MinimapDisplayMode.Semi3D && !cfg.EnableSemi3DRelief.Value)
        {
            cfg.EnableSemi3DRelief.Value = true;
        }

        cfg.RefreshCache();
        _semi3DDirector.Reset();
        _forceMinimapRenderNextFrame = true;
        _hasZoomPillCache = false;
        RefreshMinimapModeVisuals();
        RefreshLayerToggleVisuals();
        ComponentManager<SoundManager>.Value?.PlayUI_Click();
    }

    private void RefreshMinimapModeVisuals()
    {
        SeaChartConfig? cfgObj = Plugin.Settings;
        if (cfgObj == null)
        {
            return;
        }

        CachedSeaChartSettings cfg = cfgObj.Cached;
        bool isSemi3D = cfg.MinimapMode == MinimapDisplayMode.Semi3D && cfg.EnableSemi3DRelief;

        if (_headerMinimapModeBtnText != null)
        {
            _headerMinimapModeBtnText.text = isSemi3D ? "Minimap: Yarı-3D" : "Minimap: Stratejik";
        }

        Color activeBg = new(1.00f, 0.88f, 0.56f, 1.0f);
        Color inactiveBg = new(0.54f, 0.46f, 0.38f, 0.80f);
        Color activeTxt = new(1.00f, 0.98f, 0.90f, 1.0f);
        Color inactiveTxt = new(0.80f, 0.75f, 0.66f, 0.82f);

        if (_sideMinimapStrategicBg != null) _sideMinimapStrategicBg.color = !isSemi3D ? activeBg : inactiveBg;
        if (_sideMinimapStrategicLabel != null) _sideMinimapStrategicLabel.color = !isSemi3D ? activeTxt : inactiveTxt;
        if (_sideMinimapSemi3DBg != null) _sideMinimapSemi3DBg.color = isSemi3D ? activeBg : inactiveBg;
        if (_sideMinimapSemi3DLabel != null) _sideMinimapSemi3DLabel.color = isSemi3D ? activeTxt : inactiveTxt;
    }

    private void BuildLayerToggleStrip(RectTransform sideRt)
    {
        const float btnW = 99f;
        const float btnH = 24f;
        const float gapX = 4f;
        const float gapY = 4f;
        const float startX = 10.5f;

        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            int col = i % 3;
            int row = i / 3;
            float x = startX + (col * (btnW + gapX));
            float y = -118f - (row * (btnH + gapY));

            Button btn = CreateUiButton(
                $"LayerToggle_{i}",
                sideRt,
                new Vector2(0f, 1f),
                new Vector2(x, y),
                new Vector2(btnW, btnH),
                LayerToggleNames[i],
                out TextMeshProUGUI lbl,
                () => ToggleLayerSetting(idx),
                pivot: new Vector2(0f, 1f),
                fontSize: 9.8f);

            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 8.2f;
            lbl.fontSizeMax = 10.0f;

            _layerToggleBgs[i] = btn.targetGraphic as Image;
            _layerToggleLabels[i] = lbl;
        }

        RefreshLayerToggleVisuals();
    }

    private void ToggleLayerSetting(int index)
    {
        SeaChartConfig? cfg = Plugin.Settings;
        if (cfg == null)
        {
            return;
        }

        switch (index)
        {
            case 0:
                cfg.EnableSemi3DRelief.Value = !cfg.EnableSemi3DRelief.Value;
                if (!cfg.EnableSemi3DRelief.Value)
                {
                    _modalSemi3DMode = false;
                }
                break;
            case 1:
                cfg.EnableWaterRender.Value = !cfg.EnableWaterRender.Value;
                break;
            case 2:
                cfg.EnableDetailModels.Value = !cfg.EnableDetailModels.Value;
                break;
            case 3:
                cfg.EnableOceanGridAndFov.Value = !cfg.EnableOceanGridAndFov.Value;
                break;
            case 4:
                cfg.EnableWindAndDriftArrows.Value = !cfg.EnableWindAndDriftArrows.Value;
                break;
            case 5:
                cfg.EnableTelemetryPill.Value = !cfg.EnableTelemetryPill.Value;
                break;
        }

        cfg.RefreshCache();
        _forceMinimapRenderNextFrame = true;
        _forceModalRenderNextFrame = true;
        _hasZoomPillCache = false;
        RefreshLayerToggleVisuals();
        RefreshMinimapModeVisuals();
    }

    private void RefreshLayerToggleVisuals()
    {
        SeaChartConfig? cfgObj = Plugin.Settings;
        if (cfgObj == null)
        {
            return;
        }

        CachedSeaChartSettings cfg = cfgObj.Cached;
        bool[] states =
        {
            cfg.EnableSemi3DRelief,
            cfg.EnableWaterRender,
            cfg.EnableDetailModels,
            cfg.EnableOceanGridAndFov,
            cfg.EnableWindAndDriftArrows,
            cfg.EnableTelemetryPill,
        };
        for (int i = 0; i < 6; i++)
        {
            bool on = states[i];
            if (_layerToggleBgs[i] != null)
            {
                _layerToggleBgs[i]!.color = on
                    ? new Color(1.00f, 0.88f, 0.56f, 1.0f)
                    : new Color(0.54f, 0.46f, 0.38f, 0.80f);
            }

            if (_layerToggleLabels[i] != null)
            {
                _layerToggleLabels[i]!.text = on ? LayerToggleOnTexts[i] : LayerToggleOffTexts[i];
                _layerToggleLabels[i]!.color = on
                    ? new Color(1.00f, 0.98f, 0.90f, 1.0f)
                    : new Color(0.80f, 0.75f, 0.66f, 0.82f);
            }
        }
    }

    private void BuildPinCreatorControls(RectTransform sideRt)
    {
        TextMeshProUGUI hdr = CreateTmp("NewPinHdr", sideRt, 12.2f, FontStyles.Bold,
            new Color(0.98f, 0.84f, 0.48f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: true);
        hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
        hdr.rectTransform.offsetMin = new Vector2(14f, -200f);
        hdr.rectTransform.offsetMax = new Vector2(-14f, -176f);
        hdr.text = "Yeni İşaret (Sol Tıkla)";

        var inputBg = CreatePanel("PinNameBox", sideRt, ParchmentProceduralArt.WoodWellSprite,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(-28f, 30f), raycastTarget: true);
        var textGo = new GameObject("InputText");
        textGo.transform.SetParent(inputBg.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        SetStretch(textRt, 8f, 8f, 2f, 2f);
        var inputText = textGo.AddComponent<TextMeshProUGUI>();
        if (_font != null) inputText.font = _font;
        inputText.fontSize = 12.2f;
        inputText.color = new Color(0.98f, 0.96f, 0.91f, 1f);
        inputText.raycastTarget = false;

        var phGo = new GameObject("Placeholder");
        phGo.transform.SetParent(inputBg.transform, false);
        SetStretch(phGo.AddComponent<RectTransform>(), 8f, 8f, 2f, 2f);
        var phText = phGo.AddComponent<TextMeshProUGUI>();
        if (_font != null) phText.font = _font;
        phText.fontSize = 12f;
        phText.color = new Color(0.84f, 0.77f, 0.64f, 0.70f);
        phText.text = "İşaret adı (isteğe bağlı)...";
        phText.raycastTarget = false;

        _pinNameInput = inputBg.AddComponent<TMP_InputField>();
        _pinNameInput.textViewport = textRt;
        _pinNameInput.textComponent = inputText;
        _pinNameInput.placeholder = phText;
        _pinNameInput.characterLimit = 24;

        // 6 Renk seçici + 6 İkon seçici
        for (int i = 0; i < 6; i++)
        {
            int colorIdx = i;
            PinPaletteColor pal = WaypointRegistry.Palette[i];
            var btnGo = new GameObject($"ColorBtn_{i}");
            btnGo.transform.SetParent(sideRt, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16f + (i * 48f), -242f);
            rt.sizeDelta = new Vector2(36f, 24f);
            var img = btnGo.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.ColorSwatchSprite ?? ParchmentProceduralArt.WoodButtonSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color32(pal.R, pal.G, pal.B, 255);
            img.raycastTarget = true;
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock swatchCb = btn.colors;
            swatchCb.normalColor = Color.white;
            swatchCb.highlightedColor = new Color(1.10f, 1.08f, 1.04f, 1f);
            swatchCb.pressedColor = new Color(0.85f, 0.80f, 0.74f, 1f);
            swatchCb.selectedColor = Color.white;
            swatchCb.fadeDuration = 0.08f;
            btn.colors = swatchCb;
            btn.onClick.AddListener(() => { _selectedPinColor = (byte)colorIdx; RefreshSelectionBorders(); });
            _colorSwatchBorders[i] = img;

            int iconIdx = i;
            var iconGo = new GameObject($"IconBtn_{i}");
            iconGo.transform.SetParent(sideRt, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 1f);
            irt.anchorMax = new Vector2(0f, 1f);
            irt.pivot = new Vector2(0f, 1f);
            irt.anchoredPosition = new Vector2(16f + (i * 48f), -274f);
            irt.sizeDelta = new Vector2(36f, 28f);
            var ibg = iconGo.AddComponent<Image>();
            ibg.sprite = ParchmentProceduralArt.WoodButtonSprite;
            ibg.type = Image.Type.Sliced;
            ibg.raycastTarget = true;
            _iconChoiceBorders[i] = ibg;

            var glyphGo = new GameObject("Glyph");
            glyphGo.transform.SetParent(irt, false);
            SetStretch(glyphGo.AddComponent<RectTransform>(), 5f, 5f, 4f, 4f);
            var gImg = glyphGo.AddComponent<Image>();
            gImg.sprite = ParchmentProceduralArt.PinSprites[i];
            gImg.preserveAspect = true;
            gImg.color = new Color(0.98f, 0.95f, 0.88f, 0.98f);
            gImg.raycastTarget = false;

            var ibtn = iconGo.AddComponent<Button>();
            ibtn.targetGraphic = ibg;
            ColorBlock iconCb = ibtn.colors;
            iconCb.normalColor = Color.white;
            iconCb.highlightedColor = new Color(1.12f, 1.07f, 0.96f, 1f);
            iconCb.pressedColor = new Color(0.84f, 0.77f, 0.66f, 1f);
            iconCb.selectedColor = Color.white;
            iconCb.fadeDuration = 0.08f;
            ibtn.colors = iconCb;
            ibtn.onClick.AddListener(() => { _selectedPinIcon = (PinIconKind)iconIdx; RefreshSelectionBorders(); });
        }

        RefreshSelectionBorders();
    }

    private void RefreshSelectionBorders()
    {
        for (int i = 0; i < 6; i++)
        {
            if (_colorSwatchBorders[i] != null)
            {
                _colorSwatchBorders[i]!.rectTransform.sizeDelta = i == _selectedPinColor ? new Vector2(40f, 26f) : new Vector2(34f, 22f);
            }

            if (_iconChoiceBorders[i] != null)
            {
                _iconChoiceBorders[i]!.color = i == (int)_selectedPinIcon
                    ? new Color(1.0f, 0.85f, 0.45f, 1f)
                    : new Color(0.65f, 0.58f, 0.48f, 0.85f);
            }
        }
    }

    private void BuildPinListRows(RectTransform sideRt)
    {
        var scrollGo = new GameObject("PinListViewport");
        scrollGo.transform.SetParent(sideRt, false);
        var scrollRt = scrollGo.AddComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.offsetMin = new Vector2(10f, 10f);
        scrollRt.offsetMax = new Vector2(-10f, -312f);
        var scrollImg = scrollGo.AddComponent<Image>();
        scrollImg.color = new Color(0.06f, 0.04f, 0.02f, 0.25f);
        scrollImg.raycastTarget = true;
        scrollGo.AddComponent<Mask>().showMaskGraphic = true;

        var contentGo = new GameObject("PinListContent");
        contentGo.transform.SetParent(scrollRt, false);
        _pinListContentRect = contentGo.AddComponent<RectTransform>();
        _pinListContentRect.anchorMin = new Vector2(0f, 1f);
        _pinListContentRect.anchorMax = new Vector2(1f, 1f);
        _pinListContentRect.pivot = new Vector2(0.5f, 1f);
        _pinListContentRect.anchoredPosition = Vector2.zero;
        _pinListContentRect.sizeDelta = new Vector2(0f, 36f);

        var scrollRect = scrollGo.AddComponent<ScrollRect>();
        scrollRect.viewport = scrollRt;
        scrollRect.content = _pinListContentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 26f;

        for (int i = 0; i < PinRowPoolCount; i++)
        {
            GameObject rowGo = CreatePanel($"PinRow_{i}", _pinListContentRect, ParchmentProceduralArt.WoodWellSprite,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -(i * 36f)), new Vector2(-4f, 32f), raycastTarget: true);
            Image rowImg = rowGo.GetComponent<Image>();

            var dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(rowGo.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(14f, 0f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            var dotImg = dotGo.AddComponent<Image>();
            dotImg.sprite = ParchmentProceduralArt.CircleMarkerSprite;
            dotImg.raycastTarget = false;

            TextMeshProUGUI titleTmp = CreateTmp("PinTitle", rowGo.transform, 11.2f, FontStyles.Bold,
                new Color(0.98f, 0.96f, 0.91f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: true);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            titleTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTmp.rectTransform.offsetMin = new Vector2(26f, 0f);
            titleTmp.rectTransform.offsetMax = new Vector2(-156f, 0f);

            TextMeshProUGUI distTmp = CreateTmp("PinDist", rowGo.transform, 10.6f, FontStyles.Normal,
                new Color(0.88f, 0.84f, 0.72f, 0.95f), TextAlignmentOptions.MidlineRight, useUnderlay: true);
            distTmp.rectTransform.anchorMin = new Vector2(1f, 0f);
            distTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            distTmp.rectTransform.offsetMin = new Vector2(-154f, 0f);
            distTmp.rectTransform.offsetMax = new Vector2(-108f, 0f);

            int capturedIdx = i;
            Button focusBtn = rowGo.AddComponent<Button>();
            focusBtn.targetGraphic = rowImg;
            focusBtn.onClick.AddListener(() =>
            {
                int pinId = _pinRows[capturedIdx].BoundPinId;
                IReadOnlyList<SeaChartPin> pins = SeaChartWorldStore.ActiveState.Waypoints.Pins;
                for (int k = 0; k < pins.Count; k++)
                {
                    if (pins[k].Id == pinId)
                    {
                        _panOffsetAbsX = pins[k].AbsX;
                        _panOffsetAbsZ = pins[k].AbsZ;
                        if (_modalSemi3DMode) _forceModalRenderNextFrame = true;
                        break;
                    }
                }
            });

            Button compBtn = CreateUiButton("CompassBtn", rowGo.transform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(70f, 22f),
                CompassPinOnText, out TextMeshProUGUI compLbl, () =>
                {
                    int pinId = _pinRows[capturedIdx].BoundPinId;
                    if (pinId > 0)
                    {
                        SeaChartWorldStore.ActiveState.Waypoints.ToggleCompassVisibility(pinId);
                        RefreshPinListRows(SeaChartWorldStore.ActiveState);
                        SeaChartWorldStore.SaveCurrentWorld();
                        SeaChartBridge.SyncAllPinsToCompass(SeaChartWorldStore.ActiveState);
                    }
                }, pivot: new Vector2(1f, 0.5f), fontSize: 9.4f);

            Button delBtn = CreateUiButton("DelBtn", rowGo.transform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(24f, 22f),
                "X", out _, () =>
                {
                    int pinId = _pinRows[capturedIdx].BoundPinId;
                    if (pinId > 0 && SeaChartWorldStore.ActiveState.Waypoints.RemoveById(pinId))
                    {
                        RefreshPinListRows(SeaChartWorldStore.ActiveState);
                        SeaChartWorldStore.SaveCurrentWorld();
                        SeaChartBridge.SyncAllPinsToCompass(SeaChartWorldStore.ActiveState);
                        SeaChartPatches.BroadcastSyncMessage(new SeaChartSyncMessage { Kind = SeaChartSyncKind.PinDelete, PinId = pinId });
                    }
                }, pivot: new Vector2(1f, 0.5f), fontSize: 10.5f);
            if (delBtn.targetGraphic is Image delImg && ParchmentProceduralArt.TerracottaButtonSprite != null)
            {
                delImg.sprite = ParchmentProceduralArt.TerracottaButtonSprite;
            }

            rowGo.SetActive(false);
            _pinRows[i] = new PinListRowSlot
            {
                Root = rowGo,
                ColorDot = dotImg,
                Title = titleTmp,
                Distance = distTmp,
                FocusButton = focusBtn,
                CompassToggleButton = compBtn,
                CompassToggleText = compLbl,
                DeleteButton = delBtn,
            };
        }
    }

    private MarkerDotSlot CreateMarkerDot(Transform parent, float iconSize, float fontSize)
    {
        var go = new GameObject("MapMarker");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(iconSize, iconSize);
        var img = go.AddComponent<Image>();
        img.sprite = ParchmentProceduralArt.PinSprites[0];
        img.preserveAspect = true;
        img.raycastTarget = false;

        TextMeshProUGUI lbl = CreateTmp("Lbl", rt, fontSize, FontStyles.Bold, new Color(0.98f, 0.96f, 0.91f, 1f), TextAlignmentOptions.Top, useUnderlay: true);
        lbl.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        lbl.rectTransform.pivot = new Vector2(0.5f, 1f);
        lbl.rectTransform.anchoredPosition = new Vector2(0f, -2f);
        lbl.rectTransform.sizeDelta = new Vector2(120f, 16f);

        go.SetActive(false);
        return new MarkerDotSlot { Root = go, Rect = rt, Icon = img, Label = lbl };
    }

    private Button CreateToolbarButton(
        string name,
        Transform parent,
        float width,
        float height,
        string label,
        out TextMeshProUGUI labelTmp,
        UnityEngine.Events.UnityAction onClick,
        float fontSize = 11.4f)
    {
        Button btn = CreateUiButton(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height),
            label, out labelTmp, onClick, fontSize: fontSize);
        var le = btn.gameObject.AddComponent<LayoutElement>();
        le.minWidth = width;
        le.preferredWidth = width;
        le.preferredHeight = height;
        le.flexibleWidth = 0f;
        return btn;
    }

    private Button CreateUiButton(
        string name,
        Transform parent,
        Vector2 anchor,
        Vector2 pos,
        Vector2 size,
        string label,
        out TextMeshProUGUI labelTmp,
        UnityEngine.Events.UnityAction onClick,
        Vector2? pivot = null,
        float fontSize = 11.8f)
    {
        GameObject go = CreatePanel(name, parent, ParchmentProceduralArt.WoodButtonSprite,
            anchor, anchor, pivot ?? anchor, pos, size, raycastTarget: true);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = go.GetComponent<Image>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.07f, 0.96f, 1f);
        cb.pressedColor = new Color(0.84f, 0.77f, 0.66f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.55f, 0.50f, 0.44f, 0.45f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        labelTmp = CreateTmp("Label", go.transform, fontSize, FontStyles.Bold,
            new Color(0.98f, 0.96f, 0.91f, 1f), TextAlignmentOptions.Center, useUnderlay: true);
        labelTmp.text = label;
        SetStretch(labelTmp.rectTransform, 4f, 4f, 1f, 1f);
        return btn;
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Sprite? sprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 pos,
        Vector2 size,
        bool raycastTarget = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        img.raycastTarget = raycastTarget;
        return go;
    }

    private TextMeshProUGUI CreateTmp(
        string name,
        Transform parent,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions align,
        bool useUnderlay,
        bool wordWrap = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) tmp.font = _font;
        if (useUnderlay && _underlayMat != null) tmp.fontSharedMaterial = _underlayMat;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = wordWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        tmp.extraPadding = true;
        return tmp;
    }

    private static void SetStretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private void RefreshDiscoveredIslandsThrottled(SeaChartWorldState state, float now)
    {
        if (now < _nextIslandScanTime || state.Coordinates.IsInsideChunkDelayedShiftWindow(now))
        {
            return;
        }

        _nextIslandScanTime = now + 1.50f;
        _discoveredIslands.Clear();

        try
        {
            ChunkManager? cm = ComponentManager<ChunkManager>.Value;
            if (cm == null)
            {
                return;
            }

            Dictionary<ChunkPointType, List<ChunkPoint>>? map = ChunkPointsRef(cm);
            if (map == null || map.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<ChunkPointType, List<ChunkPoint>> kv in map)
            {
                if (!IsChartableLandmarkType(kv.Key) || kv.Value == null)
                {
                    continue;
                }

                List<ChunkPoint> list = kv.Value;
                for (int i = 0; i < list.Count; i++)
                {
                    ChunkPoint cp = list[i];
                    if (cp == null || cp.IsCorrupt)
                    {
                        continue;
                    }

                    state.Coordinates.UnityToAbsolute(cp.worldPosition.x, cp.worldPosition.z, out double absX, out double absZ);
                    if (!IsIslandAreaRevealed(state.Fog, absX, absZ))
                    {
                        continue;
                    }

                    _discoveredIslands.Add(new DiscoveredChunkIsland
                    {
                        AbsX = absX,
                        AbsZ = absZ,
                        PointType = kv.Key,
                        Label = ResolveIslandLabel(kv.Key),
                    });

                    if (_discoveredIslands.Count >= 32)
                    {
                        return;
                    }
                }
            }
        }
        catch
        {
            // Yoksay
        }
    }

    private static bool IsIslandAreaRevealed(FogOfWarGrid fog, double absX, double absZ)
    {
        return fog.IsRevealed(absX, absZ) ||
               fog.IsRevealed(absX + 100.0, absZ) ||
               fog.IsRevealed(absX - 100.0, absZ) ||
               fog.IsRevealed(absX, absZ + 100.0) ||
               fog.IsRevealed(absX, absZ - 100.0);
    }

    private static bool IsChartableLandmarkType(ChunkPointType type)
    {
        int t = (int)type;
        return t >= 1 && t <= 14;
    }

    private void RefreshSkyTimeThrottled(float now, bool force = false)
    {
        if (!force && now < _nextSkySampleTime)
        {
            return;
        }

        _nextSkySampleTime = now + 0.50f;
        try
        {
            AzureSkyController? sky = ComponentManager<AzureSkyController>.Value;
            if (sky == null || sky.timeOfDay == null)
            {
                return;
            }

            Vector2 hm = sky.timeOfDay.GetTime();
            _cachedHourOfDay = SeaChartAtmosphereMath.WrapHour24(hm.x + (hm.y / 60f));
            _cachedClockHour = (((int)hm.x % 24) + 24) % 24;
            _cachedClockMinute = Math.Clamp((int)hm.y, 0, 59);
            _hasSkyTime = true;
        }
        catch
        {
            // Gökyüzü denetleyicisi sahnede henüz hazır değilse son değeri koru
        }
    }

    private void RefreshActiveReceiverBlipsThrottled(SeaChartWorldState state, Vector3 playerPos, float now, bool force = false)
    {
        if (state.Coordinates.IsInsideChunkDelayedShiftWindow(now))
        {
            return;
        }

        if (!force && now < _nextRadarScanTime)
        {
            return;
        }

        _nextRadarScanTime = now + 1.00f;
        _cachedRadarBlipCount = 0;
        _hasNearestActiveRadar = false;
        _nearestRadarMeters = 0;

        try
        {
            List<Reciever>? all = Reciever.AllRecievers;
            if (all == null || all.Count == 0)
            {
                return;
            }

            float bestDistSq = float.MaxValue;
            for (int r = 0; r < all.Count; r++)
            {
                Reciever? rec = all[r];
                if (rec == null ||
                    !rec.hasSignal ||
                    !rec.HasCorrectAltitude ||
                    rec.battery == null ||
                    !rec.battery.On ||
                    !rec.battery.CanGiveElectricity)
                {
                    continue;
                }

                List<Reciever_Dot>? dots = rec.GetRecieverRadarDots();
                if (dots == null || dots.Count == 0)
                {
                    continue;
                }

                for (int d = 0; d < dots.Count; d++)
                {
                    Reciever_Dot? dot = dots[d];
                    ChunkPoint? cp = dot != null ? dot.chunkPoint : null;
                    if (dot == null || cp == null || cp.IsCorrupt)
                    {
                        continue;
                    }

                    Vector3 wp = cp.worldPosition;
                    float dx = wp.x - playerPos.x;
                    float dz = wp.z - playerPos.z;
                    float distSq = (dx * dx) + (dz * dz);
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                    }

                    state.Coordinates.UnityToAbsolute(wp.x, wp.z, out double dAbsX, out double dAbsZ);
                    bool duplicate = false;
                    for (int k = 0; k < _cachedRadarBlipCount; k++)
                    {
                        double ex = _cachedRadarBlips[k].AbsX - dAbsX;
                        double ez = _cachedRadarBlips[k].AbsZ - dAbsZ;
                        if (((ex * ex) + (ez * ez)) <= 100.0)
                        {
                            if (dot.targetedByReciever)
                            {
                                _cachedRadarBlips[k].Targeted = true;
                            }

                            duplicate = true;
                            break;
                        }
                    }

                    if (!duplicate && _cachedRadarBlipCount < MaxRadarBlips)
                    {
                        string sigLabel = cp.rule != null
                            ? ResolveIslandLabel(cp.rule.ChunkPointType)
                            : "Radar Sinyali";
                        _cachedRadarBlips[_cachedRadarBlipCount++] = new CachedRadarBlip
                        {
                            AbsX = dAbsX,
                            AbsZ = dAbsZ,
                            Targeted = dot.targetedByReciever,
                            Label = sigLabel,
                        };
                    }
                }
            }

            if (bestDistSq < float.MaxValue)
            {
                _hasNearestActiveRadar = true;
                _nearestRadarMeters = (int)MathF.Round(MathF.Sqrt(bestDistSq));
            }
        }
        catch
        {
            // Yoksay
        }
    }

    private static bool IsStoryChunkPoint(ChunkPointType type)
    {
        int t = (int)type;
        return t == 4 || (t >= 8 && t <= 14);
    }

    private static string ResolveIslandLabel(ChunkPointType type)
    {
        return (int)type switch
        {
            0 => "Radar Sinyali",
            1 => "Küçük Ada",
            2 => "Büyük Ada",
            3 => "Kaptan Adası",
            4 => "Radyo Kulesi",
            5 => "Enkaz Sal",
            6 => "Sahipsiz Tekne",
            7 => "Radar Hedefi",
            8 => "Vasagatan",
            9 => "Balboa Adası",
            10 => "Karavan Kasabası",
            11 => "Tangaroa",
            12 => "Varuna Noktası",
            13 => "Temperance",
            14 => "Utopia",
            _ => "Radar Sinyali",
        };
    }

    private static Network_Player? ResolveLocalPlayer()
    {
        Network_Player? p = ComponentManager<Network_Player>.Value;
        return p != null ? p : ComponentManager<Raft_Network>.Value?.GetLocalPlayer();
    }

    private static Transform? ResolveCameraTransform(Network_Player? player)
    {
        if (player != null && player.CameraTransform != null) return player.CameraTransform;
        if (Network_Player.LocalPlayerCameraTransform != null) return Network_Player.LocalPlayerCameraTransform;
        return Camera.main != null ? Camera.main.transform : null;
    }

    private static float ComputeCameraHeading(Transform cam)
    {
        Vector3 fwd = cam.forward;
        float horizSq = (fwd.x * fwd.x) + (fwd.z * fwd.z);
        Vector3 dir = horizSq > 0.002f ? fwd : cam.up;
        return IsometricProjectionMath.NormalizeAngle360(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
    }

    private static bool IsCreativeAutoUnlocked()
    {
        try
        {
            return GameModeValueManager.GetCurrentGameModeValue().playerSpecificVariables.learnAllRecipiesAtStart;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsRaftAlwaysAnchored()
    {
        try
        {
            return GameModeValueManager.GetCurrentGameModeValue().raftSpecificVariables.isRaftAlwaysAnchored;
        }
        catch
        {
            return false;
        }
    }

    private static Color ResolveDeckCellColor(byte tier, RaftStationHint station)
    {
        switch (station)
        {
            case RaftStationHint.Steering:
                return new Color(0.98f, 0.86f, 0.36f, 0.98f);
            case RaftStationHint.Engine:
                return new Color(0.94f, 0.50f, 0.30f, 0.98f);
            case RaftStationHint.Anchor:
                return new Color(0.62f, 0.78f, 0.90f, 0.98f);
            case RaftStationHint.Receiver:
                return new Color(0.42f, 0.92f, 0.96f, 0.98f);
            case RaftStationHint.Sail:
                return new Color(0.96f, 0.94f, 0.86f, 0.96f);
            default:
                return tier switch
                {
                    0 => new Color(0.76f, 0.58f, 0.32f, 0.92f),
                    1 => new Color(0.86f, 0.70f, 0.42f, 0.95f),
                    2 => new Color(0.94f, 0.80f, 0.52f, 0.96f),
                    3 => new Color(0.98f, 0.88f, 0.64f, 0.97f),
                    _ => new Color(1.00f, 0.94f, 0.78f, 0.98f),
                };
        }
    }
}
