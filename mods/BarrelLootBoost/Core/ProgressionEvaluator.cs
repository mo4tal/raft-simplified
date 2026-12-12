using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public static class ProgressionEvaluator
{
    // 15 seviye (5 Evre x 3 Derece) için kümülatif Kurtarma XP eşikleri:
    // Evre 0: Sv1=0, Sv2=12, Sv3=28
    // Evre 1: Sv4=42, Sv5=65, Sv6=90
    // Evre 2: Sv7=120, Sv8=155, Sv9=195
    // Evre 3: Sv10=240, Sv11=290, Sv12=345
    // Evre 4: Sv13=405, Sv14=475, Sv15=550
    private static readonly int[] LevelXpThresholds =
    {
        0,   // Level 1  (Evre 0 - Derece I)
        12,  // Level 2  (Evre 0 - Derece II)
        28,  // Level 3  (Evre 0 - Derece III)
        42,  // Level 4  (Evre 1 - Derece I)
        65,  // Level 5  (Evre 1 - Derece II)
        90,  // Level 6  (Evre 1 - Derece III)
        120, // Level 7  (Evre 2 - Derece I)
        155, // Level 8  (Evre 2 - Derece II)
        195, // Level 9  (Evre 2 - Derece III)
        240, // Level 10 (Evre 3 - Derece I)
        290, // Level 11 (Evre 3 - Derece II)
        345, // Level 12 (Evre 3 - Derece III)
        405, // Level 13 (Evre 4 - Derece I)
        475, // Level 14 (Evre 4 - Derece II)
        550, // Level 15 (Evre 4 - Derece III)
    };

    private static readonly string[] LevelTitles =
    {
        "Kazazede Toplayıcı",        // 1
        "Akıntı Gözcüsü",            // 2
        "Açık Deniz Kancacısı",      // 3
        "Pota Çırağı",               // 4
        "Demir Omurga Ustası",       // 5
        "Fener Kulesi Kaptanı",      // 6
        "Frekans Avcısı",            // 7
        "Bakır Rota Rehberi",        // 8
        "Açık Okyanus Seyyahı",      // 9
        "Biyoyakıt Teknisyeni",      // 10
        "Kubbe Konvoyu Tedarikçisi", // 11
        "Derin Su Kurtarıcısı",      // 12
        "Titanyum Donanma Mimarı",   // 13
        "Buzul Fırtınası Öncüsü",    // 14
        "Utopia Ufuk Amirali",       // 15
    };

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
        "Placeable_Watertank",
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
        "Trashcube",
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
            ["SharkBait"] = new[] { "Placeable_CookingStand_Smelter", "MetalIngot", "Rope" },
            ["CopperIngot"] = new[] { "CopperOre", "Placeable_Reciever", "CircuitBoard" },
            ["CopperOre"] = new[] { "CopperIngot", "Placeable_Reciever" },
            ["CircuitBoard"] = new[] { "CopperIngot", "Placeable_Reciever", "VineGoo" },
            ["Battery"] = new[] { "CopperIngot", "Placeable_Reciever", "CircuitBoard" },
            ["Arrow_Metal"] = new[] { "MetalIngot", "Bolt", "Placeable_Reciever" },
            ["Wool"] = new[] { "Landmark_Balboa", "Landmark_Vasagatan", "Placeable_Reciever" },
            ["TradeToken"] = new[] { "Placeable_Reciever", "Landmark_Vasagatan", "Landmark_Balboa", "FishingBait_Simple" },
            ["FishingBait_Advanced"] = new[] { "Placeable_Reciever", "Landmark_Vasagatan", "TradeToken" },
            ["Jar_Honey"] = new[] { "HoneyComb", "Landmark_Balboa", "Glass" },
            ["BioFuel"] = new[] { "Placeable_BiofuelExtractor", "HoneyComb", "Raw_GenericMeat" },
            ["HoneyComb"] = new[] { "Landmark_Balboa", "Placeable_BiofuelExtractor", "BioFuel" },
            ["ExplosiveGoo"] = new[] { "ExplosivePowder", "Landmark_CaravanIsland", "Landmark_Balboa" },
            ["ExplosivePowder"] = new[] { "ExplosiveGoo", "Landmark_CaravanIsland", "Landmark_Tangaroa" },
            ["TrashCube"] = new[] { "Placeable_Recycler", "Landmark_Tangaroa" },
            ["Trashcube"] = new[] { "Placeable_Recycler", "Landmark_Tangaroa" },
            ["HealingSalve_Good"] = new[] { "HealingSalve", "HoneyComb", "Jar_Honey", "Landmark_CaravanIsland" },
            ["FishingBait_Expert"] = new[] { "Placeable_BiofuelExtractor", "Landmark_CaravanIsland", "Landmark_Tangaroa" },
            ["Claybowl_VegetableSoup"] = new[] { "Placeable_CookingPot", "Clay" },
            ["Claybowl_SimpleFishStew"] = new[] { "Placeable_CookingPot", "Clay" },
            ["Claybowl_HeartyStew"] = new[] { "Placeable_CookingPot", "Landmark_CaravanIsland" },
            ["ClayPlate_MushroomOmelette"] = new[] { "Placeable_CookingPot", "Egg", "CaveMushroom" },
            ["DrinkingGlass_SimpleSmoothie"] = new[] { "Placeable_Juicer", "Glass" },
            ["DrinkingGlass_SilverSmoothie"] = new[] { "Placeable_Juicer", "SilverAlgae" },
            ["TitaniumIngot"] = new[] { "TitaniumOre", "Placeable_CookingStand_Smelter_Electric", "Landmark_VarunaPoint" },
            ["TitaniumOre"] = new[] { "TitaniumIngot", "Placeable_CookingStand_Smelter_Electric", "Landmark_VarunaPoint" },
            ["Battery_Advanced"] = new[] { "TitaniumIngot", "Placeable_BatteryCharger", "Placeable_CookingStand_Smelter_Electric" },
            ["Arrow_Titanium"] = new[] { "TitaniumIngot", "Landmark_VarunaPoint", "Landmark_Temperance" },
            ["ClayPlate_BBQ"] = new[] { "Placeable_CookingPot", "Landmark_Tangaroa", "Landmark_VarunaPoint" },
            ["ClayPlate_SharkDinner"] = new[] { "Placeable_CookingPot", "Landmark_Tangaroa", "Landmark_VarunaPoint" },
            ["ClayPlate_Sushi"] = new[] { "Placeable_CookingPot", "Landmark_Tangaroa", "Landmark_VarunaPoint" },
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

    public static string GetNextStageGuidance(ProgressionStage currentStage, ProgressionOptions? options = null)
    {
        ProgressionMode mode = options?.Mode ?? ProgressionMode.Hybrid;
        return currentStage switch
        {
            ProgressionStage.Stage0_EarlyRaft => mode == ProgressionMode.StoryOnly
                ? "Radyo Kulesi veya Vasagatan koordinatını Not Defteri ile aç."
                : "Araştırma Masasında Eritme Fırını (Smelter), Pişirme Tenceresi veya Metal Külçe öğren.",
            ProgressionStage.Stage1_SmelterMetal => mode switch
            {
                ProgressionMode.ResearchOnly => "Alıcı (Receiver), Anten, Dümen veya Bakır Külçe / Devre Kartı araştır.",
                ProgressionMode.StoryOnly => "Vasagatan veya Balboa Adası frekansını Not Defterinde aç.",
                _ => "Alıcı (Receiver), Anten veya Bakır Külçe araştır ya da Vasagatan'a ulaş.",
            },
            ProgressionStage.Stage2_NavigationCopper => mode switch
            {
                ProgressionMode.ResearchOnly => "Biyoyakıt Arıtıcı, Geri Dönüştürücü (Recycler), Bal Peteği veya Biyoyakıt araştır.",
                ProgressionMode.StoryOnly => "Karavan Kasabası veya Tangaroa frekansını Not Defterinde aç.",
                _ => "Biyoyakıt Arıtıcı veya Geri Dönüştürücü araştır ya da Karavan Kasabası / Tangaroa'ya ulaş.",
            },
            ProgressionStage.Stage3_BiofuelIndustry => mode switch
            {
                ProgressionMode.ResearchOnly => "Elektrikli Eritme Fırını, Pil Şarj Cihazı, Rüzgâr Türbini veya Titanyum Külçe araştır.",
                ProgressionMode.StoryOnly => "Varuna Noktası, Temperance veya Utopia frekansını Not Defterinde aç.",
                _ => "Elektrikli Eritme Fırını, Pil Şarj Cihazı veya Titanyum araştır ya da Varuna Noktası'na ulaş.",
            },
            ProgressionStage.Stage4_TitaniumElectric =>
                "En üst teknoloji evresindesin! Konvoy kayıtlarını ve Sv. 15 ustalığını tamamla.",
            _ => string.Empty,
        };
    }

    public static int ComputeXpGain(ContainerKind kind, bool hadSurgeOrRare)
    {
        int baseXp = kind switch
        {
            ContainerKind.FloatingBarrel => 1,
            ContainerKind.FloatingCrate => 2,
            ContainerKind.LandmarkCrate => 3,
            ContainerKind.CustomPattern => 1,
            _ => 0,
        };

        if (baseXp <= 0)
        {
            return 0;
        }

        return hadSurgeOrRare ? baseXp + 1 : baseXp;
    }

    public static int GetLevelXpThreshold(int level)
    {
        int clamped = Math.Clamp(level, 1, DetailedMasteryInfo.MaxLevel);
        return LevelXpThresholds[clamped - 1];
    }

    public static DetailedMasteryInfo EvaluateMastery(
        ProgressionStage currentStage,
        int salvageXp,
        ProgressionOptions? options = null)
    {
        int safeXp = Math.Max(0, salvageXp);
        int stageIndex = Math.Clamp((int)currentStage, 0, 4);
        int minLevelForStage = stageIndex * 3 + 1;
        int maxLevelForStage = stageIndex * 3 + 3;

        int resolvedLevel = minLevelForStage;
        for (int lv = minLevelForStage; lv <= maxLevelForStage; lv++)
        {
            if (safeXp >= LevelXpThresholds[lv - 1])
            {
                resolvedLevel = lv;
            }
            else
            {
                break;
            }
        }

        int subDegree = ((resolvedLevel - 1) % 3) + 1;
        bool isMaxLevel = resolvedLevel >= DetailedMasteryInfo.MaxLevel;
        int currentStartXp = LevelXpThresholds[resolvedLevel - 1];

        bool waitingForNextStage = false;
        int nextTargetXp;

        if (isMaxLevel)
        {
            nextTargetXp = currentStartXp;
        }
        else if (resolvedLevel == maxLevelForStage && stageIndex < 4)
        {
            int nextStageFirstThreshold = LevelXpThresholds[resolvedLevel];
            nextTargetXp = nextStageFirstThreshold;
            waitingForNextStage = safeXp >= nextStageFirstThreshold;
        }
        else
        {
            nextTargetXp = LevelXpThresholds[resolvedLevel];
        }

        // Her seviye başına +%1.5 göreceli olasılık bereketi (Sv. 1 = %0, Sv. 15 = +%21)
        float relativeBonus = (resolvedLevel - 1) * 0.015f;
        string levelTitle = LevelTitles[resolvedLevel - 1];
        string howToUpgrade = GetNextStageGuidance(currentStage, options);
        string degreeRoman = subDegree switch
        {
            1 => "I",
            2 => "II",
            _ => "III",
        };

        string summaryLine;
        if (isMaxLevel)
        {
            summaryLine = $"Sv. {resolvedLevel}/15 (Derece {degreeRoman} — {levelTitle}) • XP: {safeXp} (MAKS) • Bereket: +%{relativeBonus * 100f:0.#}";
        }
        else if (waitingForNextStage)
        {
            summaryLine =
                $"Sv. {resolvedLevel}/15 (Derece {degreeRoman} — Evre Tavanı) • Biriken XP: {safeXp} • " +
                "Sonraki Evre İçin Araştırma/Ada Bekleniyor";
        }
        else
        {
            int remaining = Math.Max(0, nextTargetXp - safeXp);
            summaryLine =
                $"Sv. {resolvedLevel}/15 (Derece {degreeRoman} — {levelTitle}) • XP: {safeXp}/{nextTargetXp} ({remaining} kaldı) • " +
                $"Bereket: +%{relativeBonus * 100f:0.#}";
        }

        return new DetailedMasteryInfo(
            stage: currentStage,
            subDegree: subDegree,
            level: resolvedLevel,
            salvageXp: safeXp,
            currentDegreeStartXp: currentStartXp,
            nextDegreeTargetXp: nextTargetXp,
            isWaitingForNextStage: waitingForNextStage,
            isMaxLevel: isMaxLevel,
            relativeLuckBonus: relativeBonus,
            levelTitle: levelTitle,
            nextStageHowToUpgrade: howToUpgrade,
            progressSummaryLine: summaryLine);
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
                safeSnapshot,
                GetNextStageGuidance(forcedStage, safeOptions));
        }

        if (safeSnapshot.IsCreativeOrLearnAll)
        {
            ProgressionStage creativeStage = safeOptions.CreativeModeStage;
            return new ProgressionEvaluation(
                creativeStage,
                GetStageDisplayName(creativeStage),
                "Yaratıcı mod / Tüm tarifler açık",
                safeSnapshot,
                GetNextStageGuidance(creativeStage, safeOptions));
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
                safeSnapshot,
                GetNextStageGuidance(ProgressionStage.Stage4_TitaniumElectric, safeOptions));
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
                safeSnapshot,
                GetNextStageGuidance(ProgressionStage.Stage3_BiofuelIndustry, safeOptions));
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
                safeSnapshot,
                GetNextStageGuidance(ProgressionStage.Stage2_NavigationCopper, safeOptions));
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
                safeSnapshot,
                GetNextStageGuidance(ProgressionStage.Stage1_SmelterMetal, safeOptions));
        }

        if (useResearch && safeOptions.AllowLearnedCountFallback && safeSnapshot.TotalLearnedCount >= 10)
        {
            return new ProgressionEvaluation(
                ProgressionStage.Stage1_SmelterMetal,
                GetStageDisplayName(ProgressionStage.Stage1_SmelterMetal),
                $"Öğrenilen tarif sayısı ({safeSnapshot.TotalLearnedCount} >= 10)",
                safeSnapshot,
                GetNextStageGuidance(ProgressionStage.Stage1_SmelterMetal, safeOptions));
        }

        return new ProgressionEvaluation(
            ProgressionStage.Stage0_EarlyRaft,
            GetStageDisplayName(ProgressionStage.Stage0_EarlyRaft),
            "Başlangıç seviyesi",
            safeSnapshot,
            GetNextStageGuidance(ProgressionStage.Stage0_EarlyRaft, safeOptions));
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
