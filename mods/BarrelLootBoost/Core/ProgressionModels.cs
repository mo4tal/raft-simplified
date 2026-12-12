using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public enum ProgressionStage
{
    Stage0_EarlyRaft = 0,
    Stage1_SmelterMetal = 1,
    Stage2_NavigationCopper = 2,
    Stage3_BiofuelIndustry = 3,
    Stage4_TitaniumElectric = 4,
}

public enum ProgressionMode
{
    Hybrid = 0,
    ResearchOnly = 1,
    StoryOnly = 2,
}

public enum ContainerKind
{
    Unknown = 0,
    FloatingBarrel = 1,
    FloatingCrate = 2,
    LandmarkCrate = 3,
    CustomPattern = 4,
}

public sealed class ProgressionSnapshot
{
    private readonly HashSet<string> _researchedItems;
    private readonly HashSet<string> _learnedRecipes;
    private readonly HashSet<string> _unlockedStoryLocations;

    public IReadOnlyCollection<string> ResearchedItems => _researchedItems;
    public IReadOnlyCollection<string> LearnedRecipes => _learnedRecipes;
    public IReadOnlyCollection<string> UnlockedStoryLocations => _unlockedStoryLocations;
    public bool IsCreativeOrLearnAll { get; }
    public int TotalLearnedCount { get; }

    public ProgressionSnapshot(
        IEnumerable<string>? researchedItems = null,
        IEnumerable<string>? learnedRecipes = null,
        IEnumerable<string>? unlockedStoryLocations = null,
        bool isCreativeOrLearnAll = false,
        int? totalLearnedCount = null)
    {
        _researchedItems = BuildSet(researchedItems);
        _learnedRecipes = BuildSet(learnedRecipes);
        _unlockedStoryLocations = BuildSet(unlockedStoryLocations);
        IsCreativeOrLearnAll = isCreativeOrLearnAll;
        TotalLearnedCount = Math.Max(0, totalLearnedCount ?? _learnedRecipes.Count);
    }

    public static ProgressionSnapshot Empty { get; } = new();

    public bool HasResearched(string itemName)
    {
        return !string.IsNullOrWhiteSpace(itemName) && _researchedItems.Contains(itemName.Trim());
    }

    public bool HasLearned(string recipeName)
    {
        return !string.IsNullOrWhiteSpace(recipeName) && _learnedRecipes.Contains(recipeName.Trim());
    }

    public bool HasStoryLocation(string chunkName)
    {
        return !string.IsNullOrWhiteSpace(chunkName) && _unlockedStoryLocations.Contains(chunkName.Trim());
    }

    private static HashSet<string> BuildSet(IEnumerable<string>? source)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (source == null)
        {
            return set;
        }

        foreach (string item in source)
        {
            if (!string.IsNullOrWhiteSpace(item))
            {
                set.Add(item.Trim());
            }
        }

        return set;
    }
}

public sealed class ProgressionOptions
{
    public bool EnableProgressionScaling { get; }
    public ProgressionMode Mode { get; }
    public int ManualStageOverride { get; }
    public ProgressionStage CreativeModeStage { get; }
    public bool RequireItemUnlockedForSpecialGrants { get; }
    public bool AllowLearnedCountFallback { get; }

    public ProgressionOptions(
        bool enableProgressionScaling = true,
        ProgressionMode mode = ProgressionMode.Hybrid,
        int manualStageOverride = -1,
        ProgressionStage creativeModeStage = ProgressionStage.Stage4_TitaniumElectric,
        bool requireItemUnlockedForSpecialGrants = true,
        bool allowLearnedCountFallback = true)
    {
        EnableProgressionScaling = enableProgressionScaling;
        Mode = mode;
        ManualStageOverride = manualStageOverride < -1
            ? -1
            : (manualStageOverride > 4 ? 4 : manualStageOverride);
        CreativeModeStage = creativeModeStage;
        RequireItemUnlockedForSpecialGrants = requireItemUnlockedForSpecialGrants;
        AllowLearnedCountFallback = allowLearnedCountFallback;
    }

    public static ProgressionOptions CreateDefault() => new();
}

public sealed class DetailedMasteryInfo
{
    public const int MaxLevel = 15;

    public ProgressionStage Stage { get; }
    public int SubDegree { get; }
    public int Level { get; }
    public int SalvageXp { get; }
    public int CurrentDegreeStartXp { get; }
    public int NextDegreeTargetXp { get; }
    public bool IsWaitingForNextStage { get; }
    public bool IsMaxLevel { get; }
    public float RelativeLuckBonus { get; }
    public string LevelTitle { get; }
    public string NextStageHowToUpgrade { get; }
    public string ProgressSummaryLine { get; }

    public DetailedMasteryInfo(
        ProgressionStage stage,
        int subDegree,
        int level,
        int salvageXp,
        int currentDegreeStartXp,
        int nextDegreeTargetXp,
        bool isWaitingForNextStage,
        bool isMaxLevel,
        float relativeLuckBonus,
        string levelTitle,
        string nextStageHowToUpgrade,
        string progressSummaryLine)
    {
        Stage = stage;
        SubDegree = Math.Clamp(subDegree, 1, 3);
        Level = Math.Clamp(level, 1, MaxLevel);
        SalvageXp = Math.Max(0, salvageXp);
        CurrentDegreeStartXp = Math.Max(0, currentDegreeStartXp);
        NextDegreeTargetXp = Math.Max(CurrentDegreeStartXp, nextDegreeTargetXp);
        IsWaitingForNextStage = isWaitingForNextStage;
        IsMaxLevel = isMaxLevel;
        RelativeLuckBonus = Math.Max(0f, relativeLuckBonus);
        LevelTitle = AsciiTurkish.Sanitize(levelTitle);
        NextStageHowToUpgrade = AsciiTurkish.Sanitize(nextStageHowToUpgrade);
        ProgressSummaryLine = AsciiTurkish.Sanitize(progressSummaryLine);
    }
}

public sealed class ProgressionEvaluation
{
    public ProgressionStage Stage { get; }
    public string StageDisplayName { get; }
    public string Reason { get; }
    public string NextStageGuidance { get; }
    public ProgressionSnapshot Snapshot { get; }

    public ProgressionEvaluation(
        ProgressionStage stage,
        string stageDisplayName,
        string reason,
        ProgressionSnapshot snapshot,
        string? nextStageGuidance = null)
    {
        Stage = stage;
        StageDisplayName = AsciiTurkish.Sanitize(stageDisplayName ?? throw new ArgumentNullException(nameof(stageDisplayName)));
        Reason = AsciiTurkish.Sanitize(reason ?? string.Empty);
        Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        NextStageGuidance = AsciiTurkish.Sanitize(nextStageGuidance ?? string.Empty);
    }
}
