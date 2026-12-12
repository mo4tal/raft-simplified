using System;
using System.IO;
using RaftSimplified.HarvestEverything.Core;
using TMPro;
using UltimateWater;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Keskin SDF Türkçe tipografi (0 bulanıklık) ve Raft'ın doğal ahşap/parşömen paletine %100 uyumlu,
/// kare başına sıfır GC tahsisli (0 B/frame) nişangah altı hasat göstergesi ve F9 güvenlik bildirimi.
/// </summary>
internal sealed class HarvestHudController : MonoBehaviour
{
    private const float AimScanIntervalSeconds = 0.065f;
    private const float ToastDisplayDurationSeconds = 1.85f;
    private const string TurkishWarmupChars =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789çğıİöşüÇĞÖŞÜ•/()-:[] ";

    private static readonly string[] PreferredOsFontFileTokens =
    {
        "segoeui.ttf",
        "arial.ttf",
        "calibri.ttf",
        "tahoma.ttf",
        "liberationsans-regular",
        "dejavusans.ttf",
        "notosans-regular",
        "ubuntu-r.ttf",
    };

    private static readonly string[] FallbackFontPaths =
    {
        "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arial.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/liberation/LiberationSans-Regular.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        "/usr/share/fonts/noto/NotoSans-Regular.ttf",
    };

    private static HarvestHudController? _instance;

    private Canvas? _canvas;
    private CanvasGroup? _pillGroup;
    private RectTransform? _pillRect;
    private TextMeshProUGUI? _labelText;
    private GameObject? _barTrackObject;
    private Image? _barFillImage;

