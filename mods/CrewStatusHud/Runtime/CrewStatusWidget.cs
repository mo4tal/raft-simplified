using RaftSimplified.CrewStatusHud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Havuzda önceden ayrılmış tek bir ekran uzayı co-op oyuncu durum widget'ı.
/// Vanilla Raft Görsel 2 estetiğinde: üstte keskin SDF ad + küçük bağlamsal rozet,
/// ortada kalp kulakçıklı %15 çentikli ana can barı (hasar izi + altın bonus),
/// altta simetrik susuzluk/açlık barları (damla/but kulakçıklı) ve gerektiğinde nefes barı.
/// </summary>
internal sealed class CrewStatusWidget
{
    public const float WidgetWidth = CrewWidgetMetrics.WidgetWidth;
    public const float MainBarHeight = CrewWidgetMetrics.MainBarHeight;
    public const float SubBarWidth = CrewWidgetMetrics.SubBarWidth;
    public const float SubBarHeight = CrewWidgetMetrics.SubBarHeight;
    public const float BreathBarHeight = CrewWidgetMetrics.BreathBarHeight;
    public const float EnvelopeHeightFull = CrewWidgetMetrics.EnvelopeHeightFull;
    public const float EnvelopeHeightCompact = CrewWidgetMetrics.EnvelopeHeightCompact;

    // Renk paleti (Vanilla Raft Ekran Görüntüsü 1 sıcak driftwood & terakota)
    private static readonly Color NameTextColor = new(0.980f, 0.961f, 0.910f, 0.98f);         // #FAF5E8
    private static readonly Color HealthFillColor = new(0.722f, 0.290f, 0.224f, 0.96f);       // #B84A39
    private static readonly Color HealthRescueFillColor = new(0.810f, 0.270f, 0.185f, 0.97f);
    private static readonly Color HealthInvulnColor = new(0.545f, 0.580f, 0.610f, 0.92f);
    private static readonly Color ChipTrailColor = new(0.910f, 0.831f, 0.682f, 0.92f);        // #E8D4AE
    private static readonly Color BonusAmberColor = new(0.851f, 0.659f, 0.306f, 0.96f);       // #D9A84E
    private static readonly Color ThirstHungerColor = new(0.784f, 0.678f, 0.471f, 0.96f);     // #C8AD78
    private static readonly Color BreathOceanColor = new(0.435f, 0.682f, 0.761f, 0.96f);      // #6FAEC2
    private static readonly Color HitFlashColor = new(0.980f, 0.950f, 0.870f, 0.26f);

    // Rozet renkleri (sıcak driftwood / koyu arduvaz; soğuk lacivert yok)
    private static readonly Color BadgeDownedBg = new(0.561f, 0.180f, 0.133f, 0.96f);
    private static readonly Color BadgeDownedText = new(0.990f, 0.920f, 0.820f, 1.00f);
    private static readonly Color BadgeCarriedBg = new(0.520f, 0.350f, 0.150f, 0.96f);
    private static readonly Color BadgeCarriedText = new(0.990f, 0.945f, 0.840f, 1.00f);
    private static readonly Color BadgeSleepingBg = new(0.360f, 0.267f, 0.176f, 0.95f);       // #5C442D sıcak ahşap
    private static readonly Color BadgeSleepingText = new(0.980f, 0.961f, 0.910f, 1.00f);
    private static readonly Color BadgeBreathBg = new(0.227f, 0.337f, 0.380f, 0.95f);         // #3A5661 okyanus-arduvaz
    private static readonly Color BadgeBreathText = new(0.940f, 0.975f, 0.985f, 1.00f);
    private static readonly Color BadgeArmorBg = new(0.349f, 0.255f, 0.161f, 0.94f);          // #594129
    private static readonly Color BadgeArmorText = new(0.980f, 0.961f, 0.910f, 0.99f);

    private readonly GameObject _rootGo;
    private readonly RectTransform _rootRect;
    private readonly CanvasGroup _rootCanvasGroup;

    // Üst satır: Oyuncu adı + bağlamsal rozet
    private readonly GameObject _nameGroupGo;
    private readonly RectTransform _nameRect;
    private readonly TextMeshProUGUI _nameText;
    private readonly GameObject _badgeGo;
    private readonly RectTransform _badgeRect;
    private readonly Image _badgeBgImage;
    private readonly TextMeshProUGUI _badgeText;

    // Tüm barları uzak mesafede tek geçişte sönümleyen konteyner
    private readonly GameObject _barsContainerGo;
    private readonly CanvasGroup _barsCanvasGroup;

