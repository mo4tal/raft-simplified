using System;

namespace RaftSimplified.TurkishLocalization.Core;

/// <summary>
/// Klasik <c>UnityEngine.UI.Text</c> tabanlı envanter/sandık slot miktarları, sürükleme sayaçları,
/// üretim adetleri ve maliyet oranı etiketlerinin vanilya fontunu (<c>ChineseRocks</c>/<c>calibrib</c>)
/// koruyarak dar kutularda dikey kırpılma (<c>VerticalWrapMode.Truncate</c>) nedeniyle sayıların
/// kaybolmasını önleyen sıfır-tahsisatlı (0 B) ve saf C# tipografi karar politikası.
/// </summary>
public static class LegacyTextFontPolicy
{
    private static readonly string[] SlotOrCounterHierarchyTokens =
    {
        "Slot",
        "Hotbar",
        "BingoMenuItem",
        "CostBox",
        "UI_Cost",
        "Dragging",
        "CraftAmount",
    };

    private static readonly string[] CounterNameTokens =
    {
        "Amount",
        "Count",
        "DraggingText",
        "DragText",
        "CraftAmount",
        "CostLabel",
        "CostText",
        "Quantity",
        "StackCount",
        "StackAmount",
        "SlotText",
        "SlotAmount",
    };

    private static readonly string[] DisplayOrDescriptionNameTokens =
    {
        "DisplayName",
        "ItemName",
        "RecipeLabel",
        "RecipeDescription",
        "Description",
        "NameText",
    };

    /// <summary>
    /// Boş veya yalnızca ASCII rakam ve sayısal sayaç karakterlerinden
    /// (<c>0-9</c>, boşluk, <c>+</c>, <c>-</c>, <c>x</c>, <c>X</c>, <c>/</c>, <c>%</c>, <c>.</c>, <c>,</c>, <c>:</c>, <c>(</c>, <c>)</c>)
    /// oluşan metinleri O(N) zamanda ve 0 B heap tahsisatıyla tespit eder.
    /// </summary>
    public static bool IsNumericOrCountOnlyText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        string value = text!;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if ((c >= '0' && c <= '9') || char.IsWhiteSpace(c))
            {
                continue;
            }

            switch (c)
            {
                case '+':
                case '-':
                case 'x':
                case 'X':
                case '/':
                case '%':
                case '.':
                case ',':
                case ':':
                case '(':
                case ')':
                    continue;
                default:
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Metnin klasik <c>ChineseRocks</c> / <c>calibrib</c> bitmap fontlarında eksik olan Türkçe
    /// özel gliflerden (<c>çÇğĞıİöÖşŞüÜâÂîÎûÛ</c>) en az birini içerip içermediğini O(N) ve 0 B tahsisatla denetler.
    /// </summary>
    public static bool ContainsTurkishSpecificCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        string value = text!;
        for (int i = 0; i < value.Length; i++)
        {
            switch (value[i])
            {
                case 'ç':
                case 'Ç':
                case 'ğ':
                case 'Ğ':
                case 'ı':
                case 'İ':
                case 'ö':
                case 'Ö':
                case 'ş':
                case 'Ş':
                case 'ü':
                case 'Ü':
                case 'â':
                case 'Â':
                case 'î':
                case 'Î':
                case 'û':
                case 'Û':
                    return true;
            }
        }

        return false;
    }

    public static bool IsSlotOrCounterHierarchyName(string? nameOrPath)
    {
        return ContainsAnyTokenOrdinalIgnoreCase(nameOrPath, SlotOrCounterHierarchyTokens);
    }

    public static bool IsCounterFieldOrObjectName(string? name)
    {
        return ContainsAnyTokenOrdinalIgnoreCase(name, CounterNameTokens);
    }

    public static bool IsDisplayOrDescriptionFieldOrObjectName(string? name)
    {
        return ContainsAnyTokenOrdinalIgnoreCase(name, DisplayOrDescriptionNameTokens);
    }

