using System;
using System.Collections.Generic;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Oyuncunun kendi salını, canlı varlıkları, hikaye/görev nesnelerini ve ana ada zeminini
/// %100 koruyan; dekoratif çevre nesnelerini malzeme ve boyutlarına göre sınıflandıran saf C# motoru.
/// Tüm metin eşleşmeleri StringComparison.OrdinalIgnoreCase kullanır (Türkçe I/ı yerel ayarından etkilenmez).
/// </summary>
public static class HarvestSafetyClassifier
{
    private static readonly string[] RaftComponentPrefixes =
    {
        "Block",
        "RaftBounds",
        "RaftWeightManager",
        "RaftFollowParent",
        "Storage_Small",
        "CookingStand",
        "CookingPot",
        "CookingTable",
        "Cropplot",
        "Plant",
        "ItemCollector",
        "Anchor_Stationary",
        "Anchor_Throwable",
        "Reciever",
        "MotorWheel",
        "SteeringWheel",
        "Sail",
        "FuelTank",
        "BiofuelExtractor",
        "BatteryCharger",
        "WindTurbine",
        "Recycler",
        "Sprinkler",
        "WaterTank",
        "Pipe",
        "ZiplineBase",
        "BeeHive",
        "BirdsNest",
        "Scarecrow",
        "ResearchTable",
        "PaintMill",
        "Sign",
        "TrophyBoard",
        "Placeable_",
        "RemovePlaceables",
    };

    private static readonly string[] EntityComponentTokens =
    {
        "Network_Player",
        "PersonController",
        "PlayerAnimator",
        "PlayerItemManager",
        "AI_NetworkBehaviour",
        "AI_StateMachine",
        "AI_Statemachine",
        "AI_",
        "Network_Entity",
        "Object_AI",
        "NPC_Model",
        "NPCVisual",
        "Shark",
        "Seagull",
    };

    private static readonly string[] VehicleComponentTokens =
    {
        "Snowmobile",
        "Elevator",
        "MeshPath_Zipline",
        "ZiplinePlayer",
    };

    private static readonly string[] StoryComponentTokens =
    {
        "QuestEvent",
        "QuestInteractable",
        "QuestItem",
        "QuestListener",
        "NoteBook",
        "Pickup_Specific_Blueprint",
        "Pickup_Specific_CookingTableRecipe",
        "Pickup_Specific_MysteryPackage",
        "BlueprintComponent",
        "CharacterUnlock",
        "DialogueComponent",
        "Keypad",
        "Challenge",
        "Puzzle_",
        "TangaroaCockpitLaunch",
        "TangaroaBayDoor",
        "TradingPost",
        "VendingMachine",
        "VarunaBoss",
        "VarunaPillar",
        "UtopiaBoss",
        "LandmarkCaveEntrance",
        "InteractableButton",
        "RaycastInteractable",
        "LandmarkItem_Quest",
        "LandmarkItem_CharacterUnlock",
        "LandmarkItem_Keypad",
        "LandmarkItem_Elevator",
        "LandmarkItem_TradingPost",
        "LandmarkItem_VendingMachine",
        "LandmarkItem_TangaroaCockpitLaunch",
        "LandmarkItem_WaterLoggedHatch",
        "LandmarkItem_JusticeScale",
        "LandmarkItem_ClawChallenge",
        "LandmarkItem_ComputerChallenge",
        "LandmarkItem_StarChallenge",
        "LandmarkItem_FightChallenge",
        "LandmarkItem_ChallengePipe",
        "LandmarkItem_SnowmobileShed",
        "Landmark_WaterWell",
        "LandmarkItemWaterWell",
        "PickupChanneling_TelephoneAntenna",
        "PickupItem_Networked_CaravanRocket",
        "TriggerBoxAchievementUnlocker",
    };

