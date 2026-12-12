using System.Globalization;
using RaftSimplified.MobHealthBar.Core;
using Xunit;

namespace RaftSimplified.MobHealthBar.Tests;

public sealed class CreatureCatalogTests
{
    [Theory]
    [InlineData(CreatureCatalog.TypeShark, "Köpekbalığı", "Shark", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeStoneBird, "Çığlıkçı Kuş", "Screecher", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeStoneBirdCaravan, "Beyaz Çığlıkçı Kuş", "White Screecher", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypePufferFish, "Balon Balığı", "Poison-Puffer", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeBoar, "Yaban Domuzu", "Warthog", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypePig, "Çamur Domuzu", "Mudhog", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeRat, "Sinsi Sıçan", "Lurker", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeRatTangaroa, "Laboratuvar Sıçanı", "Lab Lurker", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeBear, "Ayı", "Bear", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypePolarBear, "Kutup Ayısı", "Polar Bear", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeAnglerFish, "Fener Balığı", "Anglerfish", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeButlerBot, "Hizmetçi Robot", "Butler-Bot", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeRoach, "Buz Böceği", "Scuttler", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeHyena, "Sırtlan", "Hyena", MobCategory.Hostile)]
    [InlineData(CreatureCatalog.TypeMamaBear, "Anne Ayı", "Mama Bear", MobCategory.Boss)]
    [InlineData(CreatureCatalog.TypeBossVaruna, "Gergedan Köpekbalığı", "Rhino Shark", MobCategory.Boss)]
    [InlineData(CreatureCatalog.TypeHyenaBoss, "Alfa Sırtlan", "Alpha", MobCategory.Boss)]
    [InlineData(CreatureCatalog.TypeLlama, "Lama", "Llama", MobCategory.Domestic)]
    [InlineData(CreatureCatalog.TypeGoat, "Keçi", "Goat", MobCategory.Domestic)]
    [InlineData(CreatureCatalog.TypeChicken, "Tavuk", "Clucker", MobCategory.Domestic)]
    public void ResolveByBehaviourType_MapsAllRaftCreaturesAccurately(
        int typeCode,
        string expectedTr,
        string expectedEn,
        MobCategory expectedCategory)
    {
        CreatureDescriptor desc = CreatureCatalog.ResolveByBehaviourType(typeCode);

        Assert.Equal(expectedCategory, desc.Category);
        Assert.Equal(expectedTr, desc.GetDisplayName(MobLanguageMode.Turkish));
        Assert.Equal(expectedEn, desc.GetDisplayName(MobLanguageMode.English));
        Assert.True(desc.BaselineHeight > 0.3f);
        Assert.True(desc.MaxHeight > desc.MinHeight);
    }

    [Fact]
    public void ResolveSeagull_ReturnsAccurateTurkishAndEnglishNames()
    {
        CreatureDescriptor seagull = CreatureCatalog.ResolveSeagull();

        Assert.Equal(MobCategory.Hostile, seagull.Category);
        Assert.Equal("Martı", seagull.TurkishName);
        Assert.Equal("Seagull", seagull.EnglishName);
    }

    [Theory]
    [InlineData(CreatureCatalog.TypeNone)]
    [InlineData(CreatureCatalog.TypeTest)]
    [InlineData(CreatureCatalog.TypeBugSwarmBee)]
    [InlineData(CreatureCatalog.TypePuffin)]
    [InlineData(CreatureCatalog.TypeDolphin)]
    [InlineData(CreatureCatalog.TypeWhale)]
    [InlineData(CreatureCatalog.TypeBirdPack)]
    [InlineData(CreatureCatalog.TypeTurtle)]
    [InlineData(CreatureCatalog.TypeStingray)]
    [InlineData(32)] // NPC_Annisa
    [InlineData(39)] // NPC_Max
    [InlineData(47)] // NPC_Vanessa
    public void ExcludedAmbientAndStoryNpcTypes_AreMarkedExcluded(int excludedCode)
    {
        CreatureDescriptor desc = CreatureCatalog.ResolveByBehaviourType(excludedCode);
        Assert.Equal(MobCategory.Excluded, desc.Category);
    }

    [Theory]
    [InlineData("AI_NetworkBehaviour_GiantCrab(Clone)", "Giant Crab")]
    [InlineData("Enemy_DeepSeaKraken_Prefab", "Deep Sea Kraken")]
    [InlineData("AI_StateMachine_FireBoar_02(Clone)", "Fire Boar")]
    [InlineData("Monster_coral_golem", "Coral Golem")]
    public void UnknownModdedCreatureType_FormatsCleanReadableFallbackName(string rawPrefabName, string expectedFormatted)
    {
        CultureInfo beforeCulture = CultureInfo.CurrentCulture;
        CreatureDescriptor desc = CreatureCatalog.ResolveByBehaviourType(999, rawPrefabName);

        Assert.Equal(MobCategory.Hostile, desc.Category);
        Assert.Equal(expectedFormatted, desc.TurkishName);
        Assert.Equal(expectedFormatted, desc.EnglishName);
        Assert.Same(beforeCulture, CultureInfo.CurrentCulture);
    }

    [Fact]
    public void UnknownModdedCreatureWithEmptyName_FallsBackToDefaultLabel()
    {
        CreatureDescriptor desc = CreatureCatalog.ResolveByBehaviourType(888, "   ");
        Assert.Equal("Yaratık", desc.GetDisplayName(MobLanguageMode.Turkish));
        Assert.Equal("Creature", desc.GetDisplayName(MobLanguageMode.English));
    }

    [Fact]
    public void ClampMeasuredHeight_RespectsSpeciesBoundsAndScaleMultiplier()
    {
        CreatureDescriptor rat = CreatureCatalog.ResolveByBehaviourType(CreatureCatalog.TypeRat);
        CreatureDescriptor mamaBear = CreatureCatalog.ResolveByBehaviourType(CreatureCatalog.TypeMamaBear);

        // Geçersiz ölçümde baseline + padding döner
        float fallbackRat = rat.ClampMeasuredHeight(0f, 1f);
        Assert.Equal(rat.BaselineHeight + rat.HeadPadding, fallbackRat, 3);

        // Devasa hatalı trigger ölçümü türün MaxHeight sınırına kırpılır
        float clampedRat = rat.ClampMeasuredHeight(12f, 1f);
        Assert.Equal(rat.MaxHeight + rat.HeadPadding, clampedRat, 3);

        // Anne Ayı her zaman küçük fareden çok daha yüksek baş üstü ankora sahiptir
        float bearAnchor = mamaBear.ClampMeasuredHeight(3.0f, 1.1f);
        Assert.True(bearAnchor > clampedRat * 2.2f);
    }
}
