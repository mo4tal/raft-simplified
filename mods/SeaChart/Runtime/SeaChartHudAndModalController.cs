using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using RaftSimplified.SeaChart.Configuration;
using RaftSimplified.SeaChart.Core;
using RaftSimplified.SeaChart.Patches;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <para>
/// İki katmanlı denizci navigasyon arayüzü:
/// 1) <b>Entegre Yarı-3D HUD Minimap (<c>F10</c>)</b>: Sol üstte pirinç/parşömen dairesel çerçeve içinde
///    15 Hz yarı-3D izometrik kabartma görünümü, dönen K/D/G/B kerteriz halkası, rüzgar oku,
///    co-op arkadaşlar, aktif alıcı sinyalleri ve kenar-kıstırmalı pinler.
/// 2) <b>Tam Ekran Etkileşimli Parşömen Harita (<c>M</c> / <c>Esc</c>)</b>: Yıpranmış parşömen rulosu
///    üzerinde sürükle/kaydır, yakınlaştır (<c>40m..3500m</c>), Stratejik Keşif Haritası (keşif sisi,
///    sal seyir rotası, 2.5D sal kat planı, adalar) ↔ Yarı-3D Canlı İzometrik Yakın Plan (360° döndürme
///    ve eğim ayarı), sol tıkla isimli/renkli/ikonlu pin ekleme ve sağ tıkla/listeden silme + pusula senkronu.
/// </para>
/// </summary>
internal sealed class SeaChartHudAndModalController : MonoBehaviour
{
    private const int MaxOverlayMarkers = 24;
    private const int MaxTrailSegments = 96;
    private const int MaxFogBlocks = 96;
    private const int MaxDeckDotWidgets = 160;
    private const int PinRowPoolCount = 12;

    private static readonly float[] MinimapRangePresets = { 90f, 200f, 420f };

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

    private static readonly AccessTools.FieldRef<ChunkManager, Dictionary<ChunkPointType, List<ChunkPoint>>?> ChunkPointsRef =
        AccessTools.FieldRefAccess<ChunkManager, Dictionary<ChunkPointType, List<ChunkPoint>>?>("chunkPoints");

    public static SeaChartHudAndModalController? Instance { get; private set; }
    public static bool IsMapModalOpen => Instance != null && Instance._modalOpen;
    public static int LastEscCloseFrame { get; private set; } = -1;

    private Canvas? _canvas;
    private GraphicRaycaster? _raycaster;
    private TMP_FontAsset? _font;
    private Material? _underlayMat;

    private readonly Semi3DReliefRenderer _reliefRenderer = new();
    private readonly RaftFootprintScanner _footprintScanner = new();
    private readonly List<DiscoveredChunkIsland> _discoveredIslands = new(32);

    // --- 1) HUD Minimap ---
    private GameObject? _minimapRoot;
    private RectTransform? _minimapRect;
    private CanvasGroup? _minimapCg;
    private RawImage? _minimapReliefImage;
    private RectTransform? _minimapRingRect;
    private readonly TextMeshProUGUI?[] _minimapCardinalLabels = new TextMeshProUGUI?[4];
    private RectTransform? _minimapWindArrowRect;
    private TextMeshProUGUI? _minimapTelemetryText;
    private TextMeshProUGUI? _minimapZoomPillText;
    private readonly MarkerDotSlot[] _minimapMarkers = new MarkerDotSlot[MaxOverlayMarkers];
    private int _minimapRangeIndex = 1;
    private bool _minimapHiddenByUser;

    // --- 2) Tam Ekran Parşömen Harita ---
    private GameObject? _modalRoot;
    private RawImage? _modalReliefImage;
    private RectTransform? _modalMapViewportRect;
    private GameObject? _modalReliefLayerGo;
    private GameObject? _modalStrategicLayerGo;
    private Image? _modalWatermarkImage;
    private RectTransform? _modalPlayerArrowRect;
    private TextMeshProUGUI? _modalModeButtonText;
    private TextMeshProUGUI? _modalCursorCoordText;
    private TextMeshProUGUI? _modalRaftStatsText;
    private TextMeshProUGUI? _modalYawPitchText;
    private TMP_InputField? _pinNameInput;
    private readonly Image?[] _colorSwatchBorders = new Image?[6];
    private readonly Image?[] _iconChoiceBorders = new Image?[6];
    private readonly PinListRowSlot[] _pinRows = new PinListRowSlot[PinRowPoolCount];
    private readonly MarkerDotSlot[] _modalMarkers = new MarkerDotSlot[MaxOverlayMarkers];
    private readonly RectTransform?[] _trailSegments = new RectTransform?[MaxTrailSegments];
    private readonly Image?[] _fogPatches = new Image?[MaxFogBlocks];
    private readonly Image?[] _deckDots = new Image?[MaxDeckDotWidgets];

    private bool _modalOpen;
    private bool _modalSemi3DMode; // false = Stratejik Keşif Haritası, true = Yarı-3D Canlı Yakın Plan
    private double _panOffsetAbsX;
    private double _panOffsetAbsZ;
    private float _modalZoomMeters = 520f;
    private float _modal3DYaw;
    private float _modal3DPitch = 52f;
    private bool _isDraggingMap;
    private bool _dragMoved;
    private Vector2 _dragStartMouse;
    private Vector2 _lastDragMouse;

    private byte _selectedPinColor;
    private PinIconKind _selectedPinIcon = PinIconKind.Flag;

    private float _nextFogRevealTime;
    private float _nextAutosaveTime;
    private float _nextTelemetryRefreshTime;
    private float _nextCompassSyncTime;
    private float _nextIslandScanTime;
    private float _nextStreamerSearchTime;
    private Streamer? _cachedStreamer;
    private int _lastSyncedPinVersion = -1;
    private int _lastShiftGeneration = -1;
    private bool _unlockedToastShownThisWorld;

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

