using RaftSimplified.MobHealthBar.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.MobHealthBar.Runtime;

/// <summary>
/// Havuzda önceden ayrılmış tek bir ekran uzayı yaratık can barı bileşeni.
/// Çatışma sırasında hiçbir <see cref="GameObject"/> üretmez veya yok etmez.
/// </summary>
internal sealed class MobHealthBarWidget
{
    public const float StandardWidth = 148f;
    public const float StandardBarHeight = 13f;
    public const float BossWidth = 216f;
    public const float BossBarHeight = 16f;
    public const float TotalEnvelopeHeight = 36f;

    // Vanilla Raft renk uyumu paleti
    private static readonly Color HostileFillHealthy = new(0.81f, 0.29f, 0.21f, 0.98f);   // Sıcak mercan kızılı
    private static readonly Color HostileFillCritical = new(0.69f, 0.19f, 0.16f, 0.98f);  // Koyu kor kızılı
    private static readonly Color BossFillColor = new(0.85f, 0.28f, 0.19f, 0.99f);        // Asil yakut-kehribar
    private static readonly Color InvulnerableFillColor = new(0.56f, 0.60f, 0.65f, 0.92f);// Ölümsüz faz çelik-gri
    private static readonly Color DomesticFillHealthy = new(0.49f, 0.67f, 0.34f, 0.96f);  // Sakin zeytin yeşili
    private static readonly Color DomesticFillMid = new(0.84f, 0.61f, 0.23f, 0.97f);      // Sıcak bal kehribarı
    private static readonly Color ChipTrailColor = new(0.97f, 0.87f, 0.59f, 0.93f);       // Sıcak fildişi-altın iz
    private static readonly Color HitFlashColor = new(1.00f, 0.96f, 0.86f, 0.30f);        // Kısa parşömen parlaması

    private static readonly Color StandardNameColor = new(0.96f, 0.93f, 0.86f, 0.98f);
    private static readonly Color BossNameColor = new(0.99f, 0.87f, 0.56f, 1.00f);
    private static readonly Color DomesticNameColor = new(0.91f, 0.94f, 0.84f, 0.97f);
    private static readonly Color HpReadoutColor = new(0.93f, 0.89f, 0.80f, 0.95f);
    private static readonly Color HitDeltaColor = new(1.00f, 0.84f, 0.52f, 0.96f);
    private static readonly Color TextShadowColor = new(0.05f, 0.03f, 0.02f, 0.88f);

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
    private readonly Image _flashOverlayImage;
    private readonly GameObject _bossEmblemGo;
    private readonly Image _bossEmblemImage;

    private readonly GameObject _nameContainerGo;
    private readonly RectTransform _nameRect;
    private readonly TextMeshProUGUI _nameShadowText;
    private readonly TextMeshProUGUI _nameText;

    private readonly GameObject _hpContainerGo;
    private readonly TextMeshProUGUI _hpShadowText;
    private readonly TextMeshProUGUI _hpText;

    private readonly GameObject _deltaContainerGo;
    private readonly RectTransform _deltaRect;
    private readonly CanvasGroup _deltaCanvasGroup;
    private readonly TextMeshProUGUI _deltaShadowText;
    private readonly TextMeshProUGUI _deltaText;

    private bool _isVisible;
    private MobCategory _appliedCategory = MobCategory.Excluded;
    private float _lastAppliedScale = -1f;
    private float _lastAppliedAlpha = -1f;
    private float _lastPrimaryRatio = -1f;
    private float _lastChipRatio = -1f;
    private float _lastFlashAlpha = -1f;
    private bool _lastNameActive = true;
    private bool _lastHpActive = true;
    private bool _lastDeltaActive;

