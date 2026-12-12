using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using RaftSimplified.StackSizeBoost.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.StackSizeBoost.Runtime;

internal static class StackSizeApplier
{
    private const string TurkishLocalizationPluginGuid = "com.mo4tal.raft.turkish-localization";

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

        bool enabled = Plugin.Settings.CachedEnabled;
        StackBoostSettings settings = Plugin.Settings.BuildSettings();

        int scanned = 0;
        int modified = 0;
        int skippedNonStackable = 0;
        int skippedProtected = 0;
        int overrideApplied = 0;
        bool anyCatalogStackChanged = false;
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

                    int currentLiveStack = item.settings_Inventory.StackSize;
                    if (!OriginalStackSizes.TryGetValue(item.UniqueIndex, out int vanillaStackSize))
                    {
                        vanillaStackSize = currentLiveStack;
                        OriginalStackSizes[item.UniqueIndex] = vanillaStackSize;
                    }

                    StackItemDescriptor descriptor = BuildDescriptor(item, vanillaStackSize);
                    int target = enabled
                        ? StackSizeEngine.ComputeTargetStackSize(descriptor, settings)
                        : vanillaStackSize;

                    if (currentLiveStack != target)
                    {
                        StackSizeRef(item.settings_Inventory) = target;
                        anyCatalogStackChanged = true;
                    }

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
                        string displayLabel = ResolveItemDisplayName(item, descriptor.UniqueName);
                        sampleParts.Add($"{displayLabel} {vanillaStackSize}->{target}");
                    }
                }

                _lastSummary = new StackApplySummary(
                    scanned,
                    modified,
                    skippedNonStackable,
                    skippedProtected,
                    overrideApplied);
                _lastSampleText = sampleParts.Count > 0 ? string.Join(", ", sampleParts) : "örnek yok";
                _isApplied = true;
            }
            finally
            {
                _isApplying = false;
            }
        }

        if (Plugin.Settings.CachedLogModifiedSummary || forceLog)
        {
            string sampleText;
            lock (Sync)
            {
                sampleText = _lastSampleText;
            }

            if (!enabled)
            {
                Plugin.Log.LogInfo($"StackSizeBoost devre dışı; {scanned} eşya vanilla yığın limitine döndürüldü.");
            }
            else
            {
                Plugin.Log.LogInfo(
                    $"StackSizeBoost uygulandı: {modified}/{scanned} eşya güncellendi " +
                    $"({settings.GlobalMultiplier:0.##}x, tavan={settings.MaxStackSize}, " +
                    $"korunan={skippedNonStackable + skippedProtected}) | Örnek: {sampleText}");
            }
        }

        if (anyCatalogStackChanged && !Raft_Network.InMenuScene)
        {
            SyncExistingSceneSlots();
        }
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

        bool anyRestored = false;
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

                    if (OriginalStackSizes.TryGetValue(item.UniqueIndex, out int vanillaStackSize) &&
                        item.settings_Inventory.StackSize != vanillaStackSize)
                    {
                        StackSizeRef(item.settings_Inventory) = vanillaStackSize;
                        anyRestored = true;
                    }
                }

                _isApplied = false;
            }
            finally
            {
                _isApplying = false;
            }
        }

        if (anyRestored && !Raft_Network.InMenuScene)
        {
            SyncExistingSceneSlots();
        }
    }

    public static void ClearCacheOnQuit()
    {
        lock (Sync)
        {
            OriginalStackSizes.Clear();
            _isApplied = false;
            _lastSummary = default;
            _lastSampleText = string.Empty;
        }
    }

    public static void SyncSlotInstance(Slot? slot)
    {
        // Hızlı saf-C# null elemesi: boş slotlarda (SetItem(null)) Unity C++ op_Equality maliyetini atlar
        if (!_isApplied ||
            (object?)slot == null ||
            slot.itemInstance == null ||
            slot.itemInstance.settings_Inventory == null ||
            (object?)slot.itemInstance.baseItem == null ||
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
        if (Raft_Network.InMenuScene)
        {
            return;
        }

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
            Plugin.Log?.LogDebug($"Sahne slotları senkronize edilirken hata: {ex.Message}");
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
            string fallbackSampleText;
            lock (Sync)
            {
                summary = _lastSummary;
                fallbackSampleText = _lastSampleText;
            }

            string sampleText = BuildLiveSampleText(fallbackSampleText);
            string activeHotbarInfo = DescribeSelectedHotbarItem(chat);
            string msg =
                $"<color=#E6B86A>[StackSizeBoost v{Plugin.PluginVersion}]</color> Yığın çarpanı: {settings.GlobalMultiplier:0.##}x (tavan={settings.MaxStackSize}) | " +
                $"Güncellenen: {summary.ModifiedCount}/{summary.TotalItemsScanned} | Örnek: {sampleText} | {activeHotbarInfo}";

            SendLocalChatMessage(chat, msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats mesajı gönderilemedi: {ex.Message}");
        }
    }

    public static void SendLocalHelpMessage(ChatManager? chat = null)
    {
        try
        {
            chat ??= ComponentManager<ChatManager>.Value;
            string msg =
                $"<color=#E6B86A>[StackSizeBoost v{Plugin.PluginVersion}]</color> Komutlar: " +
                "/stackstats (anlık özet ve eldeki eşya yığın limiti) | /stackstats reload (yapılandırmayı yeniden yükle)";
            SendLocalChatMessage(chat, msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats help mesajı gönderilemedi: {ex.Message}");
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
                $"<color=#E6B86A>[StackSizeBoost v{Plugin.PluginVersion}]</color> Ayarlar yeniden yüklendi | " +
                $"Durum: {(Plugin.Settings.CachedEnabled ? "Açık" : "Kapalı")} | " +
                $"Yığın çarpanı: {settings.GlobalMultiplier:0.##}x (tavan={settings.MaxStackSize}) | " +
                $"Güncellenen: {summary.ModifiedCount}/{summary.TotalItemsScanned} | {activeHotbarInfo}";

            SendLocalChatMessage(chat, msg);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"/stackstats reload sırasında hata: {ex.Message}");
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

        bool supportsUnicode = DetectChatTurkishUnicodeSupport(controller);
        string formatted = StackSizeEngine.FormatDisplayTurkish(message, supportsUnicode);

        if (localPlayer == null)
        {
            Plugin.Log.LogInfo(formatted);
            return;
        }

        controller.CreateLocalChatMessage(formatted);
    }

    private static bool DetectChatTurkishUnicodeSupport(ChatTextFieldController? controller)
    {
        if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(TurkishLocalizationPluginGuid))
        {
            return true;
        }

        Text? inputText = controller != null && controller.chatInputField != null
            ? controller.chatInputField.textComponent
            : null;
        Font? font = inputText != null ? inputText.font : null;
        if (font == null)
        {
            return false;
        }

        if (font.dynamic)
        {
            return true;
        }

        return font.HasCharacter('ş') &&
               font.HasCharacter('ğ') &&
               font.HasCharacter('ı') &&
               font.HasCharacter('İ');
    }

    private static string BuildLiveSampleText(string fallbackSampleText)
    {
        try
        {
            List<Item_Base>? allItems = ReadLoadedItemsDirectly();
            if (allItems == null || allItems.Count == 0)
            {
                return fallbackSampleText;
            }

            var parts = new List<string>(SampleItemNames.Length);
            lock (Sync)
            {
                for (int i = 0; i < allItems.Count; i++)
                {
                    Item_Base item = allItems[i];
                    if (item == null || item.settings_Inventory == null)
                    {
                        continue;
                    }

                    string uniqueName = item.UniqueName ?? string.Empty;
                    if (!IsSampleItem(uniqueName))
                    {
                        continue;
                    }

                    int currentStack = item.settings_Inventory.StackSize;
                    int vanillaStack = OriginalStackSizes.TryGetValue(item.UniqueIndex, out int orig)
                        ? orig
                        : currentStack;
                    string displayLabel = ResolveItemDisplayName(item, uniqueName);
                    parts.Add($"{displayLabel} {vanillaStack}->{currentStack}");
                }
            }

            return parts.Count > 0 ? string.Join(", ", parts) : fallbackSampleText;
        }
        catch
        {
            return fallbackSampleText;
        }
    }

    private static string ResolveItemDisplayName(Item_Base? item, string fallbackUniqueName)
    {
        try
        {
            string? displayName = item?.settings_Inventory?.DisplayName;
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName!.Trim();
            }
        }
        catch
        {
            // Yerelleştirilmiş DisplayName erişilemezse UniqueName yedeğine düş
        }

        return fallbackUniqueName;
    }

    private static string DescribeSelectedHotbarItem(ChatManager? chat)
    {
        try
        {
            Network_Player? localPlayer = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
            PlayerInventory? inventory = localPlayer?.Inventory;
            if (inventory == null || inventory.hotbar == null)
            {
                return "Eldeki: Erişilemiyor";
            }

            ItemInstance? held = inventory.GetSelectedHotbarItem();
            if (held == null || !held.Valid)
            {
                return "Eldeki: Yok";
            }

            int instanceStack = held.settings_Inventory != null ? held.settings_Inventory.StackSize : 0;
            int baseStack = held.baseItem != null && held.baseItem.settings_Inventory != null
                ? held.baseItem.settings_Inventory.StackSize
                : instanceStack;
            string fallbackName = !string.IsNullOrEmpty(held.UniqueName)
                ? held.UniqueName
                : held.baseItem?.UniqueName ?? "?";
            string itemName = ResolveItemDisplayName(held.baseItem, fallbackName);

            if (instanceStack != baseStack && baseStack > 0)
            {
                return $"Eldeki: {itemName} {held.Amount}/{instanceStack} (katalog={baseStack})";
            }

            return $"Eldeki: {itemName} {held.Amount}/{instanceStack}";
        }
        catch
        {
            return "Eldeki: Bilinmiyor";
        }
    }

    private static List<Item_Base>? ReadLoadedItemsDirectly()
    {
        if (AllAvailableItemsField == null)
        {
            Plugin.Log.LogWarning("ItemManager.allAvailableItems alanı bulunamadı.");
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
