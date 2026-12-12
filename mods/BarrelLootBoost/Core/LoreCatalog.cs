using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public sealed class LoreChapter
{
    public int Id { get; }
    public ProgressionStage RequiredStage { get; }
    public int RequiredLevel { get; }
    public int RequiredSalvageXp { get; }
    public string CodeName { get; }
    public string Title { get; }
    public string StoryText { get; }
    public string NextHint { get; }
    public IReadOnlyList<ItemGrant> RelicRewards { get; }

    public LoreChapter(
        int id,
        ProgressionStage requiredStage,
        int requiredLevel,
        int requiredSalvageXp,
        string codeName,
        string title,
        string storyText,
        string nextHint,
        IReadOnlyList<ItemGrant> relicRewards)
    {
        if (id < 1 || id > 30)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        Id = id;
        RequiredStage = requiredStage;
        RequiredLevel = Math.Clamp(requiredLevel, 1, DetailedMasteryInfo.MaxLevel);
        RequiredSalvageXp = Math.Max(0, requiredSalvageXp);
        CodeName = AsciiTurkish.Sanitize(codeName ?? string.Empty);
        Title = AsciiTurkish.Sanitize(title ?? string.Empty);
        StoryText = AsciiTurkish.Sanitize(storyText ?? string.Empty);
        NextHint = AsciiTurkish.Sanitize(nextHint ?? string.Empty);
        RelicRewards = relicRewards ?? Array.Empty<ItemGrant>();
    }
}

public static class LoreCatalog
{
    public const int TotalChapters = 15;

    private static readonly IReadOnlyList<LoreChapter> Chapters = BuildChapters();

    public static IReadOnlyList<LoreChapter> All => Chapters;

    public static LoreChapter? GetById(int id)
    {
        if (id < 1 || id > Chapters.Count)
        {
            return null;
        }

        return Chapters[id - 1];
    }

    public static int CountUnlocked(uint unlockedMask)
    {
        int count = 0;
        for (int i = 1; i <= TotalChapters; i++)
        {
            if (IsUnlocked(unlockedMask, i))
            {
                count++;
            }
        }

        return count;
    }

    public static bool IsUnlocked(uint unlockedMask, int chapterId)
    {
        if (chapterId < 1 || chapterId > TotalChapters)
        {
            return false;
        }

        uint bit = 1u << (chapterId - 1);
        return (unlockedMask & bit) != 0u;
    }

    public static uint MarkUnlocked(uint unlockedMask, int chapterId)
    {
        if (chapterId < 1 || chapterId > TotalChapters)
        {
            return unlockedMask;
        }

        return unlockedMask | (1u << (chapterId - 1));
    }

    public static LoreChapter? GetLatestUnlocked(uint unlockedMask)
    {
        for (int i = TotalChapters; i >= 1; i--)
        {
            if (IsUnlocked(unlockedMask, i))
            {
                return Chapters[i - 1];
            }
        }

        return null;
    }

    public static LoreChapter? GetNextLocked(uint unlockedMask)
    {
        for (int i = 1; i <= TotalChapters; i++)
        {
            if (!IsUnlocked(unlockedMask, i))
            {
                return Chapters[i - 1];
            }
        }

        return null;
    }

    /// <summary>
    /// Mevcut teknoloji evresi, 15'li ustalik seviyesi ve kurtarma XP'sine gore
    /// siradaki acilabilir ilk Lore kaydini doner (her varilde en fazla 1 kayit acilir).
    /// </summary>
    public static LoreChapter? FindNextEligibleToUnlock(
        uint unlockedMask,
        ProgressionStage currentStage,
        int currentLevel,
        int salvageXp)
    {
        for (int i = 0; i < Chapters.Count; i++)
        {
            LoreChapter chapter = Chapters[i];
            if (IsUnlocked(unlockedMask, chapter.Id))
            {
                continue;
            }

            if (currentStage >= chapter.RequiredStage &&
                currentLevel >= chapter.RequiredLevel &&
                salvageXp >= chapter.RequiredSalvageXp)
            {
                return chapter;
            }

            // Hikaye sirali acilir; bir bolum kilitliyse sonrakilere atlanmaz.
            break;
        }

        return null;
    }

