using System;

namespace RaftSimplified.RaftQoL.Core;

/// <summary>
/// Vanilla sandıktan klonlanan Sırala (Sort) butonunun grafik raycast ve alt bileşen temizlik kuralları.
/// Vanilla <c>Sort button</c> prefab'ında <c>Button.targetGraphic</c> alt <c>highlight</c> nesnesindeki
/// <c>Image</c>'a işaret eder; bu alt nesnede <c>raycastTarget = true</c> yapılması tıklamayı alt
/// <c>ButtonSound</c> (<c>IPointerDownHandler</c>) üzerinde yakalayıp üst <c>Button.onClick</c>'i engeller.
/// </summary>
public static class SortButtonHierarchyPolicy
{
    /// <summary>
    /// Yalnızca butonun kök nesnesindeki grafiğin raycast almasına izin verir.
    /// Alt nesneler <c>Button.targetGraphic</c> olsa bile <c>raycastTarget</c> kapalı tutulur
    /// (<c>Selectable.DoStateTransition</c> renklendirmesi <c>raycastTarget == false</c> iken de çalışır).
    /// </summary>
    public static bool ShouldEnableGraphicRaycastTarget(bool isButtonRootObject, bool isButtonTargetGraphic)
    {
        _ = isButtonTargetGraphic;
        return isButtonRootObject;
    }

    /// <summary>
    /// Butonun kök nesnesi dışındaki alt nesnelerde tıklama veya işaretçi olaylarını kesebilecek bileşenleri belirler.
    /// </summary>
    public static bool ShouldStripChildPointerInterceptor(bool isButtonRootObject, string? componentTypeName)
    {
        if (isButtonRootObject || string.IsNullOrWhiteSpace(componentTypeName))
        {
            return false;
        }

        ReadOnlySpan<char> span = componentTypeName.AsSpan().Trim();
        int lastDot = span.LastIndexOf('.');
        int lastPlus = span.LastIndexOf('+');
        int sep = Math.Max(lastDot, lastPlus);
        if (sep >= 0 && sep + 1 < span.Length)
        {
            span = span.Slice(sep + 1);
        }

        if (span.IsEmpty)
        {
            return false;
        }

        if (span.Equals("ButtonSound".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            span.Equals("EventTrigger".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            span.Equals("UiMagnet".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            span.Equals("Button".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            span.Equals("Selectable".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return span.IndexOf("ButtonSound".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("EventTrigger".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("UiMagnet".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerDown".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerUp".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerClick".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerHandler".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerEvent".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0 ||
               span.IndexOf("PointerInterceptor".AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
