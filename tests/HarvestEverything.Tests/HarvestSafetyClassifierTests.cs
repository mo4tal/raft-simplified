using System.Globalization;
using RaftSimplified.HarvestEverything.Core;
using Xunit;

namespace RaftSimplified.HarvestEverything.Tests;

public sealed class HarvestSafetyClassifierTests
{
    private static TargetInspectionSnapshot CreateBaseProp(
        string objectName = "Decorative_Prop",
        string parentName = "Decorations",
        string rootName = "Landmark_Island",
        string meshName = "",
        string materialName = "",
        string shaderName = "Standard",
        string tag = "Untagged",
        string layerName = "Default",
        float sizeX = 1.5f,
        float sizeY = 2.0f,
        float sizeZ = 1.5f,
        int rendererCount = 2,
        string[]? components = null) =>
        new()
        {
            TargetInstanceId = 1001,
            ObjectName = objectName,
            ParentName = parentName,
            RootName = rootName,
            HierarchyPath = $"{rootName}/{parentName}/{objectName}",
            Tag = tag,
            LayerName = layerName,
            MeshName = meshName,
            MaterialName = materialName,
            ShaderName = shaderName,
            IsActiveInHierarchy = true,
            HasSolidCollider = true,
            IsTriggerOnly = false,
            HasRenderer = rendererCount > 0,
            RendererCount = rendererCount,
            BoundsSizeX = sizeX,
            BoundsSizeY = sizeY,
            BoundsSizeZ = sizeZ,
            ComponentTypeNames = components ?? Array.Empty<string>(),
        };

    [Fact]
    public void Classify_NullOrInactiveTarget_IsRejected()
    {
        HarvestClassificationResult nullRes = HarvestSafetyClassifier.Classify(null);
        Assert.False(nullRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.NullOrInactive, nullRes.RejectReason);

        var inactive = new TargetInspectionSnapshot
        {
            ObjectName = "PalmTree_01",
            IsActiveInHierarchy = false,
            BoundsSizeX = 2f,
            BoundsSizeY = 8f,
            BoundsSizeZ = 2f,
        };

        HarvestClassificationResult inactiveRes = HarvestSafetyClassifier.Classify(inactive);
        Assert.False(inactiveRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.NullOrInactive, inactiveRes.RejectReason);
    }

