using RaftSimplified.MobHealthBar.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Havuzda önceden ayrılmış tek bir ekran uzayı yaratık can barı bileşeni.
/// Yaratık adını barın tam üstünde çok az bir boşlukla ortalar; 28px güvenli TMP yüksekliği ile
/// <c>TextOverflowModes.Ellipsis</c> satır kesmesi (0-glif görünmez isim) hatasını tamamen ortadan kaldırır.
/// Çatışma sırasında hiçbir <see cref="GameObject"/> üretmez veya yok etmez.
/// </summary>
internal sealed class MobHealthBarWidget
{
    public const float StandardWidth = 184f;
    public const float StandardBarHeight = 15f;
    public const float BossWidth = 256f;
    public const float BossBarHeight = 19f;
    public const float TotalEnvelopeHeight = 42f;

    // NotoSemiCondensedRussianRegular (~1.362x satır yüksekliği) için 13.4pt Bold'da bile asla 0-glif kırpma yapmayan güvenli kutu
    public const float NameSafeRectHeight = 28f;
    public const float NameAboveBarAnchorY = -1.0f;
    public const float StateTagAboveNameY = 17.0f;
    public const float StateTagBossAboveNameY = 18.5f;
    public const float StateTagWithoutNameY = 2.0f;

    // Vanilla Raft sıcak terakota, ahşap, parşömen ve altın renk paleti
    private static readonly Color HostileFillHealthy = new(0.722f, 0.290f, 0.224f, 0.96f);    // #B84A39
    private static readonly Color HostileFillCritical = new(0.608f, 0.165f, 0.125f, 0.98f);   // #9B2A20
    private static readonly Color HostileFillCriticalPulse = new(0.920f, 0.320f, 0.215f, 1.0f);
    private static readonly Color BossFillColor = new(0.761f, 0.286f, 0.204f, 0.97f);         // #C24934
    private static readonly Color InvulnerableFillColor = new(0.510f, 0.565f, 0.625f, 0.92f); // Çelik-arduvaz kalkan
    private static readonly Color DomesticFillHealthy = new(0.498f, 0.639f, 0.361f, 0.95f);   // #7FA35C
    private static readonly Color DomesticFillMid = new(0.784f, 0.678f, 0.471f, 0.95f);       // #C8AD78
    private static readonly Color ChipTrailColor = new(0.910f, 0.831f, 0.682f, 0.93f);        // #E8D4AE
    private static readonly Color HealTrailColor = new(0.420f, 0.855f, 0.560f, 0.92f);        // Zümrüt-adaçayı iyileşme
    private static readonly Color HitFlashColor = new(0.980f, 0.945f, 0.865f, 0.30f);

    private static readonly Color StandardNameColor = new(0.984f, 0.965f, 0.918f, 0.99f);     // #FBF6EA
    private static readonly Color BossNameColor = new(0.976f, 0.808f, 0.435f, 1.00f);         // #F9CE6F
    private static readonly Color DomesticNameColor = new(0.910f, 0.945f, 0.840f, 0.98f);
    private static readonly Color HpReadoutColor = new(0.984f, 0.968f, 0.925f, 0.98f);
    private static readonly Color HitDeltaColor = new(0.976f, 0.800f, 0.420f, 0.99f);
    private static readonly Color HealDeltaColor = new(0.460f, 0.895f, 0.600f, 0.99f);
    private static readonly Color TelemetryTextColor = new(0.925f, 0.895f, 0.805f, 0.90f);

    // Dinamik HP cetvel çentikleri ve %20 kritik işaret paleti
    private static readonly Color BossPhaseTickColor = new(1.00f, 0.96f, 0.84f, 0.96f);
    private static readonly Color StandardMajorTickColor = new(0.98f, 0.94f, 0.84f, 0.54f);
    private static readonly Color StandardMinorTickColor = new(0.95f, 0.90f, 0.78f, 0.36f);
    private static readonly Color CriticalMarkerSubtleColor = new(0.98f, 0.42f, 0.24f, 0.50f);
    private static readonly Color CriticalMarkerAlertColor = new(1.00f, 0.34f, 0.18f, 0.92f);

    // Durum etiketi renk paleti
    private static readonly Color TraitDangerBg = new(0.44f, 0.14f, 0.11f, 0.86f);
    private static readonly Color TraitDangerText = new(1.00f, 0.89f, 0.78f, 0.99f);
    private static readonly Color TraitShieldBg = new(0.24f, 0.30f, 0.37f, 0.88f);
    private static readonly Color TraitShieldText = new(0.88f, 0.94f, 1.00f, 0.99f);
    private static readonly Color TraitHealBg = new(0.14f, 0.36f, 0.22f, 0.88f);
    private static readonly Color TraitHealText = new(0.76f, 0.98f, 0.82f, 0.99f);
    private static readonly Color TraitToxicBg = new(0.32f, 0.37f, 0.12f, 0.88f);
    private static readonly Color TraitToxicText = new(0.95f, 0.98f, 0.68f, 0.99f);
    private static readonly Color TraitWarmBg = new(0.42f, 0.30f, 0.12f, 0.88f);
    private static readonly Color TraitWarmText = new(1.00f, 0.92f, 0.64f, 0.99f);

    private readonly GameObject _rootGo;
    private readonly RectTransform _rootRect;
    private readonly CanvasGroup _canvasGroup;