    private static readonly string[] StoryHierarchyKeywords =
    {
        "quest",
        "blueprint",
        "notebook",
        "keycard",
        "keypad",
        "elevator",
        "zipline",
        "vendingmachine",
        "tradingpost",
        "relaystation",
        "cockpitlaunch",
        "varunaboss",
        "utopiaboss",
        "characterunlock",
        "clawchallenge",
        "tapechallenge",
        "laserchallenge",
        "reactor_challenge",
        "waterpumpchallenge",
        "coolingchallenge",
        "starchallenge",
        "justicescale",
        "cranelever",
        "cranecontrol",
        "boss_pillar",
        "puzzle_",
    };

    private static readonly string[] VanillaInteractiveComponentTokens =
    {
        "HarvestableTree",
        "PickupItem",
        "PickupChanneling",
        "TreasurePoint",
        "Container",
        "LandmarkItem_Container",
        "LandmarkItem_PickupItem",
        "LandmarkEntitySpawner",
    };

    private static readonly string[] SystemComponentTokens =
    {
        "Camera",
        "Light",
        "Canvas",
        "WaterInteractive",
        "StaticWaterInteraction",
        "DynamicWaterInteraction",
        "GlobalWaterInteraction",
        "Buoyancy",
        "ReflectionProbe",
        "EventSystem",
        "AudioListener",
    };

    private static readonly string[] SystemObjectKeywords =
    {
        "waterplane",
        "oceanplane",
        "ocean_surface",
        "skybox",
        "killbox",
        "killzone",
        "worldbound",
        "teleporttrigger",
        "blockingvolume",
        "triggervolume",
        "camera_rig",
    };

    private static readonly string[] ProtectedUnityTags =
    {
        "Player",
        "MacheteInteract",
        "Ladder",
        "Terrain",
        "TerrainID_SNOW",
        "TerrainID_ICE",
        "MeshCombine",
        "Varuna_Boss_Pillar",
        "Varuna_Boss_Wall",
        "AirPillar",
        "LaserTarget",
        "Volatile_Barrel",
        "NetworkSpawnPoint",
        "RespawnPointBed",
        "NotPickupable",
    };

    private static readonly string[] ExactGroundObjectNames =
    {
        "plane",
        "terrain",
        "ground",
        "water",
        "ocean",
        "sea",
        "collider_ground",
        "walkable",
    };

    private static readonly string[] TerrainGroundKeywords =
    {
        "terrain",
        "island_base",
        "islandbase",
        "ground_mesh",
        "groundmesh",
        "groundcollider",
        "ground_collider",
        "main_ground",
        "mainground",
        "seabed",
        "oceanfloor",
        "ocean_floor",
        "cave_shell",
        "caveshell",
        "mountain_base",
        "bedrock",
        "walkcollider",
        "island_collider",
        "cliff_base",
        "beach_ground",
        "underwater_ground",
    };

    private static readonly string[] GlassKeywords =
    {
        "glass",
        "window",
        "windshield",
        "windowpane",
        "mirror",
        "bottle_glass",
        "lantern_glass",
    };

    private static readonly string[] PlasticKeywords =
    {
        "plastic",
        "trash",
        "garbage",
        "tarp",
        "tarpaulin",
        "buoy",
        "float_deco",
        "jerrycan",
        "waterjug",
        "cooler",
        "tire",
        "tyre",
        "traffic_cone",
    };

    private static readonly string[] CrateKeywords =
    {
        "crate",
        "woodbox",
        "wood_box",
        "woodenbox",
        "wooden_box",
        "pallet",
        "cask",
        "woodbarrel",
        "wood_barrel",
        "wooden_barrel",
    };

    private static readonly string[] MetalKeywords =
    {
        "metal",
        "iron",
        "steel",
        "scrap",
        "pipe",
        "container",
        "cargo",
        "oil_drum",
        "oildrum",
        "metal_barrel",
        "fuel_barrel",
        "drum_metal",
        "forklift",
        "tractor",
        "airplane",
        "cockpit",
        "corrugated",
        "tin_sheet",
        "sheet_metal",
        "metal_sheet",
        "metalplate",
        "metal_plate",
        "metalpanel",
        "metal_panel",
        "wheelbarrow",
        "cabinet_metal",
        "locker",
        "chainlink",
        "fence_metal",
        "boiler",
        "streetlamp",
        "car_wreck",
        "truck_wreck",
        "vehicle_wreck",
        "generator_deco",
        "duct",
        "vent_metal",
        "rust",
        "parabol",
        "antenna",
        "satellite",
        "radar",
        "cable",
        "machinery",
        "engine",
        "girder",
        "railing",
    };

