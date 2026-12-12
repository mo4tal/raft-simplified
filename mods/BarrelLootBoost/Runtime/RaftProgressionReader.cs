using System;
using System.Collections.Generic;
using RaftSimplified.BarrelLootBoost.Core;
using UnityEngine;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class RaftProgressionReader
{
    private static readonly object Sync = new();
    private static Inventory_ResearchTable? _cachedTable;
    private static int _cachedResearchedCount = -1;
    private static int _cachedStoryCount = -1;
    private static bool _dirty = true;
    private static float _nextNullTableProbeTime;
    private static ProgressionSnapshot? _cachedSnapshot;
    private static ProgressionStage? _lastKnownStage;

    public static void InvalidateCache()
    {
        lock (Sync)
        {
            _dirty = true;
            _nextNullTableProbeTime = 0f;
        }
    }

    public static void ResetSession()
    {
        lock (Sync)
        {
            _cachedTable = null;
            _cachedResearchedCount = -1;
            _cachedStoryCount = -1;
            _dirty = true;
            _nextNullTableProbeTime = 0f;
            _cachedSnapshot = null;
            _lastKnownStage = null;
        }
    }

    public static ProgressionEvaluation EvaluateCurrent(ProgressionOptions options, out bool stageUpgraded)
    {
        stageUpgraded = false;
        ProgressionSnapshot snapshot = GetOrBuildSnapshot();
        ProgressionEvaluation evaluation = ProgressionEvaluator.Evaluate(snapshot, options);

        lock (Sync)
        {
            if (_lastKnownStage.HasValue && evaluation.Stage > _lastKnownStage.Value)
            {
                stageUpgraded = true;
            }

            if (!_lastKnownStage.HasValue || evaluation.Stage != _lastKnownStage.Value)
            {
                _lastKnownStage = evaluation.Stage;
            }
        }

        return evaluation;
    }

    private static ProgressionSnapshot GetOrBuildSnapshot()
    {
        Inventory_ResearchTable? table = ComponentManager<Inventory_ResearchTable>.Value;
        if (table == null)
        {
            lock (Sync)
            {
                if (_cachedTable != null)
                {
                    table = _cachedTable;
                }
                else if (Raft_Network.WorldHasBeenRecieved && (_dirty || Time.unscaledTime >= _nextNullTableProbeTime))
                {
                    _nextNullTableProbeTime = Time.unscaledTime + 10f;
                    table = UnityEngine.Object.FindObjectOfType<Inventory_ResearchTable>(true);
                }
            }
        }

        int researchedCount = table != null ? (table.GetResearchedItems()?.Count ?? 0) : -1;
        int storyCount = NoteBook.unlockedChunkPointType != null ? NoteBook.unlockedChunkPointType.Count : -1;

        lock (Sync)
        {
            if (!_dirty &&
                _cachedSnapshot != null &&
                ReferenceEquals(_cachedTable, table) &&
                _cachedResearchedCount == researchedCount &&
                _cachedStoryCount == storyCount)
            {
                return _cachedSnapshot;
            }
        }

        ProgressionSnapshot built = BuildSnapshotFromGame(table);

        lock (Sync)
        {
            _cachedTable = table;
            _cachedResearchedCount = researchedCount;
            _cachedStoryCount = storyCount;
            _cachedSnapshot = built;
            _dirty = false;
        }

        return built;
    }

    private static ProgressionSnapshot BuildSnapshotFromGame(Inventory_ResearchTable? table)
    {
        var researched = new List<string>();
        var learned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var story = new List<string>();

        if (table != null)
        {
            List<Item_Base>? researchedItems = table.GetResearchedItems();
            if (researchedItems != null)
            {
                for (int i = 0; i < researchedItems.Count; i++)
                {
                    Item_Base item = researchedItems[i];
                    if (item != null && !string.IsNullOrEmpty(item.UniqueName))
                    {
                        researched.Add(item.UniqueName);
                    }
                }
            }

            List<ResearchMenuItem>? menuItems = table.GetMenuItems();
            if (menuItems != null)
            {
                for (int i = 0; i < menuItems.Count; i++)
                {
                    ResearchMenuItem menuItem = menuItems[i];
                    if (menuItem == null || !menuItem.Learned)
                    {
                        continue;
                    }

                    Item_Base item = menuItem.GetItem();
                    if (item != null && !string.IsNullOrEmpty(item.UniqueName))
                    {
                        learned.Add(item.UniqueName);
                    }
                }
            }
        }

        CraftingMenu? craftingMenu = ComponentManager<CraftingMenu>.Value;
        if (craftingMenu != null)
        {
            List<Item_Base>? allRecipes = craftingMenu.AllRecipes;
            if (allRecipes != null)
            {
                for (int i = 0; i < allRecipes.Count; i++)
                {
                    Item_Base recipe = allRecipes[i];
                    if (recipe == null || recipe.settings_recipe == null)
                    {
                        continue;
                    }

                    if (recipe.settings_recipe.Learned &&
                        !recipe.settings_recipe.LearnedFromBeginning &&
                        !string.IsNullOrEmpty(recipe.UniqueName))
                    {
                        learned.Add(recipe.UniqueName);
                    }
                }
            }
        }

        if (NoteBook.unlockedChunkPointType != null)
        {
            for (int i = 0; i < NoteBook.unlockedChunkPointType.Count; i++)
            {
                story.Add(NoteBook.unlockedChunkPointType[i].ToString());
            }
        }

        bool isCreativeOrLearnAll = false;
        try
        {
            var gameMode = GameModeValueManager.GetCurrentGameModeValue();
            if (gameMode != null && gameMode.playerSpecificVariables != null)
            {
                isCreativeOrLearnAll = gameMode.playerSpecificVariables.learnAllRecipiesAtStart;
            }
        }
        catch
        {
            // Oyun modu henüz başlatılmamışsa yoksay.
        }

        return new ProgressionSnapshot(
            researchedItems: researched,
            learnedRecipes: learned,
            unlockedStoryLocations: story,
            isCreativeOrLearnAll: isCreativeOrLearnAll,
            totalLearnedCount: learned.Count);
    }
}