    public MobHealthBarWidget(Transform canvasParent, int slotIndex, TMP_FontAsset? fontAsset)
    {
        _rootGo = new GameObject($"MobBarSlot_{slotIndex:D2}");
        _rootGo.hideFlags |= HideFlags.HideAndDontSave;
        _rootRect = _rootGo.AddComponent<RectTransform>();
        _rootRect.SetParent(canvasParent, worldPositionStays: false);
        // Ekranın sol-alt köşesini (0,0) referans alarak WorldToScreenPoint ile birebir eşleşir
        _rootRect.anchorMin = Vector2.zero;
        _rootRect.anchorMax = Vector2.zero;
        _rootRect.pivot = new Vector2(0.5f, 0.5f);
        _rootRect.sizeDelta = new Vector2(StandardWidth, TotalEnvelopeHeight);

        _canvasGroup = _rootGo.AddComponent<CanvasGroup>();
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        // 1. Yumuşak alt gölge + ahşap çerçeve gövdesi
        var barFrameGo = CreateUiObject("BarFrame", _rootRect);
        _barFrameRect = barFrameGo.GetComponent<RectTransform>();
        _barFrameRect.anchorMin = new Vector2(0.5f, 0f);
        _barFrameRect.anchorMax = new Vector2(0.5f, 0f);
        _barFrameRect.pivot = new Vector2(0.5f, 0f);
        _barFrameRect.anchoredPosition = new Vector2(0f, 2f);
        _barFrameRect.sizeDelta = new Vector2(StandardWidth, StandardBarHeight);

        var shadowGo = CreateUiObject("DropShadow", _barFrameRect);
        RectTransform shadowRect = shadowGo.GetComponent<RectTransform>();
        SetStretch(shadowRect, -6f, -6f, -5f, -6f);
        _dropShadowImage = shadowGo.AddComponent<Image>();
        _dropShadowImage.sprite = ProceduralBarSprites.DropShadowSprite;
        _dropShadowImage.type = Image.Type.Sliced;
        _dropShadowImage.raycastTarget = false;

        _frameImage = barFrameGo.AddComponent<Image>();
        _frameImage.sprite = ProceduralBarSprites.WoodFrameSprite;
        _frameImage.type = Image.Type.Sliced;
        _frameImage.raycastTarget = false;

        // 2. Gömülü iç kanal (Track Well)
        var wellGo = CreateUiObject("TrackWell", _barFrameRect);
        RectTransform wellRect = wellGo.GetComponent<RectTransform>();
        SetStretch(wellRect, 2.5f, 2.5f, 2.5f, 2.5f);
        _wellImage = wellGo.AddComponent<Image>();
        _wellImage.sprite = ProceduralBarSprites.RecessedWellSprite;
        _wellImage.type = Image.Type.Sliced;
        _wellImage.raycastTarget = false;

        // 3. Gecikmeli Hasar İzi (Altın / Fildişi Chip Bar)
        var chipGo = CreateUiObject("DamageChipFill", wellRect);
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
        var primaryGo = CreateUiObject("PrimaryHpFill", wellRect);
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

        // 5. Darbe anı hafif parlama katmanı
        var flashGo = CreateUiObject("HitFlashOverlay", wellRect);
        RectTransform flashRect = flashGo.GetComponent<RectTransform>();
        SetStretch(flashRect, 0f, 0f, 0f, 0f);
        _flashOverlayImage = flashGo.AddComponent<Image>();
        _flashOverlayImage.sprite = ProceduralBarSprites.FlatSoftFillSprite;
        _flashOverlayImage.type = Image.Type.Sliced;
        _flashOverlayImage.color = new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, 0f);
        _flashOverlayImage.raycastTarget = false;

        // 6. Boss Elmas/Arma Rozeti (sol kenarda zarif madalyon)
        _bossEmblemGo = CreateUiObject("BossEmblem", _barFrameRect);
        RectTransform emblemRect = _bossEmblemGo.GetComponent<RectTransform>();
        emblemRect.anchorMin = new Vector2(0f, 0.5f);
        emblemRect.anchorMax = new Vector2(0f, 0.5f);
        emblemRect.pivot = new Vector2(0.5f, 0.5f);
        emblemRect.anchoredPosition = new Vector2(-2f, 0f);
        emblemRect.sizeDelta = new Vector2(18f, 18f);
        _bossEmblemImage = _bossEmblemGo.AddComponent<Image>();
        _bossEmblemImage.sprite = ProceduralBarSprites.BossCrownEmblemSprite;
        _bossEmblemImage.raycastTarget = false;
        _bossEmblemGo.SetActive(false);

