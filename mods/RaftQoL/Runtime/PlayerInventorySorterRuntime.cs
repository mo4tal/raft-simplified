using System;
using System.Collections.Generic;
using HarmonyLib;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.RaftQoL.Runtime;

internal static class PlayerInventorySorterRuntime
{
    private static readonly AccessTools.FieldRef<Inventory, GameObject?> SortButtonRef =
        AccessTools.FieldRefAccess<Inventory, GameObject?>("sortButton");

    private static readonly AccessTools.FieldRef<Inventory, Sprite?> NormalSpriteRef =
        AccessTools.FieldRefAccess<Inventory, Sprite?>("normalSprite");

    private static readonly string[] CandidateStorageItems =
    {
        "Placeable_Storage_Medium",
        "Placeable_Storage_Large",
        "Placeable_Storage_Small",
    };

    private static GameObject? _attachedSortButton;
    private static PlayerInventory? _boundInventory;

    public static void EnsureSortButtonAttached(PlayerInventory? playerInventory)
    {
        if (playerInventory == null ||
            !Plugin.Settings.Enabled.Value ||
            !Plugin.Settings.EnablePlayerInventorySortButton.Value)
        {
            return;
        }

        if (_attachedSortButton != null && ReferenceEquals(_boundInventory, playerInventory))
        {
            return;
        }

        GameObject? templateBtn = TryFindVanillaChestSortButtonPrefab(out Vector2? templateAnchoredPos, out Vector2? templateAnchorMin, out Vector2? templateAnchorMax, out Vector2? templatePivot);
        GameObject createdBtn;

        if (templateBtn != null)
        {
            createdBtn = UnityEngine.Object.Instantiate(templateBtn, playerInventory.transform, worldPositionStays: false);
            createdBtn.name = "RaftSimplified_PlayerSortButton";

            RectTransform rt = createdBtn.GetComponent<RectTransform>();
            if (rt != null)
            {
                if (templateAnchorMin.HasValue && templateAnchorMax.HasValue && templatePivot.HasValue && templateAnchoredPos.HasValue)
                {
                    rt.anchorMin = templateAnchorMin.Value;
                    rt.anchorMax = templateAnchorMax.Value;
                    rt.pivot = templatePivot.Value;
                    rt.anchoredPosition = templateAnchoredPos.Value + new Vector2(
                        Plugin.Settings.SortButtonOffsetX.Value,
                        Plugin.Settings.SortButtonOffsetY.Value);
                }
                else
                {
                    PositionButtonOnTopRightFrame(rt, playerInventory);
                }
            }
        }
        else
        {
            createdBtn = BuildFallbackVanillaStyledSortButton(playerInventory);
        }

        Button? uiButton = createdBtn.GetComponent<Button>() ?? createdBtn.GetComponentInChildren<Button>(true);
        if (uiButton == null)
        {
            uiButton = createdBtn.AddComponent<Button>();
        }

        // Sandik prefab'indan gelen kalici (m_PersistentCalls) Sort() baglantisini tamamen sifirla;
        // boylece PlayerInventory.Clear() ASLA tetiklenmez ve ekipmanlar %100 korunur!
        uiButton.onClick = new Button.ButtonClickedEvent();
        PlayerInventory captured = playerInventory;
        uiButton.onClick.AddListener(() => ExecuteSafePlayerSort(captured));

        createdBtn.SetActive(true);
        SortButtonRef(playerInventory) = createdBtn;

        _attachedSortButton = createdBtn;
        _boundInventory = playerInventory;
        Plugin.Log.LogInfo("Oyuncu envanterine vanilla uyumlu Sirala (Sort) butonu eklendi.");
    }

