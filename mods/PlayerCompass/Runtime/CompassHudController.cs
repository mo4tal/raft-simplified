using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using RaftSimplified.PlayerCompass.Configuration;
using RaftSimplified.PlayerCompass.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.PlayerCompass.Runtime;

/// <summary>
/// Ekranın üst-ortasında yer alan, sabit havuzlu (72 kadran yuvası + 16 hedef işaretleyici yuvası),
/// SDF TextMeshProUGUI tabanlı ve kare başına 0 Bayt GC tahsisli (0 B/frame) pusula HUD denetleyicisi.
/// </summary>
internal sealed class CompassHudController : MonoBehaviour
{
    private const int TapeSlotCount = 72; // 0°, 5°, 10° ... 355° (72 * 5° = 360°)
    private const int MarkerPoolSize = 24;

    // Vanilla Raft sıcak fildişi, parşömen, kuzey kehribar-altını ve okyanus turkuazı renk paleti
    private static readonly Color ColorWarmIvory = new(0.980f, 0.960f, 0.910f, 1.00f);
    private static readonly Color ColorNorthGold = new(0.965f, 0.785f, 0.420f, 1.00f);
    private static readonly Color ColorIntercardinal = new(0.935f, 0.905f, 0.835f, 0.94f);
    private static readonly Color ColorNumericTick = new(0.905f, 0.875f, 0.805f, 0.86f);
    private static readonly Color ColorMinorTick = new(0.890f, 0.855f, 0.780f, 0.36f);

    private static readonly Color ColorPlayerMarker = new(0.980f, 0.960f, 0.915f, 1.00f);
    private static readonly Color ColorRaftMarker = new(0.965f, 0.795f, 0.435f, 1.00f);
    private static readonly Color ColorRadarMarker = new(0.560f, 0.895f, 0.965f, 1.00f);
    private static readonly Color ColorQuickPingMarker = new(1.000f, 0.725f, 0.460f, 1.00f);

    private const float MarkerPipY = -17f;
    private const float MarkerLabelBaseY = -23f;

    private struct TapeTickSlot
    {
        public int Degree;
        public CompassTickKind Kind;
        public GameObject GameObject;
        public RectTransform Rect;
        public Graphic Graphic;
        public TextMeshProUGUI? LabelText;
        public Color BaseColor;
        public float BaseY;
        public bool IsActive;
        public float LastX;
        public float LastAlpha;
    }

    private sealed class MarkerWidget
    {
        public GameObject RootObject = null!;
        public GameObject PipObject = null!;
        public RectTransform PipRect = null!;
        public Image PipImage = null!;
        public RectTransform LabelRect = null!;
        public TextMeshProUGUI NameText = null!;
        public TextMeshProUGUI DistanceText = null!;

        public bool IsActive;
        public CompassMarkerKind LastKind = (CompassMarkerKind)255;
        public byte LastCustomIconVariant = 255;
        public string? LastBoundLabel;
        public int LastDistanceBucket = -1;
        public float LastAnchorX = float.NaN;
        public float LastLabelX = float.NaN;
        public float LastLabelY = float.NaN;
        public Color32 LastTint;
        public float LastAlpha = -1f;
    }

    internal static CompassHudController? Instance { get; private set; }

    private readonly TapeTickSlot[] _tapeSlots = new TapeTickSlot[TapeSlotCount];
    private readonly MarkerWidget[] _markerPool = new MarkerWidget[MarkerPoolSize];
    private readonly MarkerLayoutItem[] _layoutBuffer = new MarkerLayoutItem[MarkerPoolSize];
    private readonly CompassExternalMarkerApi.ExternalPinEntry[] _externalPinBuffer =
        new CompassExternalMarkerApi.ExternalPinEntry[CompassExternalMarkerApi.MaxCustomPins];

    private const string SeaChartPluginGuid = "com.mo4tal.raft.sea-chart";
    private const string BarrelLootPluginGuid = "com.mo4tal.raft.barrel-loot-boost";

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GameObject? _hudRoot;
    private RectTransform? _hudRootRect;
    private Image? _backdropImage;
    private RectTransform? _backdropRect;
    private RectTransform? _tapeRect;
    private RectTransform? _markersRect;
    private Image? _pointerImage;
    private TextMeshProUGUI? _headingText;

    // Cozunurluk & yan HUD koridor olcum onbellegi (0 B/frame)
    private readonly Vector3[] _cornerScratch = new Vector3[4];
    private RectTransform? _cachedSeaChartMinimapRect;
    private RectTransform? _cachedBarrelBadgeRect;
    private RectTransform? _cachedBarrelToastRect;
    private float _nextExternalProbeTime;
    private float _cachedLeftReservePx = 24f;
    private float _cachedRightReservePx = 24f;
    private int _lastLayoutScreenW = -1;
    private int _lastLayoutScreenH = -1;
    private float _lastLayoutCanvasW = -1f;
    private float _lastLayoutReqWidth = -1f;
    private float _lastLayoutReqScale = -1f;
    private CompassCorridorLayout _cachedCorridorLayout = new(740f, 1f, 1044f);
    private bool _externalPluginCheckDone;
    private bool _hasSeaChartMod;
    private bool _hasBarrelLootMod;
    private bool _seaChartModalProbeDone;
    private Func<bool>? _seaChartModalOpenFn;

    private bool _isUiBuilt;
    private bool _hudRootActive;
    private bool _userToggledVisible = true;
    private bool _lastLanguageWasTurkish = true;
    private int _lastHeadingBucket = -1;
    private float _lastAppliedScale = -1f;
    private float _lastAppliedTopOffset = -999f;
    private float _lastAppliedWidth = -1f;
    private float _lastAppliedOpacity = -1f;
    private bool _lastBackdropVisible = true;

    private RaftMarkerHysteresis _raftHysteresis;

    // Kişisel Quick-Ping durumu (WorldShift korumalı)
    private bool _hasQuickPing;
    private Vector3 _quickPingWorldPos;

    // 0.20 sn aralıklı sıfır-tahsisli Reciever radar hedefi önbelleği
    private float _nextReceiverScanTime;
    private bool _hasReceiverTarget;
    private Vector3 _cachedReceiverWorldPos;
    private int _cachedReceiverChunkPointType;

    public static void EnsureCreated()
    {
        if (Instance != null)
        {
            return;
        }

        var host = new GameObject("RaftSimplified_PlayerCompass_HUD")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<CompassHudController>();
        Instance.hideFlags |= HideFlags.HideAndDontSave;
    }

    public static void DestroyIfQuitting()
    {
        if (Instance != null)
        {
            if (Instance.gameObject != null)
            {
                Destroy(Instance.gameObject);
            }

            Instance = null;
        }

        CompassProceduralSprites.ReleaseAll();
        CompassFontManager.ReleaseOnApplicationQuit();
    }

    public void OnWorldShift(Vector3 shift)
    {
        var horizontalShift = new Vector3(shift.x, 0f, shift.z);
        if (_hasQuickPing)
        {
            _quickPingWorldPos -= horizontalShift;
        }

        if (_hasReceiverTarget)
        {
            _cachedReceiverWorldPos -= horizontalShift;
        }

        CompassExternalMarkerApi.ApplyWorldShift(shift.x, shift.z);
    }

    public void ResetSessionState()
    {
        _raftHysteresis.Reset();
        _hasQuickPing = false;
        _hasReceiverTarget = false;
        _nextReceiverScanTime = 0f;
        _lastHeadingBucket = -1;
        CompassExternalMarkerApi.ClearAllPins();
        CrewEmergencyBridge.ResetSession();
        SetHudRootVisible(false);
    }