    private static readonly string[] StoneKeywords =
    {
        "rock",
        "stone",
        "boulder",
        "pebble",
        "cobble",
        "concrete",
        "brick",
        "masonry",
        "rubble",
        "cairn",
        "slate",
        "granite",
        "gravestone",
        "statue_stone",
        "pillar_stone",
        "cliff",
        "crag",
        "outcrop",
        "coral",
        "reef",
        "clam",
        "shell",
        "barnacle",
        "stalagmite",
    };

    private static readonly string[] FoliageKeywords =
    {
        "bush",
        "shrub",
        "fern",
        "bamboo",
        "reed",
        "cane",
        "ivy",
        "vine",
        "weed",
        "foliage",
        "sapling",
        "undergrowth",
        "hedge",
        "moss",
        "kelp",
        "seaweed",
        "plant",
        "flower_deco",
        "algae",
        "algea",
        "sponge",
    };

    private static readonly string[] WoodKeywords =
    {
        "wood",
        "tree",
        "plank",
        "timber",
        "lumber",
        "trunk",
        "stump",
        "branch",
        "palm",
        "pine",
        "birch",
        "fir",
        "mango",
        "banana",
        "mangrove",
        "spruce",
        "oak",
        "fence",
        "hut",
        "shack",
        "cabin",
        "shed",
        "dock",
        "pier",
        "beam",
        "scaffolding",
        "table",
        "chair",
        "bench",
        "stool",
        "shelf",
        "furniture",
        "wagon",
        "rowboat",
        "boat_wreck",
        "shipwreck",
        "wreck",
        "totem",
        "sign_wood",
        "log",
        "fl_foundation",
        "fl_pillar",
        "fl_roof",
        "fl_plank",
        "fl_plywood",
        "plywood",
        "stick",
        "wall",
        "roof",
        "pillar",
        "post",
        "board",
        "driftwood",
        "boathull",
        "boat_hull",
        "hull",
        "mast",
        "oar",
    };

