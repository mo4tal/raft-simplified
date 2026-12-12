using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public sealed class StageLootPool
{
    private static readonly string[] DefaultFallbackFood = { "Cooked_Potato", "Cooked_Beet" };
    private static readonly string[] DefaultFallbackBasic = { "Scrap", "Rope", "Plank", "Plastic" };

    public ProgressionStage Stage { get; }
    public IReadOnlyList<string> FoodPool { get; }
    public IReadOnlyList<string> PrimaryMaterialPool { get; }
    public IReadOnlyList<string> SecondaryMaterialPool { get; }
    public IReadOnlyList<LeatherMeatPair> LeatherMeatPairs { get; }
    public IReadOnlyList<string> BaseSupplyPool { get; }
    public IReadOnlyList<string> ComponentPool { get; }
    public IReadOnlyList<string> ProvisionPool { get; }
    public IReadOnlyList<string> RareSalvagePool { get; }
    public IReadOnlyList<string> FallbackBasicPool { get; }
    public IReadOnlyList<string> FallbackFoodPool { get; }

    public StageLootPool(
        ProgressionStage stage,
        IReadOnlyList<string> foodPool,
        IReadOnlyList<string> primaryMaterialPool,
        IReadOnlyList<string> secondaryMaterialPool,
        IReadOnlyList<LeatherMeatPair> leatherMeatPairs,
        IReadOnlyList<string>? fallbackBasicPool = null,
        IReadOnlyList<string>? fallbackFoodPool = null,
        IReadOnlyList<string>? baseSupplyPool = null,
        IReadOnlyList<string>? componentPool = null,
        IReadOnlyList<string>? provisionPool = null,
        IReadOnlyList<string>? rareSalvagePool = null)
    {
        Stage = stage;
        FoodPool = foodPool ?? throw new ArgumentNullException(nameof(foodPool));
        PrimaryMaterialPool = primaryMaterialPool ?? throw new ArgumentNullException(nameof(primaryMaterialPool));
        SecondaryMaterialPool = secondaryMaterialPool ?? throw new ArgumentNullException(nameof(secondaryMaterialPool));
        LeatherMeatPairs = leatherMeatPairs ?? throw new ArgumentNullException(nameof(leatherMeatPairs));
        FallbackBasicPool = fallbackBasicPool ?? DefaultFallbackBasic;
        FallbackFoodPool = fallbackFoodPool ?? DefaultFallbackFood;
        BaseSupplyPool = baseSupplyPool ?? DefaultFallbackBasic;
        ComponentPool = componentPool ?? SecondaryMaterialPool;
        ProvisionPool = provisionPool ?? FoodPool;
        RareSalvagePool = rareSalvagePool ?? PrimaryMaterialPool;
    }
}

public static class TieredLootCatalog
{
    private static readonly IReadOnlyDictionary<ProgressionStage, StageLootPool> DefaultCatalog =
        BuildDefaultCatalog();

    public static IReadOnlyDictionary<ProgressionStage, StageLootPool> Default => DefaultCatalog;

    public static IReadOnlyDictionary<ProgressionStage, StageLootPool> CreateDefaultCatalog()
    {
        return BuildDefaultCatalog();
    }

