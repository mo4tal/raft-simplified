using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using I2.Loc;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// Oyunun yerleşik <c>Compass</c> öğesini şablon alarak sıfır null alt bileşen garantisiyle
/// Araştırma Masası ve Üretim Menüsüne (Navigation) "Denizci Parşömen Haritası" tarifini ekler,
/// mevcut kayıtlardaki araştırılmış malzemelerle yeşil onay kutularını (<see cref="BingoMenuItem"/>)
/// birebir senkronize tutar.
/// <para>
/// Gereken 4 Araştırma Masası Bingo malzemesi:
/// 2x Yosun Yapışkanı (<c>VineGoo</c>) + 1x Bakır Külçe (<c>CopperIngot</c>) + 2x Tüy (<c>Feather</c>) + 4x Halat (<c>Rope</c>).
/// </para>
/// </summary>
internal static class SeaChartRecipeRegistrar
{
    public const int SeaChartItemIndex = 24701;
    public const string SeaChartUniqueName = "SeaChart_Parchment";

    private static readonly AccessTools.FieldRef<object, string?> CurrentLanguageFieldRef =
        AccessTools.FieldRefAccess<string?>(typeof(LocalizationManager), "mCurrentLanguage");

    private static readonly FieldInfo? AllAvailableItemsField =
        AccessTools.Field(typeof(ItemManager), "allAvailableItems");

    private static readonly AccessTools.FieldRef<CraftingMenu, Dictionary<CraftingCategory, List<RecipeItem>>?> CraftingAllRecipesRef =
        AccessTools.FieldRefAccess<CraftingMenu, Dictionary<CraftingCategory, List<RecipeItem>>?>("allRecipes");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, List<ResearchMenuItem>?> ResearchMenuItemsRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, List<ResearchMenuItem>?>("menuItems");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, ResearchMenuItem?> ResearchMenuItemPrefabRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, ResearchMenuItem?>("menuItemPrefab");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, RectTransform?> ResearchContentRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, RectTransform?>("content");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, RectTransform?> ResearchItemContentRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, RectTransform?>("researchItemContent");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, float> ResearchMenuItemHeightRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, float>("menuItemHeight");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, AvaialableResearchItem?> AvailableItemPrefabRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, AvaialableResearchItem?>("availableItemPrefab");

    private static readonly AccessTools.FieldRef<Inventory_ResearchTable, Dictionary<Item_Base, AvaialableResearchItem>?> AvailableResearchItemsRef =
        AccessTools.FieldRefAccess<Inventory_ResearchTable, Dictionary<Item_Base, AvaialableResearchItem>?>("availableResearchItems");

    private static readonly AccessTools.FieldRef<ResearchMenuItem, CraftingMenu?> RowCraftingMenuRef =
        AccessTools.FieldRefAccess<ResearchMenuItem, CraftingMenu?>("craftingMenu");

    private static readonly AccessTools.FieldRef<ResearchMenuItem, List<BingoMenuItem>?> RowBingoItemsRef =
        AccessTools.FieldRefAccess<ResearchMenuItem, List<BingoMenuItem>?>("bingoMenuItems");

    private static Item_Base? _registeredItem;
    private static Sprite? _itemIconSprite;
    private static string? _lastLocalizedLang;
    private static bool _isSyncingMenus;

    public static Item_Base? RegisteredItem => _registeredItem;

