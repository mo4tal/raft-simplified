using System;
using BepInEx.Configuration;
using RaftSimplified.HarvestEverything.Core;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Configuration;

/// <summary>
/// HarvestEverything BepInEx yapılandırma bağlayıcısı.
/// Sıcak yolda (hot path) sıfır tahsis için güvenlik, denge ve arayüz seçeneklerini önbelleğe alır.
/// </summary>
public sealed class HarvestEverythingConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<bool> DefaultHarvestModeActive { get; }
    public ConfigEntry<KeyCode> ToggleSafetyModeKey { get; }
    public ConfigEntry<KeyCode> RequireModifierKey { get; }

    public ConfigEntry<bool> ProtectStoryObjects { get; }
    public ConfigEntry<bool> AllowLargeStructures { get; }
    public ConfigEntry<bool> EnableSmartLandmarkPropFallback { get; }
    public ConfigEntry<string> CustomExcludedKeywords { get; }
    public ConfigEntry<string> CustomIncludedWoodKeywords { get; }
    public ConfigEntry<string> CustomIncludedStoneKeywords { get; }
    public ConfigEntry<string> CustomIncludedMetalKeywords { get; }

    public ConfigEntry<ToolCompatibilityMode> ToolMode { get; }
    public ConfigEntry<float> HarvestRange { get; }
    public ConfigEntry<bool> ConsumeToolDurability { get; }
    public ConfigEntry<bool> AllowHookCloseScrapeAboveWater { get; }
    public ConfigEntry<bool> EnableToolTierScaling { get; }
    public ConfigEntry<int> MinHits { get; }
    public ConfigEntry<int> MaxHits { get; }
    public ConfigEntry<float> HitCountMultiplier { get; }
    public ConfigEntry<float> YieldMultiplier { get; }

    public ConfigEntry<bool> ShowCrosshairIndicator { get; }
    public ConfigEntry<bool> ShowVanillaAimIcon { get; }
    public ConfigEntry<bool> ShowYieldPreviewOnHud { get; }
    public ConfigEntry<HarvestLanguageMode> HudLanguage { get; }
    public ConfigEntry<bool> EnableHitPulseAndShrink { get; }

    public ConfigEntry<bool> SyncPropBreakInMultiplayer { get; }

    public HarvestSafetyOptions CachedSafetyOptions { get; private set; } = new();
    public HarvestBalanceOptions CachedBalanceOptions { get; private set; } = new();
    public bool CachedEnabled { get; private set; } = true;
    public bool CachedDefaultHarvestModeActive { get; private set; } = true;
    public KeyCode CachedToggleSafetyModeKey { get; private set; } = KeyCode.F9;
    public KeyCode CachedRequireModifierKey { get; private set; } = KeyCode.None;
    public float CachedHarvestRange { get; private set; } = 4.75f;
    public bool CachedConsumeToolDurability { get; private set; } = true;
    public bool CachedAllowLargeStructures { get; private set; }
    public bool CachedEnableSmartLandmarkPropFallback { get; private set; } = true;
    public bool CachedAllowHookCloseScrapeAboveWater { get; private set; } = true;
    public bool CachedEnableToolTierScaling { get; private set; } = true;
    public bool CachedShowCrosshairIndicator { get; private set; } = true;
    public bool CachedShowVanillaAimIcon { get; private set; } = true;
    public bool CachedShowYieldPreviewOnHud { get; private set; } = true;
    public HarvestLanguageMode CachedHudLanguage { get; private set; } = HarvestLanguageMode.GameLocalized;
    public bool CachedEnableHitPulseAndShrink { get; private set; } = true;
    public bool CachedSyncPropBreakInMultiplayer { get; private set; } = true;

    public HarvestEverythingConfig(ConfigFile config)
    {
        if (config == null)
        {
            throw new ArgumentNullException(nameof(config));
        }

        Enabled = config.Bind(
            "01. Genel",
            "Enabled",
            true,
            "HarvestEverything modunu etkinleştirir.");

        DefaultHarvestModeActive = config.Bind(
            "01. Genel",
            "DefaultHarvestModeActive",
            true,
            "Dünyaya girildiğinde çevre hasadı kipinin varsayılan olarak açık başlamasını sağlar.");

        ToggleSafetyModeKey = config.Bind(
            "01. Genel",
            "ToggleSafetyModeKey",
            KeyCode.F9,
            "Çevre hasadını oyun içinde anlık açıp kapatan güvenlik tuşu (F7=Pusula, F8=Varil Rehberi ile çakışmaz).");

        RequireModifierKey = config.Bind(
            "01. Genel",
            "RequireModifierKey",
            KeyCode.None,
            "İsteğe bağlı basılı tutma tuşu (örn. LeftAlt). None ise ek tuşa basılı tutmadan çalışır.");

        ProtectStoryObjects = config.Bind(
            "02. Guvenlik",
            "ProtectStoryObjects",
            true,
            "Hikaye adalarındaki görev, mavi kopya (Blueprint), not defteri, bulmaca, terminal, asansör ve NPC nesnelerini korur.");

        AllowLargeStructures = config.Bind(
            "02. Guvenlik",
            "AllowLargeStructures",
            false,
            "Büyük kulübe, iskele ve enkaz yapılarının kırılmasına izin verir (Terrain ve ana ada yürüyüş zemini her zaman korunur).");

        EnableSmartLandmarkPropFallback = config.Bind(
            "02. Guvenlik",
            "EnableSmartLandmarkPropFallback",
            true,
            "Tüm 10 güvenlik filtresini geçen ada (Landmark) içi kompakt, jenerik isimli dekoratif nesnelerin (<=7m, <=36m³) katman/PhysicMaterial ipuçlarıyla hasat edilmesini sağlar.");

        CustomExcludedKeywords = config.Bind(
            "02. Guvenlik",
            "CustomExcludedKeywords",
            string.Empty,
            "Virgülle ayrılmış, hiçbir zaman kırılmamasını istediğiniz ek nesne adı parçaları.");

        CustomIncludedWoodKeywords = config.Bind(
            "02. Guvenlik",
            "CustomIncludedWoodKeywords",
            string.Empty,
            "Virgülle ayrılmış, ahşap olarak sınıflandırılacak ek nesne adı parçaları.");

        CustomIncludedStoneKeywords = config.Bind(
            "02. Guvenlik",
            "CustomIncludedStoneKeywords",
            string.Empty,
            "Virgülle ayrılmış, kaya/taş olarak sınıflandırılacak ek nesne adı parçaları.");

        CustomIncludedMetalKeywords = config.Bind(
            "02. Guvenlik",
            "CustomIncludedMetalKeywords",
            string.Empty,
            "Virgülle ayrılmış, metal/hurda olarak sınıflandırılacak ek nesne adı parçaları.");

        ToolMode = config.Bind(
            "03. Aletler ve Denge",
            "ToolMode",
            ToolCompatibilityMode.AllHarvestTools,
            "AllHarvestTools: Balta, Pala, Kürek, Kanca ve Makas; AxeOnly: Yalnızca Balta; MaterialMatchedTools: Malzemeye uygun alet.");

        HarvestRange = config.Bind(
            "03. Aletler ve Denge",
            "HarvestRange",
            4.75f,
            new ConfigDescription(
                "Çevre nesnesi hasat erişim mesafesi (metre).",
                new AcceptableValueRange<float>(2.0f, 8.0f)));

        ConsumeToolDurability = config.Bind(
            "03. Aletler ve Denge",
            "ConsumeToolDurability",
            true,
            "Çevre nesnelerine vurulduğunda eldeki aletin dayanıklılığı (durability) azalsın mı?");

        AllowHookCloseScrapeAboveWater = config.Bind(
            "03. Aletler ve Denge",
            "AllowHookCloseScrapeAboveWater",
            true,
            "Kanca ile su üstünde yakın mesafedeki (<=3.35m) hasat edilebilir enkaz, kasa, metal ve mercanların kazınmasına izin verir (denize kanca atmayı engellemez).");

        EnableToolTierScaling = config.Bind(
            "03. Aletler ve Denge",
            "EnableToolTierScaling",
            true,
            "Alet seviyesine göre vuruş gücü ve kanca hızını ölçekler (Taş/Plastik=1x, Metal/Hurda uygun malzemede +1 verimlilik, Titanyum=2x).");

        MinHits = config.Bind(
            "03. Aletler ve Denge",
            "MinHits",
            2,
            new ConfigDescription(
                "En küçük nesneyi kırmak için gereken asgari vuruş sayısı.",
                new AcceptableValueRange<int>(1, 10)));

        MaxHits = config.Bind(
            "03. Aletler ve Denge",
            "MaxHits",
            8,
            new ConfigDescription(
                "En büyük nesneyi kırmak için gereken azami vuruş sayısı.",
                new AcceptableValueRange<int>(2, 16)));

        HitCountMultiplier = config.Bind(
            "03. Aletler ve Denge",
            "HitCountMultiplier",
            1.0f,
            new ConfigDescription(
                "Boyut tabanlı vuruş sayısı çarpanı.",
                new AcceptableValueRange<float>(0.25f, 3.0f)));

        YieldMultiplier = config.Bind(
            "03. Aletler ve Denge",
            "YieldMultiplier",
            1.0f,
            new ConfigDescription(
                "Elde edilen kaynak miktarı çarpanı.",
                new AcceptableValueRange<float>(0.1f, 5.0f)));

        ShowCrosshairIndicator = config.Bind(
            "04. Arayuz ve Geri Bildirim",
            "ShowCrosshairIndicator",
            true,
            "Hasat aleti tutarken nişangah altında nesne türü, bölünmüş dayanıklılık çubuğu ve kalan vuruş göstergesini gösterir.");

        ShowVanillaAimIcon = config.Bind(
            "04. Arayuz ve Geri Bildirim",
            "ShowVanillaAimIcon",
            true,
            "Hasat edilebilir çevre nesnesine bakarken Raft'ın doğal alet nişangah simgesini gösterir.");

        ShowYieldPreviewOnHud = config.Bind(
            "04. Arayuz ve Geri Bildirim",
            "ShowYieldPreviewOnHud",
            true,
            "Nişangah göstergesi altında nesneden çıkması beklenen temel kaynakların kısa önizlemesini gösterir.");

        HudLanguage = config.Bind(
            "04. Arayuz ve Geri Bildirim",
            "HudLanguage",
            HarvestLanguageMode.GameLocalized,
            "HUD dili: GameLocalized (oyun diline göre otomatik TR/EN), Turkish veya English.");

        EnableHitPulseAndShrink = config.Bind(
            "04. Arayuz ve Geri Bildirim",
            "EnableHitPulseAndShrink",
            true,
            "Vuruş anında hafif esneme tepkisi ve kırılma anında pürüzsüz küçülme animasyonu uygular.");

        SyncPropBreakInMultiplayer = config.Bind(
            "05. Cok Oyunculu",
            "SyncPropBreakInMultiplayer",
            true,
            "Co-op oturumda bu modu kullanan takım arkadaşları arasında kırılan nesneleri senkronize eder (.rgd kayıt dosyasına dokunmaz).");

        RebuildCachedOptions();
    }

    public void RebuildCachedOptions()
    {
        int minHits = Mathf.Clamp(MinHits.Value, 1, 16);
        int maxHits = Mathf.Clamp(MaxHits.Value, minHits, 16);

        CachedSafetyOptions = new HarvestSafetyOptions
        {
            ProtectStoryObjects = ProtectStoryObjects.Value,
            AllowLargeStructures = AllowLargeStructures.Value,
            EnableSmartLandmarkPropFallback = EnableSmartLandmarkPropFallback.Value,
            CustomExcludedKeywords = HarvestSafetyClassifier.ParseKeywordCsv(CustomExcludedKeywords.Value),
            CustomIncludedWoodKeywords = HarvestSafetyClassifier.ParseKeywordCsv(CustomIncludedWoodKeywords.Value),
            CustomIncludedStoneKeywords = HarvestSafetyClassifier.ParseKeywordCsv(CustomIncludedStoneKeywords.Value),
            CustomIncludedMetalKeywords = HarvestSafetyClassifier.ParseKeywordCsv(CustomIncludedMetalKeywords.Value),
        };

        CachedBalanceOptions = new HarvestBalanceOptions
        {
            MinHits = minHits,
            MaxHits = maxHits,
            HitCountMultiplier = Mathf.Clamp(HitCountMultiplier.Value, 0.25f, 3.0f),
            YieldMultiplier = Mathf.Clamp(YieldMultiplier.Value, 0.1f, 5.0f),
            ToolMode = ToolMode.Value,
            EnableToolTierScaling = EnableToolTierScaling.Value,
        };

        CachedEnabled = Enabled.Value;
        CachedDefaultHarvestModeActive = DefaultHarvestModeActive.Value;
        CachedToggleSafetyModeKey = ToggleSafetyModeKey.Value;
        CachedRequireModifierKey = RequireModifierKey.Value;
        CachedHarvestRange = Mathf.Clamp(HarvestRange.Value, 2f, 8f);
        CachedConsumeToolDurability = ConsumeToolDurability.Value;
        CachedAllowLargeStructures = AllowLargeStructures.Value;
        CachedEnableSmartLandmarkPropFallback = EnableSmartLandmarkPropFallback.Value;
        CachedAllowHookCloseScrapeAboveWater = AllowHookCloseScrapeAboveWater.Value;
        CachedEnableToolTierScaling = EnableToolTierScaling.Value;
        CachedShowCrosshairIndicator = ShowCrosshairIndicator.Value;
        CachedShowVanillaAimIcon = ShowVanillaAimIcon.Value;
        CachedShowYieldPreviewOnHud = ShowYieldPreviewOnHud.Value;
        CachedHudLanguage = HudLanguage.Value;
        CachedEnableHitPulseAndShrink = EnableHitPulseAndShrink.Value;
        CachedSyncPropBreakInMultiplayer = SyncPropBreakInMultiplayer.Value;
    }
}
