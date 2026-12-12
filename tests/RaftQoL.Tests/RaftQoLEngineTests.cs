using RaftSimplified.RaftQoL.Core;
using Xunit;

namespace RaftQoL.Tests;

public class RaftQoLEngineTests
{
    [Fact]
    public void PickupNotificationCoalescer_MergesRepeatedPlusOnesIntoSingleRowAndRespectsFade()
    {
        var coalescer = new PickupNotificationCoalescer();
        var inactivePool = new[]
        {
            new ActivePickupRowSnapshot(10, isActiveInHierarchy: false, alpha: 0f, displayIndex: 0),
            new ActivePickupRowSnapshot(11, isActiveInHierarchy: false, alpha: 0f, displayIndex: 1),
        };

        // 1. Plank (+1) -> yeni satir acilir
        PickupCoalesceDecision d1 = coalescer.EvaluateIncoming("Plank", 1, inactivePool);
        Assert.False(d1.MergeIntoExistingRow);
        coalescer.RegisterNewRow(10, "Plank", 1);

        var oneActivePool = new[]
        {
            new ActivePickupRowSnapshot(10, isActiveInHierarchy: true, alpha: 1.0f, displayIndex: 0),
            new ActivePickupRowSnapshot(11, isActiveInHierarchy: false, alpha: 0f, displayIndex: 1),
        };

        // 2. Plank (+1) ve 3. Plank (+3) -> ayni satir (#10) uzerinde +2 ve +5 olarak birlesir!
        PickupCoalesceDecision d2 = coalescer.EvaluateIncoming("Plank", 1, oneActivePool);
        Assert.True(d2.MergeIntoExistingRow);
        Assert.Equal(10, d2.TargetRowInstanceId);
        Assert.Equal(2, d2.MergedTotalAmount);

        PickupCoalesceDecision d3 = coalescer.EvaluateIncoming("plank", 3, oneActivePool);
        Assert.True(d3.MergeIntoExistingRow);
        Assert.Equal(10, d3.TargetRowInstanceId);
        Assert.Equal(5, d3.MergedTotalAmount);

        // Farkli bir esya (Plastic +2) -> mevcut Plank satirini ezmez, yeni satir (#11) ister
        PickupCoalesceDecision dPlastic = coalescer.EvaluateIncoming("Plastic", 2, oneActivePool);
        Assert.False(dPlastic.MergeIntoExistingRow);
        coalescer.RegisterNewRow(11, "Plastic", 2);

        // Satir #10 neredeyse tamamen solmussa (alpha = 0.02 < 0.08) -> taze satir ister
        var fadedPool = new[]
        {
            new ActivePickupRowSnapshot(10, isActiveInHierarchy: true, alpha: 0.02f, displayIndex: 1),
            new ActivePickupRowSnapshot(11, isActiveInHierarchy: true, alpha: 0.95f, displayIndex: 0),
        };

        PickupCoalesceDecision dAfterFade = coalescer.EvaluateIncoming("Plank", 2, fadedPool);
        Assert.False(dAfterFade.MergeIntoExistingRow);
    }

    [Fact]
    public void AggregateSequentialDrops_GroupsIdenticalItemsPreservingFirstSeenOrder()
    {
        var raw = new string?[] { "Plank", "Plastic", "Plank", null, "Scrap", "Plastic", "Plank", "" };
        IReadOnlyList<(string ItemName, int Amount)> grouped = PickupNotificationCoalescer.AggregateSequentialDrops(raw);

        Assert.Collection(
            grouped,
            g => { Assert.Equal("Plank", g.ItemName); Assert.Equal(3, g.Amount); },
            g => { Assert.Equal("Plastic", g.ItemName); Assert.Equal(2, g.Amount); },
            g => { Assert.Equal("Scrap", g.ItemName); Assert.Equal(1, g.Amount); });
    }

