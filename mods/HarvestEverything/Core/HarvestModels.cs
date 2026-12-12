using System;
using System.Collections.Generic;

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
/// Raft içinde çevre hasadı yapabilen alet sınıfları.
/// </summary>
public enum HarvestToolKind
{
    None = 0,
    Axe = 1,
    Machete = 2,
    Shovel = 3,
    Hook = 4,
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
    public IReadOnlyList<string> CustomExcludedKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedWoodKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedStoneKeywords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CustomIncludedMetalKeywords { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Vuruş sayısı ve kaynak verimi hesaplaması için denge ayarları.
/// </summary>
public sealed class HarvestBalanceOptions
{
    public int MinHits { get; set; } = 2;
    public int MaxHits { get; set; } = 8;
    public float HitCountMultiplier { get; set; } = 1.0f;
    public float YieldMultiplier { get; set; } = 1.0f;
    public ToolCompatibilityMode ToolMode { get; set; } = ToolCompatibilityMode.AllHarvestTools;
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

    public bool IsActiveInHierarchy { get; set; } = true;
    public bool HasSolidCollider { get; set; } = true;
    public bool IsTriggerOnly { get; set; }
    public bool HasRenderer { get; set; } = true;
    public int RendererCount { get; set; } = 1;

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
    public float SanitizedVolume { get; }
    public int RecommendedHits { get; }

    private HarvestClassificationResult(
        bool isHarvestable,
        SafetyRejectReason rejectReason,
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        float sanitizedVolume,
        int recommendedHits)
    {
        IsHarvestable = isHarvestable;
        RejectReason = rejectReason;
        MaterialKind = materialKind;
        SubSpecies = subSpecies;
        SanitizedVolume = sanitizedVolume;
        RecommendedHits = recommendedHits;
    }

    public static HarvestClassificationResult Rejected(SafetyRejectReason reason) =>
        new(false, reason, HarvestMaterialKind.None, TreeSubSpecies.None, 0f, 0);

    public static HarvestClassificationResult Accepted(
        HarvestMaterialKind materialKind,
        TreeSubSpecies subSpecies,
        float sanitizedVolume,
        int recommendedHits) =>
        new(
            true,
            SafetyRejectReason.None,
            materialKind,
            subSpecies,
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
    public int TotalHitsRequired { get; }
    public int CurrentHits { get; }
    public int RemainingHits { get; }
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
    {
        TargetInstanceId = targetInstanceId;
        MaterialKind = materialKind;
        TotalHitsRequired = Math.Max(1, totalHitsRequired);
        CurrentHits = Math.Max(0, currentHits);
        RemainingHits = Math.Max(0, remainingHits);
        IsBroken = isBroken;
        GrantedItems = grantedItems ?? Array.Empty<HarvestYieldEntry>();
    }
}

/// <summary>
/// Kare başına sıfır string tahsisi (0 B/frame GC) için önceden oluşturulmuş Türkçe HUD metin tablosu.
/// </summary>
public static class HarvestHudTextTable
{
    public const int MaxCachedHitSlots = 16;

    public const string ModeEnabledToast = "Çevre Hasadı: Açık";
    public const string ModeProtectedToast = "Çevre Hasadı: Korumalı (Kapalı)";

    private static readonly string[] MaterialLabelsTr =
    {
        "Nesne",
        "Ahşap",
        "Çalı / Bitki",
        "Kasa / Varil",
        "Kaya / Taş",
        "Metal / Hurda",
        "Plastik / Atık",
        "Cam",
    };

    // [materialIndex][remainingHits][totalHits]
    private static readonly string[][][] PrebuiltTargetReadouts = BuildReadoutTable();

    public static string GetMaterialLabel(HarvestMaterialKind kind)
    {
        int idx = (int)kind;
        if ((uint)idx >= (uint)MaterialLabelsTr.Length)
        {
            return MaterialLabelsTr[0];
        }

        return MaterialLabelsTr[idx];
    }

    public static string GetTargetReadout(HarvestMaterialKind kind, int remainingHits, int totalHits)
    {
        int matIdx = (int)kind;
        if ((uint)matIdx >= (uint)PrebuiltTargetReadouts.Length)
        {
            matIdx = 0;
        }

        int clampedTotal = Math.Clamp(totalHits, 1, MaxCachedHitSlots);
        int clampedRemaining = Math.Clamp(remainingHits, 0, clampedTotal);
        return PrebuiltTargetReadouts[matIdx][clampedRemaining][clampedTotal];
    }

    private static string[][][] BuildReadoutTable()
    {
        var table = new string[MaterialLabelsTr.Length][][];
        for (int m = 0; m < MaterialLabelsTr.Length; m++)
        {
            string label = MaterialLabelsTr[m];
            var byRemaining = new string[MaxCachedHitSlots + 1][];
            for (int rem = 0; rem <= MaxCachedHitSlots; rem++)
            {
                var byTotal = new string[MaxCachedHitSlots + 1];
                for (int tot = 1; tot <= MaxCachedHitSlots; tot++)
                {
                    byTotal[tot] = $"{label}  •  {rem}/{tot}";
                }

                byTotal[0] = label;
                byRemaining[rem] = byTotal;
            }

            table[m] = byRemaining;
        }

        return table;
    }
}
