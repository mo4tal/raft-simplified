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
    public IReadOnlyList<string> FallbackBasicPool { get; }
    public IReadOnlyList<string> FallbackFoodPool { get; }

    public StageLootPool(
        ProgressionStage stage,
        IReadOnlyList<string> foodPool,
        IReadOnlyList<string> primaryMaterialPool,
        IReadOnlyList<string> secondaryMaterialPool,
        IReadOnlyList<LeatherMeatPair> leatherMeatPairs,
        IReadOnlyList<string>? fallbackBasicPool = null,
        IReadOnlyList<string>? fallbackFoodPool = null)
    {
        Stage = stage;
        FoodPool = foodPool ?? throw new ArgumentNullException(nameof(foodPool));
        PrimaryMaterialPool = primaryMaterialPool ?? throw new ArgumentNullException(nameof(primaryMaterialPool));
        SecondaryMaterialPool = secondaryMaterialPool ?? throw new ArgumentNullException(nameof(secondaryMaterialPool));
        LeatherMeatPairs = leatherMeatPairs ?? throw new ArgumentNullException(nameof(leatherMeatPairs));
        FallbackBasicPool = fallbackBasicPool ?? DefaultFallbackBasic;
        FallbackFoodPool = fallbackFoodPool ?? DefaultFallbackFood;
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
                foodPool: new[] { "Cooked_Potato", "Cooked_Beet" },
                primaryMaterialPool: new[] { "Scrap", "Rope", "Nail" },
                secondaryMaterialPool: new[] { "Thatch", "Stone" },
                leatherMeatPairs: Array.Empty<LeatherMeatPair>(),
                fallbackBasicPool: new[] { "Scrap", "Rope", "Nail" }),

            [ProgressionStage.Stage1_SmelterMetal] = new StageLootPool(
                stage: ProgressionStage.Stage1_SmelterMetal,
                foodPool: new[] { "Cooked_Potato", "Cooked_Beet", "Cooked_GenericMeat" },
                primaryMaterialPool: new[] { "MetalIngot", "MetalOre" },
                secondaryMaterialPool: new[] { "Glass", "VineGoo", "Bolt", "Hinge", "Clay", "Sand" },
                leatherMeatPairs: new[] { new LeatherMeatPair("Leather", "Raw_GenericMeat") },
                fallbackBasicPool: new[] { "Scrap", "Clay", "Sand", "Rope" }),

            [ProgressionStage.Stage2_NavigationCopper] = new StageLootPool(
                stage: ProgressionStage.Stage2_NavigationCopper,
                foodPool: new[] { "Cooked_GenericMeat", "Cooked_Salmon", "Cooked_Catfish" },
                primaryMaterialPool: new[] { "CopperIngot", "MetalIngot" },
                secondaryMaterialPool: new[] { "CircuitBoard", "Battery", "Arrow_Metal", "Wool" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "MetalIngot", "Glass", "VineGoo", "Bolt" }),

            [ProgressionStage.Stage3_BiofuelIndustry] = new StageLootPool(
                stage: ProgressionStage.Stage3_BiofuelIndustry,
                foodPool: new[] { "Claybowl_VegetableSoup", "Claybowl_HeartyStew", "Cooked_Shark" },
                primaryMaterialPool: new[] { "BioFuel", "CopperIngot", "MetalIngot" },
                secondaryMaterialPool: new[] { "HoneyComb", "ExplosivePowder", "TrashCube", "CircuitBoard", "Dirt" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "CopperIngot", "MetalIngot", "CircuitBoard" }),

            [ProgressionStage.Stage4_TitaniumElectric] = new StageLootPool(
                stage: ProgressionStage.Stage4_TitaniumElectric,
                foodPool: new[] { "ClayPlate_BBQ", "ClayPlate_SharkDinner", "Claybowl_HeartyStew" },
                primaryMaterialPool: new[] { "TitaniumIngot", "TitaniumOre", "BioFuel" },
                secondaryMaterialPool: new[] { "Battery_Advanced", "Arrow_Titanium", "CircuitBoard", "ExplosivePowder", "TrashCube" },
                leatherMeatPairs: new[]
                {
                    new LeatherMeatPair("Leather", "Raw_GenericMeat"),
                    new LeatherMeatPair("Wool", "Raw_GenericMeat"),
                },
                fallbackBasicPool: new[] { "CopperIngot", "MetalIngot", "BioFuel" }),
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
        string? leatherMeatCsv)
    {
        if (basePool == null)
        {
            throw new ArgumentNullException(nameof(basePool));
        }

        IReadOnlyList<string> food = BarrelLootEngine.ParseCsvList(foodCsv);
        IReadOnlyList<string> primary = BarrelLootEngine.ParseCsvList(primaryCsv);
        IReadOnlyList<string> secondary = BarrelLootEngine.ParseCsvList(secondaryCsv);
        IReadOnlyList<LeatherMeatPair> pairs = BarrelLootEngine.ParseLeatherMeatPairs(leatherMeatCsv);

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
            fallbackFoodPool: basePool.FallbackFoodPool);
    }
}
