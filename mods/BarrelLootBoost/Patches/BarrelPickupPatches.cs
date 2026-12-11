using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;

namespace RaftSimplified.BarrelLootBoost.Patches;

internal sealed class BarrelPickupState
{
    public BarrelLootContext.ScopeToken ScopeToken { get; }
    public PlayerInventory Inventory { get; }
    public BarrelLootRollResult RollResult { get; }
    public ProgressionEvaluation? ProgressionEvaluation { get; }
    public string BarrelObjectName { get; }

    public BarrelPickupState(
        BarrelLootContext.ScopeToken scopeToken,
        PlayerInventory inventory,
        BarrelLootRollResult rollResult,
        ProgressionEvaluation? progressionEvaluation,
        string barrelObjectName)
    {
        ScopeToken = scopeToken;
        Inventory = inventory;
        RollResult = rollResult;
        ProgressionEvaluation = progressionEvaluation;
        BarrelObjectName = barrelObjectName;
    }
}

[HarmonyPatch]
internal static class BarrelPickupPatches
{
    private static readonly AccessTools.FieldRef<Pickup, PlayerInventory> PlayerInventoryRef =
        AccessTools.FieldRefAccess<Pickup, PlayerInventory>("playerInventory");

    private static readonly AccessTools.FieldRef<Pickup, Network_Player> PlayerNetworkRef =
        AccessTools.FieldRefAccess<Pickup, Network_Player>("playerNetwork");

