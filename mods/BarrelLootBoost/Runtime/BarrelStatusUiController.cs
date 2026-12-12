using System;
using RaftSimplified.BarrelLootBoost.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilla Raft gorunumune uyumlu, ekrani bogmayan iki katmanli bilgi arayuzu:
/// 1) Oyun sirasinda sag ustte cok sade 2 satirlik Global Sal + Kisisel Seviye rozeti (F8 ile gizlenebilir).
/// 2) Envanter (Tab, sandik kapali) acildiginda komutsuz "Nasil Gelistirilir?" rehberi + Konvoy Lore okuyucu.
/// Tum metinler %100 ASCII Turkce olarak cizilir (kutu karakter cikmaz).
/// </summary>
internal sealed class BarrelStatusUiController : MonoBehaviour
{
    private static BarrelStatusUiController? _instance;

    private Canvas? _canvas;
    private GraphicRaycaster? _raycaster;
    private Font? _raftFont;

    private GameObject? _hudBadgeRoot;
    private Text? _hudGlobalLine;
    private Text? _hudPersonalLine;

    private GameObject? _guideCardRoot;
    private Text? _guideHeaderText;
    private Text? _guideGlobalText;
    private Text? _guidePersonalText;
    private Image? _xpFillBar;
    private Text? _guideHowToText;
    private Text? _loreTitleText;
    private Text? _loreBodyText;
    private Button? _prevLoreBtn;
    private Button? _nextLoreBtn;

    private bool _hudUserHidden;
    private int _selectedLoreChapterId;
    private float _nextRefreshTime;

