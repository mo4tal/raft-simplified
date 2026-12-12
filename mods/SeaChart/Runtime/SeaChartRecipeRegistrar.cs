using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// Oyunun yerleşik <c>Compass</c> öğesini şablon alarak sıfır null alt bileşen garantisiyle
/// Araştırma Masası ve Üretim Menüsüne (Navigation) "Denizci Parşömen Haritası" tarifini ekler.
/// <para>
/// Gereken 4 Araştırma Masası Bingo malzemesi:
/// 2x Asma Yapışkanı (<c>VineGoo</c>) + 1x Bakır Külçe (<c>CopperIngot</c>) + 2x Tüy (<c>Feather</c>) + 4x İp (<c>Rope</c>).
/// Böylece oyunun en başında değil, eritme/bakır evresine geçerken keşfedilip üretilir.
/// </para>
/// </summary>
internal static class SeaChartRecipeRegistrar
{
    public const int SeaChartItemIndex = 24701;
    public const string SeaChartUniqueName = "SeaChart_Parchment";

    private static Item_Base? _registeredItem;
    private static Sprite? _itemIconSprite;

    public static Item_Base? RegisteredItem => _registeredItem;

    public static void EnsureRegisteredInAllAvailableItems(List<Item_Base>? allAvailableItems)
    {
        if (allAvailableItems == null || allAvailableItems.Count == 0)
        {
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
            if (it == null) continue;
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

        // UniqueName ve UniqueIndex private setter üzerinden güvenli atanır
        HarmonyLib.AccessTools.Property(typeof(Item_Base), nameof(Item_Base.UniqueName))?.SetValue(item, SeaChartUniqueName);
        HarmonyLib.AccessTools.Property(typeof(Item_Base), nameof(Item_Base.UniqueIndex))?.SetValue(item, SeaChartItemIndex);
        HarmonyLib.AccessTools.Field(typeof(Item_Base), "maxUses")?.SetValue(item, 1);

        _itemIconSprite ??= ParchmentProceduralArt.CreateSeaChartItemIconSprite();

        item.settings_Inventory = template.settings_Inventory.Clone();
        item.settings_Inventory.LocalizationTerm = "Item/SeaChart_Parchment";
        item.settings_Inventory.DisplayName = "Denizci Parşömen Haritası";
        item.settings_Inventory.Description = "Yarı-3D mini harita (F10) ve tam ekran keşif haritası (M) açar; kalıcı pinlerle pusulana yön verir.";
        item.settings_Inventory.Sprite = _itemIconSprite;

        item.settings_recipe = template.settings_recipe.Clone();
        HarmonyLib.AccessTools.Field(typeof(ItemInstance_Recipe), "craftingCategory")?.SetValue(item.settings_recipe, CraftingCategory.Navigation);
        HarmonyLib.AccessTools.Field(typeof(ItemInstance_Recipe), "subCategory")?.SetValue(item.settings_recipe, string.Empty);
        item.settings_recipe.categoryOrder = 95;
        HarmonyLib.AccessTools.Field(typeof(ItemInstance_Recipe), "amountToCraft")?.SetValue(item.settings_recipe, 1);
        HarmonyLib.AccessTools.Field(typeof(ItemInstance_Recipe), "learnedFromBeginning")?.SetValue(item.settings_recipe, false);
        HarmonyLib.AccessTools.Field(typeof(ItemInstance_Recipe), "_hiddenInResearchTable")?.SetValue(item.settings_recipe, false);
        item.settings_recipe.LearnedViaBlueprint = false;
        item.settings_recipe.Learned = SeaChartWorldStore.ActiveState.RecipeLearned;

        CostMultiple[] costs =
        {
            new CostMultiple(new[] { vineGoo }, 2),
            new CostMultiple(new[] { copperIngot }, 1),
            new CostMultiple(new[] { feather }, 2),
            new CostMultiple(new[] { rope }, 4),
        };
        item.settings_recipe.NewCost = costs;

        // Buildable / equipment kapalı: yalnızca harita üretimi için Navigation kategorisinde görünür
        if (item.settings_buildable != null)
        {
            HarmonyLib.AccessTools.Field(typeof(ItemInstance_Buildable), "placeable")?.SetValue(item.settings_buildable, false);
        }

        if (item.settings_equipment != null)
        {
            HarmonyLib.AccessTools.Field(typeof(ItemInstance_Equipment), "equipType")?.SetValue(item.settings_equipment, EquipSlotType.None);
        }

        allAvailableItems.Add(item);
        _registeredItem = item;
    }

    public static void SyncLearnedStateToMenu(bool learned)
    {
        if (_registeredItem == null)
        {
            return;
        }

        _registeredItem.settings_recipe.Learned = learned;

        try
        {
            Inventory_ResearchTable? rt = ComponentManager<Inventory_ResearchTable>.Value;
            if (rt != null)
            {
                List<ResearchMenuItem> items = rt.GetMenuItems();
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        ResearchMenuItem mi = items[i];
                        if (mi != null && mi.GetItem() != null && mi.GetItem().UniqueIndex == SeaChartItemIndex)
                        {
                            if (learned && !mi.Learned)
                            {
                                mi.LearnInstantly();
                            }

                            break;
                        }
                    }
                }
            }
        }
        catch
        {
            // Menü henüz oluşturulmamışsa sorun yok
        }
    }

    public static void ReleaseAssets()
    {
        if (_itemIconSprite != null)
        {
            Texture2D? tex = _itemIconSprite.texture;
            UnityEngine.Object.Destroy(_itemIconSprite);
            if (tex != null)
            {
                UnityEngine.Object.Destroy(tex);
            }

            _itemIconSprite = null;
        }

        if (_registeredItem != null)
        {
            UnityEngine.Object.Destroy(_registeredItem);
            _registeredItem = null;
        }
    }
}
