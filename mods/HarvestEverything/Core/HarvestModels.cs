using System;
using System.Collections.Generic;
using System.Globalization;

namespace RaftSimplified.HarvestEverything.Core;

/// <summary>
/// Çevresel nesnelerin malzeme ve kaynak sınıfı.
/// </summary>
public enum HarvestMaterialKind
{
    None = 0,
    Wood = 1,
    Foliage = 2,
    Crate = 3,
    Stone = 4,
    Metal = 5,
    Plastic = 6,
    Glass = 7,
    Fabric = 8,
    ClayAndCeramic = 9,
    TechScrap = 10,
}

/// <summary>
/// Ağaç alt türü; eşleşen tohum ve meyve düşürmek için kullanılır.
/// </summary>
public enum TreeSubSpecies
{
    None = 0,
    Palm = 1,
    Mango = 2,
    Banana = 3,
    Birch = 4,
    Pine = 5,
}

/// <summary>
/// HUD üzerinde gösterilen ve yerel dile (TR / EN) çevrilen özgül nesne alt türü.
/// </summary>
public enum HarvestPropArchetype
{
    Generic = 0,
    PalmTree = 1,
    MangoTree = 2,
    BananaTree = 3,
    PineTree = 4,
    BirchTree = 5,
    LogOrBranch = 6,
    WoodFence = 7,
    WoodFurniture = 8,
    DockOrWreck = 9,
    WoodCrate = 10,
    WoodBarrel = 11,
    BushOrFoliage = 12,
    BambooOrReed = 13,
    SeaPlant = 14,
    RockOrStone = 15,
    CoralOrReef = 16,
    ClayOrPottery = 17,
    MetalBarrel = 18,
    ScrapMetal = 19,
    PipeOrValve = 20,
    VehicleWreck = 21,
    TechScrap = 22,
    FabricOrRope = 23,
    PlasticWaste = 24,
    BuoyOrTire = 25,
    GlassOrWindow = 26,
    WoodProp = 27,
}

/// <summary>
/// Raft içinde çevre hasadı yapabilen alet sınıfları.
/// </summary>
public enum HarvestToolKind
{
    None = 0,
    Axe = 1,
    Machete = 2,
    Shovel = 3,
    Hook = 4,
    Shears = 5,
}

/// <summary>
/// Eldeki aletin seviyesi; vuruş gücü ve kanca kazıma hızını belirler.
/// </summary>
public enum HarvestToolTier
{
    Basic = 0,
    Standard = 1,
    Titanium = 2,
}

/// <summary>
/// HUD ve bildirim metinleri için dil seçimi.
/// </summary>
public enum HarvestLanguageMode
{
    GameLocalized = 0,
    Turkish = 1,
    English = 2,
}

/// <summary>
/// Hangi aletlerin hangi çevresel nesneleri kırabileceğini belirleyen çalışma kipi.
/// </summary>
public enum ToolCompatibilityMode
{
    AllHarvestTools = 0,
    AxeOnly = 1,
    MaterialMatchedTools = 2,
}

/// <summary>
/// Güvenlik matrisi tarafından reddedilen hedeflerin kesin reddedilme nedeni.
/// </summary>
public enum SafetyRejectReason
{
    None = 0,
    NullOrInactive = 1,
    PlayerRaftHierarchy = 2,
    PlayerOrLivingEntity = 3,
    VehicleOrTransport = 4,
    StoryOrQuestProtected = 5,
    ExistingVanillaInteractiveOrLoot = 6,
    WaterOrAtmosphereOrSystem = 7,
    PrimaryTerrainOrIslandGround = 8,
    TooLargeStructure = 9,
    InvalidOrMissingBounds = 10,
    ExcludedByUserKeyword = 11,
    UnrecognizedMaterial = 12,
}