        SeaChartWorldStore.SaveCurrentWorld();
        SeaChartWorldStore.ResetSession();
        SeaChartBridge.ClearCompassPins();
        _footprintScanner.Reset();
        _discoveredIslands.Clear();
        _cachedStreamer = null;
        _nextStreamerSearchTime = 0f;
        _nextIslandScanTime = 0f;
        _lastSyncedPinVersion = -1;
        _lastShiftGeneration = -1;
        _unlockedToastShownThisWorld = false;
        _panOffsetAbsX = 0.0;
        _panOffsetAbsZ = 0.0;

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
                categoryTag: "DENİZCİ HARİTASI HAZIR",
                title: "Parşömen Harita & Yarı-3D Minimap Açıldı",
                body: "[M] tam ekran harita (pin + keşif sisi) • [F10] HUD minimap menzil/gizle",
                accentHex: "#F2C66D",
                iconKind: 4,
                durationSeconds: 7.5f,
                coalesceKey: "seachart-unlocked");
        }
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
        _reliefRenderer.ReleaseAll();
        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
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
            return;
        }

        SeaChartWorldStore.EnsureLoadedForCurrentWorld();
        SeaChartWorldState state = SeaChartWorldStore.ActiveState;

        bool creativeAuto = IsCreativeAutoUnlocked();
        bool isUnlocked = !cfg.RequireResearchAndCraft || state.ChartCrafted || creativeAuto;

        HandleHotkeys(in cfg, state, isUnlocked);

        if (!isUnlocked)
        {
            if (_modalOpen) SetModalOpen(false);
            if (_minimapRoot != null && _minimapRoot.activeSelf) _minimapRoot.SetActive(false);
            return;
        }

        Network_Player? localPlayer = ResolveLocalPlayer();
        Transform? camTransform = ResolveCameraTransform(localPlayer);
        if (localPlayer == null || camTransform == null || Player.LocalPlayerIsDead)
        {
            if (_modalOpen) SetModalOpen(false);
            if (_minimapRoot != null && _minimapRoot.activeSelf) _minimapRoot.SetActive(false);
            return;
        }

        float now = Time.unscaledTime;
        Vector3 playerPos = localPlayer.transform.position;
        state.Coordinates.UnityToAbsolute(playerPos.x, playerPos.z, out double playerAbsX, out double playerAbsZ);

        // Keşif sisini ve seyir rotasını sabit aralıkta güncelle (0 B/frame sıcak yol)
        if (now >= _nextFogRevealTime)
        {
            _nextFogRevealTime = now + 0.50f;
            bool fogChanged = state.Fog.RevealCircle(playerAbsX, playerAbsZ, radiusMeters: 165.0);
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

        // 1) HUD Minimap güncellemesi
        bool showMinimap = vanillaHudVisible &&
                           !_modalOpen &&
                           !_minimapHiddenByUser &&
                           CanvasHelper.ActiveMenu == MenuType.None;
        UpdateMinimap(in cfg, state, localPlayer, playerPos, heading, showMinimap, now);

        // 2) Tam ekran Parşömen Harita etkileşimi ve güncellemesi
        if (_modalOpen)
        {
            UpdateModalInteractions(in cfg, state, playerAbsX, playerAbsZ);
            UpdateModalVisuals(in cfg, state, localPlayer, playerPos, playerAbsX, playerAbsZ, heading, now);
        }
    }

    private void HandleHotkeys(in CachedSeaChartSettings cfg, SeaChartWorldState state, bool isUnlocked)
    {
        if (ChatTextFieldController.IsChatWindowSelected ||
            KeybindInterface.AssigningKey ||
            ( _pinNameInput != null && _pinNameInput.isFocused ))
        {
            return;
        }

        if (_modalOpen && Input.GetKeyDown(KeyCode.Escape))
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
                    ? "Tarif öğrenildi! Envanter [Tab] -> Navigasyon sekmesinden üret (2 Asma Yapışkanı, 1 Bakır Külçe, 2 Tüy, 4 İp)."
                    : "Önce Araştırma Masasında Asma Yapışkanı, Bakır Külçe, Tüy ve İp araştırarak tarifi aç.";
                SeaChartBridge.PushToast(
                    categoryTag: "DENİZCİ HARİTASI KİLİTLİ",
                    title: "Denizci Parşömen Haritası Henüz Üretilmedi",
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
            }
            else if (_minimapRangeIndex < MinimapRangePresets.Length - 1)
            {
                _minimapRangeIndex++;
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

        if (open)
        {
            Network_Player? local = ResolveLocalPlayer();
            if (local != null)
            {
                Vector3 p = local.transform.position;
                SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(p.x, p.z, out _panOffsetAbsX, out _panOffsetAbsZ);
            }

            _modal3DYaw = 0f;
            _modal3DPitch = Plugin.Settings?.Cached.Semi3DPitchDegrees ?? 52f;
            RefreshPinListRows(SeaChartWorldStore.ActiveState);
            Helper.SetCursorVisibleAndLockState(true, CursorLockMode.None);
            SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance?.SwitchCurrentActionMap("UI");
            ComponentManager<SoundManager>.Value?.PlayUI_OpenMenu();
        }
        else
        {
            _isDraggingMap = false;
            SeaChartWorldStore.SaveCurrentWorld();
            if (CanvasHelper.ActiveMenu == MenuType.None)
            {
                Helper.SetCursorVisibleAndLockState(false, CursorLockMode.Locked);
                SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance?.SwitchCurrentActionMap("Player");
            }

            ComponentManager<SoundManager>.Value?.PlayUI_Click();
        }
    }

    private void UpdateMinimap(
        in CachedSeaChartSettings cfg,
        SeaChartWorldState state,
        Network_Player localPlayer,
        Vector3 playerPos,
        float playerHeadingDeg,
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
            return;
        }

        ApplyMinimapCornerAndSize(in cfg);
        float orthoHalfMeters = MinimapRangePresets[Math.Clamp(_minimapRangeIndex, 0, MinimapRangePresets.Length - 1)];
        float mapYaw = cfg.RotateWithHeading ? playerHeadingDeg : 0f;

        _reliefRenderer.RenderMinimapIfDue(
            focusWorldPos: playerPos,
            yawDegrees: mapYaw,
            pitchDegrees: cfg.Semi3DPitchDegrees,
            orthoHalfExtentMeters: orthoHalfMeters,
            refreshHz: cfg.RenderRefreshHz);

        if (_minimapReliefImage != null && _minimapReliefImage.texture == null)
        {
            _minimapReliefImage.texture = _reliefRenderer.MinimapTexture;
        }

        float radiusPx = (cfg.MinimapSize * 0.5f) - 16f;

        // K/D/G/B dönen kerteriz halkası
        for (int i = 0; i < 4; i++)
        {
            TextMeshProUGUI? lbl = _minimapCardinalLabels[i];
            if (lbl == null) continue;
            float cardinalDeg = i * 90f;
            float angleRad = (cardinalDeg - mapYaw) * Mathf.Deg2Rad;
            float rx = Mathf.Sin(angleRad) * (radiusPx + 4f);
            float ry = Mathf.Cos(angleRad) * (radiusPx + 4f);
            lbl.rectTransform.anchoredPosition = new Vector2(rx, ry);
        }

        // Rüzgar yönü oku (Streamer — 8 saniyede bir önbellekli arama; her kare FindObjectOfType ASLA çağrılmaz)
        if (_minimapWindArrowRect != null)
        {
            if (_cachedStreamer == null && now >= _nextStreamerSearchTime)
            {
                _nextStreamerSearchTime = now + 8.0f;
                _cachedStreamer = UnityEngine.Object.FindObjectOfType<Streamer>();
            }

            float windAngle = 180f; // Raft'ın yerleşik varsayılan rüzgâr vektörü (-Z)
            if (_cachedStreamer != null)
            {
                Vector3 fwd = _cachedStreamer.transform.forward;
                windAngle = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            }

            _minimapWindArrowRect.localRotation = Quaternion.Euler(0f, 0f, -(windAngle - mapYaw));
        }

        RefreshDiscoveredIslandsThrottled(state, now);

        // İşaretçiler: Co-op oyuncular, Sal (uzaktaysa), aktif Alıcı, ve Pinler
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
                PlotMinimapMarker(ref count, rPos.x - playerPos.x, rPos.z - playerPos.z, mapYaw, cfg.Semi3DPitchDegrees, orthoHalfMeters, radiusPx,
                    ParchmentProceduralArt.PlayerArrowSprite, new Color32(118, 224, 245, 255), string.Empty);
            }
        }

        if (count < MaxOverlayMarkers)
        {
            Vector3 raftCenter = _footprintScanner.GetCachedRaftCenterOrTransform();
            float rdx = raftCenter.x - playerPos.x;
            float rdz = raftCenter.z - playerPos.z;
            if ((rdx * rdx) + (rdz * rdz) > 250f)
            {
                PlotMinimapMarker(ref count, rdx, rdz, mapYaw, cfg.Semi3DPitchDegrees, orthoHalfMeters, radiusPx,
                    ParchmentProceduralArt.PinSprites[1], new Color32(246, 200, 92, 255), "Sal");
            }
        }

        IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
        for (int i = 0; i < pins.Count && count < MaxOverlayMarkers; i++)
        {
            SeaChartPin p = pins[i];
            state.Coordinates.AbsoluteToUnity(p.AbsX, p.AbsZ, out float ux, out float uz);
            PinPaletteColor pal = WaypointRegistry.GetColor(p.ColorIndex);
            PlotMinimapMarker(ref count, ux - playerPos.x, uz - playerPos.z, mapYaw, cfg.Semi3DPitchDegrees, orthoHalfMeters, radiusPx,
                ParchmentProceduralArt.PinSprites[(int)p.Icon % 6], new Color32(pal.R, pal.G, pal.B, 255), string.Empty);
        }

        for (int i = 0; i < _discoveredIslands.Count && count < MaxOverlayMarkers; i++)
        {
            DiscoveredChunkIsland isl = _discoveredIslands[i];
            state.Coordinates.AbsoluteToUnity(isl.AbsX, isl.AbsZ, out float iux, out float iuz);
            PlotMinimapMarker(ref count, iux - playerPos.x, iuz - playerPos.z, mapYaw, cfg.Semi3DPitchDegrees, orthoHalfMeters, radiusPx,
                ParchmentProceduralArt.IslandMarkerSprite, new Color32(142, 206, 134, 255), string.Empty);
        }

        for (int i = count; i < MaxOverlayMarkers; i++)
        {
            if (_minimapMarkers[i].Active)
            {
                _minimapMarkers[i].Root.SetActive(false);
                _minimapMarkers[i].Active = false;
            }
        }

        if (now >= _nextTelemetryRefreshTime)
        {
            _nextTelemetryRefreshTime = now + 0.35f;
            if (_minimapZoomPillText != null)
            {
                _minimapZoomPillText.text = $"{orthoHalfMeters:0}m";
            }

            if (_minimapTelemetryText != null)
            {
                Raft? raft = ComponentManager<Raft>.Value;
                float speed = raft != null ? new Vector2(raft.Velocity.x, raft.Velocity.z).magnitude : 0f;
                string anchorTxt = (raft != null && raft.IsAnchored) ? "Çapa İnik" : $"{speed:0.0} m/s";
                _minimapTelemetryText.text = $"{anchorTxt} • [M] Harita";
            }
        }
    }

    private void PlotMinimapMarker(
        ref int count,
        float dx,
        float dz,
        float mapYaw,
        float pitchDeg,
        float orthoHalfMeters,
        float radiusPx,
        Sprite? sprite,
        Color32 color,
        string label)
    {
        if (count >= MaxOverlayMarkers) return;

        IsometricProjectionMath.WorldDeltaToScreenOffset(
            dx, dz, mapYaw, pitchDeg, orthoHalfMeters, radiusPx,
            out float sx, out float sy);
        IsometricProjectionMath.ClampToCircleRim(sx, sy, radiusPx - 8f, out float cx, out float cy, out _);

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

        if (slot.LastColor.r != color.r || slot.LastColor.g != color.g || slot.LastColor.b != color.b)
        {
            slot.LastColor = color;
            slot.Icon.color = color;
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

    private void UpdateModalInteractions(in CachedSeaChartSettings cfg, SeaChartWorldState state, double playerAbsX, double playerAbsZ)
    {
        if (_modalMapViewportRect == null || _canvas == null)
        {
            return;
        }

        Vector2 mousePos = Input.mousePosition;
        bool insideViewport = RectTransformUtility.RectangleContainsScreenPoint(_modalMapViewportRect, mousePos, null);

        if (insideViewport)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (MathF.Abs(scroll) > 0.01f)
            {
                float factor = scroll > 0f ? 0.84f : 1.19f;
                float minZoom = _modalSemi3DMode ? 35f : 120f;
                float maxZoom = _modalSemi3DMode ? 450f : 3600f;
                _modalZoomMeters = Mathf.Clamp(_modalZoomMeters * factor, minZoom, maxZoom);
            }
        }

        if (insideViewport && Input.GetMouseButtonDown(0))
        {
            _isDraggingMap = true;
            _dragMoved = false;
            _dragStartMouse = mousePos;
            _lastDragMouse = mousePos;
        }

        if (_isDraggingMap && Input.GetMouseButton(0))
        {
            Vector2 deltaPx = mousePos - _lastDragMouse;
            if ((mousePos - _dragStartMouse).sqrMagnitude > 25f)
            {
                _dragMoved = true;
            }

            if (deltaPx.sqrMagnitude > 0.01f)
            {
                float halfPx = Mathf.Max(100f, _modalMapViewportRect.rect.width * 0.5f);
                if (_modalSemi3DMode)
                {
                    _modal3DYaw = IsometricProjectionMath.NormalizeAngle360(_modal3DYaw + deltaPx.x * 0.38f);
                    _modal3DPitch = Mathf.Clamp(_modal3DPitch - deltaPx.y * 0.25f, 35f, 88f);
                }
                else
                {
                    IsometricProjectionMath.ScreenOffsetToWorldDelta(
                        -deltaPx.x, -deltaPx.y, 0f, 90f, _modalZoomMeters, halfPx,
                        out float dx, out float dz);
                    _panOffsetAbsX += dx;
                    _panOffsetAbsZ += dz;
                }

                _lastDragMouse = mousePos;
            }
        }

        if (_isDraggingMap && Input.GetMouseButtonUp(0))
        {
            _isDraggingMap = false;
            if (!_dragMoved && insideViewport && TryScreenPointToAbsWorld(mousePos, out double clickAbsX, out double clickAbsZ))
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

        if (insideViewport && Input.GetMouseButtonDown(1) && TryScreenPointToAbsWorld(mousePos, out double rAbsX, out double rAbsZ))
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

        if (_modalCursorCoordText != null && insideViewport && TryScreenPointToAbsWorld(mousePos, out double hoverX, out double hoverZ))
        {
            double dist = AbsoluteSeaCoordinates.Distance2D(playerAbsX, playerAbsZ, hoverX, hoverZ);
            _modalCursorCoordText.text = $"{AbsoluteSeaCoordinates.FormatNauticalCoordinate(hoverX, hoverZ)}  •  {dist:0}m";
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

        float halfW = Mathf.Max(140f, _modalMapViewportRect.rect.width * 0.5f);
        float halfH = Mathf.Max(120f, _modalMapViewportRect.rect.height * 0.5f);

        if (_modalReliefLayerGo != null && _modalReliefLayerGo.activeSelf != _modalSemi3DMode)
            _modalReliefLayerGo.SetActive(_modalSemi3DMode);
        if (_modalStrategicLayerGo != null && _modalStrategicLayerGo.activeSelf == _modalSemi3DMode)
            _modalStrategicLayerGo.SetActive(!_modalSemi3DMode);

        if (_modalSemi3DMode)
        {
            state.Coordinates.AbsoluteToUnity(_panOffsetAbsX, _panOffsetAbsZ, out float focusUx, out float focusUz);
            _reliefRenderer.RenderModalIfDue(
                focusWorldPos: new Vector3(focusUx, 0f, focusUz),
                yawDegrees: _modal3DYaw,
                pitchDegrees: _modal3DPitch,
                orthoHalfExtentMeters: _modalZoomMeters,
                refreshHz: cfg.RenderRefreshHz);

            if (_modalReliefImage != null && _modalReliefImage.texture == null)
            {
                _modalReliefImage.texture = _reliefRenderer.ModalTexture;
            }
        }

        if (_modalModeButtonText != null)
        {
            _modalModeButtonText.text = _modalSemi3DMode ? "Görünüm: Yarı-3D Kabartma" : "Görünüm: Stratejik Parşömen";
        }

        if (_modalYawPitchText != null)
        {
            _modalYawPitchText.text = _modalSemi3DMode
                ? $"Sürükle: Döndür ({_modal3DYaw:0}°) & Eğim ({_modal3DPitch:0}°) • Menzil: ±{_modalZoomMeters:0}m"
                : $"Sürükle: Gez • Tekerlek: Zoom (±{_modalZoomMeters:0}m) • Sol Tık: Pin • Sağ Tık: Sil";
        }

        float viewYaw = _modalSemi3DMode ? _modal3DYaw : 0f;
        float viewPitch = _modalSemi3DMode ? _modal3DPitch : 90f;

        // 1) Keşif sisi yamaları (Stratejik modda keşfedilmemiş alanların kenarını gösterme, keşfedilmiş deniz izi)
        int fogUsed = 0;
        if (!_modalSemi3DMode)
        {
            for (int z = 0; z < FogOfWarGrid.GridSize && fogUsed < MaxFogBlocks; z += 4)
            {
                for (int x = 0; x < FogOfWarGrid.GridSize && fogUsed < MaxFogBlocks; x += 4)
                {
                    if (!state.Fog.IsGridCellRevealed(x, z)) continue;
                    state.Fog.GetCellWorldCenter(x, z, out double cx, out double cz);
                    IsometricProjectionMath.WorldDeltaToScreenOffset(
                        (float)(cx - _panOffsetAbsX), (float)(cz - _panOffsetAbsZ),
                        viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
                    if (MathF.Abs(sx) > halfW + 80f || MathF.Abs(sy) > halfH + 80f) continue;

                    Image? patch = _fogPatches[fogUsed++];
                    if (patch == null) continue;
                    if (!patch.gameObject.activeSelf) patch.gameObject.SetActive(true);
                    float boxPx = Mathf.Clamp((400f / _modalZoomMeters) * halfW, 18f, 160f);
                    patch.rectTransform.anchoredPosition = new Vector2(sx, sy);
                    patch.rectTransform.sizeDelta = new Vector2(boxPx, boxPx);
                }
            }
        }

        for (int i = fogUsed; i < MaxFogBlocks; i++)
        {
            if (_fogPatches[i] != null && _fogPatches[i]!.gameObject.activeSelf) _fogPatches[i]!.gameObject.SetActive(false);
        }

        // 2) Sal seyir izi (kesikli parşömen rota çizgisi)
        int trailCount = !_modalSemi3DMode ? Math.Min(state.Fog.TrailCount, MaxTrailSegments) : 0;
        int stride = state.Fog.TrailCount > MaxTrailSegments ? Math.Max(1, state.Fog.TrailCount / MaxTrailSegments) : 1;
        int segIdx = 0;
        for (int t = 0; t < state.Fog.TrailCount && segIdx < MaxTrailSegments; t += stride)
        {
            TrailSample s = state.Fog.GetTrailSampleChronological(t);
            IsometricProjectionMath.WorldDeltaToScreenOffset(
                (float)(s.AbsX - _panOffsetAbsX), (float)(s.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
            if (MathF.Abs(sx) > halfW || MathF.Abs(sy) > halfH) continue;

            RectTransform? dot = _trailSegments[segIdx++];
            if (dot == null) continue;
            if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
            dot.anchoredPosition = new Vector2(sx, sy);
        }

        for (int i = segIdx; i < MaxTrailSegments; i++)
        {
            if (_trailSegments[i] != null && _trailSegments[i]!.gameObject.activeSelf) _trailSegments[i]!.gameObject.SetActive(false);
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
                float cellPx = Mathf.Clamp((1.6f / _modalZoomMeters) * halfW, 3.5f, 14f);

                for (int i = 0; i < cells.Count && deckUsed < MaxDeckDotWidgets; i++)
                {
                    RaftDeckCell c = cells[i];
                    float wx = (c.LocalX * cosR) + (c.LocalZ * sinR);
                    float wz = (-c.LocalX * sinR) + (c.LocalZ * cosR);
                    IsometricProjectionMath.WorldDeltaToScreenOffset(
                        (float)((rAbsX + wx) - _panOffsetAbsX), (float)((rAbsZ + wz) - _panOffsetAbsZ),
                        viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
                    if (MathF.Abs(sx) > halfW || MathF.Abs(sy) > halfH) continue;

                    Image? dot = _deckDots[deckUsed++];
                    if (dot == null) continue;
                    if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                    dot.rectTransform.anchoredPosition = new Vector2(sx, sy);
                    dot.rectTransform.sizeDelta = new Vector2(cellPx, cellPx);
                    dot.color = c.Tier > 0 ? new Color(0.55f, 0.36f, 0.18f, 0.92f) : new Color(0.32f, 0.21f, 0.11f, 0.85f);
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
                (float)(playerAbsX - _panOffsetAbsX), (float)(playerAbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, _modalZoomMeters, halfW, out float px, out float py);
            bool inBox = MathF.Abs(px) <= halfW && MathF.Abs(py) <= halfH;
            _modalPlayerArrowRect.gameObject.SetActive(inBox);
            if (inBox)
            {
                _modalPlayerArrowRect.anchoredPosition = new Vector2(px, py);
                _modalPlayerArrowRect.localRotation = Quaternion.Euler(0f, 0f, -(headingDeg - viewYaw));
            }
        }

        // 5) Ada/Sinyal & Pin İşaretçileri
        int mCount = 0;
        IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
        for (int i = 0; i < pins.Count && mCount < MaxOverlayMarkers; i++)
        {
            SeaChartPin p = pins[i];
            double dist = AbsoluteSeaCoordinates.Distance2D(playerAbsX, playerAbsZ, p.AbsX, p.AbsZ);
            PinPaletteColor pal = WaypointRegistry.GetColor(p.ColorIndex);
            PlotModalMarker(ref mCount, (float)(p.AbsX - _panOffsetAbsX), (float)(p.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PinSprites[(int)p.Icon % 6],
                new Color32(pal.R, pal.G, pal.B, 255), $"{p.Label} ({dist:0}m)");
        }

        // Keşfedilen Ada konturları (ChunkManager + keşif sisi birleşimi)
        RefreshDiscoveredIslandsThrottled(state, now);
        for (int i = 0; i < _discoveredIslands.Count && mCount < MaxOverlayMarkers; i++)
        {
            DiscoveredChunkIsland isl = _discoveredIslands[i];
            Color32 islColor = IsStoryChunkPoint(isl.PointType)
                ? new Color32(236, 194, 92, 255)
                : new Color32(138, 198, 126, 255);
            PlotModalMarker(ref mCount, (float)(isl.AbsX - _panOffsetAbsX), (float)(isl.AbsZ - _panOffsetAbsZ),
                viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.IslandMarkerSprite,
                islColor, isl.Label);
        }

        // Aktif Alıcı radar noktaları (Reciever)
        for (int r = 0; r < Reciever.AllRecievers.Count && mCount < MaxOverlayMarkers; r++)
        {
            Reciever? rec = Reciever.AllRecievers[r];
            if (rec == null || !rec.hasSignal || !rec.HasCorrectAltitude || rec.battery == null || !rec.battery.On || !rec.battery.CanGiveElectricity)
            {
                continue;
            }

            List<Reciever_Dot> dots = rec.GetRecieverRadarDots();
            if (dots == null) continue;
            for (int d = 0; d < dots.Count && mCount < MaxOverlayMarkers; d++)
            {
                Reciever_Dot dot = dots[d];
                if (dot == null || dot.chunkPoint == null) continue;
                Vector3 wp = dot.chunkPoint.worldPosition;
                state.Coordinates.UnityToAbsolute(wp.x, wp.z, out double dAbsX, out double dAbsZ);
                Color32 sigColor = dot.targetedByReciever ? new Color32(102, 232, 245, 255) : new Color32(82, 186, 212, 230);
                string sigLabel = dot.chunkPoint.rule != null
                    ? ResolveIslandLabel(dot.chunkPoint.rule.ChunkPointType)
                    : "Radar Sinyali";
                PlotModalMarker(ref mCount, (float)(dAbsX - _panOffsetAbsX), (float)(dAbsZ - _panOffsetAbsZ),
                    viewYaw, viewPitch, halfW, halfH, ParchmentProceduralArt.PinSprites[4],
                    sigColor, sigLabel);
            }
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
            Raft? raft = ComponentManager<Raft>.Value;
            float speed = raft != null ? new Vector2(raft.Velocity.x, raft.Velocity.z).magnitude : 0f;
            string anchorStr = (raft != null && raft.IsAnchored) ? "Çapa İnik" : $"Seyir ({speed:0.0} m/s)";
            int blockCount = BlockCreator.GetPlacedBlocks()?.Count ?? 0;
            _modalRaftStatsText.text =
                $"<b>Konum:</b> {AbsoluteSeaCoordinates.FormatNauticalCoordinate(playerAbsX, playerAbsZ)}\n" +
                $"<b>Durum:</b> {anchorStr} • Blok: {blockCount}\n" +
                $"<b>Keşif:</b> {state.Fog.RevealedCellCount} deniz sektörü • Pin: {pins.Count}/{state.Waypoints.MaxPins}";
        }
    }

    private void PlotModalMarker(
        ref int count,
        float dx,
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
            dx, dz, viewYaw, viewPitch, _modalZoomMeters, halfW, out float sx, out float sy);
        if (MathF.Abs(sx) > halfW - 8f || MathF.Abs(sy) > halfH - 8f) return;

        MarkerDotSlot slot = _modalMarkers[count++];
        if (!slot.Active)
        {
            slot.Root.SetActive(true);
            slot.Active = true;
        }

        if (sprite != null && slot.Icon.sprite != sprite) slot.Icon.sprite = sprite;
        slot.Icon.color = color;
        slot.Rect.anchoredPosition = new Vector2(sx, sy);
        if (!string.Equals(slot.LastText, label, StringComparison.Ordinal))
        {
            slot.LastText = label;
            slot.Label.text = label;
        }
    }

    private bool TryScreenPointToAbsWorld(Vector2 mouseScreenPos, out double absX, out double absZ)
    {
        absX = _panOffsetAbsX;
        absZ = _panOffsetAbsZ;
        if (_modalMapViewportRect == null) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_modalMapViewportRect, mouseScreenPos, null, out Vector2 local))
        {
            return false;
        }

        float halfW = MathF.Max(100f, _modalMapViewportRect.rect.width * 0.5f);
        float yaw = _modalSemi3DMode ? _modal3DYaw : 0f;
        float pitch = _modalSemi3DMode ? _modal3DPitch : 90f;
        IsometricProjectionMath.ScreenOffsetToWorldDelta(
            local.x, local.y, yaw, pitch, _modalZoomMeters, halfW,
            out float dx, out float dz);
        absX = _panOffsetAbsX + dx;
        absZ = _panOffsetAbsZ + dz;
        return true;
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

        for (int i = 0; i < _pinRows.Length; i++)
        {
            PinListRowSlot row = _pinRows[i];
            if (i >= pins.Count)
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
            row.CompassToggleText.text = p.ShowOnCompass ? "Pusula: Açık" : "Pusula: Kapalı";
        }
    }

    private void ApplyMinimapCornerAndSize(in CachedSeaChartSettings cfg)
    {
        if (_minimapRect == null) return;
        float s = cfg.MinimapSize;
        if (MathF.Abs(_minimapRect.sizeDelta.x - s) > 0.5f)
        {
            _minimapRect.sizeDelta = new Vector2(s, s + 34f);
        }

        Vector2 anchor;
        Vector2 pos;
        switch (cfg.MinimapAnchor)
        {
            case MinimapAnchorCorner.BottomLeft:
                anchor = new Vector2(0f, 0f);
                pos = new Vector2(18f, 128f);
                break;
            case MinimapAnchorCorner.BottomRight:
                anchor = new Vector2(1f, 0f);
                pos = new Vector2(-18f, 22f);
                break;
            default:
                anchor = new Vector2(0f, 1f);
                pos = new Vector2(18f, -18f);
                break;
        }

        _minimapRect.anchorMin = anchor;
        _minimapRect.anchorMax = anchor;
        _minimapRect.pivot = anchor;
        _minimapRect.anchoredPosition = pos;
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
        _minimapRect.anchoredPosition = new Vector2(18f, -18f);
        _minimapRect.sizeDelta = new Vector2(196f, 230f);
        _minimapCg = _minimapRoot.AddComponent<CanvasGroup>();
        _minimapCg.interactable = false;
        _minimapCg.blocksRaycasts = false;

        // Dairesel maskeli harita alanı
        var maskGo = new GameObject("MapCircleMask");
        maskGo.transform.SetParent(_minimapRect, false);
        var maskRt = maskGo.AddComponent<RectTransform>();
        maskRt.anchorMin = new Vector2(0.5f, 1f);
        maskRt.anchorMax = new Vector2(0.5f, 1f);
        maskRt.pivot = new Vector2(0.5f, 1f);
        maskRt.anchoredPosition = new Vector2(0f, -6f);
        maskRt.sizeDelta = new Vector2(176f, 176f);
        var maskImg = maskGo.AddComponent<Image>();
        maskImg.sprite = ParchmentProceduralArt.MinimapCircularMask;
        maskImg.raycastTarget = false;
        var mask = maskGo.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var rawGo = new GameObject("Semi3DReliefFeed");
        rawGo.transform.SetParent(maskRt, false);
        var rawRt = rawGo.AddComponent<RectTransform>();
        SetStretch(rawRt, 0f, 0f, 0f, 0f);
        _minimapReliefImage = rawGo.AddComponent<RawImage>();
        _minimapReliefImage.raycastTarget = false;

        // Merkez Sal/Oyuncu üçgeni
        var centerArrowGo = new GameObject("CenterArrow");
        centerArrowGo.transform.SetParent(maskRt, false);
        var centerRt = centerArrowGo.AddComponent<RectTransform>();
        centerRt.sizeDelta = new Vector2(14f, 14f);
        var centerImg = centerArrowGo.AddComponent<Image>();
        centerImg.sprite = ParchmentProceduralArt.PlayerArrowSprite;
        centerImg.color = new Color(0.99f, 0.90f, 0.56f, 0.98f);
        centerImg.raycastTarget = false;

        // İşaretçi havuzu
        var markersLayer = new GameObject("MarkersLayer");
        markersLayer.transform.SetParent(maskRt, false);
        SetStretch(markersLayer.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        for (int i = 0; i < MaxOverlayMarkers; i++)
        {
            _minimapMarkers[i] = CreateMarkerDot(markersLayer.transform, 14f, 9.5f);
        }

        // Pirinç perçinli dış çerçeve
        var bezelGo = new GameObject("BrassBezel");
        bezelGo.transform.SetParent(_minimapRect, false);
        var bezelRt = bezelGo.AddComponent<RectTransform>();
        bezelRt.anchorMin = new Vector2(0.5f, 1f);
        bezelRt.anchorMax = new Vector2(0.5f, 1f);
        bezelRt.pivot = new Vector2(0.5f, 1f);
        bezelRt.anchoredPosition = new Vector2(0f, 0f);
        bezelRt.sizeDelta = new Vector2(188f, 188f);
        var bezelImg = bezelGo.AddComponent<Image>();
        bezelImg.sprite = ParchmentProceduralArt.BrassBezelFrame;
        bezelImg.raycastTarget = false;
        _minimapRingRect = bezelRt;

        string[] cardinals = { "K", "D", "G", "B" };
        for (int i = 0; i < 4; i++)
        {
            TextMeshProUGUI lbl = CreateTmp($"Cardinal_{i}", bezelRt, 11f, FontStyles.Bold,
                i == 0 ? new Color(1f, 0.84f, 0.44f, 1f) : new Color(0.95f, 0.92f, 0.85f, 0.95f),
                TextAlignmentOptions.Center, useUnderlay: true);
            lbl.rectTransform.sizeDelta = new Vector2(20f, 16f);
            lbl.text = cardinals[i];
            _minimapCardinalLabels[i] = lbl;
        }

        // Rüzgar yönü oku (sol üst köşede küçük rüzgar göstergesi)
        var windGo = new GameObject("WindIndicator");
        windGo.transform.SetParent(bezelRt, false);
        _minimapWindArrowRect = windGo.AddComponent<RectTransform>();
        _minimapWindArrowRect.anchorMin = new Vector2(0f, 1f);
        _minimapWindArrowRect.anchorMax = new Vector2(0f, 1f);
        _minimapWindArrowRect.anchoredPosition = new Vector2(16f, -16f);
        _minimapWindArrowRect.sizeDelta = new Vector2(18f, 18f);
        var windImg = windGo.AddComponent<Image>();
        windImg.sprite = ParchmentProceduralArt.PlayerArrowSprite;
        windImg.color = new Color(0.45f, 0.86f, 0.96f, 0.92f);
        windImg.raycastTarget = false;

        // Sağ alt menzil rozeti
        var zoomPill = CreatePanel("ZoomPill", bezelRt, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 4f), new Vector2(46f, 18f));
        _minimapZoomPillText = CreateTmp("ZoomText", zoomPill.transform, 10f, FontStyles.Bold,
            new Color(0.96f, 0.90f, 0.74f, 0.98f), TextAlignmentOptions.Center, useUnderlay: true);
        SetStretch(_minimapZoomPillText.rectTransform, 2f, 2f, 1f, 1f);

        // Alt telemetri şeridi
        var telePill = CreatePanel("TelemetryPill", _minimapRect, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(190f, 28f));
        _minimapTelemetryText = CreateTmp("TelemetryText", telePill.transform, 10.6f, FontStyles.Bold,
            new Color(0.95f, 0.91f, 0.80f, 0.98f), TextAlignmentOptions.Center, useUnderlay: true);
        SetStretch(_minimapTelemetryText.rectTransform, 6f, 6f, 2f, 2f);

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
        backdropImg.color = new Color(0.03f, 0.04f, 0.05f, 0.62f);

        // Ana Parşömen Rulosu
        GameObject sheet = CreatePanel("ParchmentSheet", modalRt, ParchmentProceduralArt.ParchmentScrollSheet,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 760f));

        // Başlık & Araç Çubuğu
        TextMeshProUGUI titleTmp = CreateTmp("ChartTitle", sheet.transform, 20f, FontStyles.Bold,
            new Color(0.24f, 0.14f, 0.07f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: false);
        titleTmp.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleTmp.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        titleTmp.rectTransform.offsetMin = new Vector2(28f, -52f);
        titleTmp.rectTransform.offsetMax = new Vector2(0f, -14f);
        titleTmp.text = "Denizci Parşömen Haritası & Seyir Defteri";

        CreateUiButton("BtnToggleMode", sheet.transform, new Vector2(1f, 1f), new Vector2(-280f, -16f), new Vector2(220f, 34f),
            "Görünüm: Stratejik Parşömen", out _modalModeButtonText, () => { _modalSemi3DMode = !_modalSemi3DMode; });

        CreateUiButton("BtnCenterRaft", sheet.transform, new Vector2(1f, 1f), new Vector2(-132f, -16f), new Vector2(132f, 34f),
            "Sala Odaklan", out _, () =>
            {
                Vector3 c = _footprintScanner.GetCachedRaftCenterOrTransform();
                SeaChartWorldStore.ActiveState.Coordinates.UnityToAbsolute(c.x, c.z, out _panOffsetAbsX, out _panOffsetAbsZ);
            });

        CreateUiButton("BtnCloseMap", sheet.transform, new Vector2(1f, 1f), new Vector2(-26f, -16f), new Vector2(92f, 34f),
            "Kapat [M]", out _, () => SetModalOpen(false));

        // Sol Harita Görünüm Penceresi
        GameObject mapFrame = CreatePanel("MapViewportFrame", sheet.transform, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var vpFrameRt = mapFrame.GetComponent<RectTransform>();
        vpFrameRt.offsetMin = new Vector2(24f, 44f);
        vpFrameRt.offsetMax = new Vector2(-360f, -58f);
        mapFrame.GetComponent<Image>().color = new Color(0.95f, 0.90f, 0.78f, 0.25f);

        var viewportGo = new GameObject("MapViewport");
        viewportGo.transform.SetParent(vpFrameRt, false);
        _modalMapViewportRect = viewportGo.AddComponent<RectTransform>();
        SetStretch(_modalMapViewportRect, 6f, 6f, 6f, 6f);
        var vpMaskImg = viewportGo.AddComponent<Image>();
        vpMaskImg.sprite = ParchmentProceduralArt.SolidPixelSprite;
        vpMaskImg.color = new Color(0.84f, 0.75f, 0.56f, 0.14f);
        viewportGo.AddComponent<Mask>().showMaskGraphic = true;

        // Katman A: Yarı-3D Canlı İzometrik Yakın Plan
        _modalReliefLayerGo = new GameObject("ModalSemi3DLayer");
        _modalReliefLayerGo.transform.SetParent(_modalMapViewportRect, false);
        SetStretch(_modalReliefLayerGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        _modalReliefImage = _modalReliefLayerGo.AddComponent<RawImage>();
        _modalReliefImage.raycastTarget = false;
        _modalReliefLayerGo.SetActive(false);

        // Katman B: Stratejik Keşif Haritası (Filigran, Keşif İzi, 2.5D Sal)
        _modalStrategicLayerGo = new GameObject("ModalStrategicLayer");
        _modalStrategicLayerGo.transform.SetParent(_modalMapViewportRect, false);
        SetStretch(_modalStrategicLayerGo.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);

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

        for (int i = 0; i < MaxFogBlocks; i++)
        {
            var fg = new GameObject($"FogPatch_{i}");
            fg.transform.SetParent(_modalStrategicLayerGo.transform, false);
            fg.AddComponent<RectTransform>();
            var img = fg.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.CircleMarkerSprite;
            img.color = new Color(0.24f, 0.52f, 0.58f, 0.16f);
            img.raycastTarget = false;
            fg.SetActive(false);
            _fogPatches[i] = img;
        }

        for (int i = 0; i < MaxTrailSegments; i++)
        {
            var tr = new GameObject($"Trail_{i}");
            tr.transform.SetParent(_modalStrategicLayerGo.transform, false);
            var rt = tr.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(5f, 5f);
            var img = tr.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.CircleMarkerSprite;
            img.color = new Color(0.32f, 0.21f, 0.11f, 0.52f);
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
        playerImg.color = new Color(0.86f, 0.24f, 0.16f, 1f);
        playerImg.raycastTarget = false;

        // Alt Koordinat & Kontrol Çubuğu
        _modalYawPitchText = CreateTmp("ControlsHint", sheet.transform, 11.5f, FontStyles.Normal,
            new Color(0.28f, 0.19f, 0.10f, 0.95f), TextAlignmentOptions.MidlineLeft, useUnderlay: false);
        _modalYawPitchText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _modalYawPitchText.rectTransform.anchorMax = new Vector2(0.55f, 0f);
        _modalYawPitchText.rectTransform.offsetMin = new Vector2(28f, 10f);
        _modalYawPitchText.rectTransform.offsetMax = new Vector2(0f, 38f);

        _modalCursorCoordText = CreateTmp("CursorCoords", sheet.transform, 12f, FontStyles.Bold,
            new Color(0.24f, 0.14f, 0.07f, 1f), TextAlignmentOptions.MidlineRight, useUnderlay: false);
        _modalCursorCoordText.rectTransform.anchorMin = new Vector2(0.45f, 0f);
        _modalCursorCoordText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _modalCursorCoordText.rectTransform.offsetMin = new Vector2(0f, 10f);
        _modalCursorCoordText.rectTransform.offsetMax = new Vector2(-362f, 38f);

        // Sağ Yan Panel (Telemetri, Pin Oluşturucu ve Pin Listesi)
        GameObject sidePanel = CreatePanel("SidePanel", sheet.transform, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
        var sideRt = sidePanel.GetComponent<RectTransform>();
        sideRt.offsetMin = new Vector2(-346f, 24f);
        sideRt.offsetMax = new Vector2(-22f, -58f);

        _modalRaftStatsText = CreateTmp("RaftStats", sideRt, 12f, FontStyles.Normal,
            new Color(0.96f, 0.92f, 0.84f, 0.98f), TextAlignmentOptions.TopLeft, useUnderlay: true, wordWrap: true);
        _modalRaftStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _modalRaftStatsText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _modalRaftStatsText.rectTransform.offsetMin = new Vector2(14f, -86f);
        _modalRaftStatsText.rectTransform.offsetMax = new Vector2(-14f, -12f);

        BuildPinCreatorControls(sideRt);
        BuildPinListRows(sideRt);

        _modalRoot.SetActive(false);
    }

    private void BuildPinCreatorControls(RectTransform sideRt)
    {
        TextMeshProUGUI hdr = CreateTmp("NewPinHdr", sideRt, 12.2f, FontStyles.Bold,
            new Color(0.98f, 0.84f, 0.48f, 1f), TextAlignmentOptions.MidlineLeft, useUnderlay: true);
        hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
        hdr.rectTransform.offsetMin = new Vector2(14f, -116f);
        hdr.rectTransform.offsetMax = new Vector2(-14f, -92f);
        hdr.text = "Yeni Pin Ayarı (Haritaya Sol Tıkla)";

        var inputBg = CreatePanel("PinNameBox", sideRt, ParchmentProceduralArt.WoodInsetPanel,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(-28f, 30f));
        var textGo = new GameObject("InputText");
        textGo.transform.SetParent(inputBg.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        SetStretch(textRt, 8f, 8f, 2f, 2f);
        var inputText = textGo.AddComponent<TextMeshProUGUI>();
        if (_font != null) inputText.font = _font;
        inputText.fontSize = 12.2f;
        inputText.color = Color.white;

        var phGo = new GameObject("Placeholder");
        phGo.transform.SetParent(inputBg.transform, false);
        SetStretch(phGo.AddComponent<RectTransform>(), 8f, 8f, 2f, 2f);
        var phText = phGo.AddComponent<TextMeshProUGUI>();
        if (_font != null) phText.font = _font;
        phText.fontSize = 12f;
        phText.color = new Color(0.75f, 0.70f, 0.60f, 0.65f);
        phText.text = "Pin adı yaz (isteğe bağlı)...";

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
            rt.anchoredPosition = new Vector2(16f + (i * 48f), -158f);
            rt.sizeDelta = new Vector2(36f, 24f);
            var img = btnGo.AddComponent<Image>();
            img.sprite = ParchmentProceduralArt.WoodButtonSprite;
            img.color = new Color32(pal.R, pal.G, pal.B, 255);
            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(() => { _selectedPinColor = (byte)colorIdx; RefreshSelectionBorders(); });
            _colorSwatchBorders[i] = img;

            int iconIdx = i;
            var iconGo = new GameObject($"IconBtn_{i}");
            iconGo.transform.SetParent(sideRt, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 1f);
            irt.anchorMax = new Vector2(0f, 1f);
            irt.pivot = new Vector2(0f, 1f);
            irt.anchoredPosition = new Vector2(16f + (i * 48f), -190f);
            irt.sizeDelta = new Vector2(36f, 28f);
            var ibg = iconGo.AddComponent<Image>();
            ibg.sprite = ParchmentProceduralArt.WoodButtonSprite;
            _iconChoiceBorders[i] = ibg;

            var glyphGo = new GameObject("Glyph");
            glyphGo.transform.SetParent(irt, false);
            SetStretch(glyphGo.AddComponent<RectTransform>(), 5f, 5f, 4f, 4f);
            var gImg = glyphGo.AddComponent<Image>();
            gImg.sprite = ParchmentProceduralArt.PinSprites[i];
            gImg.preserveAspect = true;
            gImg.raycastTarget = false;

            var ibtn = iconGo.AddComponent<Button>();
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
        for (int i = 0; i < PinRowPoolCount; i++)
        {
            var rowGo = CreatePanel($"PinRow_{i}", sideRt, ParchmentProceduralArt.WoodInsetPanel,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -230f - (i * 36f)), new Vector2(-24f, 32f));

            var dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(rowGo.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(14f, 0f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            var dotImg = dotGo.AddComponent<Image>();
            dotImg.sprite = ParchmentProceduralArt.CircleMarkerSprite;

            TextMeshProUGUI titleTmp = CreateTmp("PinTitle", rowGo.transform, 11.2f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.MidlineLeft, useUnderlay: true);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            titleTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTmp.rectTransform.offsetMin = new Vector2(26f, 0f);
            titleTmp.rectTransform.offsetMax = new Vector2(-142f, 0f);

            TextMeshProUGUI distTmp = CreateTmp("PinDist", rowGo.transform, 10.6f, FontStyles.Normal,
                new Color(0.88f, 0.84f, 0.72f, 0.95f), TextAlignmentOptions.MidlineRight, useUnderlay: true);
            distTmp.rectTransform.anchorMin = new Vector2(1f, 0f);
            distTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            distTmp.rectTransform.offsetMin = new Vector2(-140f, 0f);
            distTmp.rectTransform.offsetMax = new Vector2(-94f, 0f);

            int capturedIdx = i;
            Button focusBtn = rowGo.AddComponent<Button>();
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
                        break;
                    }
                }
            });

            CreateUiButton("CompassBtn", rowGo.transform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(60f, 22f),
                "Pusula", out TextMeshProUGUI compLbl, () =>
                {
                    int pinId = _pinRows[capturedIdx].BoundPinId;
                    if (pinId > 0)
                    {
                        SeaChartWorldStore.ActiveState.Waypoints.ToggleCompassVisibility(pinId);
                        RefreshPinListRows(SeaChartWorldStore.ActiveState);
                        SeaChartWorldStore.SaveCurrentWorld();
                        SeaChartBridge.SyncAllPinsToCompass(SeaChartWorldStore.ActiveState);
                    }
                }, pivot: new Vector2(1f, 0.5f), fontSize: 9.2f);

            CreateUiButton("DelBtn", rowGo.transform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(24f, 22f),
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

            rowGo.SetActive(false);
            _pinRows[i] = new PinListRowSlot
            {
                Root = rowGo,
                ColorDot = dotImg,
                Title = titleTmp,
                Distance = distTmp,
                FocusButton = focusBtn,
                CompassToggleText = compLbl,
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

        TextMeshProUGUI lbl = CreateTmp("Lbl", rt, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Top, useUnderlay: true);
        lbl.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        lbl.rectTransform.pivot = new Vector2(0.5f, 1f);
        lbl.rectTransform.anchoredPosition = new Vector2(0f, -2f);
        lbl.rectTransform.sizeDelta = new Vector2(120f, 16f);

        go.SetActive(false);
        return new MarkerDotSlot { Root = go, Rect = rt, Icon = img, Label = lbl };
    }

    private void CreateUiButton(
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
        btn.onClick.AddListener(onClick);

        labelTmp = CreateTmp("Label", go.transform, fontSize, FontStyles.Bold,
            new Color(0.98f, 0.94f, 0.84f, 1f), TextAlignmentOptions.Center, useUnderlay: true);
        labelTmp.text = label;
        SetStretch(labelTmp.rectTransform, 4f, 4f, 1f, 1f);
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
                    if (!state.Fog.IsRevealed(absX, absZ))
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

                    if (_discoveredIslands.Count >= 18)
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

    private static bool IsChartableLandmarkType(ChunkPointType type)
    {
        int t = (int)type;
        // Boş nokta / sal enkazı / şamandıra dışındaki tüm küçük, büyük, ticaret ve hikâye adaları
        return t >= 1 && t <= 14;
    }

    private static bool IsStoryChunkPoint(ChunkPointType type)
    {
        int t = (int)type;
        return t >= 4 && t <= 14;
    }

    private static string ResolveIslandLabel(ChunkPointType type)
    {
        return (int)type switch
        {
            1 => "Küçük Ada",
            2 => "Büyük Ada",
            3 => "Ticaret Adası",
            4 => "Radyo Kulesi",
            5 => "Vasagatan",
            6 => "Balboa",
            7 => "Karavan Adası",
            8 => "Tangaroa",
            9 => "Varuna Noktası",
            10 => "Temperance",
            11 => "Utopia",
            _ => "Ada",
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
}
