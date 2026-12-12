using System;

namespace RaftSimplified.BarrelLootBoost.Core;

public sealed class BarrelHudViewModel
{
    public string GlobalLine { get; }
    public string PersonalLine { get; }

    public BarrelHudViewModel(string globalLine, string personalLine)
    {
        GlobalLine = globalLine;
        PersonalLine = personalLine;
    }
}

public sealed class BarrelGuideViewModel
{
    public string HeaderTitle { get; }
    public string HotkeyHint { get; }
    public string GlobalSummaryLine { get; }
    public string PersonalSummaryLine { get; }
    public float XpFillRatio { get; }
    public string XpBarLabel { get; }
    public string GuidanceBlockText { get; }
    public string LoreHeaderText { get; }
    public string LorePageIndicator { get; }
    public string LoreBodyText { get; }
    public int ResolvedLoreChapterId { get; }
    public bool CanNavigatePreviousLore { get; }
    public bool CanNavigateNextLore { get; }

    public BarrelGuideViewModel(
        string headerTitle,
        string hotkeyHint,
        string globalSummaryLine,
        string personalSummaryLine,
        float xpFillRatio,
        string xpBarLabel,
        string guidanceBlockText,
        string loreHeaderText,
        string lorePageIndicator,
        string loreBodyText,
        int resolvedLoreChapterId,
        bool canNavigatePreviousLore,
        bool canNavigateNextLore)
    {
        HeaderTitle = headerTitle;
        HotkeyHint = hotkeyHint;
        GlobalSummaryLine = globalSummaryLine;
        PersonalSummaryLine = personalSummaryLine;
        XpFillRatio = xpFillRatio;
        XpBarLabel = xpBarLabel;
        GuidanceBlockText = guidanceBlockText;
        LoreHeaderText = loreHeaderText;
        LorePageIndicator = lorePageIndicator;
        LoreBodyText = loreBodyText;
        ResolvedLoreChapterId = resolvedLoreChapterId;
        CanNavigatePreviousLore = canNavigatePreviousLore;
        CanNavigateNextLore = canNavigateNextLore;
    }
}

/// <summary>
/// HUD rozetini ve Envanter Konvoy Rehberi kartini olusturan saf C# gorunum bicimlendirici.
/// Kesilme/tasma olmadan dogal cumle duzeniyle Türkçe metin uretir ve sayfalama durumunu hesaplar.
/// </summary>
public static class BarrelUiFormatter
{
    public const string PrevButtonGlyph = "‹";
    public const string NextButtonGlyph = "›";

    public static BarrelHudViewModel BuildHudModel(
        ProgressionStage sharedStage,
        DetailedMasteryInfo mastery,
        uint sharedLoreMask,
        string? activeAttackBanner = null)
    {
        if (mastery == null)
        {
            throw new ArgumentNullException(nameof(mastery));
        }

        int unlockedCount = LoreCatalog.CountUnlocked(sharedLoreMask);
        string stageShort = ProgressionEvaluator.GetStageDisplayName(sharedStage);
        string attackPart = !string.IsNullOrWhiteSpace(activeAttackBanner)
            ? $"  <color=#FFB067>{activeAttackBanner}</color>"
            : string.Empty;

        string globalLine =
            $"<color=#E8C98F>Sal:</color> {stageShort}   <color=#7E6C54>•</color>   " +
            $"<color=#96DAF8>Konvoy:</color> {unlockedCount}/{LoreCatalog.TotalChapters}{attackPart}";

        string xpCompact = mastery.IsMaxLevel
            ? $"{mastery.SalvageXp} XP (Maks)"
            : (mastery.IsWaitingForNextStage
                ? $"{mastery.SalvageXp} XP (Evre Bekliyor)"
                : $"{mastery.SalvageXp}/{mastery.NextDegreeTargetXp} XP");

        string personalLine =
            $"<color=#ADE69E>Sv. {mastery.Level}/15</color> {mastery.LevelTitle}   <color=#7E6C54>•</color>   " +
            $"{xpCompact}   <color=#7E6C54>•</color>   <color=#F2CB80>+%{mastery.RelativeLuckBonus * 100f:0.#}</color>";

        return new BarrelHudViewModel(globalLine, personalLine);
    }

