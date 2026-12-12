using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Configuration;
using RaftSimplified.BarrelLootBoost.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilya Raft'in ahsap/parsomen estetigiyle %100 uyumlu, sifir bulaniklik (SDF TextMeshProUGUI)
/// ve sifir kare-basi GC tahsisati (0 B/frame) ile calisan uc katmanli bilgi arayuzu:
/// 1) Oyun sirasinda sag ustte hafif, dikkat dagitmayan 2 satirlik Sal &amp; Ustalik rozeti (F8 ile gizlenebilir).
/// 2) Sag ustte hemen rozetin altinda beliren, zengin ikonlu, 100% net okunan gecici bildirim kartlari (Toast UI).
/// 3) Envanter (Tab, sandik kapali) acildiginda envanter izgarasi ve Sort butonuyla asla cakismayan
///    ferah "Sal Ilerlemesi ve Ufuk Konvoyu" rehber karti + etkilesimli Seyir Defteri okuyucusu.
/// </summary>
internal sealed class BarrelStatusUiController : MonoBehaviour
{
    private sealed class ToastSlotWidgets
    {
        public GameObject RootGo = null!;
        public RectTransform RootRect = null!;
        public CanvasGroup CanvasGroup = null!;
        public Image AccentStripe = null!;
        public Image IconImage = null!;
        public TextMeshProUGUI TagText = null!;
        public TextMeshProUGUI TitleText = null!;
        public TextMeshProUGUI BodyText = null!;
        public RectTransform ProgressFillRect = null!;
        public Image ProgressFillImage = null!;
        public long BoundSequenceId = -1;
        public int BoundRepeatCount = -1;
        public float LastPosX = float.NaN;
        public float LastPosY = float.NaN;
        public float LastAlpha = -1f;
        public float LastFillRatio = -1f;
    }

    private static BarrelStatusUiController? _instance;

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private GraphicRaycaster? _raycaster;
    private TMP_FontAsset? _sdfFont;
    private Material? _sdfUnderlayMaterial;

    // 1) Sag ust kompakt F8 HUD rozeti
    private GameObject? _hudBadgeRoot;
    private RectTransform? _hudBadgeRect;
    private TextMeshProUGUI? _hudGlobalLine;
    private TextMeshProUGUI? _hudPersonalLine;

    // 2) Sag ust gecici bildirim karti yigini (3 onceden ayrilmis slot - 0 B/frame)
    private GameObject? _toastStackRoot;
    private RectTransform? _toastStackRect;
    private readonly ToastNotificationQueue _toastQueue = new(ToastNotificationQueue.DefaultMaxVisible);
    private readonly ToastSlotWidgets[] _toastSlots = new ToastSlotWidgets[ToastNotificationQueue.DefaultMaxVisible];
    private bool _toastStackVisible;

    // 3) Envanter (Tab) Ilerleme Rehberi & Konvoy Seyir Defteri karti
    private GameObject? _guideCardRoot;
    private RectTransform? _guideCardRect;
    private TextMeshProUGUI? _guideHeaderText;
    private TextMeshProUGUI? _guideHotkeyHintText;
    private TextMeshProUGUI? _guideGlobalText;
    private TextMeshProUGUI? _guidePersonalText;
    private Image? _xpFillBar;
    private TextMeshProUGUI? _xpBarLabelText;
    private TextMeshProUGUI? _guideHowToText;
    private TextMeshProUGUI? _loreTitleText;
    private TextMeshProUGUI? _lorePageText;
    private TextMeshProUGUI? _loreBodyText;
    private Button? _prevLoreBtn;
    private TextMeshProUGUI? _prevLoreBtnLabel;
    private Button? _nextLoreBtn;
    private TextMeshProUGUI? _nextLoreBtnLabel;

    // Cozunurluk / menu duyarli yerlesim onbellegi (0 B/frame)
    private readonly List<Graphic> _menuGraphicScratch = new(64);
    private readonly Vector3[] _cornerScratch = new Vector3[4];
    private int _lastLayoutScreenW = -1;
    private int _lastLayoutScreenH = -1;
    private float _lastLayoutCanvasScale = -1f;
    private float _lastLayoutCanvasW = -1f;
    private float _lastLayoutCanvasH = -1f;
    private bool _lastLayoutShowHud;
    private bool _lastLayoutShowGuide;
    private bool _pendingGuideLayoutRecheck;
    private float _cachedToastPitch = BarrelUiLayoutMath.PreferredToastPitch;

    private bool _hudUserHidden;
    private int _selectedLoreChapterId;
    private bool _forceDirty = true;
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;
    private float _nextStateCheckTime;

    // Ortak (Global) Sal durumu
    private ProgressionStage _globalStage = ProgressionStage.Stage0_EarlyRaft;
    private uint _globalLoreMask;
    private string _activeAttackBanner = string.Empty;
    private float _attackBannerExpiresAt;

    // Sifir-tahsisat (0 B/frame) durum izleme onbellegi: degerler degismedikce string uretilmez
    private ProgressionStage _renderedStage = (ProgressionStage)(-1);
    private int _renderedXp = -1;
    private int _renderedBarrels = -1;
    private uint _renderedLoreMask = uint.MaxValue;
    private int _renderedSelectedChapter = -1;
    private bool _renderedGuideMode;
    private bool _renderedScalingEnabled;
    private KeyCode _renderedHotkey = KeyCode.None;
    private string _renderedHotkeyLabel = "F8";
    private string _renderedAttackBanner = string.Empty;

    public static void EnsureInitialized()
    {
        if (_instance != null)
        {
            return;
        }

        var hostGo = new GameObject("RaftSimplified_StatusUI");
        hostGo.hideFlags |= HideFlags.HideAndDontSave;
        DontDestroyOnLoad(hostGo);
        _instance = hostGo.AddComponent<BarrelStatusUiController>();
    }

    public static void DestroyIfQuitting()
    {
        if (_instance != null)
        {
            if (_instance.gameObject != null)
            {
                Destroy(_instance.gameObject);
            }

            _instance = null;
        }
    }

