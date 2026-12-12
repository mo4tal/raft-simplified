using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;

namespace RaftSimplified.BarrelLootBoost.Patches;

internal sealed class BarrelObservationState
{
    public BarrelLootContext.ObservationToken Token { get; }
    public PlayerInventory Inventory { get; }
    public ContainerKind ContainerKind { get; }
    public string BarrelObjectName { get; }
    public int ContainerInstanceId { get; }
    public bool IsChannelSession { get; }

    public BarrelObservationState(
        BarrelLootContext.ObservationToken token,
        PlayerInventory inventory,
        ContainerKind containerKind,
        string barrelObjectName,
        int containerInstanceId,
        bool isChannelSession)
    {
        Token = token;
        Inventory = inventory;
        ContainerKind = containerKind;
        BarrelObjectName = barrelObjectName;
        ContainerInstanceId = containerInstanceId;
        IsChannelSession = isChannelSession;
    }
}

internal sealed class ChannelTickObservationState
{
    public BarrelLootContext.ObservationToken Token { get; }
    public int ContainerInstanceId { get; }
    public PlayerInventory Inventory { get; }

    public ChannelTickObservationState(
        BarrelLootContext.ObservationToken token,
        int containerInstanceId,
        PlayerInventory inventory)
    {
        Token = token;
        ContainerInstanceId = containerInstanceId;
        Inventory = inventory;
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
    private static void AddItemToInventoryPrefix(Pickup __instance, PickupItem item, out BarrelObservationState? __state)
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
                BarrelLootContext.ObservationToken chToken = BarrelLootContext.EnterObservation(inventory);
                __state = new BarrelObservationState(
                    chToken,
                    inventory,
                    existingSession.ContainerKind,
                    existingSession.ContainerName,
                    itemInstanceId,
                    isChannelSession: true);
                return;
            }

            BarrelScopeOptions scope = Plugin.Settings.BuildScopeOptions();
            ContainerKind containerKind = BarrelClassifier.Classify(item, scope);
            if (containerKind == ContainerKind.Unknown)
            {
                return;
            }