    public static void ExecuteSafePlayerSort(PlayerInventory? playerInventory)
    {
        try
        {
            if (playerInventory == null || playerInventory.allSlots == null || playerInventory.allSlots.Count == 0)
            {
                return;
            }

            // Suruklenen esya varsa once sifirla ki yuva karismasin
            Inventory.fromSlot = null;
            Inventory.hoverSlot = null;
            playerInventory.ResetMoveSlots();

            int slotCount = playerInventory.allSlots.Count;
            var snapshots = new List<SortableSlotSnapshot>(slotCount);

            for (int i = 0; i < slotCount; i++)
            {
                Slot slot = playerInventory.allSlots[i];
                if (slot == null)
                {
                    continue;
                }

                bool isHotbar = slot.slotType == SlotType.Hotbar || i < playerInventory.hotslotCount;
                bool isActive = slot.active && slot.gameObject != null && slot.gameObject.activeSelf;

                SortableItemPayload? payload = null;
                if (slot.HasValidItemInstance() && slot.itemInstance != null && slot.itemInstance.baseItem != null)
                {
                    ItemInstance inst = slot.itemInstance;
                    Item_Base baseItem = inst.baseItem;
                    int liveStackSize = baseItem.settings_Inventory != null
                        ? Math.Max(1, baseItem.settings_Inventory.StackSize)
                        : (inst.settings_Inventory != null ? Math.Max(1, inst.settings_Inventory.StackSize) : 1);
                    string dispName = baseItem.settings_Inventory != null && !string.IsNullOrEmpty(baseItem.settings_Inventory.DisplayName)
                        ? baseItem.settings_Inventory.DisplayName
                        : baseItem.UniqueName;

                    payload = new SortableItemPayload(
                        uniqueIndex: baseItem.UniqueIndex,
                        uniqueName: baseItem.UniqueName,
                        displayName: dispName,
                        category: ClassifyItem(baseItem),
                        amount: inst.Amount,
                        maxStackSize: liveStackSize,
                        uses: inst.Uses,
                        baseMaxUses: Math.Max(1, inst.BaseItemMaxUses),
                        exclusiveString: inst.exclusiveString,
                        originalTag: inst.Clone());
                }

                snapshots.Add(new SortableSlotSnapshot(i, isHotbar, isActive, payload));
            }

            InventorySortPlan plan = InventorySortEngine.ComputePlayerInventorySortPlan(
                snapshots,
                includeHotbarInFullSort: Plugin.Settings.IncludeHotbarInFullSort.Value,
                topUpExistingHotbarStacks: Plugin.Settings.TopUpHotbarStacksOnSort.Value);

            if (!plan.Succeeded)
            {
                Plugin.Log.LogWarning($"Envanter siralama guvenlik kilidi devreye girdi: {plan.FailureReason}");
                return;
            }

            if (!plan.ChangedAnySlot)
            {
                SoundManager? smNoChange = ComponentManager<SoundManager>.Value;
                smNoChange?.PlayUI_MoveItem();
                return;
            }

            foreach (KeyValuePair<int, SortableItemPayload?> kv in plan.UpdatedSlotsByIndex)
            {
                int idx = kv.Key;
                if (idx < 0 || idx >= playerInventory.allSlots.Count)
                {
                    continue;
                }

                Slot targetSlot = playerInventory.allSlots[idx];
                if (targetSlot == null)
                {
                    continue;
                }

                SortableItemPayload? next = kv.Value;
                if (next == null || next.Amount <= 0)
                {
                    targetSlot.SetItem(null);
                    continue;
                }

                if (!next.CanMergeStacks && next.OriginalTag is ItemInstance exactClone)
                {
                    targetSlot.SetItem(exactClone.Clone());
                }
                else
                {
                    Item_Base? resolved = ItemManager.GetItemByIndex(next.UniqueIndex) ??
                                          ItemManager.GetItemByName(next.UniqueName);
                    if (resolved != null)
                    {
                        var freshInstance = new ItemInstance(resolved, next.Amount, resolved.MaxUses, next.ExclusiveString);
                        targetSlot.SetItem(freshInstance);
                    }
                }
            }

            if (playerInventory.hotbar != null)
            {
                playerInventory.hotbar.ReselectCurrentSlot();
            }

            SoundManager? soundManager = ComponentManager<SoundManager>.Value;
            soundManager?.PlayUI_MoveItem();
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Oyuncu envanteri siralanirken beklenmeyen hata: {ex}");
        }
    }

