using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace BarrelLootBoost.Tests;

public class AdditiveLoreAndAsciiTests
{
    [Fact]
    public void PureAddGuarantee_VanillaFivePlanksPlusBonusNeverSetsToFive_AlwaysAddsOnTop()
    {
        var observedVanilla = new[]
        {
            new VanillaLootEntry("Plank", 5, isStackable: true),
            new VanillaLootEntry("Plastic", 3, isStackable: true),
            new VanillaLootEntry("Blueprint_Reciever", 1, isStackable: false),
        };

        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var probOpts = new ProbabilisticLootOptions(
            enableEverydayProbabilisticDrops: true,
            baseSupplyChance: 1.0f,
            baseSupplyMin: 5,
            baseSupplyMax: 5,
            componentChance: 0f,
            provisionChance: 0f,
            rareSalvageChance: 0f,
            enableLoreDrops: false);

        var tracker = new BarrelRollTracker();
        var rng = new ScriptedRandomSource(0.80f, 0);

        AdditiveBarrelLootPlan plan = BarrelLootEngine.BuildCompleteAdditiveLootPlan(
            settings: settings,
            probOptions: probOpts,
            rng: rng,
            containerKind: ContainerKind.FloatingBarrel,
            observedVanillaLoot: observedVanilla,
            multiplyNonStackableItems: false,
            tracker: tracker,
            progression: ProgressionEvaluator.Evaluate(ProgressionSnapshot.Empty, ProgressionOptions.CreateDefault()),
            progressionOptions: ProgressionOptions.CreateDefault());

        int addedPlank = plan.TotalAdditiveGrants.Where(g => g.ItemName == "Plank").Sum(g => g.Amount);
        Assert.Equal(5, addedPlank);

        int finalInventoryPlank = observedVanilla.Single(v => v.ItemName == "Plank").Amount + addedPlank;
        Assert.Equal(10, finalInventoryPlank);
        Assert.DoesNotContain(plan.TotalAdditiveGrants, g => g.ItemName == "Blueprint_Reciever");
    }

    [Fact]
    public void PureAddGuarantee_SurgeTierAddsMultiplierDeltaPlusBundleOnTopOfVanilla()
    {
        var observedVanilla = new[]
        {
            new VanillaLootEntry("Plank", 5, isStackable: true),
            new VanillaLootEntry("Blueprint_Antenna", 1, isStackable: false),
        };

        IReadOnlyList<ItemGrant> surgeAdditives = BarrelLootEngine.ComputeAdditiveVanillaSurgeGrants(
            observedVanilla,
            multiplier: 5,
            multiplyNonStackableItems: false,
            maxSingleGrantAmount: 999);

        ItemGrant plankDelta = Assert.Single(surgeAdditives);
        Assert.Equal("Plank", plankDelta.ItemName);
        Assert.Equal(20, plankDelta.Amount);
    }

    [Fact]
    public void SoftPity_GuaranteesConvergenceAndResetsAfterTrigger()
    {
        var probOpts = new ProbabilisticLootOptions(
            enableSoftPity: true,
            softPityThreshold: 10,
            softPityBonusPerBarrel: 0.05f);

        Assert.Equal(0f, BarrelLootEngine.ComputeSoftPityAdditiveBonus(10, probOpts));
        Assert.InRange(BarrelLootEngine.ComputeSoftPityAdditiveBonus(11, probOpts), 0.049f, 0.051f);
        Assert.InRange(BarrelLootEngine.ComputeSoftPityAdditiveBonus(20, probOpts), 0.499f, 0.501f);

        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var tracker = new BarrelRollTracker();
        var rng = new SystemRandomSource(20261215);

        int maxDryStreak = 0;
        int currentDry = 0;
        for (int i = 0; i < 5_000; i++)
        {
            BarrelLootRollResult res = BarrelLootEngine.RollBonusLoot(
                settings,
                rng,
                ContainerKind.FloatingBarrel,
                tracker,
                progression: null,
                progressionOptions: null,
                pityOptions: probOpts);

            if (res.Tier == null)
            {
                currentDry++;
                if (currentDry > maxDryStreak)
                {
                    maxDryStreak = currentDry;
                }
            }
            else
            {
                currentDry = 0;
                Assert.Equal(0, tracker.BarrelsSinceLastTrigger);
            }
        }

        Assert.InRange(maxDryStreak, 1, 35);
    }