/// <summary>
/// Güvenlik sınıflandırıcısı için çalışma ayarları.
/// </summary>
public sealed class HarvestSafetyOptions
{
    public bool ProtectStoryObjects { get; set; } = true;
    public bool AllowLargeStructures { get; set; } = false;
    public bool EnableSmartLandmarkPropFallback { get; set; } = true;
    public IReadOnlyList<string> CustomExcludedKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedWoodKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedStoneKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedMetalKeywords { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Vuruş sayısı, alet seviyesi ve kaynak verimi hesaplaması için denge ayarları.
/// </summary>
public sealed class HarvestBalanceOptions
{
    public int MinHits { get; set; } = 2;
    public int MaxHits { get; set; } = 8;
    public float HitCountMultiplier { get; set; } = 1.0f;
    public float YieldMultiplier { get; set; } = 1.0f;
    public ToolCompatibilityMode ToolMode { get; set; } = ToolCompatibilityMode.AllHarvestTools;
    public bool EnableToolTierScaling { get; set; } = true;
}

/// <summary>
/// Unity sahnesindeki bir hedeften tek seferde çıkarılan saf C# inceleme kesiti.
/// Sınıflandırıcı yalnızca bu veri üzerinde çalışır; böylece birim testlerinde %100 izole edilir.
/// </summary>
public sealed class TargetInspectionSnapshot
{
    public int TargetInstanceId { get; set; }
    public string ObjectName { get; set; } = string.Empty;
    public string ParentName { get; set; } = string.Empty;
    public string RootName { get; set; } = string.Empty;
    public string HierarchyPath { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string HitColliderTag { get; set; } = string.Empty;
    public string LayerName { get; set; } = string.Empty;
    public int Layer { get; set; }
    public string MeshName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string ShaderName { get; set; } = string.Empty;
    public string PhysicMaterialName { get; set; } = string.Empty;

    public IReadOnlyList<string> AdditionalMeshNames { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> AdditionalMaterialNames { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> AdditionalShaderNames { get; set; } = Array.Empty<string>();

    public bool IsActiveInHierarchy { get; set; } = true;
    public bool HasSolidCollider { get; set; } = true;
    public bool IsTriggerOnly { get; set; }
    public bool HasRenderer { get; set; } = true;
    public int RendererCount { get; set; } = 1;
    public bool IsInsideLandmark { get; set; }

    public bool HasRaftOrBlockInHierarchy { get; set; }
    public bool HasPlayerOrAiInHierarchy { get; set; }
    public bool HasVehicleInHierarchy { get; set; }
    public bool HasStoryOrQuestInHierarchy { get; set; }
    public bool HasVanillaHarvestOrLootInHierarchy { get; set; }
    public bool HasCameraLightOrUiInHierarchy { get; set; }
    public bool HasTerrainComponent { get; set; }

    public float BoundsSizeX { get; set; }
    public float BoundsSizeY { get; set; }
    public float BoundsSizeZ { get; set; }

    public IReadOnlyList<string> ComponentTypeNames { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Bir hedefin güvenlik ve malzeme sınıflandırma sonucu.
/// </summary>
public sealed class HarvestClassificationResult
{
    public bool IsHarvestable { get; }
    public SafetyRejectReason RejectReason { get; }
    public HarvestMaterialKind MaterialKind { get; }
    public TreeSubSpecies SubSpecies { get; }
    public HarvestPropArchetype Archetype { get; }
    public bool UsedSmartLandmarkFallback { get; }
    public float SanitizedVolume { get; }
    public int RecommendedHits { get; }

    private HarvestClassificationResult(
        bool isHarvestable,
        SafetyRejectReason rejectReason,
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        HarvestPropArchetype archetype,
        bool usedSmartLandmarkFallback,
        float sanitizedVolume,
        int recommendedHits)
    {
        IsHarvestable = isHarvestable;
        RejectReason = rejectReason;
        MaterialKind = materialKind;
        SubSpecies = subSpecies;
        Archetype = archetype;
        UsedSmartLandmarkFallback = usedSmartLandmarkFallback;
        SanitizedVolume = sanitizedVolume;
        RecommendedHits = recommendedHits;
    }

    public static HarvestClassificationResult Rejected(SafetyRejectReason reason) =>
        new(false, reason, HarvestMaterialKind.None, TreeSubSpecies.None, HarvestPropArchetype.Generic, false, 0f, 0);

    public static HarvestClassificationResult Accepted(
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        float sanitizedVolume,
        int recommendedHits) =>
        Accepted(
            materialKind,
            subSpecies,
            HarvestHudTextTable.GetDefaultArchetype(materialKind, subSpecies),
            sanitizedVolume,
            recommendedHits,
            usedSmartLandmarkFallback: false);

    public static HarvestClassificationResult Accepted(
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        HarvestPropArchetype archetype,
        float sanitizedVolume,
        int recommendedHits,
        bool usedSmartLandmarkFallback = false) =>
        new(
            true,
            SafetyRejectReason.None,
            materialKind,
            subSpecies,
            archetype,
            usedSmartLandmarkFallback,
            Math.Max(0f, sanitizedVolume),
            Math.Max(1, recommendedHits));
}

/// <summary>
/// Envantere eklenecek tekil Raft eşya girdisi.
/// </summary>
public readonly struct HarvestYieldEntry : IEquatable<HarvestYieldEntry>
{
    public string ItemUniqueName { get; }
    public int Amount { get; }

    public HarvestYieldEntry(string itemUniqueName, int amount)
    {
        ItemUniqueName = itemUniqueName ?? string.Empty;
        Amount = Math.Max(0, amount);
    }

    public bool Equals(HarvestYieldEntry other) =>
        string.Equals(ItemUniqueName, other.ItemUniqueName, StringComparison.Ordinal) &&
        Amount == other.Amount;

    public override bool Equals(object? obj) => obj is HarvestYieldEntry other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(ItemUniqueName, Amount);

    public override string ToString() => $"{ItemUniqueName}x{Amount}";
}

/// <summary>
/// Bir nesneye yapılan tek vuruşun sonucu.
/// </summary>
public sealed class HarvestHitOutcome
{
    public int TargetInstanceId { get; }
    public HarvestMaterialKind MaterialKind { get; }
    public TreeSubSpecies SubSpecies { get; }
    public HarvestPropArchetype Archetype { get; }
    public int TotalHitsRequired { get; }
    public int CurrentHits { get; }
    public int RemainingHits { get; }
    public int DamageDealt { get; }
    public bool IsBroken { get; }
    public IReadOnlyList<HarvestYieldEntry> GrantedItems { get; }

    public float NormalizedRemainingHealth =>
        TotalHitsRequired > 0
            ? Math.Clamp((float)RemainingHits / TotalHitsRequired, 0f, 1f)
            : 0f;

    public HarvestHitOutcome(
        int targetInstanceId,
        HarvestMaterialKind materialKind,
        int totalHitsRequired,
        int currentHits,
        int remainingHits,
        bool isBroken,
        IReadOnlyList<HarvestYieldEntry> grantedItems)
        : this(
            targetInstanceId,
            materialKind,
            TreeSubSpecies.None,
            HarvestHudTextTable.GetDefaultArchetype(materialKind, TreeSubSpecies.None),
            totalHitsRequired,
            currentHits,
            remainingHits,
            damageDealt: 1,
            isBroken,
            grantedItems)
    {
    }

    public HarvestHitOutcome(
        int targetInstanceId,
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        HarvestPropArchetype archetype,
        int totalHitsRequired,
        int currentHits,
        int remainingHits,
        int damageDealt,
        bool isBroken,
        IReadOnlyList<HarvestYieldEntry> grantedItems)
    {
        TargetInstanceId = targetInstanceId;
        MaterialKind = materialKind;
        SubSpecies = subSpecies;
        Archetype = archetype;
        TotalHitsRequired = Math.Max(1, totalHitsRequired);
        CurrentHits = Math.Max(0, currentHits);
        RemainingHits = Math.Max(0, remainingHits);
        DamageDealt = Math.Max(0, damageDealt);
        IsBroken = isBroken;
        GrantedItems = grantedItems ?? Array.Empty<HarvestYieldEntry>();
    }
}

/// <summary>
/// Kare başına sıfır string tahsisi (0 B/frame GC) için önceden oluşturulmuş Türkçe ve İngilizce
/// HUD metin, arketip ve beklenen kaynak önizleme tablosu.
/// </summary>
public static class HarvestHudTextTable
{
    public const int MaxCachedHitSlots = 16;

    public const string ModeEnabledToast = "Çevre Hasadı: Açık";
    public const string ModeProtectedToast = "Çevre Hasadı: Kapalı";
    public const string ModeEnabledToastEn = "World Harvest: On";
    public const string ModeProtectedToastEn = "World Harvest: Off";

    private static readonly string[] MaterialLabelsTr =
    {
        "Nesne",
        "Ahşap",
        "Bitki",
        "Kasa",
        "Kaya",
        "Hurda",
        "Plastik",
        "Cam",
        "Kumaş",
        "Kil",
        "Elektronik",
    };

    private static readonly string[] MaterialLabelsEn =
    {
        "Object",
        "Wood",
        "Foliage",
        "Crate",
        "Stone",
        "Scrap",
        "Plastic",
        "Glass",
        "Fabric",
        "Clay",
        "Electronics",
    };

    private static readonly string[] ArchetypeLabelsTr =
    {
        "Nesne",
        "Palmiye Ağacı",
        "Mango Ağacı",
        "Muz Ağacı",
        "Çam Ağacı",
        "Huş Ağacı",
        "Kütük / Dal",
        "Ahşap Çit",
        "Ahşap Mobilya",
        "İskele / Enkaz",
        "Ahşap Kasa",
        "Ahşap Fıçı",
        "Çalı / Yaprak",
        "Bambu / Kamış",
        "Deniz Bitkisi",
        "Kaya / Taş",
        "Mercan / Resif",
        "Kil / Çömlek",
        "Metal Varil",
        "Hurda Metal",
        "Boru / Vana",
        "Araç Enkazı",
        "Elektronik Hurda",
        "Kumaş / Halat",
        "Plastik Atık",
        "Şamandıra / Lastik",
        "Cam / Pencere",
        "Ahşap Nesne",
    };

    private static readonly string[] ArchetypeLabelsEn =
    {
        "Object",
        "Palm Tree",
        "Mango Tree",
        "Banana Tree",
        "Pine Tree",
        "Birch Tree",
        "Log / Branch",
        "Wood Fence",
        "Wood Furniture",
        "Dock / Wreck",
        "Wood Crate",
        "Wood Barrel",
        "Bush / Foliage",
        "Bamboo / Reed",
        "Sea Plant",
        "Rock / Stone",
        "Coral / Reef",
        "Clay / Pottery",
        "Metal Barrel",
        "Scrap Metal",
        "Pipe / Valve",
        "Vehicle Wreck",
        "Tech Scrap",
        "Fabric / Rope",
        "Plastic Waste",
        "Buoy / Tire",
        "Glass / Window",
        "Wood Prop",
    };

    private static readonly string[] YieldPreviewsTr =
    {
        string.Empty,
        "Kalas · Yaprak",
        "Yaprak · Kalas",
        "Kalas · Hurda",
        "Taş · Kil",
        "Hurda · Cıvata",
        "Plastik · İp",
        "Cam · Hurda",
        "İp · Yaprak",
        "Kil · Kum",
        "Hurda · Bakır",
    };

    private static readonly string[] YieldPreviewsEn =
    {
        string.Empty,
        "Plank · Leaf",
        "Leaf · Plank",
        "Plank · Scrap",
        "Stone · Clay",
        "Scrap · Bolt",
        "Plastic · Rope",
        "Glass · Scrap",
        "Rope · Leaf",
        "Clay · Sand",
        "Scrap · Copper",
    };

    private static readonly string[] TreeYieldPreviewsTr =
    {
        "Kalas · Yaprak",
        "Kalas · Hindistan Cevizi",
        "Kalas · Mango",
        "Kalas · Muz",
        "Kalas · Huş Tohumu",
        "Kalas · Çam Tohumu",
    };

    private static readonly string[] TreeYieldPreviewsEn =
    {
        "Plank · Leaf",
        "Plank · Coconut",
        "Plank · Mango",
        "Plank · Banana",
        "Plank · Birch Seed",
        "Plank · Pine Seed",
    };

    // [materialIndex][remainingHits][totalHits]
    private static readonly string[][][] PrebuiltMaterialReadoutsTr = BuildReadoutTable(MaterialLabelsTr);
    private static readonly string[][][] PrebuiltMaterialReadoutsEn = BuildReadoutTable(MaterialLabelsEn);

    // [archetypeIndex][remainingHits][totalHits]
    private static readonly string[][][] PrebuiltArchetypeReadoutsTr = BuildReadoutTable(ArchetypeLabelsTr);
    private static readonly string[][][] PrebuiltArchetypeReadoutsEn = BuildReadoutTable(ArchetypeLabelsEn);

    public static HarvestPropArchetype GetDefaultArchetype(HarvestMaterialKind kind, TreeSubSpecies subSpecies)
    {
        if (kind == HarvestMaterialKind.Wood)
        {
            return subSpecies switch
            {
                TreeSubSpecies.Palm => HarvestPropArchetype.PalmTree,
                TreeSubSpecies.Mango => HarvestPropArchetype.MangoTree,
                TreeSubSpecies.Banana => HarvestPropArchetype.BananaTree,
                TreeSubSpecies.Pine => HarvestPropArchetype.PineTree,
                TreeSubSpecies.Birch => HarvestPropArchetype.BirchTree,
                _ => HarvestPropArchetype.WoodProp,
            };
        }

        return kind switch
        {
            HarvestMaterialKind.Foliage => HarvestPropArchetype.BushOrFoliage,
            HarvestMaterialKind.Crate => HarvestPropArchetype.WoodCrate,
            HarvestMaterialKind.Stone => HarvestPropArchetype.RockOrStone,
            HarvestMaterialKind.Metal => HarvestPropArchetype.ScrapMetal,
            HarvestMaterialKind.Plastic => HarvestPropArchetype.PlasticWaste,
            HarvestMaterialKind.Glass => HarvestPropArchetype.GlassOrWindow,
            HarvestMaterialKind.Fabric => HarvestPropArchetype.FabricOrRope,
            HarvestMaterialKind.ClayAndCeramic => HarvestPropArchetype.ClayOrPottery,
            HarvestMaterialKind.TechScrap => HarvestPropArchetype.TechScrap,
            _ => HarvestPropArchetype.Generic,
        };
    }

    public static string GetModeToast(bool isEnabled, bool isTurkish = true)
    {
        if (isTurkish)
        {
            return isEnabled ? ModeEnabledToast : ModeProtectedToast;
        }

        return isEnabled ? ModeEnabledToastEn : ModeProtectedToastEn;
    }

    public static string GetMaterialLabel(HarvestMaterialKind kind) => GetMaterialLabel(kind, isTurkish: true);

    public static string GetMaterialLabel(HarvestMaterialKind kind, bool isTurkish)
    {
        string[] labels = isTurkish ? MaterialLabelsTr : MaterialLabelsEn;
        int idx = (int)kind;
        if ((uint)idx >= (uint)labels.Length)
        {
            return labels[0];
        }

        return labels[idx];
    }

    public static string GetArchetypeLabel(HarvestPropArchetype archetype, bool isTurkish = true)
    {
        string[] labels = isTurkish ? ArchetypeLabelsTr : ArchetypeLabelsEn;
        int idx = (int)archetype;
        if ((uint)idx >= (uint)labels.Length)
        {
            return labels[0];
        }

        return labels[idx];
    }

    public static string GetTargetReadout(HarvestMaterialKind kind, int remainingHits, int totalHits) =>
        GetTargetReadout(kind, remainingHits, totalHits, isTurkish: true);

    public static string GetTargetReadout(HarvestMaterialKind kind, int remainingHits, int totalHits, bool isTurkish)
    {
        string[][][] table = isTurkish ? PrebuiltMaterialReadoutsTr : PrebuiltMaterialReadoutsEn;
        int matIdx = (int)kind;
        if ((uint)matIdx >= (uint)table.Length)
        {
            matIdx = 0;
        }

        int clampedTotal = Math.Clamp(totalHits, 1, MaxCachedHitSlots);
        int clampedRemaining = Math.Clamp(remainingHits, 0, clampedTotal);
        return table[matIdx][clampedRemaining][clampedTotal];
    }

    public static string GetTargetReadout(
        HarvestPropArchetype archetype,
        int remainingHits,
        int totalHits,
        bool isTurkish = true)
    {
        string[][][] table = isTurkish ? PrebuiltArchetypeReadoutsTr : PrebuiltArchetypeReadoutsEn;
        int archIdx = (int)archetype;
        if ((uint)archIdx >= (uint)table.Length)
        {
            archIdx = 0;
        }

        int clampedTotal = Math.Clamp(totalHits, 1, MaxCachedHitSlots);
        int clampedRemaining = Math.Clamp(remainingHits, 0, clampedTotal);
        return table[archIdx][clampedRemaining][clampedTotal];
    }

    public static string GetYieldPreview(
        HarvestMaterialKind kind,
        TreeSubSpecies subSpecies = TreeSubSpecies.None,
        bool isTurkish = true)
    {
        if (kind == HarvestMaterialKind.Wood && subSpecies != TreeSubSpecies.None)
        {
            string[] treePreviews = isTurkish ? TreeYieldPreviewsTr : TreeYieldPreviewsEn;
            int subIdx = (int)subSpecies;
            if ((uint)subIdx < (uint)treePreviews.Length)
            {
                return treePreviews[subIdx];
            }
        }

        string[] previews = isTurkish ? YieldPreviewsTr : YieldPreviewsEn;
        int idx = (int)kind;
        if ((uint)idx >= (uint)previews.Length)
        {
            return string.Empty;
        }

        return previews[idx];
    }

    private static string[][][] BuildReadoutTable(string[] labels)
    {
        var table = new string[labels.Length][][];
        for (int m = 0; m < labels.Length; m++)
        {
            string label = labels[m];
            var byRemaining = new string[MaxCachedHitSlots + 1][];
            for (int rem = 0; rem <= MaxCachedHitSlots; rem++)
            {
                var byTotal = new string[MaxCachedHitSlots + 1];
                for (int tot = 1; tot <= MaxCachedHitSlots; tot++)
                {
                    byTotal[tot] = string.Format(CultureInfo.InvariantCulture, "{0}  •  {1}/{2}", label, rem, tot);
                }

                byTotal[0] = label;
                byRemaining[rem] = byTotal;
            }

            table[m] = byRemaining;
        }

        return table;
    }
}