    private readonly RectTransform _barFrameRect;
    private readonly Image _dropShadowImage;
    private readonly Image _frameImage;
    private readonly Image _wellImage;
    private readonly RectTransform _chipFillRect;
    private readonly Image _chipFillImage;
    private readonly RectTransform _primaryFillRect;
    private readonly Image _primaryFillImage;
    private readonly RectTransform _healTrailRect;
    private readonly Image _healTrailImage;
    private readonly Image _flashOverlayImage;
    private readonly GameObject[] _rulerTickObjects = new GameObject[MobHpRulerLayout.MaxPooledTicks];
    private readonly RectTransform[] _rulerTickRects = new RectTransform[MobHpRulerLayout.MaxPooledTicks];
    private readonly Image[] _rulerTickImages = new Image[MobHpRulerLayout.MaxPooledTicks];
    private readonly bool[] _rulerTickActive = new bool[MobHpRulerLayout.MaxPooledTicks];
    private readonly HpRulerTick[] _rulerTickScratch = new HpRulerTick[MobHpRulerLayout.MaxPooledTicks];
    private readonly GameObject _criticalMarkerGo;
    private readonly Image _criticalMarkerImage;
    private readonly GameObject _bossEmblemGo;
    private readonly RectTransform _bossEmblemRect;
    private readonly Image _bossEmblemImage;

    private readonly GameObject _nameContainerGo;
    private readonly RectTransform _nameRect;
    private readonly TextMeshProUGUI _nameText;

    private readonly GameObject _stateTagContainerGo;
    private readonly RectTransform _stateTagRect;
    private readonly Image _stateTagBgImage;
    private readonly TextMeshProUGUI _stateTagText;

    private readonly GameObject _hpContainerGo;
    private readonly RectTransform _hpRect;
    private readonly TextMeshProUGUI _hpText;

    private readonly GameObject _telemetryContainerGo;
    private readonly RectTransform _telemetryRect;
    private readonly TextMeshProUGUI _telemetryText;

    private readonly GameObject _deltaContainerGo;
    private readonly RectTransform _deltaRect;
    private readonly CanvasGroup _deltaCanvasGroup;
    private readonly TextMeshProUGUI _deltaText;

    private bool _isVisible;
    private MobCategory _appliedCategory = MobCategory.Excluded;
    private HpTextPlacement _appliedHpPlacement = (HpTextPlacement)255;
    private bool _appliedRulerEnabled;
    private int _appliedRulerMaxHpTenths = -1;
    private MobCategory _appliedRulerCategory = MobCategory.Excluded;
    private int _appliedRulerBossTicks = -1;
    private MobDetailLod _appliedRulerLod = (MobDetailLod)255;
    private bool _lastCriticalMarkerActive;
    private bool _lastCriticalMarkerHighlighted;
    private float _lastAppliedScale = -1f;
    private float _lastAppliedAlpha = -1f;
    private float _lastPosX = float.NaN;
    private float _lastPosY = float.NaN;
    private float _lastPrimaryRatio = -1f;
    private float _lastChipRatio = -1f;
    private float _lastHealMinRatio = -1f;
    private float _lastHealMaxRatio = -1f;
    private float _lastHealAlpha = -1f;
    private float _lastFlashAlpha = -1f;
    private Color _lastPrimaryColor = Color.clear;
    private bool _lastNameActive = true;
    private bool _lastHpActive = true;
    private bool _lastTelemetryActive;
    private float _lastTelemetryOffsetY = float.NaN;
    private bool _lastStateTagActive;
    private MobDynamicTrait _lastStateTagTrait = MobDynamicTrait.None;
    private bool _lastDeltaActive;
    private bool _lastDeltaIsHeal;
    private float _lastDeltaY = float.NaN;