            string barrelName = item.gameObject != null ? item.gameObject.name : containerKind.ToString();
            BarrelLootContext.ObservationToken obsToken = BarrelLootContext.EnterObservation(inventory);
            __state = new BarrelObservationState(
                obsToken,
                inventory,
                containerKind,
                barrelName,
                itemInstanceId,
                isChannelSession: false);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil gozlem baslatilirken hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.AddItemToInventory), new[] { typeof(PickupItem) })]
    [HarmonyFinalizer]
    private static Exception? AddItemToInventoryFinalizer(BarrelObservationState? __state, Exception? __exception)
    {
        BarrelObservationState? state = __state;
        if (state == null)
        {
            return __exception;
        }

        IReadOnlyList<VanillaLootEntry> observedVanilla = BarrelLootContext.ExitObservation(state.Token);
        if (__exception != null)
        {
            return __exception;
        }

        try
        {
            if (state.IsChannelSession)
            {
                Plugin.ChannelSessionTracker.AppendObservedVanillaLoot(state.ContainerInstanceId, observedVanilla);
                if (Plugin.ChannelSessionTracker.TryMarkExtrasGranted(
                        state.ContainerInstanceId,
                        out ChannelLootSession? completedSession) &&
                    completedSession != null)
                {
                    ExecuteAdditiveLootAndNotify(
                        state.Inventory,
                        completedSession.ContainerKind,
                        completedSession.ObservedVanillaLoot,
                        completedSession.ContainerName,
                        preRolledSurge: completedSession.RollResult,
                        preEvaluatedProg: completedSession.ProgressionEvaluation);
                }

                return __exception;
            }

            ExecuteAdditiveLootAndNotify(
                state.Inventory,
                state.ContainerKind,
                observedVanilla,
                state.BarrelObjectName);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Varil ADD ganimet eklenirken hata: {ex}");
        }

        return __exception;
    }

    [HarmonyPatch(typeof(PickupChanneling), nameof(PickupChanneling.RemoveYield), new[] { typeof(Network_Player) })]
    [HarmonyPrefix]
    private static void RemoveYieldPrefix(
        PickupChanneling __instance,
        Network_Player player,
        out ChannelTickObservationState? __state)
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
                    () => PreRollChannelSurge(containerKind),
                    out _,
                    containerKind);
            }

            if (session == null)
            {
                return;
            }

            BarrelLootContext.ObservationToken obsToken = BarrelLootContext.EnterObservation(player.Inventory);
            __state = new ChannelTickObservationState(obsToken, containerId, player.Inventory);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kanal konteyner gozlemi sirasinda hata: {ex}");
        }
    }

    [HarmonyPatch(typeof(PickupChanneling), nameof(PickupChanneling.RemoveYield), new[] { typeof(Network_Player) })]
    [HarmonyFinalizer]
    private static Exception? RemoveYieldFinalizer(
        PickupChanneling __instance,
        ChannelTickObservationState? __state,
        Exception? __exception)
    {
        ChannelTickObservationState? state = __state;
        if (state == null)
        {
            return __exception;
        }

        IReadOnlyList<VanillaLootEntry> tickVanilla = BarrelLootContext.ExitObservation(state.Token);
        Plugin.ChannelSessionTracker.AppendObservedVanillaLoot(state.ContainerInstanceId, tickVanilla);

        try
        {
            if (__exception == null &&
                __instance != null &&
                !CollectLastYieldRef(__instance) &&
                __instance.ItemsRemaining <= 0)
            {
                if (Plugin.ChannelSessionTracker.TryMarkExtrasGranted(
                        state.ContainerInstanceId,
                        out ChannelLootSession? completedSession) &&
                    completedSession != null)
                {
                    ExecuteAdditiveLootAndNotify(
                        state.Inventory,
                        completedSession.ContainerKind,
                        completedSession.ObservedVanillaLoot,
                        completedSession.ContainerName,
                        preRolledSurge: completedSession.RollResult,
                        preEvaluatedProg: completedSession.ProgressionEvaluation);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kanal konteyner ADD ganimeti eklenirken hata: {ex}");
        }

        return __exception;
    }

    /// <summary>
    /// Vanilla PlayerInventory.AddItem cagrisina ASLA "set" mudahalesi yapmaz;
    /// yalnizca vanilla'nin verdigi esyayi gozlemler (amount degistirilmez!).
    /// </summary>
    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.AddItem), new[] { typeof(string), typeof(int) })]
    [HarmonyPrefix]
    private static void PlayerInventoryAddItemObservePrefix(
        PlayerInventory __instance,
        string uniqueItemName,
        int amount)
    {
        try
        {
            if (BarrelLootContext.IsGrantingExtras || string.IsNullOrEmpty(uniqueItemName) || amount <= 0)
            {
                return;
            }

            Item_Base? itemBase = ItemResolver.Resolve(uniqueItemName);
            bool isStackable = itemBase == null ||
                               (itemBase.settings_Inventory != null && itemBase.settings_Inventory.Stackable);
            BarrelLootContext.RecordVanillaAddIfObserving(__instance, uniqueItemName, amount, isStackable);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Vanilla esya gozlemi hatasi ({uniqueItemName}): {ex.Message}");
        }
    }

    private static (BarrelLootRollResult Result, ProgressionEvaluation? Eval) PreRollChannelSurge(ContainerKind containerKind)
    {
        WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);

        BarrelLootSettings settings = Plugin.Settings.BuildSettings();
        ProbabilisticLootOptions probOpts = Plugin.Settings.BuildProbabilisticOptions();
        ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
        ProgressionEvaluation? progEvaluation = null;
        IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = null;

        if (progOptions.EnableProgressionScaling)
        {
            progEvaluation = RaftProgressionReader.EvaluateCurrent(progOptions, out bool upgraded);
            if (upgraded)
            {
                Plugin.Log.LogInfo($"[Progression] Yeni evre acildi -> {progEvaluation.StageDisplayName} ({progEvaluation.Reason})");
                LootFeedbackNotifier.NotifyStageUnlocked(progEvaluation);
            }

            stageCatalog = Plugin.Settings.BuildStageCatalog();
        }

        ProgressionStage stageForMastery = progEvaluation?.Stage ?? ProgressionStage.Stage0_EarlyRaft;
        DetailedMasteryInfo mastery = ProgressionEvaluator.EvaluateMastery(
            stageForMastery,
            Plugin.RollTracker.SalvageXp,
            progOptions);

        BarrelLootRollResult surge = BarrelLootEngine.RollBonusLoot(
            settings,
            SystemRandomSource.Instance,
            containerKind,
            Plugin.RollTracker,
            progEvaluation,
            progOptions,
            stageCatalog,
            extraRelativeChanceBonus: mastery.RelativeLuckBonus,
            pityOptions: probOpts);

        return (surge, progEvaluation);
    }

    private static void ExecuteAdditiveLootAndNotify(
        PlayerInventory inventory,
        ContainerKind containerKind,
        IReadOnlyList<VanillaLootEntry> observedVanillaLoot,
        string containerName,
        BarrelLootRollResult? preRolledSurge = null,
        ProgressionEvaluation? preEvaluatedProg = null)
    {
        WorldProgressStore.EnsureActiveWorldLoaded(Plugin.RollTracker);

        BarrelLootSettings settings = Plugin.Settings.BuildSettings();
        ProbabilisticLootOptions probOpts = Plugin.Settings.BuildProbabilisticOptions();
        ProgressionOptions progOptions = Plugin.Settings.BuildProgressionOptions();
        ProgressionEvaluation? progEvaluation = preEvaluatedProg;
        IReadOnlyDictionary<ProgressionStage, StageLootPool>? stageCatalog = null;

        if (progOptions.EnableProgressionScaling)
        {
            if (progEvaluation == null)
            {
                progEvaluation = RaftProgressionReader.EvaluateCurrent(progOptions, out bool upgraded);
                if (upgraded)
                {
                    Plugin.Log.LogInfo($"[Progression] Yeni evre acildi -> {progEvaluation.StageDisplayName} ({progEvaluation.Reason})");
                    LootFeedbackNotifier.NotifyStageUnlocked(progEvaluation);
                }
            }

            stageCatalog = Plugin.Settings.BuildStageCatalog();
        }

        AdditiveBarrelLootPlan plan = BarrelLootEngine.BuildCompleteAdditiveLootPlan(
            settings: settings,
            probOptions: probOpts,
            rng: SystemRandomSource.Instance,
            containerKind: containerKind,
            observedVanillaLoot: observedVanillaLoot,
            multiplyNonStackableItems: Plugin.Settings.MultiplyNonStackableItems.Value,
            tracker: Plugin.RollTracker,
            progression: progEvaluation,
            progressionOptions: progOptions,
            stageCatalog: stageCatalog,
            preRolledSurge: preRolledSurge);

        WorldProgressStore.SaveCurrentProgress(Plugin.RollTracker);

        var grantedSummary = new List<string>(plan.TotalAdditiveGrants.Count);

        using (BarrelLootContext.BeginGrantingExtras())
        {
            IReadOnlyList<ItemGrant> grants = plan.TotalAdditiveGrants;
            for (int i = 0; i < grants.Count; i++)
            {
                ItemGrant grant = grants[i];
                if (grant.Amount <= 0)
                {
                    continue;
                }

                Item_Base? baseItem = ItemResolver.Resolve(grant.ItemName);
                if (baseItem == null)
                {
                    if (WarnedMissingItems.Add(grant.ItemName))
                    {
                        Plugin.Log.LogWarning(
                            $"ItemManager icinde '{grant.ItemName}' bulunamadi; bu ek esya atlandi.");
                    }

                    continue;
                }

                int actuallyGranted = SafeInventoryGranter.GrantItemChunked(inventory, baseItem, grant.Amount);
                if (actuallyGranted > 0)
                {
                    grantedSummary.Add($"+{actuallyGranted} {baseItem.UniqueName}");
                }
            }
        }

        bool hasMajorHit = plan.SurgeRoll.Tier != null || plan.TriggeredRareSalvage || plan.UnlockedLoreChapter != null;
        if ((hasMajorHit && Plugin.Settings.LogBonusTriggers.Value) || Plugin.Settings.LogEveryBarrelRoll.Value)
        {
            RollStatsSnapshot stats = Plugin.RollTracker.GetSnapshot();
            string stageLabel = progEvaluation != null ? progEvaluation.StageDisplayName : "Klasik";
            string vanillaSummary = FormatVanillaSummary(observedVanillaLoot);
            string addSummary = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "+0";
            string tierLabel = plan.SurgeRoll.Tier != null
                ? $"{plan.SurgeRoll.Tier.DisplayName}"
                : (plan.SurgeRoll.BlockedByCooldown ? $"cooldown({plan.SurgeRoll.CooldownRemaining})" : "standart");

            Plugin.Log.LogInfo(
                $"[Varil #{stats.TotalBarrels} | {containerName} | {stageLabel} | Sv.{plan.MasteryAfter.Level}/15] " +
                $"Vanilla=({vanillaSummary}) + ADD=({addSummary}) | Kademe={tierLabel}");
        }

        LootFeedbackNotifier.NotifyPlanOutcome(plan, grantedSummary, progEvaluation);
    }

    private static string FormatVanillaSummary(IReadOnlyList<VanillaLootEntry> entries)
    {
        if (entries == null || entries.Count == 0)
        {
            return "yok";
        }

        var parts = new string[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            parts[i] = $"{entries[i].Amount} {entries[i].ItemName}";
        }

        return string.Join(", ", parts);
    }
}