    public static void NotifyGlobalSync(GlobalSyncPayload payload)
    {
        EnsureInitialized();
        if (_instance == null || payload == null)
        {
            return;
        }

        if (payload.Stage > _instance._globalStage || payload.Kind == GlobalSyncEventKind.StateSync)
        {
            _instance._globalStage = payload.Stage;
        }

        if (payload.LoreMask != 0u)
        {
            _instance._globalLoreMask |= payload.LoreMask;
            if (payload.ChapterId > 0)
            {
                _instance._selectedLoreChapterId = payload.ChapterId;
            }
        }

        if (payload.Kind == GlobalSyncEventKind.RaftAttackAlert)
        {
            string armorTag = GlobalSyncProtocol.ResolveAttackArmorTag(payload.DetailText);
            _instance._activeAttackBanner = payload.IsArmoredBlock
                ? $"[!] Saldırı: {armorTag} (%{payload.BlockHealthPercent})"
                : $"[!] Saldırı (%{payload.BlockHealthPercent})";
            _instance._attackBannerExpiresAt = Time.unscaledTime + 7.5f;
        }

        _instance._forceDirty = true;
        _instance._nextStateCheckTime = 0f;
    }

    public static void RequestImmediateRefresh(int focusLoreChapterId = 0)
    {
        if (_instance == null)
        {
            return;
        }

        if (focusLoreChapterId > 0)
        {
            _instance._selectedLoreChapterId = focusLoreChapterId;
        }

        _instance._forceDirty = true;
        _instance._nextStateCheckTime = 0f;
    }

    /// <summary>
    /// Diğer Raft Simplified modlarının (RaftQoL, SeaChart vb.) sert derleme bağımlılığı olmadan
    /// sağ üstteki zengin bildirim kartı yığınına geçici durum bildirimi göndermesini sağlayan genel köprü.
    /// </summary>
    public static void EnqueueExternalToast(
        string categoryTag,
        string title,
        string body,
        string accentHex,
        int iconKind,
        float durationSeconds,
        string? coalesceKey = null)
    {
        try
        {
            if (Plugin.Settings == null)
            {
                return;
            }

            CachedBarrelUiOptions uiOpts = Plugin.Settings.CachedUiOptions;
            if (!uiOpts.Enabled || !uiOpts.ShowTopRightToasts)
            {
                return;
            }

            EnsureInitialized();
            if (_instance == null)
            {
                return;
            }

            var kind = (ToastIconKind)Math.Clamp(iconKind, 0, 5);
            _instance._toastQueue.Enqueue(
                categoryTag: categoryTag,
                title: title,
                body: body,
                accentHex: accentHex,
                iconKind: kind,
                durationSeconds: durationSeconds,
                coalesceKey: coalesceKey);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Harici sağ üst bildirim kuyruğuna eklenemedi: {ex.Message}");
        }
    }

    internal static void EnqueueToast(
        string categoryTag,
        string title,
        string body,
        string accentHex,
        ToastIconKind iconKind,
        float durationSeconds = 5.5f,
        string? coalesceKey = null)
    {
        EnqueueExternalToast(categoryTag, title, body, accentHex, (int)iconKind, durationSeconds, coalesceKey);
    }