    public MobHealthBarWidget(Transform canvasParent, int slotIndex, TMP_FontAsset? fontAsset, Material? underlayShadowMaterial)
    {
        _rootGo = new GameObject($"MobBarSlot_{slotIndex:D2}");
        _rootGo.hideFlags |= HideFlags.HideAndDontSave;
        _rootRect = _rootGo.AddComponent<RectTransform>();
        _rootRect.SetParent(canvasParent, worldPositionStays: false);
        _rootRect.anchorMin = Vector2.zero;
        _rootRect.anchorMax = Vector2.zero;
        _rootRect.pivot = new Vector2(0.5f, 0.5f);
        _rootRect.sizeDelta = new Vector2(StandardWidth, TotalEnvelopeHeight);

        _canvasGroup = _rootGo.AddComponent<CanvasGroup>();
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        // 1. Yumuşak alt gölge + ahşap çerçeve gövdesi
        GameObject barFrameGo = CreateUiObject("BarFrame", _rootRect);
        _barFrameRect = barFrameGo.GetComponent<RectTransform>();
        _barFrameRect.anchorMin = new Vector2(0.5f, 0f);
        _barFrameRect.anchorMax = new Vector2(0.5f, 0f);
        _barFrameRect.pivot = new Vector2(0.5f, 0f);
        _barFrameRect.anchoredPosition = new Vector2(0f, 6f);
        _barFrameRect.sizeDelta = new Vector2(StandardWidth, StandardBarHeight);

        GameObject shadowGo = CreateUiObject("DropShadow", _barFrameRect);
        RectTransform shadowRect = shadowGo.GetComponent<RectTransform>();
        SetStretch(shadowRect, -5f, -5f, -4f, -5f);
        _dropShadowImage = shadowGo.AddComponent<Image>();
        _dropShadowImage.sprite = ProceduralBarSprites.DropShadowSprite;
        _dropShadowImage.type = Image.Type.Sliced;
        _dropShadowImage.raycastTarget = false;

        _frameImage = barFrameGo.AddComponent<Image>();
        _frameImage.sprite = ProceduralBarSprites.WoodFrameSprite;
        _frameImage.type = Image.Type.Sliced;
        _frameImage.raycastTarget = false;

        // 2. Gömülü iç kanal (Track Well)
        GameObject wellGo = CreateUiObject("TrackWell", _barFrameRect);
        RectTransform wellRect = wellGo.GetComponent<RectTransform>();
        SetStretch(wellRect, 2.0f, 2.0f, 2.0f, 2.0f);
        _wellImage = wellGo.AddComponent<Image>();
        _wellImage.sprite = ProceduralBarSprites.RecessedWellSprite;
        _wellImage.type = Image.Type.Sliced;
        _wellImage.raycastTarget = false;

        // 3. Gecikmeli Hasar İzi (Altın / Fildişi Chip Bar)
        GameObject chipGo = CreateUiObject("DamageChipFill", wellRect);
        _chipFillRect = chipGo.GetComponent<RectTransform>();
        _chipFillRect.anchorMin = Vector2.zero;
        _chipFillRect.anchorMax = Vector2.one;
        _chipFillRect.offsetMin = Vector2.zero;
        _chipFillRect.offsetMax = Vector2.zero;
        _chipFillImage = chipGo.AddComponent<Image>();
        _chipFillImage.sprite = ProceduralBarSprites.FlatSoftFillSprite;
        _chipFillImage.type = Image.Type.Sliced;
        _chipFillImage.color = ChipTrailColor;
        _chipFillImage.raycastTarget = false;

        // 4. Ana Can Dolgusu (Organik dikey ışık geçişli)
        GameObject primaryGo = CreateUiObject("PrimaryHpFill", wellRect);
        _primaryFillRect = primaryGo.GetComponent<RectTransform>();
        _primaryFillRect.anchorMin = Vector2.zero;
        _primaryFillRect.anchorMax = Vector2.one;
        _primaryFillRect.offsetMin = Vector2.zero;
        _primaryFillRect.offsetMax = Vector2.zero;
        _primaryFillImage = primaryGo.AddComponent<Image>();
        _primaryFillImage.sprite = ProceduralBarSprites.ShadedFillSprite;
        _primaryFillImage.type = Image.Type.Sliced;
        _primaryFillImage.color = HostileFillHealthy;
        _primaryFillImage.raycastTarget = false;

        // 5. İyileşme vurgusu katmanı (HealOriginRatio -> PrimaryRatio arası)
        GameObject healGo = CreateUiObject("HealTrailFill", wellRect);
        _healTrailRect = healGo.GetComponent<RectTransform>();
        _healTrailRect.anchorMin = Vector2.zero;
        _healTrailRect.anchorMax = new Vector2(0f, 1f);
        _healTrailRect.offsetMin = Vector2.zero;
        _healTrailRect.offsetMax = Vector2.zero;
        _healTrailImage = healGo.AddComponent<Image>();
        _healTrailImage.sprite = ProceduralBarSprites.FlatSoftFillSprite;
        _healTrailImage.type = Image.Type.Sliced;
        _healTrailImage.color = new Color(HealTrailColor.r, HealTrailColor.g, HealTrailColor.b, 0f);
        _healTrailImage.raycastTarget = false;

        // 6. Havuzlu Dinamik HP Cetvel Çentikleri (9 önceden ayrılmış çizgi + %20 kritik eşik işareti — çalışma anında 0 Instantiate)
        for (int t = 0; t < MobHpRulerLayout.MaxPooledTicks; t++)
        {
            GameObject tickGo = CreateUiObject($"HpRulerTick_{t}", wellRect);
            RectTransform tickRect = tickGo.GetComponent<RectTransform>();
            tickRect.anchorMin = new Vector2(0.5f, 0f);
            tickRect.anchorMax = new Vector2(0.5f, 1f);
            tickRect.pivot = new Vector2(0.5f, 0.5f);
            tickRect.anchoredPosition = Vector2.zero;
            tickRect.sizeDelta = new Vector2(1.6f, 0f);
            Image tickImg = tickGo.AddComponent<Image>();
            tickImg.sprite = ProceduralBarSprites.PhaseTickSprite;
            tickImg.color = StandardMajorTickColor;
            tickImg.raycastTarget = false;
            tickGo.SetActive(false);
            _rulerTickObjects[t] = tickGo;
            _rulerTickRects[t] = tickRect;
            _rulerTickImages[t] = tickImg;
            _rulerTickActive[t] = false;
        }

        _criticalMarkerGo = CreateUiObject("CriticalThreshold20Marker", wellRect);
        RectTransform critRect = _criticalMarkerGo.GetComponent<RectTransform>();
        critRect.anchorMin = new Vector2(MobHpRulerLayout.CriticalThresholdRatio, 0f);
        critRect.anchorMax = new Vector2(MobHpRulerLayout.CriticalThresholdRatio, 1f);
        critRect.pivot = new Vector2(0.5f, 0.5f);
        critRect.anchoredPosition = Vector2.zero;
        critRect.sizeDelta = new Vector2(1.8f, 0f);
        _criticalMarkerImage = _criticalMarkerGo.AddComponent<Image>();
        _criticalMarkerImage.sprite = ProceduralBarSprites.FlatSoftFillSprite;
        _criticalMarkerImage.color = CriticalMarkerSubtleColor;
        _criticalMarkerImage.raycastTarget = false;
        _criticalMarkerGo.SetActive(false);

        // 7. Darbe anı parlama katmanı
        GameObject flashGo = CreateUiObject("HitFlashOverlay", wellRect);
        RectTransform flashRect = flashGo.GetComponent<RectTransform>();
        SetStretch(flashRect, 0f, 0f, 0f, 0f);
        _flashOverlayImage = flashGo.AddComponent<Image>();
        _flashOverlayImage.sprite = ProceduralBarSprites.FlatSoftFillSprite;
        _flashOverlayImage.type = Image.Type.Sliced;
        _flashOverlayImage.color = new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, 0f);
        _flashOverlayImage.raycastTarget = false;