    private static IReadOnlyDictionary<ProgressionStage, StageLootPool> BuildDefaultCatalog()
    {
        return new Dictionary<ProgressionStage, StageLootPool>
        {
            [ProgressionStage.Stage0_EarlyRaft] = new StageLootPool(
                stage: ProgressionStage.Stage0_EarlyRaft,
                foodPool: new[] { "Cooked_Potato", "Cooked_Beet", "Coconut", "Mango" },
                primaryMaterialPool: new[] { "Scrap", "Rope", "Nail" },
                secondaryMaterialPool: new[] { "Thatch", "Stone", "Clay", "Sand" },
                leatherMeatPairs: Array.Empty<LeatherMeatPair>(),
                fallbackBasicPool: new[] { "Scrap", "Rope", "Nail", "Plank", "Plastic" },
                fallbackFoodPool: new[] { "Cooked_Potato", "Cooked_Beet", "Coconut" },
                baseSupplyPool: new[] { "Plank", "Plastic", "Thatch", "Rope", "Stone" },
                componentPool: new[] { "Scrap", "Nail", "Rope", "Clay", "Sand", "Seed_Palm", "Flower_Red", "Flower_Yellow" },
                provisionPool: new[] { "Cooked_Potato", "Cooked_Beet", "Coconut", "Mango", "Pineapple", "Watermelon" },
                rareSalvagePool: new[] { "FishingBait_Simple", "HealingSalve", "Seed_Pineapple", "Seed_Mango", "Scrap" }),

            [ProgressionStage.Stage1_SmelterMetal] = new StageLootPool(
                stage: ProgressionStage.Stage1_SmelterMetal,
                foodPool: new[] { "Cooked_Potato", "Cooked_Beet", "Cooked_GenericMeat", "Cooked_Pomfret", "Cooked_Mackerel" },
                primaryMaterialPool: new[] { "MetalIngot", "MetalOre" },
                secondaryMaterialPool: new[] { "Glass", "VineGoo", "Bolt", "Hinge", "Clay", "Sand", "Brick_Dry" },
                leatherMeatPairs: new[] { new LeatherMeatPair("Leather", "Raw_GenericMeat") },
                fallbackBasicPool: new[] { "Scrap", "Clay", "Sand", "Rope", "Nail" },
                fallbackFoodPool: new[] { "Cooked_Potato", "Cooked_Beet", "Cooked_Pomfret" },
                baseSupplyPool: new[] { "Plank", "Plastic", "Rope", "Nail", "Clay", "Sand" },
                componentPool: new[] { "MetalOre", "VineGoo", "Glass", "Bolt", "Hinge", "Brick_Dry", "SeaVine", "Feather" },
                provisionPool: new[] { "Cooked_GenericMeat", "Cooked_Mackerel", "Cooked_Tilapia", "Mango", "Pineapple", "HealingSalve", "Claybowl_SimpleFishStew" },
                rareSalvagePool: new[] { "MetalIngot", "HealingSalve", "FishingBait_Simple", "SharkBait", "Cassette_Classical" }),

            [ProgressionStage.Stage2_NavigationCopper] = new StageLootPool(
                stage: ProgressionStage.Stage2_NavigationCopper,
                foodPool: new[] { "Cooked_GenericMeat", "Cooked_Salmon", "Cooked_Catfish", "Claybowl_VegetableSoup" },
                primaryMaterialPool: new[] { "CopperIngot", "MetalIngot" },
                secondaryMaterialPool: new[] { "CircuitBoard", "Battery", "Arrow_Metal", "Wool", "Bolt", "Hinge" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "MetalIngot", "Glass", "VineGoo", "Bolt" },
                fallbackFoodPool: new[] { "Cooked_GenericMeat", "Cooked_Salmon" },
                baseSupplyPool: new[] { "Plank", "Plastic", "Rope", "Nail", "Scrap", "Glass" },
                componentPool: new[] { "CopperOre", "MetalIngot", "VineGoo", "CircuitBoard", "Bolt", "Hinge", "Wool", "SilverAlgae" },
                provisionPool: new[] { "Cooked_Salmon", "Cooked_Catfish", "Banana", "Strawberry", "HealingSalve", "Jar_Honey", "Claybowl_VegetableSoup", "DrinkingGlass_SimpleSmoothie" },
                rareSalvagePool: new[] { "CopperIngot", "Battery", "CircuitBoard", "FishingBait_Advanced", "TradeToken", "Cassette_Rock" }),

            [ProgressionStage.Stage3_BiofuelIndustry] = new StageLootPool(
                stage: ProgressionStage.Stage3_BiofuelIndustry,
                foodPool: new[] { "Claybowl_VegetableSoup", "Claybowl_HeartyStew", "Cooked_Shark", "ClayPlate_MushroomOmelette" },
                primaryMaterialPool: new[] { "BioFuel", "CopperIngot", "MetalIngot" },
                secondaryMaterialPool: new[] { "HoneyComb", "ExplosivePowder", "Trashcube", "CircuitBoard", "Dirt", "HealingSalve_Good" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "CopperIngot", "MetalIngot", "CircuitBoard" },
                fallbackFoodPool: new[] { "Cooked_Salmon", "Cooked_Shark" },
                baseSupplyPool: new[] { "Plank", "Plastic", "Scrap", "Rope", "Nail", "Dirt" },
                componentPool: new[] { "CopperIngot", "MetalIngot", "HoneyComb", "ExplosiveGoo", "ExplosivePowder", "CircuitBoard", "SilverAlgae" },
                provisionPool: new[] { "Claybowl_HeartyStew", "Claybowl_VegetableSoup", "Cooked_Shark", "HealingSalve_Good", "Jar_Honey", "DrinkingGlass_SilverSmoothie" },
                rareSalvagePool: new[] { "BioFuel", "Trashcube", "HealingSalve_Good", "FishingBait_Expert", "TradeToken", "Cassette_Pop" }),

            [ProgressionStage.Stage4_TitaniumElectric] = new StageLootPool(
                stage: ProgressionStage.Stage4_TitaniumElectric,
                foodPool: new[] { "ClayPlate_BBQ", "ClayPlate_SharkDinner", "Claybowl_HeartyStew", "ClayPlate_Sushi" },
                primaryMaterialPool: new[] { "TitaniumIngot", "TitaniumOre", "BioFuel" },
                secondaryMaterialPool: new[] { "Battery_Advanced", "Arrow_Titanium", "CircuitBoard", "ExplosivePowder", "Trashcube" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "CopperIngot", "MetalIngot", "BioFuel" },
                fallbackFoodPool: new[] { "Claybowl_HeartyStew", "Cooked_Shark" },
                baseSupplyPool: new[] { "Plank", "Plastic", "Scrap", "MetalIngot", "CopperIngot" },
                componentPool: new[] { "TitaniumOre", "BioFuel", "CircuitBoard", "ExplosivePowder", "Trashcube", "Arrow_Titanium" },
                provisionPool: new[] { "ClayPlate_BBQ", "ClayPlate_SharkDinner", "ClayPlate_Sushi", "Claybowl_HeartyStew", "HealingSalve_Good" },
                rareSalvagePool: new[] { "TitaniumIngot", "Battery_Advanced", "HealingSalve_Good", "TradeToken", "Cassette_EDM" }),
        };
    }

