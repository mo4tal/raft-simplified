using RaftSimplified.TurkishLocalization.Core;
using Xunit;

namespace TurkishLocalization.Tests;

public class LegacyTextFontPolicyTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("\t\n ", true)]
    [InlineData("0", true)]
    [InlineData("5", true)]
    [InlineData("64", true)]
    [InlineData("999", true)]
    [InlineData("+12", true)]
    [InlineData("-4", true)]
    [InlineData("x4", true)]
    [InlineData("X10", true)]
    [InlineData("3/10", true)]
    [InlineData("100%", true)]
    [InlineData("12.5", true)]
    [InlineData("1,250", true)]
    [InlineData("02:45", true)]
    [InlineData("(12)", true)]
    [InlineData("x 4 / 20 (+5%)", true)]
    [InlineData("Kalas", false)]
    [InlineData("5 Kalas", false)]
    [InlineData("x4 Ok", false)]
    [InlineData("Çivi", false)]
    [InlineData("T2     ", false)]
    [InlineData("Aşama 2", false)]
    [InlineData("Yeni Dünya", false)]
    [InlineData("Lv. 2", false)]
    public void IsNumericOrCountOnlyText_ClassifiesCountAndNonCountStringsAccurately(string? text, bool expected)
    {
        Assert.Equal(expected, LegacyTextFontPolicy.IsNumericOrCountOnlyText(text));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Plank 12/20", false)]
    [InlineData("New World", false)]
    [InlineData("Çivi", true)]
    [InlineData("çekiç", true)]
    [InlineData("Yağmur", true)]
    [InlineData("DAĞ", true)]
    [InlineData("Işık", true)]
    [InlineData("İp", true)]
    [InlineData("Köpük", true)]
    [InlineData("Ölçü", true)]
    [InlineData("Şişe", true)]
    [InlineData("EŞYA", true)]
    [InlineData("Yün", true)]
    [InlineData("ÜRÜN", true)]
    [InlineData("âlem", true)]
    [InlineData("ÂLEM", true)]
    [InlineData("îman", true)]
    [InlineData("ÎMAN", true)]
    [InlineData("sükût", true)]
    [InlineData("SÜKÛT", true)]
    public void ContainsTurkishSpecificCharacters_DetectsAllTurkishDiacritics(string? text, bool expected)
    {
        Assert.Equal(expected, LegacyTextFontPolicy.ContainsTurkishSpecificCharacters(text));
    }

    [Theory]
    [InlineData("Slot", "5")]
    [InlineData("Slot", "")]
    [InlineData("Slot", "New Text")]
    [InlineData("Slot_Equip", "")]
    [InlineData("Hotbar", "1")]
    [InlineData("BingoMenuItem", "")]
    [InlineData("ItemCostBox", "3/10")]
    [InlineData("BuildingUI_CostBox", "0/4")]
    [InlineData("UI_Cost", "x2")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenSlotOrCounterHierarchyWithoutLocalize_ReturnsTrue(
        string hierarchyName,
        string text)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: "Text",
            fieldName: null,
            hierarchyComponentOrPath: hierarchyName,
            hasI2Localize: false);

        Assert.True(preserve);
    }

    [Theory]
    [InlineData("textComponent", "Slot", "5")]
    [InlineData("draggingText", null, "12")]
    [InlineData("draggingText", null, "New Text")]
    [InlineData("craftAmountText", "SelectedRecipeBox", "x4")]
    [InlineData("costLabel", "ItemCostBox", "3/10")]
    [InlineData("label", "BuildingUI_CostBox", "2/8")]
    [InlineData("amount", "UI_Cost", "x5")]
    [InlineData("amountTextComponent", "InventoryPickupMenuItem", "+5")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenExplicitCounterComponent_AlwaysReturnsTrue(
        string fieldName,
        string? hierarchyName,
        string text)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: "Text",
            fieldName: fieldName,
            hierarchyComponentOrPath: hierarchyName,
            hasI2Localize: false,
            isSlotOrCounterComponent: true);

        Assert.True(preserve);
    }

    [Theory]
    [InlineData("AmountText", "10")]
    [InlineData("ItemCount", "25")]
    [InlineData("DraggingText", "")]
    [InlineData("CraftAmountText", "x2")]
    [InlineData("CostLabel", "4/8")]
    [InlineData("StackCount", "99")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenCounterObjectName_ReturnsTrue(
        string objectName,
        string text)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: objectName,
            hasI2Localize: false);

        Assert.True(preserve);
    }

    [Theory]
    [InlineData("5")]
    [InlineData("+15")]
    [InlineData("x4")]
    [InlineData("12/20")]
    [InlineData("75%")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenNoI2LocalizeAndNumericOnly_ReturnsTrue(string text)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: "Text",
            hasI2Localize: false);

        Assert.True(preserve);
    }

    [Theory]
    [InlineData(null, "Text")]
    [InlineData("", "Text")]
    [InlineData("   ", "Text")]
    [InlineData("\t\n ", "InputText")]
    [InlineData("", "Placeholder")]
    [InlineData(null, "Label")]
    [InlineData("", "SubtitleText")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenOrdinaryEmptyOrWhitespaceText_ReturnsFalse(
        string? text,
        string objectName)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: objectName,
            hasI2Localize: false);

        Assert.False(preserve);
    }

    [Theory]
    [InlineData(null, "Text", null, null, true)]
    [InlineData("", "Text", null, null, true)]
    [InlineData(null, "AmountText", null, null, false)]
    [InlineData("", "DraggingText", null, null, false)]
    [InlineData("", "CraftAmountText", null, null, false)]
    [InlineData(null, "Text", "costLabel", null, false)]
    [InlineData("", "Text", null, "Slot", false)]
    [InlineData(null, "Text", null, "Hotbar", false)]
    [InlineData("", "Text", null, "ItemCostBox", false)]
    [InlineData("", "Text", null, "UI_Cost", false)]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenEmptyOrNullInRealSlotOrCounter_ReturnsTrue(
        string? text,
        string objectName,
        string? fieldName,
        string? hierarchyName,
        bool isSlotOrCounterComponent)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: objectName,
            fieldName: fieldName,
            hierarchyComponentOrPath: hierarchyName,
            hasI2Localize: false,
            isSlotOrCounterComponent: isSlotOrCounterComponent);

        Assert.True(preserve);
    }

    [Fact]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenDropdownOrToggleGenericLabel_DoesNotMisclassifyAsCounter()
    {
        // Unity Dropdown / Toggle bilesenlerinin varsayilan cocuk adi "Label" oldugundan
        // gercek dil secici veya ayar etiketleri yanlislikla sayici sanilmamalidir.
        Assert.False(LegacyTextFontPolicy.IsCounterFieldOrObjectName("Label"));

        bool preserveTurkishDropdown = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: "Türkçe",
            objectName: "Label",
            hasI2Localize: false);
        Assert.False(preserveTurkishDropdown);

        bool preserveLocalizedLabel = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: "New World",
            objectName: "Label",
            hasI2Localize: true);
        Assert.False(preserveLocalizedLabel);
    }

    [Theory]
    [InlineData("displayName", "DisplayName", "ItemCostBox", "Çivi")]
    [InlineData("displayName", "DisplayName", "BuildingUI_CostBox", "")]
    [InlineData("recipeLabel", "Title", "SelectedRecipeBox", "Metal Ok")]
    [InlineData("recipeDescription", "Description", "SelectedRecipeBox", "Köpekbalığına karşı etkilidir.")]
    [InlineData("nameText", "NameText", "InventoryPickupMenuItem", "")]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenExplicitDisplayOrDescriptionField_ReturnsFalse(
        string fieldName,
        string objectName,
        string hierarchyName,
        string text)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: objectName,
            fieldName: fieldName,
            hierarchyComponentOrPath: hierarchyName,
            hasI2Localize: false,
            isSlotOrCounterComponent: false,
            isExplicitDisplayOrDescriptionField: true);

        Assert.False(preserve);
    }

    [Theory]
    [InlineData("Taşı", "Hotbar", true)]
    [InlineData("Move", "Hotbar", true)]
    [InlineData("Çivi", "BuildingUI_CostBox", false)]
    [InlineData("Plastik Şişe", "ItemCostBox", false)]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenLocalizedOrTurkishContainerLabel_AllowsFontUpgrade(
        string text,
        string hierarchyName,
        bool hasI2Localize)
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: text,
            objectName: "Text",
            fieldName: null,
            hierarchyComponentOrPath: hierarchyName,
            hasI2Localize: hasI2Localize);

        Assert.False(preserve);
    }

    [Fact]
    public void ShouldPreserveOriginalSlotOrCounterFont_WhenI2LocalizePresentEvenWithPlaceholderDigits_ReturnsFalse()
    {
        bool preserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            text: "99",
            objectName: "Text",
            hasI2Localize: true);

        Assert.False(preserve);
    }

    [Theory]
    [InlineData(true, false, false, 28f, 20, "Yeni Dünya", true)]
    [InlineData(true, false, false, 40f, 24, "Ayarlar", true)]
    [InlineData(true, false, true, 120f, 18, "Tek Satır Taşan Başlık", true)]
    [InlineData(true, false, false, 220f, 16, "Satır 1\nSatır 2\nSatır 3", false)]
    [InlineData(true, false, false, 0f, 18, "Bilinmeyen Yükseklik", false)]
    [InlineData(true, true, false, 28f, 20, "BestFit Etkin", false)]
    [InlineData(false, false, false, 28f, 20, "Zaten Overflow", false)]
    public void ShouldUseVerticalOverflow_OnlyExpandsTightOrHorizontalOverflowLocalizedTexts(
        bool isCurrentlyTruncated,
        bool resizeTextForBestFit,
        bool isHorizontalOverflow,
        float rectHeight,
        int fontSize,
        string? text,
        bool expected)
    {
        bool actual = LegacyTextFontPolicy.ShouldUseVerticalOverflow(
            isCurrentlyTruncated,
            resizeTextForBestFit,
            isHorizontalOverflow,
            rectHeight,
            fontSize,
            text);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(true, 20, false, 12)]
    [InlineData(true, 10, false, 10)]
    [InlineData(false, 20, false, 20)]
    [InlineData(true, 20, true, 20)]
    public void ComputeAdjustedBestFitMinSize_LowersMinSizeOnlyForUpgradedNonCounterBestFitTitles(
        bool resizeTextForBestFit,
        int currentMinSize,
        bool isPreservedCounter,
        int expected)
    {
        int actual = LegacyTextFontPolicy.ComputeAdjustedBestFitMinSize(
            resizeTextForBestFit,
            currentMinSize,
            isPreservedCounter);

        Assert.Equal(expected, actual);
    }
}
