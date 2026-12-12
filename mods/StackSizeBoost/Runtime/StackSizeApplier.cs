using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.StackSizeBoost.Core;

namespace RaftSimplified.StackSizeBoost.Runtime;

internal static class StackSizeApplier
{
    private static readonly AccessTools.FieldRef<ItemInstance_Inventory, int> StackSizeRef =
        AccessTools.FieldRefAccess<ItemInstance_Inventory, int>("stackSize");

    private static readonly AccessTools.FieldRef<ChatTextFieldController, Network_Player?> ChatLocalPlayerRef =
        AccessTools.FieldRefAccess<ChatTextFieldController, Network_Player?>("localPlayer");

    private static readonly FieldInfo? AllAvailableItemsField =
        AccessTools.Field(typeof(ItemManager), "allAvailableItems");

    private static readonly string[] SampleItemNames =
    {
        "Plank",
        "Plastic",
        "MetalIngot",
        "Cooked_Potato",
        "Arrow_Metal",
    };

    private static readonly object Sync = new();
    private static readonly Dictionary<int, int> OriginalStackSizes = new();
    private static StackApplySummary _lastSummary;
    private static string _lastSampleText = string.Empty;
    private static volatile bool _isApplied;
    private static bool _isApplying;

    public static bool IsApplied => _isApplied;

    public static StackApplySummary LastSummary
    {
        get { lock (Sync) return _lastSummary; }
    }

    public static void InvalidateAppliedState()
    {
        lock (Sync)
        {
            _isApplied = false;
        }
    }

    public static void EnsureApplied()
    {
        if (_isApplied || !ItemManager.ItemsLoaded)
        {
            return;
        }

        ApplyToLoadedItems();
    }

    public static void ApplyToLoadedItems(bool forceLog = false)
    {
        if (!ItemManager.ItemsLoaded)
        {
            return;
        }

        List<Item_Base>? allItems = ReadLoadedItemsDirectly();
        if (allItems == null || allItems.Count == 0)
        {
            return;
        }

        bool enabled = Plugin.Settings.Enabled.Value;
        StackBoostSettings settings = Plugin.Settings.BuildSettings();

        int scanned = 0;
        int modified = 0;
        int skippedNonStackable = 0;
        int skippedProtected = 0;
        int overrideApplied = 0;
        var sampleParts = new List<string>(SampleItemNames.Length);

        lock (Sync)
        {
            if (_isApplying)
            {
                return;
            }

            _isApplying = true;
            try
            {
                for (int i = 0; i < allItems.Count; i++)
                {
                    Item_Base item = allItems[i];
                    if (item == null || item.settings_Inventory == null)
                    {
                        continue;
                    }

                    scanned++;

                    if (!OriginalStackSizes.TryGetValue(item.UniqueIndex, out int vanillaStackSize))
                    {
                        vanillaStackSize = item.settings_Inventory.StackSize;
                        OriginalStackSizes[item.UniqueIndex] = vanillaStackSize;
                    }

                    StackItemDescriptor descriptor = BuildDescriptor(item, vanillaStackSize);
                    int target = enabled
                        ? StackSizeEngine.ComputeTargetStackSize(descriptor, settings)
                        : vanillaStackSize;

                    StackSizeRef(item.settings_Inventory) = target;

                    if (vanillaStackSize <= 1)
                    {
                        skippedNonStackable++;
                    }
                    else if (StackSizeEngine.IsProtectedFromStackBoost(descriptor, settings) ||
                             settings.IsExcluded(descriptor.UniqueName))
                    {
                        skippedProtected++;
                    }
                    else if (target != vanillaStackSize)
                    {
                        modified++;
                        if (settings.ItemOverrides.ContainsKey(descriptor.UniqueName))
                        {
                            overrideApplied++;
                        }
                    }

                    if (IsSampleItem(descriptor.UniqueName))
                    {
                        sampleParts.Add($"{descriptor.UniqueName} {vanillaStackSize}->{target}");
                    }
                }

                _lastSummary = new StackApplySummary(
                    scanned,
                    modified,
                    skippedNonStackable,
                    skippedProtected,
                    overrideApplied);
                _lastSampleText = sampleParts.Count > 0 ? string.Join(", ", sampleParts) : "ornek yok";
                _isApplied = true;
            }
            finally
            {
                _isApplying = false;
            }
        }

        if (Plugin.Settings.LogModifiedSummary.Value || forceLog)
        {
            string sampleText;
            lock (Sync)
            {
                sampleText = _lastSampleText;
            }

            if (!enabled)
            {
                Plugin.Log.LogInfo($"StackSizeBoost devre disi; {scanned} esya vanilla stack limitine donduruldu.");
            }
            else
            {
                Plugin.Log.LogInfo(
                    $"StackSizeBoost uygulandi: {modified}/{scanned} esya guncellendi " +
                    $"({settings.GlobalMultiplier:0.##}x, tavan={settings.MaxStackSize}, " +
                    $"korunan={skippedNonStackable + skippedProtected}) | Ornek: {sampleText}");
            }
        }

        SyncExistingSceneSlots();
    }