    // Ortak (Global) Sal durumu
    private ProgressionStage _globalStage = ProgressionStage.Stage0_EarlyRaft;
    private uint _globalLoreMask;
    private string _activeAttackBanner = string.Empty;
    private float _attackBannerExpiresAt;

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
                ? $"[!] Saldiri: 2x Zirh (%{payload.BlockHealthPercent})"
                : $"[!] Saldiri Altinda (%{payload.BlockHealthPercent})";
            _instance._attackBannerExpiresAt = Time.unscaledTime + 7.5f;
        }

        _instance._nextRefreshTime = 0f;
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

        _instance._nextRefreshTime = 0f;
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
        _instance._nextRefreshTime = 0f;
    }

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        BuildCanvasHierarchy();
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
                Input.GetKeyDown(toggleKey))
            {
                _hudUserHidden = !_hudUserHidden;
                _nextRefreshTime = 0f;
            }

            PlayerInventory? playerInv = ComponentManager<PlayerInventory>.Value;
            AdoptVanillaFontIfAvailable(playerInv);

            bool inventoryAloneOpen =
                CanvasHelper.ActiveMenu == MenuType.Inventory &&
                playerInv != null &&
                playerInv.secondInventory == null;

            bool pauseOrOtherBlockingMenu =
                CanvasHelper.ActiveMenu == MenuType.PauseMenu;

            bool showGuide = !pauseOrOtherBlockingMenu &&
                             inventoryAloneOpen &&
                             Plugin.Settings.ShowInventoryGuidePanel.Value;

            bool showHud = !pauseOrOtherBlockingMenu &&
                           !showGuide &&
                           !_hudUserHidden &&
                           Plugin.Settings.ShowCompactHudStatus.Value;

            SetAllVisible(hudVisible: showHud, guideVisible: showGuide);

            if ((showHud || showGuide) && Time.unscaledTime >= _nextRefreshTime)
            {
                _nextRefreshTime = Time.unscaledTime + 0.45f;
                RefreshContent(showGuide);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Durum UI guncellenirken hata: {ex.Message}");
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

    private void RefreshContent(bool refreshFullGuide)
    {
        WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);

        ProgressionOptions progOpts = Plugin.Settings.BuildProgressionOptions();
        ProgressionEvaluation eval = progOpts.EnableProgressionScaling
            ? RaftProgressionReader.EvaluateCurrent(progOpts, out _)
            : new ProgressionEvaluation(
                ProgressionStage.Stage0_EarlyRaft,
                "Klasik Mod",
                "Seviyelendirme kapali",
                ProgressionSnapshot.Empty,
                "Progression ayari acilarak 15 seviye etkinlestirilebilir.");

        RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
        ProgressionStage sharedStage = eval.Stage > _globalStage ? eval.Stage : _globalStage;
        _globalStage = sharedStage;

        uint sharedLoreMask = stats.UnlockedLoreMask | _globalLoreMask;
        _globalLoreMask = sharedLoreMask;

        DetailedMasteryInfo mastery = ProgressionEvaluator.EvaluateMastery(sharedStage, stats.SalvageXp, progOpts);
        int unlockedLoreCount = LoreCatalog.CountUnlocked(sharedLoreMask);

        string attackSuffix = (Time.unscaledTime < _attackBannerExpiresAt && !string.IsNullOrEmpty(_activeAttackBanner))
            ? $"  <color=#FFB067>{_activeAttackBanner}</color>"
            : string.Empty;

        string stageShort = ProgressionEvaluator.GetStageDisplayName(sharedStage);
        if (_hudGlobalLine != null)
        {
            _hudGlobalLine.text = AsciiTurkish.Sanitize(
                $"<color=#DFC08E>SAL:</color> {stageShort}  |  <color=#8ED8F8>Konvoy:</color> {unlockedLoreCount}/{LoreCatalog.TotalChapters}{attackSuffix}");
        }

        if (_hudPersonalLine != null)
        {
            string xpPart = mastery.IsMaxLevel
                ? $"XP {mastery.SalvageXp} (MAKS)"
                : (mastery.IsWaitingForNextStage
                    ? $"XP {mastery.SalvageXp} (Evre Bekliyor)"
                    : $"XP {mastery.SalvageXp}/{mastery.NextDegreeTargetXp}");

            _hudPersonalLine.text = AsciiTurkish.Sanitize(
                $"<color=#A9E59B>SEN:</color> Sv.{mastery.Level}/15 ({mastery.LevelTitle})  |  {xpPart}  |  +{mastery.RelativeLuckBonus * 100f:0.#}% Bereket");
        }

        if (!refreshFullGuide)
        {
            return;
        }

        if (_guideHeaderText != null)
        {
            _guideHeaderText.text = AsciiTurkish.Sanitize("SAL SEVIYESI VE UFUK KONVOYU REHBERI");
        }

        if (_guideGlobalText != null)
        {
            string globalAttackLine = (Time.unscaledTime < _attackBannerExpiresAt && !string.IsNullOrEmpty(_activeAttackBanner))
                ? $"\n<color=#FFB067>Ortak Uyari: {_activeAttackBanner}</color>"
                : string.Empty;

            _guideGlobalText.text = AsciiTurkish.Sanitize(
                $"<color=#E6C58E>Ortak Sal Evresi:</color> {stageShort}  |  <color=#8ED8F8>Acilan Kayit:</color> {unlockedLoreCount}/{LoreCatalog.TotalChapters}{globalAttackLine}");
        }

        if (_guidePersonalText != null)
        {
            _guidePersonalText.text = AsciiTurkish.Sanitize(
                $"<color=#A9E59B>Kisisel Ustalik:</color> {mastery.ProgressSummaryLine}  |  Varil: {stats.TotalBarrels}");
        }

        if (_xpFillBar != null)
        {
            float ratio;
            if (mastery.IsMaxLevel || mastery.IsWaitingForNextStage)
            {
                ratio = 1f;
            }
            else
            {
                int span = Math.Max(1, mastery.NextDegreeTargetXp - mastery.CurrentDegreeStartXp);
                ratio = Mathf.Clamp01((float)(mastery.SalvageXp - mastery.CurrentDegreeStartXp) / span);
            }

            _xpFillBar.rectTransform.anchorMax = new Vector2(ratio, 1f);
        }

        if (_guideHowToText != null)
        {
            LoreChapter? nextLore = LoreCatalog.GetNextLocked(sharedLoreMask);
            string nextLoreHint = nextLore != null
                ? $"Siradaki Konvoy Kaydi (#{nextLore.Id}): Sv.{nextLore.RequiredLevel} ve {nextLore.RequiredSalvageXp} XP ({nextLore.NextHint})"
                : "Tum 15 Ufuk Konvoyu kaydi acildi!";

            _guideHowToText.text = AsciiTurkish.Sanitize(
                $"<color=#FFD27D>Nasil Gelistirilir?</color> {mastery.NextStageHowToUpgrade}\n" +
                $"<color=#8ED8F8>Hedef Ipucu:</color> {nextLoreHint}");
        }

        RefreshLoreReaderSection(sharedLoreMask);
    }

    private void RefreshLoreReaderSection(uint sharedLoreMask)
    {
        if (_loreTitleText == null || _loreBodyText == null)
        {
            return;
        }

        if (sharedLoreMask == 0u)
        {
            _loreTitleText.text = AsciiTurkish.Sanitize("Konvoy Seyir Defteri (Henuz Kayit Acilmadi)");
            _loreBodyText.text = AsciiTurkish.Sanitize(
                "Denizdeki varil ve kasalari topladikca (3 XP'den itibaren) Ufuk Konvoyu'nun muhurlu " +
                "hikaye kayitlari ve ozel ganimetleri burada otomatik acilir.");
            SetLoreButtonsInteractable(canPrev: false, canNext: false);
            return;
        }

        if (_selectedLoreChapterId < 1 || !LoreCatalog.IsUnlocked(sharedLoreMask, _selectedLoreChapterId))
        {
            LoreChapter? latest = LoreCatalog.GetLatestUnlocked(sharedLoreMask);
            _selectedLoreChapterId = latest?.Id ?? 1;
        }

        LoreChapter? active = LoreCatalog.GetById(_selectedLoreChapterId) ?? LoreCatalog.GetLatestUnlocked(sharedLoreMask);
        if (active == null)
        {
            return;
        }

        _loreTitleText.text = AsciiTurkish.Sanitize(
            $"Konvoy Kaydi #{active.Id}/{LoreCatalog.TotalChapters} - {active.Title}");
        _loreBodyText.text = AsciiTurkish.Sanitize($"\"{active.StoryText}\"");

        bool hasPrev = FindAdjacentUnlocked(sharedLoreMask, active.Id, -1) > 0;
        bool hasNext = FindAdjacentUnlocked(sharedLoreMask, active.Id, +1) > 0;
        SetLoreButtonsInteractable(hasPrev, hasNext);
    }

    private void SetLoreButtonsInteractable(bool canPrev, bool canNext)
    {
        if (_prevLoreBtn != null)
        {
            _prevLoreBtn.interactable = canPrev;
        }

        if (_nextLoreBtn != null)
        {
            _nextLoreBtn.interactable = canNext;
        }
    }

    private void CycleLoreChapter(int direction)
    {
        uint mask = _globalLoreMask | Plugin.RollTracker.UnlockedLoreMask;
        int target = FindAdjacentUnlocked(mask, _selectedLoreChapterId, direction);
        if (target > 0)
        {
            _selectedLoreChapterId = target;
            RefreshLoreReaderSection(mask);
        }
    }

    private static int FindAdjacentUnlocked(uint mask, int currentId, int step)
    {
        int cursor = currentId + step;
        while (cursor >= 1 && cursor <= LoreCatalog.TotalChapters)
        {
            if (LoreCatalog.IsUnlocked(mask, cursor))
            {
                return cursor;
            }

            cursor += step;
        }

        return 0;
    }

    private void AdoptVanillaFontIfAvailable(PlayerInventory? playerInv)
    {
        if (_raftFont != null && _raftFont.name != "Arial")
        {
            return;
        }

        Font? candidate = playerInv != null && playerInv.itemNameText != null
            ? playerInv.itemNameText.font
            : null;

        if (candidate == null || candidate == _raftFont)
        {
            return;
        }

        _raftFont = candidate;
        ApplyFontToAll(_raftFont);
    }

    private void ApplyFontToAll(Font font)
    {
        Text[] texts = GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i].font = font;
        }
    }

    private void BuildCanvasHierarchy()
    {
        _raftFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
        _hudBadgeRoot = CreatePanel(
            "CompactHudBadge",
            transform,
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-18f, -14f),
            size: new Vector2(430f, 48f),
            bgColor: new Color(0.11f, 0.09f, 0.06f, 0.62f),
            borderColor: new Color(0.70f, 0.56f, 0.35f, 0.40f));

        _hudGlobalLine = CreateText(
            "HudGlobalLine",
            _hudBadgeRoot.transform,
            fontSize: 13,
            fontStyle: FontStyle.Bold,
            color: new Color(0.95f, 0.92f, 0.84f, 0.96f),
            alignment: TextAnchor.MiddleRight);
        SetStretchRect(_hudGlobalLine.rectTransform, left: 10f, right: 10f, top: 4f, bottom: 24f);

        _hudPersonalLine = CreateText(
            "HudPersonalLine",
            _hudBadgeRoot.transform,
            fontSize: 12,
            fontStyle: FontStyle.Normal,
            color: new Color(0.88f, 0.85f, 0.78f, 0.92f),
            alignment: TextAnchor.MiddleRight);
        SetStretchRect(_hudPersonalLine.rectTransform, left: 10f, right: 10f, top: 24f, bottom: 4f);
    }

    private void BuildInventoryGuideCard()
    {
        _guideCardRoot = CreatePanel(
            "InventoryConvoyGuideCard",
            transform,
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-22f, -20f),
            size: new Vector2(450f, 250f),
            bgColor: new Color(0.14f, 0.10f, 0.07f, 0.91f),
            borderColor: new Color(0.74f, 0.59f, 0.37f, 0.70f));

        _guideHeaderText = CreateText(
            "Header",
            _guideCardRoot.transform,
            fontSize: 14,
            fontStyle: FontStyle.Bold,
            color: new Color(1.00f, 0.83f, 0.47f, 1f),
            alignment: TextAnchor.MiddleLeft);
        SetTopBox(_guideHeaderText.rectTransform, top: 10f, height: 20f, sidePadding: 14f);

        _guideGlobalText = CreateText(
            "GlobalRow",
            _guideCardRoot.transform,
            fontSize: 12,
            fontStyle: FontStyle.Normal,
            color: new Color(0.95f, 0.92f, 0.85f, 1f),
            alignment: TextAnchor.UpperLeft);
        SetTopBox(_guideGlobalText.rectTransform, top: 33f, height: 30f, sidePadding: 14f);

        _guidePersonalText = CreateText(
            "PersonalRow",
            _guideCardRoot.transform,
            fontSize: 12,
            fontStyle: FontStyle.Normal,
            color: new Color(0.92f, 0.90f, 0.82f, 1f),
            alignment: TextAnchor.MiddleLeft);
        SetTopBox(_guidePersonalText.rectTransform, top: 64f, height: 18f, sidePadding: 14f);

        // Vanilla ahsap tonlu ince XP cubugu
        GameObject xpBg = CreatePanel(
            "XpBarBg",
            _guideCardRoot.transform,
            anchorMin: new Vector2(0f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 1f),
            anchoredPos: new Vector2(0f, -86f),
            size: new Vector2(-28f, 7f),
            bgColor: new Color(0.06f, 0.05f, 0.04f, 0.85f),
            borderColor: new Color(0.50f, 0.40f, 0.26f, 0.45f));

        var fillGo = new GameObject("XpBarFill");
        fillGo.transform.SetParent(xpBg.transform, false);
        var fillRect = fillGo.AddComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0.35f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        _xpFillBar = fillGo.AddComponent<Image>();
        _xpFillBar.color = new Color(0.85f, 0.65f, 0.28f, 0.95f);
        _xpFillBar.raycastTarget = false;

        _guideHowToText = CreateText(
            "HowToUpgrade",
            _guideCardRoot.transform,
            fontSize: 12,
            fontStyle: FontStyle.Normal,
            color: new Color(0.93f, 0.90f, 0.82f, 1f),
            alignment: TextAnchor.UpperLeft);
        SetTopBox(_guideHowToText.rectTransform, top: 99f, height: 52f, sidePadding: 14f);

        // Alt bolum: Konvoy Lore defteri
        GameObject loreBox = CreatePanel(
            "LoreInnerBox",
            _guideCardRoot.transform,
            anchorMin: new Vector2(0f, 0f),
            anchorMax: new Vector2(1f, 0f),
            pivot: new Vector2(0.5f, 0f),
            anchoredPos: new Vector2(0f, 10f),
            size: new Vector2(-24f, 84f),
            bgColor: new Color(0.09f, 0.07f, 0.05f, 0.72f),
            borderColor: new Color(0.60f, 0.48f, 0.30f, 0.40f));

        _loreTitleText = CreateText(
            "LoreTitle",
            loreBox.transform,
            fontSize: 12,
            fontStyle: FontStyle.Bold,
            color: new Color(1.00f, 0.84f, 0.50f, 1f),
            alignment: TextAnchor.MiddleLeft);
        _loreTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _loreTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _loreTitleText.rectTransform.pivot = new Vector2(0f, 1f);
        _loreTitleText.rectTransform.offsetMin = new Vector2(10f, -24f);
        _loreTitleText.rectTransform.offsetMax = new Vector2(-68f, -4f);

        _loreBodyText = CreateText(
            "LoreBody",
            loreBox.transform,
            fontSize: 11,
            fontStyle: FontStyle.Italic,
            color: new Color(0.90f, 0.87f, 0.79f, 0.96f),
            alignment: TextAnchor.UpperLeft);
        SetStretchRect(_loreBodyText.rectTransform, left: 10f, right: 10f, top: 26f, bottom: 6f);

        _prevLoreBtn = CreateMiniNavButton("PrevLoreBtn", loreBox.transform, "<", new Vector2(-38f, -4f), () => CycleLoreChapter(-1));
        _nextLoreBtn = CreateMiniNavButton("NextLoreBtn", loreBox.transform, ">", new Vector2(-8f, -4f), () => CycleLoreChapter(+1));
    }

    private Button CreateMiniNavButton(
        string name,
        Transform parent,
        string label,
        Vector2 topRightOffset,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGo = CreatePanel(
            name,
            parent,
            anchorMin: new Vector2(1f, 1f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: topRightOffset,
            size: new Vector2(26f, 20f),
            bgColor: new Color(0.24f, 0.18f, 0.12f, 0.95f),
            borderColor: new Color(0.78f, 0.62f, 0.38f, 0.70f),
            raycastTarget: true);

        var btn = btnGo.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.10f, 0.95f, 1f);
        cb.pressedColor = new Color(0.85f, 0.78f, 0.65f, 1f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.45f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        Text txt = CreateText(
            "Label",
            btnGo.transform,
            fontSize: 12,
            fontStyle: FontStyle.Bold,
            color: new Color(0.98f, 0.90f, 0.72f, 1f),
            alignment: TextAnchor.MiddleCenter);
        SetStretchRect(txt.rectTransform, 0f, 0f, 0f, 0f);
        return btn;
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color borderColor,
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
        img.color = bgColor;
        img.raycastTarget = raycastTarget;

        var outline = go.AddComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(1f, -1f);
        return go;
    }

    private Text CreateText(
        string name,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        Color color,
        TextAnchor alignment)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var txt = go.AddComponent<Text>();
        txt.font = _raftFont;
        txt.fontSize = fontSize;
        txt.fontStyle = fontStyle;
        txt.color = color;
        txt.alignment = alignment;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.supportRichText = true;
        txt.raycastTarget = false;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.80f);
        shadow.effectDistance = new Vector2(1f, -1f);
        return txt;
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
