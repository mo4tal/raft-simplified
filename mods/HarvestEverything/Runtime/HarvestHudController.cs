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
/// kare başına sıfır GC tahsisli (0 B/frame) nişangah altı hasat göstergesi:
/// - 27+ yerel dile uyumlu (TR/EN) özgül nesne arketipi + kalan vuruş
/// - Vuruş sayısına bölünmüş dayanıklılık çubuğu çentikleri (önceden havuzlanmış)
/// - İsteğe bağlı beklenen kaynak önizleme satırı ve F9 güvenlik bildirimi
/// </summary>
internal sealed class HarvestHudController : MonoBehaviour
{
    private const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string RequiredTurkishGlyphs = "çÇğĞıİöÖşŞüÜ";
    private const float AimScanIntervalSeconds = 0.065f;
    private const float LanguagePollIntervalSeconds = 2.0f;
    private const float ToastDisplayDurationSeconds = 1.85f;
    private const int MaxSegmentDividers = HarvestHudTextTable.MaxCachedHitSlots - 1;
    private const string TurkishWarmupChars =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789çğıİöşüÇĞÖŞÜÂâÎîÛû•·/()-:[]! ";

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguage");

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageCodeFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguageCode");

    private static HarvestHudController? _instance;
    private static bool _isEnsuringI2Sources;
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;

    private Canvas? _canvas;
    private RectTransform? _canvasRect;
    private CanvasGroup? _pillGroup;
    private RectTransform? _pillRect;
    private RectTransform? _labelRect;
    private RectTransform? _barTrackRect;
    private int _lastPillScreenW = -1;
    private int _lastPillScreenH = -1;
    private float _lastPillCanvasH = -1f;
    private TextMeshProUGUI? _labelText;
    private TextMeshProUGUI? _yieldPreviewText;
    private GameObject? _yieldPreviewObject;
    private GameObject? _barTrackObject;
    private Image? _barFillImage;
    private RectTransform?[] _segmentDividers = new RectTransform?[MaxSegmentDividers];
    private int _lastSegmentTotalHits = -1;

    private Sprite? _pillSprite;
    private Sprite? _barTrackSprite;
    private Sprite? _barSprite;
    private Texture2D? _pillTexture;
    private Texture2D? _barTrackTexture;
    private Texture2D? _barTexture;
    private Material? _labelUnderlayMaterial;
    private TMP_FontAsset? _createdTmpFont;

    private float _nextAimScanTime;
    private float _nextLanguagePollTime;
    private bool _cachedIsTurkish = true;
    private float _targetAlpha;
    private float _currentAlpha;
    private float _targetFill = 1f;
    private float _currentFill = 1f;
    private float _toastUntilTime;
    private string? _lastDisplayedText;
    private string? _lastDisplayedYieldText;
    private HarvestMaterialKind _lastMaterialColorKind;
    private bool _barTrackVisible = true;
    private bool _yieldPreviewVisible = true;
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
            outcome.SubSpecies,
            outcome.Archetype,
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

        UpdateLanguageCacheIfNeeded(unscaledNow);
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

