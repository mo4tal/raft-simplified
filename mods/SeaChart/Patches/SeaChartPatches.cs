using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.SeaChart.Core;
using RaftSimplified.SeaChart.Runtime;
using Steamworks;
using UnityEngine;

namespace RaftSimplified.SeaChart.Patches;

[HarmonyPatch]
internal static class SeaChartPatches
{
    private static readonly FieldInfo? AllAvailableItemsField =
        AccessTools.Field(typeof(ItemManager), "allAvailableItems");

    private static bool _isRegisteringItems;

    private static readonly AccessTools.FieldRef<SelectedRecipeBox, PlayerInventory?> SelectedBoxInvRef =
        AccessTools.FieldRefAccess<SelectedRecipeBox, PlayerInventory?>("playerInventory");

    private static readonly AccessTools.FieldRef<ResearchMenuItem, Item_Base?> ResearchItemRef =
        AccessTools.FieldRefAccess<ResearchMenuItem, Item_Base?>("item");

    private static readonly AccessTools.FieldRef<ResearchMenuItem, Inventory_ResearchTable?> ResearchInventoryRef =
        AccessTools.FieldRefAccess<ResearchMenuItem, Inventory_ResearchTable?>("inventoryRef");

    private static readonly AccessTools.FieldRef<Throwable, bool> ThrowableNeedReleaseRef =
        AccessTools.FieldRefAccess<Throwable, bool>("needToReleaseBeforeThrow");

    [HarmonyPatch(typeof(ItemManager), "LoadAllItems")]
    [HarmonyPostfix]
    private static void LoadAllItemsPostfix()
    {
        TryRegisterSeaChartItemDirectly();
    }