    /// <summary>
    /// Verilen klasik <c>UnityEngine.UI.Text</c> bileşeni için vanilya fontunun ve dikey sarma modunun
    /// korunup korunmayacağını belirler.
    /// </summary>
    public static bool ShouldPreserveOriginalSlotOrCounterFont(
        string? text,
        string? objectName = null,
        string? fieldName = null,
        string? hierarchyComponentOrPath = null,
        bool hasI2Localize = false,
        bool isSlotOrCounterComponent = false,
        bool isExplicitDisplayOrDescriptionField = false)
    {
        if (isExplicitDisplayOrDescriptionField ||
            (!isSlotOrCounterComponent &&
             !IsCounterFieldOrObjectName(fieldName) &&
             !IsCounterFieldOrObjectName(objectName) &&
             (IsDisplayOrDescriptionFieldOrObjectName(fieldName) ||
              IsDisplayOrDescriptionFieldOrObjectName(objectName))))
        {
            return false;
        }

        if (isSlotOrCounterComponent || IsCounterFieldOrObjectName(fieldName))
        {
            return true;
        }

        if ((hasI2Localize && !IsNumericOrCountOnlyText(text)) ||
            ContainsTurkishSpecificCharacters(text))
        {
            return false;
        }

        if (IsCounterFieldOrObjectName(objectName) ||
            IsSlotOrCounterHierarchyName(hierarchyComponentOrPath))
        {
            return true;
        }

        return !hasI2Localize && !string.IsNullOrWhiteSpace(text) && IsNumericOrCountOnlyText(text);
    }

    /// <summary>
    /// <c>Noto*</c> fontuna yükseltilen Türkçe/yerelleştirilmiş klasik <c>UI.Text</c> bileşenlerinde
    /// dar kutu yüksekliği nedeniyle dikey kırpılma (<c>VerticalWrapMode.Truncate</c>) riskini tespit eder.
    /// </summary>
    public static bool ShouldUseVerticalOverflow(
        bool isCurrentlyTruncated,
        bool resizeTextForBestFit,
        bool isHorizontalOverflow,
        float rectHeight,
        int fontSize,
        string? text)
    {
        if (!isCurrentlyTruncated || resizeTextForBestFit)
        {
            return false;
        }

        if (isHorizontalOverflow)
        {
            return true;
        }

        if (rectHeight <= 0f)
        {
            return false;
        }

        int effectiveFontSize = fontSize > 0 ? fontSize : 14;
        bool isSingleLine = string.IsNullOrEmpty(text) || text!.IndexOf('\n') < 0;
        float maxTightHeight = isSingleLine ? effectiveFontSize * 2.4f : effectiveFontSize * 2.0f;
        return rectHeight <= maxTightHeight;
    }

    /// <summary>
    /// Vanilla <c>BestFit</c> başlık kutuları (ör. Üretim Menüsü <c>SelectedRecipeBox.recipeLabel</c>
    /// 159x52 kutusu) <c>resizeTextMinSize = 20</c> ile Türkçe iki kelimelik adlarda 2. satıra sarıp
    /// dikeyde kırpıldığı için, yükseltilen metinlerde güvenli minimum puntoyu döndürür.
    /// </summary>
    public static int ComputeAdjustedBestFitMinSize(
        bool resizeTextForBestFit,
        int currentMinSize,
        bool isPreservedCounter)
    {
        if (!resizeTextForBestFit || isPreservedCounter || currentMinSize <= 12)
        {
            return currentMinSize;
        }

        return 12;
    }

    private static bool ContainsAnyTokenOrdinalIgnoreCase(string? candidate, string[] tokens)
    {
        if (string.IsNullOrEmpty(candidate))
        {
            return false;
        }

        string value = candidate!;
        for (int i = 0; i < tokens.Length; i++)
        {
            if (value.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }
}
