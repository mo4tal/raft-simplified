using RaftSimplified.BarrelLootBoost.Core;
using Xunit;

namespace BarrelLootBoost.Tests;

public class AdditiveLoreAndAsciiTests
{
    [Fact]
    public void PureAddGuarantee_VanillaFivePlanksPlusBonusNeverSetsToFive_AlwaysAddsOnTop()
    {
        // Kullanicinin birebir senaryosu:
        // Vanilla varilden zaten 5 tahta (Plank) geliyorken mod +5 veya katmanli bonus verdiginde
        // sonuc ASLA 5'e sabitlenmez ("set"), 5'in USTUNE eklenir ("add").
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

        // Normal varil (kademe yok, yalnizca +5 Plank olasilikli ek esya):
        // surge roll = 0.80 (miss), baseSupply roll = 0.80 < 1.0 (hit), min==max==5 (kuyruk harcamaz), index=0 (Plank)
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

        // Vanilla 5 zaten envantere girdi + mod 5 ekledi => Toplam = 10 Plank!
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

        // Multiplier = 5 => Vanilla 5 Plank zaten eklendi, uzerine +(5-1)*5 = +20 Plank eklenmeli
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

        // Soft Pity aktifken 5.000 denemede asla 40+ varillik kuraklik yasanamaz
        Assert.InRange(maxDryStreak, 1, 35);
    }

    [Fact]
    public void Detailed15LevelMastery_GatesAtStageCeilingAndUnlocksImmediatelyOnResearch()
    {
        ProgressionOptions opts = ProgressionOptions.CreateDefault();

        // Evre 0'da 100 XP birikse bile seviye Sv.3 (Evre 0 Tavani) olur ama XP kaybolmaz
        DetailedMasteryInfo cappedAtStage0 = ProgressionEvaluator.EvaluateMastery(
            ProgressionStage.Stage0_EarlyRaft,
            salvageXp: 100,
            options: opts);

        Assert.Equal(3, cappedAtStage0.Level);
        Assert.Equal(3, cappedAtStage0.SubDegree);
        Assert.True(cappedAtStage0.IsWaitingForNextStage);
        Assert.Equal(100, cappedAtStage0.SalvageXp);
        Assert.Contains("Smelter", cappedAtStage0.NextStageHowToUpgrade);

        // Oyuncu Eritme Firini'ni arastirdigi anda (Evre 1) birikmis 100 XP ile dogrudan Sv.6'ya sicrar!
        DetailedMasteryInfo unlockedStage1 = ProgressionEvaluator.EvaluateMastery(
            ProgressionStage.Stage1_SmelterMetal,
            salvageXp: 100,
            options: opts);

        Assert.Equal(6, unlockedStage1.Level);
        Assert.Equal(3, unlockedStage1.SubDegree);

        // Evre 4 + 600 XP => Sv.15 Maksimum seviye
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
    public void GlobalSyncProtocol_RoundTripsAllEventsAndSanitizesDelimiters()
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

            string announcement = GlobalSyncProtocol.FormatGlobalChatAnnouncement(decoded, "Çağrı_Şahin");
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(announcement));
        }

        Assert.False(GlobalSyncProtocol.TryDecode("merhaba arkadaslar", out _));
        Assert.False(GlobalSyncProtocol.TryDecode("[RSG|1|UNKNOWN|0|0|0|0|0|100|x]", out _));
    }

    [Fact]
    public void AsciiTurkish_AllInGameCatalogAndGuidanceStringsArePurePrintableAscii()
    {
        string dirty = "Türkçe karakter testi: ğĞüÜşŞıİöÖçÇ → — • … “Örnek” ✓";
        string clean = AsciiTurkish.Sanitize(dirty);
        Assert.True(AsciiTurkish.IsPureAsciiPrintable(clean));
        Assert.Contains("Turkce karakter testi: gGuUsSiIoOcC -> - * ... \"Ornek\" OK", clean);

        foreach (ProgressionStage stage in Enum.GetValues<ProgressionStage>())
        {
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ProgressionEvaluator.GetStageDisplayName(stage)));
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ProgressionEvaluator.GetNextStageGuidance(stage)));

            for (int xp = 0; xp <= 600; xp += 25)
            {
                DetailedMasteryInfo m = ProgressionEvaluator.EvaluateMastery(stage, xp);
                Assert.True(AsciiTurkish.IsPureAsciiPrintable(m.LevelTitle));
                Assert.True(AsciiTurkish.IsPureAsciiPrintable(m.NextStageHowToUpgrade));
                Assert.True(AsciiTurkish.IsPureAsciiPrintable(m.ProgressSummaryLine));
            }
        }

        foreach (LoreChapter ch in LoreCatalog.All)
        {
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ch.CodeName));
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ch.Title));
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ch.StoryText));
            Assert.True(AsciiTurkish.IsPureAsciiPrintable(ch.NextHint));
        }
    }
}