    public static void EnsureRegisteredInAllAvailableItems(List<Item_Base>? allAvailableItems)
    {
        if (allAvailableItems == null || allAvailableItems.Count == 0)
        {
            return;
        }

        // O(1) hızlı yol: öğe zaten listenin sonunda kayıtlıysa tüm ~250 öğeyi tekrar tarama
        if (_registeredItem != null &&
            allAvailableItems[allAvailableItems.Count - 1] == _registeredItem)
        {
            ApplyLocalizedItemTextIfLanguageChanged(_registeredItem);
            if (SeaChartWorldStore.IsLoadedForCurrentWorld && SeaChartWorldStore.ActiveState.RecipeLearned)
            {
                _registeredItem.settings_recipe.Learned = true;
            }

            return;
        }

        for (int i = 0; i < allAvailableItems.Count; i++)
        {
            Item_Base existing = allAvailableItems[i];
            if (existing != null &&
                (existing.UniqueIndex == SeaChartItemIndex ||
                 string.Equals(existing.UniqueName, SeaChartUniqueName, StringComparison.Ordinal)))
            {
                _registeredItem = existing;
                ApplyLocalizedItemTextIfLanguageChanged(existing);
                if (SeaChartWorldStore.IsLoadedForCurrentWorld && SeaChartWorldStore.ActiveState.RecipeLearned)
                {
                    existing.settings_recipe.Learned = true;
                }

                return;
            }
        }

        Item_Base? template = null;
        Item_Base? vineGoo = null;
        Item_Base? copperIngot = null;
        Item_Base? feather = null;
        Item_Base? rope = null;

        for (int i = 0; i < allAvailableItems.Count; i++)
        {
            Item_Base it = allAvailableItems[i];
            if (it == null)
            {
                continue;
            }

            switch (it.UniqueName)
            {
                case "Compass": template = it; break;
                case "VineGoo": vineGoo = it; break;
                case "CopperIngot": copperIngot = it; break;
                case "Feather": feather = it; break;
                case "Rope": rope = it; break;
            }
        }

        template ??= allAvailableItems[0];
        if (template == null || vineGoo == null || copperIngot == null || feather == null || rope == null)
        {
            return;
        }

        Item_Base item = UnityEngine.Object.Instantiate(template);
        item.name = SeaChartUniqueName;
        item.hideFlags |= HideFlags.HideAndDontSave;

        AccessTools.Property(typeof(Item_Base), nameof(Item_Base.UniqueName))?.SetValue(item, SeaChartUniqueName);
        AccessTools.Property(typeof(Item_Base), nameof(Item_Base.UniqueIndex))?.SetValue(item, SeaChartItemIndex);
        AccessTools.Field(typeof(Item_Base), "maxUses")?.SetValue(item, 1);

        _itemIconSprite ??= ParchmentProceduralArt.CreateSeaChartItemIconSprite();

        item.settings_Inventory = template.settings_Inventory.Clone();
        item.settings_Inventory.LocalizationTerm = "Item/SeaChart_Parchment";
        AccessTools.Field(typeof(ItemInstance_Inventory), "stackSize")?.SetValue(item.settings_Inventory, 1);
        ApplyLocalizedItemText(item);
        item.settings_Inventory.Sprite = _itemIconSprite;

        item.settings_recipe = template.settings_recipe.Clone();
        AccessTools.Field(typeof(ItemInstance_Recipe), "craftingCategory")?.SetValue(item.settings_recipe, CraftingCategory.Navigation);
        AccessTools.Field(typeof(ItemInstance_Recipe), "subCategory")?.SetValue(item.settings_recipe, string.Empty);
        AccessTools.Field(typeof(ItemInstance_Recipe), "subCatergoryOrder")?.SetValue(item.settings_recipe, 0);
        item.settings_recipe.categoryOrder = 95;
        AccessTools.Field(typeof(ItemInstance_Recipe), "amountToCraft")?.SetValue(item.settings_recipe, 1);
        AccessTools.Field(typeof(ItemInstance_Recipe), "learnedFromBeginning")?.SetValue(item.settings_recipe, false);
        AccessTools.Field(typeof(ItemInstance_Recipe), "_hiddenInResearchTable")?.SetValue(item.settings_recipe, false);
        AccessTools.Field(typeof(ItemInstance_Recipe), "blueprintItem")?.SetValue(item.settings_recipe, null);
        AccessTools.Field(typeof(ItemInstance_Recipe), "extraBlueprintItems")?.SetValue(item.settings_recipe, Array.Empty<Item_Base>());
        AccessTools.Field(typeof(ItemInstance_Recipe), "skins")?.SetValue(item.settings_recipe, Array.Empty<Item_Base>());
        item.settings_recipe.baseSkinItem = null;
        item.settings_recipe.selectedSkin = null;
        item.settings_recipe.LearnedViaBlueprint = false;
        item.settings_recipe.Learned = SeaChartWorldStore.IsLoadedForCurrentWorld && SeaChartWorldStore.ActiveState.RecipeLearned;

        CostMultiple[] costs =
        {
            new CostMultiple(new[] { vineGoo }, 2),
            new CostMultiple(new[] { copperIngot }, 1),
            new CostMultiple(new[] { feather }, 2),
            new CostMultiple(new[] { rope }, 4),
        };
        item.settings_recipe.NewCost = costs;

        if (item.settings_buildable != null)
        {
            AccessTools.Field(typeof(ItemInstance_Buildable), "placeable")?.SetValue(item.settings_buildable, false);
            AccessTools.Field(typeof(ItemInstance_Buildable), "blockPrefabs")?.SetValue(item.settings_buildable, Array.Empty<Block>());
        }

        if (item.settings_equipment != null)
        {
            AccessTools.Field(typeof(ItemInstance_Equipment), "slotType")?.SetValue(item.settings_equipment, EquipSlotType.None);
        }

        allAvailableItems.Add(item);
        _registeredItem = item;
    }