    public static HarvestClassificationResult Classify(
        TargetInspectionSnapshot? snapshot,
        HarvestSafetyOptions? safetyOptions = null,
        HarvestBalanceOptions? balanceOptions = null)
    {
        if (snapshot == null || !snapshot.IsActiveInHierarchy)
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.NullOrInactive);
        }

        HarvestSafetyOptions safety = safetyOptions ?? new HarvestSafetyOptions();

        // 1. Oyuncunun kendi salı ve yerleştirilmiş blok/cihaz hiyerarşisi ASLA kırılamaz
        if (IsPlayerRaftOrPlacedObject(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.PlayerRaftHierarchy);
        }

        // 2. Oyuncular, yapay zeka yaratıkları, evcil hayvanlar ve NPC'ler ASLA kırılamaz
        if (IsPlayerOrLivingEntity(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.PlayerOrLivingEntity);
        }

        // 3. Araçlar, asansörler ve zipline hatları ASLA kırılamaz
        if (IsVehicleOrTransport(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.VehicleOrTransport);
        }

        // 4. Hikaye, görev, bulmaca, not defteri ve mavi kopya (Blueprint) nesneleri koruması
        if (safety.ProtectStoryObjects && IsStoryOrQuestProtected(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.StoryOrQuestProtected);
        }

        // 5. Vanilla zaten toplanabilen ağaçlar, eşyalar, sandıklar ve kazı noktaları
        if (IsVanillaInteractiveOrLoot(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.ExistingVanillaInteractiveOrLoot);
        }

        // 6. Su yüzeyi, gökyüzü, kameralar, ışıklar, UI ve salt tetikleyici (Trigger) alanlar
        if (IsWaterAtmosphereOrSystem(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.WaterOrAtmosphereOrSystem);
        }

        // 7. Ana ada Terrain / yürüyüş zemini koruması (oyuncunun boşluğa düşmesini %100 engeller)
        if (IsPrimaryTerrainOrGroundByIdentity(snapshot))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.PrimaryTerrainOrIslandGround);
        }

        // 8. Fiziksel çarpıştırıcı, görünür mesh ve geçerli sınır (Bounds) doğrulaması
        if (!snapshot.HasSolidCollider ||
            !snapshot.HasRenderer ||
            snapshot.RendererCount <= 0 ||
            !HarvestYieldCalculator.TrySanitizeBounds(
                snapshot.BoundsSizeX,
                snapshot.BoundsSizeY,
                snapshot.BoundsSizeZ,
                out float sizeX,
                out float sizeY,
                out float sizeZ,
                out float sanitizedVolume))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.InvalidOrMissingBounds);
        }

        // 9. Geometrik ada tabanı / dev kaya kütlesi koruması (AllowLargeStructures açık olsa bile!)
        float maxHorizontal = Math.Max(sizeX, sizeZ);
        float footprintArea = sizeX * sizeZ;
        if (maxHorizontal > 48f ||
            footprintArea > 700f ||
            sanitizedVolume > 4000f ||
            (sizeX >= 18f && sizeZ >= 18f && sizeY <= 4.5f))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.PrimaryTerrainOrIslandGround);
        }

        // 10. Kullanıcı tanımlı hariç tutma anahtar kelimeleri
        if (MatchesUserKeywordList(snapshot, safety.CustomExcludedKeywords))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.ExcludedByUserKeyword);
        }

        // 11. Malzeme ve ağaç alt türü tespiti
        HarvestMaterialKind material = DetectMaterialKind(snapshot, safety, out TreeSubSpecies subSpecies);
        if (material == HarvestMaterialKind.None)
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.UnrecognizedMaterial);
        }

        // 12. Yapı büyüklüğü ve birleşik orman/bina grubu sınır kontrolü
        bool isTreeLike = material == HarvestMaterialKind.Wood &&
                          (subSpecies != TreeSubSpecies.None ||
                           ContainsAnyIdentity(snapshot, "tree", "palm", "pine", "birch", "fir", "mangrove"));

        if (!IsWithinStructureSizeLimits(
                sizeX,
                sizeY,
                sizeZ,
                sanitizedVolume,
                snapshot.RendererCount,
                isTreeLike,
                safety.AllowLargeStructures))
        {
            return HarvestClassificationResult.Rejected(SafetyRejectReason.TooLargeStructure);
        }

        int recommendedHits = HarvestYieldCalculator.CalculateRequiredHits(
            material,
            sanitizedVolume,
            balanceOptions);

        return HarvestClassificationResult.Accepted(
            material,
            subSpecies,
            sanitizedVolume,
            recommendedHits);
    }

    private static bool IsPlayerRaftOrPlacedObject(TargetInspectionSnapshot s)
    {
        if (s.HasRaftOrBlockInHierarchy)
        {
            return true;
        }

        if (EqualsIgnoreCase(s.LayerName, "Block") ||
            EqualsIgnoreCase(s.LayerName, "BuildQuad") ||
            EqualsIgnoreCase(s.LayerName, "CollideWithBlock"))
        {
            return true;
        }

        if (EqualsIgnoreCase(s.RootName, "Raft") ||
            ContainsIgnoreCase(s.RootName, "LockedPivot") ||
            ContainsIgnoreCase(s.RootName, "RaftFollowParent") ||
            ContainsIgnoreCase(s.HierarchyPath, "LockedPivot") ||
            ContainsIgnoreCase(s.HierarchyPath, "BlockCreator") ||
            ContainsIgnoreCase(s.ObjectName, "BlockCollisionConsolidator"))
        {
            return true;
        }

        if (HasAnyExactComponentToken(s.ComponentTypeNames, "Raft"))
        {
            return true;
        }

        return HasAnyComponentToken(s.ComponentTypeNames, RaftComponentPrefixes, exactOrPrefix: true);
    }

    public static bool IsProtectedUnityTag(string? tag)
    {
        if (string.IsNullOrEmpty(tag) || string.Equals(tag, "Untagged", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        for (int i = 0; i < ProtectedUnityTags.Length; i++)
        {
            if (EqualsIgnoreCase(tag, ProtectedUnityTags[i]))
            {
                return true;
            }
        }

        return ContainsIgnoreCase(tag, "Quest") ||
               ContainsIgnoreCase(tag, "Terrain") ||
               ContainsIgnoreCase(tag, "Varuna_Boss");
    }

    private static bool HasAnyExactComponentToken(IReadOnlyList<string>? componentNames, string targetToken)
    {
        if (componentNames == null || componentNames.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < componentNames.Count; i++)
        {
            if (EqualsIgnoreCase(componentNames[i], targetToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPlayerOrLivingEntity(TargetInspectionSnapshot s)
    {
        if (s.HasPlayerOrAiInHierarchy)
        {
            return true;
        }

        if (EqualsIgnoreCase(s.Tag, "Player") ||
            EqualsIgnoreCase(s.LayerName, "Player") ||
            EqualsIgnoreCase(s.LayerName, "RemotePlayer"))
        {
            return true;
        }

        return HasAnyComponentToken(s.ComponentTypeNames, EntityComponentTokens, exactOrPrefix: false);
    }

    private static bool IsVehicleOrTransport(TargetInspectionSnapshot s)
    {
        if (s.HasVehicleInHierarchy)
        {
            return true;
        }

        return HasAnyComponentToken(s.ComponentTypeNames, VehicleComponentTokens, exactOrPrefix: false);
    }

    private static bool IsStoryOrQuestProtected(TargetInspectionSnapshot s)
    {
        if (s.HasStoryOrQuestInHierarchy)
        {
            return true;
        }

        if (IsProtectedUnityTag(s.Tag) || IsProtectedUnityTag(s.HitColliderTag))
        {
            return true;
        }

        if (HasAnyComponentToken(s.ComponentTypeNames, StoryComponentTokens, exactOrPrefix: false))
        {
            return true;
        }

        for (int i = 0; i < StoryHierarchyKeywords.Length; i++)
        {
            string kw = StoryHierarchyKeywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.HierarchyPath, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsVanillaInteractiveOrLoot(TargetInspectionSnapshot s)
    {
        if (s.HasVanillaHarvestOrLootInHierarchy)
        {
            return true;
        }

        if (EqualsIgnoreCase(s.Tag, "PickupHook") ||
            EqualsIgnoreCase(s.HitColliderTag, "PickupHook") ||
            EqualsIgnoreCase(s.LayerName, "Item") ||
            EqualsIgnoreCase(s.LayerName, "DropItem") ||
            EqualsIgnoreCase(s.LayerName, "RaycastInteractable"))
        {
            return true;
        }

        return HasAnyComponentToken(s.ComponentTypeNames, VanillaInteractiveComponentTokens, exactOrPrefix: false);
    }

    private static bool IsWaterAtmosphereOrSystem(TargetInspectionSnapshot s)
    {
        if (s.IsTriggerOnly || s.HasCameraLightOrUiInHierarchy)
        {
            return true;
        }

        if (EqualsIgnoreCase(s.LayerName, "Water") ||
            EqualsIgnoreCase(s.LayerName, "TransparentFX") ||
            EqualsIgnoreCase(s.LayerName, "UI") ||
            EqualsIgnoreCase(s.LayerName, "HandCamera") ||
            EqualsIgnoreCase(s.LayerName, "Ignore Raycast"))
        {
            return true;
        }

        if (HasAnyComponentToken(s.ComponentTypeNames, SystemComponentTokens, exactOrPrefix: false))
        {
            return true;
        }

        if (ContainsIgnoreCase(s.ShaderName, "Water") ||
            ContainsIgnoreCase(s.ShaderName, "Ocean") ||
            ContainsIgnoreCase(s.ShaderName, "Skybox"))
        {
            return true;
        }

        for (int i = 0; i < SystemObjectKeywords.Length; i++)
        {
            string kw = SystemObjectKeywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPrimaryTerrainOrGroundByIdentity(TargetInspectionSnapshot s)
    {
        if (s.HasTerrainComponent)
        {
            return true;
        }

        for (int i = 0; i < s.ComponentTypeNames.Count; i++)
        {
            string comp = s.ComponentTypeNames[i];
            if (EqualsIgnoreCase(comp, "Terrain") ||
                EqualsIgnoreCase(comp, "TerrainCollider") ||
                EqualsIgnoreCase(comp, "ValidTerrainPointGenerator"))
            {
                return true;
            }
        }

        for (int i = 0; i < ExactGroundObjectNames.Length; i++)
        {
            if (EqualsIgnoreCase(s.ObjectName, ExactGroundObjectNames[i]))
            {
                return true;
            }
        }

        for (int i = 0; i < TerrainGroundKeywords.Length; i++)
        {
            string kw = TerrainGroundKeywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithinStructureSizeLimits(
        float sizeX,
        float sizeY,
        float sizeZ,
        float volume,
        int rendererCount,
        bool isTreeLike,
        bool allowLargeStructures)
    {
        float maxHorizontal = Math.Max(sizeX, sizeZ);

        if (allowLargeStructures)
        {
            return rendererCount <= 80 &&
                   maxHorizontal <= 34f &&
                   sizeY <= 38f &&
                   volume <= 3200f;
        }

        if (isTreeLike)
        {
            return rendererCount <= 36 &&
                   maxHorizontal <= 24f &&
                   sizeY <= 32f &&
                   volume <= 950f;
        }

        return rendererCount <= 36 &&
               maxHorizontal <= 14f &&
               sizeY <= 14f &&
               volume <= 650f;
    }

    private static HarvestMaterialKind DetectMaterialKind(
        TargetInspectionSnapshot s,
        HarvestSafetyOptions safety,
        out TreeSubSpecies subSpecies)
    {
        subSpecies = DetectTreeSubSpecies(s);

        // Kullanıcı tanımlı özel anahtar kelimeler önce kontrol edilir
        if (MatchesUserKeywordList(s, safety.CustomIncludedMetalKeywords))
        {
            return HarvestMaterialKind.Metal;
        }

        if (MatchesUserKeywordList(s, safety.CustomIncludedStoneKeywords))
        {
            return HarvestMaterialKind.Stone;
        }

        if (MatchesUserKeywordList(s, safety.CustomIncludedWoodKeywords))
        {
            return HarvestMaterialKind.Wood;
        }

        // Cam / Pencere
        if (MatchesAnyKeyword(s, GlassKeywords))
        {
            return HarvestMaterialKind.Glass;
        }

        // Plastik / Atık / Şamandıra / Branda
        if (MatchesAnyKeyword(s, PlasticKeywords))
        {
            return HarvestMaterialKind.Plastic;
        }

        // Genel "barrel" ayrımı: metal/yakıt varili -> Metal, ahşap/fıçı varil -> Crate
        if (ContainsAnyIdentity(s, "barrel"))
        {
            if (ContainsAnyIdentity(s, "metal", "oil", "fuel", "rust", "iron", "steel", "gas"))
            {
                return HarvestMaterialKind.Metal;
            }

            return HarvestMaterialKind.Crate;
        }

        // Ahşap Kasa / Palet / Fıçı
        if (MatchesAnyKeyword(s, CrateKeywords))
        {
            return HarvestMaterialKind.Crate;
        }

        // Metal / Hurda / Boru / Konteyner / Araç Enkazı
        if (MatchesAnyKeyword(s, MetalKeywords))
        {
            return HarvestMaterialKind.Metal;
        }

        // Kaya / Taş / Beton / Tuğla
        if (MatchesAnyKeyword(s, StoneKeywords))
        {
            return HarvestMaterialKind.Stone;
        }

        // Ağaç alt türü açıkça eşleştiyse ve çalı değilse doğrudan Ahşap kabul edilir
        if (subSpecies != TreeSubSpecies.None && !ContainsAnyIdentity(s, "bush", "shrub", "fern", "weed"))
        {
            return HarvestMaterialKind.Wood;
        }

        // Çalı / Bitki / Bambu / Sarmaşık
        if (MatchesAnyKeyword(s, FoliageKeywords))
        {
            return HarvestMaterialKind.Foliage;
        }

        // Ağaç / Ahşap / Çit / Kulübe / İskele / Enkaz
        if (MatchesAnyKeyword(s, WoodKeywords))
        {
            return HarvestMaterialKind.Wood;
        }

        // Tag "Tree" olan dekoratif sahne nesneleri
        if (EqualsIgnoreCase(s.Tag, "Tree"))
        {
            return HarvestMaterialKind.Wood;
        }

        return HarvestMaterialKind.None;
    }

    private static TreeSubSpecies DetectTreeSubSpecies(TargetInspectionSnapshot s)
    {
        if (ContainsAnyIdentity(s, "banana"))
        {
            return TreeSubSpecies.Banana;
        }

        if (ContainsAnyIdentity(s, "mango"))
        {
            return TreeSubSpecies.Mango;
        }

        if (ContainsAnyIdentity(s, "palm", "coconut"))
        {
            return TreeSubSpecies.Palm;
        }

        if (ContainsAnyIdentity(s, "birch"))
        {
            return TreeSubSpecies.Birch;
        }

        if (ContainsAnyIdentity(s, "pine", "fir", "spruce"))
        {
            return TreeSubSpecies.Pine;
        }

        return TreeSubSpecies.None;
    }

    private static bool MatchesUserKeywordList(TargetInspectionSnapshot s, IReadOnlyList<string>? keywords)
    {
        if (keywords == null || keywords.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < keywords.Count; i++)
        {
            string kw = keywords[i];
            if (string.IsNullOrWhiteSpace(kw))
            {
                continue;
            }

            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw) ||
                ContainsIgnoreCase(s.MaterialName, kw) ||
                ContainsIgnoreCase(s.HierarchyPath, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesAnyKeyword(TargetInspectionSnapshot s, string[] keywords)
    {
        for (int i = 0; i < keywords.Length; i++)
        {
            string kw = keywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw) ||
                ContainsIgnoreCase(s.MaterialName, kw) ||
                ContainsIgnoreCase(s.ShaderName, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsAnyIdentity(TargetInspectionSnapshot s, params string[] keywords)
    {
        for (int i = 0; i < keywords.Length; i++)
        {
            string kw = keywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw) ||
                ContainsIgnoreCase(s.MaterialName, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAnyComponentToken(
        IReadOnlyList<string>? componentNames,
        string[] tokens,
        bool exactOrPrefix)
    {
        if (componentNames == null || componentNames.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < componentNames.Count; i++)
        {
            string comp = componentNames[i];
            if (string.IsNullOrEmpty(comp))
            {
                continue;
            }

            for (int j = 0; j < tokens.Length; j++)
            {
                string token = tokens[j];
                if (exactOrPrefix)
                {
                    if (comp.StartsWith(token, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                else if (ContainsIgnoreCase(comp, token))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static IReadOnlyList<string> ParseKeywordCsv(string? rawCsv)
    {
        if (string.IsNullOrWhiteSpace(rawCsv))
        {
            return Array.Empty<string>();
        }

        string[] parts = rawCsv!.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        var clean = new List<string>(parts.Length);
        for (int i = 0; i < parts.Length; i++)
        {
            string trimmed = parts[i].Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            bool exists = false;
            for (int j = 0; j < clean.Count; j++)
            {
                if (string.Equals(clean[j], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                clean.Add(trimmed);
            }
        }

        return clean.Count > 0 ? clean.ToArray() : Array.Empty<string>();
    }

    public static bool ContainsIgnoreCase(string? haystack, string needle) =>
        !string.IsNullOrEmpty(haystack) &&
        !string.IsNullOrEmpty(needle) &&
        haystack!.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    public static bool EqualsIgnoreCase(string? left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