    private void Awake()
    {
        if (Instance != null && !ReferenceEquals(Instance, this))
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void LateUpdate()
    {
        PlayerCompassConfig? cfg = Plugin.Settings;
        if (cfg == null)
        {
            SetHudRootVisible(false);
            return;
        }

        CachedCompassSettings cached = cfg.Cached;
        if (!cached.Enabled)
        {
            SetHudRootVisible(false);
            return;
        }

        HandleHotkeys(in cached);

        if (!ShouldDisplayCompass(in cached, out Network_Player? localPlayer, out Transform? camTransform))
        {
            SetHudRootVisible(false);
            return;
        }

        if (!_isUiBuilt && !TryBuildCompassHierarchy(cfg))
        {
            return;
        }

        SetHudRootVisible(true);
        CompassCorridorLayout corridor = ResolveSafeCompassLayoutCached(cached.CompassWidth, cached.CompassScale);
        SyncLayoutAndStyleIfChanged(in cached, in corridor);

        Vector3 forward = camTransform!.forward;
        Vector3 up = camTransform.up;
        float heading = CompassMath.ComputeHeadingFromVectors(forward.x, forward.y, forward.z, up.x, up.z);

        UpdateTopHeadingReadout(heading);

        float halfWidth = MathF.Max(150f, corridor.SafeTapeWidth * 0.5f);
        float halfSpan = MathF.Max(45f, cached.VisibleAngleSpan * 0.5f);
        float globalOpacity = cached.CompassOpacity;
        bool showMinor = cached.ShowMinorFiveDegreeTicks;

        UpdateCompassTape(heading, halfSpan, halfWidth, globalOpacity, showMinor);
        UpdateWaypoints(in cached, localPlayer!, camTransform, heading, halfSpan, halfWidth, globalOpacity);
    }

    private CompassCorridorLayout ResolveSafeCompassLayoutCached(float requestedWidth, float requestedScale)
    {
        if (_canvas == null || _canvasRect == null)
        {
            return new CompassCorridorLayout(requestedWidth, requestedScale, 1920f);
        }

        if (!_externalPluginCheckDone)
        {
            _externalPluginCheckDone = true;
            _hasSeaChartMod = Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(SeaChartPluginGuid);
            _hasBarrelLootMod = Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(BarrelLootPluginGuid);
            _cachedLeftReservePx = _hasSeaChartMod ? CompassMath.DefaultLeftReservePx : 24f;
            _cachedRightReservePx = _hasBarrelLootMod ? CompassMath.DefaultRightReservePx : 24f;
        }

        Rect canvasLocalRect = _canvasRect.rect;
        float canvasW = canvasLocalRect.width > 10f
            ? canvasLocalRect.width
            : (Screen.width / Mathf.Max(0.01f, _canvas.scaleFactor));

        float now = Time.unscaledTime;
        bool screenOrConfigChanged =
            Screen.width != _lastLayoutScreenW ||
            Screen.height != _lastLayoutScreenH ||
            MathF.Abs(canvasW - _lastLayoutCanvasW) > 0.5f ||
            MathF.Abs(requestedWidth - _lastLayoutReqWidth) > 0.5f ||
            MathF.Abs(requestedScale - _lastLayoutReqScale) > 0.002f;

        if (!screenOrConfigChanged && now < _nextExternalProbeTime)
        {
            return _cachedCorridorLayout;
        }

        _nextExternalProbeTime = now + 1.0f;
        RefreshExternalSideReserves(canvasLocalRect, canvasW);

        _lastLayoutScreenW = Screen.width;
        _lastLayoutScreenH = Screen.height;
        _lastLayoutCanvasW = canvasW;
        _lastLayoutReqWidth = requestedWidth;
        _lastLayoutReqScale = requestedScale;

        _cachedCorridorLayout = CompassMath.ResolveSafeCompassLayout(
            requestedWidth: requestedWidth,
            scale: requestedScale,
            canvasWidth: canvasW,
            leftReservedPx: _cachedLeftReservePx,
            rightReservedPx: _cachedRightReservePx,
            vignetteExtraPx: CompassMath.VignetteExtraWidthPx);

        return _cachedCorridorLayout;
    }

    private void RefreshExternalSideReserves(Rect canvasLocalRect, float canvasW)
    {
        const float MinBaseReserve = 24f;
        const float SafetyGap = 16f;

        if (_hasSeaChartMod)
        {
            if (_cachedSeaChartMinimapRect == null)
            {
                GameObject? go = GameObject.Find("SeaChart_MinimapRoot");
                if (go != null)
                {
                    _cachedSeaChartMinimapRect = go.GetComponent<RectTransform>();
                }
            }

            if (_cachedSeaChartMinimapRect != null)
            {
                if (_cachedSeaChartMinimapRect.gameObject.activeInHierarchy &&
                    TryMeasureRectInCanvas(_cachedSeaChartMinimapRect, canvasLocalRect, out float minX, out float maxX, out _, out float maxY))
                {
                    // Yalnizca sol ust bolgede duruyorsa orta-ust pusuladan yer ayir (BottomLeft/BottomRight ise cakisma olmaz)
                    bool inTopHalf = maxY > (canvasLocalRect.height * 0.45f);
                    bool inLeftHalf = minX < (canvasW * 0.45f);
                    _cachedLeftReservePx = (inTopHalf && inLeftHalf) ? MathF.Max(MinBaseReserve, maxX + SafetyGap) : MinBaseReserve;
                }
                else
                {
                    // Kullanici F10 ile minimapi gizlediyse sol ust serbest kalir
                    _cachedLeftReservePx = MinBaseReserve;
                }
            }
            else
            {
                _cachedLeftReservePx = CompassMath.DefaultLeftReservePx;
            }
        }
        else
        {
            _cachedLeftReservePx = MinBaseReserve;
        }

        if (_hasBarrelLootMod)
        {
            if (_cachedBarrelBadgeRect == null)
            {
                GameObject? go = GameObject.Find("CompactHudBadge");
                if (go != null)
                {
                    _cachedBarrelBadgeRect = go.GetComponent<RectTransform>();
                }
            }

            if (_cachedBarrelToastRect == null)
            {
                GameObject? go = GameObject.Find("TopRightToastStack");
                if (go != null)
                {
                    _cachedBarrelToastRect = go.GetComponent<RectTransform>();
                }
            }

            float rightReserve = MinBaseReserve;
            if (_cachedBarrelBadgeRect != null &&
                _cachedBarrelBadgeRect.gameObject.activeInHierarchy &&
                TryMeasureRectInCanvas(_cachedBarrelBadgeRect, canvasLocalRect, out float bMinX, out _, out _, out _))
            {
                rightReserve = MathF.Max(rightReserve, (canvasW - bMinX) + SafetyGap);
            }

            if (_cachedBarrelToastRect != null &&
                _cachedBarrelToastRect.gameObject.activeInHierarchy &&
                TryMeasureRectInCanvas(_cachedBarrelToastRect, canvasLocalRect, out float tMinX, out _, out _, out _))
            {
                rightReserve = MathF.Max(rightReserve, (canvasW - tMinX) + SafetyGap);
            }

            // Toast gelip giderken pusula genisliginin titrememesi icin aktif degilken bile dar ekran dostu alt koruma koru
            if (rightReserve <= MinBaseReserve + 1f && _cachedBarrelBadgeRect == null)
            {
                rightReserve = CompassMath.DefaultRightReservePx;
            }
            else if (rightReserve <= MinBaseReserve + 1f && _cachedBarrelBadgeRect != null && !_cachedBarrelBadgeRect.gameObject.activeInHierarchy)
            {
                // F8 gizli ama toast yigini sag ustte gorunebilir: toast alani olculuyorsa veya minimum yedek
                if (_cachedBarrelToastRect != null &&
                    TryMeasureRectInCanvas(_cachedBarrelToastRect, canvasLocalRect, out float tFallbackMinX, out _, out _, out _))
                {
                    rightReserve = MathF.Max(rightReserve, (canvasW - tFallbackMinX) + SafetyGap);
                }
            }

            _cachedRightReservePx = rightReserve;
        }
        else
        {
            _cachedRightReservePx = MinBaseReserve;
        }
    }

    private bool TryMeasureRectInCanvas(
        RectTransform target,
        Rect canvasLocalRect,
        out float minXFromLeft,
        out float maxXFromLeft,
        out float minYFromBottom,
        out float maxYFromBottom)
    {
        minXFromLeft = 0f;
        maxXFromLeft = 0f;
        minYFromBottom = 0f;
        maxYFromBottom = 0f;

        if (_canvasRect == null)
        {
            return false;
        }

        target.GetWorldCorners(_cornerScratch);
        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;

        for (int i = 0; i < 4; i++)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, _cornerScratch[i], null, out Vector2 pt))
            {
                continue;
            }

