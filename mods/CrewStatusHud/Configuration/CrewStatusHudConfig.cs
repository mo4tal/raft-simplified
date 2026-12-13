using BepInEx.Configuration;
using RaftSimplified.CrewStatusHud.Core;
using UnityEngine;

namespace RaftSimplified.CrewStatusHud.Configuration;

/// <summary>
/// Kare içi ConfigEntry sözlük aramasını sıfırlamak için düz önbellekli HUD ayar paketi.
/// </summary>
internal readonly struct CachedCrewHudSettings
{
    public CachedCrewHudSettings(
        bool enabled,
        KeyCode toggleHotkey,
        bool hideWhenMenuOpen,
        bool hideVanillaNameTags,
        bool showLocalPlayerInThirdPerson,
        int maxVisibleBars,
        bool checkLineOfSight,
        bool showPlayerName,
        bool showStatusBadges,
        bool showBreathBar,
        float chipHoldSeconds,
        float chipGlideSpeed,
        float barOpacity,
        float idleOpacityMultiplier,
        bool enableNetworkSync,
        bool showNumericHpOnCloseOrAim)
    {
        Enabled = enabled;
        ToggleHotkey = toggleHotkey;
        HideWhenMenuOpen = hideWhenMenuOpen;
        HideVanillaNameTags = hideVanillaNameTags;
        ShowLocalPlayerInThirdPerson = showLocalPlayerInThirdPerson;
        MaxVisibleBars = maxVisibleBars;
        CheckLineOfSight = checkLineOfSight;
        ShowPlayerName = showPlayerName;
        ShowStatusBadges = showStatusBadges;
        ShowBreathBar = showBreathBar;
        ChipHoldSeconds = chipHoldSeconds;
        ChipGlideSpeed = chipGlideSpeed;
        BarOpacity = barOpacity;
        IdleOpacityMultiplier = idleOpacityMultiplier;
        EnableNetworkSync = enableNetworkSync;
        ShowNumericHpOnCloseOrAim = showNumericHpOnCloseOrAim;
    }

    public bool Enabled { get; }
    public KeyCode ToggleHotkey { get; }
    public bool HideWhenMenuOpen { get; }
    public bool HideVanillaNameTags { get; }
    public bool ShowLocalPlayerInThirdPerson { get; }
    public int MaxVisibleBars { get; }
    public bool CheckLineOfSight { get; }
    public bool ShowPlayerName { get; }
    public bool ShowStatusBadges { get; }
    public bool ShowBreathBar { get; }
    public float ChipHoldSeconds { get; }
    public float ChipGlideSpeed { get; }
    public float BarOpacity { get; }
    public float IdleOpacityMultiplier { get; }
    public bool EnableNetworkSync { get; }
    public bool ShowNumericHpOnCloseOrAim { get; }
}

/// <summary>
/// <c>com.mo4tal.raft.crew-status-hud.cfg</c> yapılandırma sarmalayıcısı.
/// </summary>
internal sealed class CrewStatusHudConfig
{
    public const int AbsoluteMaxPoolSize = CrewWidgetSlotPool.DefaultPoolSize;

    private CrewVisibilityOptions _cachedVisibilityOptions;
    private CachedCrewHudSettings _cachedHudSettings;