    [Fact]
    public void Detailed15LevelMastery_GatesAtStageCeilingAndUnlocksImmediatelyOnResearch()
    {
        ProgressionOptions opts = ProgressionOptions.CreateDefault();

        DetailedMasteryInfo cappedAtStage0 = ProgressionEvaluator.EvaluateMastery(
            ProgressionStage.Stage0_EarlyRaft,
            salvageXp: 100,
            options: opts);

        Assert.Equal(3, cappedAtStage0.Level);
        Assert.Equal(3, cappedAtStage0.SubDegree);
        Assert.True(cappedAtStage0.IsWaitingForNextStage);
        Assert.Equal(100, cappedAtStage0.SalvageXp);
        Assert.Contains("Eritme Fırını", cappedAtStage0.NextStageHowToUpgrade);
        Assert.DoesNotContain("(Smelter)", cappedAtStage0.NextStageHowToUpgrade);

        DetailedMasteryInfo unlockedStage1 = ProgressionEvaluator.EvaluateMastery(
            ProgressionStage.Stage1_SmelterMetal,
            salvageXp: 100,
            options: opts);

        Assert.Equal(6, unlockedStage1.Level);
        Assert.Equal(3, unlockedStage1.SubDegree);

        DetailedMasteryInfo maxMastery = ProgressionEvaluator.EvaluateMastery(
            ProgressionStage.Stage4_TitaniumElectric,
            salvageXp: 600,
            options: opts);

        Assert.Equal(15, maxMastery.Level);
        Assert.True(maxMastery.IsMaxLevel);
        Assert.False(maxMastery.IsWaitingForNextStage);
        Assert.InRange(maxMastery.RelativeLuckBonus, 0.209f, 0.211f);
    }

    [Fact]
    public void LoreProgression_UnlocksAll15ChaptersStrictlyInOrderWithRelicRewards()
    {
        BarrelLootSettings settings = BarrelLootSettings.CreateDefault();
        var probOpts = new ProbabilisticLootOptions(
            enableEverydayProbabilisticDrops: false,
            enableSoftPity: false,
            enableLoreDrops: true);
        ProgressionOptions progOpts = ProgressionOptions.CreateDefault();

        var tracker = new BarrelRollTracker();
        var rng = new SystemRandomSource(77);
        var unlockedOrder = new List<int>();

        var stageSnapshots = new[]
        {
            ProgressionSnapshot.Empty,
            new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_CookingStand_Smelter" }, researchedItems: new[] { "MetalIngot" }),
            new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_Reciever" }, researchedItems: new[] { "CopperIngot" }),
            new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_BiofuelExtractor" }, researchedItems: new[] { "BioFuel" }),
            new ProgressionSnapshot(learnedRecipes: new[] { "Placeable_CookingStand_Smelter_Electric" }, researchedItems: new[] { "TitaniumIngot" }),
        };

        for (int stageIdx = 0; stageIdx < stageSnapshots.Length; stageIdx++)
        {
            ProgressionEvaluation eval = ProgressionEvaluator.Evaluate(stageSnapshots[stageIdx], progOpts);
            for (int b = 0; b < 140; b++)
            {
                AdditiveBarrelLootPlan plan = BarrelLootEngine.BuildCompleteAdditiveLootPlan(
                    settings,
                    probOpts,
                    rng,
                    ContainerKind.LandmarkCrate,
                    new[] { new VanillaLootEntry("Plank", 2) },
                    multiplyNonStackableItems: false,
                    tracker,
                    eval,
                    progOpts);

                if (plan.UnlockedLoreChapter != null)
                {
                    unlockedOrder.Add(plan.UnlockedLoreChapter.Id);
                    foreach (ItemGrant relic in plan.UnlockedLoreChapter.RelicRewards)
                    {
                        Assert.Contains(plan.TotalAdditiveGrants, g => g.ItemName == relic.ItemName && g.Amount >= relic.Amount);
                    }
                }
            }
        }

        Assert.Equal(Enumerable.Range(1, 15).ToArray(), unlockedOrder.ToArray());
        Assert.Equal(15, LoreCatalog.CountUnlocked(tracker.UnlockedLoreMask));
        Assert.Null(LoreCatalog.GetNextLocked(tracker.UnlockedLoreMask));
    }

