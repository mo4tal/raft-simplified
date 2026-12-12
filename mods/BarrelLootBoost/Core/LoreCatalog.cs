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
        Title = (title ?? string.Empty).Trim();
        StoryText = (storyText ?? string.Empty).Trim();
        NextHint = (nextHint ?? string.Empty).Trim();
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
    /// Mevcut teknoloji evresi, 15'li ustalık seviyesi ve kurtarma XP'sine göre
    /// sıradaki açılabilir ilk seyir kaydını döner (her varilde en fazla 1 kayıt açılır).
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

            // Hikâye sıralı açılır; bir bölüm kilitliyse sonrakilere atlanmaz.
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
                title: "Tahta Parçaları Arasında",
                storyText:
                    "Buzullar eriyip kıyılar sulara gömüldüğünde Ufuk Konvoyu yüzlerce küçük salla açığa çıktı. " +
                    "Arkadan gelen kazazedeler yaşasın diye varillere kalas ve halat mühürledik.",
                nextHint: "Denizden varil toplamaya devam et (Sv. 2 / 12 XP).",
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
                title: "Paslı Kancanın Menzili",
                storyText:
                    "Konvoyun öncü gözcüsü Demirci Kaptan, fırtınada dağılan kasalara çivi ve hurda bıraktı: " +
                    "'Okyanus cimri değildir; yeter ki kancanı sabırla savur.'",
                nextHint: "Sv. 3'e ulaş (28 XP) ve Araştırma Masası kurmaya hazırlan.",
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
                title: "Fener Kulesi Frekansı",
                storyText:
                    "Ufukta eğri bir Radyo Kulesi belirdi ama çıplak ahşap salımız fırtınaya dayanamadı. " +
                    "Kuleye varacak olanlar önce kili ve metali ateşte eritmeyi öğrenmeli.",
                nextHint: "Evre 1'i açmak için Eritme Fırını (Smelter) veya Metal Külçe araştır.",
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
                title: "İlk Potanın Kıvılcımı",
                storyText:
                    "Eritme fırınını yaktığımız gece köpekbalıkları salın çevresini sardı. " +
                    "Mercan kayalıklarındaki deniz yosunu ve metal cevheri konvoyun kaderini değiştirdi.",
                nextHint: "Evre 1 içinde varil toplayarak Sv. 5'e yüksel (65 XP).",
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
                title: "Zırhlı Omurga Planı",
                storyText:
                    "Konvoy marangozu salın dış kenarlarını metal levhalarla zırhladı. " +
                    "'Temelini sağlamlaştıran sal ne köpekbalığından ne dalgadan korkar' diye not düşmüş.",
                nextHint: "Sv. 6 için 90 XP biriktir ve Radyo Kulesi sinyallerini ara.",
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
                    "Radyo Kulesi'nin tepesinden parazitli bir acil çağrı yakaladık: Vasagatan adında terk edilmiş bir yat. " +
                    "Alıcı, anten ve bakır devre kurabilenler rotayı oraya çevirsin.",
                nextHint: "Evre 2 için Alıcı (Receiver), Anten veya Bakır Külçe araştır ya da Vasagatan'a ulaş.",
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
                    "Karanlık yatın kamarasında eski mektuplar ve yedek devre kartları bulduk. " +
                    "Kaptan köşkündeki seyir defteri kuzeydeki çam ormanlarını, Balboa Adası'nı gösteriyor.",
                nextHint: "Evre 2'de kurtarma ustalığını Sv. 8'e taşı (155 XP).",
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
                title: "Balboa'nın Çam Kokusu",
                storyText:
                    "Rüzgâr ters esiyordu; motor çarkı ve dümen olmasa kayalıklara yaklaşamazdık. " +
                    "Ormandaki ayıların koruduğu mağaralarda ve arı kovanlarında yeni bir yakıtın sırrı saklı.",
                nextHint: "Sv. 9 için 195 XP topla ve biyoyakıt araştırmalarına yönel.",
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
                title: "Rüzgârın Taşıdığı Frekans",
                storyText:
                    "Balboa röle istasyonları devreye girince konvoyun hayatta kalan kollarından haber aldık: " +
                    "Güneyde Karavan Kasabası ve okyanus ortasındaki kubbeli şehir Tangaroa varmış.",
                nextHint: "Evre 3 için Biyoyakıt Arıtıcı, Bal Peteği araştır veya Karavan/Tangaroa'ya ulaş.",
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
                title: "Karavan Kasabası Atölyeleri",
                storyText:
                    "Paslı konteyner kulelerinden kurulu kasaba boşalmıştı; revir çadırlarında güçlü merhemler " +
                    "ve balon balıklarından üretilen patlayıcı toz formülleri hâlâ duruyordu.",
                nextHint: "Evre 3 içinde Sv. 11 için 290 XP biriktir.",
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
                title: "Tangaroa'nın Solgun Kubbesi",
                storyText:
                    "Yüzen cennet diye anılan Tangaroa kubbesi kendi yöneticilerinin kibrine yenilmiş. " +
                    "Geri dönüşüm preslerinden çıkan çöp küpleri artık açık deniz ticaretinin kalbi.",
                nextHint: "Sv. 12 için 345 XP topla ve derin deniz koordinatlarını çöz.",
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
                title: "Derin Suların Çağrısı: Varuna",
                storyText:
                    "Tangaroa kulesi denize fırladığında son seyir defteri ortaya çıktı: " +
                    "Yarısı sulara gömülü dev vinç ikizleri Varuna Noktası'nda titanyum ve elektrik çağı başlıyor.",
                nextHint: "Evre 4 için Elektrikli Eritme Fırını, Pil Şarj Cihazı, Titanyum araştır veya Varuna Noktası'na ulaş.",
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
                title: "Varuna'nın Karanlık Derinliği",
                storyText:
                    "Batık katlarda dev köpekbalığı ve fener balıklarıyla çarpıştık ama vinç kasalarındaki " +
                    "titanyum cevherini çıkardık. Salımız artık kendi elektriğini üreten yüzen bir kale.",
                nextHint: "Buzul rotası Temperance yolunda Sv. 14'e ulaş (475 XP).",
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
                title: "Temperance Buzul Fırtınası",
                storyText:
                    "Kuzey kutup kubbelerinde donmuş laboratuvarları ve gözlemevini aştık. " +
                    "Duvardaki son harita Ufuk Konvoyu'nun kurduğu gerçek sığınağı gösteriyor: Utopia.",
                nextHint: "Son kayıt #15 için Sv. 15'e (550 XP) ulaş!",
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
                title: "Utopia Limanı: Konvoyun Mirası",
                storyText:
                    "Son mühürlü konvoy varili! Ufuk Filosu fırtınalarda dağılsa da bıraktığı her iz seni buraya taşıdı. " +
                    "Sonsuz okyanus artık bir sürgün yeri değil, senin evin Kaptan.",
                nextHint: "Tüm Konvoy Kayıtları tamamlandı! Maksimum bereket bonusu kalıcı olarak aktif.",
                relicRewards: new[]
                {
                    new ItemGrant("TitaniumIngot", 4),
                    new ItemGrant("Battery_Advanced", 2),
                    new ItemGrant("ClayPlate_SharkDinner", 1),
                }),
        };
    }
}