    // Ana can barı
    private readonly Image _mainFrameImage;
    private readonly RectTransform _chipFillRect;
    private readonly RectTransform _hpFillRect;
    private readonly Image _hpFillImage;
    private readonly GameObject _bonusHpGo;
    private readonly RectTransform _bonusHpRect;
    private readonly Image _flashOverlayImage;

    // Alt ikili simetrik barlar (Susuzluk + Açlık)
    private readonly GameObject _subBarsGo;
    private readonly RectTransform _subBarsRect;
    private readonly CanvasGroup _subBarsCanvasGroup;
    private readonly RectTransform _thirstFillRect;
    private readonly Image _thirstFillImage;
    private readonly GameObject _bonusThirstGo;
    private readonly RectTransform _bonusThirstRect;
    private readonly RectTransform _hungerFillRect;
    private readonly Image _hungerFillImage;
    private readonly GameObject _bonusHungerGo;
    private readonly RectTransform _bonusHungerRect;

    // Bağlamsal nefes barı
    private readonly GameObject _breathGo;
    private readonly RectTransform _breathFillRect;
    private readonly Image _breathFillImage;

    // Kirli-durum önbellekleri (kare içi 0 tahsisat & gereksiz SetDirty engelleme)
    private bool _isVisible;
    private bool _lastNameActive = true;
    private bool _lastBadgeActive;
    private CrewBadgeKind _lastBadgeKind = CrewBadgeKind.None;
    private bool _lastRescueMode;
    private bool _lastSubBarsActive = true;
    private bool _lastBreathActive;
    private bool _lastBarsContainerActive = true;
    private bool _lastBonusHpActive;
    private bool _lastBonusThirstActive;
    private bool _lastBonusHungerActive;

    private float _lastPosX = float.NaN;
    private float _lastPosY = float.NaN;
    private float _lastScale = -1f;
    private float _lastAlpha = -1f;
    private float _lastBarsAlpha = -1f;
    private float _lastSubBarsAlpha = -1f;
    private float _lastSubBarsScaleY = -1f;

    private float _lastHpRatio = -1f;
    private float _lastChipRatio = -1f;
    private float _lastBonusHpRatio = -1f;
    private float _lastFlashAlpha = -1f;
    private float _lastThirstRatio = -1f;
    private float _lastBonusThirstRatio = -1f;
    private float _lastHungerRatio = -1f;
    private float _lastBonusHungerRatio = -1f;
    private float _lastOxygenRatio = -1f;

    private Color _lastHpColor = Color.clear;
    private Color _lastThirstColor = Color.clear;
    private Color _lastHungerColor = Color.clear;
    private Color _lastOxygenColor = Color.clear;

