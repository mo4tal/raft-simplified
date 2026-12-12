using BepInEx.Configuration;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Configuration;

internal enum MinimapAnchorCorner
{
    TopLeft = 0,
    BottomLeft = 1,
    BottomRight = 2,
}

internal readonly struct CachedSeaChartSettings
{
    public CachedSeaChartSettings(
        bool enabled,
        KeyCode toggleMapKey,
        KeyCode minimapCycleKey,
        bool requireResearchAndCraft,
        bool shareCraftWithCrew,
        MinimapAnchorCorner minimapAnchor,
        MinimapDisplayMode minimapMode,
        float minimapSize,
        float minimapOpacity,
        float semi3DPitchDegrees,
        int renderRefreshHz,
        bool rotateWithHeading,
        int maxPins,
        bool enableSemi3DRelief,
        bool enableWaterRender,
        bool enableDetailModels,
        bool enableOceanGridAndFov,
        bool enableWindAndDriftArrows,
        bool enableTelemetryPill)
    {
        Enabled = enabled;
        ToggleMapKey = toggleMapKey;
        MinimapCycleKey = minimapCycleKey;
        RequireResearchAndCraft = requireResearchAndCraft;
        ShareCraftWithCrew = shareCraftWithCrew;
        MinimapAnchor = minimapAnchor;
        MinimapMode = minimapMode;
        MinimapSize = minimapSize;
        MinimapOpacity = minimapOpacity;
        Semi3DPitchDegrees = semi3DPitchDegrees;
        RenderRefreshHz = renderRefreshHz;
        RotateWithHeading = rotateWithHeading;
        MaxPins = maxPins;
        EnableSemi3DRelief = enableSemi3DRelief;
        EnableWaterRender = enableWaterRender;
        EnableDetailModels = enableDetailModels;
        EnableOceanGridAndFov = enableOceanGridAndFov;
        EnableWindAndDriftArrows = enableWindAndDriftArrows;
        EnableTelemetryPill = enableTelemetryPill;
    }

    public bool Enabled { get; }
    public KeyCode ToggleMapKey { get; }
    public KeyCode MinimapCycleKey { get; }
    public bool RequireResearchAndCraft { get; }
    public bool ShareCraftWithCrew { get; }
    public MinimapAnchorCorner MinimapAnchor { get; }
    public MinimapDisplayMode MinimapMode { get; }
    public float MinimapSize { get; }
    public float MinimapOpacity { get; }
    public float Semi3DPitchDegrees { get; }
    public int RenderRefreshHz { get; }
    public bool RotateWithHeading { get; }
    public int MaxPins { get; }
    public bool EnableSemi3DRelief { get; }
    public bool EnableWaterRender { get; }
    public bool EnableDetailModels { get; }
    public bool EnableOceanGridAndFov { get; }
    public bool EnableWindAndDriftArrows { get; }
    public bool EnableTelemetryPill { get; }
}