        // 8. Boss Elmas/Arma Rozeti (sol kenarda zarif madalyon)
        _bossEmblemGo = CreateUiObject("BossEmblem", _barFrameRect);
        _bossEmblemRect = _bossEmblemGo.GetComponent<RectTransform>();
        _bossEmblemRect.anchorMin = new Vector2(0f, 0.5f);
        _bossEmblemRect.anchorMax = new Vector2(0f, 0.5f);
        _bossEmblemRect.pivot = new Vector2(0.5f, 0.5f);
        _bossEmblemRect.anchoredPosition = new Vector2(-2f, 0f);
        _bossEmblemRect.sizeDelta = new Vector2(22f, 22f);
        _bossEmblemImage = _bossEmblemGo.AddComponent<Image>();
        _bossEmblemImage.sprite = ProceduralBarSprites.BossCrownEmblemSprite;
        _bossEmblemImage.raycastTarget = false;
        _bossEmblemGo.SetActive(false);

        // 9. Yaratık Adı: barın tam üstünde çok az bir boşlukla ortalanmış, 28px güvenli kutu (0-glif kesme imkânsız)
        _nameContainerGo = CreateUiObject("NameLabelGroup", _barFrameRect);
        _nameRect = _nameContainerGo.GetComponent<RectTransform>();
        _nameRect.anchorMin = new Vector2(0.5f, 1f);
        _nameRect.anchorMax = new Vector2(0.5f, 1f);
        _nameRect.pivot = new Vector2(0.5f, 0f);
        _nameRect.anchoredPosition = new Vector2(0f, NameAboveBarAnchorY);
        _nameRect.sizeDelta = new Vector2(240f, NameSafeRectHeight);

        _nameText = CreateCrispTmpLabel(
            "NameText",
            _nameRect,
            fontAsset,
            underlayShadowMaterial,
            12.2f,
            FontStyles.Bold,
            TextAlignmentOptions.Bottom,
            StandardNameColor,
            TextOverflowModes.Ellipsis);

        // 10. Dinamik Durum Etiketi ("Salı Isırıyor", "Kalkanlı", "İyileşiyor", "Aç", "★ Nadir") — ismin hemen üstünde ortalanmış
        _stateTagContainerGo = CreateUiObject("StateTagGroup", _barFrameRect);
        _stateTagRect = _stateTagContainerGo.GetComponent<RectTransform>();
        _stateTagRect.anchorMin = new Vector2(0.5f, 1f);
        _stateTagRect.anchorMax = new Vector2(0.5f, 1f);
        _stateTagRect.pivot = new Vector2(0.5f, 0f);
        _stateTagRect.anchoredPosition = new Vector2(0f, StateTagAboveNameY);
        _stateTagRect.sizeDelta = new Vector2(114f, 15f);

        _stateTagBgImage = _stateTagContainerGo.AddComponent<Image>();
        _stateTagBgImage.sprite = ProceduralBarSprites.StateTagPillSprite;
        _stateTagBgImage.type = Image.Type.Sliced;
        _stateTagBgImage.color = TraitDangerBg;
        _stateTagBgImage.raycastTarget = false;

        GameObject tagTextWrap = CreateUiObject("StateTagTextWrap", _stateTagRect);
        RectTransform tagTextWrapRect = tagTextWrap.GetComponent<RectTransform>();
        tagTextWrapRect.anchorMin = new Vector2(0.5f, 0.5f);
        tagTextWrapRect.anchorMax = new Vector2(0.5f, 0.5f);
        tagTextWrapRect.pivot = new Vector2(0.5f, 0.5f);
        tagTextWrapRect.anchoredPosition = Vector2.zero;
        tagTextWrapRect.sizeDelta = new Vector2(158f, 20f);

        _stateTagText = CreateCrispTmpLabel(
            "StateTagText",
            tagTextWrapRect,
            fontAsset,
            underlayShadowMaterial,
            9.2f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            TraitDangerText,
            TextOverflowModes.Overflow);
        _stateTagContainerGo.SetActive(false);

