using System;
using System.Collections.Generic;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Raft'taki 21 aktif yaratık türünün her biri için ayrı ayrı doğrulanmış menzil,
/// görüş hattı, duruş yumuşatma ve Boss faz çentiği davranış profili.
/// </summary>
public readonly struct SpeciesBehaviorProfile
{
    public SpeciesBehaviorProfile(
        int speciesCode,
        float rangeMultiplier = 1.0f,
        float passiveAggroRadiusMultiplier = 1.0f,
        float postureSmoothingSpeed = 10.0f,
        float liveBoundsWeight = 0.85f,
        bool bypassBlockOcclusionWhenAttackingRaft = false,
        bool isAerial = false,
        bool isAquatic = false,
        bool hasArmorState = false,
        int bossPhaseTickCount = 0,
        float bodyScaleFactor = 1.0f)
    {
        SpeciesCode = speciesCode;
        RangeMultiplier = Math.Clamp(rangeMultiplier, 0.5f, 2.0f);
        PassiveAggroRadiusMultiplier = Math.Clamp(passiveAggroRadiusMultiplier, 0.35f, 1.5f);
        PostureSmoothingSpeed = Math.Clamp(postureSmoothingSpeed, 3.0f, 24.0f);
        LiveBoundsWeight = Math.Clamp(liveBoundsWeight, 0f, 1f);
        BypassBlockOcclusionWhenAttackingRaft = bypassBlockOcclusionWhenAttackingRaft;
        IsAerial = isAerial;
        IsAquatic = isAquatic;
        HasArmorState = hasArmorState;
        BossPhaseTickCount = Math.Clamp(bossPhaseTickCount, 0, 4);
        BodyScaleFactor = Math.Clamp(bodyScaleFactor, 0.70f, 1.40f);
    }

    public int SpeciesCode { get; }
    public float RangeMultiplier { get; }
    public float PassiveAggroRadiusMultiplier { get; }
    public float PostureSmoothingSpeed { get; }
    public float LiveBoundsWeight { get; }
    public bool BypassBlockOcclusionWhenAttackingRaft { get; }
    public bool IsAerial { get; }
    public bool IsAquatic { get; }
    public bool HasArmorState { get; }
    public int BossPhaseTickCount { get; }
    public float BodyScaleFactor { get; }
}

/// <summary>
/// 21 Raft yaratığının tamamı için sıfır tahsisatlı özel davranış kataloğu,
/// canlı dikey ankor yumuşatıcısı ve dinamik durum etiketi çözücüsü.
/// </summary>
public static class SpeciesProfileCatalog
{
    public const float WildDomesticAimMinDistance = 24f;

    private static readonly SpeciesBehaviorProfile DefaultProfile = new(
        CreatureCatalog.UnknownSpeciesCode,
        rangeMultiplier: 1.0f,
        passiveAggroRadiusMultiplier: 1.0f,
        postureSmoothingSpeed: 10.5f,
        liveBoundsWeight: 0.85f);

    private static readonly Dictionary<int, SpeciesBehaviorProfile> ProfilesBySpecies = BuildProfiles();

    public static SpeciesBehaviorProfile Resolve(int speciesCode)
    {
        return ProfilesBySpecies.TryGetValue(speciesCode, out SpeciesBehaviorProfile profile)
            ? profile
            : DefaultProfile;
    }

    /// <summary>
    /// Şaha kalkan ayı, kanat çırpan kuş veya salı ısıran köpekbalığının canlı 3B gövde tavanını
    /// titreşim oluşturmadan üstel yumuşatmayla takip eder (NaN/lag-spike korumalı).
    /// </summary>
    public static float SmoothVerticalAnchor(float currentY, float targetY, float deltaTime, float smoothingSpeed)
    {
        if (float.IsNaN(targetY) || float.IsInfinity(targetY))
        {
            return float.IsNaN(currentY) || float.IsInfinity(currentY) ? 0f : currentY;
        }

        if (float.IsNaN(currentY) || float.IsInfinity(currentY))
        {
            return targetY;
        }

        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f)
        {
            return currentY;
        }