    [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.PreloadAllItems))]
    [HarmonyPostfix]
    private static void PreloadAllItemsPostfix(ref IEnumerator __result)
    {
        if (__result == null)
        {
            return;
        }

        __result = WrapPreload(__result);
    }

    private static IEnumerator WrapPreload(IEnumerator inner)
    {
        while (inner.MoveNext())
        {
            yield return inner.Current;
        }

        TryRegisterSeaChartItemDirectly();
    }

    [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.GetAllItems))]
    [HarmonyPostfix]
    private static void GetAllItemsPostfix(ref List<Item_Base> __result)
    {
        if (_isRegisteringItems || __result == null)
        {
            return;
        }

        _isRegisteringItems = true;
        try
        {
            SeaChartRecipeRegistrar.EnsureRegisteredInAllAvailableItems(__result);
        }
        catch
        {
            // Yoksay
        }
        finally
        {
            _isRegisteringItems = false;
        }
    }

    private static void TryRegisterSeaChartItemDirectly()
    {
        if (_isRegisteringItems || !ItemManager.ItemsLoaded)
        {
            return;
        }

        _isRegisteringItems = true;
        try
        {
            if (AllAvailableItemsField?.GetValue(null) is List<Item_Base> all && all.Count > 0)
            {
                SeaChartRecipeRegistrar.EnsureRegisteredInAllAvailableItems(all);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart ItemManager kaydı hatası: {ex.Message}");
        }
        finally
        {
            _isRegisteringItems = false;
        }
    }

    [HarmonyPatch(typeof(CraftingMenu), "InitializeRecipes")]
    [HarmonyPostfix]
    private static void CraftingInitializeRecipesPostfix(CraftingMenu __instance)
    {
        try
        {
            SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced(preferredCraftingMenu: __instance);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart CraftingMenu.InitializeRecipes senkron hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.CreateMenuItems), new[] { typeof(CraftingMenu) })]
    [HarmonyPostfix]
    private static void CreateMenuItemsPostfix(Inventory_ResearchTable __instance, CraftingMenu craftingMenu)
    {
        try
        {
            SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced(__instance, craftingMenu);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart CreateMenuItems senkron hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.SetTable), new[] { typeof(ResearchTable) })]
    [HarmonyPostfix]
    private static void SetTablePostfix(Inventory_ResearchTable __instance)
    {
        try
        {
            SeaChartWorldStore.EnsureLoadedForCurrentWorld();
            SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart SetTable senkron hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.Research), new[] { typeof(Item_Base), typeof(bool) })]
    [HarmonyPostfix]
    private static void ResearchPostfix(Inventory_ResearchTable __instance)
    {
        try
        {
            SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart Research senkron hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(RGD_ResearchTableWorld), MethodType.Constructor, new[] { typeof(Inventory_ResearchTable) })]
    [HarmonyPostfix]
    private static void ResearchTableWorldCtorPostfix(RGD_ResearchTableWorld __instance)
    {
        try
        {
            // .rgd kayıt dosyasını vanilla temizliğinde tutmak için özel sanal öğe indeksini çıkar
            __instance?.learnedItems?.RemoveAll(id => id == SeaChartRecipeRegistrar.SeaChartItemIndex);
            __instance?.researchedItems?.RemoveAll(id => id == SeaChartRecipeRegistrar.SeaChartItemIndex);
        }
        catch
        {
            // Yoksay
        }
    }

    [HarmonyPatch(typeof(RGD_ResearchTableWorld), nameof(RGD_ResearchTableWorld.RestoreResearchTableWorld), new[] { typeof(Inventory_ResearchTable) })]
    [HarmonyPostfix]
    private static void RestoreResearchTableWorldPostfix(Inventory_ResearchTable inventoryRef)
    {
        try
        {
            SeaChartWorldStore.EnsureLoadedForCurrentWorld();
            SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced(inventoryRef);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart RestoreResearchTableWorld senkron hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.LearnItem), new[] { typeof(Item_Base), typeof(Network_UserId) })]
    [HarmonyPostfix]
    private static void LearnItemPostfix(Item_Base item, bool __result)
    {
        try
        {
            if (Plugin.Settings == null || !Plugin.Settings.Cached.Enabled)
            {
                return;
            }

            if (__result && item != null && item.UniqueIndex == SeaChartRecipeRegistrar.SeaChartItemIndex)
            {
                SeaChartWorldStore.EnsureLoadedForCurrentWorld();
                SeaChartWorldStore.ActiveState.RecipeLearned = true;
                SeaChartWorldStore.SaveCurrentWorld();
                SeaChartRecipeRegistrar.EnsureResearchTableAndCraftingMenuSynced();

                SeaChartBridge.PushToast(
                    categoryTag: "TARİF ÖĞRENİLDİ",
                    title: "Denizci Parşömen Haritası Açıldı",
                    body: "Artık Envanter [Tab] -> Navigasyon sekmesinden haritanı üretebilirsin!",
                    accentHex: "#E2B45A",
                    iconKind: 4,
                    durationSeconds: 6.2f,
                    coalesceKey: "seachart-learned");

                BroadcastSyncMessage(new SeaChartSyncMessage
                {
                    Kind = SeaChartSyncKind.LearnRecipe,
                    RecipeLearned = true,
                    ChartCrafted = SeaChartWorldStore.ActiveState.ChartCrafted,
                });
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart LearnItem hatası: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ResearchMenuItem), nameof(ResearchMenuItem.LearnButton))]
    [HarmonyPrefix]
    private static bool ResearchLearnButtonPrefix(ResearchMenuItem __instance)
    {
        try
        {
            if (__instance == null)
            {
                return true;
            }

            Item_Base? item = ResearchItemRef(__instance);
            if (item == null || item.UniqueIndex != SeaChartRecipeRegistrar.SeaChartItemIndex)
            {
                return true;
            }

            if (item.settings_recipe.Learned)
            {
                return false;
            }

            Inventory_ResearchTable? invRef = ResearchInventoryRef(__instance);
            Network_Player? localPlayer = __instance.localPlayer ?? ComponentManager<Network_Player>.Value;
            if (invRef != null && localPlayer != null)
            {
                // Vanilla Message_ResearchTable_ResearchOrLearn paketine 24701 indeksini sızdırmadan doğrudan öğren ve [RSM|1|LEARN|...] ile senkronize et
                invRef.LearnItem(item, localPlayer.steamID);
                invRef.TestResearcherAchievement(autoLearnRecipe: false);
            }

            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart ResearchMenuItem.LearnButton prefix hatası: {ex.Message}");
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory_ResearchTable), nameof(Inventory_ResearchTable.LearnItemNetworked), new[] { typeof(Item_Base), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool LearnItemNetworkedPrefix(Inventory_ResearchTable __instance, Item_Base item, Network_UserId researcherID)
    {
        try
        {
            if (item == null || item.UniqueIndex != SeaChartRecipeRegistrar.SeaChartItemIndex)
            {
                return true;
            }

            // Gamepad / Steam Deck ve ağ akışında sanal 24701 indeksini vanilla P2P RPC paketine sızdırmadan yerelde öğren
            __instance?.LearnItem(item, researcherID);
            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart LearnItemNetworked prefix hatası: {ex.Message}");
            return true;
        }
    }

    [HarmonyPatch(typeof(CraftingMenu), nameof(CraftingMenu.CraftItem))]
    [HarmonyPrefix]
    private static bool CraftItemPrefix(CraftingMenu __instance)
    {
        try
        {
            if (Plugin.Settings == null || !Plugin.Settings.Cached.Enabled ||
                __instance == null || __instance.selectedRecipeBox == null)
            {
                return true;
            }

            Item_Base? toCraft = __instance.selectedRecipeBox.ItemToCraft;
            if (toCraft == null || toCraft.UniqueIndex != SeaChartRecipeRegistrar.SeaChartItemIndex)
            {
                return true;
            }

            SeaChartWorldStore.EnsureLoadedForCurrentWorld();
            if (SeaChartWorldStore.ActiveState.ChartCrafted)
            {
                ComponentManager<SoundManager>.Value?.PlayUI_Click();
                SeaChartBridge.PushToast(
                    categoryTag: "DENİZCİ HARİTASI HAZIR",
                    title: "Parşömen Harita Zaten Üretildi",
                    body: "Denizci Parşömen Haritası zaten üretildi ve kullanıma açık! [M] ile haritayı açabilirsin.",
                    accentHex: "#E2B45A",
                    iconKind: 4,
                    durationSeconds: 5.0f,
                    coalesceKey: "seachart-already-crafted");
                return false;
            }

            PlayerInventory? inv = SelectedBoxInvRef(__instance.selectedRecipeBox) ?? ComponentManager<PlayerInventory>.Value;
            Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
            if (inv == null || localPlayer == null)
            {
                return true;
            }

            if (!GameModeValueManager.GetCurrentGameModeValue().playerSpecificVariables.unlimitedResources)
            {
                inv.RemoveCostMultipleIncludeSecondaryInventories(toCraft.settings_recipe.NewCost);
            }

            ComponentManager<SoundManager>.Value?.PlayUI_MoveItem();

            SeaChartHudAndModalController.Instance?.NotifyRecipeLearnedOrCrafted(craftedNow: true);
            if (Plugin.Settings?.Cached.ShareCraftWithCrew == true)
            {
                BroadcastSyncMessage(new SeaChartSyncMessage
                {
                    Kind = SeaChartSyncKind.CraftChart,
                    RecipeLearned = true,
                    ChartCrafted = true,
                });
            }

            // Envanterde slot işgal etmeden kalıcı harita erişimi açıldığı için vanilla AddItem atlanır
            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart CraftItem prefix hatası: {ex.Message}");
            return true;
        }
    }

    // --- Tam Fare, Tekerlek, Klavye ve Araç Kullanımı İzolasyonu ---

    [HarmonyPatch(typeof(MouseLook), "Update")]
    [HarmonyPrefix]
    private static bool MouseLookUpdatePrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen;
    }

    [HarmonyPatch(typeof(Hotbar), "HandleHotbarSelection")]
    [HarmonyPrefix]
    private static bool HotbarSelectionPrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen &&
               !SeaChartHudAndModalController.IsPinInputFocused;
    }

    [HarmonyPatch(typeof(Player), "Update")]
    [HarmonyPrefix]
    private static bool PlayerUpdatePrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen &&
               !SeaChartHudAndModalController.IsPinInputFocused;
    }

    [HarmonyPatch(typeof(UsableTool), "Update")]
    [HarmonyPrefix]
    private static bool UsableToolUpdatePrefix(ref bool __result)
    {
        if (SeaChartHudAndModalController.IsMapModalOpen)
        {
            __result = false;
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Axe), "Update")]
    [HarmonyPrefix]
    private static bool AxeUpdatePrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen;
    }

    [HarmonyPatch(typeof(FishingRod), "Update")]
    [HarmonyPrefix]
    private static bool FishingRodUpdatePrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen;
    }

    [HarmonyPatch(typeof(BlockCreator), "Update")]
    [HarmonyPrefix]
    private static bool BlockCreatorUpdatePrefix()
    {
        return !SeaChartHudAndModalController.IsMapModalOpen;
    }

    [HarmonyPatch(typeof(Throwable), "HandleLocalClient")]
    [HarmonyPrefix]
    private static bool ThrowableHandleLocalClientPrefix(Throwable __instance)
    {
        if (SeaChartHudAndModalController.IsMapModalOpen)
        {
            if (__instance != null)
            {
                ThrowableNeedReleaseRef(__instance) = true;
            }

            return false;
        }

        return true;
    }

    // --- Dünya Olayları & Ağ Senkronizasyonu ---

    [HarmonyPatch(typeof(BlockCreator), nameof(BlockCreator.CreateBlock))]
    [HarmonyPostfix]
    private static void CreateBlockPostfix()
    {
        if (Plugin.Settings != null && Plugin.Settings.Cached.Enabled)
        {
            SeaChartHudAndModalController.Instance?.MarkRaftStructureDirty();
        }
    }

    [HarmonyPatch(typeof(BlockCreator), nameof(BlockCreator.RemoveBlock), new[] { typeof(Block), typeof(Network_Player), typeof(bool) })]
    [HarmonyPostfix]
    private static void RemoveBlockPostfix()
    {
        if (Plugin.Settings != null && Plugin.Settings.Cached.Enabled)
        {
            SeaChartHudAndModalController.Instance?.MarkRaftStructureDirty();
        }
    }

    [HarmonyPatch(typeof(WorldShiftManager), nameof(WorldShiftManager.ResetToCenter), new[] { typeof(Vector3) })]
    [HarmonyPostfix]
    private static void WorldShiftPostfix(Vector3 shift)
    {
        SeaChartHudAndModalController.Instance?.OnWorldShift(shift);
    }

    [HarmonyPatch(typeof(CanvasHelper), nameof(CanvasHelper.OpenMenu), new[] { typeof(MenuType), typeof(bool) })]
    [HarmonyPrefix]
    private static bool OpenMenuPrefix(MenuType menuType)
    {
        if (menuType == MenuType.PauseMenu)
        {
            if (Time.frameCount == SeaChartHudAndModalController.LastEscCloseFrame)
            {
                return false;
            }

            if (SeaChartHudAndModalController.IsMapModalOpen)
            {
                SeaChartHudAndModalController.Instance?.HandleEscapeKeyFromPatch();
                return false;
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(CanvasHelper), nameof(CanvasHelper.CloseAllMenus))]
    [HarmonyPostfix]
    private static void CloseAllMenusPostfix()
    {
        SeaChartHudAndModalController.Instance?.CloseModalFromEsc();
    }

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void OnSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            SeaChartHudAndModalController.Instance?.OnLeaveGame();
        }
    }

    [HarmonyPatch(typeof(ChatTextFieldController), nameof(ChatTextFieldController.CreatePlayerJoinText), new[] { typeof(Network_Player) })]
    [HarmonyPostfix]
    private static void OnPlayerJoinedPostfix()
    {
        if (Raft_Network.IsHost && Plugin.Settings != null && Plugin.Settings.Cached.Enabled)
        {
            SeaChartWorldState st = SeaChartWorldStore.ActiveState;
            BroadcastSyncMessage(new SeaChartSyncMessage
            {
                Kind = SeaChartSyncKind.StateSnapshot,
                RecipeLearned = st.RecipeLearned,
                ChartCrafted = st.ChartCrafted && Plugin.Settings.Cached.ShareCraftWithCrew,
                WorldOriginX = st.Coordinates.WorldOriginAbsX,
                WorldOriginZ = st.Coordinates.WorldOriginAbsZ,
            });
        }
    }

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool HandleChatMessageInputPrefix(ChatManager __instance, string text, Network_UserId textWriterSteamID)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '[')
        {
            return true;
        }

        try
        {
            if (!SeaChartSyncProtocol.TryDecode(text, out SeaChartSyncMessage? msg) || msg == null)
            {
                return true;
            }

            if (Plugin.Settings == null || !Plugin.Settings.Cached.Enabled)
            {
                return false;
            }

            Network_Player? local = ComponentManager<Network_Player>.Value ?? __instance?.network?.GetLocalPlayer();
            bool isFromRemote = local == null || textWriterSteamID != local.steamID;

            if (isFromRemote)
            {
                ApplyIncomingSync(msg);

                // 3+ kişilik co-op oturumlarında Host, bir istemciden gelen pin/harita paketini diğerlerine röleler
                if (Raft_Network.IsHost && __instance != null && __instance.network != null)
                {
                    var relay = new Message_IngameChat(Messages.Ingame_Chat_Message, __instance, textWriterSteamID, text);
                    __instance.network.RPCExclude(
                        relay,
                        Target.Other,
                        textWriterSteamID,
                        EP2PSend.k_EP2PSendReliable,
                        NetworkChannel.Channel_Game);
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart ağ senkron mesajı işlenemedi: {ex.Message}");
            return false;
        }
    }

    public static void BroadcastSyncMessage(SeaChartSyncMessage msg)
    {
        try
        {
            if (Raft_Network.InSinglePlayerMode)
            {
                return;
            }

            ChatManager? chat = ComponentManager<ChatManager>.Value;
            Network_Player? local = ComponentManager<Network_Player>.Value ?? chat?.network?.GetLocalPlayer();
            if (chat == null || chat.network == null || local == null)
            {
                return;
            }

            string wire = SeaChartSyncProtocol.Encode(msg);
            var netMsg = new Message_IngameChat(Messages.Ingame_Chat_Message, chat, local.steamID, wire);
            if (Raft_Network.IsHost)
            {
                chat.network.RPC(netMsg, Target.Other, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
            }
            else
            {
                chat.network.SendP2P(chat.network.HostID, netMsg, EP2PSend.k_EP2PSendReliable, NetworkChannel.Channel_Game);
            }
        }
        catch
        {
            // Tek oyunculu veya sohbet henüz hazır değilse yoksay
        }
    }

    private static void ApplyIncomingSync(SeaChartSyncMessage msg)
    {
        SeaChartWorldStore.EnsureLoadedForCurrentWorld();
        SeaChartWorldState state = SeaChartWorldStore.ActiveState;

        switch (msg.Kind)
        {
            case SeaChartSyncKind.LearnRecipe:
                if (msg.RecipeLearned && !state.RecipeLearned)
                {
                    state.RecipeLearned = true;
                    SeaChartRecipeRegistrar.SyncLearnedStateToMenu(true);
                    SeaChartWorldStore.SaveCurrentWorld();
                }

                break;

            case SeaChartSyncKind.CraftChart:
                if (Plugin.Settings?.Cached.ShareCraftWithCrew == true && msg.ChartCrafted)
                {
                    SeaChartHudAndModalController.Instance?.NotifyRecipeLearnedOrCrafted(craftedNow: true);
                }

                break;

            case SeaChartSyncKind.PinUpsert:
                state.Waypoints.AddOrUpdate(
                    msg.AbsX,
                    msg.AbsZ,
                    msg.Label,
                    (PinIconKind)Math.Clamp((int)msg.IconKind, 0, 5),
                    msg.ColorIndex,
                    showOnCompass: true,
                    forcedId: msg.PinId);
                SeaChartBridge.SyncAllPinsToCompass(state);
                SeaChartHudAndModalController.Instance?.RefreshPinListIfOpen();
                SeaChartWorldStore.SaveCurrentWorld();
                break;

            case SeaChartSyncKind.PinDelete:
                if (state.Waypoints.RemoveById(msg.PinId))
                {
                    SeaChartBridge.SyncAllPinsToCompass(state);
                    SeaChartHudAndModalController.Instance?.RefreshPinListIfOpen();
                    SeaChartWorldStore.SaveCurrentWorld();
                }

                break;

            case SeaChartSyncKind.StateSnapshot:
                bool dirty = false;
                if (!Raft_Network.IsHost &&
                    !double.IsNaN(msg.WorldOriginX) && !double.IsInfinity(msg.WorldOriginX) &&
                    !double.IsNaN(msg.WorldOriginZ) && !double.IsInfinity(msg.WorldOriginZ) &&
                    (Math.Abs(state.Coordinates.WorldOriginAbsX - msg.WorldOriginX) > 0.05 ||
                     Math.Abs(state.Coordinates.WorldOriginAbsZ - msg.WorldOriginZ) > 0.05))
                {
                    state.Coordinates.RestoreSavedOrigin(msg.WorldOriginX, msg.WorldOriginZ, state.Coordinates.ShiftGeneration);
                    dirty = true;
                }

                if (msg.RecipeLearned && !state.RecipeLearned)
                {
                    state.RecipeLearned = true;
                    SeaChartRecipeRegistrar.SyncLearnedStateToMenu(true);
                    dirty = true;
                }

                if (Plugin.Settings?.Cached.ShareCraftWithCrew == true && msg.ChartCrafted && !state.ChartCrafted)
                {
                    state.ChartCrafted = true;
                    dirty = true;
                }

                if (dirty)
                {
                    SeaChartWorldStore.SaveCurrentWorld();
                }

                break;
        }
    }
}