        // 11. Sayısal Can Okuması: varsayılan olarak barın tam ortasında (InsideBarCenter), istenirse barın altında (BelowBarCenter)
        _hpContainerGo = CreateUiObject("HpReadoutGroup", _barFrameRect);
        _hpRect = _hpContainerGo.GetComponent<RectTransform>();
        _hpRect.anchorMin = new Vector2(0.5f, 0.5f);
        _hpRect.anchorMax = new Vector2(0.5f, 0.5f);
        _hpRect.pivot = new Vector2(0.5f, 0.5f);
        _hpRect.anchoredPosition = Vector2.zero;
        _hpRect.sizeDelta = new Vector2(StandardWidth + 32f, 24f);

        _hpText = CreateCrispTmpLabel(
            "HpText",
            _hpRect,
            fontAsset,
            underlayShadowMaterial,
            10.2f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            HpReadoutColor,
            TextOverflowModes.Overflow);

        // 11b. Yakın Hassasiyet Taktik Alt Telemetri Satırı ("3.2 m • ~3 vuruş")
        _telemetryContainerGo = CreateUiObject("TacticalTelemetryGroup", _barFrameRect);
        _telemetryRect = _telemetryContainerGo.GetComponent<RectTransform>();
        _telemetryRect.anchorMin = new Vector2(0.5f, 0f);
        _telemetryRect.anchorMax = new Vector2(0.5f, 0f);
        _telemetryRect.pivot = new Vector2(0.5f, 1f);
        _telemetryRect.anchoredPosition = new Vector2(0f, -1.5f);
        _telemetryRect.sizeDelta = new Vector2(StandardWidth + 40f, 18f);

        _telemetryText = CreateCrispTmpLabel(
            "TelemetryText",
            _telemetryRect,
            fontAsset,
            underlayShadowMaterial,
            8.8f,
            FontStyles.Bold,
            TextAlignmentOptions.Top,
            TelemetryTextColor,
            TextOverflowModes.Overflow);
        _telemetryContainerGo.SetActive(false);

        // 12. Çift Yönlü Hasar / Kombo / İyileşme Farkı ("-12.5 ×3" veya "+15")
        _deltaContainerGo = CreateUiObject("HitDeltaGroup", _barFrameRect);
        _deltaRect = _deltaContainerGo.GetComponent<RectTransform>();
        _deltaRect.anchorMin = new Vector2(1f, 0.5f);
        _deltaRect.anchorMax = new Vector2(1f, 0.5f);
        _deltaRect.pivot = new Vector2(0f, 0.5f);
        _deltaRect.anchoredPosition = new Vector2(6f, 0f);
        _deltaRect.sizeDelta = new Vector2(96f, 24f);
        _deltaCanvasGroup = _deltaContainerGo.AddComponent<CanvasGroup>();
        _deltaCanvasGroup.interactable = false;
        _deltaCanvasGroup.blocksRaycasts = false;

        _deltaText = CreateCrispTmpLabel(
            "DeltaText",
            _deltaRect,
            fontAsset,
            underlayShadowMaterial,
            11.0f,
            FontStyles.Bold,
            TextAlignmentOptions.MidlineLeft,
            HitDeltaColor,
            TextOverflowModes.Overflow);
        _deltaContainerGo.SetActive(false);

