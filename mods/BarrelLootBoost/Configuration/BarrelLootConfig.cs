using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using RaftSimplified.BarrelLootBoost.Core;
using UnityEngine;

namespace RaftSimplified.BarrelLootBoost.Configuration;

public enum ChatNotificationMode
{
    None = 0,
    MajorOnly = 1,
    AllTiers = 2,
}

internal readonly struct CachedBarrelUiOptions
{
    public CachedBarrelUiOptions(
        bool enabled,
        bool showTopRightToasts,
        bool showCompactHudStatus,
        bool showInventoryGuidePanel,
        KeyCode toggleHudKey)
    {
        Enabled = enabled;
        ShowTopRightToasts = showTopRightToasts;
        ShowCompactHudStatus = showCompactHudStatus;
        ShowInventoryGuidePanel = showInventoryGuidePanel;
        ToggleHudKey = toggleHudKey;
    }

    public bool Enabled { get; }
    public bool ShowTopRightToasts { get; }
    public bool ShowCompactHudStatus { get; }
    public bool ShowInventoryGuidePanel { get; }
    public KeyCode ToggleHudKey { get; }
}

internal sealed class BarrelLootConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<bool> LogBonusTriggers { get; }
    public ConfigEntry<bool> LogEveryBarrelRoll { get; }
    public ConfigEntry<bool> MultiplyNonStackableItems { get; }
    public ConfigEntry<int> MaxSingleGrantAmount { get; }
    public ConfigEntry<int> MinBarrelsBetweenTriggers { get; }

    public ConfigEntry<bool> ShowInGameChatNotification { get; }
    public ConfigEntry<bool> MirrorAutomaticEventsToChat { get; }
    public ConfigEntry<bool> ShowTopRightToastNotifications { get; }
    public ConfigEntry<string> ChatNotificationLevel { get; }
    public ConfigEntry<bool> ShowStageUnlockNotification { get; }
    public ConfigEntry<bool> BroadcastLegendaryToParty { get; }
    public ConfigEntry<bool> BroadcastGlobalMilestones { get; }

    public ConfigEntry<bool> ShowCompactHudStatus { get; }
    public ConfigEntry<bool> ShowInventoryGuidePanel { get; }
    public ConfigEntry<KeyCode> ToggleHudKey { get; }

    public ConfigEntry<bool> EnableEverydayProbabilisticDrops { get; }
    public ConfigEntry<string> BaseSupplyChancePercent { get; }
    public ConfigEntry<int> BaseSupplyMin { get; }
    public ConfigEntry<int> BaseSupplyMax { get; }
    public ConfigEntry<string> ComponentChancePercent { get; }
    public ConfigEntry<int> ComponentMin { get; }
    public ConfigEntry<int> ComponentMax { get; }
    public ConfigEntry<string> ProvisionChancePercent { get; }
    public ConfigEntry<int> ProvisionMin { get; }
    public ConfigEntry<int> ProvisionMax { get; }
    public ConfigEntry<string> RareSalvageChancePercent { get; }
    public ConfigEntry<bool> EnableSoftPity { get; }
    public ConfigEntry<int> SoftPityThreshold { get; }
    public ConfigEntry<string> SoftPityBonusPercentPerBarrel { get; }
    public ConfigEntry<bool> EnableLoreStoryDrops { get; }

    public ConfigEntry<bool> IncludeFloatingBarrels { get; }
    public ConfigEntry<bool> IncludeFloatingCrates { get; }
    public ConfigEntry<bool> IncludeLandmarkCrates { get; }
    public ConfigEntry<string> ExtraBarrelNamePatterns { get; }
    public ConfigEntry<float> FloatingBarrelChanceMultiplier { get; }
    public ConfigEntry<float> FloatingCrateChanceMultiplier { get; }
    public ConfigEntry<float> LandmarkCrateChanceMultiplier { get; }

    public ConfigEntry<string> CookedVegetablePool { get; }
    public ConfigEntry<string> LeatherMeatPairs { get; }
    public ConfigEntry<string> MetalIngotItem { get; }
    public ConfigEntry<string> PlankItem { get; }
    public ConfigEntry<string> PlasticItem { get; }

    public ConfigEntry<bool> EnableProgressionScaling { get; }
    public ConfigEntry<string> ProgressionMode { get; }
    public ConfigEntry<int> ManualStageOverride { get; }
    public ConfigEntry<bool> RequireItemUnlockedForSpecialGrants { get; }
    public ConfigEntry<bool> AllowLearnedCountFallback { get; }
    public ConfigEntry<int> CreativeModeStage { get; }

    public TierConfigEntries Tier1 { get; }
    public TierConfigEntries Tier2 { get; }
    public TierConfigEntries Tier3 { get; }

    private readonly ConfigFile _configFile;
    private readonly object _cacheSync = new();
    private bool _eventsAttached;
    private BarrelLootSettings? _cachedSettings;
    private ProbabilisticLootOptions? _cachedProbOptions;
    private BarrelScopeOptions? _cachedScope;
    private ProgressionOptions? _cachedProgressionOptions;
    private IReadOnlyDictionary<ProgressionStage, StageLootPool>? _cachedStageCatalog;
    private CachedBarrelUiOptions _cachedUiOptions;

    public CachedBarrelUiOptions CachedUiOptions => _cachedUiOptions;

    public IReadOnlyDictionary<ProgressionStage, StagePoolConfigEntries> StagePools { get; }

    public BarrelLootConfig(ConfigFile config)
    {
        _configFile = config ?? throw new ArgumentNullException(nameof(config));

        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Modu etkinlestirir veya devre disi birakir.");

        LogBonusTriggers = config.Bind(
            "General",
            "LogBonusTriggers",
            true,
            "Kademe veya nadir ganimet tetiklendiginde BepInEx loguna ayrintili ADD ozeti yazar.");

        LogEveryBarrelRoll = config.Bind(
            "General",
            "LogEveryBarrelRoll",
            false,
            "Hata ayiklama icin her varil/kasa toplandiginda zar sonucunu BepInEx loguna yazar.");

        MultiplyNonStackableItems = config.Bind(
            "General",
            "MultiplyNonStackableItems",
            false,
            "false ise plan/tarif/sapka gibi istiflenemeyen (StackSize=1) esyalar 1 adet kalir; yalniz istiflenebilir esyalar katlanip uzerine eklenir.");

        MaxSingleGrantAmount = config.Bind(
            "General",
            "MaxSingleGrantAmount",
            999,
            new ConfigDescription(
                "Tek bir esya eklemesinde guvenli ust sinir.",
                new AcceptableValueRange<int>(1, 9999)));

        MinBarrelsBetweenTriggers = config.Bind(
            "General",
            "MinBarrelsBetweenTriggers",
            3,
            new ConfigDescription(
                "Buyuk kademe (5x/7x/10x) tetiklendikten sonra ardarda patlamayi onleyen minimum varil sayisi.",
                new AcceptableValueRange<int>(0, 50)));

        ShowInGameChatNotification = config.Bind(
            "Feedback",
            "ShowInGameChatNotification",
            true,
            "Bildirimlerin genel anahtari (sag ust kartlar ve /barrelstats komut yanitlari dahil).");

        MirrorAutomaticEventsToChat = config.Bind(
            "Feedback",
            "MirrorAutomaticEventsToChat",
            false,
            "false (onerilen): Konvoy kaydi, efsanevi ganimet, ustalik seviyesi ve saldirilar yalnizca sag ustteki net HUD bildirim kartlarinda gosterilir; oyun sohbet kutusunu kirletmez.");

        ShowTopRightToastNotifications = config.Bind(
            "Feedback",
            "ShowTopRightToastNotifications",
            true,
            "Sag ust kosede vanilya ahsap/parsomen tasarimiyla uyumlu gecici durum kartlari gosterir.");

        ChatNotificationLevel = config.Bind(
            "Feedback",
            "ChatNotificationLevel",
            "MajorOnly",
            "Bildirim seviyesi: MajorOnly (yalnizca yeni evre, yeni Lore kaydi, seviye ve Efsanevi Tier 3), AllTiers veya None.");

        ShowStageUnlockNotification = config.Bind(
            "Feedback",
            "ShowStageUnlockNotification",
            true,
            "Yeni bir ilerleme evresi (Evre 1..4) acildiginda bildirir.");

        BroadcastLegendaryToParty = config.Bind(
            "Feedback",
            "BroadcastLegendaryToParty",
            true,
            "true ise Tier 3 (Efsanevi Tufan Kasasi) ciktiginda tum odaya global duyuru yapar.");

        BroadcastGlobalMilestones = config.Bind(
            "Feedback",
            "BroadcastGlobalMilestones",
            true,
            "true ise yeni Evre ve yeni Konvoy Lore Kaydi acildiginda tum oyunculara global olarak senkronize eder.");

        ShowCompactHudStatus = config.Bind(
            "UI",
            "ShowCompactHudStatus",
            true,
            "Sag ust kosede oyunla uyumlu, sade 2 satirlik Global Sal + Kisisel Seviye rozetini gosterir.");

        ShowInventoryGuidePanel = config.Bind(
            "UI",
            "ShowInventoryGuidePanel",
            true,
            "Envanter (Tab) acildiginda komutsuz seviye gelistirme rehberini ve Konvoy Lore Gunlugu kartini gosterir.");

        ToggleHudKey = config.Bind(
            "UI",
            "ToggleHudKey",
            KeyCode.F8,
            "Oyun icinde sag ustteki sade seviye rozetini anlik gizleyip acma tusu.");

        EnableEverydayProbabilisticDrops = config.Bind(
            "ProbabilisticLoot",
            "EnableEverydayProbabilisticDrops",
            true,
            "true ise her varil/kasada vanilla ganimetin USTUNE (ADD mantigiyla) bagimsiz olasilikli yeni esyalar eklenir.");

        BaseSupplyChancePercent = config.Bind(
            "ProbabilisticLoot",
            "BaseSupplyChancePercent",
            "42.0",
            "Her varilde temel insaat malzemesi (+1..3) eklenme olasiligi (%).");

        BaseSupplyMin = config.Bind(
            "ProbabilisticLoot",
            "BaseSupplyMin",
            1,
            new ConfigDescription("Minimum ek temel yapi malzemesi.", new AcceptableValueRange<int>(0, 100)));

        BaseSupplyMax = config.Bind(
            "ProbabilisticLoot",
            "BaseSupplyMax",
            3,
            new ConfigDescription("Maksimum ek temel yapi malzemesi.", new AcceptableValueRange<int>(0, 100)));

        ComponentChancePercent = config.Bind(
            "ProbabilisticLoot",
            "ComponentChancePercent",
            "22.0",
            "Her varilde evreye uygun ara zanaat bileseni (+1..2) eklenme olasiligi (%).");

        ComponentMin = config.Bind(
            "ProbabilisticLoot",
            "ComponentMin",
            1,
            new ConfigDescription("Minimum ek zanaat bileseni.", new AcceptableValueRange<int>(0, 100)));

        ComponentMax = config.Bind(
            "ProbabilisticLoot",
            "ComponentMax",
            2,
            new ConfigDescription("Maksimum ek zanaat bileseni.", new AcceptableValueRange<int>(0, 100)));

        ProvisionChancePercent = config.Bind(
            "ProbabilisticLoot",
            "ProvisionChancePercent",
            "16.0",
            "Her varilde taze meyve, tohum, merhem veya pismis yemek (+1..2) eklenme olasiligi (%).");

        ProvisionMin = config.Bind(
            "ProbabilisticLoot",
            "ProvisionMin",
            1,
            new ConfigDescription("Minimum ek erzak/mutfak esyasi.", new AcceptableValueRange<int>(0, 100)));

        ProvisionMax = config.Bind(
            "ProbabilisticLoot",
            "ProvisionMax",
            2,
            new ConfigDescription("Maksimum ek erzak/mutfak esyasi.", new AcceptableValueRange<int>(0, 100)));

        RareSalvageChancePercent = config.Bind(
            "ProbabilisticLoot",
            "RareSalvageChancePercent",
            "5.0",
            "Her varilde evreye uygun nadir yadigar (yem, merhem, pil, kulce, ticaret jetonu, kaset vb.) cikma olasiligi (%).");

        EnableSoftPity = config.Bind(
            "ProbabilisticLoot",
            "EnableSoftPity",
            true,
            "Uzun sure buyuk ikramiye kademesi cikmazsa sanssizlik korumasini (Soft Pity) devreye sokar.");

        SoftPityThreshold = config.Bind(
            "ProbabilisticLoot",
            "SoftPityThreshold",
            16,
            new ConfigDescription("Soft Pity desteginin baslayacagi ust uste bos kademe varil sayisi.", new AcceptableValueRange<int>(3, 200)));

        SoftPityBonusPercentPerBarrel = config.Bind(
            "ProbabilisticLoot",
            "SoftPityBonusPercentPerBarrel",
            "2.5",
            "Esik asildiktan sonra her ek varilde buyuk kademe sansina eklenecek yuzde artis (%).");

        EnableLoreStoryDrops = config.Bind(
            "ProbabilisticLoot",
            "EnableLoreStoryDrops",
            true,
            "Seviye ve evre ilerledikce varillerden 15 bolumluk Ufuk Konvoyu Lore hikayesi ve tematik odulleri cikarir.");

        IncludeFloatingBarrels = config.Bind(
            "Scope",
            "IncludeFloatingBarrels",
            true,
            "Denizdeki yuzen varilleri (Pickup_Floating_Barrel) kapsar.");

        IncludeFloatingCrates = config.Bind(
            "Scope",
            "IncludeFloatingCrates",
            true,
            "Denizdeki yuzen tahta kasalari (Pickup_Floating_Box) kapsar.");

        IncludeLandmarkCrates = config.Bind(
            "Scope",
            "IncludeLandmarkCrates",
            true,
            "Ada ve terk edilmis sal/kule loot kasalarini (LandmarkCrate*) kapsar.");

        ExtraBarrelNamePatterns = config.Bind(
            "Scope",
            "ExtraBarrelNamePatterns",
            string.Empty,
            "Virgulle ayrilmis ek nesne/dropper adi kaliplari (istege bagli).");

        FloatingBarrelChanceMultiplier = config.Bind(
            "Scope",
            "FloatingBarrelChanceMultiplier",
            1.0f,
            new ConfigDescription("Yuzen variller icin sans carpani.", new AcceptableValueRange<float>(0f, 5f)));

        FloatingCrateChanceMultiplier = config.Bind(
            "Scope",
            "FloatingCrateChanceMultiplier",
            1.15f,
            new ConfigDescription("Yuzen kasalar icin sans carpani.", new AcceptableValueRange<float>(0f, 5f)));

        LandmarkCrateChanceMultiplier = config.Bind(
            "Scope",
            "LandmarkCrateChanceMultiplier",
            1.25f,
            new ConfigDescription("Ada/kule kasalari icin sans carpani.", new AcceptableValueRange<float>(0f, 5f)));

        CookedVegetablePool = config.Bind(
            "Pools",
            "CookedVegetablePool",
            "Cooked_Potato,Cooked_Beet",
            "Klasik modda (EnableProgressionScaling=false) secilecek pismis sebze ItemManager adlari.");

        LeatherMeatPairs = config.Bind(
            "Pools",
            "LeatherMeatPairs",
            "Leather:Raw_GenericMeat",
            "Klasik modda deri ve iliskili pismemis et ciftleri (DeriAdi:EtAdi).");

        MetalIngotItem = config.Bind(
            "Pools",
            "MetalIngotItem",
            "MetalIngot",
            "Klasik modda bonus metal kulce esyasinin Raft ItemManager adi.");

        PlankItem = config.Bind(
            "Pools",
            "PlankItem",
            "Plank",
            "Bonus tahta esyasinin Raft ItemManager adi.");

        PlasticItem = config.Bind(
            "Pools",
            "PlasticItem",
            "Plastic",
            "Bonus plastik esyasinin Raft ItemManager adi.");

        EnableProgressionScaling = config.Bind(
            "Progression",
            "EnableProgressionScaling",
            true,
            "true ise cikan ekstra esyalar arastirmalara, tariflere, hikaye adalarina ve 15 kurtarma seviyesine gore olceklenir.");

        ProgressionMode = config.Bind(
            "Progression",
            "ProgressionMode",
            "Hybrid",
            "Ilerleme olcum modu: Hybrid (arastirma + ogrenim + hikaye adalari), ResearchOnly veya StoryOnly.");

        ManualStageOverride = config.Bind(
            "Progression",
            "ManualStageOverride",
            -1,
            new ConfigDescription(
                "-1 = otomatik ilerleme takibi; 0..4 arasi bir deger verilirse evreyi sabitler.",
                new AcceptableValueRange<int>(-1, 4)));

        RequireItemUnlockedForSpecialGrants = config.Bind(
            "Progression",
            "RequireItemUnlockedForSpecialGrants",
            true,
            "true ise ust seviye ozel esyalar henuz arastirilmadiysa/onkosulu acilmadiysa dusmez.");

        AllowLearnedCountFallback = config.Bind(
            "Progression",
            "AllowLearnedCountFallback",
            true,
            "true ise toplam ogrenilmis tarif sayisi 10'u gectiginde Evre 1 otomatik acilir.");

        CreativeModeStage = config.Bind(
            "Progression",
            "CreativeModeStage",
            4,
            new ConfigDescription(
                "Creative modlarda kullanilacak varsayilan evre (0..4).",
                new AcceptableValueRange<int>(0, 4)));

        Tier1 = BindTier(
            config,
            section: "Tier1_5x",
            defaultChancePercent: "5.0",
            defaultMultiplier: 5,
            defaultVeg: 5,
            defaultLeather: 0,
            defaultMeat: 0,
            defaultIngotMin: 1,
            defaultIngotMax: 2,
            defaultPlank: 2,
            defaultPlastic: 3);

        Tier2 = BindTier(
            config,
            section: "Tier2_7x",
            defaultChancePercent: "3.0",
            defaultMultiplier: 7,
            defaultVeg: 5,
            defaultLeather: 2,
            defaultMeat: 3,
            defaultIngotMin: 2,
            defaultIngotMax: 3,
            defaultPlank: 3,
            defaultPlastic: 5);

        Tier3 = BindTier(
            config,
            section: "Tier3_10x",
            defaultChancePercent: "1.0",
            defaultMultiplier: 10,
            defaultVeg: 8,
            defaultLeather: 5,
            defaultMeat: 5,
            defaultIngotMin: 5,
            defaultIngotMax: 8,
            defaultPlank: 5,
            defaultPlastic: 8);

        IReadOnlyDictionary<ProgressionStage, StageLootPool> stageDefaults = TieredLootCatalog.Default;
        StagePools = new Dictionary<ProgressionStage, StagePoolConfigEntries>
        {
            [ProgressionStage.Stage0_EarlyRaft] = BindStagePool(config, "Stage0_EarlyRaft", stageDefaults[ProgressionStage.Stage0_EarlyRaft]),
            [ProgressionStage.Stage1_SmelterMetal] = BindStagePool(config, "Stage1_SmelterMetal", stageDefaults[ProgressionStage.Stage1_SmelterMetal]),
            [ProgressionStage.Stage2_NavigationCopper] = BindStagePool(config, "Stage2_NavigationCopper", stageDefaults[ProgressionStage.Stage2_NavigationCopper]),
            [ProgressionStage.Stage3_BiofuelIndustry] = BindStagePool(config, "Stage3_BiofuelIndustry", stageDefaults[ProgressionStage.Stage3_BiofuelIndustry]),
            [ProgressionStage.Stage4_TitaniumElectric] = BindStagePool(config, "Stage4_TitaniumElectric", stageDefaults[ProgressionStage.Stage4_TitaniumElectric]),
        };

        RefreshUiOptionsCache();

        _configFile.SettingChanged += OnConfigSettingChanged;
        _configFile.ConfigReloaded += OnConfigReloaded;
        _eventsAttached = true;
    }

    public void DetachEvents()
    {
        if (!_eventsAttached)
        {
            return;
        }

        _configFile.SettingChanged -= OnConfigSettingChanged;
        _configFile.ConfigReloaded -= OnConfigReloaded;
        _eventsAttached = false;
    }

    private void OnConfigSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        InvalidateCache();
    }

    private void OnConfigReloaded(object? sender, EventArgs e)
    {
        InvalidateCache();
    }

    private static TierConfigEntries BindTier(
        ConfigFile config,
        string section,
        string defaultChancePercent,
        int defaultMultiplier,
        int defaultVeg,
        int defaultLeather,
        int defaultMeat,
        int defaultIngotMin,
        int defaultIngotMax,
        int defaultPlank,
        int defaultPlastic)
    {
        return new TierConfigEntries(
            defaultChancePercent: defaultChancePercent,
            chancePercent: config.Bind(
                section,
                "ChancePercent",
                defaultChancePercent,
                "Bu kademenin yuzde cinsinden tetiklenme olasiligi (orn. 5.0 = %5). Nokta ve virgul desteklenir."),
            multiplier: config.Bind(
                section,
                "Multiplier",
                defaultMultiplier,
                new ConfigDescription(
                    "Varilin vanilla ganimetinin uzerine ADD olarak eklenecek hedef toplam carpan (orn. 5 => vanilla + 4x ek).",
                    new AcceptableValueRange<int>(1, 100))),
            cookedVeg: config.Bind(
                section,
                "CookedVegetableAmount",
                defaultVeg,
                new ConfigDescription("USTUNE eklenecek yiyecek adedi.", new AcceptableValueRange<int>(0, 500))),
            leather: config.Bind(
                section,
                "LeatherAmount",
                defaultLeather,
                new ConfigDescription("Evre 1+ USTUNE eklenecek deri/yun adedi.", new AcceptableValueRange<int>(0, 500))),
            relatedRawMeat: config.Bind(
                section,
                "RelatedRawMeatAmount",
                defaultMeat,
                new ConfigDescription("Evre 1+ USTUNE eklenecek iliskili et adedi.", new AcceptableValueRange<int>(0, 500))),
            ingotMin: config.Bind(
                section,
                "MetalIngotMin",
                defaultIngotMin,
                new ConfigDescription("USTUNE eklenecek minimum ana ilerleme malzemesi adedi.", new AcceptableValueRange<int>(0, 500))),
            ingotMax: config.Bind(
                section,
                "MetalIngotMax",
                defaultIngotMax,
                new ConfigDescription("USTUNE eklenecek maksimum ana ilerleme malzemesi adedi.", new AcceptableValueRange<int>(0, 500))),
            plank: config.Bind(
                section,
                "PlankAmount",
                defaultPlank,
                new ConfigDescription("USTUNE eklenecek ek tahta adedi.", new AcceptableValueRange<int>(0, 500))),
            plastic: config.Bind(
                section,
                "PlasticAmount",
                defaultPlastic,
                new ConfigDescription("USTUNE eklenecek ek plastik adedi.", new AcceptableValueRange<int>(0, 500))));
    }

    private static StagePoolConfigEntries BindStagePool(ConfigFile config, string section, StageLootPool defaults)
    {
        return new StagePoolConfigEntries(
            foodPool: config.Bind(
                section,
                "FoodPool",
                string.Join(",", defaults.FoodPool),
                "Buyuk kademelerde secilebilecek yiyecek ItemManager adlari."),
            primaryMaterialPool: config.Bind(
                section,
                "PrimaryMaterialPool",
                string.Join(",", defaults.PrimaryMaterialPool),
                "Buyuk kademelerde secilebilecek ana ilerleme malzemeleri."),
            secondaryMaterialPool: config.Bind(
                section,
                "SecondaryMaterialPool",
                string.Join(",", defaults.SecondaryMaterialPool),
                "Buyuk kademelerde secilebilecek yardimci malzemeler."),
            leatherMeatPairs: config.Bind(
                section,
                "LeatherMeatPairs",
                FormatPairs(defaults.LeatherMeatPairs),
                "Deri:Et ciftleri (bos veya 'none' ise dusmez)."),
            baseSupplyPool: config.Bind(
                section,
                "BaseSupplyPool",
                string.Join(",", defaults.BaseSupplyPool),
                "Her varilde yuksek ihtimalle eklenen temel yapi malzemesi havuzu."),
            componentPool: config.Bind(
                section,
                "ComponentPool",
                string.Join(",", defaults.ComponentPool),
                "Her varilde orta ihtimalle eklenen zanaat bileseni havuzu."),
            provisionPool: config.Bind(
                section,
                "ProvisionPool",
                string.Join(",", defaults.ProvisionPool),
                "Her varilde taze meyve/tohum/yemek/merhem havuzu."),
            rareSalvagePool: config.Bind(
                section,
                "RareSalvagePool",
                string.Join(",", defaults.RareSalvagePool),
                "Her varilde dusuk ihtimalle cikan nadir yadigar havuzu."));
    }

    private static string FormatPairs(IReadOnlyList<LeatherMeatPair> pairs)
    {
        if (pairs.Count == 0)
        {
            return "none";
        }

        var parts = new string[pairs.Count];
        for (int i = 0; i < pairs.Count; i++)
        {
            parts[i] = $"{pairs[i].LeatherItem}:{pairs[i].RawMeatItem}";
        }

        return string.Join(",", parts);
    }

    public void InvalidateCache()
    {
        lock (_cacheSync)
        {
            _cachedSettings = null;
            _cachedProbOptions = null;
            _cachedScope = null;
            _cachedProgressionOptions = null;
            _cachedStageCatalog = null;
            RefreshUiOptionsCache();
        }
    }

    private void RefreshUiOptionsCache()
    {
        if (Enabled == null ||
            ShowTopRightToastNotifications == null ||
            ShowCompactHudStatus == null ||
            ShowInventoryGuidePanel == null ||
            ToggleHudKey == null)
        {
            return;
        }

        _cachedUiOptions = new CachedBarrelUiOptions(
            enabled: Enabled.Value,
            showTopRightToasts: ShowTopRightToastNotifications.Value,
            showCompactHudStatus: ShowCompactHudStatus.Value,
            showInventoryGuidePanel: ShowInventoryGuidePanel.Value,
            toggleHudKey: ToggleHudKey.Value);
    }

    public ChatNotificationMode ResolveChatMode()
    {
        if (!ShowInGameChatNotification.Value)
        {
            return ChatNotificationMode.None;
        }

        string raw = ChatNotificationLevel.Value?.Trim() ?? string.Empty;
        if (string.Equals(raw, "None", StringComparison.OrdinalIgnoreCase))
        {
            return ChatNotificationMode.None;
        }

        if (string.Equals(raw, "AllTiers", StringComparison.OrdinalIgnoreCase))
        {
            return ChatNotificationMode.AllTiers;
        }

        return ChatNotificationMode.MajorOnly;
    }

    public ProbabilisticLootOptions BuildProbabilisticOptions()
    {
        lock (_cacheSync)
        {
            if (_cachedProbOptions != null)
            {
                return _cachedProbOptions;
            }
        }

        var built = new ProbabilisticLootOptions(
            enableEverydayProbabilisticDrops: EnableEverydayProbabilisticDrops.Value,
            baseSupplyChance: BarrelLootEngine.ParsePercentChance(BaseSupplyChancePercent.Value, 42f, out _),
            baseSupplyMin: BaseSupplyMin.Value,
            baseSupplyMax: BaseSupplyMax.Value,
            componentChance: BarrelLootEngine.ParsePercentChance(ComponentChancePercent.Value, 22f, out _),
            componentMin: ComponentMin.Value,
            componentMax: ComponentMax.Value,
            provisionChance: BarrelLootEngine.ParsePercentChance(ProvisionChancePercent.Value, 16f, out _),
            provisionMin: ProvisionMin.Value,
            provisionMax: ProvisionMax.Value,
            rareSalvageChance: BarrelLootEngine.ParsePercentChance(RareSalvageChancePercent.Value, 5f, out _),
            enableSoftPity: EnableSoftPity.Value,
            softPityThreshold: SoftPityThreshold.Value,
            softPityBonusPerBarrel: BarrelLootEngine.ParsePercentChance(SoftPityBonusPercentPerBarrel.Value, 2.5f, out _),
            enableLoreDrops: EnableLoreStoryDrops.Value);

        lock (_cacheSync)
        {
            _cachedProbOptions = built;
        }

        return built;
    }

    public BarrelLootSettings BuildSettings()
    {
        lock (_cacheSync)
        {
            if (_cachedSettings != null)
            {
                return _cachedSettings;
            }
        }

        IReadOnlyList<string> vegPool = BarrelLootEngine.ParseCsvList(CookedVegetablePool.Value);
        if (vegPool.Count == 0)
        {
            vegPool = new[] { "Cooked_Potato", "Cooked_Beet" };
        }

        IReadOnlyList<LeatherMeatPair> pairs = BarrelLootEngine.ParseLeatherMeatPairs(LeatherMeatPairs.Value);
        if (pairs.Count == 0)
        {
            pairs = new[] { new LeatherMeatPair("Leather", "Raw_GenericMeat") };
        }

        var built = new BarrelLootSettings(
            tier1: Tier1.ToDefinition("Tier1", "Bereketli Akıntı (+5x)", out _),
            tier2: Tier2.ToDefinition("Tier2", "Konvoy Zulası (+7x)", out _),
            tier3: Tier3.ToDefinition("Tier3", "Efsanevi Tufan Kasası (+10x)", out _),
            cookedVegetablePool: vegPool,
            leatherMeatPairs: pairs,
            metalIngotItem: MetalIngotItem.Value,
            plankItem: PlankItem.Value,
            plasticItem: PlasticItem.Value,
            maxSingleGrantAmount: MaxSingleGrantAmount.Value,
            minBarrelsBetweenTriggers: MinBarrelsBetweenTriggers.Value,
            floatingBarrelChanceMultiplier: FloatingBarrelChanceMultiplier.Value,
            floatingCrateChanceMultiplier: FloatingCrateChanceMultiplier.Value,
            landmarkCrateChanceMultiplier: LandmarkCrateChanceMultiplier.Value);

        lock (_cacheSync)
        {
            _cachedSettings = built;
        }

        return built;
    }

    public BarrelScopeOptions BuildScopeOptions()
    {
        lock (_cacheSync)
        {
            if (_cachedScope != null)
            {
                return _cachedScope;
            }
        }

        var built = new BarrelScopeOptions(
            includeFloatingBarrels: IncludeFloatingBarrels.Value,
            includeFloatingCrates: IncludeFloatingCrates.Value,
            includeLandmarkCrates: IncludeLandmarkCrates.Value,
            extraNamePatterns: BarrelLootEngine.ParseCsvList(ExtraBarrelNamePatterns.Value));

        lock (_cacheSync)
        {
            _cachedScope = built;
        }

        return built;
    }

    public ProgressionOptions BuildProgressionOptions()
    {
        lock (_cacheSync)
        {
            if (_cachedProgressionOptions != null)
            {
                return _cachedProgressionOptions;
            }
        }

        ProgressionMode mode = ParseProgressionMode(ProgressionMode.Value);
        var creativeStage = (ProgressionStage)Math.Clamp(CreativeModeStage.Value, 0, 4);

        var built = new ProgressionOptions(
            enableProgressionScaling: EnableProgressionScaling.Value,
            mode: mode,
            manualStageOverride: ManualStageOverride.Value,
            creativeModeStage: creativeStage,
            requireItemUnlockedForSpecialGrants: RequireItemUnlockedForSpecialGrants.Value,
            allowLearnedCountFallback: AllowLearnedCountFallback.Value);

        lock (_cacheSync)
        {
            _cachedProgressionOptions = built;
        }

        return built;
    }

    public IReadOnlyDictionary<ProgressionStage, StageLootPool> BuildStageCatalog()
    {
        lock (_cacheSync)
        {
            if (_cachedStageCatalog != null)
            {
                return _cachedStageCatalog;
            }
        }

        IReadOnlyDictionary<ProgressionStage, StageLootPool> defaults = TieredLootCatalog.Default;
        var result = new Dictionary<ProgressionStage, StageLootPool>(defaults.Count);

        foreach (KeyValuePair<ProgressionStage, StageLootPool> kv in defaults)
        {
            if (StagePools.TryGetValue(kv.Key, out StagePoolConfigEntries entry))
            {
                result[kv.Key] = TieredLootCatalog.ApplyOverrides(
                    kv.Value,
                    entry.FoodPool.Value,
                    entry.PrimaryMaterialPool.Value,
                    entry.SecondaryMaterialPool.Value,
                    entry.LeatherMeatPairs.Value,
                    entry.BaseSupplyPool.Value,
                    entry.ComponentPool.Value,
                    entry.ProvisionPool.Value,
                    entry.RareSalvagePool.Value);
            }
            else
            {
                result[kv.Key] = kv.Value;
            }
        }

        lock (_cacheSync)
        {
            _cachedStageCatalog = result;
        }

        return result;
    }

    public static ProgressionMode ParseProgressionMode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Core.ProgressionMode.Hybrid;
        }

        if (Enum.TryParse(raw.Trim(), ignoreCase: true, out ProgressionMode parsed))
        {
            return parsed;
        }

        return Core.ProgressionMode.Hybrid;
    }

    public void ValidateAndLogWarnings(ManualLogSource log)
    {
        LootTierDefinition t1 = Tier1.ToDefinition("Tier1", "Bereketli Akıntı (+5x)", out bool w1);
        LootTierDefinition t2 = Tier2.ToDefinition("Tier2", "Konvoy Zulası (+7x)", out bool w2);
        LootTierDefinition t3 = Tier3.ToDefinition("Tier3", "Efsanevi Tufan Kasası (+10x)", out bool w3);

        if (w1) log.LogWarning($"[Tier1_5x] ChancePercent ('{Tier1.ChancePercent.Value}') gecersiz veya >100; guvenli degere ({t1.Chance:P1}) cekildi.");
        if (w2) log.LogWarning($"[Tier2_7x] ChancePercent ('{Tier2.ChancePercent.Value}') gecersiz veya >100; guvenli degere ({t2.Chance:P1}) cekildi.");
        if (w3) log.LogWarning($"[Tier3_10x] ChancePercent ('{Tier3.ChancePercent.Value}') gecersiz veya >100; guvenli degere ({t3.Chance:P1}) cekildi.");

        float sum = t1.Chance + t2.Chance + t3.Chance;
        if (sum > 1.0f)
        {
            log.LogWarning(
                $"Kademe olasiliklari toplami %100'u asiyor ({sum:P1}); calisma aninda orantili olarak %100'e olceklenecek.");
        }

        CheckRangeWarning(log, "Tier1_5x", Tier1);
        CheckRangeWarning(log, "Tier2_7x", Tier2);
        CheckRangeWarning(log, "Tier3_10x", Tier3);

        if (!Enum.TryParse<ProgressionMode>(ProgressionMode.Value?.Trim() ?? string.Empty, ignoreCase: true, out _))
        {
            log.LogWarning($"[Progression] ProgressionMode '{ProgressionMode.Value}' gecersiz; 'Hybrid' kullanilacak.");
        }
    }

    private static void CheckRangeWarning(ManualLogSource log, string section, TierConfigEntries tier)
    {
        if (tier.MetalIngotMin.Value > tier.MetalIngotMax.Value)
        {
            log.LogWarning(
                $"[{section}] MetalIngotMin ({tier.MetalIngotMin.Value}) > MetalIngotMax ({tier.MetalIngotMax.Value}); otomatik takas edilecek.");
        }
    }
}

