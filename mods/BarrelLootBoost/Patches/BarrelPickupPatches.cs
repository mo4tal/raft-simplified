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
    public int ContainerInstanceId { get; }
    public bool IsChannelSession { get; }
    public bool HasActiveScope { get; }

    public BarrelPickupState(
        BarrelLootContext.ScopeToken scopeToken,
        PlayerInventory inventory,
        BarrelLootRollResult rollResult,
        ProgressionEvaluation? progressionEvaluation,
        string barrelObjectName,
        int containerInstanceId,
        bool isChannelSession,
        bool hasActiveScope)
    {
        ScopeToken = scopeToken;
        Inventory = inventory;
        RollResult = rollResult;
        ProgressionEvaluation = progressionEvaluation;
        BarrelObjectName = barrelObjectName;
        ContainerInstanceId = containerInstanceId;
        IsChannelSession = isChannelSession;
        HasActiveScope = hasActiveScope;
    }
}

internal sealed class ChannelPickupState
{
    public BarrelLootContext.ScopeToken ScopeToken { get; }
    public int ContainerInstanceId { get; }
    public PlayerInventory Inventory { get; }
    public bool HasActiveScope { get; }

    public ChannelPickupState(
        BarrelLootContext.ScopeToken scopeToken,
        int containerInstanceId,
        PlayerInventory inventory,
        bool hasActiveScope)
    {
        ScopeToken = scopeToken;
        ContainerInstanceId = containerInstanceId;
        Inventory = inventory;
        HasActiveScope = hasActiveScope;
    }
}

[HarmonyPatch]
internal static class BarrelPickupPatches
{
    private static readonly AccessTools.FieldRef<Pickup, PlayerInventory> PlayerInventoryRef =
        AccessTools.FieldRefAccess<Pickup, PlayerInventory>("playerInventory");

    private static readonly AccessTools.FieldRef<Pickup, Network_Player> PlayerNetworkRef =
        AccessTools.FieldRefAccess<Pickup, Network_Player>("playerNetwork");

    private static readonly AccessTools.FieldRef<PickupChanneling, bool> CollectLastYieldRef =
        AccessTools.FieldRefAccess<PickupChanneling, bool>("collectLastYieldFromPickupScript");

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

            int itemInstanceId = item.GetInstanceID();
            if (Plugin.ChannelSessionTracker.TryGetSession(itemInstanceId, out ChannelLootSession? existingSession) &&
                existingSession != null)
            {
                if (existingSession.RollResult.Tier != null)
                {
                    BarrelLootContext.ScopeToken existingToken =
                        BarrelLootContext.Enter(inventory, existingSession.RollResult.Tier.Multiplier);
                    __state = new BarrelPickupState(
                        existingToken,
                        inventory,
                        existingSession.RollResult,
                        existingSession.ProgressionEvaluation,
                        existingSession.ContainerName,
                        itemInstanceId,
                        isChannelSession: true,
                        hasActiveScope: true);
                }
                else
                {
                    __state = new BarrelPickupState(
                        default,
                        inventory,
                        existingSession.RollResult,
                        existingSession.ProgressionEvaluation,
                        existingSession.ContainerName,
                        itemInstanceId,
                        isChannelSession: true,
                        hasActiveScope: false);
                }

                return;
            }

            BarrelScopeOptions scope = Plugin.Settings.BuildScopeOptions();
            ContainerKind containerKind = BarrelClassifier.Classify(item, scope);
            if (containerKind == ContainerKind.Unknown)
            {
                return;
            }

            (BarrelLootRollResult result, ProgressionEvaluation? progEvaluation) = RollContainerLoot(containerKind);
            string barrelName = item.gameObject != null ? item.gameObject.name : containerKind.ToString();

            if (result.Tier == null)
            {
                LogNormalRollIfConfigured(result, progEvaluation, barrelName);
                return;
            }

            BarrelLootContext.ScopeToken token = BarrelLootContext.Enter(inventory, result.Tier.Multiplier);
            __state = new BarrelPickupState(
                token,
                inventory,
                result,
                progEvaluation,
                barrelName,
                itemInstanceId,
                isChannelSession: false,
                hasActiveScope: true);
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

        if (state.HasActiveScope)
        {
            BarrelLootContext.Exit(state.ScopeToken);
        }

        if (__exception != null)
        {
            return __exception;
        }