    public CrewStatusWidget(Transform canvasParent, int slotIndex, TMP_FontAsset? fontAsset, Material? underlayShadowMaterial)
    {
        _rootGo = new GameObject($"CrewStatusSlot_{slotIndex:D2}");
        _rootGo.hideFlags |= HideFlags.HideAndDontSave;
        _rootRect = _rootGo.AddComponent<RectTransform>();
        _rootRect.SetParent(canvasParent, worldPositionStays: false);
        _rootRect.anchorMin = Vector2.zero;
        _rootRect.anchorMax = Vector2.zero;
        _rootRect.pivot = new Vector2(0.5f, 0.5f);
        _rootRect.sizeDelta = new Vector2(WidgetWidth, EnvelopeHeightFull);

        _rootCanvasGroup = _rootGo.AddComponent<CanvasGroup>();
        _rootCanvasGroup.interactable = false;
        _rootCanvasGroup.blocksRaycasts = false;

        // 1. Üst satır: Ortalanmış +%10 büyütülmüş oyuncu adı + ad üstünde ortalanmış bağlamsal rozet
        var topRowGo = CreateUiObject("TopRow", _rootRect);
        RectTransform topRowRect = topRowGo.GetComponent<RectTransform>();
        topRowRect.anchorMin = new Vector2(0f, 1f);
        topRowRect.anchorMax = new Vector2(1f, 1f);
        topRowRect.pivot = new Vector2(0.5f, 1f);
        topRowRect.anchoredPosition = Vector2.zero;
        topRowRect.sizeDelta = new Vector2(0f, CrewWidgetMetrics.TopRowHeight);

        _nameGroupGo = CreateUiObject("NameGroup", topRowRect);
        _nameRect = _nameGroupGo.GetComponent<RectTransform>();
        _nameRect.anchorMin = new Vector2(0.5f, 0f);
        _nameRect.anchorMax = new Vector2(0.5f, 1f);
        _nameRect.pivot = new Vector2(0.5f, 0.5f);
        _nameRect.anchoredPosition = Vector2.zero;
        _nameRect.sizeDelta = new Vector2(CrewWidgetMetrics.NameRectWidth, 0f);
        _nameText = CreateCrispTmpLabel(
            "NameText",
            _nameRect,
            fontAsset,
            underlayShadowMaterial,
            fontSize: CrewWidgetMetrics.NameFontSize,
            FontStyles.Bold,
            TextAlignmentOptions.Bottom,
            NameTextColor);

        _badgeGo = CreateUiObject("StatusBadge", topRowRect);
        _badgeRect = _badgeGo.GetComponent<RectTransform>();
        _badgeRect.anchorMin = new Vector2(0.5f, 1f);
        _badgeRect.anchorMax = new Vector2(0.5f, 1f);
        _badgeRect.pivot = new Vector2(0.5f, 0f);
        _badgeRect.anchoredPosition = new Vector2(0f, CrewWidgetMetrics.BadgeOffsetY);
        _badgeRect.sizeDelta = new Vector2(46f, CrewWidgetMetrics.BadgeHeight);

        _badgeBgImage = _badgeGo.AddComponent<Image>();
        _badgeBgImage.sprite = CrewProceduralSprites.BadgePillSprite;
        _badgeBgImage.type = Image.Type.Sliced;
        _badgeBgImage.color = BadgeArmorBg;
        _badgeBgImage.raycastTarget = false;

        var badgeTextGo = CreateUiObject("BadgeLabel", _badgeRect);
        RectTransform badgeTextRect = badgeTextGo.GetComponent<RectTransform>();
        SetStretch(badgeTextRect, 3f, 0f, 3f, 0f);
        _badgeText = CreateCrispTmpLabel(
            "BadgeTmp",
            badgeTextRect,
            fontAsset,
            underlayShadowMaterial,
            fontSize: CrewWidgetMetrics.BadgeFontSize,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            BadgeArmorText);
        _badgeGo.SetActive(false);

        // Barlar için bağımsız CanvasGroup konteyneri (uzak mesafede yalnızca barları 0'a sönümler)
        _barsContainerGo = CreateUiObject("BarsContainer", _rootRect);
        RectTransform barsContainerRect = _barsContainerGo.GetComponent<RectTransform>();
        SetStretch(barsContainerRect, 0f, 0f, 0f, 0f);
        _barsCanvasGroup = _barsContainerGo.AddComponent<CanvasGroup>();
        _barsCanvasGroup.interactable = false;
        _barsCanvasGroup.blocksRaycasts = false;

        // 2. Ana Can Barı (110 x 9 px) + sol dışta kalp kulakçığı (#B59B67 / #3F2613)
        var mainBarGo = CreateUiObject("MainHealthBar", barsContainerRect);
        RectTransform mainBarRect = mainBarGo.GetComponent<RectTransform>();
        mainBarRect.anchorMin = new Vector2(0.5f, 1f);
        mainBarRect.anchorMax = new Vector2(0.5f, 1f);
        mainBarRect.pivot = new Vector2(0.5f, 1f);
        mainBarRect.anchoredPosition = new Vector2(0f, -18f);
        mainBarRect.sizeDelta = new Vector2(WidgetWidth, MainBarHeight);

        var mainShadowGo = CreateUiObject("MainShadow", mainBarRect);
        SetStretch(
            mainShadowGo.GetComponent<RectTransform>(),
            CrewWidgetMetrics.DropShadowMarginX,
            CrewWidgetMetrics.DropShadowMarginY,
            CrewWidgetMetrics.DropShadowMarginX,
            CrewWidgetMetrics.DropShadowMarginY);
        var mainShadowImg = mainShadowGo.AddComponent<Image>();
        mainShadowImg.sprite = CrewProceduralSprites.DropShadowSprite;
        mainShadowImg.type = Image.Type.Sliced;
        mainShadowImg.raycastTarget = false;

        _mainFrameImage = mainBarGo.AddComponent<Image>();
        _mainFrameImage.sprite = CrewProceduralSprites.WoodFrameSprite;
        _mainFrameImage.type = Image.Type.Sliced;
        _mainFrameImage.raycastTarget = false;

        var mainWellGo = CreateUiObject("MainWell", mainBarRect);
        RectTransform mainWellRect = mainWellGo.GetComponent<RectTransform>();
        SetStretch(mainWellRect, 1.5f, 1.5f, 1.5f, 1.5f);
        var mainWellImg = mainWellGo.AddComponent<Image>();
        mainWellImg.sprite = CrewProceduralSprites.RecessedWellSprite;
        mainWellImg.type = Image.Type.Sliced;
        mainWellImg.raycastTarget = false;

        // Hasar izi (0.22s fildişi)
        _chipFillRect = CreateFillLayer("DamageChipFill", mainWellRect, CrewProceduralSprites.FlatSoftFillSprite, ChipTrailColor, out _);
        // Ana terakota-kırmızı can dolgusu (#BA4932)
        _hpFillRect = CreateFillLayer("PrimaryHpFill", mainWellRect, CrewProceduralSprites.ShadedFillSprite, HealthFillColor, out _hpFillImage);

        // stat_BonusHealth altın-kehribar uzantısı (#D9A84E)
        var bonusHpGo = CreateUiObject("BonusHpOverlay", mainWellRect);
        _bonusHpGo = bonusHpGo;
        _bonusHpRect = bonusHpGo.GetComponent<RectTransform>();
        _bonusHpRect.anchorMin = new Vector2(0f, 0.44f);
        _bonusHpRect.anchorMax = new Vector2(0f, 1f);
        _bonusHpRect.offsetMin = Vector2.zero;
        _bonusHpRect.offsetMax = Vector2.zero;
        var bonusHpImg = bonusHpGo.AddComponent<Image>();
        bonusHpImg.sprite = CrewProceduralSprites.FlatSoftFillSprite;
        bonusHpImg.type = Image.Type.Sliced;
        bonusHpImg.color = BonusAmberColor;
        bonusHpImg.raycastTarget = false;
        _bonusHpGo.SetActive(false);

        // Darbe parlaması
        var flashGo = CreateUiObject("HitFlashOverlay", mainWellRect);
        SetStretch(flashGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        _flashOverlayImage = flashGo.AddComponent<Image>();
        _flashOverlayImage.sprite = CrewProceduralSprites.FlatSoftFillSprite;
        _flashOverlayImage.type = Image.Type.Sliced;
        _flashOverlayImage.color = new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, 0f);
        _flashOverlayImage.raycastTarget = false;

        // %15 vanilla kritik çentik çizgisi
        CreateCriticalTickMark(mainWellRect, "HpTick15");

        // Sol dışta yuvarlatılmış parşömen kalp kulakçığı
        CreateEdgeTab(
            mainBarRect,
            "HeartTab",
            CrewProceduralSprites.HeartTabSprite,
            isLeftSide: true,
            offsetX: CrewWidgetMetrics.HeartTabOffsetX,
            size: CrewWidgetMetrics.HeartTabSize);

        // 3. Alt İkili Simetrik Barlar (Sol: Susuzluk + Su Damlası, Sağ: Açlık + But)
        _subBarsGo = CreateUiObject("SubBarsRow", barsContainerRect);
        _subBarsRect = _subBarsGo.GetComponent<RectTransform>();
        _subBarsRect.anchorMin = new Vector2(0.5f, 1f);
        _subBarsRect.anchorMax = new Vector2(0.5f, 1f);
        _subBarsRect.pivot = new Vector2(0.5f, 1f);
        _subBarsRect.anchoredPosition = new Vector2(0f, -29.5f);
        _subBarsRect.sizeDelta = new Vector2(WidgetWidth, SubBarHeight);
        _subBarsCanvasGroup = _subBarsGo.AddComponent<CanvasGroup>();
        _subBarsCanvasGroup.interactable = false;
        _subBarsCanvasGroup.blocksRaycasts = false;

        // Sol Yarı: Susuzluk Barı (53 x 7)
        BuildSubStatBar(
            _subBarsRect,
            "ThirstBar",
            isLeftBar: true,
            CrewProceduralSprites.DropletTabSprite,
            out _thirstFillRect,
            out _thirstFillImage,
            out _bonusThirstGo,
            out _bonusThirstRect);

        // Sağ Yarı: Açlık Barı (53 x 7)
        BuildSubStatBar(
            _subBarsRect,
            "HungerBar",
            isLeftBar: false,
            CrewProceduralSprites.DrumstickTabSprite,
            out _hungerFillRect,
            out _hungerFillImage,
            out _bonusHungerGo,
            out _bonusHungerRect);

        // 4. Bağlamsal Nefes Barı (Su altı / oxygen < 0.98f iken altta ince #6CC4D8)
        _breathGo = CreateUiObject("BreathRow", barsContainerRect);
        RectTransform breathRect = _breathGo.GetComponent<RectTransform>();
        breathRect.anchorMin = new Vector2(0.5f, 1f);
        breathRect.anchorMax = new Vector2(0.5f, 1f);
        breathRect.pivot = new Vector2(0.5f, 1f);
        breathRect.anchoredPosition = new Vector2(0f, -38.5f);
        breathRect.sizeDelta = new Vector2(WidgetWidth, BreathBarHeight);

        var breathFrameImg = _breathGo.AddComponent<Image>();
        breathFrameImg.sprite = CrewProceduralSprites.WoodFrameSprite;
        breathFrameImg.type = Image.Type.Sliced;
        breathFrameImg.raycastTarget = false;

        var breathWellGo = CreateUiObject("BreathWell", breathRect);
        RectTransform breathWellRect = breathWellGo.GetComponent<RectTransform>();
        SetStretch(breathWellRect, 1f, 1f, 1f, 1f);
        var breathWellImg = breathWellGo.AddComponent<Image>();
        breathWellImg.sprite = CrewProceduralSprites.RecessedWellSprite;
        breathWellImg.type = Image.Type.Sliced;
        breathWellImg.raycastTarget = false;

        _breathFillRect = CreateFillLayer("BreathFill", breathWellRect, CrewProceduralSprites.ShadedFillSprite, BreathOceanColor, out _breathFillImage);
        _breathGo.SetActive(false);

        _rootGo.SetActive(false);
        _isVisible = false;
    }

