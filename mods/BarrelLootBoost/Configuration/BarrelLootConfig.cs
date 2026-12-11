using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Configuration;

internal sealed class BarrelLootConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<bool> LogBonusTriggers { get; }
    public ConfigEntry<bool> LogEveryBarrelRoll { get; }
    public ConfigEntry<bool> MultiplyNonStackableItems { get; }
    public ConfigEntry<int> MaxSingleGrantAmount { get; }
    public ConfigEntry<int> MinBarrelsBetweenTriggers { get; }

    public ConfigEntry<bool> ShowInGameChatNotification { get; }
    public ConfigEntry<bool> ShowStageUnlockNotification { get; }
    public ConfigEntry<bool> BroadcastLegendaryToParty { get; }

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

    private readonly object _cacheSync = new();
    private BarrelLootSettings? _cachedSettings;
    private BarrelScopeOptions? _cachedScope;
    private ProgressionOptions? _cachedProgressionOptions;
    private IReadOnlyDictionary<ProgressionStage, StageLootPool>? _cachedStageCatalog;

    public IReadOnlyDictionary<ProgressionStage, StagePoolConfigEntries> StagePools { get; }

    public BarrelLootConfig(ConfigFile config)
    {
        config.SettingChanged += (_, _) => InvalidateCache();
        config.ConfigReloaded += (_, _) => InvalidateCache();
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Modu etkinleştirir veya devre dışı bırakır.");

        LogBonusTriggers = config.Bind(
            "General",
            "LogBonusTriggers",
            true,
            "5x / 7x / 10x bonus tetiklendiğinde BepInEx loguna ayrıntılı özet yazar.");

        LogEveryBarrelRoll = config.Bind(
            "General",
            "LogEveryBarrelRoll",
            false,
            "Hata ayıklama için her varil/kasa toplandığında zar sonucunu ve gerçekleşen oranı BepInEx loguna yazar.");

        MultiplyNonStackableItems = config.Bind(
            "General",
            "MultiplyNonStackableItems",
            false,
            "false ise plan/tarif/şapka gibi istiflenemeyen (StackSize=1) eşyalar 1 adet kalır; yalnız istiflenebilir eşyalar çarpılır.");

        MaxSingleGrantAmount = config.Bind(
            "General",
            "MaxSingleGrantAmount",
            999,
            new ConfigDescription(
                "Tek bir eşya eklemesinde güvenli üst sınır.",
                new AcceptableValueRange<int>(1, 9999)));

        MinBarrelsBetweenTriggers = config.Bind(
            "General",
            "MinBarrelsBetweenTriggers",
            3,
            new ConfigDescription(
                "Bir bonus tetiklendikten sonra arka arkaya patlamayı önlemek için beklenecek minimum varil sayısı (0 = soğuma kapalı).",
                new AcceptableValueRange<int>(0, 50)));

        ShowInGameChatNotification = config.Bind(
            "Feedback",
            "ShowInGameChatNotification",
            true,
            "Bonus tetiklendiğinde oyun içi sohbet penceresinde yalnızca size kısa bildirim gösterir.");

        ShowStageUnlockNotification = config.Bind(
            "Feedback",
            "ShowStageUnlockNotification",
            true,
            "Yeni bir ilerleme evresi (Evre 1..4) açıldığında oyun içi sohbette bildirir.");

        BroadcastLegendaryToParty = config.Bind(
            "Feedback",
            "BroadcastLegendaryToParty",
            false,
            "true ise yalnızca Tier 3 (10x Efsanevi) tetiklendiğinde sohbette tüm odaya duyuru gönderir.");

        IncludeFloatingBarrels = config.Bind(
            "Scope",
            "IncludeFloatingBarrels",
            true,
            "Denizdeki yüzen varilleri (Pickup_Floating_Barrel) kapsar.");

        IncludeFloatingCrates = config.Bind(
            "Scope",
            "IncludeFloatingCrates",
            true,
            "Denizdeki yüzen tahta kasaları (Pickup_Floating_Box) da kapsar.");

        IncludeLandmarkCrates = config.Bind(
            "Scope",
            "IncludeLandmarkCrates",
            true,
            "Ada ve terk edilmiş sal/kule loot kasalarını (LandmarkCrate*) da kapsar.");

        ExtraBarrelNamePatterns = config.Bind(
            "Scope",
            "ExtraBarrelNamePatterns",
            string.Empty,
            "Virgülle ayrılmış ek nesne/dropper adı kalıpları (isteğe bağlı).");

        FloatingBarrelChanceMultiplier = config.Bind(
            "Scope",
            "FloatingBarrelChanceMultiplier",
            1.0f,
            new ConfigDescription(
                "Yüzen variller için şans çarpanı (1.0 = normal, 0.5 = yarı şans, 1.5 = %50 daha şanslı).",
                new AcceptableValueRange<float>(0f, 5f)));

        FloatingCrateChanceMultiplier = config.Bind(
            "Scope",
            "FloatingCrateChanceMultiplier",
            1.0f,
            new ConfigDescription(
                "Yüzen kasalar için şans çarpanı.",
                new AcceptableValueRange<float>(0f, 5f)));

        LandmarkCrateChanceMultiplier = config.Bind(
            "Scope",
            "LandmarkCrateChanceMultiplier",
            1.0f,
            new ConfigDescription(
                "Ada/kule kasaları için şans çarpanı.",
                new AcceptableValueRange<float>(0f, 5f)));

        CookedVegetablePool = config.Bind(
            "Pools",
            "CookedVegetablePool",
            "Cooked_Potato,Cooked_Beet",
            "Klasik modda (EnableProgressionScaling=false) seçilecek pişmiş sebze ItemManager adları.");

        LeatherMeatPairs = config.Bind(
            "Pools",
            "LeatherMeatPairs",
            "Leather:Raw_GenericMeat",
            "Klasik modda deri ve ilişkili pişmemiş et çiftleri (DeriAdi:EtAdi).");

        MetalIngotItem = config.Bind(
            "Pools",
            "MetalIngotItem",
            "MetalIngot",
            "Klasik modda bonus metal külçe eşyasının Raft ItemManager adı.");

        PlankItem = config.Bind(
            "Pools",
            "PlankItem",
            "Plank",
            "Bonus tahta eşyasının Raft ItemManager adı.");

        PlasticItem = config.Bind(
            "Pools",
            "PlasticItem",
            "Plastic",
            "Bonus plastik eşyasının Raft ItemManager adı.");

        EnableProgressionScaling = config.Bind(
            "Progression",
            "EnableProgressionScaling",
            true,
            "true ise çıkan ekstra eşyalar açılmış araştırmalara, öğrenilmiş tariflere ve hikâye adalarına göre 5 evrede seviyelendirilir.");

        ProgressionMode = config.Bind(
            "Progression",
            "ProgressionMode",
            "Hybrid",
            "İlerleme ölçüm modu: Hybrid (araştırma + öğrenim + hikâye adaları), ResearchOnly veya StoryOnly.");

        ManualStageOverride = config.Bind(
            "Progression",
            "ManualStageOverride",
            -1,
            new ConfigDescription(
                "-1 = otomatik ilerleme takibi; 0..4 arası bir değer verilirse evreyi sabitler.",
                new AcceptableValueRange<int>(-1, 4)));

        RequireItemUnlockedForSpecialGrants = config.Bind(
            "Progression",
            "RequireItemUnlockedForSpecialGrants",
            true,
            "true ise aynı evredeki özel eşyalar (örn. MetalIngot, CopperIngot, BioFuel, TitaniumIngot) henüz araştırılmadıysa/önkoşulu açılmadıysa düşmez.");

        AllowLearnedCountFallback = config.Bind(
            "Progression",
            "AllowLearnedCountFallback",
            true,
            "true ise toplam öğrenilmiş tarif sayısı 10'u geçtiğinde Evre 1 otomatik açılır.");

        CreativeModeStage = config.Bind(
            "Progression",
            "CreativeModeStage",
            4,
            new ConfigDescription(
                "Tüm tariflerin baştan açık olduğu Creative/özel oyun modlarında kullanılacak varsayılan evre (0..4).",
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
                "Bu kademenin yüzde cinsinden tetiklenme olasılığı (örn. 5.0 = %5, 0.5 = %0.5). Hem nokta hem virgül desteklenir."),
            multiplier: config.Bind(
                section,
                "Multiplier",
                defaultMultiplier,
                new ConfigDescription(
                    "Varilin normal ganimetine uygulanacak çarpan.",
                    new AcceptableValueRange<int>(1, 100))),
            cookedVeg: config.Bind(
                section,
                "CookedVegetableAmount",
                defaultVeg,
                new ConfigDescription(
                    "Eklenecek yiyecek / pişmiş sebze adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            leather: config.Bind(
                section,
                "LeatherAmount",
                defaultLeather,
                new ConfigDescription(
                    "Evre 1 ve sonrasında eklenecek deri/yün adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            relatedRawMeat: config.Bind(
                section,
                "RelatedRawMeatAmount",
                defaultMeat,
                new ConfigDescription(
                    "Evre 1 ve sonrasında seçilen deriyle ilişkili pişmemiş et adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            ingotMin: config.Bind(
                section,
                "MetalIngotMin",
                defaultIngotMin,
                new ConfigDescription(
                    "Eklenecek minimum ana ilerleme malzemesi (Evreye göre Hurda / Metal / Bakır / Biyoyakıt / Titanyum) adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            ingotMax: config.Bind(
                section,
                "MetalIngotMax",
                defaultIngotMax,
                new ConfigDescription(
                    "Eklenecek maksimum ana ilerleme malzemesi adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            plank: config.Bind(
                section,
                "PlankAmount",
                defaultPlank,
                new ConfigDescription(
                    "Eklenecek tahta adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            plastic: config.Bind(
                section,
                "PlasticAmount",
                defaultPlastic,
                new ConfigDescription(
                    "Eklenecek plastik adedi.",
                    new AcceptableValueRange<int>(0, 500))));
    }

    private static StagePoolConfigEntries BindStagePool(ConfigFile config, string section, StageLootPool defaults)
    {
        return new StagePoolConfigEntries(
            foodPool: config.Bind(
                section,
                "FoodPool",
                string.Join(",", defaults.FoodPool),
                "Bu evrede seçilebilecek yiyecek ItemManager adları (virgülle ayrılmış)."),
            primaryMaterialPool: config.Bind(
                section,
                "PrimaryMaterialPool",
                string.Join(",", defaults.PrimaryMaterialPool),
                "Bu evrede seçilebilecek ana ilerleme malzemeleri (virgülle ayrılmış)."),
            secondaryMaterialPool: config.Bind(
                section,
                "SecondaryMaterialPool",
                string.Join(",", defaults.SecondaryMaterialPool),
                "Bu evrede seçilebilecek yardımcı malzemeler (virgülle ayrılmış)."),
            leatherMeatPairs: config.Bind(
                section,
                "LeatherMeatPairs",
                FormatPairs(defaults.LeatherMeatPairs),
                "Bu evredeki Deri:Et çiftleri (boş veya 'none' ise bu evrede deri/et düşmez)."));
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
            _cachedScope = null;
            _cachedProgressionOptions = null;
            _cachedStageCatalog = null;
        }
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
            tier1: Tier1.ToDefinition("Tier1", "5x Bonus", out _),
            tier2: Tier2.ToDefinition("Tier2", "7x Bonus", out _),
            tier3: Tier3.ToDefinition("Tier3", "10x Bonus", out _),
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
                    entry.LeatherMeatPairs.Value);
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
        LootTierDefinition t1 = Tier1.ToDefinition("Tier1", "5x Bonus", out bool w1);
        LootTierDefinition t2 = Tier2.ToDefinition("Tier2", "7x Bonus", out bool w2);
        LootTierDefinition t3 = Tier3.ToDefinition("Tier3", "10x Bonus", out bool w3);

        if (w1) log.LogWarning($"[Tier1_5x] ChancePercent ('{Tier1.ChancePercent.Value}') geçersiz veya >100; güvenli değere ({t1.Chance:P1}) çekildi.");
        if (w2) log.LogWarning($"[Tier2_7x] ChancePercent ('{Tier2.ChancePercent.Value}') geçersiz veya >100; güvenli değere ({t2.Chance:P1}) çekildi.");
        if (w3) log.LogWarning($"[Tier3_10x] ChancePercent ('{Tier3.ChancePercent.Value}') geçersiz veya >100; güvenli değere ({t3.Chance:P1}) çekildi.");

        float sum = t1.Chance + t2.Chance + t3.Chance;
        if (sum > 1.0f)
        {
            log.LogWarning(
                $"Kademe olasılıkları toplamı %100'ü aşıyor ({sum:P1}); çalışma anında orantılı olarak %100'e ölçeklenecek.");
        }

        CheckRangeWarning(log, "Tier1_5x", Tier1);
        CheckRangeWarning(log, "Tier2_7x", Tier2);
        CheckRangeWarning(log, "Tier3_10x", Tier3);

        if (!Enum.TryParse<ProgressionMode>(ProgressionMode.Value?.Trim() ?? string.Empty, ignoreCase: true, out _))
        {
            log.LogWarning($"[Progression] ProgressionMode '{ProgressionMode.Value}' geçersiz; 'Hybrid' kullanılacak.");
        }

        if (BarrelLootEngine.ParseCsvList(CookedVegetablePool.Value).Count == 0)
        {
            log.LogWarning("CookedVegetablePool boş; varsayılan (Cooked_Potato,Cooked_Beet) kullanılacak.");
        }

        if (BarrelLootEngine.ParseLeatherMeatPairs(LeatherMeatPairs.Value).Count == 0)
        {
            log.LogWarning("LeatherMeatPairs geçersiz/boş; varsayılan (Leather:Raw_GenericMeat) kullanılacak.");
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

    public StagePoolConfigEntries(
        ConfigEntry<string> foodPool,
        ConfigEntry<string> primaryMaterialPool,
        ConfigEntry<string> secondaryMaterialPool,
        ConfigEntry<string> leatherMeatPairs)
    {
        FoodPool = foodPool;
        PrimaryMaterialPool = primaryMaterialPool;
        SecondaryMaterialPool = secondaryMaterialPool;
        LeatherMeatPairs = leatherMeatPairs;
    }
}
