using System;
using System.Collections.Generic;
using RaftSimplified.HarvestEverything.Core;
using Xunit;

namespace RaftSimplified.HarvestEverything.Tests;

public sealed class HarvestV120FeaturesTests
{
    private static readonly HashSet<string> AllVerifiedRaftYieldItems = new(StringComparer.Ordinal)
    {
        "Plank",
        "Thatch",
        "Rope",
        "VineGoo",
        "Stone",
        "Clay",
        "Sand",
        "Dirt",
        "MetalOre",
        "CopperOre",
        "Scrap",
        "Bolt",
        "Hinge",
        "Nail",
        "Plastic",
        "Glass",
        "Seed_Palm",
        "Seed_Mango",
        "Seed_Banana",
        "Seed_Birch",
        "Seed_Pine",
        "Coconut",
        "Mango",
        "Banana",
    };

    private static TargetInspectionSnapshot CreateProp(
        string objectName = "Generic_Prop",
        string parentName = "Decorations",
        string rootName = "Landmark_CaravanIsland(Clone)",
        string meshName = "",
        string materialName = "",
        string shaderName = "Standard",
        string physicMaterialName = "",
        string layerName = "Default",
        bool isInsideLandmark = true,
        float sizeX = 1.6f,
        float sizeY = 1.8f,
        float sizeZ = 1.6f,
        int rendererCount = 2,
        string[]? additionalMeshes = null,
        string[]? additionalMaterials = null,
        string[]? additionalShaders = null,
        string[]? components = null) =>
        new()
        {
            TargetInstanceId = 5001,
            ObjectName = objectName,
            ParentName = parentName,
            RootName = rootName,
            HierarchyPath = $"{rootName}/{parentName}/{objectName}",
            Tag = "Untagged",
            LayerName = layerName,
            MeshName = meshName,
            MaterialName = materialName,
            ShaderName = shaderName,
            PhysicMaterialName = physicMaterialName,
            AdditionalMeshNames = additionalMeshes ?? Array.Empty<string>(),
            AdditionalMaterialNames = additionalMaterials ?? Array.Empty<string>(),
            AdditionalShaderNames = additionalShaders ?? Array.Empty<string>(),
            IsActiveInHierarchy = true,
            HasSolidCollider = true,
            IsTriggerOnly = false,
            HasRenderer = rendererCount > 0,
            RendererCount = rendererCount,
            IsInsideLandmark = isInsideLandmark,
            BoundsSizeX = sizeX,
            BoundsSizeY = sizeY,
            BoundsSizeZ = sizeZ,
            ComponentTypeNames = components ?? Array.Empty<string>(),
        };

