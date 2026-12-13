using BepInEx.Configuration;
using RaftSimplified.MobHealthBar.Core;
using UnityEngine;

namespace RaftSimplified.MobHealthBar.Configuration;

/// <summary>
/// Kare başı ConfigEntry sözlük aramasını sıfırlamak için düz önbellekli HUD ayar paketi.
/// </summary>
internal readonly struct CachedMobHudSettings
{
    public CachedMobHudSettings(
        bool enabled,
        KeyCode toggleHotkey,
        bool hideWhenMenuOpen,
        int maxVisibleBars,
        bool checkLineOfSight,
        bool showCustomPetNames,
        MobLanguageMode languageMode,
        HpTextFormat hpFormat,
        HpTextPlacement hpPlacement,
        bool showCreatureName,
        bool showDynamicStateTags,
        bool showComboMultiplier,
        bool showKillBlowLinger,
        bool showStarvingDomesticAlert,
        bool showPrecisionRulerTicks,
        bool showTacticalTelemetry,
        HitDeltaDisplayMode hitDeltaMode,
        float chipHoldSeconds,
        float chipGlideSpeed,
        float barOpacity)
    {
        Enabled = enabled;
        ToggleHotkey = toggleHotkey;
        HideWhenMenuOpen = hideWhenMenuOpen;
        MaxVisibleBars = maxVisibleBars;
        CheckLineOfSight = checkLineOfSight;
        ShowCustomPetNames = showCustomPetNames;
        LanguageMode = languageMode;
        HpFormat = hpFormat;
        HpPlacement = hpPlacement;
        ShowCreatureName = showCreatureName;
        ShowDynamicStateTags = showDynamicStateTags;
        ShowComboMultiplier = showComboMultiplier;
        ShowKillBlowLinger = showKillBlowLinger;
        ShowStarvingDomesticAlert = showStarvingDomesticAlert;
        ShowPrecisionRulerTicks = showPrecisionRulerTicks;
        ShowTacticalTelemetry = showTacticalTelemetry;
        HitDeltaMode = hitDeltaMode;
        ChipHoldSeconds = chipHoldSeconds;
        ChipGlideSpeed = chipGlideSpeed;
        BarOpacity = barOpacity;
    }

    public bool Enabled { get; }

    public KeyCode ToggleHotkey { get; }

    public bool HideWhenMenuOpen { get; }

    public int MaxVisibleBars { get; }

    public bool CheckLineOfSight { get; }

    public bool ShowCustomPetNames { get; }

    public MobLanguageMode LanguageMode { get; }

    public HpTextFormat HpFormat { get; }

    public HpTextPlacement HpPlacement { get; }

    public bool ShowCreatureName { get; }

    public bool ShowDynamicStateTags { get; }

    public bool ShowComboMultiplier { get; }

    public bool ShowKillBlowLinger { get; }

    public bool ShowStarvingDomesticAlert { get; }

    public bool ShowPrecisionRulerTicks { get; }

    public bool ShowTacticalTelemetry { get; }

    public HitDeltaDisplayMode HitDeltaMode { get; }

    public float ChipHoldSeconds { get; }

    public float ChipGlideSpeed { get; }

    public float BarOpacity { get; }
}

/// <summary>
/// <c>com.mo4tal.raft.mob-health-bar.cfg</c> yapılandırma sarmalayıcısı.
/// Sık okunan değerleri <see cref="MobVisibilityOptions"/> ve <see cref="CachedMobHudSettings"/> önbelleğinde tutarak her karede
/// BepInEx sözlük araması ve tahsisat yapılmasını önler.
/// </summary>
internal sealed class MobHealthBarConfig
{
    public const int AbsoluteMaxPoolSize = 24;

    private MobVisibilityOptions _cachedVisibilityOptions;
    private CachedMobHudSettings _cachedHudSettings;

