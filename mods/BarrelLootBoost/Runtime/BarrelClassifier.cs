using HarmonyLib;
using RaftSimplified.BarrelLootBoost.Core;

namespace RaftSimplified.BarrelLootBoost.Runtime;

internal static class BarrelClassifier
{
    private static readonly AccessTools.FieldRef<RandomDropper, SO_RandomDropper> DropperAssetRef =
        AccessTools.FieldRefAccess<RandomDropper, SO_RandomDropper>("randomDropperAsset");

    public static bool IsTargetBarrel(PickupItem item, BarrelScopeOptions options)
    {
        return Classify(item, options) != ContainerKind.Unknown;
    }

    public static ContainerKind Classify(PickupItem item, BarrelScopeOptions options)
    {
        if (item == null)
        {
            return ContainerKind.Unknown;
        }

        string dropperAssetName = string.Empty;
        if (item.dropper != null)
        {
            SO_RandomDropper? asset = DropperAssetRef(item.dropper);
            if (asset != null)
            {
                dropperAssetName = asset.name;
            }
        }

        string yieldAssetName = string.Empty;
        bool hasYield = false;
        if (item.yieldHandler != null)
        {
            if (item.yieldHandler.yieldAsset != null)
            {
                yieldAssetName = item.yieldHandler.yieldAsset.name;
            }

            hasYield = (item.yieldHandler.Yield != null && item.yieldHandler.Yield.Count > 0) ||
                       (item.yieldHandler.yieldAsset != null &&
                        item.yieldHandler.yieldAsset.yieldAssets != null &&
                        item.yieldHandler.yieldAsset.yieldAssets.Count > 0);
        }

        bool hasLootSource =
            hasYield ||
            item.dropper != null ||
            (item.specificPickups != null && item.specificPickups.Length > 0);

        bool hasValidItemInstance = item.itemInstance != null && item.itemInstance.Valid;

        var input = new BarrelClassificationInput(
            pickupTerm: item.pickupTerm,
            objectName: item.gameObject != null ? item.gameObject.name : string.Empty,
            dropperAssetName: dropperAssetName,
            yieldAssetName: yieldAssetName,
            isDropped: item.isDropped,
            isDefaultPickupType: item.pickupItemType == PickupItemType.Default,
            hasValidItemInstance: hasValidItemInstance,
            hasLootSource: hasLootSource);

        return BarrelClassifierRules.Classify(input, options);
    }
}