        // 7. Üst Sol: Yaratık Adı (1px koyu alt gölge katmanı ile sıfır bulanıklık)
        _nameContainerGo = CreateUiObject("NameLabelGroup", _rootRect);
        _nameRect = _nameContainerGo.GetComponent<RectTransform>();
        _nameRect.anchorMin = new Vector2(0f, 0f);
        _nameRect.anchorMax = new Vector2(1f, 1f);
        _nameRect.offsetMin = new Vector2(2f, 16f);
        _nameRect.offsetMax = new Vector2(-46f, 0f);

        _nameShadowText = CreateCrispTmpLabel("NameShadow", _nameRect, fontAsset, 12.5f, FontStyles.Bold, TextAlignmentOptions.BottomLeft, TextShadowColor);
        _nameShadowText.rectTransform.anchoredPosition = new Vector2(1f, -1f);
        _nameText = CreateCrispTmpLabel("NameText", _nameRect, fontAsset, 12.5f, FontStyles.Bold, TextAlignmentOptions.BottomLeft, StandardNameColor);

        // 8. Üst Sağ: Sayısal Can Okuması ("85 / 100")
        _hpContainerGo = CreateUiObject("HpReadoutGroup", _rootRect);
        RectTransform hpRect = _hpContainerGo.GetComponent<RectTransform>();
        hpRect.anchorMin = new Vector2(0f, 0f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.offsetMin = new Vector2(46f, 16f);
        hpRect.offsetMax = new Vector2(-2f, 0f);

        _hpShadowText = CreateCrispTmpLabel("HpShadow", hpRect, fontAsset, 11.2f, FontStyles.Normal, TextAlignmentOptions.BottomRight, TextShadowColor);
        _hpShadowText.rectTransform.anchoredPosition = new Vector2(1f, -1f);
        _hpText = CreateCrispTmpLabel("HpText", hpRect, fontAsset, 11.2f, FontStyles.Normal, TextAlignmentOptions.BottomRight, HpReadoutColor);

        // 9. Minimalist Hasar Farkı ("-15") etiketi (barın sağ kenarında veya hafif yukarı süzülen)
        _deltaContainerGo = CreateUiObject("HitDeltaGroup", _barFrameRect);
        _deltaRect = _deltaContainerGo.GetComponent<RectTransform>();
        _deltaRect.anchorMin = new Vector2(1f, 0.5f);
        _deltaRect.anchorMax = new Vector2(1f, 0.5f);
        _deltaRect.pivot = new Vector2(0f, 0.5f);
        _deltaRect.anchoredPosition = new Vector2(6f, 0f);
        _deltaRect.sizeDelta = new Vector2(54f, 18f);
        _deltaCanvasGroup = _deltaContainerGo.AddComponent<CanvasGroup>();
        _deltaCanvasGroup.interactable = false;
        _deltaCanvasGroup.blocksRaycasts = false;

        _deltaShadowText = CreateCrispTmpLabel("DeltaShadow", _deltaRect, fontAsset, 11.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, TextShadowColor);
        _deltaShadowText.rectTransform.anchoredPosition = new Vector2(1f, -1f);
        _deltaText = CreateCrispTmpLabel("DeltaText", _deltaRect, fontAsset, 11.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, HitDeltaColor);
        _deltaContainerGo.SetActive(false);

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
            _lastAppliedAlpha = -1f;
        }
    }

    public void ApplyCategoryStyle(MobCategory category)
    {
        if (_appliedCategory == category)
        {
            return;
        }

        _appliedCategory = category;
        bool isBoss = category == MobCategory.Boss;
        float width = isBoss ? BossWidth : StandardWidth;
        float barHeight = isBoss ? BossBarHeight : StandardBarHeight;

        _rootRect.sizeDelta = new Vector2(width, isBoss ? (TotalEnvelopeHeight + 4f) : TotalEnvelopeHeight);
        _barFrameRect.sizeDelta = new Vector2(width, barHeight);
        _frameImage.sprite = isBoss ? ProceduralBarSprites.BossFrameSprite : ProceduralBarSprites.WoodFrameSprite;
        _bossEmblemGo.SetActive(isBoss);

        _nameRect.offsetMin = new Vector2(isBoss ? 10f : 2f, isBoss ? 19f : 16f);
        _nameRect.offsetMax = new Vector2(-54f, 0f);

        float nameSize = isBoss ? 13.8f : 12.4f;
        _nameText.fontSize = nameSize;
        _nameShadowText.fontSize = nameSize;
        _nameText.color = category switch
        {
            MobCategory.Boss => BossNameColor,
            MobCategory.Domestic => DomesticNameColor,
            _ => StandardNameColor,
        };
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
        _nameShadowText.text = text;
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
        _hpShadowText.text = text;
    }

    public void UpdateBarRatiosAndColors(
        MobCategory category,
        float primaryRatio,
        float chipRatio,
        float flashNormalized,
        bool isInvulnerable)
    {
        float clampedPrimary = Mathf.Clamp01(primaryRatio);
        float clampedChip = Mathf.Clamp(chipRatio, clampedPrimary, 1f);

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

        _primaryFillImage.color = ResolveFillColor(category, clampedPrimary, isInvulnerable);

        float flashAlpha = HitFlashColor.a * Mathf.Clamp01(flashNormalized);
        if (Mathf.Abs(flashAlpha - _lastFlashAlpha) > 0.004f)
        {
            _lastFlashAlpha = flashAlpha;
            _flashOverlayImage.color = new Color(HitFlashColor.r, HitFlashColor.g, HitFlashColor.b, flashAlpha);
        }
    }

    public void UpdateHitDelta(
        HitDeltaDisplayMode mode,
        int damageDelta,
        float deltaAlpha,
        bool deltaTextChanged,
        string deltaText)
    {
        bool show = mode != HitDeltaDisplayMode.Off && damageDelta > 0 && deltaAlpha > 0.01f;
        if (_lastDeltaActive != show)
        {
            _lastDeltaActive = show;
            _deltaContainerGo.SetActive(show);
        }

        if (!show)
        {
            return;
        }

        if (deltaTextChanged)
        {
            _deltaText.text = deltaText;
            _deltaShadowText.text = deltaText;
        }

        _deltaCanvasGroup.alpha = deltaAlpha;
        if (mode == HitDeltaDisplayMode.FloatingSubtle)
        {
            float rise = (1f - Mathf.Clamp01(deltaAlpha)) * 8f;
            _deltaRect.anchoredPosition = new Vector2(6f, ScreenOverlapSolver.SnapHalfPixel(2f + rise));
        }
        else
        {
            _deltaRect.anchoredPosition = new Vector2(6f, 0f);
        }
    }

    public void SetPlacementAndOpacity(float canvasX, float canvasY, float scale, float alpha)
    {
        _rootRect.anchoredPosition = new Vector2(canvasX, canvasY);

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

    private static Color ResolveFillColor(MobCategory category, float ratio, bool isInvulnerable)
    {
        if (isInvulnerable && category == MobCategory.Boss)
        {
            return InvulnerableFillColor;
        }

        return category switch
        {
            MobCategory.Boss => BossFillColor,
            MobCategory.Domestic => ratio >= 0.5f
                ? Color.Lerp(DomesticFillMid, DomesticFillHealthy, (ratio - 0.5f) * 2f)
                : Color.Lerp(HostileFillHealthy, DomesticFillMid, ratio * 2f),
            _ => Color.Lerp(HostileFillCritical, HostileFillHealthy, ratio),
        };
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