    [Theory]
    [InlineData(true, 2, true)]    // Metal zirhli normal temel (Reinforced)
    [InlineData(false, 2, false)]  // Zirhsiz siradan ahsap temel
    [InlineData(false, 189, false)] // Zirhsiz siradan ucgen temel
    [InlineData(false, 8, false)]  // Basit toplama agi
    [InlineData(false, 382, true)] // Saglam temel (Solid Foundation Tier 3)
    [InlineData(false, 383, true)] // Saglam ucgen temel
    [InlineData(false, 387, true)] // Saglam ucgen temel (ayna)
    [InlineData(false, 503, true)] // Gelismis toplama agi (Advanced Collection Net)
    public void ArmoredDefense_ClassifiesArmoredAndSolidBlocksAccurately(
        bool isReinforced,
        int uniqueIndex,
        bool expectedProtected)
    {
        ArmoredDefenseOptions opts = ArmoredDefenseOptions.CreateDefault();
        Assert.Equal(expectedProtected, ArmoredDefenseEngine.IsArmoredOrFortifiedBlock(isReinforced, uniqueIndex, opts));
    }

    [Fact]
    public void ArmoredDefense_ExactTwoTimesEffectiveHealthAgainstOddFiveDamageSharkBites()
    {
        var engine = new ArmoredDefenseEngine();
        ArmoredDefenseOptions opts = ArmoredDefenseOptions.CreateDefault(); // 2.0x

        // Vanilla 100 HP temel, kopekbaligi her isirikta 5 vuruyor:
        // Zirhsiz temel (index 2): 20 isirikta kirilir (100 hasar).
        int unarmoredHp = 100;
        int unarmoredBites = 0;
        while (unarmoredHp > 0)
        {
            unarmoredBites++;
            unarmoredHp -= engine.ComputeMitigatedDamage(1, 5, isReinforced: false, buildableUniqueIndex: 2, opts);
        }
        Assert.Equal(20, unarmoredBites);

        // Zirhli / guclendirilmis temel (Reinforced veya index 382):
        // 20 isirik sonunda TAM 50 HP kalmali ve TAM 40. isirikta (200 ham hasar = tam 2.000x can) kirilmali!
        int armoredHp = 100;
        int armoredBites = 0;
        while (armoredHp > 0)
        {
            armoredBites++;
            int dmg = engine.ComputeMitigatedDamage(2, 5, isReinforced: true, buildableUniqueIndex: 2, opts);
            armoredHp -= dmg;
            if (armoredBites == 20)
            {
                Assert.Equal(50, armoredHp);
            }
        }

        Assert.Equal(40, armoredBites);
        Assert.Equal(0, armoredHp);

        // 1 hasarlik mikro vuruslarda bile 100 canli zirhli blok tam 200 vurusa dayanir
        int microHp = 100;
        int microHits = 0;
        while (microHp > 0)
        {
            microHits++;
            microHp -= engine.ComputeMitigatedDamage(3, 1, isReinforced: false, buildableUniqueIndex: 382, opts);
        }
        Assert.Equal(200, microHits);
    }

    [Fact]
    public void ArmoredDefense_AlertCooldownPreventsSpam()
    {
        var engine = new ArmoredDefenseEngine();
        Assert.True(engine.TryAcquireAttackAlertSlot(10f, 22f));
        Assert.False(engine.TryAcquireAttackAlertSlot(20f, 22f));
        Assert.False(engine.TryAcquireAttackAlertSlot(31.9f, 22f));
        Assert.True(engine.TryAcquireAttackAlertSlot(32.1f, 22f));
    }