            if (pt.x < minX) minX = pt.x;
            if (pt.x > maxX) maxX = pt.x;
            if (pt.y < minY) minY = pt.y;
            if (pt.y > maxY) maxY = pt.y;
        }

        if (maxX <= minX || maxY <= minY)
        {
            return false;
        }

        minXFromLeft = minX - canvasLocalRect.xMin;
        maxXFromLeft = maxX - canvasLocalRect.xMin;
        minYFromBottom = minY - canvasLocalRect.yMin;
        maxYFromBottom = maxY - canvasLocalRect.yMin;
        return true;
    }

    private void HandleHotkeys(in CachedCompassSettings cfg)
    {
        if (Raft_Network.InMenuScene ||
            LoadSceneManager.IsLoadingScene ||
            ChatTextFieldController.IsChatWindowSelected ||
            KeybindInterface.AssigningKey ||
            CanvasHelper.ActiveMenu == MenuType.PauseMenu ||
            CanvasHelper.ActiveMenu == MenuType.TextWriter)
        {
            return;
        }

        KeyCode toggleKey = cfg.ToggleCompassKey;
        if (toggleKey != KeyCode.None && Input.GetKeyDown(toggleKey))
        {
            _userToggledVisible = !_userToggledVisible;
        }

        KeyCode pingKey = cfg.QuickPingKey;
        if (pingKey != KeyCode.None &&
            CanvasHelper.ActiveMenu == MenuType.None &&
            Input.GetKeyDown(pingKey))
        {
            TryHandleQuickPingInput(in cfg, pingKey);
        }
    }

    private void TryHandleQuickPingInput(in CachedCompassSettings cfg, KeyCode pingKey)
    {
        Network_Player? localPlayer = ResolveLocalPlayer();
        Transform? cam = ResolveCameraTransform(localPlayer);
        if (localPlayer == null || cam == null)
        {
            return;
        }

        // Mouse2 (orta tuş) atanmışsa ve oyuncunun elinde aktif Çekiç/BlockCreator varsa vanilla BlockPick ile çakışma!
        if (pingKey == KeyCode.Mouse2 &&
            localPlayer.BlockCreator != null &&
            localPlayer.BlockCreator.selectedBlock != null)
        {
            return;
        }

        if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            _hasQuickPing = false;
            return;
        }

        Vector3 origin = cam.position;
        Vector3 dir = cam.forward;

        // Mevcut işarete doğrudan bakarken tekrar basılırsa işareti kaldır
        if (_hasQuickPing)
        {
            Vector3 toExisting = _quickPingWorldPos - origin;
            float sq = toExisting.sqrMagnitude;
            if (sq > 0.25f)
            {
                float dot = Vector3.Dot(dir, toExisting / MathF.Sqrt(sq));
                if (dot >= 0.996f) // ~5 derece koni içi
                {
                    _hasQuickPing = false;
                    return;
                }
            }
        }

        float maxDist = Mathf.Clamp(cfg.QuickPingMaxDistance, 50f, 4000f);
        if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            _quickPingWorldPos = hit.point;
            _hasQuickPing = true;
            return;
        }

        // Fiziksel collider yoksa (uzak ufuk/deniz yüzeyi) y = 0 su düzlemi kesişimine işaret bırak
        if (dir.y < -0.015f && origin.y > 0f)
        {
            float t = -origin.y / dir.y;
            if (t > 2f && t <= maxDist)
            {
                _quickPingWorldPos = origin + (dir * t);
                _hasQuickPing = true;
                return;
            }
        }

        _hasQuickPing = false;
    }

    private bool ShouldDisplayCompass(
        in CachedCompassSettings cfg,
        out Network_Player? localPlayer,
        out Transform? camTransform)
    {
        localPlayer = null;
        camTransform = null;

        if (!_userToggledVisible)
        {
            return false;
        }

        if (Raft_Network.InMenuScene ||
            LoadSceneManager.IsLoadingScene ||
            LoadSceneManager.IsLoadingLobbyScene ||
            !LoadSceneManager.IsGameSceneLoaded ||
            GameManager.IsLeavingGame ||
            GameManager.IsQuittingGame)
        {
            return false;
        }

        CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
        if (ch != null && !ch.UIState)
        {
            // Oyuncu vanilla HUD gizleme tuşuna bastıysa pusula da saygıyla gizlenir
            return false;
        }

        MenuType activeMenu = CanvasHelper.ActiveMenu;
        if (activeMenu == MenuType.PauseMenu || activeMenu == MenuType.Cutscene || activeMenu == MenuType.DeathMenu || IsSeaChartModalOpen())
        {
            return false;
        }

        // Envanter/Üretim ekranında SelectedRecipeBox açıksa üst orta pusula şeridiyle çakışmaması için gizle
        if (activeMenu == MenuType.Inventory)
        {
            CraftingMenu? cm = ComponentManager<CraftingMenu>.Value;
            if (cm != null && cm.gameObject.activeInHierarchy)
            {
                return false;
            }
        }

        if (cfg.HideWhenMenuOpen && activeMenu != MenuType.None && activeMenu != MenuType.ChatField)
        {
            return false;
        }

        localPlayer = ResolveLocalPlayer();
        if (localPlayer == null || Player.LocalPlayerIsDead)
        {
            return false;
        }

        camTransform = ResolveCameraTransform(localPlayer);
        return camTransform != null;
    }

    private bool IsSeaChartModalOpen()
    {
        if (!_seaChartModalProbeDone && Raft_Network.WorldHasBeenRecieved)
        {
            _seaChartModalProbeDone = true;
            try
            {
                Type? t = HarmonyLib.AccessTools.TypeByName("RaftSimplified.SeaChart.Runtime.SeaChartHudAndModalController");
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

    private static Network_Player? ResolveLocalPlayer()
    {
        Network_Player? player = ComponentManager<Network_Player>.Value;
        if (player != null)
        {
            return player;
        }

        Raft_Network? net = ComponentManager<Raft_Network>.Value;
        return net != null ? net.GetLocalPlayer() : null;
    }

    private static Transform? ResolveCameraTransform(Network_Player? localPlayer)
    {
        if (localPlayer != null)
        {
            if (localPlayer.UsingNoclip && localPlayer.flightCamera != null)
            {
                return localPlayer.flightCamera.transform;
            }

            if (localPlayer.CameraTransform != null)
            {
                return localPlayer.CameraTransform;
            }
        }

        if (Network_Player.LocalPlayerCameraTransform != null)
        {
            return Network_Player.LocalPlayerCameraTransform;
        }

        Camera? mainCam = Camera.main;
        return mainCam != null ? mainCam.transform : null;
    }

    private bool TryBuildCompassHierarchy(PlayerCompassConfig cfg)
    {
        TMP_FontAsset? fontAsset = CompassFontManager.GetOrCreateCrispFont(out Material? shadowMat);
        if (fontAsset == null)
        {
            return false;
        }

        CompassProceduralSprites.EnsureInitialized();

        _canvas = gameObject.GetComponent<Canvas>();
        if (_canvas == null)
        {
            _canvas = gameObject.AddComponent<Canvas>();
        }

        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.pixelPerfect = false;
        _canvas.sortingOrder = 15;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        CanvasScaler? scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = gameObject.AddComponent<CanvasScaler>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        _hudRoot = new GameObject("CompassRoot")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        _hudRoot.transform.SetParent(transform, false);
        _hudRootRect = _hudRoot.AddComponent<RectTransform>();
        _hudRootRect.anchorMin = new Vector2(0.5f, 1f);
        _hudRootRect.anchorMax = new Vector2(0.5f, 1f);
        _hudRootRect.pivot = new Vector2(0.5f, 1f);
        _hudRootRect.sizeDelta = new Vector2(cfg.CompassWidth.Value, 96f);

        // 1) İsteğe bağlı ultra-hafif sıcak ahşap/kömür arka plan vinyet şeridi
        var backdropGo = new GameObject("VignetteStrip")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        backdropGo.transform.SetParent(_hudRoot.transform, false);
        _backdropRect = backdropGo.AddComponent<RectTransform>();
        _backdropRect.anchorMin = new Vector2(0.5f, 1f);
        _backdropRect.anchorMax = new Vector2(0.5f, 1f);
        _backdropRect.pivot = new Vector2(0.5f, 0.5f);
        _backdropRect.anchoredPosition = new Vector2(0f, -49f);
        _backdropRect.sizeDelta = new Vector2(cfg.CompassWidth.Value + 90f, 38f);

        _backdropImage = backdropGo.AddComponent<Image>();
        _backdropImage.sprite = CompassProceduralSprites.VignetteStrip;
        _backdropImage.raycastTarget = false;
        _backdropImage.color = Color.white;

        // 2) Üst tam sayı kerteriz derecesi (örn. "170")
        var headingGo = new GameObject("HeadingReadout")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        headingGo.transform.SetParent(_hudRoot.transform, false);
        RectTransform headingRt = headingGo.AddComponent<RectTransform>();
        headingRt.anchorMin = new Vector2(0.5f, 1f);
        headingRt.anchorMax = new Vector2(0.5f, 1f);
        headingRt.pivot = new Vector2(0.5f, 1f);
        headingRt.anchoredPosition = new Vector2(0f, 0f);
        headingRt.sizeDelta = new Vector2(96f, 26f);

        _headingText = ConfigureTmpText(
            headingGo.AddComponent<TextMeshProUGUI>(),
            fontAsset,
            shadowMat,
            fontSize: 21f,
            style: FontStyles.Bold,
            color: ColorWarmIvory);

        // 3) Merkez aşağı ok (▼) — "170" göstergesinin hemen altında
        var pointerGo = new GameObject("CenterPointer")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        pointerGo.transform.SetParent(_hudRoot.transform, false);
        RectTransform pointerRt = pointerGo.AddComponent<RectTransform>();
        pointerRt.anchorMin = new Vector2(0.5f, 1f);
        pointerRt.anchorMax = new Vector2(0.5f, 1f);
        pointerRt.pivot = new Vector2(0.5f, 0.5f);
        pointerRt.anchoredPosition = new Vector2(0f, -27.5f);
        pointerRt.sizeDelta = new Vector2(14f, 10.5f);

        _pointerImage = pointerGo.AddComponent<Image>();
        _pointerImage.sprite = CompassProceduralSprites.DownwardPointer;
        _pointerImage.raycastTarget = false;
        _pointerImage.color = ColorWarmIvory;

        // 4) Kayar pusula şeridi kapsayıcısı (y = -49f merkezli)
        var tapeContainer = new GameObject("CompassTape")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        tapeContainer.transform.SetParent(_hudRoot.transform, false);
        RectTransform tapeRt = tapeContainer.AddComponent<RectTransform>();
        tapeRt.anchorMin = new Vector2(0.5f, 1f);
        tapeRt.anchorMax = new Vector2(0.5f, 1f);
        tapeRt.pivot = new Vector2(0.5f, 0.5f);
        tapeRt.anchoredPosition = new Vector2(0f, -49f);
        tapeRt.sizeDelta = new Vector2(cfg.CompassWidth.Value, 32f);
        _tapeRect = tapeRt;

        bool useTurkish = cfg.UseTurkishDirections.Value;
        _lastLanguageWasTurkish = useTurkish;

        for (int i = 0; i < TapeSlotCount; i++)
        {
            int degree = i * 5;
            CompassTickKind kind = CompassMath.ClassifyTickKind(degree);
            _tapeSlots[i] = CreateTapeSlot(tapeContainer.transform, degree, kind, useTurkish, fontAsset, shadowMat);
        }

        // 5) Dinamik hedef işaretleyicileri kapsayıcısı (şeridin hemen altında)
        var markersContainer = new GameObject("WaypointMarkers")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        markersContainer.transform.SetParent(_hudRoot.transform, false);
        RectTransform markersRt = markersContainer.AddComponent<RectTransform>();
        markersRt.anchorMin = new Vector2(0.5f, 1f);
        markersRt.anchorMax = new Vector2(0.5f, 1f);
        markersRt.pivot = new Vector2(0.5f, 1f);
        markersRt.anchoredPosition = new Vector2(0f, -49f);
        markersRt.sizeDelta = new Vector2(cfg.CompassWidth.Value, 90f);
        _markersRect = markersRt;

        for (int i = 0; i < MarkerPoolSize; i++)
        {
            _markerPool[i] = CreateMarkerWidget(markersContainer.transform, i, fontAsset, shadowMat);
        }

        _hudRootActive = true;
        _isUiBuilt = true;
        return true;
    }

    private static TapeTickSlot CreateTapeSlot(
        Transform parent,
        int degree,
        CompassTickKind kind,
        bool useTurkish,
        TMP_FontAsset fontAsset,
        Material? shadowMat)
    {
        var go = new GameObject("Tick_" + CompassStringTable.GetHeadingByBucket(degree))
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        if (kind == CompassTickKind.MinorFiveDegree)
        {
            rt.sizeDelta = new Vector2(4.5f, 9f);
            Image tickImg = go.AddComponent<Image>();
            tickImg.sprite = CompassProceduralSprites.MinorTick;
            tickImg.raycastTarget = false;
            tickImg.color = ColorMinorTick;
            go.SetActive(false);

            return new TapeTickSlot
            {
                Degree = degree,
                Kind = kind,
                GameObject = go,
                Rect = rt,
                Graphic = tickImg,
                LabelText = null,
                BaseColor = ColorMinorTick,
                BaseY = -1f,
                IsActive = false,
                LastX = float.NaN,
                LastAlpha = -1f,
            };
        }

        float fontSize;
        FontStyles fontStyle;
        Color baseColor;

        switch (kind)
        {
            case CompassTickKind.NorthCardinal:
                fontSize = 23.5f;
                fontStyle = FontStyles.Bold;
                baseColor = ColorNorthGold;
                rt.sizeDelta = new Vector2(44f, 30f);
                break;
            case CompassTickKind.Cardinal:
                fontSize = 22.5f;
                fontStyle = FontStyles.Bold;
                baseColor = ColorWarmIvory;
                rt.sizeDelta = new Vector2(44f, 30f);
                break;
            case CompassTickKind.Intercardinal:
                fontSize = 15.5f;
                fontStyle = FontStyles.Bold;
                baseColor = ColorIntercardinal;
                rt.sizeDelta = new Vector2(48f, 26f);
                break;
            default:
                fontSize = 13.0f;
                fontStyle = FontStyles.Bold;
                baseColor = ColorNumericTick;
                rt.sizeDelta = new Vector2(42f, 24f);
                break;
        }

        TextMeshProUGUI tmp = ConfigureTmpText(
            go.AddComponent<TextMeshProUGUI>(),
            fontAsset,
            shadowMat,
            fontSize,
            fontStyle,
            baseColor);
        tmp.text = CompassStringTable.GetMajorTickLabel(degree, useTurkish);
        go.SetActive(false);

        return new TapeTickSlot
        {
            Degree = degree,
            Kind = kind,
            GameObject = go,
            Rect = rt,
            Graphic = tmp,
            LabelText = tmp,
            BaseColor = baseColor,
            BaseY = 0f,
            IsActive = false,
            LastX = float.NaN,
            LastAlpha = -1f,
        };
    }

    private static MarkerWidget CreateMarkerWidget(
        Transform parent,
        int index,
        TMP_FontAsset fontAsset,
        Material? shadowMat)
    {
        var root = new GameObject("Waypoint_" + CompassStringTable.GetHeadingByBucket(index))
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        root.transform.SetParent(parent, false);
        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 1f);
        rootRt.anchorMax = new Vector2(0.5f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = Vector2.zero;
        rootRt.sizeDelta = Vector2.zero;

        // Şerit hizasındaki hassas kerteriz oku/pip
        var pipGo = new GameObject("Pip")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        pipGo.transform.SetParent(root.transform, false);
        RectTransform pipRt = pipGo.AddComponent<RectTransform>();
        pipRt.anchorMin = new Vector2(0.5f, 1f);
        pipRt.anchorMax = new Vector2(0.5f, 1f);
        pipRt.pivot = new Vector2(0.5f, 0.5f);
        pipRt.sizeDelta = new Vector2(9.5f, 8.5f);

        Image pipImg = pipGo.AddComponent<Image>();
        pipImg.sprite = CompassProceduralSprites.PlayerChevron;
        pipImg.raycastTarget = false;

        // İsim (üst satır) + Mesafe (alt satır, kalın) kapsayıcısı — referans görselle birebir aynı düzen!
        var labelGo = new GameObject("LabelBlock")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        labelGo.transform.SetParent(root.transform, false);
        RectTransform labelRt = labelGo.AddComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0.5f, 1f);
        labelRt.anchorMax = new Vector2(0.5f, 1f);
        labelRt.pivot = new Vector2(0.5f, 1f);
        labelRt.sizeDelta = new Vector2(136f, 36f);

        var nameGo = new GameObject("Name")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        nameGo.transform.SetParent(labelGo.transform, false);
        RectTransform nameRt = nameGo.AddComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0.5f, 1f);
        nameRt.anchorMax = new Vector2(0.5f, 1f);
        nameRt.pivot = new Vector2(0.5f, 1f);
        nameRt.anchoredPosition = new Vector2(0f, 0f);
        nameRt.sizeDelta = new Vector2(136f, 18f);

        TextMeshProUGUI nameTmp = ConfigureTmpText(
            nameGo.AddComponent<TextMeshProUGUI>(),
            fontAsset,
            shadowMat,
            fontSize: 13.5f,
            style: FontStyles.Normal,
            color: ColorPlayerMarker);
        nameTmp.overflowMode = TextOverflowModes.Ellipsis;

        var distGo = new GameObject("Distance")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        distGo.transform.SetParent(labelGo.transform, false);
        RectTransform distRt = distGo.AddComponent<RectTransform>();
        distRt.anchorMin = new Vector2(0.5f, 1f);
        distRt.anchorMax = new Vector2(0.5f, 1f);
        distRt.pivot = new Vector2(0.5f, 1f);
        distRt.anchoredPosition = new Vector2(0f, -15.5f);
        distRt.sizeDelta = new Vector2(96f, 18f);

        TextMeshProUGUI distTmp = ConfigureTmpText(
            distGo.AddComponent<TextMeshProUGUI>(),
            fontAsset,
            shadowMat,
            fontSize: 14.0f,
            style: FontStyles.Bold,
            color: ColorPlayerMarker);

        root.SetActive(false);

        return new MarkerWidget
        {
            RootObject = root,
            PipObject = pipGo,
            PipRect = pipRt,
            PipImage = pipImg,
            LabelRect = labelRt,
            NameText = nameTmp,
            DistanceText = distTmp,
            IsActive = false,
        };
    }

    private static TextMeshProUGUI ConfigureTmpText(
        TextMeshProUGUI tmp,
        TMP_FontAsset fontAsset,
        Material? shadowMaterial,
        float fontSize,
        FontStyles style,
        Color color)
    {
        tmp.font = fontAsset;
        if (shadowMaterial != null)
        {
            tmp.fontSharedMaterial = shadowMaterial;
        }

        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.extraPadding = true;
        return tmp;
    }

    private void SyncLayoutAndStyleIfChanged(in CachedCompassSettings cfg, in CompassCorridorLayout corridor)
    {
        float scale = corridor.SafeScale;
        float topOffset = cfg.TopOffset;
        float width = corridor.SafeTapeWidth;
        float opacity = cfg.CompassOpacity;
        bool showBackdrop = cfg.ShowBackdropStrip;
        bool useTurkish = cfg.UseTurkishDirections;

        if (_hudRootRect != null)
        {
            if (MathF.Abs(scale - _lastAppliedScale) > 0.001f)
            {
                _hudRootRect.localScale = new Vector3(scale, scale, 1f);
                _lastAppliedScale = scale;
            }

            if (MathF.Abs(topOffset - _lastAppliedTopOffset) > 0.05f)
            {
                _hudRootRect.anchoredPosition = new Vector2(0f, -topOffset);
                _lastAppliedTopOffset = topOffset;
            }

            if (MathF.Abs(width - _lastAppliedWidth) > 0.5f)
            {
                _hudRootRect.sizeDelta = new Vector2(width, 96f);
                if (_backdropRect != null)
                {
                    _backdropRect.sizeDelta = new Vector2(width + CompassMath.VignetteExtraWidthPx, 38f);
                }

                if (_tapeRect != null)
                {
                    _tapeRect.sizeDelta = new Vector2(width, 32f);
                }

                if (_markersRect != null)
                {
                    _markersRect.sizeDelta = new Vector2(width, 90f);
                }

                _lastAppliedWidth = width;
            }
        }

        if (_backdropImage != null && showBackdrop != _lastBackdropVisible)
        {
            _backdropImage.gameObject.SetActive(showBackdrop);
            _lastBackdropVisible = showBackdrop;
        }

        if (MathF.Abs(opacity - _lastAppliedOpacity) > 0.002f)
        {
            if (_headingText != null)
            {
                _headingText.color = WithAlpha(ColorWarmIvory, opacity);
            }

            if (_pointerImage != null)
            {
                _pointerImage.color = WithAlpha(ColorWarmIvory, opacity);
            }

            if (_backdropImage != null)
            {
                _backdropImage.color = new Color(1f, 1f, 1f, opacity);
            }

            _lastAppliedOpacity = opacity;
        }

        if (useTurkish != _lastLanguageWasTurkish)
        {
            for (int i = 0; i < TapeSlotCount; i++)
            {
                TextMeshProUGUI? lbl = _tapeSlots[i].LabelText;
                if (lbl != null)
                {
                    lbl.text = CompassStringTable.GetMajorTickLabel(_tapeSlots[i].Degree, useTurkish);
                }
            }

            _lastLanguageWasTurkish = useTurkish;
        }
    }

    private void UpdateTopHeadingReadout(float headingDegrees)
    {
        int bucket = CompassMath.HeadingToDisplayBucket(headingDegrees);
        if (bucket != _lastHeadingBucket && _headingText != null)
        {
            _headingText.text = CompassStringTable.GetHeadingByBucket(bucket);
            _lastHeadingBucket = bucket;
        }
    }

    private void UpdateCompassTape(
        float headingDegrees,
        float halfSpanDegrees,
        float halfWidthPx,
        float globalOpacity,
        bool showMinorTicks)
    {
        for (int i = 0; i < TapeSlotCount; i++)
        {
            ref TapeTickSlot slot = ref _tapeSlots[i];
            if (!showMinorTicks && slot.Kind == CompassTickKind.MinorFiveDegree)
            {
                if (slot.IsActive)
                {
                    slot.GameObject.SetActive(false);
                    slot.IsActive = false;
                }

                continue;
            }

            float delta = CompassMath.ShortestSignedDeltaDegrees(headingDegrees, slot.Degree);
            float normAbs = MathF.Abs(delta) / halfSpanDegrees;

            if (normAbs >= 1f)
            {
                if (slot.IsActive)
                {
                    slot.GameObject.SetActive(false);
                    slot.IsActive = false;
                }

                continue;
            }

            float edgeAlpha = CompassMath.ComputeEdgeAlpha(normAbs, fadeStartNormalized: 0.66f);
            float finalAlpha = slot.BaseColor.a * edgeAlpha * globalOpacity;
            if (finalAlpha <= 0.008f)
            {
                if (slot.IsActive)
                {
                    slot.GameObject.SetActive(false);
                    slot.IsActive = false;
                }

                continue;
            }

            if (!slot.IsActive)
            {
                slot.GameObject.SetActive(true);
                slot.IsActive = true;
            }

            float x = (delta / halfSpanDegrees) * halfWidthPx;
            if (float.IsNaN(slot.LastX) || MathF.Abs(x - slot.LastX) > 0.05f)
            {
                slot.LastX = x;
                slot.Rect.anchoredPosition = new Vector2(x, slot.BaseY);
            }

            if (MathF.Abs(finalAlpha - slot.LastAlpha) > 0.004f)
            {
                slot.LastAlpha = finalAlpha;
                slot.Graphic.color = WithAlpha(slot.BaseColor, finalAlpha);
            }
        }
    }

    private void UpdateWaypoints(
        in CachedCompassSettings cfg,
        Network_Player localPlayer,
        Transform camTransform,
        float headingDegrees,
        float halfSpanDegrees,
        float halfWidthPx,
        float globalOpacity)
    {
        Vector3 observerPos = localPlayer.transform.position;
        Vector3 eyePos = camTransform.position;
        bool useTurkish = cfg.UseTurkishDirections;
        bool clampOffscreen = cfg.ClampOffscreenWaypoints;
        int count = 0;

        // 1) Co-op Takım Arkadaşları (0 B tahsisli Dictionary struct enumerator)
        if (cfg.ShowPlayerMarkers)
        {
            Raft_Network? net = localPlayer.Network != null
                ? localPlayer.Network
                : ComponentManager<Raft_Network>.Value;

            if (net != null && net.remoteUsers != null && net.remoteUsers.Count > 0)
            {
                int fallbackIdx = 0;
                foreach (KeyValuePair<Network_UserId, Network_Player> kv in net.remoteUsers)
                {
                    if (count >= MarkerPoolSize)
                    {
                        break;
                    }

                    Network_Player? remote = kv.Value;
                    if (remote == null || remote.IsLocalPlayer || ReferenceEquals(remote, localPlayer) || !remote.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Vector3 targetPos = remote.transform.position;
                    float dist = CompassMath.ComputeDistanceMeters(
                        observerPos.x, observerPos.y, observerPos.z,
                        targetPos.x, targetPos.y, targetPos.z);

                    string? playerName = remote.visualName;
                    if (string.IsNullOrEmpty(playerName) && remote.characterSettings != null)
                    {
                        playerName = remote.characterSettings.Name;
                    }

                    if (string.IsNullOrEmpty(playerName))
                    {
                        playerName = CompassStringTable.GetFallbackPlayerLabel(fallbackIdx, useTurkish);
                    }

                    fallbackIdx++;

                    CrewEmergencyBridge.TryResolveRemotePlayerState(remote, out _, out bool isDowned, out bool isCritical);
                    if (isDowned || isCritical)
                    {
                        CompassMath.EvaluateEmergencyPulseColor(
                            Time.unscaledTime,
                            isDowned,
                            isCritical,
                            out byte pr,
                            out byte pg,
                            out byte pb,
                            out float pulseAlpha);

                        string emergencyLabel = CrewEmergencyBridge.GetCachedEmergencyLabel(
                            remote.steamID.Id,
                            playerName,
                            CompassFontManager.SupportsWarningGlyph);

                        TryAppendCandidate(
                            ref count,
                            stableId: remote.GetInstanceID(),
                            kind: CompassMarkerKind.RemotePlayer,
                            label: emergencyLabel,
                            eyePos: eyePos,
                            targetPos: targetPos,
                            distanceMeters: dist,
                            baseVisibilityAlpha: pulseAlpha,
                            headingDegrees: headingDegrees,
                            halfSpanDegrees: halfSpanDegrees,
                            halfWidthPx: halfWidthPx,
                            clampOffscreen: clampOffscreen || isDowned,
                            customIconVariant: 3,
                            hasCustomTint: true,
                            customColor: new Color32(pr, pg, pb, 255));
                    }
                    else
                    {
                        TryAppendCandidate(
                            ref count,
                            stableId: remote.GetInstanceID(),
                            kind: CompassMarkerKind.RemotePlayer,
                            label: playerName!,
                            eyePos: eyePos,
                            targetPos: targetPos,
                            distanceMeters: dist,
                            baseVisibilityAlpha: 1f,
                            headingDegrees: headingDegrees,
                            halfSpanDegrees: halfSpanDegrees,
                            halfWidthPx: halfWidthPx,
                            clampOffscreen: clampOffscreen);
                    }
                }
            }
        }

        // 2) Sal (Raft) Hedef İşaretleyicisi — Çift eşikli histerezis + fiziksel sal ebeveyn kontrolü
        if (cfg.ShowRaftMarker && count < MarkerPoolSize)
        {
            if (TryResolveRaftCenter(out Vector3 raftCenter))
            {
                bool isOnRaft = localPlayer.PersonController != null && localPlayer.PersonController.HasRaftAsParent;
                float raftDist = CompassMath.ComputeDistanceMeters(
                    observerPos.x, observerPos.y, observerPos.z,
                    raftCenter.x, raftCenter.y, raftCenter.z);

                float raftAlpha = _raftHysteresis.Update(
                    distanceToRaftMeters: raftDist,
                    isStandingOnRaft: isOnRaft,
                    showThresholdMeters: cfg.RaftShowDistanceMeters,
                    deltaTimeSeconds: Time.unscaledDeltaTime,
                    fadeSpeedPerSecond: 4.5f);

                if (raftAlpha > 0.01f)
                {
                    TryAppendCandidate(
                        ref count,
                        stableId: 100_001,
                        kind: CompassMarkerKind.Raft,
                        label: CompassStringTable.GetRaftLabel(useTurkish),
                        eyePos: eyePos,
                        targetPos: raftCenter,
                        distanceMeters: raftDist,
                        baseVisibilityAlpha: raftAlpha,
                        headingDegrees: headingDegrees,
                        halfSpanDegrees: halfSpanDegrees,
                        halfWidthPx: halfWidthPx,
                        clampOffscreen: clampOffscreen);
                }
            }
            else
            {
                _raftHysteresis.Reset();
            }
        }
        else
        {
            _raftHysteresis.Reset();
        }

        // 3) Kişisel Hızlı İşaret (Quick-Ping)
        if (_hasQuickPing && count < MarkerPoolSize)
        {
            float pingDist = CompassMath.ComputeDistanceMeters(
                observerPos.x, observerPos.y, observerPos.z,
                _quickPingWorldPos.x, _quickPingWorldPos.y, _quickPingWorldPos.z);

            if (pingDist <= 3.2f)
            {
                // Oyuncu işaretlediği noktaya ulaştığında otomatik temizle
                _hasQuickPing = false;
            }
            else
            {
                TryAppendCandidate(
                    ref count,
                    stableId: 100_002,
                    kind: CompassMarkerKind.QuickPing,
                    label: CompassStringTable.GetQuickPingLabel(useTurkish),
                    eyePos: eyePos,
                    targetPos: _quickPingWorldPos,
                    distanceMeters: pingDist,
                    baseVisibilityAlpha: 1f,
                    headingDegrees: headingDegrees,
                    halfSpanDegrees: halfSpanDegrees,
                    halfWidthPx: halfWidthPx,
                    clampOffscreen: clampOffscreen);
            }
        }

        // 4) Aktif ve Sinyali Olan Alıcı (Reciever) Radar Hedefi
        if (cfg.ShowReceiverMarker && count < MarkerPoolSize)
        {
            RefreshActiveReceiverTargetThrottled(observerPos);
            if (_hasReceiverTarget)
            {
                float radarDist = CompassMath.ComputeDistanceMeters(
                    observerPos.x, observerPos.y, observerPos.z,
                    _cachedReceiverWorldPos.x, observerPos.y, _cachedReceiverWorldPos.z);

                if (radarDist >= 25f)
                {
                    TryAppendCandidate(
                        ref count,
                        stableId: 100_003,
                        kind: CompassMarkerKind.ReceiverTarget,
                        label: CompassStringTable.GetRadarLandmarkLabel(_cachedReceiverChunkPointType, useTurkish),
                        eyePos: eyePos,
                        targetPos: _cachedReceiverWorldPos,
                        distanceMeters: radarDist,
                        baseVisibilityAlpha: 0.94f,
                        headingDegrees: headingDegrees,
                        halfSpanDegrees: halfSpanDegrees,
                        halfWidthPx: halfWidthPx,
                        clampOffscreen: clampOffscreen);
                }
            }
        }

        // 4.5) Harici Mod Pinleri (SeaChart Parşömen Haritasından gelen kalıcı/renkli pinler)
        if (cfg.ShowExternalChartPins && count < MarkerPoolSize)
        {
            int extCount = CompassExternalMarkerApi.CopySnapshot(_externalPinBuffer);
            for (int i = 0; i < extCount && count < MarkerPoolSize; i++)
            {
                ref CompassExternalMarkerApi.ExternalPinEntry pin = ref _externalPinBuffer[i];
                if (!pin.Active)
                {
                    continue;
                }

                float pinDist = CompassMath.ComputeDistanceMeters(
                    observerPos.x, observerPos.y, observerPos.z,
                    pin.WorldX, pin.WorldY, pin.WorldZ);

                TryAppendCandidate(
                    ref count,
                    stableId: 200_000 + pin.PinId,
                    kind: CompassMarkerKind.CustomPin,
                    label: pin.Label,
                    eyePos: eyePos,
                    targetPos: new Vector3(pin.WorldX, pin.WorldY, pin.WorldZ),
                    distanceMeters: pinDist,
                    baseVisibilityAlpha: 0.98f,
                    headingDegrees: headingDegrees,
                    halfSpanDegrees: halfSpanDegrees,
                    halfWidthPx: halfWidthPx,
                    clampOffscreen: clampOffscreen,
                    customIconVariant: pin.IconKind,
                    hasCustomTint: true,
                    customColor: pin.Color);
            }
        }

        // 5) Sıfır tahsisli çakışma çözücü (yatay yayma + dikey satır kademelendirme)
        if (count > 0)
        {
            CompassMarkerLayoutSolver.Solve(
                _layoutBuffer,
                count,
                minHorizontalSeparationPx: 70f,
                maxHorizontalNudgePx: 18f,
                verticalRowStepPx: 32f,
                halfTapeWidthPx: halfWidthPx);
        }

        // 6) Havuz bileşenlerine uygula (yalnızca değişen string referanslarını ata -> 0 B/frame)
        for (int i = 0; i < count; i++)
        {
            BindMarkerSlot(_markerPool[i], in _layoutBuffer[i], globalOpacity);
        }

        for (int i = count; i < MarkerPoolSize; i++)
        {
            MarkerWidget unused = _markerPool[i];
            if (unused.IsActive)
            {
                unused.RootObject.SetActive(false);
                unused.IsActive = false;
            }
        }
    }

    private void TryAppendCandidate(
        ref int count,
        int stableId,
        CompassMarkerKind kind,
        string label,
        Vector3 eyePos,
        Vector3 targetPos,
        float distanceMeters,
        float baseVisibilityAlpha,
        float headingDegrees,
        float halfSpanDegrees,
        float halfWidthPx,
        bool clampOffscreen,
        byte customIconVariant = 0,
        bool hasCustomTint = false,
        Color32 customColor = default)
    {
        if (count >= MarkerPoolSize)
        {
            return;
        }

        float bearing = CompassMath.ComputeWorldBearingDegrees(eyePos.x, eyePos.z, targetPos.x, targetPos.z);
        float delta = CompassMath.ShortestSignedDeltaDegrees(headingDegrees, bearing);
        float normAbs = MathF.Abs(delta) / halfSpanDegrees;

        if (!clampOffscreen && normAbs >= 1f)
        {
            return;
        }

        float x = CompassMath.MapDeltaToTapeX(delta, halfSpanDegrees, halfWidthPx, clampOffscreen, out bool isClamped);
        float edgeAlpha = isClamped
            ? 0.52f
            : CompassMath.ComputeEdgeAlpha(normAbs, fadeStartNormalized: 0.72f);

        float alpha = baseVisibilityAlpha * edgeAlpha;
        if (alpha <= 0.01f)
        {
            return;
        }

        _layoutBuffer[count] = new MarkerLayoutItem
        {
            StableId = stableId,
            Kind = kind,
            Label = label,
            DistanceBucketKey = CompassStringTable.DistanceToBucketKey(distanceMeters),
            DistanceMeters = distanceMeters,
            AnchorX = x,
            ResolvedLabelX = x,
            RowIndex = 0,
            ResolvedLabelOffsetY = 0f,
            Alpha = alpha,
            IsEdgeClamped = isClamped,
            CustomIconVariant = customIconVariant,
            HasCustomTint = hasCustomTint,
            TintR = customColor.r,
            TintG = customColor.g,
            TintB = customColor.b,
            TintA = customColor.a,
        };
        count++;
    }

    private static void BindMarkerSlot(MarkerWidget widget, in MarkerLayoutItem item, float globalOpacity)
    {
        if (!widget.IsActive)
        {
            widget.RootObject.SetActive(true);
            widget.IsActive = true;
            widget.LastAlpha = -1f;
            widget.LastAnchorX = float.NaN;
            widget.LastLabelX = float.NaN;
        }

        if (widget.LastKind != item.Kind || widget.LastCustomIconVariant != item.CustomIconVariant)
        {
            widget.PipImage.sprite = item.Kind switch
            {
                CompassMarkerKind.Raft => CompassProceduralSprites.RaftDiamond,
                CompassMarkerKind.ReceiverTarget => CompassProceduralSprites.RadarRing,
                CompassMarkerKind.QuickPing => CompassProceduralSprites.PinFlag ?? CompassProceduralSprites.RaftDiamond,
                CompassMarkerKind.CustomPin => CompassProceduralSprites.GetCustomPinSprite(item.CustomIconVariant),
                CompassMarkerKind.RemotePlayer when item.CustomIconVariant == 3 => CompassProceduralSprites.PinWarning ?? CompassProceduralSprites.PlayerChevron,
                _ => CompassProceduralSprites.PlayerChevron,
            };
            widget.LastKind = item.Kind;
            widget.LastCustomIconVariant = item.CustomIconVariant;
        }

        if (!string.Equals(widget.LastBoundLabel, item.Label, StringComparison.Ordinal))
        {
            widget.NameText.text = item.Label;
            widget.LastBoundLabel = item.Label;
        }

        if (widget.LastDistanceBucket != item.DistanceBucketKey)
        {
            widget.DistanceText.text = CompassStringTable.GetDistanceByBucketKey(item.DistanceBucketKey);
            widget.LastDistanceBucket = item.DistanceBucketKey;
        }

        Color palette = item.HasCustomTint
            ? new Color(item.TintR / 255f, item.TintG / 255f, item.TintB / 255f, 1f)
            : item.Kind switch
            {
                CompassMarkerKind.Raft => ColorRaftMarker,
                CompassMarkerKind.ReceiverTarget => ColorRadarMarker,
                CompassMarkerKind.QuickPing => ColorQuickPingMarker,
                _ => ColorPlayerMarker,
            };

        float finalAlpha = Mathf.Clamp01(item.Alpha * globalOpacity);
        if (float.IsNaN(widget.LastAnchorX) || MathF.Abs(item.AnchorX - widget.LastAnchorX) > 0.05f)
        {
            widget.LastAnchorX = item.AnchorX;
            widget.PipRect.anchoredPosition = new Vector2(item.AnchorX, MarkerPipY);
        }

        float labelY = MarkerLabelBaseY + item.ResolvedLabelOffsetY;
        if (float.IsNaN(widget.LastLabelX) || MathF.Abs(item.ResolvedLabelX - widget.LastLabelX) > 0.05f || MathF.Abs(labelY - widget.LastLabelY) > 0.05f)
        {
            widget.LastLabelX = item.ResolvedLabelX;
            widget.LastLabelY = labelY;
            widget.LabelRect.anchoredPosition = new Vector2(item.ResolvedLabelX, labelY);
        }

        Color32 tintKey = new(
            (byte)Mathf.RoundToInt(palette.r * 255f),
            (byte)Mathf.RoundToInt(palette.g * 255f),
            (byte)Mathf.RoundToInt(palette.b * 255f),
            255);
        if (MathF.Abs(finalAlpha - widget.LastAlpha) > 0.004f ||
            tintKey.r != widget.LastTint.r ||
            tintKey.g != widget.LastTint.g ||
            tintKey.b != widget.LastTint.b)
        {
            widget.LastAlpha = finalAlpha;
            widget.LastTint = tintKey;

            Color tinted = WithAlpha(palette, finalAlpha);
            Color nameTinted = WithAlpha(palette, finalAlpha * 0.94f);
            widget.PipImage.color = tinted;
            widget.NameText.color = nameTinted;
            widget.DistanceText.color = tinted;
        }
    }

    private static bool TryResolveRaftCenter(out Vector3 center)
    {
        RaftBounds? bounds = ComponentManager<RaftBounds>.Value;
        if (bounds != null && bounds.WalkableBlocksCount > 0)
        {
            center = bounds.Center;
            return true;
        }

        Raft? raft = ComponentManager<Raft>.Value;
        if (raft != null)
        {
            center = raft.transform.position;
            return true;
        }

        GameManager? gm = SingletonGeneric<GameManager>.Singleton;
        if (gm != null && gm.raftTransform != null)
        {
            center = gm.raftTransform.position;
            return true;
        }

        center = Vector3.zero;
        return false;
    }

    private void RefreshActiveReceiverTargetThrottled(Vector3 observerPos)
    {
        float now = Time.unscaledTime;
        if (now < _nextReceiverScanTime)
        {
            return;
        }

        _nextReceiverScanTime = now + 0.20f;
        _hasReceiverTarget = false;

        List<Reciever>? all = Reciever.AllRecievers;
        if (all == null || all.Count == 0)
        {
            return;
        }

        bool foundTargeted = false;
        float bestDistSq = float.MaxValue;
        Vector3 bestPos = Vector3.zero;
        int bestType = 0;

        for (int i = 0; i < all.Count; i++)
        {
            Reciever? r = all[i];
            if (r == null ||
                !r.hasSignal ||
                !r.HasCorrectAltitude ||
                r.battery == null ||
                !r.battery.On ||
                !r.battery.CanGiveElectricity)
            {
                continue;
            }

            List<Reciever_Dot>? dots = r.GetRecieverRadarDots();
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
                float dx = wp.x - observerPos.x;
                float dz = wp.z - observerPos.z;
                float distSq = (dx * dx) + (dz * dz);
                int pointType = cp.rule != null ? (int)cp.rule.ChunkPointType : 0;

                // Frekansı kilitlenmiş (yeşil yanan) hikâye/radar noktası her zaman önceliklidir
                if (dot.targetedByReciever)
                {
                    if (!foundTargeted || distSq < bestDistSq)
                    {
                        foundTargeted = true;
                        bestDistSq = distSq;
                        bestPos = wp;
                        bestType = pointType;
                    }
                }
                else if (!foundTargeted && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestPos = wp;
                    bestType = pointType;
                }
            }
        }

        if (bestDistSq < float.MaxValue)
        {
            _hasReceiverTarget = true;
            _cachedReceiverWorldPos = bestPos;
            _cachedReceiverChunkPointType = bestType;
        }
    }

    private void SetHudRootVisible(bool visible)
    {
        if (_hudRoot == null || _hudRootActive == visible)
        {
            return;
        }

        _hudRoot.SetActive(visible);
        _hudRootActive = visible;
    }

    private static Color WithAlpha(Color c, float alpha)
    {
        return new Color(c.r, c.g, c.b, alpha);
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
    }
}