    [Fact]
    public void GlobalSyncProtocol_KeepsWirePureAsciiWhileSupportingNaturalTurkishAndAsciiFallbackChat()
    {
        var cases = new[]
        {
            new GlobalSyncPayload(GlobalSyncEventKind.StateSync, ProgressionStage.Stage2_NavigationCopper, 145, 0b111111u),
            new GlobalSyncPayload(GlobalSyncEventKind.StageUnlocked, ProgressionStage.Stage3_BiofuelIndustry, 250, 511u, detailText: "Tarif öğrenildi: Biyoyakıt | [Test]"),
            new GlobalSyncPayload(GlobalSyncEventKind.LoreUnlocked, ProgressionStage.Stage1_SmelterMetal, 45, 15u, chapterId: 4, detailText: "İlk Potanın Kıvılcımı"),
            new GlobalSyncPayload(GlobalSyncEventKind.LegendaryLoot, ProgressionStage.Stage4_TitaniumElectric, 560, 32767u, detailText: "+8 TitaniumIngot, +5 Plank"),
            new GlobalSyncPayload(GlobalSyncEventKind.RaftAttackAlert, isArmoredBlock: true, blockHealthPercent: 85, detailText: "2x Zırh"),
        };

        foreach (GlobalSyncPayload original in cases)
        {
            string wire = GlobalSyncProtocol.Encode(original);
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(wire));
            Assert.True(GlobalSyncProtocol.TryDecode(wire, out GlobalSyncPayload? decoded));
            Assert.NotNull(decoded);
            Assert.Equal(original.Kind, decoded!.Kind);
            Assert.Equal(original.Stage, decoded.Stage);
            Assert.Equal(original.SalvageXp, decoded.SalvageXp);
            Assert.Equal(original.LoreMask, decoded.LoreMask);
            Assert.Equal(original.ChapterId, decoded.ChapterId);
            Assert.Equal(original.IsArmoredBlock, decoded.IsArmoredBlock);
            Assert.Equal(original.BlockHealthPercent, decoded.BlockHealthPercent);

            string naturalTurkish = GlobalSyncProtocol.FormatGlobalChatAnnouncement(decoded, "Çağrı_Şahin", asciiFallback: false);
            string asciiFallback = GlobalSyncProtocol.FormatGlobalChatAnnouncement(decoded, "Çağrı_Şahin", asciiFallback: true);
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(asciiFallback));