    public static void ResetSessionState()
    {
        if (_instance == null)
        {
            return;
        }

        _instance._globalStage = ProgressionStage.Stage0_EarlyRaft;
        _instance._globalLoreMask = 0u;
        _instance._activeAttackBanner = string.Empty;
        _instance._attackBannerExpiresAt = 0f;
        _instance._selectedLoreChapterId = 0;
        _instance._forceDirty = true;
        _instance._nextStateCheckTime = 0f;
        _instance._toastQueue.Clear();
        _instance._lastLayoutScreenW = -1;
        _instance._lastLayoutShowHud = false;
        _instance._lastLayoutShowGuide = false;
        _instance._pendingGuideLayoutRecheck = false;
        _instance.UpdateToastStackVisuals(showToasts: false, pauseDecay: true, dt: 0f);
    }

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;
        try
        {
            BuildCanvasHierarchy();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"BarrelStatusUiController baslangic kurulumu ertelendi: {ex.Message}");
        }
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(_instance, this))
        {
            _instance = null;
        }

        if (GameManager.IsQuittingApplication)
        {
            BarrelUiStyle.ReleaseAll();
        }
    }

    private static bool IsSeaChartModalOpen()
    {
        if (!_seaChartProbeDone && Raft_Network.WorldHasBeenRecieved)
        {
            _seaChartProbeDone = true;
            try
            {
                Type? seaChartType = AccessTools.TypeByName("RaftSimplified.SeaChart.Runtime.SeaChartHudAndModalController");
                MethodInfo? getter = seaChartType?.GetProperty(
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

    private void Update()
    {
        try
        {
            if (Plugin.Settings == null)
            {
                SetAllVisible(hudVisible: false, guideVisible: false);
                UpdateToastStackVisuals(showToasts: false, pauseDecay: true, dt: 0f);
                return;
            }

            CachedBarrelUiOptions uiOpts = Plugin.Settings.CachedUiOptions;
            if (!uiOpts.Enabled)
            {
                SetAllVisible(hudVisible: false, guideVisible: false);
                UpdateToastStackVisuals(showToasts: false, pauseDecay: true, dt: 0f);
                return;
            }

            bool inPlayableWorld = !Raft_Network.InMenuScene &&
                                   Raft_Network.WorldHasBeenRecieved &&
                                   !GameManager.IsLeavingGame;

            if (!inPlayableWorld)
            {
                SetAllVisible(hudVisible: false, guideVisible: false);
                UpdateToastStackVisuals(showToasts: false, pauseDecay: true, dt: 0f);
                return;
            }

            bool mapModalOpen = IsSeaChartModalOpen();
            bool dialogueShowing = Dialogue_UI.IsShowingDialogue;

            KeyCode toggleKey = uiOpts.ToggleHudKey;
            if (!mapModalOpen &&
                toggleKey != KeyCode.None &&
                !ChatTextFieldController.IsChatWindowSelected &&
                !KeybindInterface.AssigningKey &&
                Input.GetKeyDown(toggleKey))
            {
                _hudUserHidden = !_hudUserHidden;
                _forceDirty = true;
                _nextStateCheckTime = 0f;
            }

            PlayerInventory? playerInv = ComponentManager<PlayerInventory>.Value;
            CanvasHelper? canvasHelper = ComponentManager<CanvasHelper>.Value;
            bool vanillaHudVisible = canvasHelper == null || canvasHelper.UIState;

            bool inventoryAloneOpen =
                CanvasHelper.ActiveMenu == MenuType.Inventory &&
                playerInv != null &&
                playerInv.secondInventory == null;

            bool pauseOrOtherBlockingMenu =
                mapModalOpen ||
                CanvasHelper.ActiveMenu == MenuType.PauseMenu ||
                CanvasHelper.ActiveMenu == MenuType.Cutscene ||
                CanvasHelper.ActiveMenu == MenuType.DeathMenu;

            bool showGuide = !pauseOrOtherBlockingMenu &&
                             !dialogueShowing &&
                             inventoryAloneOpen &&
                             uiOpts.ShowInventoryGuidePanel;

            bool showHud = vanillaHudVisible &&
                           !pauseOrOtherBlockingMenu &&
                           !dialogueShowing &&
                           !showGuide &&
                           CanvasHelper.ActiveMenu == MenuType.None &&
                           !_hudUserHidden &&
                           uiOpts.ShowCompactHudStatus;

            bool showToasts = vanillaHudVisible &&
                              !pauseOrOtherBlockingMenu &&
                              !dialogueShowing &&
                              !showGuide &&
                              CanvasHelper.ActiveMenu == MenuType.None &&
                              uiOpts.ShowTopRightToasts;

            RefreshResponsiveLayoutIfNeeded(showHud, showGuide, playerInv);

            UpdateToastStackVisuals(
                showToasts: showToasts,
                pauseDecay: !showToasts,
                dt: Time.unscaledDeltaTime);

            SetAllVisible(hudVisible: showHud, guideVisible: showGuide);

            if (!showHud && !showGuide)
            {
                return;
            }

            // Envanter rehberi ilk kez acildiginda aninda taze cizim zorla
            if (showGuide && !_renderedGuideMode)
            {
                _forceDirty = true;
                _nextStateCheckTime = 0f;
            }

            float now = Time.unscaledTime;
            if (!_forceDirty && now < _nextStateCheckTime)
            {
                return;
            }

            _nextStateCheckTime = now + 0.45f;
            RefreshContentIfChanged(showGuide, now);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Durum UI güncellenirken hata: {ex.Message}");
        }
    }

    private void SetAllVisible(bool hudVisible, bool guideVisible)
    {
        if (_hudBadgeRoot != null && _hudBadgeRoot.activeSelf != hudVisible)
        {
            _hudBadgeRoot.SetActive(hudVisible);
        }

        if (_guideCardRoot != null && _guideCardRoot.activeSelf != guideVisible)
        {
            _guideCardRoot.SetActive(guideVisible);
        }

        if (_raycaster != null && _raycaster.enabled != guideVisible)
        {
            _raycaster.enabled = guideVisible;
        }
    }

    private void RefreshContentIfChanged(bool showFullGuide, float now)
    {
        EnsureFontReady();
        WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);

        ProgressionOptions progOpts = Plugin.Settings.BuildProgressionOptions();
        ProgressionStage evalStage = progOpts.EnableProgressionScaling
            ? RaftProgressionReader.EvaluateCurrent(progOpts, out _).Stage
            : ProgressionStage.Stage0_EarlyRaft;

        ProgressionStage sharedStage = evalStage > _globalStage ? evalStage : _globalStage;
        _globalStage = sharedStage;

        int currentXp = Plugin.RollTracker.SalvageXp;
        int currentBarrels = Plugin.RollTracker.TotalBarrels;
        uint sharedLoreMask = Plugin.RollTracker.UnlockedLoreMask | _globalLoreMask;
        _globalLoreMask = sharedLoreMask;

        string effectiveBanner = (now < _attackBannerExpiresAt && !string.IsNullOrEmpty(_activeAttackBanner))
            ? _activeAttackBanner
            : string.Empty;

        KeyCode currentHotkey = Plugin.Settings.CachedUiOptions.ToggleHudKey;

        // Sifir-tahsisat kapisi: tum durum degerleri ayniysa HICBIR string bicimlendirmesi yapma!
        if (!_forceDirty &&
            _renderedStage == sharedStage &&
            _renderedXp == currentXp &&
            _renderedBarrels == currentBarrels &&
            _renderedLoreMask == sharedLoreMask &&
            _renderedSelectedChapter == _selectedLoreChapterId &&
            _renderedGuideMode == showFullGuide &&
            _renderedScalingEnabled == progOpts.EnableProgressionScaling &&
            _renderedHotkey == currentHotkey &&
            string.Equals(_renderedAttackBanner, effectiveBanner, StringComparison.Ordinal))
        {
            return;
        }

        DetailedMasteryInfo mastery = ProgressionEvaluator.EvaluateMastery(sharedStage, currentXp, progOpts);

        BarrelHudViewModel hudVm = BarrelUiFormatter.BuildHudModel(
            sharedStage,
            mastery,
            sharedLoreMask,
            effectiveBanner);

        if (_hudGlobalLine != null)
        {
            _hudGlobalLine.text = hudVm.GlobalLine;
        }

        if (_hudPersonalLine != null)
        {
            _hudPersonalLine.text = hudVm.PersonalLine;
        }

        if (showFullGuide)
        {
            if (_renderedHotkey != currentHotkey)
            {
                _renderedHotkeyLabel = currentHotkey.ToString();
            }

            BarrelGuideViewModel guideVm = BarrelUiFormatter.BuildGuideModel(
                sharedStage: sharedStage,
                mastery: mastery,
                totalBarrels: currentBarrels,
                sharedLoreMask: sharedLoreMask,
                requestedLoreChapterId: _selectedLoreChapterId,
                hotkeyLabel: _renderedHotkeyLabel,
                activeAttackBanner: effectiveBanner);

            _selectedLoreChapterId = guideVm.ResolvedLoreChapterId;

            if (_guideHeaderText != null)
            {
                _guideHeaderText.text = guideVm.HeaderTitle;
            }

            if (_guideHotkeyHintText != null)
            {
                _guideHotkeyHintText.text = guideVm.HotkeyHint;
            }

            if (_guideGlobalText != null)
            {
                _guideGlobalText.text = guideVm.GlobalSummaryLine;
            }

            if (_guidePersonalText != null)
            {
                _guidePersonalText.text = guideVm.PersonalSummaryLine;
            }

            if (_xpFillBar != null)
            {
                _xpFillBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(guideVm.XpFillRatio), 1f);
            }

            if (_xpBarLabelText != null)
            {
                _xpBarLabelText.text = guideVm.XpBarLabel;
            }

            if (_guideHowToText != null)
            {
                _guideHowToText.text = guideVm.GuidanceBlockText;
            }

            if (_loreTitleText != null)
            {
                _loreTitleText.text = guideVm.LoreHeaderText;
            }

            if (_lorePageText != null)
            {
                _lorePageText.text = guideVm.LorePageIndicator;
            }

            if (_loreBodyText != null)
            {
                _loreBodyText.text = guideVm.LoreBodyText;
            }

            SetLoreButtonsState(guideVm.CanNavigatePreviousLore, guideVm.CanNavigateNextLore);
        }

        _renderedStage = sharedStage;
        _renderedXp = currentXp;
        _renderedBarrels = currentBarrels;
        _renderedLoreMask = sharedLoreMask;
        _renderedSelectedChapter = _selectedLoreChapterId;
        _renderedGuideMode = showFullGuide;
        _renderedScalingEnabled = progOpts.EnableProgressionScaling;
        _renderedHotkey = currentHotkey;
        _renderedAttackBanner = effectiveBanner;
        _forceDirty = false;
    }

    private void SetLoreButtonsState(bool canPrev, bool canNext)
    {
        if (_prevLoreBtn != null)
        {
            _prevLoreBtn.interactable = canPrev;
        }

        if (_prevLoreBtnLabel != null)
        {
            _prevLoreBtnLabel.color = canPrev
                ? new Color(0.98f, 0.90f, 0.72f, 1f)
                : new Color(0.62f, 0.56f, 0.46f, 0.45f);
        }

        if (_nextLoreBtn != null)
        {
            _nextLoreBtn.interactable = canNext;
        }

        if (_nextLoreBtnLabel != null)
        {
            _nextLoreBtnLabel.color = canNext
                ? new Color(0.98f, 0.90f, 0.72f, 1f)
                : new Color(0.62f, 0.56f, 0.46f, 0.45f);
        }
    }

    private void CycleLoreChapter(int direction)
    {
        uint mask = _globalLoreMask | Plugin.RollTracker.UnlockedLoreMask;
        int target = BarrelUiFormatter.FindAdjacentUnlockedChapter(mask, _selectedLoreChapterId, direction);
        if (target > 0)
        {
            _selectedLoreChapterId = target;
            _forceDirty = true;
            RefreshContentIfChanged(showFullGuide: true, Time.unscaledTime);
        }
    }

    private void EnsureFontReady()
    {
        if (_sdfFont != null)
        {
            return;
        }

        _sdfFont = BarrelUiStyle.GetOrCreateCrispTmpFont();
        _sdfUnderlayMaterial = BarrelUiStyle.GetUnderlayShadowMaterial();
        if (_sdfFont == null)
        {
            return;
        }

        TextMeshProUGUI[] allLabels = GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
        for (int i = 0; i < allLabels.Length; i++)
        {
            allLabels[i].font = _sdfFont;
            if (_sdfUnderlayMaterial != null &&
                (allLabels[i].name.StartsWith("Toast", StringComparison.Ordinal) ||
                 allLabels[i].name.StartsWith("Hud", StringComparison.Ordinal)))
            {
                allLabels[i].fontSharedMaterial = _sdfUnderlayMaterial;
            }
        }
    }

    private void BuildCanvasHierarchy()
    {
        _sdfFont = BarrelUiStyle.GetOrCreateCrispTmpFont();
        _sdfUnderlayMaterial = BarrelUiStyle.GetUnderlayShadowMaterial();

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.pixelPerfect = false;
        _canvas.sortingOrder = 14;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _raycaster = gameObject.AddComponent<GraphicRaycaster>();
        _raycaster.enabled = false;

        BuildCompactHudBadge();
        BuildTopRightToastStack();
        BuildInventoryGuideCard();
        SetAllVisible(hudVisible: false, guideVisible: false);
    }

    private void BuildTopRightToastStack()
    {
        var stackGo = new GameObject("TopRightToastStack");
        stackGo.transform.SetParent(transform, false);
        var stackRt = stackGo.AddComponent<RectTransform>();
        stackRt.anchorMin = new Vector2(1f, 1f);
        stackRt.anchorMax = new Vector2(1f, 1f);
        stackRt.pivot = new Vector2(1f, 1f);
        stackRt.anchoredPosition = new Vector2(-18f, -72f);
        stackRt.sizeDelta = new Vector2(404f, 300f);
        _toastStackRoot = stackGo;
        _toastStackRect = stackRt;

        Sprite cardSprite = BarrelUiStyle.GetToastCardSprite();
        Sprite insetSprite = BarrelUiStyle.GetInsetBoxSprite();
        Sprite accentSprite = BarrelUiStyle.GetAccentBarSprite();

        for (int i = 0; i < _toastSlots.Length; i++)
        {
            GameObject cardGo = CreateSlicedPanel(
                $"ToastCard_{i}",
                stackRt,
                sprite: cardSprite,
                anchorMin: new Vector2(1f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(1f, 1f),
                anchoredPos: new Vector2(0f, -i * 92f),
                size: new Vector2(404f, 84f),
                tint: Color.white);

            var cg = cardGo.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Sol kategori vurgu şeridi
            GameObject stripeGo = CreateSlicedPanel(
                "AccentStripe",
                cardGo.transform,
                sprite: accentSprite,
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 0.5f),
                anchoredPos: new Vector2(5f, 0f),
                size: new Vector2(4.5f, -14f),
                tint: new Color(0.95f, 0.78f, 0.36f, 0.96f));

            // Sol antialiasing ikon madalyonu
            GameObject iconSlot = CreateSlicedPanel(
                "IconWell",
                cardGo.transform,
                sprite: insetSprite,
                anchorMin: new Vector2(0f, 0.5f),
                anchorMax: new Vector2(0f, 0.5f),
                pivot: new Vector2(0f, 0.5f),
                anchoredPos: new Vector2(15f, 1f),
                size: new Vector2(44f, 44f),
                tint: new Color(1f, 1f, 1f, 0.96f));

            var iconGo = new GameObject("IconGlyph");
            iconGo.transform.SetParent(iconSlot.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            SetStretchRect(iconRt, 5f, 5f, 5f, 5f);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = BarrelUiStyle.GetToastIconSprite(ToastIconKind.ConvoyScroll);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Üst kategori etiketi
            TextMeshProUGUI tagTmp = CreateTmpLabel(
                "ToastTag",
                cardGo.transform,
                fontSize: 10.6f,
                fontStyle: FontStyles.Bold,
                color: new Color(0.98f, 0.84f, 0.48f, 0.98f),
                alignment: TextAlignmentOptions.MidlineLeft,
                autoSize: true,
                minFontSize: 9.2f);
            tagTmp.rectTransform.anchorMin = new Vector2(0f, 1f);
            tagTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            tagTmp.rectTransform.pivot = new Vector2(0f, 1f);
            tagTmp.rectTransform.offsetMin = new Vector2(68f, -22f);
            tagTmp.rectTransform.offsetMax = new Vector2(-14f, -7f);

            // Ana başlık satırı
            TextMeshProUGUI titleTmp = CreateTmpLabel(
                "ToastTitle",
                cardGo.transform,
                fontSize: 12.4f,
                fontStyle: FontStyles.Bold,
                color: new Color(0.98f, 0.96f, 0.90f, 1f),
                alignment: TextAlignmentOptions.MidlineLeft,
                autoSize: true,
                minFontSize: 10.5f);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTmp.rectTransform.pivot = new Vector2(0f, 1f);
            titleTmp.rectTransform.offsetMin = new Vector2(68f, -41f);
            titleTmp.rectTransform.offsetMax = new Vector2(-14f, -22f);

            // Alt 2 satırlı net açıklama
            TextMeshProUGUI bodyTmp = CreateTmpLabel(
                "ToastBody",
                cardGo.transform,
                fontSize: 11.2f,
                fontStyle: FontStyles.Normal,
                color: new Color(0.90f, 0.87f, 0.79f, 0.96f),
                alignment: TextAlignmentOptions.TopLeft,
                autoSize: true,
                minFontSize: 9.8f,
                wordWrap: true);
            bodyTmp.lineSpacing = 3.5f;
            bodyTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyTmp.rectTransform.pivot = new Vector2(0f, 1f);
            bodyTmp.rectTransform.offsetMin = new Vector2(68f, 10f);
            bodyTmp.rectTransform.offsetMax = new Vector2(-14f, -41f);

            // Alt zaman çizgisi
            var trackGo = new GameObject("ProgressTrack");
            trackGo.transform.SetParent(cardGo.transform, false);
            var trackRt = trackGo.AddComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0f);
            trackRt.anchorMax = new Vector2(1f, 0f);
            trackRt.pivot = new Vector2(0.5f, 0f);
            trackRt.offsetMin = new Vector2(14f, 5f);
            trackRt.offsetMax = new Vector2(-14f, 8f);
            var trackImg = trackGo.AddComponent<Image>();
            trackImg.color = new Color(0.06f, 0.04f, 0.03f, 0.68f);
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("ProgressFill");
            fillGo.transform.SetParent(trackRt, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.95f, 0.78f, 0.36f, 0.92f);
            fillImg.raycastTarget = false;

            cardGo.SetActive(false);

            _toastSlots[i] = new ToastSlotWidgets
            {
                RootGo = cardGo,
                RootRect = cardGo.GetComponent<RectTransform>(),
                CanvasGroup = cg,
                AccentStripe = stripeGo.GetComponent<Image>(),
                IconImage = iconImg,
                TagText = tagTmp,
                TitleText = titleTmp,
                BodyText = bodyTmp,
                ProgressFillRect = fillRt,
                ProgressFillImage = fillImg,
            };
        }

        stackGo.SetActive(false);
        _toastStackVisible = false;
    }

    private void RefreshResponsiveLayoutIfNeeded(bool showHud, bool showGuide, PlayerInventory? playerInv)
    {
        if (_canvas == null || _canvasRect == null)
        {
            return;
        }

        Rect canvasLocalRect = _canvasRect.rect;
        float canvasW = canvasLocalRect.width > 10f ? canvasLocalRect.width : (Screen.width / Mathf.Max(0.01f, _canvas.scaleFactor));
        float canvasH = canvasLocalRect.height > 10f ? canvasLocalRect.height : (Screen.height / Mathf.Max(0.01f, _canvas.scaleFactor));
        float scaleFactor = Mathf.Max(0.01f, _canvas.scaleFactor);

        bool openedGuideThisFrame = showGuide && !_lastLayoutShowGuide;
        bool screenOrHudChanged =
            Screen.width != _lastLayoutScreenW ||
            Screen.height != _lastLayoutScreenH ||
            Mathf.Abs(scaleFactor - _lastLayoutCanvasScale) > 0.002f ||
            Mathf.Abs(canvasW - _lastLayoutCanvasW) > 0.5f ||
            Mathf.Abs(canvasH - _lastLayoutCanvasH) > 0.5f ||
            showHud != _lastLayoutShowHud ||
            showGuide != _lastLayoutShowGuide;

        if (!screenOrHudChanged && !(_pendingGuideLayoutRecheck && showGuide))
        {
            return;
        }

        _pendingGuideLayoutRecheck = openedGuideThisFrame;

        bool hasMenuRightEdge = false;
        float occupiedMenuMaxXFromLeft = 0f;
        if (showGuide)
        {
            hasMenuRightEdge = TryMeasureOccupiedMenusMaxXFromLeft(
                playerInv,
                ComponentManager<CraftingMenu>.Value,
                canvasLocalRect,
                canvasW,
                canvasH,
                out occupiedMenuMaxXFromLeft);
        }

        BarrelResponsiveLayoutResult layout = BarrelUiLayoutMath.ComputeLayout(
            canvasWidth: canvasW,
            canvasHeight: canvasH,
            hudBadgeVisible: showHud,
            hasOccupiedMenuRightEdge: hasMenuRightEdge,
            occupiedMenuMaxXFromLeft: occupiedMenuMaxXFromLeft);

        _cachedToastPitch = layout.ToastSlotPitch;

        if (_hudBadgeRect != null)
        {
            _hudBadgeRect.anchoredPosition = new Vector2(layout.HudBadge.X, layout.HudBadge.Y);
            _hudBadgeRect.sizeDelta = new Vector2(layout.HudBadge.Width, layout.HudBadge.Height);
            _hudBadgeRect.localScale = new Vector3(layout.HudBadge.Scale, layout.HudBadge.Scale, 1f);
        }

        if (_toastStackRect != null)
        {
            _toastStackRect.anchoredPosition = new Vector2(layout.ToastStack.X, layout.ToastStack.Y);
            _toastStackRect.sizeDelta = new Vector2(layout.ToastStack.Width, layout.ToastStack.Height);
            _toastStackRect.localScale = new Vector3(layout.ToastStack.Scale, layout.ToastStack.Scale, 1f);
        }

        if (_guideCardRect != null)
        {
            _guideCardRect.anchoredPosition = new Vector2(layout.GuideCard.X, layout.GuideCard.Y);
            _guideCardRect.sizeDelta = new Vector2(layout.GuideCard.Width, layout.GuideCard.Height);
            _guideCardRect.localScale = new Vector3(layout.GuideCard.Scale, layout.GuideCard.Scale, 1f);
        }

        _lastLayoutScreenW = Screen.width;
        _lastLayoutScreenH = Screen.height;
        _lastLayoutCanvasScale = scaleFactor;
        _lastLayoutCanvasW = canvasW;
        _lastLayoutCanvasH = canvasH;
        _lastLayoutShowHud = showHud;
        _lastLayoutShowGuide = showGuide;
    }

    private bool TryMeasureOccupiedMenusMaxXFromLeft(
        PlayerInventory? playerInv,
        CraftingMenu? craftingMenu,
        Rect canvasLocalRect,
        float canvasW,
        float canvasH,
        out float maxXFromLeft)
    {
        maxXFromLeft = 0f;
        bool foundAny = false;

        if (_canvasRect == null)
        {
            return false;
        }

        if (playerInv != null && playerInv.gameObject.activeInHierarchy)
        {
            foundAny |= AccumulateOccupiedMenuMaxX(playerInv.gameObject, canvasLocalRect, canvasW, canvasH, ref maxXFromLeft);
        }

        if (craftingMenu != null && craftingMenu.gameObject.activeInHierarchy)
        {
            foundAny |= AccumulateOccupiedMenuMaxX(craftingMenu.gameObject, canvasLocalRect, canvasW, canvasH, ref maxXFromLeft);
        }

        return foundAny && maxXFromLeft > 40f;
    }

    private bool AccumulateOccupiedMenuMaxX(
        GameObject menuRoot,
        Rect canvasLocalRect,
        float canvasW,
        float canvasH,
        ref float maxXFromLeft)
    {
        if (_canvasRect == null)
        {
            return false;
        }

        bool found = false;
        _menuGraphicScratch.Clear();
        menuRoot.GetComponentsInChildren(includeInactive: false, _menuGraphicScratch);

        for (int i = 0; i < _menuGraphicScratch.Count; i++)
        {
            Graphic g = _menuGraphicScratch[i];
            if (g == null || !g.enabled || g.color.a <= 0.05f)
            {
                continue;
            }

            RectTransform rt = g.rectTransform;
            if (rt == null)
            {
                continue;
            }

            rt.GetWorldCorners(_cornerScratch);
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;

            for (int c = 0; c < 4; c++)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _canvasRect,
                        _cornerScratch[c],
                        cam: null,
                        out Vector2 localPt))
                {
                    continue;
                }

                if (localPt.x < minX) minX = localPt.x;
                if (localPt.x > maxX) maxX = localPt.x;
                if (localPt.y < minY) minY = localPt.y;
                if (localPt.y > maxY) maxY = localPt.y;
            }

            float w = maxX - minX;
            float h = maxY - minY;
            if (w <= 2f || h <= 2f)
            {
                continue;
            }

            // Tam ekran karartma veya tum ekran raycast katmanlarini haric tut
            if (w >= canvasW * 0.80f || h >= canvasH * 0.88f)
            {
                continue;
            }

            float rightFromLeft = maxX - canvasLocalRect.xMin;
            if (rightFromLeft > maxXFromLeft && rightFromLeft < canvasW * 0.96f)
            {
                maxXFromLeft = rightFromLeft;
                found = true;
            }
        }

        _menuGraphicScratch.Clear();
        return found;
    }

    private void UpdateToastStackVisuals(bool showToasts, bool pauseDecay, float dt)
    {
        if (_toastStackRoot == null)
        {
            return;
        }

        _toastQueue.Tick(dt, pauseDecay: pauseDecay);

        bool shouldShow = showToasts && _toastQueue.ActiveCount > 0;
        if (_toastStackVisible != shouldShow)
        {
            _toastStackVisible = shouldShow;
            _toastStackRoot.SetActive(shouldShow);
        }

        if (!shouldShow)
        {
            return;
        }

        EnsureFontReady();

        IReadOnlyList<ToastNotificationItem> active = _toastQueue.ActiveItems;
        for (int i = 0; i < _toastSlots.Length; i++)
        {
            ToastSlotWidgets slot = _toastSlots[i];
            if (i >= active.Count)
            {
                if (slot.RootGo.activeSelf)
                {
                    slot.RootGo.SetActive(false);
                    slot.BoundSequenceId = -1;
                }

                continue;
            }

            ToastNotificationItem item = active[i];
            if (!slot.RootGo.activeSelf)
            {
                slot.RootGo.SetActive(true);
                slot.LastAlpha = -1f;
                slot.LastPosX = float.NaN;
                slot.LastFillRatio = -1f;
            }

            if (slot.BoundSequenceId != item.SequenceId || slot.BoundRepeatCount != item.RepeatCount)
            {
                slot.BoundSequenceId = item.SequenceId;
                slot.BoundRepeatCount = item.RepeatCount;

                Color accent = ColorUtility.TryParseHtmlString(item.AccentHex, out Color parsed)
                    ? parsed
                    : new Color(0.95f, 0.78f, 0.36f, 1f);

                slot.AccentStripe.color = accent;
                slot.ProgressFillImage.color = new Color(accent.r, accent.g, accent.b, 0.90f);
                slot.IconImage.sprite = BarrelUiStyle.GetToastIconSprite(item.IconKind);
                slot.TagText.color = accent;
                slot.TagText.text = item.CategoryTag;
                slot.TitleText.text = item.Title;
                slot.BodyText.text = item.Body;
            }

            float enterT = Mathf.Clamp01(item.ElapsedSeconds / 0.22f);
            float easeOut = 1f - Mathf.Pow(1f - enterT, 3f);
            float slideX = (1f - easeOut) * 34f;
            float fadeOut = item.RemainingSeconds < 0.35f ? Mathf.Clamp01(item.RemainingSeconds / 0.35f) : 1f;
            float targetAlpha = easeOut * fadeOut;
            float targetY = -i * _cachedToastPitch;

            if (float.IsNaN(slot.LastPosX) || Mathf.Abs(slideX - slot.LastPosX) > 0.05f || Mathf.Abs(targetY - slot.LastPosY) > 0.05f)
            {
                slot.LastPosX = slideX;
                slot.LastPosY = targetY;
                slot.RootRect.anchoredPosition = new Vector2(slideX, targetY);
            }

            if (Mathf.Abs(targetAlpha - slot.LastAlpha) > 0.004f)
            {
                slot.LastAlpha = targetAlpha;
                slot.CanvasGroup.alpha = targetAlpha;
            }

            float fillRatio = item.NormalizedRemaining;
            if (Mathf.Abs(fillRatio - slot.LastFillRatio) > 0.002f)
            {
                slot.LastFillRatio = fillRatio;
                slot.ProgressFillRect.anchorMax = new Vector2(fillRatio, 1f);
            }
        }
    }

    private void BuildCompactHudBadge()
    {
        var hudBgGo = CreatePanelWithSprite(
            "CompactHudBadge",
            transform,
            sprite: BarrelUiStyle.GetPillSprite(),
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-14f, -12f),
            size: new Vector2(396f, 48f),
            tint: Color.white);
        _hudBadgeRoot = hudBgGo;
        _hudBadgeRect = _hudBadgeRoot.GetComponent<RectTransform>();

        _hudGlobalLine = CreateTmpLabel(
            "HudGlobalLine",
            _hudBadgeRoot.transform,
            fontSize: 12.8f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.96f, 0.93f, 0.86f, 0.98f),
            alignment: TextAlignmentOptions.MidlineRight,
            autoSize: true,
            minFontSize: 10.5f);
        SetStretchRect(_hudGlobalLine.rectTransform, left: 12f, right: 12f, top: 4f, bottom: 24f);

        _hudPersonalLine = CreateTmpLabel(
            "HudPersonalLine",
            _hudBadgeRoot.transform,
            fontSize: 11.8f,
            fontStyle: FontStyles.Normal,
            color: new Color(0.90f, 0.87f, 0.80f, 0.95f),
            alignment: TextAlignmentOptions.MidlineRight,
            autoSize: true,
            minFontSize: 10f);
        SetStretchRect(_hudPersonalLine.rectTransform, left: 12f, right: 12f, top: 24f, bottom: 4f);
    }

    private void BuildInventoryGuideCard()
    {
        // 416px genislik ile sag ust kosede zarif durur; ortadaki PlayerInventory ve Sort butonuna ASLA degmez!
        _guideCardRoot = CreateSlicedPanel(
            "InventoryConvoyGuideCard",
            transform,
            sprite: BarrelUiStyle.GetCardFrameSprite(),
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-20f, -22f),
            size: new Vector2(416f, 306f),
            tint: Color.white);
        _guideCardRect = _guideCardRoot.GetComponent<RectTransform>();

        // Ust Baslik + F8 Ipucu Rozeti
        _guideHeaderText = CreateTmpLabel(
            "HeaderTitle",
            _guideCardRoot.transform,
            fontSize: 15f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.98f, 0.84f, 0.52f, 1f),
            alignment: TextAlignmentOptions.MidlineLeft,
            autoSize: true,
            minFontSize: 12.5f);
        _guideHeaderText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _guideHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _guideHeaderText.rectTransform.pivot = new Vector2(0f, 1f);
        _guideHeaderText.rectTransform.offsetMin = new Vector2(16f, -34f);
        _guideHeaderText.rectTransform.offsetMax = new Vector2(-92f, -10f);

        GameObject hotkeyPill = CreateSlicedPanel(
            "HotkeyPill",
            _guideCardRoot.transform,
            sprite: BarrelUiStyle.GetInsetBoxSprite(),
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-14f, -11f),
            size: new Vector2(72f, 22f),
            tint: new Color(1f, 1f, 1f, 0.88f));

        _guideHotkeyHintText = CreateTmpLabel(
            "HotkeyLabel",
            hotkeyPill.transform,
            fontSize: 10.5f,
            fontStyle: FontStyles.Normal,
            color: new Color(0.84f, 0.78f, 0.66f, 0.95f),
            alignment: TextAlignmentOptions.Center,
            autoSize: true,
            minFontSize: 9f);
        SetStretchRect(_guideHotkeyHintText.rectTransform, 4f, 4f, 1f, 1f);

        // Sicak ahsap ayirici cizgi
        var dividerGo = new GameObject("HeaderDivider");
        dividerGo.transform.SetParent(_guideCardRoot.transform, false);
        var divRt = dividerGo.AddComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0f, 1f);
        divRt.anchorMax = new Vector2(1f, 1f);
        divRt.pivot = new Vector2(0.5f, 1f);
        divRt.anchoredPosition = new Vector2(0f, -39f);
        divRt.sizeDelta = new Vector2(-30f, 1f);
        var divImg = dividerGo.AddComponent<Image>();
        divImg.color = new Color(0.79f, 0.67f, 0.47f, 0.72f);
        divImg.raycastTarget = false;

        // Satir 1: Ortak Sal Evresi + Kayit + Varil
        _guideGlobalText = CreateTmpLabel(
            "GlobalSummaryRow",
            _guideCardRoot.transform,
            fontSize: 12.2f,
            fontStyle: FontStyles.Normal,
            color: new Color(0.95f, 0.92f, 0.85f, 1f),
            alignment: TextAlignmentOptions.MidlineLeft,
            autoSize: true,
            minFontSize: 10.5f);
        SetTopBox(_guideGlobalText.rectTransform, top: 45f, height: 20f, sidePadding: 16f);

        // Satir 2: Kisisel Ustalik + Bereket
        _guidePersonalText = CreateTmpLabel(
            "PersonalSummaryRow",
            _guideCardRoot.transform,
            fontSize: 12.2f,
            fontStyle: FontStyles.Normal,
            color: new Color(0.93f, 0.90f, 0.83f, 1f),
            alignment: TextAlignmentOptions.MidlineLeft,
            autoSize: true,
            minFontSize: 10.5f);
        SetTopBox(_guidePersonalText.rectTransform, top: 67f, height: 20f, sidePadding: 16f);

        // Yumusak koseli altin-kehribar XP ilerleme cubugu + uzerinde okunakli XP sayaci
        GameObject xpTrack = CreateSlicedPanel(
            "XpBarTrack",
            _guideCardRoot.transform,
            sprite: BarrelUiStyle.GetInsetBoxSprite(),
            anchorMin: new Vector2(0f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 1f),
            anchoredPos: new Vector2(0f, -92f),
            size: new Vector2(-32f, 18f),
            tint: Color.white);

        var fillGo = new GameObject("XpBarFill");
        fillGo.transform.SetParent(xpTrack.transform, false);
        var fillRt = fillGo.AddComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0.1f, 1f);
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);
        _xpFillBar = fillGo.AddComponent<Image>();
        _xpFillBar.sprite = BarrelUiStyle.GetWhiteFillSprite();
        _xpFillBar.type = Image.Type.Sliced;
        _xpFillBar.color = new Color(0.84f, 0.65f, 0.30f, 0.96f);
        _xpFillBar.raycastTarget = false;

        _xpBarLabelText = CreateTmpLabel(
            "XpBarLabel",
            xpTrack.transform,
            fontSize: 10.8f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.98f, 0.95f, 0.88f, 0.98f),
            alignment: TextAlignmentOptions.Center,
            autoSize: true,
            minFontSize: 9.5f);
        SetStretchRect(_xpBarLabelText.rectTransform, 8f, 8f, 0f, 0f);

        // Nasil Gelistirilir & Siradaki Hedef Kutusu (genis yukseklik + kelime sarma + otomatik boylandirma => KESILME IMKANSIZ)
        _guideHowToText = CreateTmpLabel(
            "HowToUpgradeBlock",
            _guideCardRoot.transform,
            fontSize: 11.8f,
            fontStyle: FontStyles.Normal,
            color: new Color(0.92f, 0.89f, 0.81f, 0.98f),
            alignment: TextAlignmentOptions.TopLeft,
            autoSize: true,
            minFontSize: 10f,
            wordWrap: true);
        _guideHowToText.lineSpacing = 6f;
        SetTopBox(_guideHowToText.rectTransform, top: 117f, height: 66f, sidePadding: 16f);

        // Alt Bolum: Konvoy Seyir Defteri ic karti + gorunur [ ‹ ] 1/15 [ › ] sayfalama kumesi
        GameObject loreBox = CreateSlicedPanel(
            "LoreJournalBox",
            _guideCardRoot.transform,
            sprite: BarrelUiStyle.GetInsetBoxSprite(),
            anchorMin: new Vector2(0f, 0f),
            anchorMax: new Vector2(1f, 0f),
            pivot: new Vector2(0.5f, 0f),
            anchoredPos: new Vector2(0f, 13f),
            size: new Vector2(-28f, 104f),
            tint: Color.white);

        _loreTitleText = CreateTmpLabel(
            "LoreTitle",
            loreBox.transform,
            fontSize: 12.5f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.98f, 0.84f, 0.50f, 1f),
            alignment: TextAlignmentOptions.MidlineLeft,
            autoSize: true,
            minFontSize: 10.5f);
        _loreTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _loreTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _loreTitleText.rectTransform.pivot = new Vector2(0f, 1f);
        _loreTitleText.rectTransform.offsetMin = new Vector2(12f, -29f);
        _loreTitleText.rectTransform.offsetMax = new Vector2(-124f, -5f);

        // Sayfalama kumesi: [ ‹ ]  0 / 15  [ › ]
        _prevLoreBtn = CreateNavButton(
            "PrevLoreBtn",
            loreBox.transform,
            BarrelUiFormatter.PrevButtonGlyph,
            new Vector2(-88f, -5f),
            () => CycleLoreChapter(-1),
            out _prevLoreBtnLabel);

        _lorePageText = CreateTmpLabel(
            "LorePageIndicator",
            loreBox.transform,
            fontSize: 11f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.87f, 0.81f, 0.70f, 0.96f),
            alignment: TextAlignmentOptions.Center,
            autoSize: false,
            minFontSize: 10f);
        _lorePageText.rectTransform.anchorMin = new Vector2(1f, 1f);
        _lorePageText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _lorePageText.rectTransform.pivot = new Vector2(1f, 1f);
        _lorePageText.rectTransform.anchoredPosition = new Vector2(-38f, -5f);
        _lorePageText.rectTransform.sizeDelta = new Vector2(48f, 22f);

        _nextLoreBtn = CreateNavButton(
            "NextLoreBtn",
            loreBox.transform,
            BarrelUiFormatter.NextButtonGlyph,
            new Vector2(-8f, -5f),
            () => CycleLoreChapter(+1),
            out _nextLoreBtnLabel);

        _loreBodyText = CreateTmpLabel(
            "LoreBody",
            loreBox.transform,
            fontSize: 11.6f,
            fontStyle: FontStyles.Italic,
            color: new Color(0.91f, 0.88f, 0.80f, 0.96f),
            alignment: TextAlignmentOptions.TopLeft,
            autoSize: true,
            minFontSize: 9.8f,
            wordWrap: true);
        _loreBodyText.lineSpacing = 5f;
        SetStretchRect(_loreBodyText.rectTransform, left: 12f, right: 12f, top: 33f, bottom: 8f);
    }

    private Button CreateNavButton(
        string name,
        Transform parent,
        string glyphText,
        Vector2 topRightOffset,
        UnityEngine.Events.UnityAction onClick,
        out TextMeshProUGUI labelOut)
    {
        GameObject btnGo = CreateSlicedPanel(
            name,
            parent,
            sprite: BarrelUiStyle.GetNavButtonSprite(),
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: topRightOffset,
            size: new Vector2(28f, 22f),
            tint: Color.white,
            raycastTarget: true);

        var bgImage = btnGo.GetComponent<Image>();
        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = bgImage;

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.12f, 0.96f, 1f);
        cb.pressedColor = new Color(0.82f, 0.74f, 0.62f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.55f, 0.50f, 0.44f, 0.42f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        labelOut = CreateTmpLabel(
            "Glyph",
            btnGo.transform,
            fontSize: 15f,
            fontStyle: FontStyles.Bold,
            color: new Color(0.24f, 0.15f, 0.08f, 1f),
            alignment: TextAlignmentOptions.Center,
            autoSize: false,
            minFontSize: 12f);
        labelOut.text = glyphText;
        SetStretchRect(labelOut.rectTransform, 0f, 0f, 0f, 1f);
        return btn;
    }

    private static GameObject CreatePanelWithSprite(
        string name,
        Transform parent,
        Sprite sprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 size,
        Color tint)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.color = tint;
        img.raycastTarget = false;
        return go;
    }

    private static GameObject CreateSlicedPanel(
        string name,
        Transform parent,
        Sprite sprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 size,
        Color tint,
        bool raycastTarget = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = tint;
        img.raycastTarget = raycastTarget;
        return go;
    }

    private TextMeshProUGUI CreateTmpLabel(
        string name,
        Transform parent,
        float fontSize,
        FontStyles fontStyle,
        Color color,
        TextAlignmentOptions alignment,
        bool autoSize,
        float minFontSize,
        bool wordWrap = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (_sdfFont != null)
        {
            tmp.font = _sdfFont;
        }

        if (_sdfUnderlayMaterial != null &&
            !string.Equals(name, "Glyph", StringComparison.Ordinal))
        {
            tmp.fontSharedMaterial = _sdfUnderlayMaterial;
        }

        tmp.fontSize = fontSize;
        tmp.fontStyle = fontStyle;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.enableWordWrapping = wordWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.enableAutoSizing = autoSize;
        if (autoSize)
        {
            tmp.fontSizeMin = minFontSize;
            tmp.fontSizeMax = fontSize;
        }

        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.extraPadding = true;
        return tmp;
    }

    private static void SetStretchRect(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void SetTopBox(RectTransform rt, float top, float height, float sidePadding)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -top);
        rt.sizeDelta = new Vector2(-sidePadding * 2f, height);
    }
}