    private static readonly HashSet<string> WarnedMissingItems = new(StringComparer.OrdinalIgnoreCase);

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.AddItemToInventory), new[] { typeof(PickupItem) })]
    [HarmonyPrefix]
    private static void AddItemToInventoryPrefix(Pickup __instance, PickupItem item, out BarrelPickupState? __state)
    {
        __state = null;

        try
        {
            if (!Plugin.Settings.Enabled.Value || item == null || __instance == null)
            {
                return;
            }

            Network_Player? network = PlayerNetworkRef(__instance);
            if (network != null && !network.IsLocalPlayer)
            {
                return;
            }

            PlayerInventory? inventory = PlayerInventoryRef(__instance);
            if (inventory == null)
            {
                return;
            }

            BarrelScopeOptions scope = Plugin.Settings.BuildScopeOptions();
            ContainerKind containerKind = BarrelClassifier.Classify(item, scope);
            if (containerKind == ContainerKind.Unknown)
            {
                return;
            }

            BarrelLootSettings settings = Plugin.Settings.BuildSettings();
            ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
            ProgressionEvaluation? progEvaluation = null;
            IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = null;

            if (progOptions.EnableProgressionScaling)
            {
                progEvaluation = RaftProgressionReader.EvaluateCurrent(progOptions, out bool upgraded);
                if (upgraded)
                {
                    Plugin.Log.LogInfo($"[Progression] Yeni seviye açıldı -> {progEvaluation.StageDisplayName} ({progEvaluation.Reason})");
                    LootFeedbackNotifier.NotifyStageUnlocked(progEvaluation);
                }

                stageCatalog = Plugin.Settings.BuildStageCatalog();
            }

            BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(
                settings,
                SystemRandomSource.Instance,
                containerKind,
                Plugin.RollTracker,
                progEvaluation,
                progOptions,
                stageCatalog);

            string barrelName = item.gameObject != null ? item.gameObject.name : containerKind.ToString();

            if (result.Tier == null)
            {
                if (Plugin.Settings.LogEveryBarrelRoll.Value)
                {
                    RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
                    string stageLabel = progEvaluation != null ? progEvaluation.StageDisplayName : "Klasik";
                    string outcome = result.BlockedByCooldown
                        ? $"cooldown (kalan={result.CooldownRemaining})"
                        : $"normal (roll={result.RollValue:F4})";

                    Plugin.Log.LogInfo(
                        $"[Varil #{stats.TotalBarrels} | {barrelName} | {containerKind} | {stageLabel}] " +
                        $"{outcome} | oran={stats.TriggeredCount}/{stats.TotalBarrels} ({stats.ObservedTriggerRate:P1})");
                }

                return;
            }

            BarrelLootContext.ScopeToken token = BarrelLootContext.Enter(inventory, result.Tier.Multiplier);
            __state = new BarrelPickupState(token, inventory, result, progEvaluation, barrelName);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil bonus zarlama sırasında hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.AddItemToInventory), new[] { typeof(PickupItem) })]
    [HarmonyFinalizer]
    private static Exception? AddItemToInventoryFinalizer(BarrelPickupState? __state, Exception? __exception)
    {
        BarrelPickupState? state = __state;
        if (state == null)
        {
            return __exception;
        }

        BarrelLootContext.Exit(state.ScopeToken);

        if (__exception != null || state.RollResult.Tier == null)
        {
            return __exception;
        }

        try
        {
            var grantedSummary = new List<string>(state.RollResult.BonusGrants.Count);

            using (BarrelLootContext.BeginGrantingExtras())
            {
                IReadOnlyList<ItemGrant> grants = state.RollResult.BonusGrants;
                for (int i = 0; i < grants.Count; i++)
                {
                    ItemGrant grant = grants[i];
                    if (grant.Amount <= 0)
                    {
                        continue;
                    }

                    Item_Base? baseItem = ItemManager.GetItemByName(grant.ItemName);
                    if (baseItem == null)
                    {
                        if (WarnedMissingItems.Add(grant.ItemName))
                        {
                            Plugin.Log.LogWarning(
                                $"ItemManager içinde '{grant.ItemName}' bulunamadı; bu ekstra eşya atlandı.");
                        }

                        continue;
                    }

                    state.Inventory.AddItem(grant.ItemName, grant.Amount);
                    grantedSummary.Add($"+{grant.Amount} {grant.ItemName}");
                }
            }

            if (Plugin.Settings.LogBonusTriggers.Value || Plugin.Settings.LogEveryBarrelRoll.Value)
            {
                RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
                string stageLabel = state.ProgressionEvaluation != null
                    ? state.ProgressionEvaluation.StageDisplayName
                    : "Klasik";
                string extrasText = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "yok";

                Plugin.Log.LogInfo(
                    $"[Varil #{stats.TotalBarrels} | {state.BarrelObjectName} | {state.RollResult.ContainerKind} | {stageLabel}] " +
                    $"{state.RollResult.Tier.DisplayName} ({state.RollResult.Tier.Multiplier}x, roll={state.RollResult.RollValue:F4}, " +
                    $"oran={stats.TriggeredCount}/{stats.TotalBarrels}={stats.ObservedTriggerRate:P1}) -> Ekstralar: {extrasText}");
            }

            LootFeedbackNotifier.NotifyBonusTrigger(state.RollResult, grantedSummary, state.ProgressionEvaluation);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil ekstra ganimet eklenirken hata: {ex}");
        }

        return __exception;
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.AddItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPrefix]
    private static void PlayerInventoryAddItemPrefix(PlayerInventory __instance, string uniqueItemName, ref int amount)
    {
        try
        {
            if (!BarrelLootContext.TryGetActiveMultiplier(__instance, out int multiplier))
            {
                return;
            }

            if (string.IsNullOrEmpty(uniqueItemName) || amount <= 0)
            {
                return;
            }

            if (!Plugin.Settings.MultiplyNonStackableItems.Value)
            {
                Item_Base? itemBase = ItemManager.GetItemByName(uniqueItemName);
                if (itemBase != null &&
                    itemBase.settings_Inventory != null &&
                    !itemBase.settings_Inventory.Stackable)
                {
                    return;
                }
            }

            amount = BarrelLootEngine.SafeMultiplyAmount(
                amount,
                multiplier,
                Plugin.Settings.MaxSingleGrantAmount.Value);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil ganimeti çarpılırken hata ({uniqueItemName}): {ex}");
        }
    }
}