            if (original.Kind != GlobalSyncEventKind.StateSync)
            {
                Assert.False(string.IsNullOrWhiteSpace(naturalTurkish));
                Assert.False(AsciiTurkish.IsPureAsciiPrintable(naturalTurkish));
            }
        }

        Assert.False(GlobalSyncProtocol.TryDecode("merhaba arkadaslar", out _));
        Assert.False(GlobalSyncProtocol.TryDecode("[RSG|1|UNKNOWN|0|0|0|0|0|100|x]", out _));
    }

    [Fact]
    public void ProperTurkishTextsAndAsciiFallback_AreNaturalWellFormedAndGracefullySanitizable()
    {
        string dirty = "Türkçe karakter testi: ğĞüÜşŞıİöÖçÇ → — • … “Örnek” ✓";
        string clean = AsciiTurkish.Sanitize(dirty);
        Assert.True(AsciiTurkish.IsPureAsciiPrintable(clean));
        Assert.Contains("Turkce karakter testi: gGuUsSiIoOcC -> - * ... \"Ornek\" OK", clean);

        foreach (LoreChapter ch in LoreCatalog.All)
        {
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ch.CodeName));
            Assert.False(string.IsNullOrWhiteSpace(ch.Title));
            Assert.False(string.IsNullOrWhiteSpace(ch.StoryText));
            Assert.False(string.IsNullOrWhiteSpace(ch.NextHint));

            // Doğal Türkçe metinler ASCII'ye zorlanmamış olmalı ve zarifçe ASCII'ye dönüştürülebilmeli
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(AsciiTurkish.Sanitize(ch.Title)));
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(AsciiTurkish.Sanitize(ch.StoryText)));
        }

        Assert.Contains("ç", LoreCatalog.GetById(1)!.Title);
        Assert.Contains("ı", ProgressionEvaluator.EvaluateMastery(ProgressionStage.Stage0_EarlyRaft, 0).LevelTitle);
        Assert.Contains("ş", ProgressionEvaluator.GetNextStageGuidance(ProgressionStage.Stage0_EarlyRaft));
    }

    [Fact]
    public void BarrelUiFormatter_BuildsCleanSentenceCaseModelsAndAccuratePaginationStates()
    {
        Assert.Equal("‹", BarrelUiFormatter.PrevButtonGlyph);
        Assert.Equal("›", BarrelUiFormatter.NextButtonGlyph);

        DetailedMasteryInfo m0 = ProgressionEvaluator.EvaluateMastery(ProgressionStage.Stage0_EarlyRaft, salvageXp: 3);

        // 0 kayıt açıkken: 0 / 15, her iki yön kapalı, sarkık '|' yok
        BarrelGuideViewModel emptyGuide = BarrelUiFormatter.BuildGuideModel(
            ProgressionStage.Stage0_EarlyRaft,
            m0,
            totalBarrels: 4,
            sharedLoreMask: 0u,
            requestedLoreChapterId: 0);

        Assert.Equal("Sal İlerlemesi ve Ufuk Konvoyu", emptyGuide.HeaderTitle);
        Assert.Equal("0 / 15", emptyGuide.LorePageIndicator);
        Assert.False(emptyGuide.CanNavigatePreviousLore);
        Assert.False(emptyGuide.CanNavigateNextLore);
        Assert.DoesNotContain("|", emptyGuide.PersonalSummaryLine);
        Assert.DoesNotContain("|", emptyGuide.GlobalSummaryLine);
        Assert.Contains(">Sal:</color>", emptyGuide.GlobalSummaryLine);
        Assert.Contains(">Konvoy:</color>", emptyGuide.GlobalSummaryLine);
        Assert.Contains(">Ustalık:</color>", emptyGuide.PersonalSummaryLine);
        Assert.DoesNotContain("Ortak Sal:", emptyGuide.GlobalSummaryLine);
        Assert.DoesNotContain("Kişisel Ustalık:", emptyGuide.PersonalSummaryLine);
        Assert.InRange(emptyGuide.XpFillRatio, 0.24f, 0.26f);

        DetailedMasteryInfo waitingMastery = ProgressionEvaluator.EvaluateMastery(ProgressionStage.Stage0_EarlyRaft, salvageXp: 80);
        BarrelGuideViewModel waitingGuide = BarrelUiFormatter.BuildGuideModel(
            ProgressionStage.Stage0_EarlyRaft,
            waitingMastery,
            totalBarrels: 40,
            sharedLoreMask: 0u,
            requestedLoreChapterId: 0);
        Assert.Equal("80 XP • Sonraki Evre Bekleniyor", waitingGuide.XpBarLabel);

        // Kayıt 1, 2 ve 3 açıkken sayfalama: 1 -> ileri açık / geri kapalı; 2 -> her ikisi açık; 3 -> geri açık / ileri kapalı
        uint mask123 = LoreCatalog.MarkUnlocked(LoreCatalog.MarkUnlocked(LoreCatalog.MarkUnlocked(0u, 1), 2), 3);

        BarrelGuideViewModel onChapter1 = BarrelUiFormatter.BuildGuideModel(
            ProgressionStage.Stage0_EarlyRaft,
            m0,
            totalBarrels: 30,
            sharedLoreMask: mask123,
            requestedLoreChapterId: 1);
        Assert.Equal(1, onChapter1.ResolvedLoreChapterId);
        Assert.Equal("1 / 15", onChapter1.LorePageIndicator);
        Assert.False(onChapter1.CanNavigatePreviousLore);
        Assert.True(onChapter1.CanNavigateNextLore);

        int nextId = BarrelUiFormatter.FindAdjacentUnlockedChapter(mask123, onChapter1.ResolvedLoreChapterId, +1);
        Assert.Equal(2, nextId);

        BarrelGuideViewModel onChapter2 = BarrelUiFormatter.BuildGuideModel(
            ProgressionStage.Stage0_EarlyRaft,
            m0,
            totalBarrels: 30,
            sharedLoreMask: mask123,
            requestedLoreChapterId: nextId);
        Assert.Equal("2 / 15", onChapter2.LorePageIndicator);
        Assert.True(onChapter2.CanNavigatePreviousLore);
        Assert.True(onChapter2.CanNavigateNextLore);

        BarrelGuideViewModel onLatestDefault = BarrelUiFormatter.BuildGuideModel(
            ProgressionStage.Stage0_EarlyRaft,
            m0,
            totalBarrels: 30,
            sharedLoreMask: mask123,
            requestedLoreChapterId: 0);
        Assert.Equal(3, onLatestDefault.ResolvedLoreChapterId);
        Assert.Equal("3 / 15", onLatestDefault.LorePageIndicator);
        Assert.True(onLatestDefault.CanNavigatePreviousLore);
        Assert.False(onLatestDefault.CanNavigateNextLore);
    }

    [Fact]
    public void LoreAndStageGuidance_UseAlignedTurkishLocalizationTerms()
    {
        Assert.Equal("Evre 2: Seyir ve Bakır", ProgressionEvaluator.GetStageDisplayName(ProgressionStage.Stage2_NavigationCopper));

        foreach (ProgressionStage stage in Enum.GetValues<ProgressionStage>())
        {
            foreach (ProgressionMode mode in Enum.GetValues<ProgressionMode>())
            {
                string guidance = ProgressionEvaluator.GetNextStageGuidance(stage, new ProgressionOptions(true, mode));
                Assert.DoesNotContain("(Smelter)", guidance, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("(Receiver)", guidance, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("(Recycler)", guidance, StringComparison.OrdinalIgnoreCase);
            }
        }

        foreach (LoreChapter ch in LoreCatalog.All)
        {
            Assert.DoesNotContain("(Smelter)", ch.NextHint, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("(Receiver)", ch.NextHint, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("(Recycler)", ch.NextHint, StringComparison.OrdinalIgnoreCase);
        }

        LoreChapter? varunaChapter = LoreCatalog.GetById(12);
        Assert.NotNull(varunaChapter);
        Assert.Contains("Varuna Noktası", varunaChapter!.StoryText, StringComparison.Ordinal);
        Assert.Contains("Elektrikli Fırın", varunaChapter.NextHint, StringComparison.Ordinal);
        Assert.Contains("Şarj Cihazı", varunaChapter.NextHint, StringComparison.Ordinal);

        string hybridStage3 = ProgressionEvaluator.GetNextStageGuidance(
            ProgressionStage.Stage3_BiofuelIndustry,
            new ProgressionOptions(true, ProgressionMode.Hybrid));
        Assert.Contains("Elektrikli Fırın", hybridStage3, StringComparison.Ordinal);
        Assert.Contains("Şarj Cihazı", hybridStage3, StringComparison.Ordinal);
        Assert.Contains("Varuna Noktası", hybridStage3, StringComparison.Ordinal);

        string storyStage3 = ProgressionEvaluator.GetNextStageGuidance(
            ProgressionStage.Stage3_BiofuelIndustry,
            new ProgressionOptions(true, ProgressionMode.StoryOnly));
        Assert.Contains("Varuna Noktası", storyStage3, StringComparison.Ordinal);

        var armoredAttack = new GlobalSyncPayload(GlobalSyncEventKind.RaftAttackAlert, isArmoredBlock: true, blockHealthPercent: 85, detailText: "2x Zirh");
        Assert.Equal(
            "<color=#E6A85C>[Sal Savunması]</color> Zırhlı temele saldırı! (2x Zırh • Can: %85)",
            GlobalSyncProtocol.FormatGlobalChatAnnouncement(armoredAttack));

        var unarmoredAttack = new GlobalSyncPayload(GlobalSyncEventKind.RaftAttackAlert, isArmoredBlock: false, blockHealthPercent: 60);
        Assert.Equal(
            "<color=#E07A68>[Sal Savunması]</color> Köpekbalığı sal temelini ısırıyor! (Can: %60)",
            GlobalSyncProtocol.FormatGlobalChatAnnouncement(unarmoredAttack));
    }

    [Fact]
    public void RemoteLoreSync_MergesUnlockedLoreMaskWithoutOverwritingLocalSalvageXp()
    {
        var tracker = new BarrelRollTracker();
        tracker.RestorePersistentProgress(totalBarrels: 12, salvageXp: 35, unlockedLoreMask: 0b0001u);

        // Uzak arkadas [RSG|1|LORE|...|999|...] gonderdiginde kendi yerel XP ve varil sayacimizi ezmeden yalnizca lore mask birlestirilir.
        uint remoteLoreMask = 0b0011u;
        tracker.RestorePersistentProgress(totalBarrels: 0, salvageXp: 0, unlockedLoreMask: remoteLoreMask);

        RollStatsSnapshot snap = tracker.GetSnapshot();
        Assert.Equal(12, snap.TotalBarrels);
        Assert.Equal(35, snap.SalvageXp);
        Assert.Equal(0b0011u, snap.UnlockedLoreMask);
    }
}