internal sealed class TierConfigEntries
{
    private readonly float _fallbackPercent;

    public ConfigEntry<string> ChancePercent { get; }
    public ConfigEntry<int> Multiplier { get; }
    public ConfigEntry<int> CookedVegetableAmount { get; }
    public ConfigEntry<int> LeatherAmount { get; }
    public ConfigEntry<int> RelatedRawMeatAmount { get; }
    public ConfigEntry<int> MetalIngotMin { get; }
    public ConfigEntry<int> MetalIngotMax { get; }
    public ConfigEntry<int> PlankAmount { get; }
    public ConfigEntry<int> PlasticAmount { get; }

    public TierConfigEntries(
        string defaultChancePercent,
        ConfigEntry<string> chancePercent,
        ConfigEntry<int> multiplier,
        ConfigEntry<int> cookedVeg,
        ConfigEntry<int> leather,
        ConfigEntry<int> relatedRawMeat,
        ConfigEntry<int> ingotMin,
        ConfigEntry<int> ingotMax,
        ConfigEntry<int> plank,
        ConfigEntry<int> plastic)
    {
        _fallbackPercent = BarrelLootEngine.ParsePercentChance(defaultChancePercent, 1f, out _) * 100f;
        ChancePercent = chancePercent;
        Multiplier = multiplier;
        CookedVegetableAmount = cookedVeg;
        LeatherAmount = leather;
        RelatedRawMeatAmount = relatedRawMeat;
        MetalIngotMin = ingotMin;
        MetalIngotMax = ingotMax;
        PlankAmount = plank;
        PlasticAmount = plastic;
    }