    [Fact]
    public void InventorySortEngine_ProtectsHotbarOrderTopsUpHotbarStacksAndPreservesDurabilityAndNames()
    {
        var spear = new SortableItemPayload(10, "Spear_Scrap", "Metal Mizrak", InventorySortCategory.ToolAndWeapon, 1, 1, uses: 17, baseMaxUses: 30);
        var halfCup = new SortableItemPayload(20, "PlasticCup_Water", "Su Bardagi", InventorySortCategory.FoodAndConsumable, 1, 1, uses: 2, baseMaxUses: 5);
        var fullCup = new SortableItemPayload(20, "PlasticCup_Water", "Su Bardagi", InventorySortCategory.FoodAndConsumable, 1, 1, uses: 5, baseMaxUses: 5);
        var llamaA = new SortableItemPayload(257, "Domestic_Llama", "Lama", InventorySortCategory.BlueprintAndSpecial, 1, 1, uses: 1, baseMaxUses: 1, exclusiveString: "Pamuk");
        var llamaB = new SortableItemPayload(257, "Domestic_Llama", "Lama", InventorySortCategory.BlueprintAndSpecial, 1, 1, uses: 1, baseMaxUses: 1, exclusiveString: "Bulut");

        var slots = new List<SortableSlotSnapshot>
        {
            // Hotbar (0..2): Mizrak (0), Yarim Plank 18/50 (1), Bos (2)
            new(0, isHotbar: true, isActiveSlot: true, spear),
            new(1, isHotbar: true, isActiveSlot: true, new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, 18, 50)),
            new(2, isHotbar: true, isActiveSlot: true, null),

            // Ana canta (3..9)
            new(3, isHotbar: false, isActiveSlot: true, llamaA),
            new(4, isHotbar: false, isActiveSlot: true, new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, 25, 50)),
            new(5, isHotbar: false, isActiveSlot: true, halfCup),
            new(6, isHotbar: false, isActiveSlot: true, new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, 20, 50)),
            new(7, isHotbar: false, isActiveSlot: true, fullCup),
            new(8, isHotbar: false, isActiveSlot: true, llamaB),
            new(9, isHotbar: false, isActiveSlot: true, null),

            // Pasif (takili olmayan) sirt cantasi yuvasi (10) -> ASLA dokunulmamali!
            new(10, isHotbar: false, isActiveSlot: false, null),
        };

        InventorySortPlan plan = InventorySortEngine.ComputePlayerInventorySortPlan(
            slots,
            includeHotbarInFullSort: false,
            topUpExistingHotbarStacks: true);

        Assert.True(plan.Succeeded);
        Assert.True(plan.ChangedAnySlot);
        Assert.False(plan.UpdatedSlotsByIndex.ContainsKey(10));

        // Hotbar 0 hala ayni mizrak (uses=17) olmali!
        Assert.Equal("Spear_Scrap", plan.UpdatedSlotsByIndex[0]!.UniqueName);
        Assert.Equal(17, plan.UpdatedSlotsByIndex[0]!.Uses);

        // Hotbar 1'deki 18 Plank, cantadaki 45 Plank'tan 32 alarak 50/50 olmali, cantada 13 Plank kalmali!
        Assert.Equal("Plank", plan.UpdatedSlotsByIndex[1]!.UniqueName);
        Assert.Equal(50, plan.UpdatedSlotsByIndex[1]!.Amount);
        Assert.Null(plan.UpdatedSlotsByIndex[2]);

        var storageResult = Enumerable.Range(3, 7)
            .Select(idx => plan.UpdatedSlotsByIndex[idx])
            .Where(x => x != null)
            .ToList();

        Assert.Equal(5, storageResult.Count);
        Assert.Equal("Plank", storageResult[0]!.UniqueName);
        Assert.Equal(13, storageResult[0]!.Amount);

        // Iki su bardagi (uses=5 ve uses=2) birlestirilmeden ayri ayri korunmali!
        var cups = storageResult.Where(x => x!.UniqueName == "PlasticCup_Water").ToList();
        Assert.Equal(2, cups.Count);
        Assert.Equal(5, cups[0]!.Uses);
        Assert.Equal(2, cups[1]!.Uses);

        // Isimli iki lama ("Bulut", "Pamuk") isimlerini kaybetmeden korunmali!
        var llamas = storageResult.Where(x => x!.UniqueName == "Domestic_Llama").Select(x => x!.ExclusiveString).OrderBy(s => s).ToArray();
        Assert.Equal(new[] { "Bulut", "Pamuk" }, llamas);
    }

    [Fact]
    public void InventorySortEngine_RandomizedFuzz200Inventories_ZeroItemOrDurabilityLoss()
    {
        var rng = new Random(20261212);

        for (int trial = 0; trial < 200; trial++)
        {
            var slots = new List<SortableSlotSnapshot>(35);
            for (int i = 0; i < 35; i++)
            {
                bool isHotbar = i < 10;
                bool isActive = i < 25 || (trial % 2 == 0);
                SortableItemPayload? item = null;

                if (isActive && rng.NextDouble() < 0.72)
                {
                    int kind = rng.Next(6);
                    item = kind switch
                    {
                        0 => new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, rng.Next(1, 51), 50),
                        1 => new SortableItemPayload(2, "Plastic", "Plastik", InventorySortCategory.Resource, rng.Next(1, 51), 50),
                        2 => new SortableItemPayload(3, "Cooked_Potato", "Pismis Patates", InventorySortCategory.FoodAndConsumable, rng.Next(1, 51), 50),
                        3 => new SortableItemPayload(4, "Battery", "Pil", InventorySortCategory.ToolAndWeapon, 1, 1, uses: rng.Next(1, 51), baseMaxUses: 50),
                        4 => new SortableItemPayload(5, "Arrow_Metal", "Metal Ok", InventorySortCategory.Ammunition, rng.Next(1, 76), 75),
                        _ => new SortableItemPayload(257, "Domestic_Goat", "Keci", InventorySortCategory.BlueprintAndSpecial, 1, 1, 1, 1, $"Keci_{rng.Next(1, 5)}"),
                    };
                }

                slots.Add(new SortableSlotSnapshot(i, isHotbar, isActive, item));
            }

            long totalBefore = slots.Where(s => s.Item != null).Sum(s => (long)s.Item!.Amount);
            long usesBefore = slots.Where(s => s.Item != null).Sum(s => s.Item!.TotalUsesValue);

            InventorySortPlan plan = InventorySortEngine.ComputePlayerInventorySortPlan(
                slots,
                includeHotbarInFullSort: trial % 5 == 0,
                topUpExistingHotbarStacks: trial % 2 == 0);

            Assert.True(plan.Succeeded, plan.FailureReason);

            long totalAfter = slots.Sum(s =>
            {
                SortableItemPayload? p = plan.UpdatedSlotsByIndex.TryGetValue(s.SlotIndex, out var u) ? u : s.Item;
                return p != null ? (long)p.Amount : 0L;
            });
            long usesAfter = slots.Sum(s =>
            {
                SortableItemPayload? p = plan.UpdatedSlotsByIndex.TryGetValue(s.SlotIndex, out var u) ? u : s.Item;
                return p != null ? p.TotalUsesValue : 0L;
            });

            Assert.Equal(totalBefore, totalAfter);
            Assert.Equal(usesBefore, usesAfter);
        }
    }

    [Fact]
    public void AsciiText_FormatForDisplay_PreservesTurkishUnicodeOrSanitizesWithZeroAllocAsciiFastPath()
    {
        const string turkishMsg = "<color=#E6A85C>[Sal Savunması]</color> Zırhlı temele saldırı! (2x Zırh • Can: %85 | İğne & Şişe)";
        Assert.Same(turkishMsg, AsciiText.FormatForDisplay(turkishMsg, supportsTurkishUnicode: true));

        string fallback = AsciiText.FormatForDisplay(turkishMsg, supportsTurkishUnicode: false);
        Assert.Equal(
            "<color=#E6A85C>[Sal Savunmasi]</color> Zirhli temele saldiri! (2x Zirh * Can: %85 | Igne & Sise)",
            fallback);

        const string extendedSymbols = "→ • ✓ — – … “Test” ‘a’ âîû ÂÎÛ";
        Assert.Equal("-> * OK - - ... \"Test\" 'a' aiu AIU", AsciiText.Sanitize(extendedSymbols));

        const string pureAscii = "Plank +50 | Plastic +25";
        Assert.Same(pureAscii, AsciiText.Sanitize(pureAscii));
    }

    [Fact]
    public void ArmoredDefense_BoundedCacheEvictsCleanlyAcrossRepeatedRepairCycles()
    {
        var engine = new ArmoredDefenseEngine(maxTrackedBlocks: 16);
        ArmoredDefenseOptions opts = ArmoredDefenseOptions.CreateDefault();

        // Aynı bloğu defalarca hasarlayıp onar ve kapasite üstü blok ekle
        for (int cycle = 0; cycle < 80; cycle++)
        {
            int blockId = cycle % 24;
            int dmg = engine.ComputeMitigatedDamage(blockId, 5, isReinforced: true, buildableUniqueIndex: 2, opts);
            Assert.InRange(dmg, 2, 3);
            if (cycle % 3 == 0)
            {
                engine.ClearBlockState(blockId);
            }
        }

        // Yeni bir zırhlı blok ilk 5 hasarlık ısırıkta tam 2 hasar almalı
        Assert.Equal(2, engine.ComputeMitigatedDamage(999, 5, isReinforced: true, buildableUniqueIndex: 2, opts));
    }

    [Fact]
    public void InventorySortEngine_SecondPassOnAlreadySortedInventoryReportsNoChange()
    {
        var slots = new List<SortableSlotSnapshot>
        {
            new(0, isHotbar: true, isActiveSlot: true, new SortableItemPayload(10, "Axe", "Balta", InventorySortCategory.ToolAndWeapon, 1, 1, 25, 40)),
            new(1, isHotbar: false, isActiveSlot: true, new SortableItemPayload(2, "Plastic", "Plastik", InventorySortCategory.Resource, 20, 50)),
            new(2, isHotbar: false, isActiveSlot: true, new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, 15, 50)),
            new(3, isHotbar: false, isActiveSlot: true, new SortableItemPayload(1, "Plank", "Kalas", InventorySortCategory.Resource, 10, 50)),
        };

        InventorySortPlan first = InventorySortEngine.ComputePlayerInventorySortPlan(slots);
        Assert.True(first.Succeeded);
        Assert.True(first.ChangedAnySlot);

        var afterFirst = slots
            .Select(s => new SortableSlotSnapshot(
                s.SlotIndex,
                s.IsHotbar,
                s.IsActiveSlot,
                first.UpdatedSlotsByIndex.TryGetValue(s.SlotIndex, out var updated) ? updated : s.Item))
            .ToList();

        InventorySortPlan second = InventorySortEngine.ComputePlayerInventorySortPlan(afterFirst);
        Assert.True(second.Succeeded);
        Assert.False(second.ChangedAnySlot);
    }

    [Fact]
    public void InventoryHeaderLayoutMath_PlacesButtonInTopRightHeaderCornerAcrossPivotsWithoutOverlap()
    {
        // Pivot = (0.5, 0.5) merkezli Envanter paneli (340 x 380)
        HeaderRectBounds centeredPanel = HeaderRectBounds.FromCenteredSize(340f, 380f);
        var centeredInput = new InventoryHeaderLayoutInput(
            panelBounds: centeredPanel,
            buttonWidth: 28f,
            buttonHeight: 28f,
            hasTitleBounds: true,
            titleRightX: -52f,      // "Envanter" yazisi sol tarafta bitiyor
            titleMinY: 152f,
            titleMaxY: 180f,
            hasSlotGridTopY: true,
            slotGridTopY: 142f,     // Slot izgarasi Y=142 altinda
            desiredRightMargin: 10f,
            desiredTopMargin: 8f,
            hasMeasuredChestMargins: true);

        InventoryHeaderLayoutResult centeredResult = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in centeredInput);

        Assert.Equal(-10f, centeredResult.AnchoredPositionX);
        Assert.Equal(-10f, centeredResult.AnchoredPositionY);
        Assert.False(centeredResult.ClampedByTitle);
        Assert.False(centeredResult.ClampedBySlotGrid);
        Assert.False(centeredResult.ClampedByPanelEdge);

        // Baslik olculmediginde (hasTitleBounds=false) olculen sandik marji (-8f) kullanilir
        var noTitleInput = new InventoryHeaderLayoutInput(
            panelBounds: centeredPanel,
            buttonWidth: 28f,
            buttonHeight: 28f,
            hasTitleBounds: false,
            hasSlotGridTopY: true,
            slotGridTopY: 142f,
            desiredRightMargin: 10f,
            desiredTopMargin: 8f,
            hasMeasuredChestMargins: true);
        Assert.Equal(-8f, InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in noTitleInput).AnchoredPositionY);

        // Pivot = (0, 1) sol-ust orijinli ayni olculerdeki panel birebir ayni ic kenar boslugunu uretmeli
        HeaderRectBounds topLeftPanel = HeaderRectBounds.FromSizeTopLeftOrigin(340f, 380f);
        var topLeftInput = new InventoryHeaderLayoutInput(
            panelBounds: topLeftPanel,
            buttonWidth: 28f,
            buttonHeight: 28f,
            hasTitleBounds: true,
            titleRightX: 118f,
            titleMinY: -38f,
            titleMaxY: -10f,
            hasSlotGridTopY: true,
            slotGridTopY: -48f,
            desiredRightMargin: 10f,
            desiredTopMargin: 8f,
            hasMeasuredChestMargins: true);

        InventoryHeaderLayoutResult topLeftResult = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in topLeftInput);
        Assert.Equal(centeredResult.AnchoredPositionX, topLeftResult.AnchoredPositionX);
        Assert.Equal(centeredResult.AnchoredPositionY, topLeftResult.AnchoredPositionY);
    }

    [Fact]
    public void InventoryHeaderLayoutMath_PreventsTitleAndSlotOverlapAndClampsInsidePanel()
    {
        // Dar panelde uzun baslik sag kenara yaklastiginda buton basliga carpmadan saga itilir,
        // ve dar baslik seridinde buton asla slot izgarasinin icine tasmaz!
        HeaderRectBounds panel = HeaderRectBounds.FromCenteredSize(220f, 300f); // MaxX = 110, MaxY = 150
        var input = new InventoryHeaderLayoutInput(
            panelBounds: panel,
            buttonWidth: 28f,
            buttonHeight: 28f,
            hasTitleBounds: true,
            titleRightX: 70f,       // 70 + 8 gap = 78 -> btnLeft>=78 -> btnRight>=106 (istenen 100 yerine 104'e itilir)
            titleMinY: 118f,
            titleMaxY: 142f,
            hasSlotGridTopY: true,
            slotGridTopY: 116f,     // 150 - 116 = 34px baslik yuksekligi
            desiredRightMargin: 14f,
            desiredTopMargin: 14f,  // Asagi inmeye calisirsa 150-14-28=108 < 116 -> slot ustunde kalacak sekilde yukari cekilir!
            hasMeasuredChestMargins: true);

        InventoryHeaderLayoutResult result = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in input);

        float btnRightX = panel.MaxX + result.AnchoredPositionX;
        float btnTopY = panel.MaxY + result.AnchoredPositionY;
        float btnBottomY = btnTopY - result.ResolvedButtonHeight;

        Assert.True(result.ClampedByTitle);
        Assert.True(btnRightX <= panel.MaxX - 6f + 0.01f);
        Assert.True(btnTopY <= panel.MaxY - 2f + 0.01f);
        Assert.True(btnBottomY >= 116f + 1.99f, $"Buton alt kenari ({btnBottomY}) slot izgarasi (116) icine tasti!");
    }

    [Fact]
    public void InventoryHeaderLayoutMath_HandlesInvalidAndNaNInputsSafely()
    {
        var invalidInput = new InventoryHeaderLayoutInput(
            panelBounds: new HeaderRectBounds(0f, 0f, 0f, 0f),
            buttonWidth: float.NaN,
            buttonHeight: -10f);

        InventoryHeaderLayoutResult res = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in invalidInput);
        Assert.True(float.IsFinite(res.AnchoredPositionX));
        Assert.True(float.IsFinite(res.AnchoredPositionY));
        Assert.Equal(InventoryHeaderLayoutMath.DefaultButtonSize, res.ResolvedButtonWidth);
        Assert.Equal(InventoryHeaderLayoutMath.DefaultButtonSize, res.ResolvedButtonHeight);
        Assert.True(res.ClampedByPanelEdge);
    }

    [Fact]
    public void InventoryHeaderLayoutMath_CentersVerticallyOnTitleEvenWhenChestMarginsExist()
    {
        var panel = new HeaderRectBounds(-150f, -180f, 150f, 180f);
        var input = new InventoryHeaderLayoutInput(
            panelBounds: panel,
            buttonWidth: 26f,
            buttonHeight: 26f,
            hasTitleBounds: true,
            titleRightX: -30f,
            titleMinY: 136f,
            titleMaxY: 156f, // dikey merkez = 146f -> buton ust Y = 146 + 13 = 159f -> anchoredY = 159 - 180 = -21f
            hasSlotGridTopY: true,
            slotGridTopY: 118f,
            desiredRightMargin: 12f,
            desiredTopMargin: 6f, // Chest marji basligi ezseydi topY = 174f, anchoredY = -6f olurdu!
            hasMeasuredChestMargins: true);

        InventoryHeaderLayoutResult result = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in input);

        Assert.InRange(result.AnchoredPositionX, -12.01f, -11.99f);
        Assert.InRange(result.AnchoredPositionY, -21.01f, -20.99f);
    }

    [Theory]
    [InlineData(true, false, true)]   // Vanilla Sort button kök Image (targetGraphic olmasa bile raycast açık)
    [InlineData(true, true, true)]    // Kök Image aynı zamanda targetGraphic (raycast açık)
    [InlineData(false, true, false)]  // Vanilla highlight alt Image (targetGraphic OLSA BİLE raycast KAPALI!)
    [InlineData(false, false, false)] // Diğer alt grafikler (örn. SortIcon; raycast kapalı)
    public void SortButtonHierarchyPolicy_OnlyEnablesRaycastTargetOnButtonRootObject(
        bool isButtonRootObject,
        bool isButtonTargetGraphic,
        bool expectedRaycastTarget)
    {
        Assert.Equal(
            expectedRaycastTarget,
            SortButtonHierarchyPolicy.ShouldEnableGraphicRaycastTarget(isButtonRootObject, isButtonTargetGraphic));
    }

    [Theory]
    [InlineData(true, "ButtonSound", false)]
    [InlineData(true, "Button", false)]
    [InlineData(true, "UiMagnet", false)]
    [InlineData(true, "EventTrigger", false)]
    [InlineData(true, "Selectable", false)]
    [InlineData(true, "IPointerDownHandler", false)]
    [InlineData(false, "ButtonSound", true)]
    [InlineData(false, "buttonsound", true)]
    [InlineData(false, "EventTrigger", true)]
    [InlineData(false, "UnityEngine.EventSystems.EventTrigger", true)]
    [InlineData(false, "UiMagnet", true)]
    [InlineData(false, "uimagnet", true)]
    [InlineData(false, "Button", true)]
    [InlineData(false, "UnityEngine.UI.Button", true)]
    [InlineData(false, "Selectable", true)]
    [InlineData(false, "IPointerDownHandler", true)]
    [InlineData(false, "IPointerClickHandler", true)]
    [InlineData(false, "IPointerUpHandler", true)]
    [InlineData(false, "CustomPointerDownHandler", true)]
    [InlineData(false, "PointerClickInterceptor", true)]
    [InlineData(false, "MyPointerHandler", true)]
    [InlineData(false, "Image", false)]
    [InlineData(false, "RectTransform", false)]
    [InlineData(false, "CanvasRenderer", false)]
    [InlineData(false, "Text", false)]
    [InlineData(false, "TextMeshProUGUI", false)]
    [InlineData(false, "CanvasGroup", false)]
    [InlineData(false, "LayoutElement", false)]
    [InlineData(false, "ButtonHighlight", false)]
    [InlineData(false, null, false)]
    [InlineData(false, "", false)]
    [InlineData(false, "   ", false)]
    public void SortButtonHierarchyPolicy_StripsChildPointerInterceptorsOnly(
        bool isButtonRootObject,
        string? componentTypeName,
        bool expectedStrip)
    {
        Assert.Equal(
            expectedStrip,
            SortButtonHierarchyPolicy.ShouldStripChildPointerInterceptor(isButtonRootObject, componentTypeName));
    }

    [Fact]
    public void SortButtonHierarchyPolicy_VanillaStorageSmallSortButtonAndHighlightHierarchySimulation()
    {
        // Vanilla Inventory_Storage_Small prefab'ındaki gerçek Sort button + highlight hiyerarşisi:
        // - Kök "Sort button": [RectTransform, CanvasRenderer, Image(raycast=true), Button(targetGraphic=highlight.Image), ButtonSound, UiMagnet]
        // - Alt "highlight":   [RectTransform, CanvasRenderer, Image(raycast=false, targetGraphic!), ButtonSound]
        string[] rootComponents = { "RectTransform", "CanvasRenderer", "Image", "Button", "ButtonSound", "UiMagnet" };
        string[] highlightComponents = { "RectTransform", "CanvasRenderer", "Image", "ButtonSound" };

        // Kök nesnedeki hiçbir bileşen temizlenmez ve kök grafik raycastTarget=true alır
        Assert.All(rootComponents, comp =>
            Assert.False(SortButtonHierarchyPolicy.ShouldStripChildPointerInterceptor(isButtonRootObject: true, comp)));
        Assert.True(SortButtonHierarchyPolicy.ShouldEnableGraphicRaycastTarget(
            isButtonRootObject: true,
            isButtonTargetGraphic: false));

        // Alt highlight nesnesindeki ButtonSound temizlenir, görsel bileşenler korunur,
        // ve highlight Image'ı Button.targetGraphic olsa bile raycastTarget=false zorlanır!
        string[] strippedFromHighlight = highlightComponents
            .Where(comp => SortButtonHierarchyPolicy.ShouldStripChildPointerInterceptor(isButtonRootObject: false, comp))
            .ToArray();
        Assert.Equal(new[] { "ButtonSound" }, strippedFromHighlight);

        Assert.False(SortButtonHierarchyPolicy.ShouldEnableGraphicRaycastTarget(
            isButtonRootObject: false,
            isButtonTargetGraphic: true));
    }
}
