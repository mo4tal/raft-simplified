using System.Collections.Generic;

namespace RaftSimplified.TurkishLocalization.Core.TranslationDictionary;

internal static class BlockTerms
{
    public static void Populate(Dictionary<string, string> d)
    {
        // === Temel Sal Yapı Blokları (Ahşap, Saz ve Sağlam Ahşap / Tier 3) ===
        d["Block/Repair"] = "Onar@Hasar görmüş sal parçalarını onarır.";
        d["Block/SetFortified"] = "Zırhla@";
        d["Block/FoundationArmor"] = "Temel zırhı@Sal temellerinize köpekbalığı saldırılarına karşı tam koruma sağlar.";
        d["Block/FoundationCounter"] = "Temel sayacı@Salınızdaki temel sayısını sizin yerinize takip eder.";
        d["Block/DetailPlank"] = "Detay kalası@Sal tasarımınıza ince ahşap detaylar katmanızı sağlar.";
        d["Block/DrawBridgeShort"] = "Kısa açılır köprü@Salınızın iki bölümünü birbirine bağlar.";
        d["Block/DrawBridgeLong"] = "Uzun açılır köprü@Salınızın iki bölümünü birbirine bağlar.";

        d["Block/Upgrade_Wood"] = "Ahşap ile değiştir@";
        d["Block/Upgrade_Thatch"] = "Saz ile değiştir@";
        d["Block/Upgrade_Tier3"] = "Sağlam ahşap ile değiştir@";

        d["Block/Foundation_Wood"] = "Sal temeli@Salınızı alt kattan genişletmek için kullanılır.";
        d["Block/Foundation_Triangular_Wood"] = "Üçgen sal temeli@Salınızı alt kattan genişletmek için kullanılır.";
        d["Block/Foundation_Tier3"] = "Sağlam sal temeli@Salınızı alt kattan genişletmek için kullanılır.";
        d["Block/Foundation_Triangular_Tier3"] = "Üçgen sağlam sal temeli@Salınızı alt kattan genişletmek için kullanılır.";

        d["Block/Floor_Wood"] = "Ahşap zemin@Üst katlar ve tavan inşa etmek için kullanılır. Boşluğa kurulamaz.";
        d["Block/Floor_Triangular_Wood"] = "Üçgen ahşap zemin@Üst katlar ve tavan inşa etmek için kullanılır. Boşluğa kurulamaz.";
        d["Block/Floor_Tier3"] = "Sağlam ahşap zemin@Üst katlar ve tavan inşa etmek için kullanılır. Boşluğa kurulamaz.";
        d["Block/Floor_Triangular_Tier3"] = "Üçgen sağlam ahşap zemin@Üst katlar ve tavan inşa etmek için kullanılır. Boşluğa kurulamaz.";

        d["Block/HalfFloor_Wood"] = "Yükseltilmiş zemin@Duvar yüksekliğinin yarısında yer alan ara zemin.";
        d["Block/HalfFloor_Triangular_Wood"] = "Üçgen yükseltilmiş zemin@Duvar yüksekliğinin yarısında yer alan ara zemin.";
        d["Block/HalfFloor_Tier3"] = "Yükseltilmiş sağlam zemin@Duvar yüksekliğinin yarısında yer alan ara zemin.";
        d["Block/HalfFloor_Triangular_Tier3"] = "Üçgen yükseltilmiş sağlam zemin@Duvar yüksekliğinin yarısında yer alan ara zemin.";

        d["Block/Pillar_Wood"] = "Ahşap sütun@Üst katları taşımak için destek sağlar.";
        d["Block/HalfPillar_Wood"] = "Yarım ahşap sütun@Üst katları taşımak için destek sağlar.";
        d["Block/Pillar_Tier3"] = "Sağlam ahşap sütun@Üst katları taşımak için destek sağlar.";
        d["Block/HalfPillar_Tier3"] = "Yarım sağlam ahşap sütun@Üst katları taşımak için destek sağlar.";
        d["Block/HorizontalPillar_Wood"] = "Yatay ahşap kiriş@Üst katları taşımak için destek sağlar.";
        d["Block/HorizontalPillar_Tier3"] = "Yatay sağlam ahşap kiriş@Üst katları taşımak için destek sağlar.";
        d["Block/HorizontalHalfPillar_Wood"] = "Yatay yarım ahşap kiriş@Üst katları taşımak için destek sağlar.";
        d["Block/HorizontalHalfPillar_Tier3"] = "Yatay yarım sağlam ahşap kiriş@Üst katları taşımak için destek sağlar.";

        d["Block/Stair_Wood"] = "Merdiven@Bir kattan diğerine çıkmak için birebir.";
        d["Block/HalfStair_Wood"] = "Yarım merdiven@Yarım duvar yüksekliğine ulaşmanızı sağlar.";
        d["Block/Stair_Tier3"] = "Sağlam merdiven@Bir kattan diğerine çıkmak için birebir.";
        d["Block/HalfStair_Tier3"] = "Yarım sağlam merdiven@Yarım duvar yüksekliğine ulaşmanızı sağlar.";
        d["Block/SpiralStair"] = "Döner merdiven@Daha şık bir kat merdiveni.";
        d["Block/SpiralStairHalf"] = "Yarım döner merdiven@Daha şık bir yarım merdiven.";
        d["Block/Ladder"] = "Dik merdiven@Yukarı ve aşağı tırmanmanın pratik yolu.";
        d["Block/Ladder_Half"] = "Yarım dik merdiven@Yukarı ve aşağı tırmanmanın pratik yolu.";
        d["Block/Ladder_Tier3"] = "Sağlam dik merdiven@Yukarı ve aşağı tırmanmanın pratik yolu.";
        d["Block/Ladder_Tier3_Half"] = "Yarım sağlam dik merdiven@Yukarı ve aşağı tırmanmanın pratik yolu.";

        d["Block/Fence_Plank"] = "Kalas çit@Saldan denize düşmenizi önler.";
        d["Block/Fence_Rope"] = "Halat korkuluk@Saldan denize düşmenizi önler.";
        d["Block/Fence_Tier3"] = "Sağlam ahşap çit@Saldan denize düşmenizi önler.";

        d["Block/Wall_Wood"] = "Ahşap duvar@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Wall_Thatch"] = "Saz duvar@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Wall_Tier3"] = "Sağlam ahşap duvar@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Wall_Slope_Wood"] = "Üçgen ahşap duvar@Üçgen çatı boşluklarını kapatır.";
        d["Block/Wall_Slope_Thatch"] = "Üçgen saz duvar@Üçgen çatı boşluklarını kapatır.";
        d["Block/Wall_Slope_Tier3"] = "Üçgen sağlam ahşap duvar@Üçgen çatı boşluklarını kapatır.";
        d["Block/Wall_VSlope_Wood"] = "Piramit ahşap duvar@Piramit çatı boşluklarını kapatır.";
        d["Block/Wall_VSlope_Thatch"] = "Piramit saz duvar@Piramit çatı boşluklarını kapatır.";
        d["Block/Wall_VSlope_Tier3"] = "Piramit sağlam ahşap duvar@Piramit çatı boşluklarını kapatır.";
        d["Block/HalfWall_Wood"] = "Yarım ahşap duvar@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/HalfWall_Thatch"] = "Yarım saz duvar@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/HalfWall_Tier3"] = "Yarım sağlam ahşap duvar@Üst katlar için taşıyıcı destek sağlar.";

        d["Block/Window_Wood"] = "Ahşap pencere@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Window_Thatch"] = "Saz pencere@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Window_Tier3"] = "Sağlam ahşap pencere@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Window_Wood_Half"] = "Yarım ahşap pencere@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Window_Thatch_Half"] = "Yarım saz pencere@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Window_Tier3_Half"] = "Yarım sağlam ahşap pencere@Üst katlar için taşıyıcı destek sağlar.";

        d["Block/Door_Wood"] = "Ahşap kapı@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Door_Thatch"] = "Saz kapı@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Door_Tier3"] = "Sağlam ahşap kapı@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Gate_Wood"] = "Ahşap bahçe kapısı@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Gate_Thatch"] = "Saz bahçe kapısı@Üst katlar için taşıyıcı destek sağlar.";
        d["Block/Gate_Tier3"] = "Sağlam ahşap bahçe kapısı@Üst katlar için taşıyıcı destek sağlar.";

        // === Çatı Parçaları ===
        d["Block/Roof_Straight_Wood"] = "Ahşap çatı@Başınızı yağmurdan ve güneşten korur.";
        d["Block/Roof_Straight_Thatch"] = "Saz çatı@Başınızı yağmurdan ve güneşten korur.";
        d["Block/Roof_Straight_Tier3"] = "Sağlam ahşap çatı@Başınızı yağmurdan ve güneşten korur.";
        d["Block/Roof_Corner_Wood"] = "Ahşap çatı köşesi@Başınızı korur.";
        d["Block/Roof_Corner_Thatch"] = "Saz çatı köşesi@Başınızı korur.";
        d["Block/Roof_Corner_Tier3"] = "Sağlam ahşap çatı köşesi@Başınızı korur.";
        d["Block/Roof_InvCorner_Wood"] = "İçbükey ahşap çatı köşesi@Başınızı korur.";
        d["Block/Roof_InvCorner_Thatch"] = "İçbükey saz çatı köşesi@Başınızı korur.";
        d["Block/Roof_InvCorner_Tier3"] = "İçbükey sağlam ahşap çatı köşesi@Başınızı korur.";
        d["Block/Roof_EndCap_Wood"] = "Ahşap çatı uç kapağı@Başınızı korur.";
        d["Block/Roof_EndCap_Thatch"] = "Saz çatı uç kapağı@Başınızı korur.";
        d["Block/Roof_EndCap_Tier3"] = "Sağlam ahşap çatı uç kapağı@Başınızı korur.";
        d["Block/Roof_Pyramid_Wood"] = "Ahşap piramit çatı@Başınızı korur.";
        d["Block/Roof_Pyramid_Thatch"] = "Saz piramit çatı@Başınızı korur.";
        d["Block/Roof_Pyramid_Tier3"] = "Sağlam ahşap piramit çatı@Başınızı korur.";
        d["Block/Roof_StraightV_Wood"] = "Ahşap çift eğimli çatı@Başınızı korur.";
        d["Block/Roof_StraightV_Thatch"] = "Saz çift eğimli çatı@Başınızı korur.";
        d["Block/Roof_StraightV_Tier3"] = "Sağlam ahşap çift eğimli çatı@Başınızı korur.";
        d["Block/Roof_TJunction_Wood"] = "Ahşap T çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_TJunction_Thatch"] = "Saz T çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_TJunction_Tier3"] = "Sağlam ahşap T çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_XJunction_Wood"] = "Ahşap X çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_XJunction_Thatch"] = "Saz X çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_XJunction_Tier3"] = "Sağlam ahşap X çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_LJunction_Wood"] = "Ahşap L çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_LJunction_Thatch"] = "Saz L çatı bağlantısı@Başınızı korur.";
        d["Block/Roof_LJunction_Tier3"] = "Sağlam ahşap L çatı bağlantısı@Başınızı korur.";

        // === İstasyonlar, Makineler, Tarım ve Seyir ===
        d["Block/ResearchTable"] = "Araştırma masası@Üretilecek yeni eşyaları araştırmak için kullanılır.";
        d["Block/CookingPot"] = "Pişirme tenceresi@Temel malzemeleri birleştirerek harika yemekler pişirir.";
        d["Block/Juicer"] = "Meyve sıkacağı@Meyve ve sebzeleri birleştirerek nefis içecekler hazırlar.";
        d["Block/CookingStand_Food_One"] = "Basit ızgara@Tek parça yiyecek pişirebilir. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Food_Two"] = "Gelişmiş ızgara@Aynı anda birden fazla yiyecek pişirebilir. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Food_Electric"] = "Elektrikli ızgara@Aynı anda bol miktarda yiyecek pişirebilir. Güç kaynağı olarak pil kullanır.";
        d["Block/CookingStand_Purifier_One"] = "Basit su arıtıcı@Bir bardak tuzlu suyu tatlı suya dönüştürür. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Purifier_Two"] = "Gelişmiş su arıtıcı@Aynı anda birkaç bardak suyu güneş enerjisiyle arıtır. Yakıt gerektirmez.";
        d["Block/ElectricPurifier"] = "Elektrikli su arıtıcı@Su borularıyla bağlanarak otomatik tatlı su üretir!";
        d["Block/CookingStand_Smelter"] = "Eritme fırını@Metal cevheri, kum ve deniz yosununu eritebilir.";
        d["Block/CookingStand_Smelter_Electric"] = "Elektrikli eritme fırını@Cevherleri, kumu ve deniz yosununu elektrik gücüyle hızla eritir!";
        d["Block/Brick_Wet"] = "Islak tuğla@Kuruması için salın üzerine yerleştirilebilir.";
        d["Block/PaintMill"] = "Boya değirmeni@Çiçekleri boyaya dönüştürür. Çalışmak için su akıntısı enerjisini kullanır.";
        d["Block/Recycler"] = "Geri dönüştürücü@Temel malzemeleri ticaret noktası çöp küplerine dönüştürür.";

        d["Block/Anchor_Throwable"] = "Fırlatılabilir çapa@Salınızı demirlemenizi sağlar. Yalnızca bir kez kullanılabilir.";
        d["Block/Anchor_Stationary"] = "Sabit çapa@Salınızı dilediğiniz zaman demirleyip çözmenizi sağlar.";
        d["Block/Anchor_Stationary_Remote"] = "Uzaktan kumandalı sabit çapa@Motor kontrol panelinden uzaktan yönetilebilir.";
        d["Block/Anchor_Stationary_Advanced"] = "Gelişmiş sabit çapa@Motor kontrol panelinden uzaktan yönetilebilir.";
        d["Block/Sail"] = "Yelken@Salınızı istediğiniz yöne sevk etmenize yardımcı olur.";
        d["Block/Streamer"] = "Rüzgâr flaması@Rüzgârın ve gidiş yönünün neresi olduğunu gösterir.";
        d["Block/Reciever"] = "Alıcı@Yakındaki radyo sinyallerinin konumunu tespit etmek için kullanılır.";
        d["Block/Antenna"] = "Anten@Alıcı ile birlikte sinyal yakalamak için kullanılır.";
        d["Block/MotorWheel"] = "Motor@Farklı yönlere ilerlemenizi sağlar ve salın hızını artırır.";
        d["Block/SteeringWheel"] = "Dümen@Salınızı döndürmenizi sağlar. Motorla birlikte çok daha etkilidir.";
        d["Block/EngineControls"] = "Motor kontrol paneli@Gelişmiş çapayı ve tüm motorları tek bir noktadan yönetmenizi sağlar.";
        d["Block/BiofuelExtractor"] = "Biyoyakıt arıtıcı@Çiğ yiyecekleri ve balı işleyerek biyoyakıt üretir.";
        d["Block/BiofuelExtractor_Advanced"] = "Gelişmiş biyoyakıt arıtıcı@Çiğ yiyecek ve baldan yüksek kapasiteli biyoyakıt üretir.";
        d["Block/FuelTank"] = "Yakıt tankı@Biyoyakıt depolamak ve borularla dağıtmak için tasarlanmıştır.";
        d["Block/Pipe_Fuel"] = "Yakıt borusu@Farklı makineler arasında biyoyakıt taşımak için kullanılır.";
        d["Block/WaterTank"] = "Su tankı@Su borularına bağlanarak tatlı su depolar!";
        d["Block/Pipe_Water"] = "Su borusu@Farklı makineler arasında su taşımak için kullanılır.";
        d["Block/BatteryCharger"] = "Pil şarj cihazı@Yakıt borularına bağlanarak boş pilleri şarj eder!";
        d["Block/WindTurbine"] = "Rüzgâr türbini@Rüzgâr enerjisiyle pilleri otomatik olarak şarj eder.";
        d["Block/ZiplineBase"] = "Zipline direği@İki direk arasına halat çekerek üzerinde kayabilirsiniz.";

        d["Block/ItemNet"] = "Basit toplama ağı@İçine sürüklenen deniz ganimetlerini otomatik olarak yakalar.";
        d["Block/ItemNet_Two"] = "Gelişmiş toplama ağı@İçine sürüklenen eşyaları otomatik yakalar. Basit ağdan daha fazla eşya tutar.";
        d["Block/CollectionNet_Simple"] = "Basit toplama ağı@İçine sürüklenen deniz ganimetlerini otomatik olarak yakalar.";
        d["Block/CollectionNet"] = "Gelişmiş toplama ağı@İçine sürüklenen eşyaları otomatik yakalar. Basit ağdan daha geniş kapasitelidir.";

        d["Block/Cropplot_Shoe"] = "Eski ayakkabı@Belki içine küçük bir bitki ekilebilir...";
        d["Block/Cropplot_Small"] = "Küçük ekin saksısı@Küçük bitkiler yetiştirmenizi sağlar.";
        d["Block/Cropplot_Medium"] = "Orta ekin saksısı@Daha büyük bitkiler yetiştirmenizi sağlar.";
        d["Block/Cropplot_Large"] = "Büyük ekin saksısı@Ağaç yetiştirmenizi sağlar.";
        d["Block/Cropplot_Small_Tier3"] = "Gelişmiş küçük ekin saksısı@Daha verimli bitki yetiştirmenizi sağlayan şık saksı.";
        d["Block/Cropplot_Medium_Tier3"] = "Gelişmiş orta ekin saksısı@Daha büyük bitkiler yetiştirmenizi sağlayan şık saksı.";
        d["Block/Cropplot_Large_Tier3"] = "Gelişmiş büyük ekin saksısı@Ağaç yetiştirmenizi sağlayan korumalı şık saksı.";
        d["Block/Cropplot_Grass"] = "Çim alanı@Sulayın, çim büyüsün, hayvanlarınızı besleyin.";
        d["Block/Sprinkler"] = "Fıskiye@Ekinlerinizi otomatik olarak sular. Çalışması için pil gerekir.";
        d["Block/Scarecrow"] = "Korkuluk@Göz alıcı endamıyla martıların dikkatini dağıtarak ekinlerinizi korur.";
        d["Block/Scarecrow_Advanced"] = "Gelişmiş korkuluk@Martıları ekin saksılarınızdan kalıcı olarak uzak tutar.";
        d["Block/BirdsNest"] = "Kuş yuvası@Martıların konaklaması için yuva. Kuşlar kolay ürktüğünden mesafenizi koruyun.";
        d["Block/Beehive"] = "Arı kovanı@Çiçeklerle beslenen arılar size bolca bal peteği üretir.";

        // === Depolama, Mobilya ve Dekorasyon ===
        d["Block/Storage_Small"] = "Küçük depo@Eşyalarınızı saklamak için kullanılır.";
        d["Block/Storage_Medium"] = "Depo@Daha fazla eşya saklamak için kullanılır.";
        d["Block/Storage_Large"] = "Büyük depo@Çok sayıda eşyayı düzenli saklamak için kullanılır.";
        d["Block/Fridge"] = "Buzdolabı@Yiyecekleri ve dilediğiniz her şeyi saklayabilir.";
        d["Block/Cupboard"] = "Dolap@Küçük depolama alanına sahip dekoratif bir mobilya.";
        d["Block/Wardrobe"] = "Gardırop@Kıyafetlerinizin görünümünü ve rengini değiştirmenizi sağlar.";
        d["Block/Trashcan"] = "Çöp kutusu@Çöplerinizi okyanus yerine buraya atın.";

        d["Block/Bed_Simple"] = "Basit yatak@Geceyi uyuyarak geçirmenizi ve baygın arkadaşlarınızı iyileştirmenizi sağlar. Yatakta doğmak daha fazla can verir.";
        d["Block/Bed_Hammock"] = "Hamak@Geceyi uyuyarak geçirmenizi ve baygın arkadaşlarınızı kurtarmanızı sağlar. Basit yataktan daha fazla canla doğarsınız.";
        d["Block/Bed"] = "Konforlu yatak@Geceyi uyuyarak geçirmenizi ve baygın arkadaşlarınızı kurtarmanızı sağlar. Basit yataktan daha fazla canla doğarsınız.";

        d["Block/Chair"] = "Sandalye@Oturmak için ideal. Masayla çok yakışır.";
        d["Block/Sofa"] = "Kanepe@Rahat ve zarif.";
        d["Block/Table"] = "Masa@Üzerine veya altına eşya koymak için masa. Sandalyeyle harika durur.";
        d["Block/Table_Small"] = "Sehpa@Üzerine eşya yerleştirmek için küçük masa.";
        d["Block/Shelf"] = "Raf@Üzerine eşya dizmek için duvar rafı.";
        d["Block/Shelf_Large"] = "Geniş raf@";
        // Vanilla Raft'in I2Languages kaydindaki orijinal yazim hatasi ("Blcok/Shelf_Wood") birebir korunur:
        d["Blcok/Shelf_Wood"] = "Ahşap raf@";
        d["Block/Shelf_Wood"] = "Ahşap raf@";

        d["Block/Lantern"] = "Fener@Karanlığı aydınlatır.";
        d["Block/Lantern_Metal"] = "Metal fener@Karanlığı sıcak bir ışıkla aydınlatır.";
        d["Block/CandleBottle"] = "Şişe mum@Çok parlak olmasa da çok hoş bir ışık yayar.";
        d["Block/Candlestick"] = "Şamdan@Mum ışığında akşam yemeği için.";
        d["Block/StringLight"] = "Dizili ışıklar@Salın atmosferini anında ısıtır.";
        d["Block/Fireplace"] = "Şömine@Sıcak ve huzurlu.";
        d["Block/FireBasket"] = "Ateş sepeti@Sıcak ve huzurlu.";
        d["Block/FirewoodRack"] = "Odunluk@Yakacak odunları eşsiz bir düzenle saklar.";

        d["Block/Rug"] = "Halı@Ayağınıza kıymık batmasını önler.";
        d["Block/Curtain"] = "Perde@Canavarların içeri bakmasını engeller.";
        d["Block/Tablecloth"] = "Masa örtüsü@Masaların üzerine kusursuz oturur.";
        d["Block/Clock"] = "Saat@Günün saatini gösterir.";
        d["Block/Radio"] = "Radyo@Çalışıp çalışmadığı pek belli değil.";
        d["Block/Piano"] = "Piyano@Okyanusun gerçek Beet-hoven'ı olun.";
        d["Block/Bathtub"] = "Ahşap küvet@Sıfır kıymık garantili!";
        d["Block/Outhouse"] = "Kabin tuvalet@Düşünüldüğü kadar kötü kokmuyor.";
        d["Block/Flag"] = "Bayrak@Her salda en az bir tane bulunmalı.";
        d["Block/WorldGlobe"] = "Dünya küresi@Hiç de düz olmayan bir nesne.";
        d["Block/Quill"] = "Tüy kalem@Tüyü yumuşacık.";
        d["Block/Bookpile"] = "Kitap yığını@Eski kitaplardan oluşan bir deste.";
        d["Block/PaperBundle"] = "Kâğıt destesi@Sert, pürüzlü ve biraz sıkıcı.";
        d["Block/OpenBook"] = "Açık kitap@Herkesin okuyabileceği açık bir kitap.";
        d["Block/BlanketBasket"] = "Battaniye sepeti@Hava serinlediğinde birebir.";
        d["Block/Plushie"] = "Peluş oyuncak@Yumuşacık ve çok sevimli!";
        d["Block/Cutlery"] = "Çatal bıçak takımı@Peki kaşık nerede?";
        d["Block/Mug"] = "Kupa@Her türlü içecek için kullanışlı.";
        d["Block/SaltPepper"] = "Tuzluk ve biberlik@Aşçı baharatı az koyduysa şart.";
        d["Block/WineGoblet"] = "Kadeh@Krallara ve kraliçelere layık!";
        d["Block/Surfboard"] = "Sörf tahtası@Görünüşe göre birinin şansı yaver gitmemiş.";
        d["Block/TicTacToe"] = "XOX oyunu@Arkadaşınızla oynamak için eğlenceli bir masa oyunu.";
        d["Block/Firework"] = "Havai fişek@Sala yerleştirildikten sonra boyanabilir.";
        d["Block/HonkHorn1"] = "Havalı korna@Arkadaşlarınızı sinir etmek için ses çıkarır.";
        d["Block/HonkHorn2"] = "Korna@Arkadaşlarınızı sinir etmek için ses çıkarır.";
        d["Block/HonkHorn3"] = "Viking borusu@Arkadaşlarınızı sinir etmek için gür bir ses çıkarır.";

        // === Koleksiyonluk Süsler, Çiçekler ve Tablolar ===
        d["Block/SharkTrophy"] = "Köpekbalığı trofesi@Zorlu mücadelenin anısına...";
        d["Block/ScrapMechanic"] = "Scrap Mechanic ördeği@Eski bir plastik ördek. Görünüşe göre Scrap Mechanic oyunundan gelmiş.";
        d["Block/WavingCat"] = "Şans kedisi@Belki salınıza biraz uğur ve mutluluk getirir.";
        d["Block/ToyRobot"] = "Oyuncak robot@Küçük mekanik bir dost.";
        d["Block/ToyRobot_Gold"] = "Altın oyuncak robot@İçinde pil yok ama gözleri hâlâ parlıyor...";
        d["Block/MajorTom"] = "Binbaşı Tom@En iyi astronot sayılmaz ama en kötüsü de değil.";
        d["Block/TikiPolePiece"] = "Tiki parçası@Tek başına biraz yalnız görünüyor.";
        d["Block/TikiPoleComplete"] = "Tiki totemi@Uzun, renkli ve görkemli.";
        d["Block/Figurine_Llama"] = "Lama figürü@Bir lama çağırır.";
        d["Block/Figurine_Chicken"] = "Tavuk figürü@Bir tavuk çağırır.";
        d["Block/Figurine_Goat"] = "Keçi figürü@Bir keçi çağırır.";

        d["Block/Flower_Rose"] = "Gül@Harika kokuyor.";
        d["Block/Flower_Sunflower"] = "Ayçiçeği@Güneş gibi sapsarı.";
        d["Block/Flower_Monstera"] = "Devetabanı@Büyük ve gösterişli bir bitki.";
        d["Block/Flower_Hibiscus"] = "Japon gülü@Çiçekleri borazan biçimindedir.";
        d["Block/Flower_Cactus"] = "Kaktüs@Ah, dikenli!";
        d["Block/Flower_AloeVera"] = "Aloe Vera@Yeşil ve özlü.";

        d["Block/Painting"] = "Tablo@Dekoratif bir duvar eseri.";
        d["Block/MotivationalQuote"] = "Motivasyon levhası@Sinir bozucu derecede kusursuz...";
        d["Block/Sign_RaftSweetRaft"] = "Evim güzel salım@Sinir bozucu derecede tatlı bir tabela.";
        d["Block/Sign_LiveLaughSail"] = "Yaşa, gül, yelken aç@Sinir bozucu derecede neşeli bir tabela.";
        d["Block/TangaroaPlant"] = "Tangaroa bitkisi@Tangaroa'dan dekoratif bir bitki.";
        d["Block/Painting_Tangaroa"] = "Tangaroa tablosu@Tangaroa'dan hatıra bir tablo.";
        d["Block/RBPainting_Andre"] = "Adam ve Ay@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Ellen"] = "Çömlek@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Felicia"] = "Yağmurdan Sonra@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Gabriel"] = "Ahtapot Anıtı@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Illayda"] = "Komşunun Köpeği@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Petter"] = "Gerçek Otoportre@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_Semih"] = "Bu Da Neyin Nesi?@Gizemli bir topluluktan geriye kalan yadigâr.";
        d["Block/RBPainting_William"] = "Uğursuz Sisler@Gizemli bir topluluktan geriye kalan yadigâr.";

        d["Block/UtopiaPlant"] = "Utopia bitkisi@Utopia'dan dekoratif bir bitki.";
        d["Block/UtopiaBottle"] = "Utopia şişeleri@Utopia'dan dekoratif şişeler.";
        d["Block/UtopiaHerb"] = "Utopia şifalı otları@Mutfağınız için hoş kokulu otlar.";
        d["Block/UtopiaLightBottle"] = "Utopia ışıklı şişesi@Utopia'dan dekoratif ışıklı bir şişe.";
        d["Block/UtopiaDecoration"] = "Utopia oyması@Utopia halkı tarafından elle oyulup üretilmiş.";
        d["Block/UtopiaDreamCatcher"] = "Utopia düş kapanı@Tüm rüyalarınızı kötülüklerden korur.";
        d["Block/TemperancePainting"] = "Temperance tablosu@Kar, bilim insanları ve ortak bir amaç!";
        d["Block/TemperancePlant"] = "Temperance bitkisi@Temperance'tan dekoratif bir bitki.";
        d["Block/TemperanceRug"] = "Temperance kilimi@Genellikle iglolarda rastlanan sade bir kilim.";
        d["Block/TemperanceCutlery"] = "Temperance servis takımı@Kullanışlı bir çatal-kaşık ve tabak.";
        d["Block/TemperanceMug"] = "Temperance kupası@Çok sevimli bir tasarım!";
    }
}