    private static InventorySortCategory ClassifyItem(Item_Base item)
    {
        string name = item.UniqueName ?? string.Empty;

        if (item.settings_recipe != null && item.settings_recipe.IsBlueprint)
        {
            return InventorySortCategory.BlueprintAndSpecial;
        }

        if (name.StartsWith("Arrow_", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "NetCanister", StringComparison.OrdinalIgnoreCase))
        {
            return InventorySortCategory.Ammunition;
        }

        if (item.MaxUses > 1 ||
            (item.settings_equipment != null && item.settings_equipment.EquipType != EquipSlotType.None))
        {
            return InventorySortCategory.ToolAndWeapon;
        }

        if (item.settings_consumeable != null &&
            (item.settings_consumeable.HungerYield > 0f || item.settings_consumeable.ThirstYield > 0f) ||
            name.StartsWith("Cooked_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Raw_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Claybowl_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("ClayPlate_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("DrinkingGlass_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("HealingSalve", StringComparison.OrdinalIgnoreCase))
        {
            return InventorySortCategory.FoodAndConsumable;
        }

        if (item.settings_buildable != null &&
            (item.settings_buildable.HasBuildablePrefabs || item.settings_buildable.Placeable))
        {
            return InventorySortCategory.PlaceableAndBlock;
        }

        return InventorySortCategory.Resource;
    }

    private static GameObject? TryFindVanillaChestSortButtonPrefab(
        out Vector2? anchoredPos,
        out Vector2? anchorMin,
        out Vector2? anchorMax,
        out Vector2? pivot)
    {
        anchoredPos = null;
        anchorMin = null;
        anchorMax = null;
        pivot = null;

        try
        {
            // 1) Sahnede zaten olusmus bir sandik varsa oradan oku
            if (StorageManager.allStorages != null)
            {
                for (int i = 0; i < StorageManager.allStorages.Count; i++)
                {
                    Storage_Small st = StorageManager.allStorages[i];
                    Inventory? inv = st != null ? st.GetInventoryReference() : null;
                    GameObject? btn = inv != null ? SortButtonRef(inv) : null;
                    if (btn != null)
                    {
                        CaptureRectMetrics(btn, out anchoredPos, out anchorMin, out anchorMax, out pivot);
                        return btn;
                    }
                }
            }

            // 2) ItemManager uzerinden sandik blok prefab'inin inventoryPrefab'indaki sortButton'u al
            for (int i = 0; i < CandidateStorageItems.Length; i++)
            {
                Item_Base? storageItem = ItemManager.GetItemByName(CandidateStorageItems[i]);
                if (storageItem == null || storageItem.settings_buildable == null)
                {
                    continue;
                }

                Block? blockPrefab = storageItem.settings_buildable.GetBlockPrefab(DPS.Default);
                if (blockPrefab is Storage_Small storagePrefab && storagePrefab.inventoryPrefab != null)
                {
                    GameObject? btn = SortButtonRef(storagePrefab.inventoryPrefab);
                    if (btn != null)
                    {
                        CaptureRectMetrics(btn, out anchoredPos, out anchorMin, out anchorMax, out pivot);
                        return btn;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Vanilla sandik sortButton prefab aramasi: {ex.Message}");
        }

        return null;
    }

    private static void CaptureRectMetrics(
        GameObject btn,
        out Vector2? anchoredPos,
        out Vector2? anchorMin,
        out Vector2? anchorMax,
        out Vector2? pivot)
    {
        RectTransform? rt = btn.GetComponent<RectTransform>();
        if (rt != null)
        {
            anchoredPos = rt.anchoredPosition;
            anchorMin = rt.anchorMin;
            anchorMax = rt.anchorMax;
            pivot = rt.pivot;
        }
        else
        {
            anchoredPos = null;
            anchorMin = null;
            anchorMax = null;
            pivot = null;
        }
    }

    private static GameObject BuildFallbackVanillaStyledSortButton(PlayerInventory playerInventory)
    {
        var go = new GameObject("RaftSimplified_PlayerSortButton");
        go.transform.SetParent(playerInventory.transform, false);
        var rt = go.AddComponent<RectTransform>();
        PositionButtonOnTopRightFrame(rt, playerInventory);
        rt.sizeDelta = new Vector2(82f, 28f);

        var img = go.AddComponent<Image>();
        Sprite? slotSprite = NormalSpriteRef(playerInventory);
        if (slotSprite != null)
        {
            img.sprite = slotSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.88f, 0.78f, 0.62f, 0.96f);
        }
        else
        {
            img.color = new Color(0.24f, 0.18f, 0.12f, 0.95f);
        }

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.60f, 0.38f, 0.75f);
        outline.effectDistance = new Vector2(1f, -1f);

        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var txtRt = txtGo.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        var txt = txtGo.AddComponent<Text>();
        txt.font = playerInventory.itemNameText != null
            ? playerInventory.itemNameText.font
            : Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.text = "SIRALA";
        txt.fontSize = 13;
        txt.fontStyle = FontStyle.Bold;
        txt.color = new Color(0.96f, 0.92f, 0.82f, 1f);
        txt.alignment = TextAnchor.MiddleCenter;

        var shadow = txtGo.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1f, -1f);

        return go;
    }

    private static void PositionButtonOnTopRightFrame(RectTransform rt, PlayerInventory playerInventory)
    {
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(
            -6f + Plugin.Settings.SortButtonOffsetX.Value,
            6f + Plugin.Settings.SortButtonOffsetY.Value);
    }
}