    [Theory]
    [InlineData("Block_Foundation_Wood", "Default", "Untagged")]
    [InlineData("Block_Wall_Wood", "Block", "Untagged")]
    [InlineData("BlockCollisionConsolidator", "CollideWithBlock", "Untagged")]
    [InlineData("Storage_Small", "Default", "Untagged")]
    [InlineData("CookingStand_Smelter", "Default", "Untagged")]
    [InlineData("Cropplot_Large", "Default", "Untagged")]
    [InlineData("Plant", "Default", "Untagged")]
    [InlineData("ItemCollector", "Default", "Untagged")]
    [InlineData("Anchor_Stationary", "Default", "Untagged")]
    [InlineData("Reciever", "Default", "Untagged")]
    [InlineData("MotorWheel", "Default", "Untagged")]
    [InlineData("SteeringWheel", "Default", "Untagged")]
    [InlineData("WindTurbine", "Default", "Untagged")]
    [InlineData("Recycler", "Default", "Untagged")]
    [InlineData("ZiplineBase", "Default", "Untagged")]
    public void Classify_PlayerRaftBlocksAndMachines_AreAlwaysRejected(
        string componentName,
        string layerName,
        string tag)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: "Wood_Plank_Structure",
            layerName: layerName,
            tag: tag,
            components: new[] { componentName });

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.PlayerRaftHierarchy, res.RejectReason);
    }

    [Fact]
    public void Classify_LockedPivotOrRaftHierarchyFlag_RejectsEvenDecorativeLookingChild()
    {
        TargetInspectionSnapshot byRoot = CreateBaseProp(
            objectName: "Wooden_Crate_Deco",
            rootName: "LockedPivot");

        Assert.Equal(SafetyRejectReason.PlayerRaftHierarchy, HarvestSafetyClassifier.Classify(byRoot).RejectReason);

        var byFlag = new TargetInspectionSnapshot
        {
            ObjectName = "Wooden_Table",
            HasRaftOrBlockInHierarchy = true,
            BoundsSizeX = 1f,
            BoundsSizeY = 1f,
            BoundsSizeZ = 1f,
        };

        Assert.Equal(SafetyRejectReason.PlayerRaftHierarchy, HarvestSafetyClassifier.Classify(byFlag).RejectReason);
    }

    [Theory]
    [InlineData("Network_Player", "Player", "Player")]
    [InlineData("PersonController", "Default", "Untagged")]
    [InlineData("AI_NetworkBehaviour_Shark", "Default", "Untagged")]
    [InlineData("AI_NetworkBehaviour_Domestic", "Default", "Untagged")]
    [InlineData("AI_NetworkBehaviour_NPC", "Default", "Untagged")]
    [InlineData("Network_Entity_Redirect", "RemotePlayer", "Untagged")]
    [InlineData("NPC_Model", "Default", "Untagged")]
    public void Classify_PlayersAnimalsEnemiesAndNpcs_AreAlwaysRejected(
        string componentName,
        string layerName,
        string tag)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: "Wood_Dummy_Target",
            layerName: layerName,
            tag: tag,
            components: new[] { componentName });

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.PlayerOrLivingEntity, res.RejectReason);
    }

    [Theory]
    [InlineData("Snowmobile")]
    [InlineData("Elevator")]
    [InlineData("MeshPath_Zipline_Landmark")]
    [InlineData("ZiplinePlayer")]
    public void Classify_VehiclesAndTransports_AreRejected(string componentName)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: "Metal_Frame_01",
            components: new[] { componentName });

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.VehicleOrTransport, res.RejectReason);
    }

    [Theory]
    [InlineData("QuestInteractable", "Untagged", "Metal_Crate_01")]
    [InlineData("QuestEventBase", "Untagged", "Wooden_Door")]
    [InlineData("QuestItemPickup", "Untagged", "Scrap_Part")]
    [InlineData("NoteBookNotePickup", "Untagged", "Paper_Note")]
    [InlineData("Pickup_Specific_Blueprint", "Untagged", "Blueprint_Table")]
    [InlineData("CharacterUnlock", "Untagged", "Tala_Cage_Wood")]
    [InlineData("Keypad", "Untagged", "Tangaroa_Metal_Panel")]
    [InlineData("ClawChallengeLiftableObject", "Untagged", "Varuna_Cargo_Crate")]
    [InlineData("TapeChallenge", "Untagged", "Tangaroa_Electrical_Box")]
    [InlineData("Reactor_Challenge_Selene", "Untagged", "Temperance_Pipe")]
    [InlineData("WaterpumpChallenge", "Untagged", "Caravan_Metal_Pump")]
    [InlineData("PickupItem_Networked_CaravanRocket", "Untagged", "Rocket_Scrap_Tube")]
    [InlineData("QuestInteractable_VarunaPillar", "Untagged", "Concrete_Pillar_Boss")]
    [InlineData("QuestInteractable_VP_CraneLever", "Untagged", "Metal_Lever")]
    [InlineData("TradingPost", "Untagged", "Wooden_Stall")]
    [InlineData("VendingMachine", "Untagged", "Metal_Vending")]
    [InlineData("RaycastInteractable", "Untagged", "RelayStation_Box")]
    [InlineData("BoxCollider", "MacheteInteract", "Balboa_Vine_Barrier")]
    public void Classify_StoryQuestPuzzleBlueprintAndNpcObjects_AreProtected(
        string componentName,
        string tag,
        string objectName)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: objectName,
            tag: tag,
            components: new[] { componentName });

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.StoryOrQuestProtected, res.RejectReason);
    }

    [Theory]
    [InlineData("HarvestableTree", "Untagged", "Default")]
    [InlineData("PickupItem", "Untagged", "Item")]
    [InlineData("PickupChanneling", "Untagged", "Default")]
    [InlineData("TreasurePoint", "Untagged", "Default")]
    [InlineData("Container", "Untagged", "Default")]
    [InlineData("LandmarkEntitySpawner", "Untagged", "Default")]
    [InlineData("BoxCollider", "PickupHook", "Item")]
    public void Classify_VanillaHarvestablesAndLootPickups_AreLeftToVanilla(
        string componentName,
        string tag,
        string layerName)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: "Palm_Tree_Vanilla",
            tag: tag,
            layerName: layerName,
            components: new[] { componentName });

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.ExistingVanillaInteractiveOrLoot, res.RejectReason);
    }

    [Fact]
    public void Classify_WaterTriggersCamerasLightsAndUi_AreRejected()
    {
        TargetInspectionSnapshot water = CreateBaseProp(
            objectName: "Ocean_Surface_Mesh",
            layerName: "Water",
            shaderName: "UltimateWater/Ocean");
        Assert.Equal(SafetyRejectReason.WaterOrAtmosphereOrSystem, HarvestSafetyClassifier.Classify(water).RejectReason);

        var triggerOnly = new TargetInspectionSnapshot
        {
            ObjectName = "Wooden_Zone_Trigger",
            HasSolidCollider = false,
            IsTriggerOnly = true,
            BoundsSizeX = 4f,
            BoundsSizeY = 4f,
            BoundsSizeZ = 4f,
        };
        Assert.Equal(SafetyRejectReason.WaterOrAtmosphereOrSystem, HarvestSafetyClassifier.Classify(triggerOnly).RejectReason);

        TargetInspectionSnapshot lightObj = CreateBaseProp(
            objectName: "Lantern_Light_Rig",
            components: new[] { "Light" });
        Assert.Equal(SafetyRejectReason.WaterOrAtmosphereOrSystem, HarvestSafetyClassifier.Classify(lightObj).RejectReason);
    }

    [Fact]
    public void Classify_TerrainAndIslandGround_AreRejectedEvenWhenLargeStructuresAllowed()
    {
        var allowLarge = new HarvestSafetyOptions { AllowLargeStructures = true };

        TargetInspectionSnapshot terrainComp = CreateBaseProp(
            objectName: "Balboa_Terrain_01",
            sizeX: 10f,
            sizeY: 5f,
            sizeZ: 10f,
            components: new[] { "TerrainCollider" });
        Assert.Equal(
            SafetyRejectReason.PrimaryTerrainOrIslandGround,
            HarvestSafetyClassifier.Classify(terrainComp, allowLarge).RejectReason);

        TargetInspectionSnapshot groundKeyword = CreateBaseProp(
            objectName: "Island_Base_Rock_GroundMesh",
            sizeX: 8f,
            sizeY: 3f,
            sizeZ: 8f);
        Assert.Equal(
            SafetyRejectReason.PrimaryTerrainOrIslandGround,
            HarvestSafetyClassifier.Classify(groundKeyword, allowLarge).RejectReason);

        TargetInspectionSnapshot flatIslandFloorSlab = CreateBaseProp(
            objectName: "Stone_Platform_01",
            sizeX: 24f,
            sizeY: 2.5f,
            sizeZ: 24f);
        Assert.Equal(
            SafetyRejectReason.PrimaryTerrainOrIslandGround,
            HarvestSafetyClassifier.Classify(flatIslandFloorSlab, allowLarge).RejectReason);
    }

    [Fact]
    public void Classify_LargeDecorativeStructure_RespectsAllowLargeStructuresOption()
    {
        TargetInspectionSnapshot largeWreck = CreateBaseProp(
            objectName: "Abandoned_Wooden_Shack",
            sizeX: 17f,
            sizeY: 9f,
            sizeZ: 12f,
            rendererCount: 18);

        HarvestClassificationResult defaultRes = HarvestSafetyClassifier.Classify(
            largeWreck,
            new HarvestSafetyOptions { AllowLargeStructures = false });
        Assert.False(defaultRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.TooLargeStructure, defaultRes.RejectReason);

        HarvestClassificationResult allowedRes = HarvestSafetyClassifier.Classify(
            largeWreck,
            new HarvestSafetyOptions { AllowLargeStructures = true });
        Assert.True(allowedRes.IsHarvestable);
        Assert.Equal(HarvestMaterialKind.Wood, allowedRes.MaterialKind);
    }

    [Theory]
    [InlineData(0f, 2f, 2f)]
    [InlineData(2f, -1f, 2f)]
    [InlineData(float.NaN, 2f, 2f)]
    [InlineData(2f, float.PositiveInfinity, 2f)]
    [InlineData(2f, 2f, float.NegativeInfinity)]
    public void Classify_InvalidOrNonFiniteBounds_AreRejectedSafely(float sx, float sy, float sz)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: "SmallRock_01",
            sizeX: sx,
            sizeY: sy,
            sizeZ: sz);

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.False(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.InvalidOrMissingBounds, res.RejectReason);
    }

    [Theory]
    [InlineData("BigPalm02", "", "", HarvestMaterialKind.Wood, TreeSubSpecies.Palm)]
    [InlineData("PineTree_Big_01", "", "", HarvestMaterialKind.Wood, TreeSubSpecies.Pine)]
    [InlineData("BirchTree_Big", "", "", HarvestMaterialKind.Wood, TreeSubSpecies.Birch)]
    [InlineData("Mango_Tree_Deco", "", "", HarvestMaterialKind.Wood, TreeSubSpecies.Mango)]
    [InlineData("Banana_Palm_01", "", "", HarvestMaterialKind.Wood, TreeSubSpecies.Banana)]
    [InlineData("Deco_Bush_Fern_03", "", "", HarvestMaterialKind.Foliage, TreeSubSpecies.None)]
    [InlineData("Wooden_Crate_Closed", "", "", HarvestMaterialKind.Crate, TreeSubSpecies.None)]
    [InlineData("Wood_Barrel_Old", "", "", HarvestMaterialKind.Crate, TreeSubSpecies.None)]
    [InlineData("Rusted_Oil_Barrel", "", "", HarvestMaterialKind.Metal, TreeSubSpecies.None)]
    [InlineData("Corrugated_Scrap_Sheet", "", "", HarvestMaterialKind.Metal, TreeSubSpecies.None)]
    [InlineData("SmallBoulder04", "Rock_Granite_Mesh", "", HarvestMaterialKind.Stone, TreeSubSpecies.None)]
    [InlineData("Concrete_Rubble_02", "", "", HarvestMaterialKind.Stone, TreeSubSpecies.None)]
    [InlineData("Blue_Plastic_Tarp", "", "", HarvestMaterialKind.Plastic, TreeSubSpecies.None)]
    [InlineData("Broken_Window_Pane", "", "Glass_Transparent", HarvestMaterialKind.Glass, TreeSubSpecies.None)]
    public void Classify_EnvironmentalProps_MatchExpectedMaterialAndSubSpecies(
        string objectName,
        string meshName,
        string materialName,
        HarvestMaterialKind expectedMaterial,
        TreeSubSpecies expectedSubSpecies)
    {
        TargetInspectionSnapshot snapshot = CreateBaseProp(
            objectName: objectName,
            meshName: meshName,
            materialName: materialName,
            sizeX: 2.0f,
            sizeY: 3.0f,
            sizeZ: 2.0f);

        HarvestClassificationResult res = HarvestSafetyClassifier.Classify(snapshot);
        Assert.True(res.IsHarvestable);
        Assert.Equal(SafetyRejectReason.None, res.RejectReason);
        Assert.Equal(expectedMaterial, res.MaterialKind);
        Assert.Equal(expectedSubSpecies, res.SubSpecies);
        Assert.InRange(res.RecommendedHits, 2, 8);
    }

    [Fact]
    public void Classify_UnderTurkishCulture_DoesNotSufferFromTurkishIBug()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            TargetInspectionSnapshot ironPipe = CreateBaseProp(objectName: "IRON_PIPE_DEBRIS");
            Assert.Equal(HarvestMaterialKind.Metal, HarvestSafetyClassifier.Classify(ironPipe).MaterialKind);

            TargetInspectionSnapshot pineTree = CreateBaseProp(objectName: "PINE_TREE_BIG");
            HarvestClassificationResult pineRes = HarvestSafetyClassifier.Classify(pineTree);
            Assert.Equal(HarvestMaterialKind.Wood, pineRes.MaterialKind);
            Assert.Equal(TreeSubSpecies.Pine, pineRes.SubSpecies);

            TargetInspectionSnapshot windowPane = CreateBaseProp(objectName: "WINDOW_PANE_01");
            Assert.Equal(HarvestMaterialKind.Glass, HarvestSafetyClassifier.Classify(windowPane).MaterialKind);

            TargetInspectionSnapshot pickupItem = CreateBaseProp(
                objectName: "IRON_SCRAP",
                components: new[] { "PICKUPITEM" });
            Assert.Equal(
                SafetyRejectReason.ExistingVanillaInteractiveOrLoot,
                HarvestSafetyClassifier.Classify(pickupItem).RejectReason);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Classify_CustomUserIncludeAndExcludeKeywords_AreHonored()
    {
        var options = new HarvestSafetyOptions
        {
            CustomExcludedKeywords = HarvestSafetyClassifier.ParseKeywordCsv("sacred_totem, keep_intact"),
            CustomIncludedStoneKeywords = HarvestSafetyClassifier.ParseKeywordCsv("custom_monolith"),
        };

        TargetInspectionSnapshot excluded = CreateBaseProp(objectName: "Wooden_Sacred_Totem_01");
        Assert.Equal(
            SafetyRejectReason.ExcludedByUserKeyword,
            HarvestSafetyClassifier.Classify(excluded, options).RejectReason);

        TargetInspectionSnapshot customStone = CreateBaseProp(objectName: "Mystery_Custom_Monolith");
        HarvestClassificationResult customRes = HarvestSafetyClassifier.Classify(customStone, options);
        Assert.True(customRes.IsHarvestable);
        Assert.Equal(HarvestMaterialKind.Stone, customRes.MaterialKind);
    }

    [Fact]
    public void Classify_RealIslandScenePropsAndWreckRaftLandmark_AreHarvestableWhileRealPlayerRaftIsBlocked()
    {
        string[] allowedSceneProps =
        {
            "FL_Foundation1(Clone)",
            "FL_Pillar(Clone)",
            "Parabol_1(Clone)",
            "Coral_Big_01",
            "BigBoulder1_Low(Clone)",
        };

        foreach (string name in allowedSceneProps)
        {
            TargetInspectionSnapshot prop = CreateBaseProp(
                objectName: name,
                parentName: "Landmark_Props",
                rootName: "Landmark_CaravanIsland(Clone)",
                components: new[] { "RaftLandmark" });
            HarvestClassificationResult res = HarvestSafetyClassifier.Classify(prop);
            Assert.True(res.IsHarvestable, $"{name} hasat edilebilir olmalıydı; sebep: {res.RejectReason}");
        }

        TargetInspectionSnapshot realPlayerRaft = CreateBaseProp(
            objectName: "FL_Foundation1(Clone)",
            parentName: "Raft",
            rootName: "Raft",
            components: new[] { "Raft" });
        HarvestClassificationResult raftRes = HarvestSafetyClassifier.Classify(realPlayerRaft);
        Assert.False(raftRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.PlayerRaftHierarchy, raftRes.RejectReason);
    }

    [Fact]
    public void Classify_ExactIslandGroundPlanesAndProtectedSceneTags_AreRejected()
    {
        TargetInspectionSnapshot groundPlane = CreateBaseProp(objectName: "Plane", parentName: "Terrain", rootName: "Landmark_SmallIsland");
        HarvestClassificationResult planeRes = HarvestSafetyClassifier.Classify(groundPlane);
        Assert.False(planeRes.IsHarvestable);
        Assert.Equal(SafetyRejectReason.PrimaryTerrainOrIslandGround, planeRes.RejectReason);

        TargetInspectionSnapshot ladder = CreateBaseProp(objectName: "LadderMesh_01", tag: "Untagged");
        ladder.HitColliderTag = "Ladder";
        Assert.Equal(SafetyRejectReason.StoryOrQuestProtected, HarvestSafetyClassifier.Classify(ladder).RejectReason);

        TargetInspectionSnapshot bossPillar = CreateBaseProp(objectName: "BreakableLookalike", tag: "Varuna_Boss_Pillar");
        Assert.Equal(SafetyRejectReason.StoryOrQuestProtected, HarvestSafetyClassifier.Classify(bossPillar).RejectReason);

        TargetInspectionSnapshot airPillar = CreateBaseProp(objectName: "BubbleVent", tag: "AirPillar");
        Assert.Equal(SafetyRejectReason.StoryOrQuestProtected, HarvestSafetyClassifier.Classify(airPillar).RejectReason);
    }
}
