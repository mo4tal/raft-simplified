using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class PerspectiveAndPrecisionV130Tests
{
    [Fact]
    public void Perspective3DScaleCurve_IsMonotonicAcrossDistances_AndHitsReferenceAndClamps()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        Assert.Equal(MobScaleCurveMode.Perspective3D, opts.ScaleCurveMode);
        Assert.Equal(2.6f, opts.PerspectiveReferenceDistance, 3);
        Assert.Equal(1.15f, opts.PerspectiveSoftOffset, 3);
        Assert.Equal(0.88f, opts.PerspectiveExponent, 3);
        Assert.Equal(1.08f, opts.PerspectiveCloseScale, 3);
        Assert.Equal(1.42f, opts.PerspectiveMaxCloseScale, 3);
        Assert.Equal(0.28f, opts.PerspectiveFarMinScale, 3);
        Assert.True(opts.EnableFovCompensation);

        float s1_2 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(1.2f, in opts);
        float s2_6 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(2.6f, in opts);
        float s5 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(5.0f, in opts);
        float s10 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(10.0f, in opts);
        float s20 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(20.0f, in opts);
        float s30 = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(30.0f, in opts);

        // Referans mesafede (2.6m) tam PerspectiveCloseScale (1.08), yakında tavan (1.42), uzakta taban (0.28)
        Assert.Equal(1.42f, s1_2, 3);
        Assert.Equal(1.08f, s2_6, 3);
        Assert.Equal(0.28f, s20, 3);
        Assert.Equal(0.28f, s30, 3);

        // Katı monoton azalan 3B perspektif eğrisi (uzaklaştıkça asla büyümez)
        Assert.True(s1_2 > s2_6);
        Assert.True(s2_6 > s5);
        Assert.True(s5 > s10);
        Assert.True(s10 > s20);
        Assert.True(s20 >= s30);

        // UiScaleMultiplier ölçeği orantılı çarpar
        var scaledOpts = new MobVisibilityOptions(maxDistance: 32f, uiScaleMultiplier: 1.25f);
        float scaledAtRef = MobVisibilityEvaluator.ComputePerspectiveDistanceScale(2.6f, in scaledOpts);
        Assert.Equal(1.08f * 1.25f, scaledAtRef, 3);

        // LegacyLinear geri dönüş modu korunur
        var legacyOpts = new MobVisibilityOptions(
            maxDistance: 32f,
            nearScale: 0.96f,
            farScale: 0.68f,
            scaleCurveMode: MobScaleCurveMode.LegacyLinear);
        MobEvaluationResult legacyEval = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 4f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f),
            in legacyOpts);
        Assert.True(legacyEval.IsVisible);
        Assert.Equal(0.96f, legacyEval.DistanceScale, 3);
    }

    [Fact]
    public void FovCompensation_ScalesInverselyWithVerticalFov_AndClampsSafely()
    {
        float f60 = MobVisibilityEvaluator.ComputeFovCompensationFactor(60f, enableFovCompensation: true);
        float f45 = MobVisibilityEvaluator.ComputeFovCompensationFactor(45f, enableFovCompensation: true);
        float f90 = MobVisibilityEvaluator.ComputeFovCompensationFactor(90f, enableFovCompensation: true);
        float f20 = MobVisibilityEvaluator.ComputeFovCompensationFactor(20f, enableFovCompensation: true);
        float f140 = MobVisibilityEvaluator.ComputeFovCompensationFactor(140f, enableFovCompensation: true);
        float fDisabled = MobVisibilityEvaluator.ComputeFovCompensationFactor(90f, enableFovCompensation: false);

        Assert.Equal(1.0f, f60, 4);
        Assert.True(f45 > f60);
        Assert.True(f60 > f90);
        Assert.Equal(1.45f, f20, 3);
        Assert.Equal(0.55f, f140, 3);
        Assert.Equal(1.0f, fDisabled, 4);

        // Evaluate çağrısında dar FOV daha büyük, geniş FOV daha küçük ölçek üretmeli
        MobVisibilityOptions opts = MobVisibilityOptions.Default;
        MobEvaluationResult narrow = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 36f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark, cameraVerticalFovDegrees: 50f),
            in opts);
        MobEvaluationResult wide = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 36f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark, cameraVerticalFovDegrees: 85f),
            in opts);

        Assert.True(narrow.DistanceScale > wide.DistanceScale);
    }

    [Theory]
    [InlineData(CreatureCatalog.SeagullSpeciesCode, 0.92f)]
    [InlineData(CreatureCatalog.TypeRat, 0.92f)]
    [InlineData(CreatureCatalog.TypeRatTangaroa, 0.92f)]
    [InlineData(CreatureCatalog.TypeRoach, 0.92f)]
    [InlineData(CreatureCatalog.TypeChicken, 0.92f)]
    [InlineData(CreatureCatalog.TypePufferFish, 0.92f)]
    [InlineData(CreatureCatalog.TypeShark, 1.00f)]
    [InlineData(CreatureCatalog.TypeBoar, 1.00f)]
    [InlineData(CreatureCatalog.TypePig, 1.00f)]
    [InlineData(CreatureCatalog.TypeHyena, 1.00f)]
    [InlineData(CreatureCatalog.TypeGoat, 1.00f)]
    [InlineData(CreatureCatalog.TypeAnglerFish, 1.00f)]
    [InlineData(CreatureCatalog.TypeStoneBird, 1.00f)]
    [InlineData(CreatureCatalog.TypeStoneBirdCaravan, 1.00f)]
    [InlineData(CreatureCatalog.TypeBear, 1.10f)]
    [InlineData(CreatureCatalog.TypePolarBear, 1.10f)]
    [InlineData(CreatureCatalog.TypeButlerBot, 1.10f)]
    [InlineData(CreatureCatalog.TypeLlama, 1.10f)]
    [InlineData(CreatureCatalog.TypeMamaBear, 1.08f)]
    [InlineData(CreatureCatalog.TypeBossVaruna, 1.08f)]
    [InlineData(CreatureCatalog.TypeHyenaBoss, 1.08f)]
    public void All21Species_ExposeExpectedBodyScaleFactor(int speciesCode, float expectedBodyScale)
    {
        SpeciesBehaviorProfile profile = SpeciesProfileCatalog.Resolve(speciesCode);
        Assert.Equal(expectedBodyScale, profile.BodyScaleFactor, 3);
    }

    [Fact]
    public void SpeciesBodyScale_OrdersLargeOverMediumOverSmall_AtEqualDistance()
    {
        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        MobEvaluationResult rat = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 30f, 30f, distanceSquared: 25f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeRat),
            in opts);
        MobEvaluationResult shark = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 100f, 100f, distanceSquared: 25f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark),
            in opts);
        MobEvaluationResult bear = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 200f, 200f, distanceSquared: 25f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeBear),
            in opts);

        Assert.True(bear.DistanceScale > shark.DistanceScale);
        Assert.True(shark.DistanceScale > rat.DistanceScale);
    }

    [Fact]
    public void BlendedHorizontalOffset_Blends60Percent_AndClampsToMaxRadiusSafely()
    {
        SpeciesProfileCatalog.ComputeBlendedHorizontalOffset(
            rootX: 10f,
            rootZ: 20f,
            boundsCenterX: 11f,
            boundsCenterZ: 20f,
            blendWeight: 0.60f,
            maxRadius: 2.0f,
            out float ox,
            out float oz);

        Assert.Equal(0.60f, ox, 3);
        Assert.Equal(0.0f, oz, 3);

        // Çok uzak/hatalı sınır kutusu yarıçapı aşamaz
        SpeciesProfileCatalog.ComputeBlendedHorizontalOffset(
            rootX: 0f,
            rootZ: 0f,
            boundsCenterX: 30f,
            boundsCenterZ: 40f,
            blendWeight: 0.60f,
            maxRadius: 2.0f,
            out float clampedX,
            out float clampedZ);

        float len = MathF.Sqrt(clampedX * clampedX + clampedZ * clampedZ);
        Assert.Equal(2.0f, len, 3);

        // NaN koruması
        SpeciesProfileCatalog.ComputeBlendedHorizontalOffset(
            rootX: float.NaN,
            rootZ: 0f,
            boundsCenterX: 5f,
            boundsCenterZ: 5f,
            blendWeight: 0.60f,
            maxRadius: 2.0f,
            out float safeX,
            out float safeZ);
        Assert.Equal(0f, safeX, 3);
        Assert.Equal(0f, safeZ, 3);
    }

    [Fact]
    public void DetailedPrecisionAndTenthsDeltaFormatting_SupportFractionalAndIntegerValues_WithZeroAllocCache()
    {
        // Tamsayı değerler temiz tamsayı görünür
        Assert.Equal("85 / 100 (%85)", HpTextFormatter.FormatHpTenths(850, 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish));
        Assert.Equal("85 / 100 (85%)", HpTextFormatter.FormatHpTenths(850, 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.English));

        // Kesirli HP ve %0.1 hassasiyet (InvariantCulture nokta ayıracı)
        Assert.Equal("84.6 / 100 (%84.6)", HpTextFormatter.FormatHpTenths(846, 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish));
        Assert.Equal("84.6 / 100 (84.6%)", HpTextFormatter.FormatHpTenths(846, 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.English));
        Assert.Equal("12.4 / 100 (%12.4)", HpTextFormatter.FormatHpTenths(124, 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish));
        Assert.Equal("0.1 / 100 (%0.1)", HpTextFormatter.FormatHpTenths(HpTextFormatter.QuantizeDisplayHpTenths(0.03f), 1000, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish));

        // Kesirli darbe ve iyileşme farkları + kombo
        Assert.Equal("-12.5 ×3", HpTextFormatter.FormatDamageDeltaTenths(125, comboHits: 3));
        Assert.Equal("-13 ×3", HpTextFormatter.FormatDamageDeltaTenths(130, comboHits: 3));
        Assert.Equal("-12.5", HpTextFormatter.FormatDamageDeltaTenths(125, comboHits: 1));
        Assert.Equal("+7.5", HpTextFormatter.FormatHealDeltaTenths(75));
        Assert.Equal("+15", HpTextFormatter.FormatHealDeltaTenths(150));

        // Taktik telemetri (mesafe + kalan tahmini vuruş)
        Assert.Equal("3.2 m", HpTextFormatter.FormatTacticalTelemetry(32, estimatedHitsRemaining: 0, MobLanguageMode.Turkish));
        Assert.Equal("3.2 m • ~3 vuruş", HpTextFormatter.FormatTacticalTelemetry(32, estimatedHitsRemaining: 3, MobLanguageMode.Turkish));
        Assert.Equal("3.2 m • ~3 hits", HpTextFormatter.FormatTacticalTelemetry(32, estimatedHitsRemaining: 3, MobLanguageMode.English));
        Assert.Equal("3.2 m • ~1 hit", HpTextFormatter.FormatTacticalTelemetry(32, estimatedHitsRemaining: 1, MobLanguageMode.English));
        Assert.Equal(3, HpTextFormatter.ComputeEstimatedHitsRemaining(currentHpTenths: 350, lastHitDamageTenths: 125, isInCombat: true));
        Assert.Equal(0, HpTextFormatter.ComputeEstimatedHitsRemaining(currentHpTenths: 350, lastHitDamageTenths: 125, isInCombat: false));

        // Slot önbellek doğrulaması (curTenths, maxTenths, format, lang, lodTier)
        var pool = new WidgetSlotPool(1);
        pool.BeginFrame();
        int slot = pool.AcquireSlot(entityId: 77, currentHp: 84.6f, maxHp: 100f, out _);
        WidgetSlotState state = pool[slot];

        Assert.True(state.TryRefreshHpText(84.6f, 100f, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish, MobDetailLod.ClosePrecision, out string closeStr));
        Assert.Equal("84.6 / 100 (%84.6)", closeStr);

        // Aynı değerlerde 0 B cache isabeti
        Assert.False(state.TryRefreshHpText(84.6f, 100f, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish, MobDetailLod.ClosePrecision, out string cachedCloseStr));
        Assert.Same(closeStr, cachedCloseStr);

        // MidTactical'a geçişte Current / Max biçimine sadeleşir
        Assert.True(state.TryRefreshHpText(84.6f, 100f, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish, MobDetailLod.MidTactical, out string midStr));
        Assert.Equal("85 / 100", midStr);

        // FarSilhouette'a geçişte boşalır
        Assert.True(state.TryRefreshHpText(84.6f, 100f, HpTextFormat.DetailedPrecision, MobLanguageMode.Turkish, MobDetailLod.FarSilhouette, out string farStr));
        Assert.Equal(string.Empty, farStr);

        // Telemetri önbellek isabeti
        Assert.True(state.TryRefreshTelemetryText(3.2f, 350, 125, isInCombat: true, MobLanguageMode.Turkish, MobDetailLod.ClosePrecision, out string tel1));
        Assert.Equal("3.2 m • ~3 vuruş", tel1);
        Assert.False(state.TryRefreshTelemetryText(3.2f, 350, 125, isInCombat: true, MobLanguageMode.Turkish, MobDetailLod.ClosePrecision, out string tel2));
        Assert.Same(tel1, tel2);
        Assert.True(state.TryRefreshTelemetryText(3.2f, 350, 125, isInCombat: true, MobLanguageMode.Turkish, MobDetailLod.MidTactical, out string telMid));
        Assert.Equal(string.Empty, telMid);
    }

    [Fact]
    public void DamageChipState_TracksFractionalTenthsDamageAndHeal_WhileKeepingIntegerCompat()
    {
        var chip = default(DamageChipState);
        chip.BindInitial(100f, 100f);

        chip.ObserveHealth(87.5f, 100f);
        Assert.Equal(125, chip.DisplayedDamageTenths);
        Assert.Equal(125, chip.LastHitDamageTenths);
        Assert.Equal(1, chip.ComboHitCount);
        Assert.True(chip.DeltaAlpha > 0.9f);
        Assert.Equal("-12.5", HpTextFormatter.FormatDamageDeltaTenths(chip.DisplayedDamageTenths, chip.ComboHitCount));

        // İkinci 12.5 darbe -> toplam 25.0 (-25 ×2)
        chip.ObserveHealth(75.0f, 100f);
        Assert.Equal(250, chip.DisplayedDamageTenths);
        Assert.Equal(125, chip.LastHitDamageTenths);
        Assert.Equal(2, chip.ComboHitCount);
        Assert.Equal("-25 ×2", HpTextFormatter.FormatDamageDeltaTenths(chip.DisplayedDamageTenths, chip.ComboHitCount));

        // Süre dolunca geçici delta sıfırlanır ama LastHitDamageTenths taktik telemetri için korunur
        chip.Step(2.0f);
        Assert.Equal(0, chip.DisplayedDamageTenths);
        Assert.Equal(0, chip.DisplayedDamageDelta);
        Assert.Equal(125, chip.LastHitDamageTenths);

        // Kesirli iyileşme (+4.5)
        chip.ObserveHealth(79.5f, 100f);
        Assert.Equal(45, chip.DisplayedHealTenths);
        Assert.True(chip.HealAlpha > 0.9f);
        Assert.Equal("+4.5", HpTextFormatter.FormatHealDeltaTenths(chip.DisplayedHealTenths));
    }

    [Fact]
    public void DynamicHpRulerLayout_SegmentsByMaxHp_HandlesBossPhases_AndRespects9TickPoolAndLod()
    {
        Span<HpRulerTick> ticks = stackalloc HpRulerTick[MobHpRulerLayout.MaxPooledTicks];

        // 1. Küçük yaratık (<= 40 HP, ör. 30 HP Martı -> 10 HP adımlarla 2 ana çentik)
        int mid30 = MobHpRulerLayout.ComputeTicks(30f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.MidTactical, ticks);
        Assert.Equal(2, mid30);
        Assert.True(ticks[0].IsMajor);
        Assert.Equal(10f / 30f, ticks[0].NormalizedPosition, 3);
        Assert.Equal(20f / 30f, ticks[1].NormalizedPosition, 3);

        // ClosePrecision: 2 ana + 3 ara = 5 çentik
        int close30 = MobHpRulerLayout.ComputeTicks(30f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.ClosePrecision, ticks);
        Assert.Equal(5, close30);

        // 2. Orta yaratık (<= 120 HP, ör. 100 HP Köpekbalığı -> 25 HP adımlarla 25/50/75)
        int mid100 = MobHpRulerLayout.ComputeTicks(100f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.MidTactical, ticks);
        Assert.Equal(3, mid100);
        Assert.Equal(0.25f, ticks[0].NormalizedPosition, 3);
        Assert.Equal(0.50f, ticks[1].NormalizedPosition, 3);
        Assert.Equal(0.75f, ticks[2].NormalizedPosition, 3);

        int close100 = MobHpRulerLayout.ComputeTicks(100f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.ClosePrecision, ticks);
        Assert.Equal(7, close100);

        // 3. Büyük yaratık (<= 250 HP, ör. 200 HP Ayı -> 50 HP adımlarla 50/100/150)
        int mid200 = MobHpRulerLayout.ComputeTicks(200f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.MidTactical, ticks);
        Assert.Equal(3, mid200);
        Assert.Equal(0.25f, ticks[0].NormalizedPosition, 3);
        Assert.Equal(0.50f, ticks[1].NormalizedPosition, 3);
        Assert.Equal(0.75f, ticks[2].NormalizedPosition, 3);

        // 4. Boss: MidTactical 3 pirinç faz çizgisi, ClosePrecision 3 pirinç + 4 ara = 7 çentik
        int midBoss = MobHpRulerLayout.ComputeTicks(800f, isBoss: true, bossPhaseTickCount: 3, MobDetailLod.MidTactical, ticks);
        Assert.Equal(3, midBoss);
        Assert.True(ticks[0].IsBossPhase && ticks[1].IsBossPhase && ticks[2].IsBossPhase);

        int closeBoss = MobHpRulerLayout.ComputeTicks(800f, isBoss: true, bossPhaseTickCount: 3, MobDetailLod.ClosePrecision, ticks);
        Assert.Equal(7, closeBoss);
        Assert.True(ticks[0].IsBossPhase);
        Assert.False(ticks[3].IsMajor);

        // 5. FarSilhouette: 0 çentik
        Assert.Equal(0, MobHpRulerLayout.ComputeTicks(100f, isBoss: false, bossPhaseTickCount: 0, MobDetailLod.FarSilhouette, ticks));
        Assert.Equal(0, MobHpRulerLayout.ComputeTicks(800f, isBoss: true, bossPhaseTickCount: 3, MobDetailLod.FarSilhouette, ticks));

        // 6. Havuz sınırı güvencesi: hiçbir MaxHp değerinde 9 çentiği aşmaz ve kenar içine taşmaz
        float[] probeMaxHps = { 5f, 10f, 15f, 30f, 40f, 75f, 100f, 120f, 180f, 250f, 400f, 500f, 1200f };
        for (int i = 0; i < probeMaxHps.Length; i++)
        {
            int count = MobHpRulerLayout.ComputeTicks(probeMaxHps[i], isBoss: false, bossPhaseTickCount: 0, MobDetailLod.ClosePrecision, ticks);
            Assert.InRange(count, 0, MobHpRulerLayout.MaxPooledTicks);
            for (int t = 0; t < count; t++)
            {
                Assert.InRange(ticks[t].NormalizedPosition, 0.04f, 0.96f);
            }
        }
    }

    [Fact]
    public void ThreeTierDetailLod_TransitionsCleanlyByScaleAndReticleFocus()
    {
        Assert.Equal(MobDetailLod.ClosePrecision, MobVisibilityEvaluator.ResolveDetailLod(0.76f, isReticleTarget: false));
        Assert.Equal(MobDetailLod.ClosePrecision, MobVisibilityEvaluator.ResolveDetailLod(1.20f, isReticleTarget: false));
        Assert.Equal(MobDetailLod.MidTactical, MobVisibilityEvaluator.ResolveDetailLod(0.75f, isReticleTarget: false));
        Assert.Equal(MobDetailLod.MidTactical, MobVisibilityEvaluator.ResolveDetailLod(0.46f, isReticleTarget: false));
        Assert.Equal(MobDetailLod.FarSilhouette, MobVisibilityEvaluator.ResolveDetailLod(0.45f, isReticleTarget: false));
        Assert.Equal(MobDetailLod.FarSilhouette, MobVisibilityEvaluator.ResolveDetailLod(0.28f, isReticleTarget: false));

        // Nişangâh hedefi uzak mesafede bile ClosePrecision ayrıntı düzeyine yükselir
        Assert.Equal(MobDetailLod.ClosePrecision, MobVisibilityEvaluator.ResolveDetailLod(0.28f, isReticleTarget: true));

        MobVisibilityOptions opts = MobVisibilityOptions.Default;

        MobEvaluationResult closeMob = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, distanceSquared: 2.5f * 2.5f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark),
            in opts);
        MobEvaluationResult midMob = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, distanceSquared: 6.0f * 6.0f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark),
            in opts);
        MobEvaluationResult farMob = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, distanceSquared: 16.0f * 16.0f, cameraForwardDot: 0.80f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark),
            in opts);
        MobEvaluationResult farReticleMob = MobVisibilityEvaluator.Evaluate(
            new MobCandidateInput(MobCategory.Hostile, 80f, 100f, distanceSquared: 16.0f * 16.0f, cameraForwardDot: 0.995f, secondsSinceLastDamaged: 1f, speciesCode: CreatureCatalog.TypeShark),
            in opts);

        Assert.Equal(MobDetailLod.ClosePrecision, closeMob.DetailLod);
        Assert.Equal(MobDetailLod.MidTactical, midMob.DetailLod);
        Assert.Equal(MobDetailLod.FarSilhouette, farMob.DetailLod);
        Assert.Equal(MobDetailLod.ClosePrecision, farReticleMob.DetailLod);
    }
}
