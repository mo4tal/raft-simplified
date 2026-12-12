namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Ekran uzayı co-op durum widget'ının ergonomik düzen ve tipografi sabitleri (tek doğruluk kaynağı).
/// </summary>
public static class CrewWidgetMetrics
{
    // ~%30 küçültülmüş zarif bar ölçüleri (v1.0.1: 156/13/75/10/6 -> v1.1.0: 110/9/53/7/4.5)
    public const float WidgetWidth = 110f;
    public const float MainBarHeight = 9f;
    public const float SubBarWidth = 53f;
    public const float SubBarHeight = 7f;
    public const float BreathBarHeight = 4.5f;

    public const float HeartTabSize = 13.5f;
    public const float HeartTabOffsetX = -2.5f;
    public const float SubTabSize = 10.5f;
    public const float SubTabOffsetX = 2.2f;

    public const float EnvelopeHeightFull = 42f;
    public const float EnvelopeHeightCompact = 26f;

    public const float DropShadowMarginX = -3f;
    public const float DropShadowMarginY = -2.5f;
    public const float DropShadowMaxAlpha = 0.15f;

    // +%10 büyütülmüş ve ortalanmış oyuncu adı + ad üstünde ortalanmış bağlamsal rozet
    public const float NameFontSize = 12.8f;
    public const float NameRectWidth = 154f;
    public const float TopRowHeight = 16f;
    public const float BadgeFontSize = 9.4f;
    public const float BadgeHeight = 13f;
    public const float BadgeOffsetY = 2f;
}