    public void SetVisible(bool visible)
    {
        if (_isVisible == visible)
        {
            return;
        }

        _isVisible = visible;
        _rootGo.SetActive(visible);
        if (!visible)
        {
            _lastAlpha = -1f;
            _lastBarsAlpha = -1f;
            _lastPosX = float.NaN;
            _lastPosY = float.NaN;
        }
    }

    public void SetBarsAlpha(float barsAlpha)
    {
        float clamped = Mathf.Clamp01(barsAlpha);
        bool shouldBeActive = clamped > 0.005f;
        if (_lastBarsContainerActive != shouldBeActive)
        {
            _lastBarsContainerActive = shouldBeActive;
            _barsContainerGo.SetActive(shouldBeActive);
        }

        if (shouldBeActive && Mathf.Abs(clamped - _lastBarsAlpha) > 0.003f)
        {
            _lastBarsAlpha = clamped;
            _barsCanvasGroup.alpha = clamped;
        }
    }

    public void SetNameVisible(bool showName)
    {
        if (_lastNameActive == showName)
        {
            return;
        }

        _lastNameActive = showName;
        _nameGroupGo.SetActive(showName);
    }

    public void SetNameString(string text)
    {
        _nameText.text = text;
    }

    public void ApplyBadge(CrewBadgeKind kind, string text, bool textChanged)
    {
        bool show = kind != CrewBadgeKind.None && !string.IsNullOrEmpty(text);
        if (_lastBadgeActive != show)
        {
            _lastBadgeActive = show;
            _badgeGo.SetActive(show);
        }

        if (show)
        {
            float badgeWidth = kind switch
            {
                CrewBadgeKind.BeingCarried => 54f,
                CrewBadgeKind.Armor => 50f,
                CrewBadgeKind.Downed => 46f,
                CrewBadgeKind.Sleeping => 44f,
                CrewBadgeKind.Underwater => 40f,
                _ => 46f,
            };

            if (_lastBadgeKind != kind)
            {
                _lastBadgeKind = kind;
                _badgeRect.sizeDelta = new Vector2(badgeWidth, CrewWidgetMetrics.BadgeHeight);
                ApplyBadgeColors(kind);
            }

            if (textChanged)
            {
                _badgeText.text = text;
            }
        }
        else
        {
            _lastBadgeKind = CrewBadgeKind.None;
        }
    }