    public MobHealthBarConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "01. Genel",
            "Enabled",
            true,
            "Yaratık can barı sistemini etkinleştirir.");

        ToggleHotkey = config.Bind(
            "01. Genel",
            "ToggleHotkey",
            KeyCode.F6,
            "Oyun içinde yaratık can barlarını anlık gizleme/gösterme kısayolu (devre dışı bırakmak için None seçin).");

        HideWhenMenuOpen = config.Bind(
            "01. Genel",
            "HideWhenMenuOpen",
            true,
            "Envanter, duraklatma menüsü, yapı menüsü veya ara sahne açıkken can barlarını otomatik gizler.");

        MaxVisibleBars = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "MaxVisibleBars",
            12,
            new ConfigDescription(
                "Aynı anda ekranda gösterilecek maksimum can barı sayısı (önceden ayrılmış havuz sınırı).",
                new AcceptableValueRange<int>(1, AbsoluteMaxPoolSize)));

        MaxDistance = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "MaxDistance",
            32f,
            new ConfigDescription(
                "Normal yaratıklar için maksimum görünürlük mesafesi (metre).",
                new AcceptableValueRange<float>(8f, 80f)));

        BossMaxDistance = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "BossMaxDistance",
            52f,
            new ConfigDescription(
                "Boss / Alfa yaratıklar (Anne Ayı, Gergedan Köpekbalığı, Alfa Sırtlan) için maksimum görünürlük mesafesi (metre).",
                new AcceptableValueRange<float>(15f, 100f)));

        AggroShowRadius = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "AggroShowRadius",
            16f,
            new ConfigDescription(
                "Saldırgan yaratıkların hasar almadan önce bile otomatik görüneceği yakın tehdit yarıçapı (metre).",
                new AcceptableValueRange<float>(3f, 50f)));

        CombatHoldSeconds = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "CombatHoldSeconds",
            8f,
            new ConfigDescription(
                "Hasar alan bir yaratığın can barının çatışma sonrası ekranda kalma süresi (saniye).",
                new AcceptableValueRange<float>(1f, 30f)));

        ReticleConeDot = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "ReticleConeDot",
            0.985f,
            new ConfigDescription(
                "Ekran ortasındaki nişangâh konisi eşiği (cos açı; 0.985 ≈ ~10 derece nişan konisi).",
                new AcceptableValueRange<float>(0.90f, 0.999f)));

        AlwaysShowHostilesInRange = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "AlwaysShowHostilesInRange",
            false,
            "Açık olduğunda MaxDistance içindeki tüm saldırgan yaratıkları nişan veya yakınlık beklemeden gösterir.");

        CheckLineOfSight = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "CheckLineOfSight",
            true,
            "Dağ, duvar ve ada engellerinin arkasında kalan yaratıkların can barını yumuşakça sönümlendirir.");

        HideFullHpDomestic = config.Bind(
            "03. Evcil Hayvanlar",
            "HideFullHpDomestic",
            true,
            "Sal üzerindeki tam canlı (%100 HP) evcil hayvanların (Lama, Keçi, Tavuk) ekranı kalabalıklaştırmasını önler.");

        ShowDomesticOnAim = config.Bind(
            "03. Evcil Hayvanlar",
            "ShowDomesticOnAim",
            true,
            "Tam canlı evcil hayvana yakından doğrudan nişan alındığında durumunu görmek için can barını nazikçe gösterir.");

        DomesticAimMaxDistance = config.Bind(
            "03. Evcil Hayvanlar",
            "DomesticAimMaxDistance",
            10f,
            new ConfigDescription(
                "Tam canlı evcil hayvanın nişangâhta görünmesi için maksimum inceleme mesafesi (metre).",
                new AcceptableValueRange<float>(2f, 25f)));

        ShowCustomPetNames = config.Bind(
            "03. Evcil Hayvanlar",
            "ShowCustomPetNames",
            true,
            "İsim etiketiyle (Name Tag) adlandırılmış evcil hayvanlarda özel ismini gösterir.");

        ShowStarvingDomesticAlert = config.Bind(
            "03. Evcil Hayvanlar",
            "ShowStarvingDomesticAlert",
            true,
            "Saldaki evcil hayvanlar açlık (IsStarving) durumuna geçtiğinde can barı ve 'Aç' etiketiyle nazik bakım uyarısı gösterir.");

        LanguageMode = config.Bind(
            "04. Gorunum ve Tipografi",
            "LanguageMode",
            MobLanguageMode.Turkish,
            "Yaratık adı dili: Turkish (varsayılan Türkçe), English (İngilizce) veya GameLocalized (oyun diline göre).");

        HpFormat = config.Bind(
            "04. Gorunum ve Tipografi",
            "HpFormat",
            HpTextFormat.DetailedPrecision,
            "Sayısal can gösterimi: DetailedPrecision (85 / 100 (%85) ve kesirli 84.6 / 100 (%84.6) — varsayılan), CurrentAndMax (85 / 100), CurrentOnly (85), Percentage (%85), CurrentMaxAndPercent (85 / 100 (%85)), Hidden (Gizli).");

        HpPlacement = config.Bind(
            "04. Gorunum ve Tipografi",
            "HpPlacement",
            HpTextPlacement.InsideBarCenter,
            "Sayısal can değerinin konumu: InsideBarCenter (barın tam ortasında — isim bar üstünde ortalanır) veya BelowBarCenter (barın hemen altında ortalanmış).");

        ShowCreatureName = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowCreatureName",
            true,
            "Can barının tam üstünde çok az bir boşlukla ortalanmış yaratık adını gösterir.");

        ShowDynamicStateTags = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowDynamicStateTags",
            true,
            "Salı Isırıyor, Kalkanlı, İyileşiyor, Zehirli, Ekin Gagalıyor, Aç ve ★ Nadir gibi dinamik yaratık durum etiketlerini gösterir.");

        ShowComboMultiplier = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowComboMultiplier",
            true,
            "Ardışık vuruşlarda toplam hasar farkının yanında kombo çarpanını (-45 ×3) gösterir.");

        ShowKillBlowLinger = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowKillBlowLinger",
            true,
            "Öldürücü darbede can barının aniden kaybolması yerine ~0.38 sn boyunca zarifçe boşalarak sönümlenmesini sağlar.");

        ShowPrecisionRulerTicks = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowPrecisionRulerTicks",
            true,
            "Maksimum cana göre dinamik ölçeklenen HP cetvel çentiklerini (10/25/50 HP bölücüler, Boss faz çizgileri ve %20 kritik işaret) gösterir.");

        ShowTacticalTelemetry = config.Bind(
            "04. Gorunum ve Tipografi",
            "ShowTacticalTelemetry",
            true,
            "Yakın hassasiyet kademesinde (ClosePrecision) bar altında mesafe (ör. 3.2 m) ve çatışmada tahmini kalan vuruş (~3 vuruş) satırını gösterir.");

        HitDeltaMode = config.Bind(
            "04. Gorunum ve Tipografi",
            "HitDeltaMode",
            HitDeltaDisplayMode.InlineMinimal,
            "Hasar verildiğinde kısa süreli darbe farkı (-15) gösterimi: Off (Kapalı), InlineMinimal (Zarif satır içi), FloatingSubtle (Hafif yükselen).");

        ChipHoldSeconds = config.Bind(
            "04. Gorunum ve Tipografi",
            "ChipHoldSeconds",
            0.22f,
            new ConfigDescription(
                "RPG gecikmeli hasar izinin (altın/fildişi bar) kaymaya başlamadan önce bekleme süresi (saniye).",
                new AcceptableValueRange<float>(0.05f, 0.80f)));

        ChipGlideSpeed = config.Bind(
            "04. Gorunum ve Tipografi",
            "ChipGlideSpeed",
            1.65f,
            new ConfigDescription(
                "Gecikmeli hasar izinin yeni can değerine kayma hızı.",
                new AcceptableValueRange<float>(0.40f, 5.00f)));

        UiScaleMultiplier = config.Bind(
            "04. Gorunum ve Tipografi",
            "UiScaleMultiplier",
            1.0f,
            new ConfigDescription(
                "Tüm can barları için genel boyut çarpanı.",
                new AcceptableValueRange<float>(0.65f, 1.75f)));

        NearScale = config.Bind(
            "04. Gorunum ve Tipografi",
            "NearScale",
            0.96f,
            new ConfigDescription(
                "Eski doğrusal modda (ScaleCurveMode = LegacyLinear) yakın mesafedeki bar ölçeği.",
                new AcceptableValueRange<float>(0.70f, 1.50f)));

        FarScale = config.Bind(
            "04. Gorunum ve Tipografi",
            "FarScale",
            0.68f,
            new ConfigDescription(
                "Eski doğrusal modda (ScaleCurveMode = LegacyLinear) uzak mesafedeki bar ölçeği.",
                new AcceptableValueRange<float>(0.45f, 1.20f)));

        BarOpacity = config.Bind(
            "04. Gorunum ve Tipografi",
            "BarOpacity",
            0.78f,
            new ConfigDescription(
                "Can barı genel saydamlık katsayısı (0.35 = çok şeffaf, 1.00 = opak).",
                new AcceptableValueRange<float>(0.35f, 1.00f)));

        ScaleCurveMode = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "ScaleCurveMode",
            MobScaleCurveMode.Perspective3D,
            "Mesafe ölçekleme eğrisi: Perspective3D (3B bloklarla orantılı gerçek iğne-deliği perspektif — varsayılan) veya LegacyLinear (eski doğrusal ölçek).");

        PerspectiveReferenceDistance = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveReferenceDistance",
            2.6f,
            new ConfigDescription(
                "3B perspektif eğrisinde PerspectiveCloseScale değerine ulaşılan referans mesafe (metre).",
                new AcceptableValueRange<float>(0.6f, 12.0f)));

        PerspectiveSoftOffset = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveSoftOffset",
            1.15f,
            new ConfigDescription(
                "Çok yakın mesafede hiperbolik büyümeyi yumuşatan perspektif taban payı (metre).",
                new AcceptableValueRange<float>(0.20f, 6.0f)));

        PerspectiveExponent = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveExponent",
            0.88f,
            new ConfigDescription(
                "Hiperbolik 3B perspektif düşüş üssü (1.0 = saf 1/d optik düşüş, 0.88 = okunabilirlik dengeli).",
                new AcceptableValueRange<float>(0.35f, 1.35f)));

        PerspectiveCloseScale = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveCloseScale",
            1.08f,
            new ConfigDescription(
                "Referans mesafedeki (2.6m) hedef bar ölçeği.",
                new AcceptableValueRange<float>(0.65f, 1.85f)));

        PerspectiveMaxCloseScale = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveMaxCloseScale",
            1.42f,
            new ConfigDescription(
                "Çok yakın mesafede (1–2m) barın ulaşabileceği üst ölçek sınırı.",
                new AcceptableValueRange<float>(0.85f, 2.20f)));

        PerspectiveFarMinScale = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "PerspectiveFarMinScale",
            0.28f,
            new ConfigDescription(
                "Uzak mesafede barın düşebileceği alt ölçek sınırı.",
                new AcceptableValueRange<float>(0.18f, 0.85f)));

        EnableFovCompensation = config.Bind(
            "05. 3B Perspektif Olcekleme",
            "EnableFovCompensation",
            true,
            "Kamera dikey görüş açısı (FOV) 60° dışına çıktığında bar boyutunu 3B perspektifle orantılı tutar.");

        RefreshCachedOptions();
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<KeyCode> ToggleHotkey { get; }

    public ConfigEntry<bool> HideWhenMenuOpen { get; }

    public ConfigEntry<int> MaxVisibleBars { get; }

    public ConfigEntry<float> MaxDistance { get; }

    public ConfigEntry<float> BossMaxDistance { get; }

    public ConfigEntry<float> AggroShowRadius { get; }

    public ConfigEntry<float> CombatHoldSeconds { get; }

    public ConfigEntry<float> ReticleConeDot { get; }

    public ConfigEntry<bool> AlwaysShowHostilesInRange { get; }

    public ConfigEntry<bool> CheckLineOfSight { get; }

    public ConfigEntry<bool> HideFullHpDomestic { get; }

    public ConfigEntry<bool> ShowDomesticOnAim { get; }

    public ConfigEntry<float> DomesticAimMaxDistance { get; }

    public ConfigEntry<bool> ShowCustomPetNames { get; }

    public ConfigEntry<bool> ShowStarvingDomesticAlert { get; }

    public ConfigEntry<MobLanguageMode> LanguageMode { get; }

    public ConfigEntry<HpTextFormat> HpFormat { get; }

    public ConfigEntry<HpTextPlacement> HpPlacement { get; }

    public ConfigEntry<bool> ShowCreatureName { get; }

    public ConfigEntry<bool> ShowDynamicStateTags { get; }

    public ConfigEntry<bool> ShowComboMultiplier { get; }

    public ConfigEntry<bool> ShowKillBlowLinger { get; }

    public ConfigEntry<bool> ShowPrecisionRulerTicks { get; }

    public ConfigEntry<bool> ShowTacticalTelemetry { get; }

    public ConfigEntry<HitDeltaDisplayMode> HitDeltaMode { get; }

    public ConfigEntry<float> ChipHoldSeconds { get; }

    public ConfigEntry<float> ChipGlideSpeed { get; }

    public ConfigEntry<float> UiScaleMultiplier { get; }

    public ConfigEntry<float> NearScale { get; }

    public ConfigEntry<float> FarScale { get; }

    public ConfigEntry<float> BarOpacity { get; }

    public ConfigEntry<MobScaleCurveMode> ScaleCurveMode { get; }

    public ConfigEntry<float> PerspectiveReferenceDistance { get; }

    public ConfigEntry<float> PerspectiveSoftOffset { get; }

    public ConfigEntry<float> PerspectiveExponent { get; }

    public ConfigEntry<float> PerspectiveCloseScale { get; }

    public ConfigEntry<float> PerspectiveMaxCloseScale { get; }

    public ConfigEntry<float> PerspectiveFarMinScale { get; }

    public ConfigEntry<bool> EnableFovCompensation { get; }

    public MobVisibilityOptions VisibilityOptions => _cachedVisibilityOptions;

    public CachedMobHudSettings HudSettings => _cachedHudSettings;

    public void RefreshCachedOptions()
    {
        float uiScale = Mathf.Clamp(UiScaleMultiplier.Value, 0.65f, 1.75f);
        float near = Mathf.Clamp(NearScale.Value, 0.70f, 1.50f) * uiScale;
        float far = Mathf.Clamp(FarScale.Value, 0.45f, near) * uiScale;
        if (far > near)
        {
            far = near;
        }

        _cachedVisibilityOptions = new MobVisibilityOptions(
            maxDistance: MaxDistance.Value,
            bossMaxDistance: Mathf.Max(MaxDistance.Value, BossMaxDistance.Value),
            aggroShowRadius: AggroShowRadius.Value,
            combatHoldSeconds: CombatHoldSeconds.Value,
            reticleConeDot: ReticleConeDot.Value,
            domesticAimMaxDistance: DomesticAimMaxDistance.Value,
            hideFullHpDomestic: HideFullHpDomestic.Value,
            showDomesticOnAim: ShowDomesticOnAim.Value,
            showWoundedHostiles: true,
            alwaysShowHostilesInRange: AlwaysShowHostilesInRange.Value,
            nearScale: near,
            farScale: far,
            nearScaleDistance: 4.5f,
            fadeStartRatio: 0.68f,
            showStarvingDomesticAlert: ShowStarvingDomesticAlert.Value,
            scaleCurveMode: ScaleCurveMode.Value,
            perspectiveReferenceDistance: PerspectiveReferenceDistance.Value,
            perspectiveSoftOffset: PerspectiveSoftOffset.Value,
            perspectiveExponent: PerspectiveExponent.Value,
            perspectiveCloseScale: PerspectiveCloseScale.Value,
            perspectiveMaxCloseScale: PerspectiveMaxCloseScale.Value,
            perspectiveFarMinScale: PerspectiveFarMinScale.Value,
            enableFovCompensation: EnableFovCompensation.Value,
            uiScaleMultiplier: uiScale);

        _cachedHudSettings = new CachedMobHudSettings(
            enabled: Enabled.Value,
            toggleHotkey: ToggleHotkey.Value,
            hideWhenMenuOpen: HideWhenMenuOpen.Value,
            maxVisibleBars: Mathf.Clamp(MaxVisibleBars.Value, 1, AbsoluteMaxPoolSize),
            checkLineOfSight: CheckLineOfSight.Value,
            showCustomPetNames: ShowCustomPetNames.Value,
            languageMode: LanguageMode.Value,
            hpFormat: HpFormat.Value,
            hpPlacement: HpPlacement.Value,
            showCreatureName: ShowCreatureName.Value,
            showDynamicStateTags: ShowDynamicStateTags.Value,
            showComboMultiplier: ShowComboMultiplier.Value,
            showKillBlowLinger: ShowKillBlowLinger.Value,
            showStarvingDomesticAlert: ShowStarvingDomesticAlert.Value,
            showPrecisionRulerTicks: ShowPrecisionRulerTicks.Value,
            showTacticalTelemetry: ShowTacticalTelemetry.Value,
            hitDeltaMode: HitDeltaMode.Value,
            chipHoldSeconds: ChipHoldSeconds.Value,
            chipGlideSpeed: ChipGlideSpeed.Value,
            barOpacity: Mathf.Clamp(BarOpacity.Value, 0.35f, 1.00f));
    }
}