    private static IReadOnlyList<LoreChapter> BuildChapters()
    {
        return new[]
        {
            new LoreChapter(
                id: 1,
                requiredStage: ProgressionStage.Stage0_EarlyRaft,
                requiredLevel: 1,
                requiredSalvageXp: 3,
                codeName: "UFUK-01",
                title: "Tahta Parcalari Arasinda",
                storyText:
                    "Buzullar eriyip kiyilar sulara gomuldugunde Ufuk Konvoyu yuzlerce kucuk salla aciga cikti. " +
                    "Arkadan gelen kazazedeler yasasin diye varillere kalas ve halat muhurledik.",
                nextHint: "Denizden varil toplamaya devam et (Sv.2 / 12 XP).",
                relicRewards: new[]
                {
                    new ItemGrant("Plank", 4),
                    new ItemGrant("Plastic", 4),
                    new ItemGrant("Rope", 2),
                }),

            new LoreChapter(
                id: 2,
                requiredStage: ProgressionStage.Stage0_EarlyRaft,
                requiredLevel: 2,
                requiredSalvageXp: 12,
                codeName: "UFUK-02",
                title: "Pasli Kancanin Menzili",
                storyText:
                    "Konvoyun oncu gozcusu Demirci Kaptan, firtinada dagilan kasalara civi ve hurda birakti: " +
                    "'Okyanus cimri degildir, yeter ki kancani sabirla savur.'",
                nextHint: "Sv.3'e ulas (28 XP) ve Arastirma Masasi kurmaya hazirlan.",
                relicRewards: new[]
                {
                    new ItemGrant("Scrap", 3),
                    new ItemGrant("Nail", 4),
                    new ItemGrant("Cooked_Potato", 3),
                }),

            new LoreChapter(
                id: 3,
                requiredStage: ProgressionStage.Stage0_EarlyRaft,
                requiredLevel: 3,
                requiredSalvageXp: 28,
                codeName: "UFUK-03",
                title: "Fener Kulesi Frekansi",
                storyText:
                    "Ufukta egri bir Radyo Kulesi belirdi ama ciplak ahsap salimiz firtinaya dayanamadi. " +
                    "Kuleye varacak olanlar once kili ve metali ateste eritmeyi ogrenmeli.",
                nextHint: "Evre 1'i acmak icin Eritme Firini (Smelter) veya Metal Kulce arastir.",
                relicRewards: new[]
                {
                    new ItemGrant("Clay", 3),
                    new ItemGrant("Sand", 3),
                    new ItemGrant("HealingSalve", 1),
                }),

            new LoreChapter(
                id: 4,
                requiredStage: ProgressionStage.Stage1_SmelterMetal,
                requiredLevel: 4,
                requiredSalvageXp: 42,
                codeName: "UFUK-04",
                title: "Ilk Potanin Kivilcimi",
                storyText:
                    "Eritme firinini yaktigimiz gece kopekbaliklari salin cevresini sardi. " +
                    "Mercan kayaliklarindaki deniz yosunu ve metal cevheri konvoyun kaderini degistirdi.",
                nextHint: "Evre 1 icinde varil toplayarak Sv.5'e yuksel (65 XP).",
                relicRewards: new[]
                {
                    new ItemGrant("MetalIngot", 2),
                    new ItemGrant("VineGoo", 3),
                    new ItemGrant("Bolt", 2),
                }),

            new LoreChapter(
                id: 5,
                requiredStage: ProgressionStage.Stage1_SmelterMetal,
                requiredLevel: 5,
                requiredSalvageXp: 65,
                codeName: "UFUK-05",
                title: "Zirhli Omurga Plani",
                storyText:
                    "Konvoy marangozu salin dis kenarlarini metal levhalarla zirhladi. " +
                    "'Temelini saglamlastiran sal ne kopekbaligindan ne dalgadan korkar' diye yazmis.",
                nextHint: "Sv.6 icin 90 XP biriktir ve Radyo Kulesi sinyallerini ara.",
                relicRewards: new[]
                {
                    new ItemGrant("MetalIngot", 3),
                    new ItemGrant("Hinge", 2),
                    new ItemGrant("Leather", 2),
                }),

            new LoreChapter(
                id: 6,
                requiredStage: ProgressionStage.Stage1_SmelterMetal,
                requiredLevel: 6,
                requiredSalvageXp: 90,
                codeName: "UFUK-06",
                title: "Sessiz Yat: Vasagatan Sinyali",
                storyText:
                    "Radyo Kulesi'nin tepesinden parazitli bir acil cagri yakaladik: Vasagatan adinda terk edilmis bir yat. " +
                    "Alici, anten ve bakir devre kurabilenler rotayi oraya cevirsin.",
                nextHint: "Evre 2 icin Alici (Receiver), Anten veya Bakir Kulce arastir / Vasagatan'a ulas.",
                relicRewards: new[]
                {
                    new ItemGrant("Glass", 3),
                    new ItemGrant("MetalIngot", 2),
                    new ItemGrant("Cooked_GenericMeat", 3),
                }),

            new LoreChapter(
                id: 7,
                requiredStage: ProgressionStage.Stage2_NavigationCopper,
                requiredLevel: 7,
                requiredSalvageXp: 120,
                codeName: "UFUK-07",
                title: "Vasagatan Makine Dairesi",
                storyText:
                    "Karanlik yatin kamarasinda eski mektuplar ve yedek devre kartlari bulduk. " +
                    "Kaptan koskundeki seyir defteri kuzeydeki cam ormanlarini, Balboa Adasi'ni gosteriyor.",
                nextHint: "Evre 2'de kurtarma usteligini Sv.8'e tasi (155 XP).",
                relicRewards: new[]
                {
                    new ItemGrant("CopperIngot", 3),
                    new ItemGrant("CircuitBoard", 2),
                    new ItemGrant("Battery", 1),
                }),

            new LoreChapter(
                id: 8,
                requiredStage: ProgressionStage.Stage2_NavigationCopper,
                requiredLevel: 8,
                requiredSalvageXp: 155,
                codeName: "UFUK-08",
                title: "Balboa'nin Cam Kokusu",
                storyText:
                    "Ruzgar ters esiyordu; motor carki ve dumen olmasa kayaliklara yaklasamazdik. " +
                    "Ormandaki ayilarin korudugu magaralarda ve ari kovanlarinda yeni bir yakitin sirri sakli.",
                nextHint: "Sv.9 icin 195 XP topla ve biyoyakit arastirmalarina yonel.",
                relicRewards: new[]
                {
                    new ItemGrant("Wool", 2),
                    new ItemGrant("Arrow_Metal", 6),
                    new ItemGrant("Cooked_Salmon", 2),
                }),

            new LoreChapter(
                id: 9,
                requiredStage: ProgressionStage.Stage2_NavigationCopper,
                requiredLevel: 9,
                requiredSalvageXp: 195,
                codeName: "UFUK-09",
                title: "Ruzgarin Tasidigi Frekans",
                storyText:
                    "Balboa role istasyonlari devreye girince konvoyun hayatta kalan kollarindan haber aldik: " +
                    "Guneyde Karavan Kasabasi ve okyanus ortasindaki kubbeli sehir Tangaroa varmis.",
                nextHint: "Evre 3 icin Biyoyakit Aritici, Bal Petegi arastir veya Karavan/Tangaroa'ya ulas.",
                relicRewards: new[]
                {
                    new ItemGrant("CopperIngot", 2),
                    new ItemGrant("TradeToken", 1),
                    new ItemGrant("Jar_Honey", 2),
                }),

            new LoreChapter(
                id: 10,
                requiredStage: ProgressionStage.Stage3_BiofuelIndustry,
                requiredLevel: 10,
                requiredSalvageXp: 240,
                codeName: "UFUK-10",
                title: "Karavan Kasabasi Atolyeleri",
                storyText:
                    "Pasli konteyner kulelerinden kurulu kasaba bosalmisti; revir cadirlarinda guclu merhemler " +
                    "ve balon baliklarindan uretilen patlayici toz formulleri hala duruyordu.",
                nextHint: "Evre 3 icinde Sv.11 icin 290 XP biriktir.",
                relicRewards: new[]
                {
                    new ItemGrant("BioFuel", 2),
                    new ItemGrant("HealingSalve_Good", 2),
                    new ItemGrant("ExplosivePowder", 2),
                }),

            new LoreChapter(
                id: 11,
                requiredStage: ProgressionStage.Stage3_BiofuelIndustry,
                requiredLevel: 11,
                requiredSalvageXp: 290,
                codeName: "UFUK-11",
                title: "Tangaroa'nin Solgun Kubbesi",
                storyText:
                    "Yuzen cennet diye anilan Tangaroa kubbesi kendi yoneticilerinin kibrine yenilmis. " +
                    "Geri donusum preslerinden cikan hurda kupler artik acik deniz ticaretinin kalbi.",
                nextHint: "Sv.12 icin 345 XP topla ve derin deniz koordinatlarini coz.",
                relicRewards: new[]
                {
                    new ItemGrant("Trashcube", 2),
                    new ItemGrant("Claybowl_HeartyStew", 2),
                    new ItemGrant("HoneyComb", 3),
                }),

            new LoreChapter(
                id: 12,
                requiredStage: ProgressionStage.Stage3_BiofuelIndustry,
                requiredLevel: 12,
                requiredSalvageXp: 345,
                codeName: "UFUK-12",
                title: "Derin Sularin Cagrisi: Varuna",
                storyText:
                    "Tangaroa kulesi denize firladiginda son seyir defteri ortaya cikti: " +
                    "Yarisi sulara gomulu dev vinc ikizleri Varuna Point'te titanyum ve elektrik cagi basliyor.",
                nextHint: "Evre 4 icin Elektrikli Firin, Sarj Cihazi, Titanyum arastir veya Varuna'ya ulas.",
                relicRewards: new[]
                {
                    new ItemGrant("BioFuel", 3),
                    new ItemGrant("CircuitBoard", 2),
                    new ItemGrant("TradeToken", 2),
                }),

            new LoreChapter(
                id: 13,
                requiredStage: ProgressionStage.Stage4_TitaniumElectric,
                requiredLevel: 13,
                requiredSalvageXp: 405,
                codeName: "UFUK-13",
                title: "Varuna'nin Karanlik Derinligi",
                storyText:
                    "Batik katlarda dev kopekbaligi ve fener baliklariyla carpistik ama vinc kasalarindaki " +
                    "titanyum cevherini cikardik. Salimiz artik kendi elektrigini ureten yuzen bir kale.",
                nextHint: "Buzul rotasi Temperance yolunda Sv.14'e ulas (475 XP).",
                relicRewards: new[]
                {
                    new ItemGrant("TitaniumIngot", 2),
                    new ItemGrant("HealingSalve_Good", 2),
                    new ItemGrant("Battery_Advanced", 1),
                }),

            new LoreChapter(
                id: 14,
                requiredStage: ProgressionStage.Stage4_TitaniumElectric,
                requiredLevel: 14,
                requiredSalvageXp: 475,
                codeName: "UFUK-14",
                title: "Temperance Buzul Firtinasi",
                storyText:
                    "Kuzey kutup kubbelerinde donmus laboratuvarlari ve gozlemevini astik. " +
                    "Duvardaki son harita Ufuk Konvoyu'nun kurdugu gercek siginagi gosteriyor: Utopia.",
                nextHint: "Son kayit #15 icin Sv.15'e (550 XP) ulas!",
                relicRewards: new[]
                {
                    new ItemGrant("TitaniumIngot", 3),
                    new ItemGrant("Arrow_Titanium", 6),
                    new ItemGrant("ClayPlate_BBQ", 1),
                }),

            new LoreChapter(
                id: 15,
                requiredStage: ProgressionStage.Stage4_TitaniumElectric,
                requiredLevel: 15,
                requiredSalvageXp: 550,
                codeName: "UFUK-15",
                title: "Utopia Limani: Konvoyun Mirasi",
                storyText:
                    "Son muhurlu konvoy varili! Ufuk Filosu firtinalarda dagilsa da biraktigi her iz seni buraya tasidi. " +
                    "Sonsuz okyanus artik bir surgun yeri degil, senin evin Kaptan.",
                nextHint: "Tum Konvoy Kayitlari tamamlandi! Maksimum bereket bonusu kalici olarak aktif.",
                relicRewards: new[]
                {
                    new ItemGrant("TitaniumIngot", 4),
                    new ItemGrant("Battery_Advanced", 2),
                    new ItemGrant("ClayPlate_SharkDinner", 1),
                }),
        };
    }
}