        try
        {
            if (state.IsChannelSession)
            {
                if (!Plugin.ChannelSessionTracker.TryMarkExtrasGranted(
                        state.ContainerInstanceId,
                        out ChannelLootSession? grantedSession) ||
                    grantedSession == null ||
                    grantedSession.RollResult.Tier == null)
                {
                    return __exception;
                }

                GrantExtrasAndNotify(
                    state.Inventory,
                    grantedSession.RollResult,
                    grantedSession.ProgressionEvaluation,
                    grantedSession.ContainerName);
                return __exception;
            }

            if (state.RollResult.Tier == null)
            {
                return __exception;
            }

            GrantExtrasAndNotify(
                state.Inventory,
                state.RollResult,
                state.ProgressionEvaluation,
                state.BarrelObjectName);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil ekstra ganimet eklenirken hata: {ex}");
        }

        return __exception;
    }

    [HarmonyPatch(typeof(PickupChanneling), nameof(PickupChanneling.RemoveYield), new[] { typeof(Network_Player) })]
    [HarmonyPrefix]
    private static void RemoveYieldPrefix(
        PickupChanneling __instance,
        Network_Player player,
        out ChannelPickupState? __state)
    {
        __state = null;

        try
        {
            if (!Plugin.Settings.Enabled.Value ||
                __instance == null ||
                player == null ||
                !player.IsLocalPlayer ||
                player.Inventory == null ||
                __instance.pickupItem == null)
            {
                return;
            }

            PickupItem pickupItem = __instance.pickupItem;
            int containerId = pickupItem.GetInstanceID();

            if (!Plugin.ChannelSessionTracker.TryGetSession(containerId, out ChannelLootSession? session))
            {
                BarrelScopeOptions scope = Plugin.Settings.BuildScopeOptions();
                ContainerKind containerKind = BarrelClassifier.Classify(pickupItem, scope);
                if (containerKind == ContainerKind.Unknown)
                {
                    return;
                }

                string containerName = pickupItem.gameObject != null
                    ? pickupItem.gameObject.name
                    : containerKind.ToString();

                session = Plugin.ChannelSessionTracker.GetOrCreateSession(
                    containerId,
                    containerName,
                    () => RollContainerLoot(containerKind),
                    out _);
            }

            if (session == null)
            {
                return;
            }

            if (session.RollResult.Tier == null)
            {
                if (!session.InitialRollLogged)
                {
                    session.InitialRollLogged = true;
                    LogNormalRollIfConfigured(session.RollResult, session.ProgressionEvaluation, session.ContainerName);
                }

                __state = new ChannelPickupState(default, containerId, player.Inventory, hasActiveScope: false);
                return;
            }

            BarrelLootContext.ScopeToken token =
                BarrelLootContext.Enter(player.Inventory, session.RollResult.Tier.Multiplier);
            __state = new ChannelPickupState(token, containerId, player.Inventory, hasActiveScope: true);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kanal konteyner zarlama sırasında hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(PickupChanneling), nameof(PickupChanneling.RemoveYield), new[] { typeof(Network_Player) })]
    [HarmonyFinalizer]
    private static Exception? RemoveYieldFinalizer(
        PickupChanneling __instance,
        ChannelPickupState? __state,
        Exception? __exception)
    {
        ChannelPickupState? state = __state;
        if (state == null)
        {
            return __exception;
        }

        if (state.HasActiveScope)
        {
            BarrelLootContext.Exit(state.ScopeToken);
        }

        try
        {
            if (__exception == null &&
                __instance != null &&
                !CollectLastYieldRef(__instance) &&
                __instance.ItemsRemaining <= 0)
            {
                if (Plugin.ChannelSessionTracker.TryMarkExtrasGranted(
                        state.ContainerInstanceId,
                        out ChannelLootSession? grantedSession) &&
                    grantedSession != null &&
                    grantedSession.RollResult.Tier != null)
                {
                    GrantExtrasAndNotify(
                        state.Inventory,
                        grantedSession.RollResult,
                        grantedSession.ProgressionEvaluation,
                        grantedSession.ContainerName);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kanal konteyner ekstra ganimet eklenirken hata: {ex}");
        }

        return __exception;
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.AddItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPrefix]
    private static void PlayerInventoryAddItemPrefix(
        PlayerInventory __instance,
        string uniqueItemName,
        ref int amount,
        out int __state)
    {
        __state = 0;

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

            Item_Base? itemBase = ItemManager.GetItemByName(uniqueItemName);
            if (itemBase != null &&
                itemBase.settings_Inventory != null &&
                !itemBase.settings_Inventory.Stackable &&
                !Plugin.Settings.MultiplyNonStackableItems.Value)
            {
                return;
            }

            int multiplied = BarrelLootEngine.SafeMultiplyAmount(
                amount,
                multiplier,
                Plugin.Settings.MaxSingleGrantAmount.Value);

            if (itemBase != null && itemBase.settings_Inventory != null)
            {
                int maxStack = itemBase.settings_Inventory.Stackable
                    ? Math.Max(1, itemBase.settings_Inventory.StackSize)
                    : 1;

                if (multiplied > maxStack)
                {
                    amount = maxStack;
                    __state = multiplied - maxStack;
                    return;
                }
            }

            amount = multiplied;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil ganimeti çarpılırken hata ({uniqueItemName}): {ex}");
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.AddItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPostfix]
    private static void PlayerInventoryAddItemPostfix(
        PlayerInventory __instance,
        string uniqueItemName,
        int __state)
    {
        if (__state <= 0 || __instance == null || string.IsNullOrEmpty(uniqueItemName))
        {
            return;
        }

        try
        {
            Item_Base? itemBase = ItemManager.GetItemByName(uniqueItemName);
            if (itemBase == null)
            {
                return;
            }

            using (BarrelLootContext.BeginGrantingExtras())
            {
                SafeInventoryGranter.GrantItemChunked(__instance, itemBase, __state);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Taşan varil ganimeti slotlara dağıtılırken hata ({uniqueItemName}): {ex}");
        }
    }

    private static (BarrelLootRollResult Result, ProgressionEvaluation? Eval) RollContainerLoot(ContainerKind containerKind)
    {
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

        return (result, progEvaluation);
    }

    private static void LogNormalRollIfConfigured(
        BarrelLootRollResult result,
        ProgressionEvaluation? progEvaluation,
        string containerName)
    {
        if (!Plugin.Settings.LogEveryBarrelRoll.Value)
        {
            return;
        }

        RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
        string stageLabel = progEvaluation != null ? progEvaluation.StageDisplayName : "Klasik";
        string outcome = result.BlockedByCooldown
            ? $"cooldown (kalan={result.CooldownRemaining})"
            : $"normal (roll={result.RollValue:F4})";

        Plugin.Log.LogInfo(
            $"[Varil #{stats.TotalBarrels} | {containerName} | {result.ContainerKind} | {stageLabel}] " +
            $"{outcome} | oran={stats.TriggeredCount}/{stats.TotalBarrels} ({stats.ObservedTriggerRate:P1})");
    }

    private static void GrantExtrasAndNotify(
        PlayerInventory inventory,
        BarrelLootRollResult result,
        ProgressionEvaluation? progEvaluation,
        string containerName)
    {
        if (result.Tier == null)
        {
            return;
        }

        var grantedSummary = new List<string>(result.BonusGrants.Count);

        using (BarrelLootContext.BeginGrantingExtras())
        {
            IReadOnlyList<ItemGrant> grants = result.BonusGrants;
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

                SafeInventoryGranter.GrantItemChunked(inventory, baseItem, grant.Amount);
                grantedSummary.Add($"+{grant.Amount} {grant.ItemName}");
            }
        }

        if (Plugin.Settings.LogBonusTriggers.Value || Plugin.Settings.LogEveryBarrelRoll.Value)
        {
            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
            string stageLabel = progEvaluation != null
                ? progEvaluation.StageDisplayName
                : "Klasik";
            string extrasText = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "yok";

            Plugin.Log.LogInfo(
                $"[Varil #{stats.TotalBarrels} | {containerName} | {result.ContainerKind} | {stageLabel}] " +
                $"{result.Tier.DisplayName} ({result.Tier.Multiplier}x, roll={result.RollValue:F4}, " +
                $"oran={stats.TriggeredCount}/{stats.TotalBarrels}={stats.ObservedTriggerRate:P1}) -> Ekstralar: {extrasText}");
        }

        LootFeedbackNotifier.NotifyBonusTrigger(result, grantedSummary, progEvaluation);
    }
}