internal sealed class SeaChartConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<KeyCode> ToggleMapKey { get; }
    public ConfigEntry<KeyCode> MinimapCycleKey { get; }
    public ConfigEntry<bool> RequireResearchAndCraft { get; }
    public ConfigEntry<bool> ShareCraftWithCrew { get; }
    public ConfigEntry<MinimapAnchorCorner> MinimapAnchor { get; }
    public ConfigEntry<MinimapDisplayMode> MinimapDisplayModeEntry { get; }
    public ConfigEntry<float> MinimapSize { get; }
    public ConfigEntry<float> MinimapOpacity { get; }
    public ConfigEntry<float> Semi3DPitchDegrees { get; }
    public ConfigEntry<int> RenderRefreshHz { get; }
    public ConfigEntry<bool> RotateWithHeading { get; }
    public ConfigEntry<int> MaxPins { get; }
    public ConfigEntry<bool> EnableSemi3DRelief { get; }
    public ConfigEntry<bool> EnableWaterRender { get; }
    public ConfigEntry<bool> EnableDetailModels { get; }
    public ConfigEntry<bool> EnableOceanGridAndFov { get; }
    public ConfigEntry<bool> EnableWindAndDriftArrows { get; }
    public ConfigEntry<bool> EnableTelemetryPill { get; }

    public CachedSeaChartSettings Cached { get; private set; }

    public SeaChartConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "01. Genel",
            "Enabled",
            true,
            "SeaChart (Yarı-3D Mini Harita + Tam Ekran Deniz Haritası) modunu etkinleştirir.");

        ToggleMapKey = config.Bind(
            "01. Genel",
            "ToggleMapKey",
            KeyCode.M,
            "Tam ekran etkileşimli Deniz Haritasını açıp kapatma tuşu (varsayılan M).");

        MinimapCycleKey = config.Bind(
            "01. Genel",
            "MinimapCycleKey",
            KeyCode.F10,
            "HUD Minimap menzil modları (Yakın 90m -> Orta 200m -> Geniş 420m -> Gizli) arasında geçiş tuşu (varsayılan F10).");

        RequireResearchAndCraft = config.Bind(
            "02. Ilerleme ve Uretim",
            "RequireResearchAndCraft",
            true,
            "true (önerilen): Harita ve minimap Araştırma Masasında öğrenilip (VineGoo + CopperIngot + Feather + Rope) üretildikten sonra açılır. Yaratıcı (Creative) modda otomatik açıktır.");

        ShareCraftWithCrew = config.Bind(
            "02. Ilerleme ve Uretim",
            "ShareCraftWithCrew",
            true,
            "true ise ekip arkadaşlarından biri Deniz Haritasını ürettiğinde diğer oyuncular da co-op oturumunda harita erişimi kazanır.");

        MinimapAnchor = config.Bind(
            "03. Minimap Gorunumu",
            "MinimapAnchor",
            MinimapAnchorCorner.TopLeft,
            "HUD Minimap ekran köşesi (TopLeft sol üst önerilir; sol alttaki hayati stat barları ve sağ üst bildirimlerle çakışmaz).");

        MinimapDisplayModeEntry = config.Bind(
            "03. Minimap Gorunumu",
            "MinimapDisplayMode",
            MinimapDisplayMode.Strategic,
            "Küçük HUD minimap varsayılan görünüm kipi: Strategic (Stratejik 2.5D harita, varsayılan) veya Semi3D (Dinamik Yarı-3D otopilot kabartma). [M] Deniz Haritası ekranından anında değiştirilebilir.");

        MinimapSize = config.Bind(
            "03. Minimap Gorunumu",
            "MinimapSize",
            196f,
            new ConfigDescription(
                "1920x1080 referans çözünürlükte minimap boyutu (piksel).",
                new AcceptableValueRange<float>(140f, 300f)));

        MinimapOpacity = config.Bind(
            "03. Minimap Gorunumu",
            "MinimapOpacity",
            0.90f,
            new ConfigDescription(
                "HUD Minimap saydamlık düzeyi.",
                new AcceptableValueRange<float>(0.45f, 1.0f)));

        Semi3DPitchDegrees = config.Bind(
            "03. Minimap Gorunumu",
            "Semi3DPitchDegrees",
            52f,
            new ConfigDescription(
                "Yarı-3D izometrik kabartma kamerası eğim açısı (35° = güçlü perspektif, 88° = kuş bakışı).",
                new AcceptableValueRange<float>(35f, 88f)));

        RenderRefreshHz = config.Bind(
            "03. Minimap Gorunumu",
            "RenderRefreshHz",
            15,
            new ConfigDescription(
                "Yarı-3D kabartma kamerasının saniyedeki yenileme sayısı (düşük değer = ultra yüksek FPS).",
                new AcceptableValueRange<int>(6, 30)));

        RotateWithHeading = config.Bind(
            "03. Minimap Gorunumu",
            "RotateWithHeading",
            true,
            "true ise minimap oyuncunun baktığı yöne döner; false ise Kuzey her zaman yukarıda kalır.");

        MaxPins = config.Bind(
            "04. Pin ve Isaretler",
            "MaxPins",
            12,
            new ConfigDescription(
                "Aynı anda haritada tutulabilecek maksimum kalıcı işaret sayısı.",
                new AcceptableValueRange<int>(1, 16)));

        EnableSemi3DRelief = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableSemi3DRelief",
            true,
            "true: Canlı yarı-3D izometrik kamera kabartmasını açar. false: Camera.Render() tamamen atlanır ve hafif 2.5D güverte/deniz minimapine geçilir.");

        EnableWaterRender = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableWaterRender",
            true,
            "true: Yarı-3D kabartmada deniz seviyesi dalgalı 3D su yüzeyini çizer.");

        EnableDetailModels = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableDetailModels",
            true,
            "true: Yarı-3D kamerada ağaç, enkaz, etkileşimli nesne ve canlı modellerini dahil eder.");

        EnableOceanGridAndFov = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableOceanGridAndFov",
            true,
            "true: Minimap üzerinde akan kartografik deniz ızgarasını ve oyuncu bakış konisini gösterir.");

        EnableWindAndDriftArrows = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableWindAndDriftArrows",
            true,
            "true: Minimap üzerinde rüzgar yönü ve sal sürüklenme vektör oklarını gösterir.");

        EnableTelemetryPill = config.Bind(
            "05. Gorunum Katmanlari",
            "EnableTelemetryPill",
            true,
            "true: Minimap altındaki saat/hız/çapa/alıcı telemetri şeridini gösterir.");

        RefreshCache();
    }

    public void RefreshCache()
    {
        Cached = new CachedSeaChartSettings(
            enabled: Enabled.Value,
            toggleMapKey: ToggleMapKey.Value,
            minimapCycleKey: MinimapCycleKey.Value,
            requireResearchAndCraft: RequireResearchAndCraft.Value,
            shareCraftWithCrew: ShareCraftWithCrew.Value,
            minimapAnchor: MinimapAnchor.Value,
            minimapMode: MinimapDisplayModeEntry.Value,
            minimapSize: Mathf.Clamp(MinimapSize.Value, 140f, 300f),
            minimapOpacity: Mathf.Clamp(MinimapOpacity.Value, 0.45f, 1.0f),
            semi3DPitchDegrees: Mathf.Clamp(Semi3DPitchDegrees.Value, 35f, 88f),
            renderRefreshHz: Mathf.Clamp(RenderRefreshHz.Value, 6, 30),
            rotateWithHeading: RotateWithHeading.Value,
            maxPins: Mathf.Clamp(MaxPins.Value, 1, 16),
            enableSemi3DRelief: EnableSemi3DRelief.Value,
            enableWaterRender: EnableWaterRender.Value,
            enableDetailModels: EnableDetailModels.Value,
            enableOceanGridAndFov: EnableOceanGridAndFov.Value,
            enableWindAndDriftArrows: EnableWindAndDriftArrows.Value,
            enableTelemetryPill: EnableTelemetryPill.Value);
    }
}