    public static void EnsureRegisteredFromManagerIfReady()
    {
        if (!ItemManager.ItemsLoaded)
        {
            return;
        }

        if (AllAvailableItemsField?.GetValue(null) is List<Item_Base> all && all.Count > 0)
        {
            EnsureRegisteredInAllAvailableItems(all);
        }
    }

    public static void EnsureResearchTableAndCraftingMenuSynced(
        Inventory_ResearchTable? rt = null,
        CraftingMenu? preferredCraftingMenu = null)
    {
        if (_isSyncingMenus)
        {
            return;
        }

        _isSyncingMenus = true;
        try
        {
            EnsureRegisteredFromManagerIfReady();
            Item_Base? seaChartItem = _registeredItem;
            if (seaChartItem == null)
            {
                return;
            }

            ApplyLocalizedItemText(seaChartItem);

            bool learnedInWorld = (SeaChartWorldStore.IsLoadedForCurrentWorld && SeaChartWorldStore.ActiveState.RecipeLearned) ||
                                  IsCreativeAutoLearned();
            if (learnedInWorld)
            {
                seaChartItem.settings_recipe.Learned = true;
            }

            // 1) CraftingMenu (Desktop + Console/Gamepad) Navigation sekmesine idempotent ekle
            SyncCraftingMenuInstance(preferredCraftingMenu, seaChartItem);
            SyncCraftingMenuInstance(ComponentManager<CraftingMenu>.Value, seaChartItem);
            SyncCraftingMenuInstance(ComponentManager<CraftingMenu>.ValueConsole, seaChartItem);

            // 2) Inventory_ResearchTable senkronizasyonu
            Inventory_ResearchTable? table = rt ?? ComponentManager<Inventory_ResearchTable>.Value ?? FindSceneResearchTable();
            if (table == null)
            {
                return;
            }

            List<ResearchMenuItem>? menuItems = ResearchMenuItemsRef(table);
            if (menuItems == null || menuItems.Count == 0)
            {
                // CreateMenuItems henüz çalışmadıysa onun Postfix'i satırı yaratacaktır.
                return;
            }

            bool changed = false;
            ResearchMenuItem? seaChartRow = FindSeaChartRow(menuItems);
            if (seaChartRow == null)
            {
                ResearchMenuItem? prefab = ResearchMenuItemPrefabRef(table);
                RectTransform? content = ResearchContentRef(table);
                if (prefab == null || content == null)
                {
                    return;
                }

                CraftingMenu? cmForRow = preferredCraftingMenu ??
                                         ComponentManager<CraftingMenu>.Value ??
                                         ComponentManager<CraftingMenu>.ValueConsole ??
                                         FindSceneCraftingMenu();

                seaChartRow = UnityEngine.Object.Instantiate(prefab, content);
                RectTransform? viewport = content.transform.parent != null
                    ? content.transform.parent.GetComponent<RectTransform>()
                    : null;
                if (viewport != null)
                {
                    seaChartRow.SetupViewport(viewport);
                }

                RectTransform? rowRt = seaChartRow.GetComponent<RectTransform>();
                if (rowRt != null)
                {
                    float rowH = ResearchMenuItemHeightRef(table);
                    rowRt.sizeDelta = new Vector2(rowRt.sizeDelta.x, rowH > 1f ? rowH : 60f);
                }

                seaChartRow.transform.position = Vector3.zero;
                seaChartRow.Initialize(cmForRow, table);
                seaChartRow.SetItem(seaChartItem);
                seaChartRow.SetBackgroundAlpha(((menuItems.Count + 1) % 2 == 0) ? 125f : 50f);
                seaChartRow.OnLearnedRecipeEvent += table.SortMenuItems;
                menuItems.Add(seaChartRow);
                changed = true;
            }

            if (!seaChartRow.gameObject.activeSelf)
            {
                seaChartRow.gameObject.SetActive(true);
                changed = true;
            }

            if (RowCraftingMenuRef(seaChartRow) == null)
            {
                RowCraftingMenuRef(seaChartRow) = preferredCraftingMenu ??
                                                  ComponentManager<CraftingMenu>.Value ??
                                                  ComponentManager<CraftingMenu>.ValueConsole ??
                                                  FindSceneCraftingMenu();
            }

            // Eksik araştırma malzemesi kartlarını (availableResearchItems) ekle ve mevcut durumunu eşle
            EnsureAvailableResearchCards(table, seaChartItem);

            // Mevcut kayıtta araştırılmış tüm malzemeleri (VineGoo, CopperIngot, Feather, Rope) yeşil tikle
            List<Item_Base>? researchedItems = table.GetResearchedItems();
            if (researchedItems != null && researchedItems.Count > 0)
            {
                List<BingoMenuItem>? bingoList = RowBingoItemsRef(seaChartRow);
                int beforeTicked = CountTickedBingo(bingoList);

                for (int i = 0; i < researchedItems.Count; i++)
                {
                    Item_Base resItem = researchedItems[i];
                    if (resItem == null)
                    {
                        continue;
                    }

                    seaChartRow.Research(resItem);

                    if (bingoList != null)
                    {
                        for (int b = 0; b < bingoList.Count; b++)
                        {
                            BingoMenuItem? bmi = bingoList[b];
                            if (bmi != null && !bmi.BingoState && bmi.BingoItem != null &&
                                bmi.BingoItem.UniqueIndex == resItem.UniqueIndex)
                            {
                                seaChartRow.Research(bmi.BingoItem);
                            }
                        }
                    }
                }

                if (CountTickedBingo(bingoList) != beforeTicked)
                {
                    changed = true;
                }
            }

            if ((learnedInWorld || seaChartItem.settings_recipe.Learned) && !seaChartRow.Learned)
            {
                seaChartRow.LearnInstantly();
                changed = true;
            }
            else if (seaChartRow.Learned && !seaChartItem.settings_recipe.Learned)
            {
                seaChartItem.settings_recipe.Learned = true;
            }

            if (changed)
            {
                table.SortMenuItems();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart Araştırma Masası senkronizasyon uyarısı: {ex.Message}");
        }
        finally
        {
            _isSyncingMenus = false;
        }
    }

    public static void SyncLearnedStateToMenu(bool learned)
    {
        if (_registeredItem == null)
        {
            EnsureRegisteredFromManagerIfReady();
        }

        if (_registeredItem == null)
        {
            return;
        }

        if (learned)
        {
            _registeredItem.settings_recipe.Learned = true;
        }

        EnsureResearchTableAndCraftingMenuSynced();
    }

    private static void SyncCraftingMenuInstance(CraftingMenu? cm, Item_Base seaChartItem)
    {
        if (cm == null)
        {
            return;
        }

        Dictionary<CraftingCategory, List<RecipeItem>>? allRecipes = CraftingAllRecipesRef(cm);
        if (allRecipes == null || allRecipes.Count == 0)
        {
            return;
        }

        if (!allRecipes.TryGetValue(CraftingCategory.Navigation, out List<RecipeItem>? navList) || navList == null)
        {
            navList = new List<RecipeItem>();
            allRecipes[CraftingCategory.Navigation] = navList;
        }

        for (int i = 0; i < navList.Count; i++)
        {
            RecipeItem? entry = navList[i];
            if (entry?.recipes == null)
            {
                continue;
            }

            for (int r = 0; r < entry.recipes.Count; r++)
            {
                Item_Base? existing = entry.recipes[r];
                if (existing != null && existing.UniqueIndex == SeaChartItemIndex)
                {
                    return;
                }
            }
        }

        navList.Add(new RecipeItem(string.Empty, seaChartItem));
    }

    private static void EnsureAvailableResearchCards(Inventory_ResearchTable table, Item_Base seaChartItem)
    {
        AvaialableResearchItem? prefab = AvailableItemPrefabRef(table);
        RectTransform? content = ResearchItemContentRef(table);
        Dictionary<Item_Base, AvaialableResearchItem>? map = AvailableResearchItemsRef(table);
        CostMultiple[]? costs = seaChartItem.settings_recipe?.NewCost;
        if (prefab == null || content == null || map == null || costs == null)
        {
            return;
        }

        for (int i = 0; i < costs.Length; i++)
        {
            Item_Base[]? ingItems = costs[i]?.items;
            if (ingItems == null)
            {
                continue;
            }

            for (int k = 0; k < ingItems.Length; k++)
            {
                Item_Base? ing = ingItems[k];
                if (ing == null || map.ContainsKey(ing))
                {
                    continue;
                }

                AvaialableResearchItem card = UnityEngine.Object.Instantiate(prefab, content);
                card.SetItem(ing);
                card.transform.position = Vector3.zero;
                card.SetResearchedState(table.HasBeenResearched(ing));
                map.Add(ing, card);
            }
        }
    }

    private static ResearchMenuItem? FindSeaChartRow(List<ResearchMenuItem> menuItems)
    {
        for (int i = 0; i < menuItems.Count; i++)
        {
            ResearchMenuItem mi = menuItems[i];
            if (mi != null && mi.GetItem() != null && mi.GetItem().UniqueIndex == SeaChartItemIndex)
            {
                return mi;
            }
        }

        return null;
    }

    private static int CountTickedBingo(List<BingoMenuItem>? bingoList)
    {
        if (bingoList == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < bingoList.Count; i++)
        {
            if (bingoList[i] != null && bingoList[i].BingoState)
            {
                count++;
            }
        }

        return count;
    }

    private static Inventory_ResearchTable? FindSceneResearchTable()
    {
        Inventory_ResearchTable[] loaded = Resources.FindObjectsOfTypeAll<Inventory_ResearchTable>();
        for (int i = 0; i < loaded.Length; i++)
        {
            Inventory_ResearchTable rt = loaded[i];
            if (rt != null && rt.gameObject.scene.IsValid())
            {
                return rt;
            }
        }

        return null;
    }

    private static CraftingMenu? FindSceneCraftingMenu()
    {
        CraftingMenu[] loaded = Resources.FindObjectsOfTypeAll<CraftingMenu>();
        for (int i = 0; i < loaded.Length; i++)
        {
            CraftingMenu cm = loaded[i];
            if (cm != null && !cm.isConsole && cm.gameObject.scene.IsValid())
            {
                return cm;
            }
        }

        for (int i = 0; i < loaded.Length; i++)
        {
            CraftingMenu cm = loaded[i];
            if (cm != null && cm.gameObject.scene.IsValid())
            {
                return cm;
            }
        }

        return null;
    }

    private static bool IsCreativeAutoLearned()
    {
        try
        {
            return GameModeValueManager.GetCurrentGameModeValue().playerSpecificVariables.learnAllRecipiesAtStart;
        }
        catch
        {
            return false;
        }
    }

    private static void ApplyLocalizedItemTextIfLanguageChanged(Item_Base item)
    {
        string? rawLang = null;
        try
        {
            rawLang = CurrentLanguageFieldRef(null!);
        }
        catch
        {
            rawLang = null;
        }

        if (_lastLocalizedLang != null && string.Equals(_lastLocalizedLang, rawLang ?? string.Empty, StringComparison.Ordinal))
        {
            return;
        }

        ApplyLocalizedItemText(item);
    }

    private static void ApplyLocalizedItemText(Item_Base item)
    {
        string defaultName = "Sea Chart Parchment";
        string defaultDesc = "Unlocks the Semi-3D HUD Minimap (F10) and Interactive World Sea Chart (M) with persistent compass pins.";

        string? rawLang = null;
        try
        {
            rawLang = CurrentLanguageFieldRef(null!);
            _lastLocalizedLang = rawLang ?? string.Empty;
            if (LocalizationManager.Sources != null &&
                LocalizationManager.Sources.Count > 0 &&
                !string.IsNullOrEmpty(rawLang))
            {
                string? term = LocalizationManager.GetTranslation("Item/SeaChart_Parchment");
                if (!string.IsNullOrEmpty(term))
                {
                    int at = term.IndexOf('@');
                    if (at >= 0)
                    {
                        item.settings_Inventory.DisplayName = term.Substring(0, at);
                        item.settings_Inventory.Description = term.Substring(at + 1);
                        return;
                    }

                    item.settings_Inventory.DisplayName = term;
                    item.settings_Inventory.Description = defaultDesc;
                    return;
                }
            }
        }
        catch
        {
            // Güvenli varsayılana düş
        }

        bool isTurkish = string.Equals(rawLang, "Turkish", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(rawLang, "Türkçe", StringComparison.OrdinalIgnoreCase);
        if (isTurkish)
        {
            item.settings_Inventory.DisplayName = "Denizci Parşömen Haritası";
            item.settings_Inventory.Description = "Yarı-3D mini harita (F10) ve tam ekran keşif haritası (M) açar; kalıcı pinlerle pusulana yön verir.";
        }
        else
        {
            item.settings_Inventory.DisplayName = defaultName;
            item.settings_Inventory.Description = defaultDesc;
        }
    }

    public static void ReleaseAssets()
    {
        // _itemIconSprite dokusu ParchmentProceduralArt.ReleaseAll() içinde serbest bırakılır; burada çift Destroy önlenir.
        _itemIconSprite = null;
        _lastLocalizedLang = null;

        if (_registeredItem != null)
        {
            UnityEngine.Object.Destroy(_registeredItem);
            _registeredItem = null;
        }
    }
}