    public LootTierDefinition ToDefinition(string id, string displayName, out bool chanceAdjusted)
    {
        float chance = BarrelLootEngine.ParsePercentChance(ChancePercent.Value, _fallbackPercent, out chanceAdjusted);
        return new LootTierDefinition(
            id: id,
            displayName: displayName,
            chance: chance,
            multiplier: Multiplier.Value,
            cookedVegetableAmount: CookedVegetableAmount.Value,
            leatherAmount: LeatherAmount.Value,
            relatedRawMeatAmount: RelatedRawMeatAmount.Value,
            metalIngotMin: MetalIngotMin.Value,
            metalIngotMax: MetalIngotMax.Value,
            plankAmount: PlankAmount.Value,
            plasticAmount: PlasticAmount.Value);
    }
}

internal sealed class StagePoolConfigEntries
{
    public ConfigEntry<string> FoodPool { get; }
    public ConfigEntry<string> PrimaryMaterialPool { get; }
    public ConfigEntry<string> SecondaryMaterialPool { get; }
    public ConfigEntry<string> LeatherMeatPairs { get; }
    public ConfigEntry<string> BaseSupplyPool { get; }
    public ConfigEntry<string> ComponentPool { get; }
    public ConfigEntry<string> ProvisionPool { get; }
    public ConfigEntry<string> RareSalvagePool { get; }

    public StagePoolConfigEntries(
        ConfigEntry<string> foodPool,
        ConfigEntry<string> primaryMaterialPool,
        ConfigEntry<string> secondaryMaterialPool,
        ConfigEntry<string> leatherMeatPairs,
        ConfigEntry<string> baseSupplyPool,
        ConfigEntry<string> componentPool,
        ConfigEntry<string> provisionPool,
        ConfigEntry<string> rareSalvagePool)
    {
        FoodPool = foodPool;
        PrimaryMaterialPool = primaryMaterialPool;
        SecondaryMaterialPool = secondaryMaterialPool;
        LeatherMeatPairs = leatherMeatPairs;
        BaseSupplyPool = baseSupplyPool;
        ComponentPool = componentPool;
        ProvisionPool = provisionPool;
        RareSalvagePool = rareSalvagePool;
    }
}
