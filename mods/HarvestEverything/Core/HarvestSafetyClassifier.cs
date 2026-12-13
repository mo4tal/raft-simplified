using System;
using System.Collections.Generic;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Oyuncunun kendi salını, canlı varlıkları, hikaye/görev nesnelerini ve ana ada zeminini
/// %100 koruyan; dekoratif çevre nesnelerini malzeme, arketip ve boyutlarına göre sınıflandıran saf C# motoru.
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
        "ResourceRegenerative",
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
        "windscreen",
        "windowpane",
        "mirror",
        "bottle_glass",
        "lantern_glass",
        "skylight",
        "porthole",
        "aquarium_glass",
        "display_case",
        "showcase",
        "vitrine",
        "greenhouse_glass",
        "glass_panel",
        "glass_wall",
        "glass_door",
        "dome_glass",
        "sunroof",
        "jar_deco",
        "wine_bottle",
        "flask",
        "beaker",
        "lightbulb",
    };

    private static readonly string[] PlasticKeywords =
    {
        "plastic",
        "trash",
        "garbage",
        "tarp",
        "tarpaulin",
        "buoy",
        "lifebuoy",
        "life_buoy",
        "life_ring",
        "liferaft",
        "float_deco",
        "floatie",
        "inflatable",
        "jerrycan",
        "waterjug",
        "cooler",
        "icebox",
        "tire",
        "tyre",
        "traffic_cone",
        "trafficcone",
        "road_cone",
        "pylon",
        "milk_crate",
        "crate_plastic",
        "bin_plastic",
        "bucket_deco",
        "tub_plastic",
        "barrel_plastic",
        "drum_plastic",
        "fender_boat",
        "bottle_plastic",
        "container_plastic",
        "pvc",
        "hose",
        "tubing",
        "chair_plastic",
        "table_plastic",
        "stool_plastic",
        "pot_plastic",
        "trashbag",
        "trash_bag",
        "garbage_bag",
        "waste_pile",
        "surfboard_deco",
        "sled_plastic",
        "barrier_plastic",
        "kayak_plastic",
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
        "keg",
        "woodbarrel",
        "wood_barrel",
        "wooden_barrel",
        "winebarrel",
        "wine_barrel",
        "supplybox",
        "supply_box",
        "ammobox",
        "footlocker",
        "chest_deco",
        "tub_wood",
        "shipping_crate",
        "cargo_crate",
        "fruit_crate",
        "fish_crate",
    };

    private static readonly string[] TechScrapKeywords =
    {
        "radio_deco",
        "monitor",
        "screen_deco",
        "crt",
        "television",
        "tv_deco",
        "controlpanel",
        "control_panel",
        "switchboard",
        "fusebox",
        "fuse_box",
        "breakerbox",
        "junctionbox",
        "streetlamp",
        "streetlight",
        "lamppost",
        "lamp_post",
        "appliance",
        "fridge_deco",
        "washingmachine",
        "microwave",
        "stove_deco",
        "oven_deco",
        "solar_deco",
        "solarpanel",
        "solar_panel",
        "generator_deco",
        "hvac",
        "ac_unit",
        "aircon",
        "radiator",
        "transformer",
        "speaker",
        "server_rack",
        "computer_deco",
        "keyboard",
        "printer",
        "fan_deco",
        "ventilation",
        "turbine_deco",
        "camera_deco",
        "projector",
        "battery_deco",
        "circuit",
        "wire_spool",
        "wirespool",
        "neon_sign",
        "electrical",
        "electronic",
        "console_deco",
        "radar_deco",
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
        "drum",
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
        "car_wreck",
        "truck_wreck",
        "vehicle_wreck",
        "bus_wreck",
        "van_wreck",
        "car_body",
        "chassis",
        "fender",
        "bumper",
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
        "guardrail",
        "handrail",
        "bike",
        "bicycle",
        "motorcycle",
        "scooter",
        "cart",
        "shopping_cart",
        "trolley",
        "handtruck",
        "dolly",
        "dumpster",
        "trashcan",
        "trash_can",
        "garbage_can",
        "bin_metal",
        "roadsign",
        "road_sign",
        "stopsign",
        "street_sign",
        "traffic_sign",
        "canister",
        "propane",
        "gas_tank",
        "gastank",
        "cylinder_metal",
        "scaffold",
        "catwalk",
        "grate",
        "grating",
        "grid_metal",
        "chain",
        "anchor_deco",
        "pontoon",
        "barricade_metal",
        "bollard",
        "truss",
        "ibeam",
        "rebar",
        "barbed_wire",
        "gate_metal",
        "hatch_deco",
        "valve",
        "flange",
        "manifold",
        "tank_metal",
        "silo",
        "chimney_metal",
        "exhaust",
        "muffler",
        "boat_metal",
        "barge",
        "crane_deco",
        "hoist",
        "winch_deco",
        "pulley",
        "gear_deco",
        "toolbox",
        "mailbox",
        "hydrant",
        "fire_hydrant",
        "bench_metal",
        "chair_metal",
        "table_metal",
        "bed_metal",
        "shelf_metal",
        "rack_metal",
        "cage_deco",
        "sign_metal",
        "oilcan",
    };

    private static readonly string[] ClayAndCeramicKeywords =
    {
        "pottery",
        "terracotta",
        "ceramic",
        "claypot",
        "clay_pot",
        "flowerpot",
        "flower_pot",
        "vase",
        "urn",
        "amphora",
        "jug_clay",
        "planter",
        "rooftile",
        "roof_tile",
        "tile_clay",
        "tiles_deco",
        "sandbag",
        "sand_bag",
        "mudpile",
        "mud_pile",
        "mudmound",
        "anthill",
        "termite",
        "wicker",
        "rattan",
        "basket",
        "haybale",
        "hay_bale",
        "strawbale",
        "straw_bale",
        "haystack",
        "adobe",
        "porcelain",
        "crock",
        "bowl_deco",
        "mug_deco",
        "plate_deco",
        "clay_pile",
        "clay_jug",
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
        "basalt",
        "limestone",
        "sandstone",
        "obsidian",
        "marble",
        "shale",
        "gravel",
        "scree",
        "cinderblock",
        "cinder_block",
        "gravestone",
        "statue_stone",
        "pillar_stone",
        "pillar_concrete",
        "column",
        "pedestal",
        "obelisk",
        "monolith",
        "arch_stone",
        "ruin",
        "ruins",
        "stonewall",
        "wall_stone",
        "brickwall",
        "chimney",
        "hearth",
        "fireplace_deco",
        "fountain_deco",
        "bench_stone",
        "table_stone",
        "cliff",
        "crag",
        "outcrop",
        "coral",
        "reef",
        "brain_coral",
        "tube_coral",
        "elkhorn",
        "clam",
        "shell",
        "oyster_cluster",
        "barnacle",
        "stalagmite",
        "stalactite",
        "iceblock",
        "ice_chunk",
        "glacier_chunk",
    };

    private static readonly string[] FabricKeywords =
    {
        "tent",
        "awning",
        "canopy",
        "hammock",
        "cloth",
        "fabric",
        "canvas",
        "sail_deco",
        "sails_deco",
        "curtain",
        "drape",
        "rug",
        "carpet",
        "sack",
        "burlap",
        "bag_deco",
        "bags_deco",
        "net_deco",
        "nets_deco",
        "fishingnet",
        "fishing_net",
        "rope_coil",
        "ropecoil",
        "ropepile",
        "rope_pile",
        "flag_deco",
        "flags_deco",
        "banner",
        "pennant",
        "umbrella",
        "parasol",
        "cushion",
        "pillow",
        "mattress",
        "bedroll",
        "sleepingbag",
        "sleeping_bag",
        "towel",
        "blanket",
        "laundry",
        "clothesline",
        "tapestry",
    };

    private static readonly string[] FoliageKeywords =
    {
        "bush",
        "shrub",
        "fern",
        "bamboo",
        "reed",
        "cane",
        "cattail",
        "bulrush",
        "ivy",
        "vine",
        "weed",
        "foliage",
        "sapling",
        "undergrowth",
        "hedge",
        "moss",
        "lichen",
        "kelp",
        "seaweed",
        "seagrass",
        "sea_grass",
        "anemone",
        "sea_anemone",
        "seafan",
        "sea_fan",
        "sea_fern",
        "plant",
        "flower_deco",
        "algae",
        "algea",
        "sponge",
        "cactus",
        "cacti",
        "succulent",
        "agave",
        "aloe",
        "mushroom",
        "fungi",
        "toadstool",
        "lilypad",
        "palmfrond",
        "frond",
        "bramble",
        "thorn",
        "thicket",
        "clover",
        "tallgrass",
        "tumbleweed",
        "potted_plant",
        "houseplant",
        "herb_deco",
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
        "root",
        "roots",
        "deadwood",
        "firewood",
        "woodpile",
        "logpile",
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
        "palisade",
        "barricade",
        "hut",
        "shack",
        "cabin",
        "shed",
        "outhouse",
        "doghouse",
        "birdhouse",
        "gazebo",
        "pergola",
        "dock",
        "pier",
        "jetty",
        "piling",
        "beam",
        "rafter",
        "joist",
        "scaffolding",
        "table",
        "chair",
        "bench",
        "stool",
        "shelf",
        "bookshelf",
        "bookcase",
        "wardrobe",
        "cupboard",
        "dresser",
        "cabinet",
        "desk",
        "counter",
        "bedframe",
        "bed_deco",
        "bunk",
        "furniture",
        "wagon",
        "rowboat",
        "canoe",
        "kayak",
        "dinghy",
        "boat_wreck",
        "shipwreck",
        "raft_wreck",
        "wreck",
        "flotsam",
        "sled",
        "sledge",
        "toboggan",
        "totem",
        "tiki",
        "sign_wood",
        "signpost",
        "noticeboard",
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
        "paddle_deco",
        "shutter",
        "door_broken",
        "gate_wood",
        "porch",
        "veranda",
        "walkway_wood",
        "bridge_plank",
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

        // 11. Malzeme ve ağaç alt türü tespiti (çoklu mesh/materyal/PhysicMaterial dahil)
        HarvestMaterialKind material = DetectMaterialKind(snapshot, safety, out TreeSubSpecies subSpecies);
        bool usedSmartLandmarkFallback = false;

        if (material == HarvestMaterialKind.None &&
            safety.EnableSmartLandmarkPropFallback &&
            snapshot.IsInsideLandmark)
        {
            material = TryInferBoundedLandmarkFallbackMaterial(
                snapshot,
                sizeX,
                sizeY,
                sizeZ,
                maxHorizontal,
                footprintArea,
                sanitizedVolume);

            if (material != HarvestMaterialKind.None)
            {
                usedSmartLandmarkFallback = true;
            }
        }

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

        HarvestPropArchetype archetype = DetectPropArchetype(snapshot, material, subSpecies);
        int recommendedHits = HarvestYieldCalculator.CalculateRequiredHits(
            material,
            sanitizedVolume,
            balanceOptions);

        return HarvestClassificationResult.Accepted(
            material,
            subSpecies,
            archetype,
            sanitizedVolume,
            recommendedHits,
            usedSmartLandmarkFallback);
    }

    private static HarvestMaterialKind TryInferBoundedLandmarkFallbackMaterial(
        TargetInspectionSnapshot s,
        float sizeX,
        float sizeY,
        float sizeZ,
        float maxHorizontal,
        float footprintArea,
        float sanitizedVolume)
    {
        // Katı boyut ve renderer üst sınırları — büyük binalara veya zemin levhalarına ASLA uygulanmaz
        if (maxHorizontal > 7.0f ||
            sizeY > 7.5f ||
            sanitizedVolume > 36f ||
            s.RendererCount > 12)
        {
            return HarvestMaterialKind.None;
        }

        // Yassı zemin / yürüme plakası / görünmez Obstruction çarpıştırıcısı koruması
        if ((maxHorizontal >= 3.2f && sizeY <= 0.45f) ||
            (footprintArea >= 16f && sizeY <= 0.75f) ||
            EqualsIgnoreCase(s.LayerName, "Obstruction"))
        {
            return HarvestMaterialKind.None;
        }

        if (ContainsIgnoreCase(s.ObjectName, "floor") ||
            ContainsIgnoreCase(s.ObjectName, "ceiling") ||
            ContainsIgnoreCase(s.ObjectName, "walk") ||
            ContainsIgnoreCase(s.ObjectName, "navmesh"))
        {
            return HarvestMaterialKind.None;
        }

        // 1. Katman ipucu (Tree -> Ahşap)
        if (EqualsIgnoreCase(s.LayerName, "Tree"))
        {
            return HarvestMaterialKind.Wood;
        }

        // 2. PhysicMaterial ipucu
        HarvestMaterialKind fromPhysicMat = InferFromPhysicMaterial(s.PhysicMaterialName);
        if (fromPhysicMat != HarvestMaterialKind.None)
        {
            return fromPhysicMat;
        }

        // 3. Debris katmanı -> Ahşap enkaz
        if (EqualsIgnoreCase(s.LayerName, "Debris"))
        {
            return HarvestMaterialKind.Wood;
        }

        // 4. Sıkı sınırlı Landmark içi fiziksel dekor nesnesi son çıkarımı: basık geniş kütle -> Taş, diğerleri -> Ahşap
        if (maxHorizontal >= 2.2f && sizeY <= maxHorizontal * 1.05f && Math.Min(sizeX, sizeZ) >= 1.2f)
        {
            return HarvestMaterialKind.Stone;
        }

        return HarvestMaterialKind.Wood;
    }

    private static HarvestMaterialKind InferFromPhysicMaterial(string? physicMaterialName)
    {
        if (string.IsNullOrWhiteSpace(physicMaterialName))
        {
            return HarvestMaterialKind.None;
        }

        if (ContainsIgnoreCase(physicMaterialName, "wood") ||
            ContainsIgnoreCase(physicMaterialName, "bark") ||
            ContainsIgnoreCase(physicMaterialName, "timber") ||
            ContainsIgnoreCase(physicMaterialName, "plank"))
        {
            return HarvestMaterialKind.Wood;
        }

        if (ContainsIgnoreCase(physicMaterialName, "metal") ||
            ContainsIgnoreCase(physicMaterialName, "iron") ||
            ContainsIgnoreCase(physicMaterialName, "steel"))
        {
            return HarvestMaterialKind.Metal;
        }

        if (ContainsIgnoreCase(physicMaterialName, "rock") ||
            ContainsIgnoreCase(physicMaterialName, "stone") ||
            ContainsIgnoreCase(physicMaterialName, "concrete") ||
            ContainsIgnoreCase(physicMaterialName, "brick"))
        {
            return HarvestMaterialKind.Stone;
        }

        if (ContainsIgnoreCase(physicMaterialName, "foliage") ||
            ContainsIgnoreCase(physicMaterialName, "bush") ||
            ContainsIgnoreCase(physicMaterialName, "leaf") ||
            ContainsIgnoreCase(physicMaterialName, "leaves") ||
            ContainsIgnoreCase(physicMaterialName, "grass") ||
            ContainsIgnoreCase(physicMaterialName, "plant"))
        {
            return HarvestMaterialKind.Foliage;
        }

        if (ContainsIgnoreCase(physicMaterialName, "cloth") ||
            ContainsIgnoreCase(physicMaterialName, "fabric") ||
            ContainsIgnoreCase(physicMaterialName, "rope"))
        {
            return HarvestMaterialKind.Fabric;
        }

        if (ContainsIgnoreCase(physicMaterialName, "clay") ||
            ContainsIgnoreCase(physicMaterialName, "ceramic") ||
            ContainsIgnoreCase(physicMaterialName, "sand") ||
            ContainsIgnoreCase(physicMaterialName, "dirt") ||
            ContainsIgnoreCase(physicMaterialName, "mud"))
        {
            return HarvestMaterialKind.ClayAndCeramic;
        }

        if (ContainsIgnoreCase(physicMaterialName, "plastic") ||
            ContainsIgnoreCase(physicMaterialName, "rubber"))
        {
            return HarvestMaterialKind.Plastic;
        }

        if (ContainsIgnoreCase(physicMaterialName, "glass"))
        {
            return HarvestMaterialKind.Glass;
        }

        return HarvestMaterialKind.None;
    }

    private static HarvestPropArchetype DetectPropArchetype(
        TargetInspectionSnapshot s,
        HarvestMaterialKind material,
        TreeSubSpecies subSpecies)
    {
        switch (material)
        {
            case HarvestMaterialKind.Wood:
                if (subSpecies != TreeSubSpecies.None)
                {
                    return HarvestHudTextTable.GetDefaultArchetype(material, subSpecies);
                }

                if (ContainsAnyIdentity(s, "stump", "log", "branch", "driftwood", "trunk", "root", "roots", "deadwood", "firewood", "stick"))
                {
                    return HarvestPropArchetype.LogOrBranch;
                }

                if (ContainsAnyIdentity(s, "fence", "palisade", "barricade", "gate_wood", "sign_wood", "signpost", "noticeboard", "post"))
                {
                    return HarvestPropArchetype.WoodFence;
                }

                if (ContainsAnyIdentity(s, "table", "chair", "bench", "stool", "shelf", "bookshelf", "bookcase", "wardrobe", "cupboard", "dresser", "cabinet", "desk", "counter", "bedframe", "bed_deco", "bunk", "furniture"))
                {
                    return HarvestPropArchetype.WoodFurniture;
                }

                if (ContainsAnyIdentity(s, "dock", "pier", "jetty", "piling", "wreck", "hull", "boathull", "mast", "rowboat", "canoe", "kayak", "dinghy", "shack", "hut", "cabin", "shed", "scaffolding", "fl_foundation", "fl_pillar", "fl_roof", "flotsam", "walkway_wood", "bridge_plank", "wagon"))
                {
                    return HarvestPropArchetype.DockOrWreck;
                }

                return HarvestPropArchetype.WoodProp;

            case HarvestMaterialKind.Crate:
                if (ContainsAnyIdentity(s, "barrel", "cask", "keg", "tub_wood"))
                {
                    return HarvestPropArchetype.WoodBarrel;
                }

                return HarvestPropArchetype.WoodCrate;

            case HarvestMaterialKind.Foliage:
                if (ContainsAnyIdentity(s, "bamboo", "reed", "cane", "cattail", "bulrush"))
                {
                    return HarvestPropArchetype.BambooOrReed;
                }

                if (ContainsAnyIdentity(s, "kelp", "seaweed", "algae", "algea", "sponge", "seagrass", "sea_grass", "anemone", "seafan", "sea_fan", "sea_fern"))
                {
                    return HarvestPropArchetype.SeaPlant;
                }

                return HarvestPropArchetype.BushOrFoliage;

            case HarvestMaterialKind.Stone:
                if (ContainsAnyIdentity(s, "coral", "reef", "clam", "shell", "barnacle", "oyster", "elkhorn"))
                {
                    return HarvestPropArchetype.CoralOrReef;
                }

                return HarvestPropArchetype.RockOrStone;

            case HarvestMaterialKind.ClayAndCeramic:
                return HarvestPropArchetype.ClayOrPottery;

            case HarvestMaterialKind.Metal:
                if (ContainsAnyIdentity(s, "barrel", "drum", "oildrum", "oil_drum", "canister", "propane", "gas_tank", "gastank", "tank_metal", "cylinder_metal", "oilcan"))
                {
                    return HarvestPropArchetype.MetalBarrel;
                }

                if (ContainsAnyIdentity(s, "pipe", "valve", "duct", "flange", "manifold", "hydrant", "exhaust", "muffler", "boiler"))
                {
                    return HarvestPropArchetype.PipeOrValve;
                }

                if (ContainsAnyIdentity(s, "car_", "truck_", "vehicle", "forklift", "tractor", "airplane", "cockpit", "bus_", "van_", "bike", "bicycle", "motorcycle", "scooter", "cart", "trolley", "wheelbarrow", "chassis", "fender", "bumper"))
                {
                    return HarvestPropArchetype.VehicleWreck;
                }

                return HarvestPropArchetype.ScrapMetal;

            case HarvestMaterialKind.TechScrap:
                return HarvestPropArchetype.TechScrap;

            case HarvestMaterialKind.Fabric:
                return HarvestPropArchetype.FabricOrRope;

            case HarvestMaterialKind.Plastic:
                if (ContainsAnyIdentity(s, "buoy", "lifebuoy", "life_buoy", "life_ring", "tire", "tyre", "fender_boat", "float_deco", "floatie", "liferaft"))
                {
                    return HarvestPropArchetype.BuoyOrTire;
                }

                return HarvestPropArchetype.PlasticWaste;

            case HarvestMaterialKind.Glass:
                return HarvestPropArchetype.GlassOrWindow;

            default:
                return HarvestPropArchetype.Generic;
        }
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

        if (ContainsShaderToken(s, "Water") ||
            ContainsShaderToken(s, "Ocean") ||
            ContainsShaderToken(s, "Skybox"))
        {
            return true;
        }

        for (int i = 0; i < SystemObjectKeywords.Length; i++)
        {
            string kw = SystemObjectKeywords[i];
            if (ContainsIgnoreCase(s.ObjectName, kw) ||
                ContainsIgnoreCase(s.ParentName, kw) ||
                ContainsIgnoreCase(s.MeshName, kw) ||
                ContainsInList(s.AdditionalMeshNames, kw))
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
                ContainsIgnoreCase(s.MeshName, kw) ||
                ContainsInList(s.AdditionalMeshNames, kw))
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

        // Genel "barrel" ayrımı: metal/yakıt varili -> Metal, plastik -> Plastic, ahşap/fıçı varil -> Crate
        if (ContainsAnyIdentity(s, "barrel"))
        {
            if (ContainsAnyIdentity(s, "metal", "oil", "fuel", "rust", "iron", "steel", "gas"))
            {
                return HarvestMaterialKind.Metal;
            }

            if (ContainsAnyIdentity(s, "plastic", "blue_drum"))
            {
                return HarvestMaterialKind.Plastic;
            }

            return HarvestMaterialKind.Crate;
        }

        // Ahşap Kasa / Palet / Fıçı
        if (MatchesAnyKeyword(s, CrateKeywords))
        {
            return HarvestMaterialKind.Crate;
        }

        // Elektronik Hurda (sokak lambası, güneş paneli, sigorta kutusu, dekoratif cihazlar)
        if (MatchesAnyKeyword(s, TechScrapKeywords))
        {
            return HarvestMaterialKind.TechScrap;
        }

        // Metal / Hurda / Boru / Konteyner / Araç Enkazı
        if (MatchesAnyKeyword(s, MetalKeywords))
        {
            return HarvestMaterialKind.Metal;
        }

        // Kil / Seramik / Çömlek / Kum Torbası / Hasır Sepet
        if (MatchesAnyKeyword(s, ClayAndCeramicKeywords))
        {
            return HarvestMaterialKind.ClayAndCeramic;
        }

        // Kaya / Taş / Beton / Tuğla / Mercan
        if (MatchesAnyKeyword(s, StoneKeywords))
        {
            return HarvestMaterialKind.Stone;
        }

        // Kumaş / Çadır / Tente / Hamak / Halat / Ağ
        if (MatchesAnyKeyword(s, FabricKeywords))
        {
            return HarvestMaterialKind.Fabric;
        }

        // Ağaç alt türü açıkça eşleştiyse ve çalı değilse doğrudan Ahşap kabul edilir
        if (subSpecies != TreeSubSpecies.None && !ContainsAnyIdentity(s, "bush", "shrub", "fern", "weed"))
        {
            return HarvestMaterialKind.Wood;
        }

        // Çalı / Bitki / Bambu / Sarmaşık / Deniz Bitkisi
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

        // PhysicMaterial doğrudan eşleşmesi (jenerik isimli sahne nesnelerinde yüksek doğruluk)
        HarvestMaterialKind fromPhysic = InferFromPhysicMaterial(s.PhysicMaterialName);
        if (fromPhysic != HarvestMaterialKind.None)
        {
            return fromPhysic;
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
                ContainsIgnoreCase(s.PhysicMaterialName, kw) ||
                ContainsIgnoreCase(s.HierarchyPath, kw) ||
                ContainsInList(s.AdditionalMeshNames, kw) ||
                ContainsInList(s.AdditionalMaterialNames, kw))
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
                ContainsIgnoreCase(s.ShaderName, kw) ||
                ContainsIgnoreCase(s.PhysicMaterialName, kw) ||
                ContainsInList(s.AdditionalMeshNames, kw) ||
                ContainsInList(s.AdditionalMaterialNames, kw) ||
                ContainsInList(s.AdditionalShaderNames, kw))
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
                ContainsIgnoreCase(s.MaterialName, kw) ||
                ContainsIgnoreCase(s.PhysicMaterialName, kw) ||
                ContainsInList(s.AdditionalMeshNames, kw) ||
                ContainsInList(s.AdditionalMaterialNames, kw))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsShaderToken(TargetInspectionSnapshot s, string token) =>
        ContainsIgnoreCase(s.ShaderName, token) || ContainsInList(s.AdditionalShaderNames, token);

    private static bool ContainsInList(IReadOnlyList<string>? list, string needle)
    {
        if (list == null || list.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (ContainsIgnoreCase(list[i], needle))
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