    public CrewStatusHudConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "01. Genel",
            "Enabled",
            true,
            "Co-op ekip arkadaşları baş üstü durum barı sistemini etkinleştirir.");

        ToggleHotkey = config.Bind(
            "01. Genel",
            "ToggleHotkey",
            KeyCode.F11,
            "Oyun içinde ekip durum barlarını anlık gizleme/gösterme kısayolu (devre dışı bırakmak için None seçin).");

        HideWhenMenuOpen = config.Bind(
            "01. Genel",
            "HideWhenMenuOpen",
            true,
            "Envanter, harita modalı, duraklatma menüsü veya ara sahne açıkken barları otomatik gizler.");

        HideVanillaNameTags = config.Bind(
            "01. Genel",
            "HideVanillaNameTags",
            true,
            "Mod aktifken uzak oyunculardaki bulanık 3B vanilla isim etiketini gizler; mod veya F11 kapatıldığında geri yükler.");

        ShowLocalPlayerInThirdPerson = config.Bind(
            "01. Genel",
            "ShowLocalPlayerInThirdPerson",
            true,
            "Üçüncü şahıs kamera aktifken yerel oyuncunun baş üstünde de durum barını gösterir (birinci şahısta çizilmez).");

        MaxVisibleBars = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "MaxVisibleBars",
            AbsoluteMaxPoolSize,
            new ConfigDescription(
                "Aynı anda ekranda gösterilecek maksimum co-op oyuncu barı sayısı (sabit havuz sınırı).",
                new AcceptableValueRange<int>(1, AbsoluteMaxPoolSize)));

        MaxDistance = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "MaxDistance",
            CrewStatusVisibilityEvaluator.DefaultMaxDistance,
            new ConfigDescription(
                "Hayattaki co-op oyuncuları için maksimum görünürlük mesafesi (metre).",
                new AcceptableValueRange<float>(10f, 120f)));

        BarMaxDistance = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "BarMaxDistance",
            CrewStatusVisibilityEvaluator.DefaultBarMaxDistance,
            new ConfigDescription(
                "Hayattaki oyuncuların can/açlık/susuzluk barlarının tamamen kaybolduğu mesafe (metre; isim etiketi MaxDistance'a kadar kalır).",
                new AcceptableValueRange<float>(8f, 100f)));

        DownedMaxDistance = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "DownedMaxDistance",
            CrewStatusVisibilityEvaluator.DefaultDownedMaxDistance,
            new ConfigDescription(
                "Baygın (IsDead) ekip arkadaşları için kurtarma modu görünürlük menzili (metre).",
                new AcceptableValueRange<float>(30f, 250f)));

        ShowDownedThroughWalls = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "ShowDownedThroughWalls",
            true,
            "Baygın ekip arkadaşlarını duvar ve ada engellerinin arkasından kırmızı-kehribar kurtarma modunda gösterir.");

        CheckLineOfSight = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "CheckLineOfSight",
            true,
            "Hayattaki oyuncular için ada/duvar arkasında görüş hattı yumuşatması uygular.");

        ReticleConeDot = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "ReticleConeDot",
            0.985f,
            new ConfigDescription(
                "Ekran ortasındaki nişangâh konisi eşiği (cos açı).",
                new AcceptableValueRange<float>(0.90f, 0.999f)));

        AutoCompactWhenHealthy = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "AutoCompactWhenHealthy",
            true,
            "Tüm statlar > %92 iken ve oyuncu nişangâh üstünde değilken alt açlık/susuzluk barlarını zarifçe yumuşatır.");

        HealthyThreshold = config.Bind(
            "02. Gorunurluk ve Mesafe",
            "HealthyThreshold",
            0.92f,
            new ConfigDescription(
                "Alt barların yumuşama eşiği (0.92 = %92).",
                new AcceptableValueRange<float>(0.70f, 0.99f)));

        ShowPlayerName = config.Bind(
            "03. Gorunum ve Tipografi",
            "ShowPlayerName",
            true,
            "Durum barının üst satırında keskin SDF oyuncu adını gösterir.");

        ShowStatusBadges = config.Bind(
            "03. Gorunum ve Tipografi",
            "ShowStatusBadges",
            true,
            "BAYGIN, Taşınıyor, Uyuyor, Nefes ve Zırh % bağlamsal durum rozetlerini gösterir.");

        ShowBreathBar = config.Bind(
            "03. Gorunum ve Tipografi",
            "ShowBreathBar",
            true,
            "Su altı veya oksijen < %98 iken altta ince okyanus-camgöbeği nefes barı gösterir.");

        ShowNumericHpOnCloseOrAim = config.Bind(
            "03. Gorunum ve Tipografi",
            "ShowNumericHpOnCloseOrAim",
            true,
            "Yakın mesafede veya nişangâh odağındayken barın altında sayısal can/kalkan (85 / 100 veya 85+15) ve mesafe (2.5 m) mikro satırını gösterir.");

        ChipHoldSeconds = config.Bind(
            "03. Gorunum ve Tipografi",
            "ChipHoldSeconds",
            0.22f,
            new ConfigDescription(
                "RPG gecikmeli fildişi hasar izinin kaymadan önce bekleme süresi (saniye).",
                new AcceptableValueRange<float>(0.05f, 0.80f)));

        ChipGlideSpeed = config.Bind(
            "03. Gorunum ve Tipografi",
            "ChipGlideSpeed",
            1.65f,
            new ConfigDescription(
                "Gecikmeli fildişi hasar izinin kayma hızı.",
                new AcceptableValueRange<float>(0.40f, 5.00f)));

        ScaleCurveMode = config.Bind(
            "03. Gorunum ve Tipografi",
            "ScaleCurveMode",
            CrewScaleCurveMode.Perspective3D,
            "Mesafe ölçekleme eğrisi: Perspective3D (v1.3.0 gerçek 3B blok benzeri perspektif + FOV telafisi) veya LegacyCurve (eski NearScale/FarScale).");

        PerspectiveReferenceDistance = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveReferenceDistance",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveReferenceDistance,
            new ConfigDescription(
                "3B perspektif eğrisinde PerspectiveCloseScale değerinin tam olarak üretildiği referans mesafe (metre).",
                new AcceptableValueRange<float>(1.0f, 8.0f)));

        PerspectiveSoftOffset = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveSoftOffset",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveSoftOffset,
            new ConfigDescription(
                "Çok yakın mesafede (1 m altı) ölçeğin aşırı patlamasını yumuşatan hiperbolik perspektif tamponu (metre).",
                new AcceptableValueRange<float>(0.25f, 4.0f)));

        PerspectiveExponent = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveExponent",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveExponent,
            new ConfigDescription(
                "3B perspektif küçülme üssü (1.0 tam pinhole projeksiyon, 0.86 doğal blok hissi).",
                new AcceptableValueRange<float>(0.40f, 1.40f)));

        PerspectiveCloseScale = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveCloseScale",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveCloseScale,
            new ConfigDescription(
                "Referans mesafedeki (2.5 m) taban 3B perspektif ölçeği (~152 px bar genişliği).",
                new AcceptableValueRange<float>(0.80f, 2.20f)));

        PerspectiveMaxCloseScale = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveMaxCloseScale",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveMaxCloseScale,
            new ConfigDescription(
                "Çok yakın mesafede (~1.2 m) izin verilen tavan 3B perspektif ölçeği (~189 px bar genişliği).",
                new AcceptableValueRange<float>(1.00f, 2.60f)));

        PerspectiveFarMinScale = config.Bind(
            "03. Gorunum ve Tipografi",
            "PerspectiveFarMinScale",
            CrewStatusVisibilityEvaluator.DefaultPerspectiveFarMinScale,
            new ConfigDescription(
                "Uzak mesafede barın küçülebileceği taban 3B perspektif ölçeği (~40 px).",
                new AcceptableValueRange<float>(0.20f, 0.90f)));

        EnableFovCompensation = config.Bind(
            "03. Gorunum ve Tipografi",
            "EnableFovCompensation",
            true,
            "Kamera dikey görüş açısına (FOV, referans 60 derece) göre bar ölçeğini 3B dünya nesneleriyle orantılı tutar.");

        UiScaleMultiplier = config.Bind(
            "03. Gorunum ve Tipografi",
            "UiScaleMultiplier",
            1.0f,
            new ConfigDescription(
                "Tüm ekip durum barları için genel boyut çarpanı.",
                new AcceptableValueRange<float>(0.65f, 1.75f)));

        NearScale = config.Bind(
            "03. Gorunum ve Tipografi",
            "NearScale",
            CrewStatusVisibilityEvaluator.DefaultNearScale,
            new ConfigDescription(
                "Yalnızca LegacyCurve modunda kullanılan yakın mesafe bar ölçeği.",
                new AcceptableValueRange<float>(0.70f, 1.50f)));

        FarScale = config.Bind(
            "03. Gorunum ve Tipografi",
            "FarScale",
            CrewStatusVisibilityEvaluator.DefaultFarScale,
            new ConfigDescription(
                "Yalnızca LegacyCurve modunda kullanılan uzak mesafe bar ölçeği.",
                new AcceptableValueRange<float>(0.30f, 1.20f)));

        BarOpacity = config.Bind(
            "03. Gorunum ve Tipografi",
            "BarOpacity",
            CrewStatusVisibilityEvaluator.DefaultBarOpacity,
            new ConfigDescription(
                "Odaklanmış veya hasarlı durumdaki bar saydamlık tavanı (0.20 = çok şeffaf, 1.00 = opak).",
                new AcceptableValueRange<float>(0.20f, 1.00f)));

        IdleOpacityMultiplier = config.Bind(
            "03. Gorunum ve Tipografi",
            "IdleOpacityMultiplier",
            CrewStatusVisibilityEvaluator.DefaultIdleOpacityMultiplier,
            new ConfigDescription(
                "Sağlıklı ve nişangâh dışındaki arkadaşlarda BarOpacity üzerine uygulanan sakin yumuşaklık çarpanı.",
                new AcceptableValueRange<float>(0.25f, 1.00f)));

        EnableNetworkSync = config.Bind(
            "04. Ag Senkronizasyonu",
            "EnableNetworkSync",
            true,
            "Co-op oturumlarında [RSC|1|...] protokolü ile canlı açlık, susuzluk, nefes, bonus ve zırh bilgisini paylaşır.");

        RefreshCachedOptions();
    }

    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<KeyCode> ToggleHotkey { get; }
    public ConfigEntry<bool> HideWhenMenuOpen { get; }
    public ConfigEntry<bool> HideVanillaNameTags { get; }
    public ConfigEntry<bool> ShowLocalPlayerInThirdPerson { get; }
    public ConfigEntry<int> MaxVisibleBars { get; }
    public ConfigEntry<float> MaxDistance { get; }
    public ConfigEntry<float> BarMaxDistance { get; }
    public ConfigEntry<float> DownedMaxDistance { get; }
    public ConfigEntry<bool> ShowDownedThroughWalls { get; }
    public ConfigEntry<bool> CheckLineOfSight { get; }
    public ConfigEntry<float> ReticleConeDot { get; }
    public ConfigEntry<bool> AutoCompactWhenHealthy { get; }
    public ConfigEntry<float> HealthyThreshold { get; }
    public ConfigEntry<bool> ShowPlayerName { get; }
    public ConfigEntry<bool> ShowStatusBadges { get; }
    public ConfigEntry<bool> ShowBreathBar { get; }
    public ConfigEntry<bool> ShowNumericHpOnCloseOrAim { get; }
    public ConfigEntry<float> ChipHoldSeconds { get; }
    public ConfigEntry<float> ChipGlideSpeed { get; }
    public ConfigEntry<CrewScaleCurveMode> ScaleCurveMode { get; }
    public ConfigEntry<float> PerspectiveReferenceDistance { get; }
    public ConfigEntry<float> PerspectiveSoftOffset { get; }
    public ConfigEntry<float> PerspectiveExponent { get; }
    public ConfigEntry<float> PerspectiveCloseScale { get; }
    public ConfigEntry<float> PerspectiveMaxCloseScale { get; }
    public ConfigEntry<float> PerspectiveFarMinScale { get; }
    public ConfigEntry<bool> EnableFovCompensation { get; }
    public ConfigEntry<float> UiScaleMultiplier { get; }
    public ConfigEntry<float> NearScale { get; }
    public ConfigEntry<float> FarScale { get; }
    public ConfigEntry<float> BarOpacity { get; }
    public ConfigEntry<float> IdleOpacityMultiplier { get; }
    public ConfigEntry<bool> EnableNetworkSync { get; }

    public CrewVisibilityOptions VisibilityOptions => _cachedVisibilityOptions;
    public CachedCrewHudSettings HudSettings => _cachedHudSettings;

    public void RefreshCachedOptions()
    {
        float uiScale = Mathf.Clamp(UiScaleMultiplier.Value, 0.65f, 1.75f);
        float near = Mathf.Clamp(NearScale.Value, 0.70f, 1.50f);
        float far = Mathf.Clamp(FarScale.Value, 0.30f, 1.20f);
        if (far > near)
        {
            far = near;
        }

        float perspMax = Mathf.Clamp(PerspectiveMaxCloseScale.Value, 1.00f, 2.60f);
        float perspMin = Mathf.Clamp(PerspectiveFarMinScale.Value, 0.20f, perspMax);

        float maxDist = Mathf.Clamp(MaxDistance.Value, 10f, 120f);
        float barMaxDist = Mathf.Clamp(BarMaxDistance.Value, 8f, maxDist);
        float downedMaxDist = Mathf.Max(maxDist, Mathf.Clamp(DownedMaxDistance.Value, 30f, 250f));

        _cachedVisibilityOptions = new CrewVisibilityOptions(
            maxDistance: maxDist,
            downedMaxDistance: downedMaxDist,
            showDownedThroughWalls: ShowDownedThroughWalls.Value,
            reticleConeDot: ReticleConeDot.Value,
            autoCompactWhenHealthy: AutoCompactWhenHealthy.Value,
            healthyThreshold: HealthyThreshold.Value,
            showLocalPlayerInThirdPerson: ShowLocalPlayerInThirdPerson.Value,
            nearScale: near,
            farScale: far,
            nearScaleDistance: CrewStatusVisibilityEvaluator.DefaultNearScaleDistance,
            fadeStartRatio: CrewStatusVisibilityEvaluator.DefaultFadeStartRatio,
            barMaxDistance: barMaxDist,
            scaleCurveMode: ScaleCurveMode.Value,
            perspectiveReferenceDistance: PerspectiveReferenceDistance.Value,
            perspectiveSoftOffset: PerspectiveSoftOffset.Value,
            perspectiveExponent: PerspectiveExponent.Value,
            perspectiveCloseScale: PerspectiveCloseScale.Value,
            perspectiveMaxCloseScale: perspMax,
            perspectiveFarMinScale: perspMin,
            enableFovCompensation: EnableFovCompensation.Value,
            uiScaleMultiplier: uiScale);

        _cachedHudSettings = new CachedCrewHudSettings(
            enabled: Enabled.Value,
            toggleHotkey: ToggleHotkey.Value,
            hideWhenMenuOpen: HideWhenMenuOpen.Value,
            hideVanillaNameTags: HideVanillaNameTags.Value,
            showLocalPlayerInThirdPerson: ShowLocalPlayerInThirdPerson.Value,
            maxVisibleBars: Mathf.Clamp(MaxVisibleBars.Value, 1, AbsoluteMaxPoolSize),
            checkLineOfSight: CheckLineOfSight.Value,
            showPlayerName: ShowPlayerName.Value,
            showStatusBadges: ShowStatusBadges.Value,
            showBreathBar: ShowBreathBar.Value,
            chipHoldSeconds: ChipHoldSeconds.Value,
            chipGlideSpeed: ChipGlideSpeed.Value,
            barOpacity: Mathf.Clamp(BarOpacity.Value, 0.20f, 1.00f),
            idleOpacityMultiplier: Mathf.Clamp(IdleOpacityMultiplier.Value, 0.25f, 1.00f),
            enableNetworkSync: EnableNetworkSync.Value,
            showNumericHpOnCloseOrAim: ShowNumericHpOnCloseOrAim.Value);
    }
}