    public void UpdateMainHealthBar(
        float primaryRatio,
        float chipRatio,
        float bonusRatio,
        float flashNormalized,
        bool isDownedRescueMode,
        bool isInvulnerable,
        float pulseAlpha)
    {
        if (_lastRescueMode != isDownedRescueMode)
        {
            _lastRescueMode = isDownedRescueMode;
            _mainFrameImage.sprite = isDownedRescueMode
                ? CrewProceduralSprites.RescueFrameSprite
                : CrewProceduralSprites.WoodFrameSprite;
        }

        float clampedPrimary = Mathf.Clamp01(primaryRatio);
        float clampedChip = Mathf.Clamp(chipRatio, clampedPrimary, 1f);
        float clampedBonus = Mathf.Clamp01(bonusRatio);

        if (Mathf.Abs(clampedPrimary - _lastHpRatio) > 0.0004f)
        {
            _lastHpRatio = clampedPrimary;
            _hpFillRect.anchorMax = new Vector2(clampedPrimary, 1f);
        }

        if (Mathf.Abs(clampedChip - _lastChipRatio) > 0.0004f)
        {
            _lastChipRatio = clampedChip;
            _chipFillRect.anchorMax = new Vector2(clampedChip, 1f);
        }

        bool showBonus = clampedBonus > 0.005f;
        if (_lastBonusHpActive != showBonus)
        {
            _lastBonusHpActive = showBonus;
            _bonusHpGo.SetActive(showBonus);
        }

        if (showBonus && Mathf.Abs(clampedBonus - _lastBonusHpRatio) > 0.0004f)
        {
            _lastBonusHpRatio = clampedBonus;
            _bonusHpRect.anchorMax = new Vector2(clampedBonus, 1f);
        }

        Color targetColor = isDownedRescueMode
            ? HealthRescueFillColor
            : (isInvulnerable ? HealthInvulnColor : HealthFillColor);

        if (!isDownedRescueMode && clampedPrimary < CrewStatusVisibilityEvaluator.WellBeingLimit)
        {
            targetColor.a *= pulseAlpha;
        }

        ApplyColorIfChanged(_hpFillImage, ref _lastHpColor, targetColor);

        float flashAlpha = isDownedRescueMode
            ? Mathf.Max(HitFlashColor.a * Mathf.Clamp01(flashNormalized), 0.16f + 0.28f * pulseAlpha)
            : (HitFlashColor.a * Mathf.Clamp01(flashNormalized));

        Color flashTint = isDownedRescueMode && flashNormalized <= 0.01f
            ? new Color(0.90f, 0.31f, 0.15f, flashAlpha)
            : new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, flashAlpha);

