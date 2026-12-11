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
    public ConfigEntry<bool> MultiplyNonStackableItems { get; }
    public ConfigEntry<int> MaxSingleGrantAmount { get; }

    public ConfigEntry<bool> IncludeFloatingBarrels { get; }
    public ConfigEntry<bool> IncludeFloatingCrates { get; }
    public ConfigEntry<bool> IncludeLandmarkCrates { get; }
    public ConfigEntry<string> ExtraBarrelNamePatterns { get; }

    public ConfigEntry<string> CookedVegetablePool { get; }
    public ConfigEntry<string> LeatherMeatPairs { get; }
    public ConfigEntry<string> MetalIngotItem { get; }
    public ConfigEntry<string> PlankItem { get; }
    public ConfigEntry<string> PlasticItem { get; }

    public TierConfigEntries Tier1 { get; }
    public TierConfigEntries Tier2 { get; }
    public TierConfigEntries Tier3 { get; }

    public BarrelLootConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Modu etkinleştirir veya devre dışı bırakır.");

        LogBonusTriggers = config.Bind(
            "General",
            "LogBonusTriggers",
            true,
            "5x / 7x / 10x bonus tetiklendiğinde BepInEx loguna özet yazar.");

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

        IncludeFloatingBarrels = config.Bind(
            "Scope",
            "IncludeFloatingBarrels",
            true,
            "Denizdeki yüzen varilleri (Pickup_Floating_Barrel) kapsar.");

        IncludeFloatingCrates = config.Bind(
            "Scope",
            "IncludeFloatingCrates",
            true,
            "Denizdeki yüzen tahta kasaları (Pickup_Floating_Box) da varil çeşidi olarak kapsar.");

        IncludeLandmarkCrates = config.Bind(
            "Scope",
            "IncludeLandmarkCrates",
            true,
            "Ada ve terk edilmiş sal/kule loot kasalarını (LandmarkCrate*) da varil/kasa çeşidi olarak kapsar.");

        ExtraBarrelNamePatterns = config.Bind(
            "Scope",
            "ExtraBarrelNamePatterns",
            string.Empty,
            "Virgülle ayrılmış ek nesne/dropper adı kalıpları (isteğe bağlı).");

        CookedVegetablePool = config.Bind(
            "Pools",
            "CookedVegetablePool",
            "Cooked_Potato,Cooked_Beet",
            "Rastgele seçilecek pişmiş sebze ItemManager adları (virgülle ayrılmış).");

        LeatherMeatPairs = config.Bind(
            "Pools",
            "LeatherMeatPairs",
            "Leather:Raw_GenericMeat",
            "Deri ve onunla ilişkili pişmemiş et çiftleri (DeriAdi:EtAdi biçiminde, virgülle ayrılmış).");

        MetalIngotItem = config.Bind(
            "Pools",
            "MetalIngotItem",
            "MetalIngot",
            "Bonus metal külçe eşyasının Raft ItemManager adı.");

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

        Tier1 = BindTier(
            config,
            section: "Tier1_5x",
            defaultChance: 0.05f,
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
            defaultChance: 0.03f,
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
            defaultChance: 0.01f,
            defaultMultiplier: 10,
            defaultVeg: 8,
            defaultLeather: 5,
            defaultMeat: 5,
            defaultIngotMin: 5,
            defaultIngotMax: 8,
            defaultPlank: 5,
            defaultPlastic: 8);
    }

    private static TierConfigEntries BindTier(
        ConfigFile config,
        string section,
        float defaultChance,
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
            chance: config.Bind(
                section,
                "Chance",
                defaultChance,
                new ConfigDescription(
                    "Bu kademenin bağımsız tetiklenme olasılığı (0.05 = %5).",
                    new AcceptableValueRange<float>(0f, 1f))),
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
                    "Eklenecek pişmiş sebze adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            leather: config.Bind(
                section,
                "LeatherAmount",
                defaultLeather,
                new ConfigDescription(
                    "Eklenecek rastgele deri adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            relatedRawMeat: config.Bind(
                section,
                "RelatedRawMeatAmount",
                defaultMeat,
                new ConfigDescription(
                    "Seçilen deri ile ilişkili pişmemiş et adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            ingotMin: config.Bind(
                section,
                "MetalIngotMin",
                defaultIngotMin,
                new ConfigDescription(
                    "Eklenecek minimum metal ingot adedi.",
                    new AcceptableValueRange<int>(0, 500))),
            ingotMax: config.Bind(
                section,
                "MetalIngotMax",
                defaultIngotMax,
                new ConfigDescription(
                    "Eklenecek maksimum metal ingot adedi.",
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

    public BarrelLootSettings BuildSettings()
    {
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

        return new BarrelLootSettings(
            tier1: Tier1.ToDefinition("Tier1", "5x Bonus"),
            tier2: Tier2.ToDefinition("Tier2", "7x Bonus"),
            tier3: Tier3.ToDefinition("Tier3", "10x Bonus"),
            cookedVegetablePool: vegPool,
            leatherMeatPairs: pairs,
            metalIngotItem: MetalIngotItem.Value,
            plankItem: PlankItem.Value,
            plasticItem: PlasticItem.Value,
            maxSingleGrantAmount: MaxSingleGrantAmount.Value);
    }

    public BarrelScopeOptions BuildScopeOptions()
    {
        return new BarrelScopeOptions(
            includeFloatingBarrels: IncludeFloatingBarrels.Value,
            includeFloatingCrates: IncludeFloatingCrates.Value,
            includeLandmarkCrates: IncludeLandmarkCrates.Value,
            extraNamePatterns: BarrelLootEngine.ParseCsvList(ExtraBarrelNamePatterns.Value));
    }

    public void ValidateAndLogWarnings(ManualLogSource log)
    {
        float sum = Tier1.Chance.Value + Tier2.Chance.Value + Tier3.Chance.Value;
        if (sum > 1.0f)
        {
            log.LogWarning(
                $"Kademe olasılıkları toplamı 1.0'ı aşıyor ({sum:P1}); çalışma anında orantılı olarak 1.0'a ölçeklenecek.");
        }

        CheckRangeWarning(log, "Tier1_5x", Tier1);
        CheckRangeWarning(log, "Tier2_7x", Tier2);
        CheckRangeWarning(log, "Tier3_10x", Tier3);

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
    public ConfigEntry<float> Chance { get; }
    public ConfigEntry<int> Multiplier { get; }
    public ConfigEntry<int> CookedVegetableAmount { get; }
    public ConfigEntry<int> LeatherAmount { get; }
    public ConfigEntry<int> RelatedRawMeatAmount { get; }
    public ConfigEntry<int> MetalIngotMin { get; }
    public ConfigEntry<int> MetalIngotMax { get; }
    public ConfigEntry<int> PlankAmount { get; }
    public ConfigEntry<int> PlasticAmount { get; }

    public TierConfigEntries(
        ConfigEntry<float> chance,
        ConfigEntry<int> multiplier,
        ConfigEntry<int> cookedVeg,
        ConfigEntry<int> leather,
        ConfigEntry<int> relatedRawMeat,
        ConfigEntry<int> ingotMin,
        ConfigEntry<int> ingotMax,
        ConfigEntry<int> plank,
        ConfigEntry<int> plastic)
    {
        Chance = chance;
        Multiplier = multiplier;
        CookedVegetableAmount = cookedVeg;
        LeatherAmount = leather;
        RelatedRawMeatAmount = relatedRawMeat;
        MetalIngotMin = ingotMin;
        MetalIngotMax = ingotMax;
        PlankAmount = plank;
        PlasticAmount = plastic;
    }

    public LootTierDefinition ToDefinition(string id, string displayName)
    {
        return new LootTierDefinition(
            id: id,
            displayName: displayName,
            chance: Chance.Value,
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
