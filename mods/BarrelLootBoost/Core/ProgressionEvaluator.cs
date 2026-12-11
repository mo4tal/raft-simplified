using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public static class ProgressionEvaluator
{
    private static readonly string[] Stage4Learned =
    {
        "Placeable_CookingStand_Smelter_Electric",
        "Placeable_BatteryCharger",
        "Placeable_Electric_Purifier",
        "Placeable_CookingStand_Food_Electric",
        "Placeable_WindTurbine",
        "Placeable_BiofuelExtractor_Advanced",
        "Hook_Titanium",
        "Arrow_Titanium",
    };

    private static readonly string[] Stage4Researched =
    {
        "TitaniumIngot",
        "TitaniumOre",
        "Battery_Advanced",
    };

    private static readonly string[] Stage4Story =
    {
        "Landmark_VarunaPoint",
        "Landmark_Temperance",
        "Landmark_Utopia",
    };

    private static readonly string[] Stage3Learned =
    {
        "Placeable_BiofuelExtractor",
        "Placeable_Recycler",
        "Placeable_WaterTank",
        "Placeable_Juicer",
        "Placeable_ZiplineBase",
    };

    private static readonly string[] Stage3Researched =
    {
        "BioFuel",
        "ExplosivePowder",
        "ExplosiveGoo",
        "HoneyComb",
        "TrashCube",
    };

    private static readonly string[] Stage3Story =
    {
        "Landmark_CaravanIsland",
        "Landmark_Tangaroa",
    };

    private static readonly string[] Stage2Learned =
    {
        "Placeable_Reciever",
        "Placeable_Reciever_Antenna",
        "Placeable_MotorWheel",
        "Placeable_SteeringWheel",
        "Placeable_Storage_Large",
    };

    private static readonly string[] Stage2Researched =
    {
        "CopperIngot",
        "CopperOre",
        "CircuitBoard",
        "Battery",
        "Wool",
    };

    private static readonly string[] Stage2Story =
    {
        "Landmark_Vasagatan",
        "Landmark_Balboa",
    };

    private static readonly string[] Stage1Learned =
    {
        "Placeable_CookingStand_Smelter",
        "Placeable_CookingPot",
        "Hook_Scrap",
    };

    private static readonly string[] Stage1Researched =
    {
        "MetalIngot",
        "MetalOre",
        "Brick_Dry",
        "Glass",
        "VineGoo",
        "Leather",
    };

    private static readonly Dictionary<string, string[]> ItemPrerequisiteMatches =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["MetalIngot"] = new[] { "Placeable_CookingStand_Smelter", "MetalOre", "Brick_Dry" },
            ["MetalOre"] = new[] { "Placeable_CookingStand_Smelter", "MetalIngot" },
            ["Glass"] = new[] { "Placeable_CookingStand_Smelter", "Sand" },
            ["VineGoo"] = new[] { "Placeable_CookingStand_Smelter", "SeaVine" },
            ["Bolt"] = new[] { "Placeable_CookingStand_Smelter", "MetalIngot" },
            ["Hinge"] = new[] { "Placeable_CookingStand_Smelter", "MetalIngot" },
            ["Leather"] = new[] { "Placeable_CookingStand_Smelter", "Raw_GenericMeat" },
            ["Raw_GenericMeat"] = new[] { "Leather", "Placeable_CookingStand_Smelter" },
            ["Cooked_GenericMeat"] = new[] { "Leather", "Raw_GenericMeat", "Placeable_CookingStand_Smelter" },
            ["CopperIngot"] = new[] { "CopperOre", "Placeable_Reciever", "CircuitBoard" },
            ["CopperOre"] = new[] { "CopperIngot", "Placeable_Reciever" },
            ["CircuitBoard"] = new[] { "CopperIngot", "Placeable_Reciever", "VineGoo" },
            ["Battery"] = new[] { "CopperIngot", "Placeable_Reciever", "CircuitBoard" },
            ["Arrow_Metal"] = new[] { "MetalIngot", "Bolt", "Placeable_Reciever" },
            ["Wool"] = new[] { "Landmark_Balboa", "Landmark_Vasagatan", "Placeable_Reciever" },
            ["BioFuel"] = new[] { "Placeable_BiofuelExtractor", "HoneyComb", "Raw_GenericMeat" },
            ["HoneyComb"] = new[] { "Landmark_Balboa", "Placeable_BiofuelExtractor", "BioFuel" },
            ["ExplosivePowder"] = new[] { "ExplosiveGoo", "Landmark_CaravanIsland", "Landmark_Tangaroa" },
            ["TrashCube"] = new[] { "Placeable_Recycler", "Landmark_Tangaroa" },
            ["Claybowl_VegetableSoup"] = new[] { "Placeable_CookingPot", "Clay" },
            ["Claybowl_HeartyStew"] = new[] { "Placeable_CookingPot", "Landmark_CaravanIsland" },
            ["TitaniumIngot"] = new[] { "TitaniumOre", "Placeable_CookingStand_Smelter_Electric", "Landmark_VarunaPoint" },
            ["TitaniumOre"] = new[] { "TitaniumIngot", "Placeable_CookingStand_Smelter_Electric", "Landmark_VarunaPoint" },
            ["Battery_Advanced"] = new[] { "TitaniumIngot", "Placeable_BatteryCharger", "Placeable_CookingStand_Smelter_Electric" },
            ["Arrow_Titanium"] = new[] { "TitaniumIngot", "Landmark_VarunaPoint", "Landmark_Temperance" },
            ["ClayPlate_BBQ"] = new[] { "Placeable_CookingPot", "Landmark_Tangaroa", "Landmark_VarunaPoint" },
            ["ClayPlate_SharkDinner"] = new[] { "Placeable_CookingPot", "Landmark_Tangaroa", "Landmark_VarunaPoint" },
        };

    public static string GetStageDisplayName(ProgressionStage stage)
    {
        return stage switch
        {
            ProgressionStage.Stage0_EarlyRaft => "Evre 0: Erken Sal",
            ProgressionStage.Stage1_SmelterMetal => "Evre 1: Fırın ve Metal",
            ProgressionStage.Stage2_NavigationCopper => "Evre 2: Navigasyon ve Bakır",
            ProgressionStage.Stage3_BiofuelIndustry => "Evre 3: Biyoyakıt ve Endüstri",
            ProgressionStage.Stage4_TitaniumElectric => "Evre 4: Titanyum ve Elektrik",
            _ => $"Evre {(int)stage}",
        };
    }

    public static ProgressionEvaluation Evaluate(ProgressionSnapshot? snapshot, ProgressionOptions? options)
    {
        ProgressionSnapshot safeSnapshot = snapshot ?? ProgressionSnapshot.Empty;
        ProgressionOptions safeOptions = options ?? ProgressionOptions.CreateDefault();

        if (safeOptions.ManualStageOverride >= 0)
        {
            var forcedStage = (ProgressionStage)Math.Clamp(safeOptions.ManualStageOverride, 0, 4);
            return new ProgressionEvaluation(
                forcedStage,
                GetStageDisplayName(forcedStage),
                $"Manuel evre seçimi ({(int)forcedStage})",
                safeSnapshot);
        }

        if (safeSnapshot.IsCreativeOrLearnAll)
        {
            ProgressionStage creativeStage = safeOptions.CreativeModeStage;
            return new ProgressionEvaluation(
                creativeStage,
                GetStageDisplayName(creativeStage),
                "Creative / Tüm tarifler açık",
                safeSnapshot);
        }

        bool useResearch = safeOptions.Mode == ProgressionMode.Hybrid || safeOptions.Mode == ProgressionMode.ResearchOnly;
        bool useStory = safeOptions.Mode == ProgressionMode.Hybrid || safeOptions.Mode == ProgressionMode.StoryOnly;

        if (TryMatchStage(
                safeSnapshot,
                useResearch ? Stage4Learned : Array.Empty<string>(),
                useResearch ? Stage4Researched : Array.Empty<string>(),
                useStory ? Stage4Story : Array.Empty<string>(),
                out string reason4))
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage4_TitaniumElectric,
                GetStageDisplayName(ProgressionStage.Stage4_TitaniumElectric),
                reason4,
                safeSnapshot);
        }

        if (TryMatchStage(
                safeSnapshot,
                useResearch ? Stage3Learned : Array.Empty<string>(),
                useResearch ? Stage3Researched : Array.Empty<string>(),
                useStory ? Stage3Story : Array.Empty<string>(),
                out string reason3))
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage3_BiofuelIndustry,
                GetStageDisplayName(ProgressionStage.Stage3_BiofuelIndustry),
                reason3,
                safeSnapshot);
        }

        if (TryMatchStage(
                safeSnapshot,
                useResearch ? Stage2Learned : Array.Empty<string>(),
                useResearch ? Stage2Researched : Array.Empty<string>(),
                useStory ? Stage2Story : Array.Empty<string>(),
                out string reason2))
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage2_NavigationCopper,
                GetStageDisplayName(ProgressionStage.Stage2_NavigationCopper),
                reason2,
                safeSnapshot);
        }

        if (TryMatchStage(
                safeSnapshot,
                useResearch ? Stage1Learned : Array.Empty<string>(),
                useResearch ? Stage1Researched : Array.Empty<string>(),
                Array.Empty<string>(),
                out string reason1))
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage1_SmelterMetal,
                GetStageDisplayName(ProgressionStage.Stage1_SmelterMetal),
                reason1,
                safeSnapshot);
        }

        if (useResearch && safeOptions.AllowLearnedCountFallback && safeSnapshot.TotalLearnedCount >= 10)
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage1_SmelterMetal,
                GetStageDisplayName(ProgressionStage.Stage1_SmelterMetal),
                $"Öğrenilen tarif sayısı ({safeSnapshot.TotalLearnedCount} >= 10)",
                safeSnapshot);
        }

        return new ProgressionEvaluation(
            ProgressionStage.Stage0_EarlyRaft,
            GetStageDisplayName(ProgressionStage.Stage0_EarlyRaft),
            "Başlangıç seviyesi",
            safeSnapshot);
    }

    public static bool IsSpecialItemEligible(
        string itemName,
        ProgressionStage nativeStage,
        ProgressionEvaluation evaluation,
        ProgressionOptions options)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return false;
        }

        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        if (evaluation == null)
        {
            throw new ArgumentNullException(nameof(evaluation));
        }

        if (!options.RequireItemUnlockedForSpecialGrants ||
            options.ManualStageOverride >= 0 ||
            evaluation.Snapshot.IsCreativeOrLearnAll)
        {
            return true;
        }

        if (evaluation.Stage > nativeStage)
        {
            return true;
        }

        if (evaluation.Stage < nativeStage)
        {
            return false;
        }

        if (nativeStage == ProgressionStage.Stage0_EarlyRaft)
        {
            return true;
        }

        if (!ItemPrerequisiteMatches.TryGetValue(itemName.Trim(), out string[]? prereqs) || prereqs == null)
        {
            return true;
        }

        ProgressionSnapshot snap = evaluation.Snapshot;
        if (snap.HasResearched(itemName) || snap.HasLearned(itemName))
        {
            return true;
        }

        for (int i = 0; i < prereqs.Length; i++)
        {
            string prereq = prereqs[i];
            if (snap.HasResearched(prereq) || snap.HasLearned(prereq) || snap.HasStoryLocation(prereq))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryMatchStage(
        ProgressionSnapshot snapshot,
        string[] learnedMilestones,
        string[] researchedMilestones,
        string[] storyMilestones,
        out string matchedReason)
    {
        for (int i = 0; i < learnedMilestones.Length; i++)
        {
            string recipe = learnedMilestones[i];
            if (snapshot.HasLearned(recipe))
            {
                matchedReason = $"Tarif öğrenildi: {recipe}";
                return true;
            }
        }

        for (int i = 0; i < researchedMilestones.Length; i++)
        {
            string item = researchedMilestones[i];
            if (snapshot.HasResearched(item))
            {
                matchedReason = $"Öğe araştırıldı: {item}";
                return true;
            }
        }

        for (int i = 0; i < storyMilestones.Length; i++)
        {
            string story = storyMilestones[i];
            if (snapshot.HasStoryLocation(story))
            {
                matchedReason = $"Hikâye konumu açıldı: {story}";
                return true;
            }
        }

        matchedReason = string.Empty;
        return false;
    }
}