    public static StageLootPool ResolveStagePool(
        ProgressionStage stage,
        IReadOnlyDictionary<ProgressionStage, StageLootPool>? catalog = null)
    {
        IReadOnlyDictionary<ProgressionStage, StageLootPool> source = catalog ?? DefaultCatalog;
        if (source.TryGetValue(stage, out StageLootPool? pool) && pool != null)
        {
            return pool;
        }

        return source[ProgressionStage.Stage0_EarlyRaft];
    }

    public static StageLootPool ApplyOverrides(
        StageLootPool basePool,
        string? foodCsv,
        string? primaryCsv,
        string? secondaryCsv,
        string? leatherMeatCsv,
        string? baseSupplyCsv = null,
        string? componentCsv = null,
        string? provisionCsv = null,
        string? rareSalvageCsv = null)
    {
        if (basePool == null)
        {
            throw new ArgumentNullException(nameof(basePool));
        }

        IReadOnlyList<string> food = BarrelLootEngine.ParseCsvList(foodCsv);
        IReadOnlyList<string> primary = BarrelLootEngine.ParseCsvList(primaryCsv);
        IReadOnlyList<string> secondary = BarrelLootEngine.ParseCsvList(secondaryCsv);
        IReadOnlyList<LeatherMeatPair> pairs = BarrelLootEngine.ParseLeatherMeatPairs(leatherMeatCsv);
        IReadOnlyList<string> baseSupply = BarrelLootEngine.ParseCsvList(baseSupplyCsv);
        IReadOnlyList<string> component = BarrelLootEngine.ParseCsvList(componentCsv);
        IReadOnlyList<string> provision = BarrelLootEngine.ParseCsvList(provisionCsv);
        IReadOnlyList<string> rare = BarrelLootEngine.ParseCsvList(rareSalvageCsv);

        return new StageLootPool(
            stage: basePool.Stage,
            foodPool: food.Count > 0 ? food : basePool.FoodPool,
            primaryMaterialPool: primary.Count > 0 ? primary : basePool.PrimaryMaterialPool,
            secondaryMaterialPool: secondary.Count > 0 ? secondary : basePool.SecondaryMaterialPool,
            leatherMeatPairs: !string.IsNullOrWhiteSpace(leatherMeatCsv)
                ? (leatherMeatCsv.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)
                    ? Array.Empty<LeatherMeatPair>()
                    : (pairs.Count > 0 ? pairs : basePool.LeatherMeatPairs))
                : basePool.LeatherMeatPairs,
            fallbackBasicPool: basePool.FallbackBasicPool,
            fallbackFoodPool: basePool.FallbackFoodPool,
            baseSupplyPool: baseSupply.Count > 0 ? baseSupply : basePool.BaseSupplyPool,
            componentPool: component.Count > 0 ? component : basePool.ComponentPool,
            provisionPool: provision.Count > 0 ? provision : basePool.ProvisionPool,
            rareSalvagePool: rare.Count > 0 ? rare : basePool.RareSalvagePool);
    }
}
