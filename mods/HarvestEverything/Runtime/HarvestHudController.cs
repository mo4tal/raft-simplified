using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using I2.Loc;
using RaftSimplified.HarvestEverything.Core;
using TMPro;
using UltimateWater;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Keskin SDF Türkçe tipografi (0 bulanıklık) ve Raft'ın doğal ahşap/parşömen paletine %100 uyumlu,
/// kare başına sıfır GC tahsisli (0 B/frame) nişangah altı hasat göstergesi ve F9 güvenlik bildirimi.
/// </summary>
internal sealed class HarvestHudController : MonoBehaviour
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";
    private const float AimScanIntervalSeconds = 0.065f;
    private const float ToastDisplayDurationSeconds = 1.85f;
    private const string TurkishWarmupChars =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789çğıİöşüÇĞÖŞÜÂâÎîÛû•/()-:[]! ";

    private static HarvestHudController? _instance;
    private static bool _isEnsuringI2Sources;
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private CanvasGroup? _pillGroup;
    private RectTransform? _pillRect;
    private int _lastPillScreenW = -1;
    private int _lastPillScreenH = -1;
    private float _lastPillCanvasH = -1f;
    private TextMeshProUGUI? _labelText;
    private GameObject? _barTrackObject;
    private Image? _barFillImage;

    private Sprite? _pillSprite;
    private Sprite? _barTrackSprite;
    private Sprite? _barSprite;
    private Texture2D? _pillTexture;
    private Texture2D? _barTrackTexture;
    private Texture2D? _barTexture;
    private Material? _labelUnderlayMaterial;
    private TMP_FontAsset? _createdTmpFont;

    private float _nextAimScanTime;
    private float _targetAlpha;
    private float _currentAlpha;
    private float _targetFill = 1f;
    private float _currentFill = 1f;
    private float _toastUntilTime;
    private string? _lastDisplayedText;
    private HarvestMaterialKind _lastMaterialColorKind;
    private bool _barTrackVisible = true;
    private bool _ownsVanillaAimSprite;
    private int _inspectedTargetId;

    public static void EnsureCreated()
    {
        if (_instance != null)
        {
            return;
        }

        var hostObject = new GameObject("RaftSimplified.HarvestEverything.HudHost")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };
        DontDestroyOnLoad(hostObject);
        _instance = hostObject.AddComponent<HarvestHudController>();
    }

    public static void DestroyInstance()
    {
        if (_instance != null)
        {
            ResetAimSpriteIfOwned(_instance);
            if (_instance.gameObject != null)
            {
                Destroy(_instance.gameObject);
            }

            _instance = null;
        }
    }

    public static void ResetHudState()
    {
        if (_instance == null)
        {
            return;
        }

        ResetAimSpriteIfOwned(_instance);
        _instance._targetAlpha = 0f;
        _instance._currentAlpha = 0f;
        _instance._toastUntilTime = 0f;
        _instance._inspectedTargetId = 0;
        if (_instance._pillGroup != null)
        {
            _instance._pillGroup.alpha = 0f;
        }
    }

    public static void NotifyTargetHit(int targetId, HarvestHitOutcome outcome)
    {
        if (_instance == null || Plugin.Settings == null || !Plugin.Settings.CachedShowCrosshairIndicator)
        {
            return;
        }

        if (outcome.IsBroken)
        {
            if (_instance._inspectedTargetId == targetId)
            {
                _instance._inspectedTargetId = 0;
                _instance._targetAlpha = 0f;
                ResetAimSpriteIfOwned(_instance);
            }

            return;
        }

        _instance._inspectedTargetId = targetId;
        _instance._toastUntilTime = 0f;
        _instance.ApplyTargetIndicatorState(
            outcome.MaterialKind,
            outcome.RemainingHits,
            outcome.TotalHitsRequired,
            snapFillImmediate: false);
    }

    private void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave;
        hideFlags |= HideFlags.HideAndDontSave;
        try
        {
            BuildHudHierarchy();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"HarvestHudController baslangic kurulumu atlandi: {ex.Message}");
        }
    }

    private int _lastHeldItemIndex = -999;
    private HarvestToolKind _lastResolvedNonHookTool = HarvestToolKind.None;

    private void Update()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled)
        {
            HideImmediate();
            return;
        }

        float unscaledNow = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        HarvestRuntimeController.TickTweens(dt);

        if (Raft_Network.InMenuScene || SaveAndLoad.IsGameLoading || GameManager.IsLeavingGame)
        {
            HideImmediate();
            return;
        }

        UpdateResponsivePillOffsetIfChanged();

        CanvasHelper? canvasHelper = ComponentManager<CanvasHelper>.Value;
        if (canvasHelper == null ||
            !canvasHelper.UIState ||
            CanvasHelper.ActiveMenu != MenuType.None ||
            IsSeaChartModalOpen() ||
            Dialogue_UI.IsShowingDialogue)
        {
            ResetAimSpriteIfOwned(this);
            SetCanvasGroupAlphaImmediate(0f);
            return;
        }

        // F9 Güvenlik Kipi Aç/Kapat tuşu (sohbet penceresi veya tuş atama ekranı açıkken tetiklenmez)
        KeyCode toggleKey = Plugin.Settings.CachedToggleSafetyModeKey;
        if (toggleKey != KeyCode.None &&
            !ChatTextFieldController.IsChatWindowSelected &&
            !KeybindInterface.AssigningKey &&
            Input.GetKeyDown(toggleKey))
        {
            bool enabledNow = HarvestRuntimeController.ToggleHarvestMode();
            if (!enabledNow)
            {
                ResetAimSpriteIfOwned(this);
            }

            ShowModeToast(enabledNow, unscaledNow);
        }

        if (unscaledNow < _toastUntilTime)
        {
            _targetAlpha = 1f;
            AnimateHud(dt);
            return;
        }

        Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
        if (localPlayer == null || !localPlayer.IsLocalPlayer || Player.LocalPlayerIsDead)
        {
            _targetAlpha = 0f;
            ResetAimSpriteIfOwned(this);
            AnimateHud(dt);
            return;
        }

        HarvestToolKind heldTool = ResolveHeldHarvestTool(localPlayer);
        if (heldTool == HarvestToolKind.None || !HarvestRuntimeController.CanHarvestRightNow())
        {
            _targetAlpha = 0f;
            _inspectedTargetId = 0;
            ResetAimSpriteIfOwned(this);
            AnimateHud(dt);
            return;
        }

        if (unscaledNow >= _nextAimScanTime)
        {
            _nextAimScanTime = unscaledNow + AimScanIntervalSeconds;
            RefreshAimTarget(canvasHelper, heldTool);
        }

        AnimateHud(dt);
    }

    private void RefreshAimTarget(CanvasHelper canvasHelper, HarvestToolKind heldTool)
    {
        float range = Plugin.Settings.CachedHarvestRange;
        if (!Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) ||
            hit.collider == null)
        {
            _targetAlpha = 0f;
            _inspectedTargetId = 0;
            ResetAimSpriteIfOwned(this);
            return;
        }

        if (!HarvestRuntimeController.TryInspectCollider(
                hit.collider,
                heldTool,
                out Transform? propRoot,
                out HarvestClassificationResult? classification,
                out int remainingHits,
                out int totalHits) ||
            propRoot == null ||
            classification == null)
        {
            _targetAlpha = 0f;
            _inspectedTargetId = 0;
            ResetAimSpriteIfOwned(this);
            return;
        }

        int newTargetId = propRoot.GetInstanceID();
        bool changedTarget = newTargetId != _inspectedTargetId;
        _inspectedTargetId = newTargetId;

        if (Plugin.Settings.CachedShowVanillaAimIcon && canvasHelper.centerAim != null)
        {
            canvasHelper.SetAimSprite(MapToolToAimSprite(heldTool));
            _ownsVanillaAimSprite = true;
        }
        else
        {
            ResetAimSpriteIfOwned(this);
        }

        if (Plugin.Settings.CachedShowCrosshairIndicator)
        {
            ApplyTargetIndicatorState(
                classification.MaterialKind,
                remainingHits,
                totalHits,
                snapFillImmediate: changedTarget);
        }
        else
        {
            _targetAlpha = 0f;
        }
    }

    private void ApplyTargetIndicatorState(
        HarvestMaterialKind kind,
        int remainingHits,
        int totalHits,
        bool snapFillImmediate)
    {
        SetBarTrackVisible(true);

        string readout = HarvestHudTextTable.GetTargetReadout(kind, remainingHits, totalHits);
        if (!ReferenceEquals(_lastDisplayedText, readout) && _labelText != null)
        {
            _labelText.text = readout;
            _lastDisplayedText = readout;
        }

        if (_lastMaterialColorKind != kind && _barFillImage != null)
        {
            _barFillImage.color = GetMaterialAccentColor(kind);
            _lastMaterialColorKind = kind;
        }

        float normalized = totalHits > 0 ? Mathf.Clamp01((float)remainingHits / totalHits) : 0f;
        _targetFill = normalized;
        if (snapFillImmediate)
        {
            _currentFill = normalized;
            if (_barFillImage != null)
            {
                _barFillImage.fillAmount = normalized;
            }
        }

        _targetAlpha = 1f;
    }

    private void ShowModeToast(bool isEnabled, float unscaledNow)
    {
        _toastUntilTime = unscaledNow + ToastDisplayDurationSeconds;
        SetBarTrackVisible(false);

        string toast = isEnabled
            ? HarvestHudTextTable.ModeEnabledToast
            : HarvestHudTextTable.ModeProtectedToast;

        if (!ReferenceEquals(_lastDisplayedText, toast) && _labelText != null)
        {
            _labelText.text = toast;
            _lastDisplayedText = toast;
        }

        _targetAlpha = 1f;
    }

    private void AnimateHud(float dt)
    {
        if (_pillGroup == null)
        {
            return;
        }

        float clampedDt = Mathf.Clamp(dt, 0f, 0.1f);
        if (!Mathf.Approximately(_currentAlpha, _targetAlpha))
        {
            float fadeSpeed = _targetAlpha > _currentAlpha ? 11f : 9f;
            _currentAlpha = Mathf.MoveTowards(_currentAlpha, _targetAlpha, clampedDt * fadeSpeed);
            _pillGroup.alpha = _currentAlpha;
        }

        if (_barTrackVisible && _barFillImage != null && !Mathf.Approximately(_currentFill, _targetFill))
        {
            _currentFill = Mathf.MoveTowards(_currentFill, _targetFill, clampedDt * 8.5f);
            _barFillImage.fillAmount = _currentFill;
        }
    }

    private void SetBarTrackVisible(bool visible)
    {
        if (_barTrackVisible == visible)
        {
            return;
        }

        _barTrackVisible = visible;
        if (_barTrackObject != null)
        {
            _barTrackObject.SetActive(visible);
        }

        if (_pillRect != null)
        {
            _pillRect.sizeDelta = visible ? new Vector2(180f, 38f) : new Vector2(236f, 30f);
        }
    }

    private void UpdateResponsivePillOffsetIfChanged()
    {
        if (_pillRect == null || _canvas == null || _canvasRect == null)
        {
            return;
        }

        float canvasH = _canvasRect.rect.height > 10f
            ? _canvasRect.rect.height
            : (Screen.height / Mathf.Max(0.01f, _canvas.scaleFactor));

        if (Screen.width == _lastPillScreenW &&
            Screen.height == _lastPillScreenH &&
            Mathf.Abs(canvasH - _lastPillCanvasH) <= 0.5f)
        {
            return;
        }

        _lastPillScreenW = Screen.width;
        _lastPillScreenH = Screen.height;
        _lastPillCanvasH = canvasH;

        float safeY = -Mathf.Clamp(canvasH * 0.041f, 34f, 48f);
        _pillRect.anchoredPosition = new Vector2(0f, Mathf.Round(safeY));
    }

    private void HideImmediate()
    {
        ResetAimSpriteIfOwned(this);
        _targetAlpha = 0f;
        _inspectedTargetId = 0;
        SetCanvasGroupAlphaImmediate(0f);
    }

    private void SetCanvasGroupAlphaImmediate(float alpha)
    {
        _currentAlpha = alpha;
        if (_pillGroup != null && !Mathf.Approximately(_pillGroup.alpha, alpha))
        {
            _pillGroup.alpha = alpha;
        }
    }

    private static void ResetAimSpriteIfOwned(HarvestHudController controller)
    {
        if (!controller._ownsVanillaAimSprite)
        {
            return;
        }

        CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
        if (canvas != null && canvas.centerAim != null)
        {
            canvas.SetAimSprite(AimSprite.Default);
        }

        controller._ownsVanillaAimSprite = false;
    }

    private HarvestToolKind ResolveHeldHarvestTool(Network_Player localPlayer)
    {
        PlayerItemManager? itemMgr = localPlayer.PlayerItemManager;
        if ((object?)itemMgr == null || itemMgr.useItemController == null)
        {
            _lastHeldItemIndex = -999;
            _lastResolvedNonHookTool = HarvestToolKind.None;
            return HarvestToolKind.None;
        }

        Item_Base? heldItem = itemMgr.useItemController.GetCurrentItemInHand();
        if ((object?)heldItem == null || heldItem == null)
        {
            _lastHeldItemIndex = -999;
            _lastResolvedNonHookTool = HarvestToolKind.None;
            return HarvestToolKind.None;
        }

        int uniqueIndex = heldItem.UniqueIndex;
        if (uniqueIndex == _lastHeldItemIndex && _lastResolvedNonHookTool != HarvestToolKind.Hook)
        {
            return _lastResolvedNonHookTool;
        }

        _lastHeldItemIndex = uniqueIndex;
        string name = heldItem.UniqueName ?? string.Empty;
        if (name.StartsWith("Axe", StringComparison.Ordinal))
        {
            _lastResolvedNonHookTool = HarvestToolKind.Axe;
            return HarvestToolKind.Axe;
        }

        if (string.Equals(name, "Machete", StringComparison.Ordinal))
        {
            _lastResolvedNonHookTool = HarvestToolKind.Machete;
            return HarvestToolKind.Machete;
        }

        if (string.Equals(name, "Shovel", StringComparison.Ordinal))
        {
            _lastResolvedNonHookTool = HarvestToolKind.Shovel;
            return HarvestToolKind.Shovel;
        }

        if (name.StartsWith("Hook_", StringComparison.Ordinal))
        {
            _lastResolvedNonHookTool = HarvestToolKind.Hook;
            // Kanca su üstünde fırlatma aracıyken su altında doğal kazı/söküm aletidir
            PersonController? pc = localPlayer.PersonController;
            if (pc != null && (pc.SubmersionState != SubmersionState.None || pc.controllerType == ControllerType.Water))
            {
                return HarvestToolKind.Hook;
            }

            return HarvestToolKind.None;
        }

        _lastResolvedNonHookTool = HarvestToolKind.None;
        return HarvestToolKind.None;
    }

    private static AimSprite MapToolToAimSprite(HarvestToolKind tool) =>
        tool switch
        {
            HarvestToolKind.Axe => AimSprite.Choppable,
            HarvestToolKind.Machete => AimSprite.Macheteable,
            HarvestToolKind.Shovel => AimSprite.Shovelable,
            HarvestToolKind.Hook => AimSprite.Mineable,
            _ => AimSprite.Default,
        };

    private static Color GetMaterialAccentColor(HarvestMaterialKind kind) =>
        kind switch
        {
            // Ekran Görüntüsü 1 & 2 doğal parşömen/ada paleti (sıfır neon)
            HarvestMaterialKind.Wood => new Color(0.784f, 0.678f, 0.471f, 0.98f),    // #C8AD78
            HarvestMaterialKind.Foliage => new Color(0.510f, 0.659f, 0.365f, 0.98f), // #82A85D
            HarvestMaterialKind.Crate => new Color(0.831f, 0.608f, 0.345f, 0.98f),   // #D49B58
            HarvestMaterialKind.Stone => new Color(0.710f, 0.686f, 0.635f, 0.98f),   // #B5AFA2
            HarvestMaterialKind.Metal => new Color(0.624f, 0.698f, 0.741f, 0.98f),   // #9FB2BD
            HarvestMaterialKind.Plastic => new Color(0.478f, 0.698f, 0.749f, 0.98f), // #7AB2BF
            HarvestMaterialKind.Glass => new Color(0.769f, 0.851f, 0.871f, 0.98f),   // #C4D9DE
            _ => new Color(0.784f, 0.678f, 0.471f, 0.98f),
        };

    private void BuildHudHierarchy()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 14;
        _canvas.pixelPerfect = false;
        _canvasRect = _canvas.GetComponent<RectTransform>();

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        _pillSprite = CreateFeatheredCompassVignetteSprite(out _pillTexture);
        _barTrackSprite = CreateRecessedBarWellSprite(out _barTrackTexture);
        _barSprite = CreateRoundedBarSprite(out _barTexture);

        var pillObj = new GameObject("HarvestTargetPill");
        pillObj.transform.SetParent(transform, worldPositionStays: false);

        _pillRect = pillObj.AddComponent<RectTransform>();
        _pillRect.anchorMin = new Vector2(0.5f, 0.5f);
        _pillRect.anchorMax = new Vector2(0.5f, 0.5f);
        _pillRect.pivot = new Vector2(0.5f, 1f);
        _pillRect.anchoredPosition = new Vector2(0f, -44f);
        _pillRect.sizeDelta = new Vector2(180f, 38f);

        _pillGroup = pillObj.AddComponent<CanvasGroup>();
        _pillGroup.alpha = 0f;
        _pillGroup.interactable = false;
        _pillGroup.blocksRaycasts = false;

        // PlayerCompass gibi kenarsız yumuşak vinyet arka plan
        Image pillBg = pillObj.AddComponent<Image>();
        pillBg.sprite = _pillSprite;
        pillBg.type = Image.Type.Simple;
        pillBg.raycastTarget = false;

        // Başlık / Kalan vuruş metni (PlayerCompass stili tek geçişli SDF Underlay gölgeli fildişi)
        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(pillObj.transform, worldPositionStays: false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.34f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(12f, 1f);
        labelRect.offsetMax = new Vector2(-12f, -2f);

        _labelText = labelObj.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset? resolvedFont = ResolveCrispTurkishTmpFont();
        if (resolvedFont != null)
        {
            _labelText.font = resolvedFont;
            if (resolvedFont.material != null && resolvedFont.material.shader != null)
            {
                ShaderUtilities.GetShaderPropertyIDs();
                var mat = new Material(resolvedFont.material)
                {
                    name = "RaftSimplified_HarvestHud_UnderlaySDF",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.03f, 0.02f, 0.01f, 0.85f));
                }
                if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                {
                    mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.38f);
                }
                if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                {
                    mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.48f);
                }
                if (mat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                {
                    mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.10f);
                }
                if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                {
                    mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.22f);
                }

                _labelUnderlayMaterial = mat;
                _labelText.fontSharedMaterial = mat;
            }
        }

        _labelText.fontSize = 14f;
        _labelText.enableAutoSizing = true;
        _labelText.fontSizeMin = 11f;
        _labelText.fontSizeMax = 14f;
        _labelText.fontStyle = FontStyles.Bold;
        _labelText.color = new Color(0.980f, 0.961f, 0.910f, 0.99f);
        _labelText.alignment = TextAlignmentOptions.Center;
        _labelText.enableWordWrapping = false;
        _labelText.overflowMode = TextOverflowModes.Ellipsis;
        _labelText.richText = false;
        _labelText.raycastTarget = false;
        _labelText.extraPadding = true;

        // Vanilla Ekran Görüntüsü 1 ahşap gömülü ince dayanıklılık çubuğu (#4A331C yuva + #3E2A17 dış kontur)
        _barTrackObject = new GameObject("ProgressTrack");
        _barTrackObject.transform.SetParent(pillObj.transform, worldPositionStays: false);
        RectTransform trackRect = _barTrackObject.AddComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0.5f, 0f);
        trackRect.anchorMax = new Vector2(0.5f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 5f);
        trackRect.sizeDelta = new Vector2(124f, 6f);

        Image trackBg = _barTrackObject.AddComponent<Image>();
        trackBg.sprite = _barTrackSprite;
        trackBg.type = Image.Type.Sliced;
        trackBg.color = Color.white;
        trackBg.raycastTarget = false;

        var fillObj = new GameObject("ProgressFill");
        fillObj.transform.SetParent(_barTrackObject.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);

        _barFillImage = fillObj.AddComponent<Image>();
        _barFillImage.sprite = _barSprite;
        _barFillImage.type = Image.Type.Filled;
        _barFillImage.fillMethod = Image.FillMethod.Horizontal;
        _barFillImage.fillOrigin = 0;
        _barFillImage.fillAmount = 1f;
        _barFillImage.color = GetMaterialAccentColor(HarvestMaterialKind.Wood);
        _barFillImage.raycastTarget = false;
    }

    private TMP_FontAsset? ResolveCrispTurkishTmpFont()
    {
        // 1. Oncelik: TurkishLocalization tarafindan olusturulmus RaftTurkishFallback_DynamicSDF varsa paylas
        TMP_FontAsset? sharedFallback = TryFindSharedTurkishTmpFallback();
        if (sharedFallback != null)
        {
            if (sharedFallback.atlasPopulationMode == AtlasPopulationMode.Dynamic)
            {
                try
                {
                    sharedFallback.TryAddCharacters(TurkishWarmupChars, out _);
                }
                catch
                {
                    // Paylasilan SDF atlas on isitma atlandi
                }
            }

            return sharedFallback;
        }

        // 2. Oncelik: Raft'in gomulu font verisi ("Include Font Data") tasiyan Noto/Roboto TTF fontundan SDF uret.
        // ASLA Font.CreateDynamicFontFromOSFont(...) veya builtin Arial.ttf uzerinde CreateFontAsset cagrilmaz!
        Font? bundledSource = TryFindBundledRaftDynamicFont();
        if (bundledSource != null)
        {
            try
            {
                TMP_FontAsset? sdfAsset = TMP_FontAsset.CreateFontAsset(
                    bundledSource,
                    samplingPointSize: 44,
                    atlasPadding: 5,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 1024,
                    atlasHeight: 1024,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (sdfAsset != null)
                {
                    sdfAsset.name = "HarvestEverything_CrispDynamicSDF";
                    sdfAsset.hideFlags |= HideFlags.HideAndDontSave;
                    if (sdfAsset.material != null)
                    {
                        sdfAsset.material.hideFlags |= HideFlags.HideAndDontSave;
                    }

                    if (sdfAsset.atlasTextures != null)
                    {
                        for (int i = 0; i < sdfAsset.atlasTextures.Length; i++)
                        {
                            if (sdfAsset.atlasTextures[i] != null)
                            {
                                sdfAsset.atlasTextures[i].hideFlags |= HideFlags.HideAndDontSave;
                            }
                        }
                    }

                    sdfAsset.TryAddCharacters(TurkishWarmupChars, out _);
                    _createdTmpFont = sdfAsset;
                    return sdfAsset;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogDebug($"HarvestEverything SDF font olusturma uyarisi: {ex.Message}");
            }
        }

        // 3. Oncelik: Raft'in kendi paketli TMP_FontAsset varliklari (NotoSans-ExtraCondensedSemiBold SDF / calibrib SDF 2 / default)
        return TryFindBundledRaftTmpFontAsset();
    }

    private static TMP_FontAsset? TryFindSharedTurkishTmpFallback()
    {
        try
        {
            List<TMP_FontAsset>? globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null)
            {
                for (int i = 0; i < globalFallbacks.Count; i++)
                {
                    TMP_FontAsset candidate = globalFallbacks[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }
        }
        catch
        {
            // Resources taramasina gec
        }

        try
        {
            TMP_FontAsset[] loadedTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int i = 0; i < loadedTmp.Length; i++)
            {
                TMP_FontAsset candidate = loadedTmp[i];
                if (candidate != null &&
                    string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static void EnsureI2SourcesInitializedSafely()
    {
        if (_isEnsuringI2Sources)
        {
            return;
        }

        if (LocalizationManager.Sources == null || LocalizationManager.Sources.Count == 0)
        {
            _isEnsuringI2Sources = true;
            try
            {
                LocalizationManager.InitializeIfNeeded();
            }
            catch
            {
                // Kaynaklar hazir degilse Resources taramasi ile devam et
            }
            finally
            {
                _isEnsuringI2Sources = false;
            }
        }
    }

    private static Font? TryFindBundledRaftDynamicFont()
    {
        string[] bundledNames =
        {
            "NotoSemiCondensedRussianRegular",
            "NotoSemiCondensedRussianBold",
            "Roboto-Regular",
        };

        try
        {
            EnsureI2SourcesInitializedSafely();

            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int n = 0; n < bundledNames.Length; n++)
                {
                    string wanted = bundledNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(wanted) is Font found && SupportsTurkish(found))
                        {
                            return found;
                        }
                    }
                }
            }

            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int n = 0; n < bundledNames.Length; n++)
            {
                string wanted = bundledNames[n];
                for (int i = 0; i < fonts.Length; i++)
                {
                    Font f = fonts[i];
                    if (f != null &&
                        f.dynamic &&
                        string.Equals(f.name, wanted, StringComparison.OrdinalIgnoreCase) &&
                        SupportsTurkish(f))
                    {
                        return f;
                    }
                }
            }
        }
        catch
        {
            // Hazir TMP_FontAsset yedegine gec
        }

        return null;
    }

    private static TMP_FontAsset? TryFindBundledRaftTmpFontAsset()
    {
        string[] preferredTmpNames =
        {
            "NotoSans-ExtraCondensedSemiBold SDF",
            "calibrib SDF 2",
        };

        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int n = 0; n < preferredTmpNames.Length; n++)
                {
                    string wanted = preferredTmpNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(wanted) is TMP_FontAsset foundTmp)
                        {
                            return foundTmp;
                        }
                    }
                }
            }

            TMP_FontAsset[] allTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int n = 0; n < preferredTmpNames.Length; n++)
            {
                string wanted = preferredTmpNames[n];
                for (int i = 0; i < allTmp.Length; i++)
                {
                    TMP_FontAsset candidate = allTmp[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
            if (ch != null && ch.notebookHotkeyText != null && ch.notebookHotkeyText.font != null)
            {
                return ch.notebookHotkeyText.font;
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static bool SupportsTurkish(Font font)
    {
        try
        {
            if (font.dynamic)
            {
                font.RequestCharactersInTexture(RequiredTurkishGlyphs, 16, FontStyle.Normal);
            }

            for (int i = 0; i < RequiredTurkishGlyphs.Length; i++)
            {
                if (!font.HasCharacter(RequiredTurkishGlyphs[i]))
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Sprite CreateFeatheredCompassVignetteSprite(out Texture2D texture)
    {
        const int width = 96;
        const int height = 32;

        texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = "HarvestHudVignette",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float ny = ((y + 0.5f) / height * 2f) - 1f;
            float ay = 1f - SmoothStep(0.15f, 1.0f, Mathf.Abs(ny));
            for (int x = 0; x < width; x++)
            {
                float nx = ((x + 0.5f) / width * 2f) - 1f;
                float ax = 1f - SmoothStep(0.28f, 1.0f, Mathf.Abs(nx));
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(ax * ay * 98f), 0, 255);
                pixels[(y * width) + x] = new Color32(24, 19, 14, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite CreateRecessedBarWellSprite(out Texture2D texture)
    {
        const int size = 20;
        const float radius = 2.5f;

        texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "HarvestHudTrackWell",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        Color outerBorder = new(0.243f, 0.165f, 0.090f, 0.98f); // #3E2A17
        Color topBevel = new(0.620f, 0.490f, 0.329f, 0.45f);    // #9E7D54
        Color wellFill = new(0.290f, 0.200f, 0.110f, 0.92f);    // #4A331C

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = SignedDistanceRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                float cov = Mathf.Clamp01(0.5f - dist);
                if (cov <= 0.002f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rimMix = 1f - Mathf.Clamp01((-dist - 0.15f) / 0.95f);
                Color col = Color.Lerp(wellFill, outerBorder, rimMix);
                if (y >= size - 3 && dist < -0.9f)
                {
                    col = Color.Lerp(col, new Color(topBevel.r, topBevel.g, topBevel.b, col.a), topBevel.a);
                }

                col.a *= cov;
                pixels[y * size + x] = col;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(5f, 5f, 5f, 5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - (2f * t));
    }

    private static Sprite CreateRoundedBarSprite(out Texture2D texture)
    {
        const int width = 16;
        const int height = 8;
        const float radius = 3.2f;

        texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
        {
            name = "HarvestHudBar",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float highlight = Mathf.Lerp(0.86f, 1.0f, (float)y / (height - 1));
            for (int x = 0; x < width; x++)
            {
                float dist = SignedDistanceRoundedRect(x + 0.5f, y + 0.5f, width, height, radius);
                float alpha = Mathf.Clamp01(0.5f - dist);
                byte lum = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * highlight), 0, 255);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * alpha), 0, 255);
                pixels[y * width + x] = new Color32(lum, lum, lum, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(4f, 3f, 4f, 3f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static float SignedDistanceRoundedRect(float px, float py, float width, float height, float radius)
    {
        float halfW = width * 0.5f - radius;
        float halfH = height * 0.5f - radius;
        float dx = Mathf.Abs(px - width * 0.5f) - halfW;
        float dy = Mathf.Abs(py - height * 0.5f) - halfH;
        float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
        float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
        return outside + inside - radius;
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

    private void OnDestroy()
    {
        ResetAimSpriteIfOwned(this);

        if (_pillSprite != null)
        {
            Destroy(_pillSprite);
            _pillSprite = null;
        }

        if (_barTrackSprite != null)
        {
            Destroy(_barTrackSprite);
            _barTrackSprite = null;
        }

        if (_barSprite != null)
        {
            Destroy(_barSprite);
            _barSprite = null;
        }

        if (_pillTexture != null)
        {
            Destroy(_pillTexture);
            _pillTexture = null;
        }

        if (_barTrackTexture != null)
        {
            Destroy(_barTrackTexture);
            _barTrackTexture = null;
        }

        if (_barTexture != null)
        {
            Destroy(_barTexture);
            _barTexture = null;
        }

        if (_labelUnderlayMaterial != null)
        {
            Destroy(_labelUnderlayMaterial);
            _labelUnderlayMaterial = null;
        }

        if (_createdTmpFont != null)
        {
            if (_createdTmpFont.atlasTextures != null)
            {
                for (int i = 0; i < _createdTmpFont.atlasTextures.Length; i++)
                {
                    if (_createdTmpFont.atlasTextures[i] != null)
                    {
                        Destroy(_createdTmpFont.atlasTextures[i]);
                    }
                }
            }

            if (_createdTmpFont.material != null)
            {
                Destroy(_createdTmpFont.material);
            }

            Destroy(_createdTmpFont);
            _createdTmpFont = null;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }
}