    private Sprite? _pillSprite;
    private Sprite? _barSprite;
    private Texture2D? _pillTexture;
    private Texture2D? _barTexture;
    private TMP_FontAsset? _createdTmpFont;
    private Font? _createdSourceFont;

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
        if (_instance == null || Plugin.Settings == null || !Plugin.Settings.ShowCrosshairIndicator.Value)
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
        BuildHudHierarchy();
    }

    private void Update()
    {
        if (Plugin.Settings == null || !Plugin.Settings.Enabled.Value)
        {
            HideImmediate();
            return;
        }

        float unscaledNow = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        HarvestRuntimeController.TickTweens(dt);

        if (Raft_Network.InMenuScene || SaveAndLoad.IsGameLoading)
        {
            HideImmediate();
            return;
        }

        CanvasHelper? canvasHelper = ComponentManager<CanvasHelper>.Value;
        if (canvasHelper == null || !canvasHelper.UIState || CanvasHelper.ActiveMenu != MenuType.None)
        {
            ResetAimSpriteIfOwned(this);
            SetCanvasGroupAlphaImmediate(0f);
            return;
        }

        // F9 Güvenlik Kipi Aç/Kapat tuşu (sohbet penceresi veya tuş atama ekranı açıkken tetiklenmez)
        KeyCode toggleKey = Plugin.Settings.ToggleSafetyModeKey.Value;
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
        float range = Mathf.Clamp(Plugin.Settings.HarvestRange.Value, 2f, 8f);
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

        if (Plugin.Settings.ShowVanillaAimIcon.Value && canvasHelper.centerAim != null)
        {
            canvasHelper.SetAimSprite(MapToolToAimSprite(heldTool));
            _ownsVanillaAimSprite = true;
        }
        else
        {
            ResetAimSpriteIfOwned(this);
        }

        if (Plugin.Settings.ShowCrosshairIndicator.Value)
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
            _pillRect.sizeDelta = visible ? new Vector2(198f, 44f) : new Vector2(246f, 34f);
        }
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

    private static HarvestToolKind ResolveHeldHarvestTool(Network_Player localPlayer)
    {
        PlayerItemManager? itemMgr = localPlayer.PlayerItemManager;
        if (itemMgr == null || itemMgr.useItemController == null)
        {
            return HarvestToolKind.None;
        }

        Item_Base? heldItem = itemMgr.useItemController.GetCurrentItemInHand();
        if (heldItem == null)
        {
            return HarvestToolKind.None;
        }

        string name = heldItem.UniqueName ?? string.Empty;
        if (name.StartsWith("Axe", StringComparison.Ordinal))
        {
            return HarvestToolKind.Axe;
        }

        if (string.Equals(name, "Machete", StringComparison.Ordinal))
        {
            return HarvestToolKind.Machete;
        }

        if (string.Equals(name, "Shovel", StringComparison.Ordinal))
        {
            return HarvestToolKind.Shovel;
        }

        if (name.StartsWith("Hook_", StringComparison.Ordinal))
        {
            // Kanca su üstünde fırlatma aracıyken su altında doğal kazı/söküm aletidir
            PersonController? pc = localPlayer.PersonController;
            if (pc != null && (pc.SubmersionState != SubmersionState.None || pc.controllerType == ControllerType.Water))
            {
                return HarvestToolKind.Hook;
            }
        }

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
            HarvestMaterialKind.Wood => new Color(0.88f, 0.69f, 0.38f, 0.96f),
            HarvestMaterialKind.Foliage => new Color(0.55f, 0.79f, 0.45f, 0.96f),
            HarvestMaterialKind.Crate => new Color(0.86f, 0.62f, 0.34f, 0.96f),
            HarvestMaterialKind.Stone => new Color(0.73f, 0.77f, 0.80f, 0.96f),
            HarvestMaterialKind.Metal => new Color(0.66f, 0.76f, 0.84f, 0.96f),
            HarvestMaterialKind.Plastic => new Color(0.52f, 0.79f, 0.88f, 0.96f),
            HarvestMaterialKind.Glass => new Color(0.76f, 0.90f, 0.95f, 0.96f),
            _ => new Color(0.88f, 0.69f, 0.38f, 0.96f),
        };

    private void BuildHudHierarchy()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 14;
        _canvas.pixelPerfect = false;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        _pillSprite = CreateNineSliceWoodPillSprite(out _pillTexture);
        _barSprite = CreateRoundedBarSprite(out _barTexture);

        var pillObj = new GameObject("HarvestTargetPill");
        pillObj.transform.SetParent(transform, worldPositionStays: false);

        _pillRect = pillObj.AddComponent<RectTransform>();
        _pillRect.anchorMin = new Vector2(0.5f, 0.5f);
        _pillRect.anchorMax = new Vector2(0.5f, 0.5f);
        _pillRect.pivot = new Vector2(0.5f, 1f);
        _pillRect.anchoredPosition = new Vector2(0f, -44f);
        _pillRect.sizeDelta = new Vector2(198f, 44f);

        _pillGroup = pillObj.AddComponent<CanvasGroup>();
        _pillGroup.alpha = 0f;
        _pillGroup.interactable = false;
        _pillGroup.blocksRaycasts = false;

        Image pillBg = pillObj.AddComponent<Image>();
        pillBg.sprite = _pillSprite;
        pillBg.type = Image.Type.Sliced;
        pillBg.raycastTarget = false;

        // Başlık / Kalan vuruş metni (Keskin SDF TextMeshProUGUI — Outline bulanıklığı YOK!)
        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(pillObj.transform, worldPositionStays: false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.34f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(12f, 1f);
        labelRect.offsetMax = new Vector2(-12f, -3f);

        _labelText = labelObj.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset? resolvedFont = ResolveCrispTurkishTmpFont();
        if (resolvedFont != null)
        {
            _labelText.font = resolvedFont;
        }

        _labelText.fontSize = 15f;
        _labelText.fontStyle = FontStyles.Normal;
        _labelText.color = new Color(0.96f, 0.93f, 0.85f, 0.98f);
        _labelText.alignment = TextAlignmentOptions.Center;
        _labelText.enableWordWrapping = false;
        _labelText.overflowMode = TextOverflowModes.Ellipsis;
        _labelText.richText = false;
        _labelText.raycastTarget = false;
        _labelText.extraPadding = true;

        // İnce ilerleme / dayanıklılık çubuğu
        _barTrackObject = new GameObject("ProgressTrack");
        _barTrackObject.transform.SetParent(pillObj.transform, worldPositionStays: false);
        RectTransform trackRect = _barTrackObject.AddComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 7f);
        trackRect.sizeDelta = new Vector2(-26f, 5f);

        Image trackBg = _barTrackObject.AddComponent<Image>();
        trackBg.sprite = _barSprite;
        trackBg.type = Image.Type.Sliced;
        trackBg.color = new Color(0.09f, 0.07f, 0.05f, 0.85f);
        trackBg.raycastTarget = false;

        var fillObj = new GameObject("ProgressFill");
        fillObj.transform.SetParent(_barTrackObject.transform, worldPositionStays: false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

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
        // 1. OS üzerindeki gerçek TTF/OTF dosyasından keskin SDF TMP_FontAsset üret (Windows + Linux/Proton uyumlu)
        string? bestFontPath = FindBestOsUnicodeFontPath();
        if (!string.IsNullOrEmpty(bestFontPath))
        {
            try
            {
                var osFont = new Font(bestFontPath!);
                osFont.hideFlags = HideFlags.HideAndDontSave;
                TMP_FontAsset? sdfAsset = TMP_FontAsset.CreateFontAsset(osFont);
                if (sdfAsset != null)
                {
                    sdfAsset.hideFlags = HideFlags.HideAndDontSave;
                    sdfAsset.isMultiAtlasTexturesEnabled = true;
                    sdfAsset.TryAddCharacters(TurkishWarmupChars, out _);
                    _createdSourceFont = osFont;
                    _createdTmpFont = sdfAsset;
                    return sdfAsset;
                }

                Destroy(osFont);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogDebug($"OS TTF font yükleme yedek zincire geçti: {ex.Message}");
            }
        }

        // 2. Unity dinamik OS font aracılığıyla deneme
        try
        {
            Font? dynFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Segoe UI", "Liberation Sans", "DejaVu Sans", "Noto Sans", "Arial", "Calibri", "Tahoma" },
                32);
            if (dynFont != null)
            {
                dynFont.hideFlags = HideFlags.HideAndDontSave;
                TMP_FontAsset? dynAsset = TMP_FontAsset.CreateFontAsset(dynFont);
                if (dynAsset != null)
                {
                    dynAsset.hideFlags = HideFlags.HideAndDontSave;
                    dynAsset.isMultiAtlasTexturesEnabled = true;
                    dynAsset.TryAddCharacters(TurkishWarmupChars, out _);
                    _createdSourceFont = dynFont;
                    _createdTmpFont = dynAsset;
                    return dynAsset;
                }

                Destroy(dynFont);
            }
        }
        catch
        {
            // Yedek zincir devam eder
        }

        // 3. Raft'ın kendi varsayılan TMP fontu (TurkishLocalization aktifse zaten Türkçe fallback içerir)
        if (TMP_Settings.defaultFontAsset != null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        CanvasHelper? ch = ComponentManager<CanvasHelper>.Value;
        if (ch != null && ch.notebookHotkeyText != null && ch.notebookHotkeyText.font != null)
        {
            return ch.notebookHotkeyText.font;
        }

        return null;
    }

    private static string? FindBestOsUnicodeFontPath()
    {
        try
        {
            string[] osPaths = Font.GetPathsToOSFonts();
            if (osPaths != null && osPaths.Length > 0)
            {
                for (int t = 0; t < PreferredOsFontFileTokens.Length; t++)
                {
                    string token = PreferredOsFontFileTokens[t];
                    for (int i = 0; i < osPaths.Length; i++)
                    {
                        string path = osPaths[i];
                        if (!string.IsNullOrEmpty(path) &&
                            path.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 &&
                            File.Exists(path))
                        {
                            return path;
                        }
                    }
                }
            }
        }
        catch
        {
            // Proton veya kısıtlı ortamda sabit dosya yollarına geç
        }

        for (int i = 0; i < FallbackFontPaths.Length; i++)
        {
            string candidate = FallbackFontPaths[i];
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static Sprite CreateNineSliceWoodPillSprite(out Texture2D texture)
    {
        const int size = 32;
        const float radius = 8f;

        texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "HarvestHudWoodPill",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        Color32 outerBorder = new(18, 14, 10, 232);
        Color32 innerRim = new(216, 188, 140, 88);
        Color32 bodyTop = new(44, 34, 25, 218);
        Color32 bodyBottom = new(30, 23, 17, 224);
        Color32 clear = new(0, 0, 0, 0);

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            Color bodyGrad = Color.Lerp(bodyBottom, bodyTop, v);

            for (int x = 0; x < size; x++)
            {
                float dist = SignedDistanceRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                if (dist > 0.6f)
                {
                    pixels[y * size + x] = clear;
                }
                else if (dist > -1.0f)
                {
                    float alpha = Mathf.Clamp01(0.6f - dist);
                    Color c = outerBorder;
                    c.a *= alpha;
                    pixels[y * size + x] = c;
                }
                else if (dist > -2.1f)
                {
                    pixels[y * size + x] = Color32.Lerp(bodyGrad, innerRim, 0.55f);
                }
                else
                {
                    pixels[y * size + x] = bodyGrad;
                }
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
            new Vector4(10f, 10f, 10f, 10f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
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

    private void OnDestroy()
    {
        ResetAimSpriteIfOwned(this);

        if (_pillSprite != null)
        {
            Destroy(_pillSprite);
            _pillSprite = null;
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

        if (_barTexture != null)
        {
            Destroy(_barTexture);
            _barTexture = null;
        }

        if (_createdTmpFont != null)
        {
            Destroy(_createdTmpFont);
            _createdTmpFont = null;
        }

        if (_createdSourceFont != null)
        {
            Destroy(_createdSourceFont);
            _createdSourceFont = null;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }
}