        float dt = Math.Min(deltaTime, 0.25f);
        float speed = Math.Clamp(float.IsNaN(smoothingSpeed) ? 10f : smoothingSpeed, 1f, 30f);
        float factor = 1f - MathF.Exp(-speed * dt);
        float next = currentY + (targetY - currentY) * factor;
        return MathF.Abs(next - targetY) <= 0.002f ? targetY : next;
    }

    /// <summary>
    /// Uzun gövdeli 3B yaratıklarda (Köpekbalığı, Ayı, Domuz, Bosslar) barın yatayda gerçek gövde merkezine
    /// güvenli yarıçap içinde harmanlanmasını hesaplar.
    /// </summary>
    public static void ComputeBlendedHorizontalOffset(
        float rootX,
        float rootZ,
        float boundsCenterX,
        float boundsCenterZ,
        float blendWeight,
        float maxRadius,
        out float offsetX,
        out float offsetZ)
    {
        if (float.IsNaN(rootX) || float.IsNaN(rootZ) ||
            float.IsNaN(boundsCenterX) || float.IsNaN(boundsCenterZ) ||
            float.IsInfinity(rootX) || float.IsInfinity(rootZ) ||
            float.IsInfinity(boundsCenterX) || float.IsInfinity(boundsCenterZ))
        {
            offsetX = 0f;
            offsetZ = 0f;
            return;
        }

        float w = Math.Clamp(float.IsNaN(blendWeight) ? 0.60f : blendWeight, 0f, 1f);
        float dx = (boundsCenterX - rootX) * w;
        float dz = (boundsCenterZ - rootZ) * w;
        float safeMaxR = Math.Max(0.1f, float.IsNaN(maxRadius) ? 2.0f : maxRadius);
        float lenSqr = dx * dx + dz * dz;
        if (lenSqr > safeMaxR * safeMaxR)
        {
            float scale = safeMaxR / MathF.Sqrt(lenSqr);
            dx *= scale;
            dz *= scale;
        }

        offsetX = dx;
        offsetZ = dz;
    }

    /// <summary>
    /// Aktif yaratık durum bitlerini öncelik sırasına göre sıfır tahsisatlı Türkçe/İngilizce etikete çevirir.
    /// </summary>
    public static string ResolveTraitLabel(MobDynamicTrait traits, MobLanguageMode language)
    {
        if (traits == MobDynamicTrait.None)
        {
            return string.Empty;
        }

        bool english = language == MobLanguageMode.English;

        if ((traits & MobDynamicTrait.BitingRaft) != 0)
        {
            return english ? "Biting Raft" : "Salı Isırıyor";
        }

        if ((traits & MobDynamicTrait.ArmoredShell) != 0)
        {
            return english ? "Shielded" : "Kalkanlı";
        }

        if ((traits & MobDynamicTrait.HealingPhase) != 0)
        {
            return english ? "Healing" : "İyileşiyor";
        }

        if ((traits & MobDynamicTrait.ExplosiveHazard) != 0)
        {
            return english ? "Toxic" : "Zehirli";
        }

        if ((traits & MobDynamicTrait.CropRaider) != 0)
        {
            return english ? "Raiding Crops" : "Ekin Gagalıyor";
        }

        if ((traits & MobDynamicTrait.AggressiveTarget) != 0)
        {
            return english ? "Attacking" : "Saldırıyor";
        }

        if ((traits & MobDynamicTrait.StarvingPet) != 0)
        {
            return english ? "Hungry" : "Aç";
        }

        if ((traits & MobDynamicTrait.RareVariant) != 0)
        {
            return english ? "★ Rare" : "★ Nadir";
        }

        return string.Empty;
    }

    private static Dictionary<int, SpeciesBehaviorProfile> BuildProfiles()
    {
        return new Dictionary<int, SpeciesBehaviorProfile>(24)
        {
            // 1. Hava yaratıkları (geniş yay menzili + kanat çırpma titreşim filtresi)
            [CreatureCatalog.SeagullSpeciesCode] = new(
                CreatureCatalog.SeagullSpeciesCode,
                rangeMultiplier: 1.15f,
                passiveAggroRadiusMultiplier: 0.75f,
                postureSmoothingSpeed: 8.0f,
                liveBoundsWeight: 0.70f,
                isAerial: true,
                bodyScaleFactor: 0.92f),

            [CreatureCatalog.TypeStoneBird] = new(
                CreatureCatalog.TypeStoneBird,
                rangeMultiplier: 1.45f,
                passiveAggroRadiusMultiplier: 1.15f,
                postureSmoothingSpeed: 7.5f,
                liveBoundsWeight: 0.75f,
                isAerial: true,
                bodyScaleFactor: 1.00f),

            [CreatureCatalog.TypeStoneBirdCaravan] = new(
                CreatureCatalog.TypeStoneBirdCaravan,
                rangeMultiplier: 1.45f,
                passiveAggroRadiusMultiplier: 1.15f,
                postureSmoothingSpeed: 7.5f,
                liveBoundsWeight: 0.75f,
                isAerial: true,
                bodyScaleFactor: 1.00f),

            // 2. Su yaratıkları (Köpekbalığı sal ısırırken LoS blok bypass + sakin devriye yarıçapı)
            [CreatureCatalog.TypeShark] = new(
                CreatureCatalog.TypeShark,
                rangeMultiplier: 1.08f,
                passiveAggroRadiusMultiplier: 0.62f,
                postureSmoothingSpeed: 10.5f,
                liveBoundsWeight: 0.90f,
                bypassBlockOcclusionWhenAttackingRaft: true,
                isAquatic: true,
                bodyScaleFactor: 1.00f),

            [CreatureCatalog.TypePufferFish] = new(
                CreatureCatalog.TypePufferFish,
                rangeMultiplier: 0.95f,
                passiveAggroRadiusMultiplier: 0.85f,
                postureSmoothingSpeed: 9.0f,
                liveBoundsWeight: 0.85f,
                isAquatic: true,
                bodyScaleFactor: 0.92f),

            [CreatureCatalog.TypeAnglerFish] = new(
                CreatureCatalog.TypeAnglerFish,
                rangeMultiplier: 1.05f,
                passiveAggroRadiusMultiplier: 0.95f,
                postureSmoothingSpeed: 9.5f,
                liveBoundsWeight: 0.90f,
                isAquatic: true,
                bodyScaleFactor: 1.00f),

            // 3. Ağır kara yırtıcıları ve hücum yaratıkları (şaha kalkma/sıçrama canlı tavan takibi)
            [CreatureCatalog.TypeBoar] = new(
                CreatureCatalog.TypeBoar,
                rangeMultiplier: 1.05f,
                passiveAggroRadiusMultiplier: 1.05f,
                postureSmoothingSpeed: 12.5f,
                liveBoundsWeight: 1.0f,
                bodyScaleFactor: 1.00f),

            [CreatureCatalog.TypePig] = new(
                CreatureCatalog.TypePig,
                rangeMultiplier: 1.05f,
                passiveAggroRadiusMultiplier: 1.05f,
                postureSmoothingSpeed: 12.5f,
                liveBoundsWeight: 1.0f,
                bodyScaleFactor: 1.00f),

            [CreatureCatalog.TypeBear] = new(
                CreatureCatalog.TypeBear,
                rangeMultiplier: 1.12f,
                passiveAggroRadiusMultiplier: 1.10f,
                postureSmoothingSpeed: 12.5f,
                liveBoundsWeight: 1.0f,
                bodyScaleFactor: 1.10f),

            [CreatureCatalog.TypePolarBear] = new(
                CreatureCatalog.TypePolarBear,
                rangeMultiplier: 1.15f,
                passiveAggroRadiusMultiplier: 1.12f,
                postureSmoothingSpeed: 12.5f,
                liveBoundsWeight: 1.0f,
                bodyScaleFactor: 1.10f),

            [CreatureCatalog.TypeHyena] = new(
                CreatureCatalog.TypeHyena,
                rangeMultiplier: 1.10f,
                passiveAggroRadiusMultiplier: 1.08f,
                postureSmoothingSpeed: 13.0f,
                liveBoundsWeight: 1.0f,
                bodyScaleFactor: 1.00f),

            // 4. Çevik / zırhlı / mekanik düşmanlar
            [CreatureCatalog.TypeRat] = new(
                CreatureCatalog.TypeRat,
                rangeMultiplier: 0.90f,
                passiveAggroRadiusMultiplier: 0.88f,
                postureSmoothingSpeed: 13.5f,
                liveBoundsWeight: 0.85f,
                bodyScaleFactor: 0.92f),

            [CreatureCatalog.TypeRatTangaroa] = new(
                CreatureCatalog.TypeRatTangaroa,
                rangeMultiplier: 0.92f,
                passiveAggroRadiusMultiplier: 0.90f,
                postureSmoothingSpeed: 13.5f,
                liveBoundsWeight: 0.85f,
                bodyScaleFactor: 0.92f),

            [CreatureCatalog.TypeRoach] = new(
                CreatureCatalog.TypeRoach,
                rangeMultiplier: 0.95f,
                passiveAggroRadiusMultiplier: 0.95f,
                postureSmoothingSpeed: 12.0f,
                liveBoundsWeight: 0.90f,
                hasArmorState: true,
                bodyScaleFactor: 0.92f),

            [CreatureCatalog.TypeButlerBot] = new(
                CreatureCatalog.TypeButlerBot,
                rangeMultiplier: 1.00f,
                passiveAggroRadiusMultiplier: 0.95f,
                postureSmoothingSpeed: 11.0f,
                liveBoundsWeight: 0.95f,
                bodyScaleFactor: 1.10f),

            // 5. Boss / Alfa yaratıklar (%25/%50/%75 faz çentikleri + geniş menzil + kalkan/iyileşme)
            [CreatureCatalog.TypeMamaBear] = new(
                CreatureCatalog.TypeMamaBear,
                rangeMultiplier: 1.12f,
                passiveAggroRadiusMultiplier: 1.35f,
                postureSmoothingSpeed: 12.0f,
                liveBoundsWeight: 1.0f,
                bossPhaseTickCount: 3,
                bodyScaleFactor: 1.08f),

            [CreatureCatalog.TypeBossVaruna] = new(
                CreatureCatalog.TypeBossVaruna,
                rangeMultiplier: 1.15f,
                passiveAggroRadiusMultiplier: 1.35f,
                postureSmoothingSpeed: 10.5f,
                liveBoundsWeight: 0.95f,
                isAquatic: true,
                hasArmorState: true,
                bossPhaseTickCount: 3,
                bodyScaleFactor: 1.08f),

            [CreatureCatalog.TypeHyenaBoss] = new(
                CreatureCatalog.TypeHyenaBoss,
                rangeMultiplier: 1.12f,
                passiveAggroRadiusMultiplier: 1.35f,
                postureSmoothingSpeed: 13.0f,
                liveBoundsWeight: 1.0f,
                hasArmorState: true,
                bossPhaseTickCount: 3,
                bodyScaleFactor: 1.08f),

            // 6. Ada vahşi & sal evcil hayvanları
            [CreatureCatalog.TypeLlama] = new(
                CreatureCatalog.TypeLlama,
                rangeMultiplier: 1.0f,
                passiveAggroRadiusMultiplier: 0.80f,
                postureSmoothingSpeed: 10.0f,
                liveBoundsWeight: 0.95f,
                bodyScaleFactor: 1.10f),

            [CreatureCatalog.TypeGoat] = new(
                CreatureCatalog.TypeGoat,
                rangeMultiplier: 1.0f,
                passiveAggroRadiusMultiplier: 0.80f,
                postureSmoothingSpeed: 10.0f,
                liveBoundsWeight: 0.95f,
                bodyScaleFactor: 1.00f),

            [CreatureCatalog.TypeChicken] = new(
                CreatureCatalog.TypeChicken,
                rangeMultiplier: 0.92f,
                passiveAggroRadiusMultiplier: 0.75f,
                postureSmoothingSpeed: 10.5f,
                liveBoundsWeight: 0.85f,
                bodyScaleFactor: 0.92f),
        };
    }
}