        if (!ResolveActiveAimTool(localPlayer, out HarvestToolKind heldTool, out float effectiveRange) ||
            !HarvestRuntimeController.CanHarvestRightNow())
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
            RefreshAimTarget(canvasHelper, heldTool, effectiveRange);
        }

        AnimateHud(dt);
    }

    private void UpdateLanguageCacheIfNeeded(float unscaledNow)
    {
        HarvestLanguageMode mode = Plugin.Settings.CachedHudLanguage;
        if (mode == HarvestLanguageMode.Turkish)
        {
            _cachedIsTurkish = true;
            return;
        }

        if (mode == HarvestLanguageMode.English)
        {
            _cachedIsTurkish = false;
            return;
        }

        if (unscaledNow < _nextLanguagePollTime)
        {
            return;
        }

        _nextLanguagePollTime = unscaledNow + LanguagePollIntervalSeconds;
        try
        {
            string? lang = CurrentLanguageFieldRef(null!);
            string? code = CurrentLanguageCodeFieldRef(null!);
            if (string.IsNullOrEmpty(lang) && string.IsNullOrEmpty(code))
            {
                return;
            }

            bool isTr =
                (!string.IsNullOrEmpty(lang) &&
                 (lang!.IndexOf("turk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                  lang.IndexOf("türk", StringComparison.OrdinalIgnoreCase) >= 0)) ||
                (!string.IsNullOrEmpty(code) &&
                 code!.StartsWith("tr", StringComparison.OrdinalIgnoreCase));

            _cachedIsTurkish = isTr;
        }
        catch
        {
            // Mevcut dil önbelleğini koru
        }
    }

    private bool ResolveActiveAimTool(Network_Player localPlayer, out HarvestToolKind toolKind, out float range)
    {
        range = Plugin.Settings.CachedHarvestRange;
        if (!HarvestRuntimeController.TryResolveHeldTool(localPlayer, out toolKind, out _))
        {
            return false;
        }

        if (toolKind == HarvestToolKind.Hook)
        {
            PersonController? pc = localPlayer.PersonController;
            bool underwater = pc != null && (pc.SubmersionState != SubmersionState.None || pc.controllerType == ControllerType.Water);
            if (underwater)
            {
                return true;
            }

            if (Plugin.Settings.CachedAllowHookCloseScrapeAboveWater)
            {
                range = HarvestRuntimeController.GetEffectiveCloseHookRange();
                return true;
            }

            toolKind = HarvestToolKind.None;
            return false;
        }

        return true;
    }

    private void RefreshAimTarget(CanvasHelper canvasHelper, HarvestToolKind heldTool, float range)
    {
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
                classification.SubSpecies,
                classification.Archetype,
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
        TreeSubSpecies subSpecies,
        HarvestPropArchetype archetype,
        int remainingHits,
        int totalHits,
        bool snapFillImmediate)
    {
        bool showYieldPreview = Plugin.Settings != null && Plugin.Settings.CachedShowYieldPreviewOnHud;
        string yieldPreview = showYieldPreview
            ? HarvestHudTextTable.GetYieldPreview(kind, subSpecies, _cachedIsTurkish)
            : string.Empty;
        bool hasYieldLine = yieldPreview.Length > 0;

        SetPillLayoutMode(barVisible: true, yieldVisible: hasYieldLine);
        UpdateSegmentDividers(totalHits);

        string readout = HarvestHudTextTable.GetTargetReadout(archetype, remainingHits, totalHits, _cachedIsTurkish);
        if (!ReferenceEquals(_lastDisplayedText, readout) && _labelText != null)
        {
            _labelText.text = readout;
            _lastDisplayedText = readout;
        }

        if (hasYieldLine && !ReferenceEquals(_lastDisplayedYieldText, yieldPreview) && _yieldPreviewText != null)
        {
            _yieldPreviewText.text = yieldPreview;
            _lastDisplayedYieldText = yieldPreview;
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

    private void UpdateSegmentDividers(int totalHits)
    {
        int clamped = Mathf.Clamp(totalHits, 1, HarvestHudTextTable.MaxCachedHitSlots);
        if (_lastSegmentTotalHits == clamped)
        {
            return;
        }

        _lastSegmentTotalHits = clamped;
        int needed = clamped - 1;
        for (int i = 0; i < MaxSegmentDividers; i++)
        {
            RectTransform? notch = _segmentDividers[i];
            if (notch == null)
            {
                continue;
            }

            if (i < needed)
            {
                float frac = (float)(i + 1) / clamped;
                notch.anchorMin = new Vector2(frac, 0f);
                notch.anchorMax = new Vector2(frac, 1f);
                notch.anchoredPosition = Vector2.zero;
                if (!notch.gameObject.activeSelf)
                {
                    notch.gameObject.SetActive(true);
                }
            }
            else if (notch.gameObject.activeSelf)
            {
                notch.gameObject.SetActive(false);
            }
        }
    }

    private void ShowModeToast(bool isEnabled, float unscaledNow)
    {
        _toastUntilTime = unscaledNow + ToastDisplayDurationSeconds;
        SetPillLayoutMode(barVisible: false, yieldVisible: false);

        string toast = HarvestHudTextTable.GetModeToast(isEnabled, _cachedIsTurkish);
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

    private void SetPillLayoutMode(bool barVisible, bool yieldVisible)
    {
        if (_barTrackVisible == barVisible && _yieldPreviewVisible == yieldVisible)
        {
            return;
        }

        _barTrackVisible = barVisible;
        _yieldPreviewVisible = yieldVisible;

        if (_barTrackObject != null)
        {
            _barTrackObject.SetActive(barVisible);
        }

        if (_yieldPreviewObject != null)
        {
            _yieldPreviewObject.SetActive(barVisible && yieldVisible);
        }

        if (_pillRect != null)
        {
            if (!barVisible)
            {
                _pillRect.sizeDelta = new Vector2(240f, 30f);
            }
            else if (yieldVisible)
            {
                _pillRect.sizeDelta = new Vector2(224f, 54f);
            }
            else
            {
                _pillRect.sizeDelta = new Vector2(210f, 40f);
            }
        }

        if (_labelRect != null)
        {
            if (!barVisible)
            {
                _labelRect.anchorMin = new Vector2(0f, 0f);
                _labelRect.anchorMax = new Vector2(1f, 1f);
                _labelRect.offsetMin = new Vector2(12f, 2f);
                _labelRect.offsetMax = new Vector2(-12f, -2f);
            }
            else if (yieldVisible)
            {
                _labelRect.anchorMin = new Vector2(0f, 1f);
                _labelRect.anchorMax = new Vector2(1f, 1f);
                _labelRect.pivot = new Vector2(0.5f, 1f);
                _labelRect.anchoredPosition = new Vector2(0f, -2f);
                _labelRect.sizeDelta = new Vector2(-20f, 22f);
            }
            else
            {
                _labelRect.anchorMin = new Vector2(0f, 1f);
                _labelRect.anchorMax = new Vector2(1f, 1f);
                _labelRect.pivot = new Vector2(0.5f, 1f);
                _labelRect.anchoredPosition = new Vector2(0f, -3f);
                _labelRect.sizeDelta = new Vector2(-20f, 22f);
            }
        }

        if (_barTrackRect != null && barVisible)
        {
            _barTrackRect.anchoredPosition = yieldVisible ? new Vector2(0f, 20f) : new Vector2(0f, 6f);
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

    private static AimSprite MapToolToAimSprite(HarvestToolKind tool) =>
        tool switch
        {
            HarvestToolKind.Axe => AimSprite.Choppable,
            HarvestToolKind.Machete => AimSprite.Macheteable,
            HarvestToolKind.Shovel => AimSprite.Shovelable,
            HarvestToolKind.Hook => AimSprite.Mineable,
            HarvestToolKind.Shears => AimSprite.Shearable,
            _ => AimSprite.Default,
        };

    private static Color GetMaterialAccentColor(HarvestMaterialKind kind) =>
        kind switch
        {
            // Doğal parşömen/ada paleti (sıfır neon)
            HarvestMaterialKind.Wood => new Color(0.784f, 0.678f, 0.471f, 0.98f),          // #C8AD78
            HarvestMaterialKind.Foliage => new Color(0.510f, 0.659f, 0.365f, 0.98f),       // #82A85D
            HarvestMaterialKind.Crate => new Color(0.831f, 0.608f, 0.345f, 0.98f),         // #D49B58
            HarvestMaterialKind.Stone => new Color(0.710f, 0.686f, 0.635f, 0.98f),         // #B5AFA2
            HarvestMaterialKind.Metal => new Color(0.624f, 0.698f, 0.741f, 0.98f),         // #9FB2BD
            HarvestMaterialKind.Plastic => new Color(0.478f, 0.698f, 0.749f, 0.98f),       // #7AB2BF
            HarvestMaterialKind.Glass => new Color(0.769f, 0.851f, 0.871f, 0.98f),         // #C4D9DE
            HarvestMaterialKind.Fabric => new Color(0.820f, 0.753f, 0.616f, 0.98f),        // #D1C09D
            HarvestMaterialKind.ClayAndCeramic => new Color(0.780f, 0.541f, 0.396f, 0.98f),// #C78A65
            HarvestMaterialKind.TechScrap => new Color(0.765f, 0.616f, 0.431f, 0.98f),     // #C39D6E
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
        _pillRect.sizeDelta = new Vector2(224f, 54f);

        _pillGroup = pillObj.AddComponent<CanvasGroup>();
        _pillGroup.alpha = 0f;
        _pillGroup.interactable = false;
        _pillGroup.blocksRaycasts = false;

        Image pillBg = pillObj.AddComponent<Image>();
        pillBg.sprite = _pillSprite;
        pillBg.type = Image.Type.Simple;
        pillBg.raycastTarget = false;

        TMP_FontAsset? resolvedFont = ResolveCrispTurkishTmpFont();
        if (resolvedFont != null && resolvedFont.material != null && resolvedFont.material.shader != null)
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
        }

        // Başlık / Arketip + Kalan vuruş metni
        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(pillObj.transform, worldPositionStays: false);
        _labelRect = labelObj.AddComponent<RectTransform>();
        _labelRect.anchorMin = new Vector2(0f, 1f);
        _labelRect.anchorMax = new Vector2(1f, 1f);
        _labelRect.pivot = new Vector2(0.5f, 1f);
        _labelRect.anchoredPosition = new Vector2(0f, -2f);
        _labelRect.sizeDelta = new Vector2(-20f, 22f);

        _labelText = labelObj.AddComponent<TextMeshProUGUI>();
        ApplyFontAndMaterial(_labelText, resolvedFont);
        _labelText.fontSize = 14f;
        _labelText.enableAutoSizing = true;
        _labelText.fontSizeMin = 10.5f;
        _labelText.fontSizeMax = 14f;
        _labelText.fontStyle = FontStyles.Bold;
        _labelText.color = new Color(0.980f, 0.961f, 0.910f, 0.99f);
        _labelText.alignment = TextAlignmentOptions.Center;
        _labelText.enableWordWrapping = false;
        _labelText.overflowMode = TextOverflowModes.Ellipsis;
        _labelText.richText = false;
        _labelText.raycastTarget = false;
        _labelText.extraPadding = false;

        // Vanilla ahşap gömülü ince dayanıklılık çubuğu (#4A331C yuva + #3E2A17 dış kontur)
        _barTrackObject = new GameObject("ProgressTrack");
        _barTrackObject.transform.SetParent(pillObj.transform, worldPositionStays: false);
        _barTrackRect = _barTrackObject.AddComponent<RectTransform>();
        _barTrackRect.anchorMin = new Vector2(0.5f, 0f);
        _barTrackRect.anchorMax = new Vector2(0.5f, 0f);
        _barTrackRect.pivot = new Vector2(0.5f, 0f);
        _barTrackRect.anchoredPosition = new Vector2(0f, 20f);
        _barTrackRect.sizeDelta = new Vector2(142f, 7f);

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

        // Önceden tahsis edilmiş vuruş çentikleri (0 runtime Instantiate)
        Color dividerColor = new(0.145f, 0.094f, 0.047f, 0.82f);
        for (int i = 0; i < MaxSegmentDividers; i++)
        {
            var divObj = new GameObject("SegDiv");
            divObj.transform.SetParent(_barTrackObject.transform, worldPositionStays: false);
            RectTransform divRect = divObj.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0.5f, 0f);
            divRect.anchorMax = new Vector2(0.5f, 1f);
            divRect.pivot = new Vector2(0.5f, 0.5f);
            divRect.sizeDelta = new Vector2(1.25f, -2f);
            divRect.anchoredPosition = Vector2.zero;

            Image divImg = divObj.AddComponent<Image>();
            divImg.color = dividerColor;
            divImg.raycastTarget = false;

            divObj.SetActive(false);
            _segmentDividers[i] = divRect;
        }

        // İnce beklenen kaynak önizleme satırı (0 B/frame)
        _yieldPreviewObject = new GameObject("YieldPreview");
        _yieldPreviewObject.transform.SetParent(pillObj.transform, worldPositionStays: false);
        RectTransform yieldRect = _yieldPreviewObject.AddComponent<RectTransform>();
        yieldRect.anchorMin = new Vector2(0f, 0f);
        yieldRect.anchorMax = new Vector2(1f, 0f);
        yieldRect.pivot = new Vector2(0.5f, 0f);
        yieldRect.anchoredPosition = new Vector2(0f, 3f);
        yieldRect.sizeDelta = new Vector2(-20f, 16f);

        _yieldPreviewText = _yieldPreviewObject.AddComponent<TextMeshProUGUI>();
        ApplyFontAndMaterial(_yieldPreviewText, resolvedFont);
        _yieldPreviewText.fontSize = 10.5f;
        _yieldPreviewText.enableAutoSizing = true;
        _yieldPreviewText.fontSizeMin = 8.5f;
        _yieldPreviewText.fontSizeMax = 10.5f;
        _yieldPreviewText.fontStyle = FontStyles.Normal;
        _yieldPreviewText.color = new Color(0.910f, 0.871f, 0.776f, 0.86f);
        _yieldPreviewText.alignment = TextAlignmentOptions.Center;
        _yieldPreviewText.enableWordWrapping = false;
        _yieldPreviewText.overflowMode = TextOverflowModes.Ellipsis;
        _yieldPreviewText.richText = false;
        _yieldPreviewText.raycastTarget = false;
        _yieldPreviewText.extraPadding = false;
    }

    private void ApplyFontAndMaterial(TextMeshProUGUI textComponent, TMP_FontAsset? resolvedFont)
    {
        if (resolvedFont != null)
        {
            textComponent.font = resolvedFont;
        }

        if (_labelUnderlayMaterial != null)
        {
            textComponent.fontSharedMaterial = _labelUnderlayMaterial;
        }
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

        // 3. Oncelik: Raft'in kendi paketli TMP_FontAsset varliklari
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
