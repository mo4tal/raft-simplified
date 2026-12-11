using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;
using RaftSimplified.BarrelLootBoost.Runtime;

namespace RaftSimplified.BarrelLootBoost.Patches;

internal sealed class BarrelPickupState
{
    public BarrelLootContext.ScopeToken ScopeToken { get; }
    public PlayerInventory Inventory { get; }
    public BarrelLootRollResult RollResult { get; }
    public string BarrelObjectName { get; }

    public BarrelPickupState(
        BarrelLootContext.ScopeToken scopeToken,
        PlayerInventory inventory,
        BarrelLootRollResult rollResult,
        string barrelObjectName)
    {
        ScopeToken = scopeToken;
        Inventory = inventory;
        RollResult = rollResult;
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
            if (!BarrelClassifier.IsTargetBarrel(item, scope))
            {
                return;
            }

            BarrelLootSettings settings = Plugin.Settings.BuildSettings();
            BarrelLootRollResult result = BarrelLootEngine.RollBonusLoot(settings, UnityRandomSource.Instance);
            if (result.Tier == null)
            {
                return;
            }

            BarrelLootContext.ScopeToken token = BarrelLootContext.Enter(inventory, result.Tier.Multiplier);
            string barrelName = item.gameObject != null ? item.gameObject.name : "Barrel";
            __state = new BarrelPickupState(token, inventory, result, barrelName);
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

            if (Plugin.Settings.LogBonusTriggers.Value)
            {
                string extrasText = grantedSummary.Count > 0 ? string.Join(", ", grantedSummary) : "yok";
                Plugin.Log.LogInfo(
                    $"[{state.BarrelObjectName}] {state.RollResult.Tier.DisplayName} " +
                    $"({state.RollResult.Tier.Multiplier}x loot) tetiklendi -> Ekstralar: {extrasText}");
            }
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