    public static void RestoreOriginalStackSizes()
    {
        if (!ItemManager.ItemsLoaded)
        {
            InvalidateAppliedState();
            return;
        }

        List<Item_Base>? allItems = ReadLoadedItemsDirectly();
        if (allItems == null)
        {
            InvalidateAppliedState();
            return;
        }

        lock (Sync)
        {
            if (_isApplying)
            {
                return;
            }

            _isApplying = true;
            try
            {
                for (int i = 0; i < allItems.Count; i++)
                {
                    Item_Base item = allItems[i];
                    if (item == null || item.settings_Inventory == null)
                    {
                        continue;
                    }

                    if (OriginalStackSizes.TryGetValue(item.UniqueIndex, out int vanillaStackSize))
                    {
                        StackSizeRef(item.settings_Inventory) = vanillaStackSize;
                    }
                }

                _isApplied = false;
            }
            finally
            {
                _isApplying = false;
            }
        }

        SyncExistingSceneSlots();
    }

    public static void SyncSlotInstance(Slot? slot)
    {
        if (slot == null ||
            slot.itemInstance == null ||
            slot.itemInstance.baseItem == null ||
            slot.itemInstance.settings_Inventory == null ||
            slot.itemInstance.baseItem.settings_Inventory == null)
        {
            return;
        }

        int current = slot.itemInstance.settings_Inventory.StackSize;
        int target = StackSizeEngine.ResolveSynchronizedStackSize(
            current,
            slot.itemInstance.baseItem.settings_Inventory.StackSize);

        if (current != target)
        {
            StackSizeRef(slot.itemInstance.settings_Inventory) = target;
            slot.RefreshComponents();
        }
    }

    public static void SyncExistingSceneSlots()
    {
        try
        {
            Slot[] slots = UnityEngine.Object.FindObjectsOfType<Slot>(true);
            if (slots == null || slots.Length == 0)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                SyncSlotInstance(slots[i]);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Sahne slotlari senkronize edilirken hata: {ex.Message}");
        }
    }