        if (isDownedRescueMode || Mathf.Abs(flashAlpha - _lastFlashAlpha) > 0.004f)
        {
            _lastFlashAlpha = flashAlpha;
            _flashOverlayImage.color = flashTint;
        }
    }

    public void UpdateSubBars(
        bool hasSyncedTelemetry,
        float thirstRatio,
        float bonusThirstRatio,
        float hungerRatio,
        float bonusHungerRatio,
        float subBarsExpandFactor,
        float pulseAlpha)
    {
        if (_lastSubBarsActive != hasSyncedTelemetry)
        {
            _lastSubBarsActive = hasSyncedTelemetry;
            _subBarsGo.SetActive(hasSyncedTelemetry);
        }

        if (!hasSyncedTelemetry)
        {
            return;
        }

        float expand = Mathf.Clamp01(subBarsExpandFactor);
        float targetAlpha = Mathf.Lerp(0.24f, 1.0f, expand);
        float targetScaleY = Mathf.Lerp(0.84f, 1.0f, expand);

        if (Mathf.Abs(targetAlpha - _lastSubBarsAlpha) > 0.004f)
        {
            _lastSubBarsAlpha = targetAlpha;
            _subBarsCanvasGroup.alpha = targetAlpha;
        }

        if (Mathf.Abs(targetScaleY - _lastSubBarsScaleY) > 0.003f)
        {
            _lastSubBarsScaleY = targetScaleY;
            _subBarsRect.localScale = new Vector3(1f, targetScaleY, 1f);
        }

        UpdateSingleSubStat(
            thirstRatio,
            bonusThirstRatio,
            pulseAlpha,
            _thirstFillRect,
            _thirstFillImage,
            _bonusThirstGo,
            _bonusThirstRect,
            ref _lastThirstRatio,
            ref _lastBonusThirstRatio,
            ref _lastBonusThirstActive,
            ref _lastThirstColor);

        UpdateSingleSubStat(
            hungerRatio,
            bonusHungerRatio,
            pulseAlpha,
            _hungerFillRect,
            _hungerFillImage,
            _bonusHungerGo,
            _bonusHungerRect,
            ref _lastHungerRatio,
            ref _lastBonusHungerRatio,
            ref _lastBonusHungerActive,
            ref _lastHungerColor);
    }

    public void UpdateBreathBar(bool showBreath, float oxygenRatio, float pulseAlpha)
    {
        if (_lastBreathActive != showBreath)
        {
            _lastBreathActive = showBreath;
            _breathGo.SetActive(showBreath);
        }

        if (!showBreath)
        {
            return;
        }

        float clamped = Mathf.Clamp01(oxygenRatio);
        if (Mathf.Abs(clamped - _lastOxygenRatio) > 0.0004f)
        {
            _lastOxygenRatio = clamped;
            _breathFillRect.anchorMax = new Vector2(clamped, 1f);
        }

        Color col = BreathOceanColor;
        if (clamped < CrewStatusVisibilityEvaluator.WellBeingLimit)
        {
            col.a *= pulseAlpha;
        }

        ApplyColorIfChanged(_breathFillImage, ref _lastOxygenColor, col);
    }

    public void SetPlacementAndOpacity(float canvasX, float canvasY, float scale, float alpha)
    {
        if (float.IsNaN(_lastPosX) || Mathf.Abs(canvasX - _lastPosX) > 0.05f || Mathf.Abs(canvasY - _lastPosY) > 0.05f)
        {
            _lastPosX = canvasX;
            _lastPosY = canvasY;
            _rootRect.anchoredPosition = new Vector2(canvasX, canvasY);
        }

        if (Mathf.Abs(scale - _lastScale) > 0.002f)
        {
            _lastScale = scale;
            _rootRect.localScale = new Vector3(scale, scale, 1f);
        }

        float clampedAlpha = Mathf.Clamp01(alpha);
        if (Mathf.Abs(clampedAlpha - _lastAlpha) > 0.003f)
        {
            _lastAlpha = clampedAlpha;
            _rootCanvasGroup.alpha = clampedAlpha;
        }
    }

    private void ApplyBadgeColors(CrewBadgeKind kind)
    {
        switch (kind)
        {
            case CrewBadgeKind.Downed:
                _badgeBgImage.color = BadgeDownedBg;
                _badgeText.color = BadgeDownedText;
                break;
            case CrewBadgeKind.BeingCarried:
                _badgeBgImage.color = BadgeCarriedBg;
                _badgeText.color = BadgeCarriedText;
                break;
            case CrewBadgeKind.Sleeping:
                _badgeBgImage.color = BadgeSleepingBg;
                _badgeText.color = BadgeSleepingText;
                break;
            case CrewBadgeKind.Underwater:
                _badgeBgImage.color = BadgeBreathBg;
                _badgeText.color = BadgeBreathText;
                break;
            default:
                _badgeBgImage.color = BadgeArmorBg;
                _badgeText.color = BadgeArmorText;
                break;
        }
    }

    private static void UpdateSingleSubStat(
        float ratio,
        float bonusRatio,
        float pulseAlpha,
        RectTransform fillRect,
        Image fillImg,
        GameObject bonusGo,
        RectTransform bonusRect,
        ref float lastRatio,
        ref float lastBonusRatio,
        ref bool lastBonusActive,
        ref Color lastColor)
    {
        float clamped = Mathf.Clamp01(ratio);
        float clampedBonus = Mathf.Clamp01(bonusRatio);

        if (Mathf.Abs(clamped - lastRatio) > 0.0004f)
        {
            lastRatio = clamped;
            fillRect.anchorMax = new Vector2(clamped, 1f);
        }

        bool showBonus = clampedBonus > 0.005f;
        if (lastBonusActive != showBonus)
        {
            lastBonusActive = showBonus;
            bonusGo.SetActive(showBonus);
        }

        if (showBonus && Mathf.Abs(clampedBonus - lastBonusRatio) > 0.0004f)
        {
            lastBonusRatio = clampedBonus;
            bonusRect.anchorMax = new Vector2(clampedBonus, 1f);
        }

        Color col = ThirstHungerColor;
        if (clamped < CrewStatusVisibilityEvaluator.WellBeingLimit)
        {
            col.a *= pulseAlpha;
        }

        ApplyColorIfChanged(fillImg, ref lastColor, col);
    }

    private static void ApplyColorIfChanged(Image img, ref Color cached, Color next)
    {
        if (Mathf.Abs(next.r - cached.r) > 0.004f ||
            Mathf.Abs(next.g - cached.g) > 0.004f ||
            Mathf.Abs(next.b - cached.b) > 0.004f ||
            Mathf.Abs(next.a - cached.a) > 0.004f)
        {
            cached = next;
            img.color = next;
        }
    }

    private static void BuildSubStatBar(
        RectTransform parent,
        string name,
        bool isLeftBar,
        Sprite? tabSprite,
        out RectTransform fillRect,
        out Image fillImg,
        out GameObject bonusGo,
        out RectTransform bonusRect)
    {
        GameObject barGo = CreateUiObject(name, parent);
        RectTransform barRect = barGo.GetComponent<RectTransform>();
        if (isLeftBar)
        {
            barRect.anchorMin = new Vector2(0f, 0.5f);
            barRect.anchorMax = new Vector2(0f, 0.5f);
            barRect.pivot = new Vector2(0f, 0.5f);
        }
        else
        {
            barRect.anchorMin = new Vector2(1f, 0.5f);
            barRect.anchorMax = new Vector2(1f, 0.5f);
            barRect.pivot = new Vector2(1f, 0.5f);
        }

        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(SubBarWidth, SubBarHeight);

        var shadowGo = CreateUiObject("Shadow", barRect);
        SetStretch(
            shadowGo.GetComponent<RectTransform>(),
            CrewWidgetMetrics.DropShadowMarginX,
            CrewWidgetMetrics.DropShadowMarginY,
            CrewWidgetMetrics.DropShadowMarginX,
            CrewWidgetMetrics.DropShadowMarginY);
        var shadowImg = shadowGo.AddComponent<Image>();
        shadowImg.sprite = CrewProceduralSprites.DropShadowSprite;
        shadowImg.type = Image.Type.Sliced;
        shadowImg.raycastTarget = false;

        var frameImg = barGo.AddComponent<Image>();
        frameImg.sprite = CrewProceduralSprites.WoodFrameSprite;
        frameImg.type = Image.Type.Sliced;
        frameImg.raycastTarget = false;

        var wellGo = CreateUiObject("Well", barRect);
        RectTransform wellRect = wellGo.GetComponent<RectTransform>();
        SetStretch(wellRect, 1.2f, 1.2f, 1.2f, 1.2f);
        var wellImg = wellGo.AddComponent<Image>();
        wellImg.sprite = CrewProceduralSprites.RecessedWellSprite;
        wellImg.type = Image.Type.Sliced;
        wellImg.raycastTarget = false;

        fillRect = CreateFillLayer("Fill", wellRect, CrewProceduralSprites.ShadedFillSprite, ThirstHungerColor, out fillImg);

        bonusGo = CreateUiObject("BonusFill", wellRect);
        bonusRect = bonusGo.GetComponent<RectTransform>();
        bonusRect.anchorMin = new Vector2(0f, 0.45f);
        bonusRect.anchorMax = new Vector2(0f, 1f);
        bonusRect.offsetMin = Vector2.zero;
        bonusRect.offsetMax = Vector2.zero;
        var bonusImg = bonusGo.AddComponent<Image>();
        bonusImg.sprite = CrewProceduralSprites.FlatSoftFillSprite;
        bonusImg.type = Image.Type.Sliced;
        bonusImg.color = BonusAmberColor;
        bonusImg.raycastTarget = false;
        bonusGo.SetActive(false);

        CreateCriticalTickMark(wellRect, "Tick15");
        CreateEdgeTab(
            barRect,
            isLeftBar ? "DropletTab" : "DrumstickTab",
            tabSprite,
            isLeftSide: isLeftBar,
            offsetX: isLeftBar ? -CrewWidgetMetrics.SubTabOffsetX : CrewWidgetMetrics.SubTabOffsetX,
            size: CrewWidgetMetrics.SubTabSize);
    }

    private static RectTransform CreateFillLayer(
        string name,
        RectTransform parent,
        Sprite? sprite,
        Color color,
        out Image img)
    {
        var go = CreateUiObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static void CreateCriticalTickMark(RectTransform wellRect, string name)
    {
        var tickGo = CreateUiObject(name, wellRect);
        RectTransform tickRect = tickGo.GetComponent<RectTransform>();
        float limit = CrewStatusVisibilityEvaluator.WellBeingLimit;
        tickRect.anchorMin = new Vector2(limit, 0f);
        tickRect.anchorMax = new Vector2(limit, 1f);
        tickRect.pivot = new Vector2(0.5f, 0.5f);
        tickRect.anchoredPosition = Vector2.zero;
        tickRect.sizeDelta = new Vector2(1.5f, 0f);

        var img = tickGo.AddComponent<Image>();
        img.sprite = CrewProceduralSprites.CriticalTickSprite;
        img.raycastTarget = false;
    }

    private static void CreateEdgeTab(
        RectTransform barRect,
        string name,
        Sprite? sprite,
        bool isLeftSide,
        float offsetX,
        float size)
    {
        var tabGo = CreateUiObject(name, barRect);
        RectTransform tabRect = tabGo.GetComponent<RectTransform>();
        tabRect.anchorMin = new Vector2(isLeftSide ? 0f : 1f, 0.5f);
        tabRect.anchorMax = new Vector2(isLeftSide ? 0f : 1f, 0.5f);
        tabRect.pivot = new Vector2(0.5f, 0.5f);
        tabRect.anchoredPosition = new Vector2(offsetX, 0f);
        tabRect.sizeDelta = new Vector2(size, size);

        var img = tabGo.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.hideFlags |= HideFlags.HideAndDontSave;
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, worldPositionStays: false);
        return go;
    }

    private static void SetStretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static TextMeshProUGUI CreateCrispTmpLabel(
        string name,
        RectTransform parent,
        TMP_FontAsset? fontAsset,
        Material? underlayShadowMaterial,
        float fontSize,
        FontStyles fontStyle,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject go = CreateUiObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetStretch(rt, 0f, 0f, 0f, 0f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            tmp.font = fontAsset;
        }

        if (underlayShadowMaterial != null)
        {
            tmp.fontSharedMaterial = underlayShadowMaterial;
        }

        tmp.fontSize = fontSize;
        tmp.fontStyle = fontStyle;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.extraPadding = true;
        return tmp;
    }
}
