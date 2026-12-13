using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Ekran uzayı co-op durum widget'ının ergonomik düzen ve tipografi sabitleri (tek doğruluk kaynağı).
/// </summary>
public static class CrewWidgetMetrics
{
    // ~%30 küçültülmüş zarif bar ölçüleri (v1.0.1: 156/13/75/10/6 -> v1.1.0+: 110/9/53/7/4.5)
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
    public const float NameDisplayRectWidth = 168f;
    public const float TopRowHeight = 16f;
    public const float BadgeFontSize = 9.4f;
    public const float BadgeHeight = 13f;
    public const float BadgeOffsetY = 2f;

    // v1.2.0 TMP dikey Ellipsis (unicode=3u) sıfır-kırpma ve sıkı bar-üstü hizalama sabitleri
    public const float MainBarTopOffsetY = -18f;
    public const float NameSafeRectHeight = 28f;
    public const float NameAboveBarAnchorY = -1.0f;
    public const float NameStandaloneAnchorY = -14f;
    public const float BadgeSafeLabelHeight = 20f;
    public const float BadgeAboveNameOffsetY = 15.5f;
    public const float BadgeWithoutNameOffsetY = 2.0f;

    // v1.3.0 yakın mesafe / nişangâh sayısal HP + kalkan ve mesafe mikro okuma satırı
    public const float MicroReadoutFontSize = 8.4f;
    public const float MicroReadoutRowHeight = 11f;
    public const float MicroReadoutSafeLabelHeight = 20f;
    public const float MicroReadoutOffsetAfterMainBarY = -28.5f;
    public const float MicroReadoutOffsetAfterSubBarsY = -38.0f;
    public const float MicroReadoutOffsetAfterBreathY = -44.5f;

    /// <summary>
    /// Aktif widget'ın geçerli perspektif ölçeğine ve görünür alt bileşenlerine göre kesin
    /// ekran uzayı (1920x1080 referanslı kanvas) sınırlayıcı kutusunu hesaplar (<c>0 B/frame</c>).
    /// Hem yerel çakışma çözücüsü hem de <c>CrewStatusExternalApi.TryGetActiveScreenBox</c> aynı
    /// geometriyi kullanır.
    /// </summary>
    public static void ComputeScaledScreenBox(
        float effectiveScale,
        bool barsVisible,
        bool hasSyncedTelemetry,
        bool isDownedRescueMode,
        bool showBreathBar,
        bool showNumericReadout,
        out float unscaledEnvelopeHeight,
        out float scaledWidth,
        out float scaledHeight)
    {
        float safeScale = (float.IsNaN(effectiveScale) || float.IsInfinity(effectiveScale) || effectiveScale <= 0.01f)
            ? 0.01f
            : effectiveScale;

        if (!barsVisible)
        {
            unscaledEnvelopeHeight = TopRowHeight + 2f;
        }
        else
        {
            bool showSubBars = hasSyncedTelemetry && !isDownedRescueMode;
            float baseEnv = showSubBars ? EnvelopeHeightFull : EnvelopeHeightCompact;
            if (showBreathBar)
            {
                baseEnv += 6.5f;
            }

            if (showNumericReadout)
            {
                baseEnv += MicroReadoutRowHeight;
            }

            unscaledEnvelopeHeight = baseEnv;
        }

        scaledWidth = (WidgetWidth + 16f) * safeScale;
        scaledHeight = unscaledEnvelopeHeight * safeScale;
    }

    /// <summary>
    /// Tek satırlı <c>TextMeshProUGUI</c> kutularında dikey taşma (<c>characterSubstitution.unicode = 3u</c>)
    /// oluşmasını matematiksel olarak imkânsız kılan güvenli kutu yüksekliğini hesaplar.
    /// </summary>
    public static float ComputeSafeSingleLineBoxHeight(float fontSize)
    {
        if (float.IsNaN(fontSize) || float.IsInfinity(fontSize) || fontSize <= 0f)
        {
            return 20f;
        }

        return MathF.Max(20f, MathF.Ceiling(fontSize * 2.15f));
    }
}