    public static BarrelGuideViewModel BuildGuideModel(
        ProgressionStage sharedStage,
        DetailedMasteryInfo mastery,
        int totalBarrels,
        uint sharedLoreMask,
        int requestedLoreChapterId,
        string hotkeyLabel = "F8",
        string? activeAttackBanner = null)
    {
        if (mastery == null)
        {
            throw new ArgumentNullException(nameof(mastery));
        }

        int unlockedCount = LoreCatalog.CountUnlocked(sharedLoreMask);
        string stageName = ProgressionEvaluator.GetStageDisplayName(sharedStage);

        string attackSuffix = !string.IsNullOrWhiteSpace(activeAttackBanner)
            ? $"   <color=#FFB067>{activeAttackBanner}</color>"
            : string.Empty;

        string globalSummary =
            $"<color=#E8C98F>Ortak Sal:</color> {stageName}   <color=#7D6B53>•</color>   " +
            $"<color=#96DAF8>Kayıt:</color> {unlockedCount}/{LoreCatalog.TotalChapters}   <color=#7D6B53>•</color>   " +
            $"<color=#D6C9B4>Varil:</color> {Math.Max(0, totalBarrels)}{attackSuffix}";

        string degreeRoman = mastery.SubDegree switch
        {
            1 => "I",
            2 => "II",
            _ => "III",
        };

        string personalSummary =
            $"<color=#ADE69E>Kişisel Ustalık:</color> Sv. {mastery.Level}/15 — {mastery.LevelTitle} (Derece {degreeRoman})   " +
            $"<color=#7D6B53>•</color>   <color=#F3CC82>Bereket +%{mastery.RelativeLuckBonus * 100f:0.#}</color>";

        float xpRatio;
        string xpBarLabel;

        if (mastery.IsMaxLevel)
        {
            xpRatio = 1f;
            xpBarLabel = $"{mastery.SalvageXp} XP • Maksimum Seviye";
        }
        else if (mastery.IsWaitingForNextStage)
        {
            xpRatio = 1f;
            xpBarLabel = $"Biriken: {mastery.SalvageXp} XP • Sonraki Evre İçin Araştırma Bekleniyor";
        }
        else
        {
            int span = Math.Max(1, mastery.NextDegreeTargetXp - mastery.CurrentDegreeStartXp);
            float raw = (float)(mastery.SalvageXp - mastery.CurrentDegreeStartXp) / span;
            xpRatio = raw < 0f ? 0f : (raw > 1f ? 1f : raw);
            int remaining = Math.Max(0, mastery.NextDegreeTargetXp - mastery.SalvageXp);
            xpBarLabel = $"{mastery.SalvageXp} / {mastery.NextDegreeTargetXp} XP ({remaining} kaldı)";
        }

        LoreChapter? nextLocked = LoreCatalog.GetNextLocked(sharedLoreMask);
        string nextLoreHint = nextLocked != null
            ? $"Kayıt #{nextLocked.Id} için Sv. {nextLocked.RequiredLevel} ve {nextLocked.RequiredSalvageXp} XP — {nextLocked.NextHint}"
            : "Tüm 15 Ufuk Konvoyu kaydı ve özel yadigârları açıldı!";

        string guidanceText =
            $"<color=#F5CE82>Nasıl Geliştirilir:</color> {mastery.NextStageHowToUpgrade}\n" +
            $"<color=#96DAF8>Sıradaki Hedef:</color> {nextLoreHint}";

        int resolvedChapterId = 0;
        string loreHeader;
        string lorePageIndicator;
        string loreBody;
        bool canPrev = false;
        bool canNext = false;

        if (sharedLoreMask == 0u)
        {
            loreHeader = "Konvoy Seyir Defteri";
            lorePageIndicator = $"0 / {LoreCatalog.TotalChapters}";
            loreBody =
                "Denizdeki varil ve kasaları topladıkça (3 XP'den itibaren) Ufuk Konvoyu'nun " +
                "mühürlü seyir kayıtları ve özel ganimetleri burada otomatik olarak açılır.";
        }
        else
        {
            if (requestedLoreChapterId >= 1 && LoreCatalog.IsUnlocked(sharedLoreMask, requestedLoreChapterId))
            {
                resolvedChapterId = requestedLoreChapterId;
            }
            else
            {
                resolvedChapterId = LoreCatalog.GetLatestUnlocked(sharedLoreMask)?.Id ?? 1;
            }

            LoreChapter? active = LoreCatalog.GetById(resolvedChapterId) ?? LoreCatalog.GetLatestUnlocked(sharedLoreMask);
            if (active != null)
            {
                resolvedChapterId = active.Id;
                loreHeader = $"Kayıt #{active.Id} — {active.Title}";
                lorePageIndicator = $"{active.Id} / {LoreCatalog.TotalChapters}";
                loreBody = $"“{active.StoryText}”";
                canPrev = FindAdjacentUnlockedChapter(sharedLoreMask, active.Id, -1) > 0;
                canNext = FindAdjacentUnlockedChapter(sharedLoreMask, active.Id, +1) > 0;
            }
            else
            {
                loreHeader = "Konvoy Seyir Defteri";
                lorePageIndicator = $"0 / {LoreCatalog.TotalChapters}";
                loreBody = string.Empty;
            }
        }

        string cleanKeyHint = string.IsNullOrWhiteSpace(hotkeyLabel) || hotkeyLabel == "None"
            ? "Rehber"
            : $"{hotkeyLabel}: Rozet";

        return new BarrelGuideViewModel(
            headerTitle: "Sal İlerlemesi ve Ufuk Konvoyu",
            hotkeyHint: cleanKeyHint,
            globalSummaryLine: globalSummary,
            personalSummaryLine: personalSummary,
            xpFillRatio: xpRatio,
            xpBarLabel: xpBarLabel,
            guidanceBlockText: guidanceText,
            loreHeaderText: loreHeader,
            lorePageIndicator: lorePageIndicator,
            loreBodyText: loreBody,
            resolvedLoreChapterId: resolvedChapterId,
            canNavigatePreviousLore: canPrev,
            canNavigateNextLore: canNext);
    }

    public static int FindAdjacentUnlockedChapter(uint unlockedMask, int currentChapterId, int direction)
    {
        if (direction == 0 || unlockedMask == 0u)
        {
            return 0;
        }

        int step = direction < 0 ? -1 : 1;
        int cursor = currentChapterId + step;
        while (cursor >= 1 && cursor <= LoreCatalog.TotalChapters)
        {
            if (LoreCatalog.IsUnlocked(unlockedMask, cursor))
            {
                return cursor;
            }

            cursor += step;
        }

        return 0;
    }
}
