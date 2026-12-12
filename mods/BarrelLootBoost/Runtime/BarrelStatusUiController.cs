using System;
using RaftSimplified.BarrelLootBoost.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilya Raft'in ahsap/parsomen estetigiyle %100 uyumlu, sifir bulaniklik (SDF TextMeshProUGUI)
/// ve sifir kare-basi GC tahsisati (0 B/frame) ile calisan iki katmanli bilgi arayuzu:
/// 1) Oyun sirasinda sag ustte hafif, dikkat dagitmayan 2 satirlik Sal &amp; Ustalik rozeti (F8 ile gizlenebilir).
/// 2) Envanter (Tab, sandik kapali) acildiginda envanter izgarasi ve Sort butonuyla asla cakismayan
///    ferah "Sal Ilerlemesi ve Ufuk Konvoyu" rehber karti + etkilesimli Seyir Defteri okuyucusu.
/// </summary>
internal sealed class BarrelStatusUiController : MonoBehaviour
{
    private static BarrelStatusUiController? _instance;

    private Canvas? _canvas;
    private GraphicRaycaster? _raycaster;
    private TMP_FontAsset? _sdfFont;

    // 1) Sag ust kompakt F8 HUD rozeti
    private GameObject? _hudBadgeRoot;
    private TextMeshProUGUI? _hudGlobalLine;
    private TextMeshProUGUI? _hudPersonalLine;

    // 2) Envanter (Tab) Ilerleme Rehberi & Konvoy Seyir Defteri karti
    private GameObject? _guideCardRoot;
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

    private bool _hudUserHidden;
    private int _selectedLoreChapterId;
    private bool _forceDirty = true;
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
            _instance._activeAttackBanner = payload.IsArmoredBlock
                ? $"[!] Saldırı: 2x Zırh (%{payload.BlockHealthPercent})"
                : $"[!] Saldırı Altında (%{payload.BlockHealthPercent})";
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
    }

    private void Update()
    {
        try
        {
            if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value)
            {
                SetAllVisible(hudVisible: false, guideVisible: false);
                return;
            }

            bool inPlayableWorld = !Raft_Network.InMenuScene &&
                                   Raft_Network.WorldHasBeenRecieved &&
                                   !GameManager.IsLeavingGame;

            if (!inPlayableWorld)
            {
                SetAllVisible(hudVisible: false, guideVisible: false);
                return;
            }

            KeyCode toggleKey = Plugin.Settings.ToggleHudKey.Value;
            if (toggleKey != KeyCode.None &&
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
                CanvasHelper.ActiveMenu == MenuType.PauseMenu;

            bool showGuide = !pauseOrOtherBlockingMenu &&
                             inventoryAloneOpen &&
                             Plugin.Settings.ShowInventoryGuidePanel.Value;

            bool showHud = vanillaHudVisible &&
                           !pauseOrOtherBlockingMenu &&
                           !showGuide &&
                           !_hudUserHidden &&
                           Plugin.Settings.ShowCompactHudStatus.Value;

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

        KeyCode currentHotkey = Plugin.Settings.ToggleHudKey.Value;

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
            BarrelGuideViewModel guideVm = BarrelUiFormatter.BuildGuideModel(
                sharedStage: sharedStage,
                mastery: mastery,
                totalBarrels: currentBarrels,
                sharedLoreMask: sharedLoreMask,
                requestedLoreChapterId: _selectedLoreChapterId,
                hotkeyLabel: currentHotkey.ToString(),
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
        if (_sdfFont == null)
        {
            return;
        }

        TextMeshProUGUI[] allLabels = GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
        for (int i = 0; i < allLabels.Length; i++)
        {
            allLabels[i].font = _sdfFont;
        }
    }

    private void BuildCanvasHierarchy()
    {
        _sdfFont = BarrelUiStyle.GetOrCreateCrispTmpFont();

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.pixelPerfect = false;
        _canvas.sortingOrder = 14;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _raycaster = gameObject.AddComponent<GraphicRaycaster>();
        _raycaster.enabled = false;

        BuildCompactHudBadge();
        BuildInventoryGuideCard();
        SetAllVisible(hudVisible: false, guideVisible: false);
    }

    private void BuildCompactHudBadge()
    {
        _hudBadgeRoot = CreateSlicedPanel(
            "CompactHudBadge",
            transform,
            sprite: BarrelUiStyle.GetPillSprite(),
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-18f, -16f),
            size: new Vector2(384f, 48f),
            tint: new Color(1f, 1f, 1f, 0.90f));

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
        divImg.color = new Color(0.68f, 0.54f, 0.34f, 0.32f);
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
        _xpFillBar.sprite = BarrelUiStyle.GetPillSprite();
        _xpFillBar.type = Image.Type.Sliced;
        _xpFillBar.color = new Color(0.84f, 0.60f, 0.22f, 0.92f);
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
            color: new Color(0.98f, 0.90f, 0.72f, 1f),
            alignment: TextAlignmentOptions.Center,
            autoSize: false,
            minFontSize: 12f);
        labelOut.text = glyphText;
        SetStretchRect(labelOut.rectTransform, 0f, 0f, 0f, 1f);
        return btn;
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