    public static void SendLocalStatsMessage(ChatManager? chat = null)
    {
        try
        {
            EnsureApplied();

            chat ??= ComponentManager<ChatManager>.Value;
            if (chat == null || chat.chatFieldController == null)
            {
                return;
            }

            StackBoostSettings settings = Plugin.Settings.BuildSettings();
            StackApplySummary summary;
            string sampleText;
            lock (Sync)
            {
                summary = _lastSummary;
                sampleText = _lastSampleText;
            }

            string activeHotbarInfo = DescribeSelectedHotbarItem(chat);
            string msg =
                $"<color=#7CE8FF>[StackSizeBoost v{Plugin.PluginVersion}]</color> Carpan: {settings.GlobalMultiplier:0.##}x (tavan={settings.MaxStackSize}) | " +
                $"Guncellenen: {summary.ModifiedCount}/{summary.TotalItemsScanned} | Ornek: {sampleText} | {activeHotbarInfo}";

            SendLocalChatMessage(chat, msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats mesaji gonderilemedi: {ex.Message}");
        }
    }

    public static void ReloadConfigAndNotify(ChatManager? chat = null)
    {
        try
        {
            if (Plugin.InstanceConfig != null)
            {
                Plugin.InstanceConfig.Reload();
                Plugin.Settings.ValidateAndLogWarnings(Plugin.Log);
            }

            EnsureApplied();

            chat ??= ComponentManager<ChatManager>.Value;
            StackBoostSettings settings = Plugin.Settings.BuildSettings();
            StackApplySummary summary = LastSummary;
            string activeHotbarInfo = DescribeSelectedHotbarItem(chat);

            string msg =
                $"<color=#7CE8FF>[StackSizeBoost v{Plugin.PluginVersion}]</color> Ayarlar yeniden yuklendi | " +
                $"Durum: {(Plugin.Settings.Enabled.Value ? "Acik" : "Kapali")} | " +
                $"Carpan: {settings.GlobalMultiplier:0.##}x (tavan={settings.MaxStackSize}) | " +
                $"Guncellenen: {summary.ModifiedCount}/{summary.TotalItemsScanned} | {activeHotbarInfo}";

            SendLocalChatMessage(chat, msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats reload sirasinda hata: {ex.Message}");
        }
    }

    private static void SendLocalChatMessage(ChatManager? chat, string message)
    {
        if (chat == null || chat.chatFieldController == null)
        {
            return;
        }

        ChatTextFieldController controller = chat.chatFieldController;
        Network_Player? localPlayer = ChatLocalPlayerRef(controller);
        if (localPlayer == null)
        {
            localPlayer = ComponentManager<Network_Player>.Value ?? chat.network?.GetLocalPlayer();
            if (localPlayer != null)
            {
                ChatLocalPlayerRef(controller) = localPlayer;
            }
        }

        if (localPlayer == null)
        {
            Plugin.Log.LogInfo(message);
            return;
        }

        controller.CreateLocalChatMessage(message);
    }

    private static string DescribeSelectedHotbarItem(ChatManager? chat)
    {
        try
        {
            Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
            PlayerInventory? inventory = localPlayer?.Inventory;
            if (inventory == null || inventory.hotbar == null)
            {
                return "Elindeki: (erisilemiyor)";
            }

            ItemInstance? held = inventory.GetSelectedHotbarItem();
            if (held == null || !held.Valid)
            {
                return "Elindeki: (bos)";
            }

            int instanceStack = held.settings_Inventory != null ? held.settings_Inventory.StackSize : 0;
            int baseStack = held.baseItem != null && held.baseItem.settings_Inventory != null
                ? held.baseItem.settings_Inventory.StackSize
                : instanceStack;
            string itemName = !string.IsNullOrEmpty(held.UniqueName)
                ? held.UniqueName
                : held.baseItem?.UniqueName ?? "?";

            if (instanceStack != baseStack && baseStack > 0)
            {
                return $"Elindeki: {itemName} {held.Amount}/{instanceStack} (katalog={baseStack})";
            }

            return $"Elindeki: {itemName} {held.Amount}/{instanceStack}";
        }
        catch
        {
            return "Elindeki: (bilinmiyor)";
        }
    }

    private static List<Item_Base>? ReadLoadedItemsDirectly()
    {
        if (AllAvailableItemsField == null)
        {
            Plugin.Log.LogWarning("ItemManager.allAvailableItems alani bulunamadi.");
            return null;
        }

        return AllAvailableItemsField.GetValue(null) as List<Item_Base>;
    }

    private static StackItemDescriptor BuildDescriptor(Item_Base item, int vanillaStackSize)
    {
        string uniqueName = item.UniqueName ?? string.Empty;
        bool isEquipment = item.settings_equipment != null && item.settings_equipment.EquipType != EquipSlotType.None;
        bool isBlueprint = item.settings_recipe != null && item.settings_recipe.IsBlueprint;
        ItemStackCategory category = ClassifyCategory(item, uniqueName);

        return new StackItemDescriptor(
            uniqueIndex: item.UniqueIndex,
            uniqueName: uniqueName,
            vanillaStackSize: vanillaStackSize,
            maxUses: item.MaxUses,
            isEquipment: isEquipment,
            isBlueprint: isBlueprint,
            category: category);
    }

    private static ItemStackCategory ClassifyCategory(Item_Base item, string uniqueName)
    {
        if (uniqueName.StartsWith("Arrow_", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(uniqueName, "NetCanister", StringComparison.OrdinalIgnoreCase))
        {
            return ItemStackCategory.Ammunition;
        }

        if (item.settings_consumeable != null &&
            (item.settings_consumeable.HungerYield > 0f || item.settings_consumeable.ThirstYield > 0f))
        {
            return ItemStackCategory.Food;
        }

        if (item.settings_buildable != null &&
            (item.settings_buildable.HasBuildablePrefabs || item.settings_buildable.Placeable))
        {
            return ItemStackCategory.Placeable;
        }

        return ItemStackCategory.Resource;
    }

    private static bool IsSampleItem(string uniqueName)
    {
        for (int i = 0; i < SampleItemNames.Length; i++)
        {
            if (string.Equals(uniqueName, SampleItemNames[i], StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