        _rootGo.SetActive(false);
        _isVisible = false;
    }

    public void RebindFont(TMP_FontAsset? fontAsset, Material? underlayShadowMaterial)
    {
        ApplyFontToLabel(_nameText, fontAsset, underlayShadowMaterial);
        ApplyFontToLabel(_stateTagText, fontAsset, underlayShadowMaterial);
        ApplyFontToLabel(_hpText, fontAsset, underlayShadowMaterial);
        ApplyFontToLabel(_telemetryText, fontAsset, underlayShadowMaterial);
        ApplyFontToLabel(_deltaText, fontAsset, underlayShadowMaterial);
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
            _lastAppliedAlpha = -1f;
            _lastPosX = float.NaN;
            _lastPosY = float.NaN;
        }
    }

    public void ApplyCategoryStyle(
        MobCategory category,
        HpTextPlacement hpPlacement,
        int bossPhaseTickCount,
        bool showName)
    {
        _ = bossPhaseTickCount;
        bool styleChanged = _appliedCategory != category;
        bool isBoss = category == MobCategory.Boss;
        float width = isBoss ? BossWidth : StandardWidth;
        float barHeight = isBoss ? BossBarHeight : StandardBarHeight;

        if (styleChanged)
        {
            _appliedCategory = category;

            _rootRect.sizeDelta = new Vector2(width, isBoss ? (TotalEnvelopeHeight + 6f) : TotalEnvelopeHeight);
            _barFrameRect.sizeDelta = new Vector2(width, barHeight);
            _frameImage.sprite = isBoss ? ProceduralBarSprites.BossFrameSprite : ProceduralBarSprites.WoodFrameSprite;
            _bossEmblemGo.SetActive(isBoss);
            _bossEmblemRect.sizeDelta = isBoss ? new Vector2(22f, 22f) : new Vector2(18f, 18f);

            _nameRect.sizeDelta = new Vector2(isBoss ? 300f : 240f, NameSafeRectHeight);
            _nameText.fontSize = isBoss ? 13.4f : 12.2f;
            _nameText.color = category switch
            {
                MobCategory.Boss => BossNameColor,
                MobCategory.Domestic => DomesticNameColor,
                _ => StandardNameColor,
            };

            _hpText.fontSize = isBoss ? 11.4f : 10.2f;
            _telemetryRect.sizeDelta = new Vector2(width + 40f, 18f);
            _telemetryText.fontSize = isBoss ? 9.2f : 8.8f;
        }

        if (styleChanged || _appliedHpPlacement != hpPlacement)
        {
            _appliedHpPlacement = hpPlacement;
            if (hpPlacement == HpTextPlacement.BelowBarCenter)
            {
                _hpRect.anchorMin = new Vector2(0.5f, 0f);
                _hpRect.anchorMax = new Vector2(0.5f, 0f);
                _hpRect.pivot = new Vector2(0.5f, 1f);
                _hpRect.anchoredPosition = new Vector2(0f, 1.5f);
                _hpRect.sizeDelta = new Vector2(width + 52f, 24f);
                _hpText.alignment = TextAlignmentOptions.Top;
            }
            else
            {
                _hpRect.anchorMin = new Vector2(0.5f, 0.5f);
                _hpRect.anchorMax = new Vector2(0.5f, 0.5f);
                _hpRect.pivot = new Vector2(0.5f, 0.5f);
                _hpRect.anchoredPosition = new Vector2(0f, 0.25f);
                _hpRect.sizeDelta = new Vector2(width + 32f, 24f);
                _hpText.alignment = TextAlignmentOptions.Center;
            }
        }

        float tagY = showName
            ? (isBoss ? StateTagBossAboveNameY : StateTagAboveNameY)
            : StateTagWithoutNameY;
        if (Mathf.Abs(_stateTagRect.anchoredPosition.y - tagY) > 0.1f)
        {
            _stateTagRect.anchoredPosition = new Vector2(0f, tagY);
        }
    }

    public void UpdateRulerTicks(
        bool showRulerTicks,
        float maxHp,
        MobCategory category,
        int bossPhaseTickCount,
        MobDetailLod detailLod,
        bool isCriticalLowHp)
    {
        int maxHpTenths = HpTextFormatter.QuantizeMaxHpTenths(maxHp);
        bool layoutDirty =
            _appliedRulerEnabled != showRulerTicks ||
            _appliedRulerMaxHpTenths != maxHpTenths ||
            _appliedRulerCategory != category ||
            _appliedRulerBossTicks != bossPhaseTickCount ||
            _appliedRulerLod != detailLod;

        if (layoutDirty)
        {
            _appliedRulerEnabled = showRulerTicks;
            _appliedRulerMaxHpTenths = maxHpTenths;
            _appliedRulerCategory = category;
            _appliedRulerBossTicks = bossPhaseTickCount;
            _appliedRulerLod = detailLod;

            int tickCount = showRulerTicks
                ? MobHpRulerLayout.ComputeTicks(
                    maxHp,
                    category == MobCategory.Boss,
                    bossPhaseTickCount,
                    detailLod,
                    _rulerTickScratch)
                : 0;

            for (int i = 0; i < MobHpRulerLayout.MaxPooledTicks; i++)
            {
                bool active = i < tickCount;
                if (_rulerTickActive[i] != active)
                {
                    _rulerTickActive[i] = active;
                    _rulerTickObjects[i].SetActive(active);
                }

                if (!active)
                {
                    continue;
                }

                HpRulerTick tick = _rulerTickScratch[i];
                RectTransform rt = _rulerTickRects[i];
                Image img = _rulerTickImages[i];
                float x = tick.NormalizedPosition;

                if (tick.IsBossPhase)
                {
                    rt.anchorMin = new Vector2(x, 0f);
                    rt.anchorMax = new Vector2(x, 1f);
                    rt.sizeDelta = new Vector2(2.4f, 0f);
                    img.color = BossPhaseTickColor;
                }
                else if (tick.IsMajor)
                {
                    rt.anchorMin = new Vector2(x, 0f);
                    rt.anchorMax = new Vector2(x, 1f);
                    rt.sizeDelta = new Vector2(1.5f, 0f);
                    img.color = StandardMajorTickColor;
                }
                else
                {
                    rt.anchorMin = new Vector2(x, 0f);
                    rt.anchorMax = new Vector2(x, 0.36f);
                    rt.sizeDelta = new Vector2(1.1f, 0f);
                    img.color = StandardMinorTickColor;
                }
            }
        }

        bool showCritMarker = showRulerTicks &&
                              detailLod != MobDetailLod.FarSilhouette &&
                              category != MobCategory.Domestic;
        if (_lastCriticalMarkerActive != showCritMarker)
        {
            _lastCriticalMarkerActive = showCritMarker;
            _criticalMarkerGo.SetActive(showCritMarker);
        }

        if (showCritMarker && _lastCriticalMarkerHighlighted != isCriticalLowHp)
        {
            _lastCriticalMarkerHighlighted = isCriticalLowHp;
            _criticalMarkerImage.color = isCriticalLowHp ? CriticalMarkerAlertColor : CriticalMarkerSubtleColor;
        }
    }

    public void UpdateTacticalTelemetry(
        bool showTelemetry,
        HpTextPlacement hpPlacement,
        bool textChanged,
        string telemetryText)
    {
        bool active = showTelemetry && !string.IsNullOrEmpty(telemetryText);
        if (_lastTelemetryActive != active)
        {
            _lastTelemetryActive = active;
            _telemetryContainerGo.SetActive(active);
        }

        if (!active)
        {
            return;
        }

        float targetY = hpPlacement == HpTextPlacement.BelowBarCenter ? -14.5f : -1.5f;
        if (float.IsNaN(_lastTelemetryOffsetY) || Mathf.Abs(_lastTelemetryOffsetY - targetY) > 0.1f)
        {
            _lastTelemetryOffsetY = targetY;
            _telemetryRect.anchoredPosition = new Vector2(0f, targetY);
        }

        if (textChanged)
        {
            _telemetryText.text = telemetryText;
        }
    }

    public void SetNameVisible(bool showName)
    {
        if (_lastNameActive == showName)
        {
            return;
        }

        _lastNameActive = showName;
        _nameContainerGo.SetActive(showName);
    }

    public void SetNameString(string text)
    {
        _nameText.text = text;
    }

    public void UpdateStateTag(
        bool enabled,
        MobDynamicTrait traits,
        bool traitTextChanged,
        string traitText)
    {
        bool show = enabled && !string.IsNullOrEmpty(traitText);
        if (_lastStateTagActive != show)
        {
            _lastStateTagActive = show;
            _stateTagContainerGo.SetActive(show);
        }

        if (!show)
        {
            return;
        }

        if (traitTextChanged)
        {
            _stateTagText.text = traitText;
            float targetWidth = Mathf.Clamp(traitText.Length * 6.4f + 16f, 54f, 140f);
            _stateTagRect.sizeDelta = new Vector2(targetWidth, 14f);
        }

        if (_lastStateTagTrait != traits || traitTextChanged)
        {
            _lastStateTagTrait = traits;
            ResolveTraitColors(traits, out Color bg, out Color fg);
            _stateTagBgImage.color = bg;
            _stateTagText.color = fg;
        }
    }

    public void SetHpVisible(bool showHp)
    {
        if (_lastHpActive == showHp)
        {
            return;
        }

        _lastHpActive = showHp;
        _hpContainerGo.SetActive(showHp);
    }

    public void SetHpString(string text)
    {
        _hpText.text = text;
    }

    public void UpdateBarRatiosAndColors(
        MobCategory category,
        float primaryRatio,
        float chipRatio,
        float healOriginRatio,
        float healHighlightAlpha,
        float flashNormalized,
        bool isInvulnerable,
        bool isArmored,
        bool isCriticalLowHp,
        float criticalPulse)
    {
        float clampedPrimary = Mathf.Clamp01(primaryRatio);
        float clampedChip = Mathf.Clamp(chipRatio, clampedPrimary, 1f);
        float clampedHealMin = Mathf.Clamp(healOriginRatio, 0f, clampedPrimary);
        float clampedHealAlpha = HealTrailColor.a * Mathf.Clamp01(healHighlightAlpha);

        if (Mathf.Abs(clampedPrimary - _lastPrimaryRatio) > 0.0004f)
        {
            _lastPrimaryRatio = clampedPrimary;
            _primaryFillRect.anchorMax = new Vector2(clampedPrimary, 1f);
        }

        if (Mathf.Abs(clampedChip - _lastChipRatio) > 0.0004f)
        {
            _lastChipRatio = clampedChip;
            _chipFillRect.anchorMax = new Vector2(clampedChip, 1f);
        }

        if (Mathf.Abs(clampedHealMin - _lastHealMinRatio) > 0.0004f ||
            Mathf.Abs(clampedPrimary - _lastHealMaxRatio) > 0.0004f)
        {
            _lastHealMinRatio = clampedHealMin;
            _lastHealMaxRatio = clampedPrimary;
            _healTrailRect.anchorMin = new Vector2(clampedHealMin, 0f);
            _healTrailRect.anchorMax = new Vector2(clampedPrimary, 1f);
        }

        if (Mathf.Abs(clampedHealAlpha - _lastHealAlpha) > 0.004f)
        {
            _lastHealAlpha = clampedHealAlpha;
            _healTrailImage.color = new Color(HealTrailColor.r, HealTrailColor.g, HealTrailColor.b, clampedHealAlpha);
        }

        Color fillColor = ResolveFillColor(category, clampedPrimary, isInvulnerable || isArmored, isCriticalLowHp, criticalPulse);
        if (Mathf.Abs(fillColor.r - _lastPrimaryColor.r) > 0.004f ||
            Mathf.Abs(fillColor.g - _lastPrimaryColor.g) > 0.004f ||
            Mathf.Abs(fillColor.b - _lastPrimaryColor.b) > 0.004f ||
            Mathf.Abs(fillColor.a - _lastPrimaryColor.a) > 0.004f)
        {
            _lastPrimaryColor = fillColor;
            _primaryFillImage.color = fillColor;
        }

        float flashAlpha = HitFlashColor.a * Mathf.Clamp01(flashNormalized);
        if (Mathf.Abs(flashAlpha - _lastFlashAlpha) > 0.004f)
        {
            _lastFlashAlpha = flashAlpha;
            _flashOverlayImage.color = new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, flashAlpha);
        }
    }

    public void UpdateSignedDelta(
        HitDeltaDisplayMode mode,
        int magnitude,
        bool isHeal,
        float deltaAlpha,
        bool deltaTextChanged,
        string deltaText)
    {
        bool show = mode != HitDeltaDisplayMode.Off && magnitude > 0 && deltaAlpha > 0.01f;
        if (_lastDeltaActive != show)
        {
            _lastDeltaActive = show;
            _deltaContainerGo.SetActive(show);
            if (!show)
            {
                _lastDeltaY = float.NaN;
            }
        }

        if (!show)
        {
            return;
        }

        if (_lastDeltaIsHeal != isHeal || deltaTextChanged)
        {
            _lastDeltaIsHeal = isHeal;
            _deltaText.color = isHeal ? HealDeltaColor : HitDeltaColor;
        }

        if (deltaTextChanged)
        {
            _deltaText.text = deltaText;
        }

        _deltaCanvasGroup.alpha = deltaAlpha;
        float targetY = mode == HitDeltaDisplayMode.FloatingSubtle
            ? ScreenOverlapSolver.SnapHalfPixel(2f + (1f - Mathf.Clamp01(deltaAlpha)) * 8f)
            : 0f;
        if (float.IsNaN(_lastDeltaY) || Mathf.Abs(targetY - _lastDeltaY) > 0.05f)
        {
            _lastDeltaY = targetY;
            _deltaRect.anchoredPosition = new Vector2(5f, targetY);
        }
    }

    public void SetPlacementAndOpacity(float canvasX, float canvasY, float scale, float alpha)
    {
        if (float.IsNaN(_lastPosX) || Mathf.Abs(canvasX - _lastPosX) > 0.05f || Mathf.Abs(canvasY - _lastPosY) > 0.05f)
        {
            _lastPosX = canvasX;
            _lastPosY = canvasY;
            _rootRect.anchoredPosition = new Vector2(canvasX, canvasY);
        }

        if (Mathf.Abs(scale - _lastAppliedScale) > 0.002f)
        {
            _lastAppliedScale = scale;
            _rootRect.localScale = new Vector3(scale, scale, 1f);
        }

        float clampedAlpha = Mathf.Clamp01(alpha);
        if (Mathf.Abs(clampedAlpha - _lastAppliedAlpha) > 0.003f)
        {
            _lastAppliedAlpha = clampedAlpha;
            _canvasGroup.alpha = clampedAlpha;
        }
    }

    private static Color ResolveFillColor(
        MobCategory category,
        float ratio,
        bool isArmoredOrInvulnerable,
        bool isCriticalLowHp,
        float criticalPulse)
    {
        if (isArmoredOrInvulnerable)
        {
            return InvulnerableFillColor;
        }

        Color baseColor = category switch
        {
            MobCategory.Boss => BossFillColor,
            MobCategory.Domestic => ratio >= 0.5f
                ? Color.Lerp(DomesticFillMid, DomesticFillHealthy, (ratio - 0.5f) * 2f)
                : Color.Lerp(HostileFillHealthy, DomesticFillMid, ratio * 2f),
            _ => Color.Lerp(HostileFillCritical, HostileFillHealthy, ratio),
        };

        if (isCriticalLowHp && category != MobCategory.Domestic)
        {
            float pulseT = Mathf.Clamp01((criticalPulse - 0.68f) / 0.32f);
            return Color.Lerp(baseColor, HostileFillCriticalPulse, pulseT * 0.62f);
        }

        return baseColor;
    }

    private static void ResolveTraitColors(MobDynamicTrait traits, out Color bg, out Color fg)
    {
        if ((traits & MobDynamicTrait.ArmoredShell) != 0)
        {
            bg = TraitShieldBg;
            fg = TraitShieldText;
            return;
        }

        if ((traits & MobDynamicTrait.HealingPhase) != 0)
        {
            bg = TraitHealBg;
            fg = TraitHealText;
            return;
        }

        if ((traits & MobDynamicTrait.ExplosiveHazard) != 0)
        {
            bg = TraitToxicBg;
            fg = TraitToxicText;
            return;
        }

        if ((traits & (MobDynamicTrait.StarvingPet | MobDynamicTrait.RareVariant)) != 0 &&
            (traits & (MobDynamicTrait.BitingRaft | MobDynamicTrait.CropRaider | MobDynamicTrait.AggressiveTarget)) == 0)
        {
            bg = TraitWarmBg;
            fg = TraitWarmText;
            return;
        }

        bg = TraitDangerBg;
        fg = TraitDangerText;
    }

    private static void ApplyFontToLabel(TextMeshProUGUI label, TMP_FontAsset? fontAsset, Material? underlayShadowMaterial)
    {
        if (fontAsset != null && label.font != fontAsset)
        {
            label.font = fontAsset;
        }

        if (underlayShadowMaterial != null && label.fontSharedMaterial != underlayShadowMaterial)
        {
            label.fontSharedMaterial = underlayShadowMaterial;
        }

        label.SetAllDirty();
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
        Color color,
        TextOverflowModes overflowMode)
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
        tmp.overflowMode = overflowMode;
        tmp.richText = false;
        tmp.raycastTarget = false;
        // extraPadding = false: TMP ShaderUtilities.GetPadding zaten _Underlay dolgusunu ekler;
        // true yapmak tek satırlı Ellipsis yükseklik hesabında erken kırpma riskini büyütür.
        tmp.extraPadding = false;
        return tmp;
    }
}