    [Theory]
    [InlineData("Caravan_Tent_01", HarvestMaterialKind.Fabric, HarvestPropArchetype.FabricOrRope)]
    [InlineData("Market_Awning_Cloth", HarvestMaterialKind.Fabric, HarvestPropArchetype.FabricOrRope)]
    [InlineData("Beach_Hammock_02", HarvestMaterialKind.Fabric, HarvestPropArchetype.FabricOrRope)]
    [InlineData("Dock_Rope_Coil_01", HarvestMaterialKind.Fabric, HarvestPropArchetype.FabricOrRope)]
    [InlineData("Old_Mattress_Deco", HarvestMaterialKind.Fabric, HarvestPropArchetype.FabricOrRope)]
    [InlineData("Terracotta_Vase_03", HarvestMaterialKind.ClayAndCeramic, HarvestPropArchetype.ClayOrPottery)]
    [InlineData("Clay_Pot_Broken", HarvestMaterialKind.ClayAndCeramic, HarvestPropArchetype.ClayOrPottery)]
    [InlineData("Sandbag_Barrier_02", HarvestMaterialKind.ClayAndCeramic, HarvestPropArchetype.ClayOrPottery)]
    [InlineData("Wicker_Basket_Small", HarvestMaterialKind.ClayAndCeramic, HarvestPropArchetype.ClayOrPottery)]
    [InlineData("Hay_Bale_Dry", HarvestMaterialKind.ClayAndCeramic, HarvestPropArchetype.ClayOrPottery)]
    [InlineData("Tangaroa_Streetlamp_04", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    [InlineData("Control_Panel_Deco", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    [InlineData("Solar_Panel_Broken", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    [InlineData("Fuse_Box_Rusty", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    [InlineData("HVAC_Unit_02", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    [InlineData("Old_Monitor_CRT", HarvestMaterialKind.TechScrap, HarvestPropArchetype.TechScrap)]
    public void Classify_NewMaterialCategories_FabricClayAndTechScrap_MatchExpectedArchetypes(
        string objectName,
        HarvestMaterialKind expectedMaterial,
        HarvestPropArchetype expectedArchetype)
    {
        TargetInspectionSnapshot snapshot = CreateProp(objectName: objectName);
        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);

        Assert.True(res.IsHarvestable, $"{objectName} rejected: {res.RejectReason}");
        Assert.Equal(expectedMaterial, res.MaterialKind);
        Assert.Equal(expectedArchetype, res.Archetype);
        Assert.False(res.UsedSmartLandmarkFallback);
    }

    [Theory]
    [InlineData("Wooden_Wardrobe_01", HarvestMaterialKind.Wood, HarvestPropArchetype.WoodFurniture)]
    [InlineData("Wooden_Bench_Park", HarvestMaterialKind.Wood, HarvestPropArchetype.WoodFurniture)]
    [InlineData("Old_Fence_Post_02", HarvestMaterialKind.Wood, HarvestPropArchetype.WoodFence)]
    [InlineData("Fallen_Driftwood_Log", HarvestMaterialKind.Wood, HarvestPropArchetype.LogOrBranch)]
    [InlineData("Abandoned_Jetty_Wreck", HarvestMaterialKind.Wood, HarvestPropArchetype.DockOrWreck)]
    [InlineData("Bamboo_Cluster_02", HarvestMaterialKind.Foliage, HarvestPropArchetype.BambooOrReed)]
    [InlineData("Underwater_Seagrass_03", HarvestMaterialKind.Foliage, HarvestPropArchetype.SeaPlant)]
    [InlineData("Sea_Anemone_Red", HarvestMaterialKind.Foliage, HarvestPropArchetype.SeaPlant)]
    [InlineData("Desert_Cactus_Small", HarvestMaterialKind.Foliage, HarvestPropArchetype.BushOrFoliage)]
    [InlineData("Forest_Mushroom_Cluster", HarvestMaterialKind.Foliage, HarvestPropArchetype.BushOrFoliage)]
    [InlineData("Brain_Coral_Reef_02", HarvestMaterialKind.Stone, HarvestPropArchetype.CoralOrReef)]
    [InlineData("Rusty_Bicycle_01", HarvestMaterialKind.Metal, HarvestPropArchetype.VehicleWreck)]
    [InlineData("Shopping_Cart_Wreck", HarvestMaterialKind.Metal, HarvestPropArchetype.VehicleWreck)]
    [InlineData("Metal_Dumpster_01", HarvestMaterialKind.Metal, HarvestPropArchetype.ScrapMetal)]
    [InlineData("Road_Sign_Bent", HarvestMaterialKind.Metal, HarvestPropArchetype.ScrapMetal)]
    [InlineData("Propane_Canister_02", HarvestMaterialKind.Metal, HarvestPropArchetype.MetalBarrel)]
    [InlineData("Industrial_Valve_Pipe", HarvestMaterialKind.Metal, HarvestPropArchetype.PipeOrValve)]
    [InlineData("Floating_Lifebuoy_01", HarvestMaterialKind.Plastic, HarvestPropArchetype.BuoyOrTire)]
    [InlineData("Rubber_Tire_Old", HarvestMaterialKind.Plastic, HarvestPropArchetype.BuoyOrTire)]
    [InlineData("Traffic_Cone_Orange", HarvestMaterialKind.Plastic, HarvestPropArchetype.PlasticWaste)]
    [InlineData("Greenhouse_Glass_Panel", HarvestMaterialKind.Glass, HarvestPropArchetype.GlassOrWindow)]
    public void Classify_EnrichedWorldPropKeywords_MapToSpecificArchetypes(
        string objectName,
        HarvestMaterialKind expectedMaterial,
        HarvestPropArchetype expectedArchetype)
    {
        TargetInspectionSnapshot snapshot = CreateProp(objectName: objectName);
        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);

        Assert.True(res.IsHarvestable, $"{objectName} rejected: {res.RejectReason}");
        Assert.Equal(expectedMaterial, res.MaterialKind);
        Assert.Equal(expectedArchetype, res.Archetype);
    }

    [Fact]
    public void Classify_InspectsAdditionalRenderersMaterialsAndPhysicMaterial()
    {
        // Generic object name, identity sits on second child mesh/material
        TargetInspectionSnapshot multiMat = CreateProp(
            objectName: "Prop_Cluster_04",
            meshName: "Mesh_Base",
            materialName: "Default_Mat",
            additionalMeshes: new[] { "Mesh_Base_Trim", "Canopy_Fabric_LOD0" },
            additionalMaterials: new[] { "Mat_SharedAtlas", "Mat_Canvas_Cloth" },
            isInsideLandmark: false);

        HarvestClassificationResult clothRes = HarvestSafetyClassifier.Classify(multiMat);
        Assert.True(clothRes.IsHarvestable);
        Assert.Equal(HarvestMaterialKind.Fabric, clothRes.MaterialKind);
        Assert.Equal(HarvestPropArchetype.FabricOrRope, clothRes.Archetype);

        // Generic object name identified via Collider PhysicMaterial
        TargetInspectionSnapshot physicMatProp = CreateProp(
            objectName: "Generic_Chunk_12",
            physicMaterialName: "PM_Metal_Heavy",
            isInsideLandmark: false);

        HarvestClassificationResult metalRes = HarvestSafetyClassifier.Classify(physicMatProp);
        Assert.True(metalRes.IsHarvestable);
        Assert.Equal(HarvestMaterialKind.Metal, metalRes.MaterialKind);

        // Water shader on a secondary renderer MUST still reject for safety
        TargetInspectionSnapshot waterChild = CreateProp(
            objectName: "Wooden_Dock_01",
            shaderName: "Standard",
            additionalShaders: new[] { "UltimateWater/OceanSurface" });

        HarvestClassificationResult waterRes = HarvestSafetyClassifier.Classify(waterChild);
        Assert.False(waterRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.WaterOrAtmosphereOrSystem, waterRes.RejectReason);
    }

    [Fact]
    public void Classify_BoundedLandmarkSmartFallback_AcceptsCompactGenericPropsAndRejectsUnsafeTargets()
    {
        // Compact generic prop inside Landmark -> accepted via smart fallback
        TargetInspectionSnapshot compactProp = CreateProp(
            objectName: "Prop_07",
            layerName: "Debris",
            isInsideLandmark: true,
            sizeX: 1.5f,
            sizeY: 2.2f,
            sizeZ: 1.4f,
            rendererCount: 3);

        HarvestClassificationResult fallbackRes = HarvestSafetyClassifier.Classify(compactProp);
        Assert.True(fallbackRes.IsHarvestable);
        Assert.True(fallbackRes.UsedSmartLandmarkFallback);
        Assert.Equal(HarvestMaterialKind.Wood, fallbackRes.MaterialKind);

        // Squat generic boulder-like prop inside Landmark -> Stone
        TargetInspectionSnapshot squatProp = CreateProp(
            objectName: "Prop_19",
            layerName: "Default",
            isInsideLandmark: true,
            sizeX: 3.0f,
            sizeY: 1.8f,
            sizeZ: 2.6f,
            rendererCount: 2);

        HarvestClassificationResult stoneFallback = HarvestSafetyClassifier.Classify(squatProp);
        Assert.True(stoneFallback.IsHarvestable);
        Assert.True(stoneFallback.UsedSmartLandmarkFallback);
        Assert.Equal(HarvestMaterialKind.Stone, stoneFallback.MaterialKind);

        // Disabled via config -> rejected
        var disabledOpts = new HarvestSafetyOptions { EnableSmartLandmarkPropFallback = false };
        Assert.Equal(
            SafetyRejectReason.UnrecognizedMaterial,
            HarvestSafetyClassifier.Classify(compactProp, disabledOpts).RejectReason);

        // Outside Landmark -> rejected
        TargetInspectionSnapshot outsideLandmark = CreateProp(
            objectName: "Prop_07",
            isInsideLandmark: false);
        Assert.Equal(
            SafetyRejectReason.UnrecognizedMaterial,
            HarvestSafetyClassifier.Classify(outsideLandmark).RejectReason);

        // Flat ground slab inside Landmark -> rejected
        TargetInspectionSnapshot flatSlab = CreateProp(
            objectName: "Prop_Slab_01",
            isInsideLandmark: true,
            sizeX: 5.5f,
            sizeY: 0.30f,
            sizeZ: 5.0f,
            rendererCount: 1);
        Assert.Equal(
            SafetyRejectReason.UnrecognizedMaterial,
            HarvestSafetyClassifier.Classify(flatSlab).RejectReason);

        // Invisible Obstruction collider -> rejected by smart fallback
        TargetInspectionSnapshot obstruction = CreateProp(
            objectName: "Prop_Obstruction_01",
            layerName: "Obstruction",
            isInsideLandmark: true,
            sizeX: 2.0f,
            sizeY: 2.0f,
            sizeZ: 2.0f);
        Assert.Equal(
            SafetyRejectReason.UnrecognizedMaterial,
            HarvestSafetyClassifier.Classify(obstruction).RejectReason);

        // Too large volume (> 36m^3) -> rejected
        TargetInspectionSnapshot oversized = CreateProp(
            objectName: "Prop_Building_02",
            isInsideLandmark: true,
            sizeX: 4.5f,
            sizeY: 4.5f,
            sizeZ: 4.5f,
            rendererCount: 6);
        Assert.Equal(
            SafetyRejectReason.UnrecognizedMaterial,
            HarvestSafetyClassifier.Classify(oversized).RejectReason);

        // Story/Raft/Entity/Terrain/VanillaLoot remain 100% blocked even with fallback enabled
        TargetInspectionSnapshot storyGeneric = CreateProp(
            objectName: "Prop_07",
            isInsideLandmark: true,
            components: new[] { "QuestInteractable" });
        Assert.Equal(SafetyRejectReason.StoryOrQuestProtected, HarvestSafetyClassifier.Classify(storyGeneric).RejectReason);

        TargetInspectionSnapshot domesticLlama = CreateProp(
            objectName: "Bush_Wool_Lookalike",
            isInsideLandmark: true,
            components: new[] { "ResourceRegenerative" });
        Assert.Equal(SafetyRejectReason.PlayerOrLivingEntity, HarvestSafetyClassifier.Classify(domesticLlama).RejectReason);
    }

    [Fact]
    public void ToolTierScaling_And_ShearsAndHookCompatibility_WorkAsSpecified()
    {
        // Tool tier resolution from Raft ItemManager.Paths UniqueNames
        Assert.Equal(HarvestToolTier.Basic, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Axe_Stone"));
        Assert.Equal(HarvestToolTier.Basic, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Hook_Plastic"));
        Assert.Equal(HarvestToolTier.Standard, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Axe"));
        Assert.Equal(HarvestToolTier.Standard, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Hook_Scrap"));
        Assert.Equal(HarvestToolTier.Standard, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Machete"));
        Assert.Equal(HarvestToolTier.Standard, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Shovel"));
        Assert.Equal(HarvestToolTier.Standard, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Shear"));
        Assert.Equal(HarvestToolTier.Titanium, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Axe_Titanium"));
        Assert.Equal(HarvestToolTier.Titanium, HarvestYieldCalculator.ResolveToolTierFromUniqueName("Hook_Titanium"));

        // Hit power rules
        Assert.Equal(1, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Basic, HarvestMaterialKind.Wood, 5, true));
        Assert.Equal(2, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Standard, HarvestMaterialKind.Wood, 5, true));
        Assert.Equal(1, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Standard, HarvestMaterialKind.Wood, 2, true));
        Assert.Equal(1, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Standard, HarvestMaterialKind.Stone, 5, true));
        Assert.Equal(2, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Titanium, HarvestMaterialKind.Stone, 5, true));
        Assert.Equal(1, HarvestYieldCalculator.CalculateHitPower(HarvestToolKind.Axe, HarvestToolTier.Titanium, HarvestMaterialKind.Wood, 5, false));

        // Hook scrape intervals
        Assert.Equal(0.58f, HarvestYieldCalculator.GetHookScrapeIntervalSeconds(HarvestToolTier.Basic, true), 3);
        Assert.Equal(0.48f, HarvestYieldCalculator.GetHookScrapeIntervalSeconds(HarvestToolTier.Standard, true), 3);
        Assert.Equal(0.34f, HarvestYieldCalculator.GetHookScrapeIntervalSeconds(HarvestToolTier.Titanium, true), 3);
        Assert.Equal(0.55f, HarvestYieldCalculator.GetHookScrapeIntervalSeconds(HarvestToolTier.Titanium, false), 3);

        // Shears compatibility
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Foliage, ToolCompatibilityMode.AllHarvestTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Fabric, ToolCompatibilityMode.AllHarvestTools));
        Assert.False(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Stone, ToolCompatibilityMode.AllHarvestTools));
        Assert.False(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Metal, ToolCompatibilityMode.AllHarvestTools));
        Assert.False(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Foliage, ToolCompatibilityMode.AxeOnly));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shears, HarvestMaterialKind.Fabric, ToolCompatibilityMode.MaterialMatchedTools));

        // Hook & Shovel compatibility with new materials
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Hook, HarvestMaterialKind.TechScrap, ToolCompatibilityMode.MaterialMatchedTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Shovel, HarvestMaterialKind.ClayAndCeramic, ToolCompatibilityMode.MaterialMatchedTools));
        Assert.True(HarvestYieldCalculator.IsToolCompatible(HarvestToolKind.Machete, HarvestMaterialKind.Fabric, ToolCompatibilityMode.MaterialMatchedTools));
    }

    [Theory]
    [InlineData(HarvestMaterialKind.Fabric, "Rope")]
    [InlineData(HarvestMaterialKind.ClayAndCeramic, "Clay")]
    [InlineData(HarvestMaterialKind.TechScrap, "Scrap")]
    public void NewMaterialYieldPlans_UseVerifiedRaftItemNamesAndConserveLootWithTitaniumHitPower(
        HarvestMaterialKind material,
        string expectedPrimary)
    {
        for (uint seed = 1; seed <= 30; seed++)
        {
            uint s = seed * 6151u;
            IReadOnlyList<HarvestYieldEntry> totalPlan = HarvestYieldCalculator.BuildTotalYieldPlan(
                material,
                TreeSubSpecies.None,
                requiredHits: 5,
                yieldMultiplier: 1.0f,
                deterministicSeed: s);

            Assert.NotEmpty(totalPlan);
            Assert.Equal(expectedPrimary, totalPlan[0].ItemUniqueName);

            var expectedTotals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (HarvestYieldEntry entry in totalPlan)
            {
                Assert.Contains(entry.ItemUniqueName, AllVerifiedRaftYieldItems);
                Assert.True(entry.Amount > 0);
                expectedTotals[entry.ItemUniqueName] = expectedTotals.GetValueOrDefault(entry.ItemUniqueName) + entry.Amount;
            }

            // Simulate Titanium 2-power hits on a 5-hit prop (3 swings: 2 + 2 + 1) and confirm 0 loot lost!
            var tracker = new HarvestSessionTracker();
            HarvestClassificationResult classification = HarvestClassificationResult.Accepted(
                material,
                TreeSubSpecies.None,
                HarvestHudTextTable.GetDefaultArchetype(material, TreeSubSpecies.None),
                sanitizedVolume: 4.5f,
                recommendedHits: 5);

            var collectedTotals = new Dictionary<string, int>(StringComparer.Ordinal);
            int swings = 0;
            bool broken = false;
            while (!broken && swings < 10)
            {
                HarvestHitOutcome outcome = tracker.RegisterHit(
                    targetInstanceId: 900 + (int)seed,
                    classification: classification,
                    yieldMultiplier: 1.0f,
                    deterministicSeed: s,
                    nowSeconds: 10f + swings,
                    hitPower: 2);

                swings++;
                broken = outcome.IsBroken;
                foreach (HarvestYieldEntry e in outcome.GrantedItems)
                {
                    collectedTotals[e.ItemUniqueName] = collectedTotals.GetValueOrDefault(e.ItemUniqueName) + e.Amount;
                }
            }

            Assert.True(broken);
            Assert.Equal(3, swings);
            Assert.Equal(expectedTotals, collectedTotals);
        }
    }

    [Fact]
    public void HarvestHudTextTable_CoversAll27ArchetypesAndYieldPreviewsWithZeroAllocCaching()
    {
        HarvestPropArchetype[] archetypes = Enum.GetValues<HarvestPropArchetype>();
        Assert.True(archetypes.Length >= 27);

        foreach (HarvestPropArchetype arch in archetypes)
        {
            string trLabel = HarvestHudTextTable.GetArchetypeLabel(arch, isTurkish: true);
            string enLabel = HarvestHudTextTable.GetArchetypeLabel(arch, isTurkish: false);
            Assert.False(string.IsNullOrWhiteSpace(trLabel));
            Assert.False(string.IsNullOrWhiteSpace(enLabel));

            string r1 = HarvestHudTextTable.GetTargetReadout(arch, 3, 5, isTurkish: true);
            string r2 = HarvestHudTextTable.GetTargetReadout(arch, 3, 5, isTurkish: true);
            Assert.Same(r1, r2);
            Assert.Contains(trLabel, r1);
            Assert.Contains("3/5", r1);

            string e1 = HarvestHudTextTable.GetTargetReadout(arch, 2, 4, isTurkish: false);
            string e2 = HarvestHudTextTable.GetTargetReadout(arch, 2, 4, isTurkish: false);
            Assert.Same(e1, e2);
            Assert.Contains(enLabel, e1);
            Assert.Contains("2/4", e1);
        }

        foreach (HarvestMaterialKind mat in Enum.GetValues<HarvestMaterialKind>())
        {
            if (mat == HarvestMaterialKind.None)
            {
                Assert.Equal(string.Empty, HarvestHudTextTable.GetYieldPreview(mat, TreeSubSpecies.None, isTurkish: true));
                continue;
            }

            string yTr1 = HarvestHudTextTable.GetYieldPreview(mat, TreeSubSpecies.None, isTurkish: true);
            string yTr2 = HarvestHudTextTable.GetYieldPreview(mat, TreeSubSpecies.None, isTurkish: true);
            Assert.Same(yTr1, yTr2);
            Assert.False(string.IsNullOrWhiteSpace(yTr1));

            string yEn1 = HarvestHudTextTable.GetYieldPreview(mat, TreeSubSpecies.None, isTurkish: false);
            string yEn2 = HarvestHudTextTable.GetYieldPreview(mat, TreeSubSpecies.None, isTurkish: false);
            Assert.Same(yEn1, yEn2);
            Assert.False(string.IsNullOrWhiteSpace(yEn1));
        }

        Assert.Equal("Kalas · Hindistan Cevizi", HarvestHudTextTable.GetYieldPreview(HarvestMaterialKind.Wood, TreeSubSpecies.Palm, isTurkish: true));
        Assert.Equal("Plank · Coconut", HarvestHudTextTable.GetYieldPreview(HarvestMaterialKind.Wood, TreeSubSpecies.Palm, isTurkish: false));
        Assert.Equal("World Harvest: On", HarvestHudTextTable.GetModeToast(isEnabled: true, isTurkish: false));
        Assert.Equal("World Harvest: Off", HarvestHudTextTable.GetModeToast(isEnabled: false, isTurkish: false));
    }
}
