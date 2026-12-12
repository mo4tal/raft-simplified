using System.Collections.Generic;

namespace RaftSimplified.TurkishLocalization.Core.TranslationDictionary;

internal static class BlockTerms
{
    public static void Populate(Dictionary<string, string> d)
    {
        // === Temel Sal Yapı Blokları (Ahşap, Saz ve Sağlam / Tier 3) ===
        d["Block/Repair"] = "Onar@Hasarlı yapı parçalarını onarır.";
        d["Block/SetFortified"] = "Zırhla@";
        d["Block/FoundationArmor"] = "Temel zırhı@Temeline ekstra koruma sağlar.";
        d["Block/FoundationCounter"] = "Temel sayacı@Temellerini senin yerine sayar.";
        d["Block/DetailPlank"] = "Detay kalası@Sal tasarımına detay katar.";
        d["Block/DrawBridgeShort"] = "Kısa açılır köprü@Salının iki bölümünü birbirine bağlar.";
        d["Block/DrawBridgeLong"] = "Uzun açılır köprü@Salının iki bölümünü birbirine bağlar.";

        d["Block/Upgrade_Wood"] = "Ahşaba çevir@";
        d["Block/Upgrade_Thatch"] = "Saza çevir@";
        d["Block/Upgrade_Tier3"] = "Sağlam ahşaba çevir@";

        d["Block/Foundation_Wood"] = "Sal temeli@Salını alt kattan genişletir.";
        d["Block/Foundation_Triangular_Wood"] = "Üçgen sal temeli@Salını alt kattan genişletir.";
        d["Block/Foundation_Tier3"] = "Sağlam sal temeli@Salını alt kattan genişletir.";
        d["Block/Foundation_Triangular_Tier3"] = "Üçgen sağlam sal temeli@Salını alt kattan genişletir.";

        d["Block/Floor_Wood"] = "Ahşap zemin@Üst kat ve tavan inşa etmeye yarar. Boşluğa kurulamaz.";
        d["Block/Floor_Triangular_Wood"] = "Üçgen ahşap zemin@Üst kat ve tavan inşa etmeye yarar. Boşluğa kurulamaz.";
        d["Block/Floor_Tier3"] = "Sağlam zemin@Üst kat ve tavan inşa etmeye yarar. Boşluğa kurulamaz.";
        d["Block/Floor_Triangular_Tier3"] = "Üçgen sağlam zemin@Üst kat ve tavan inşa etmeye yarar. Boşluğa kurulamaz.";

        d["Block/HalfFloor_Wood"] = "Yükseltilmiş zemin@Duvarın yarısı yükseklikte zemin.";
        d["Block/HalfFloor_Triangular_Wood"] = "Üçgen yükseltilmiş zemin@Duvarın yarısı yükseklikte zemin.";
        d["Block/HalfFloor_Tier3"] = "Yükseltilmiş sağlam zemin@Duvarın yarısı yükseklikte zemin.";
        d["Block/HalfFloor_Triangular_Tier3"] = "Üçgen yükseltilmiş sağlam zemin@Duvarın yarısı yükseklikte zemin.";

        d["Block/Pillar_Wood"] = "Ahşap sütun@Üst katlara destek sağlar.";
        d["Block/HalfPillar_Wood"] = "Yarım ahşap sütun@Üst katlara destek sağlar.";
        d["Block/Pillar_Tier3"] = "Sağlam sütun@Üst katlara destek sağlar.";
        d["Block/HalfPillar_Tier3"] = "Yarım sağlam sütun@Üst katlara destek sağlar.";
        d["Block/HorizontalPillar_Wood"] = "Yatay ahşap kiriş@Üst katlara destek sağlar.";
        d["Block/HorizontalPillar_Tier3"] = "Yatay sağlam kiriş@Üst katlara destek sağlar.";
        d["Block/HorizontalHalfPillar_Wood"] = "Yatay yarım ahşap kiriş@Üst katlara destek sağlar.";
        d["Block/HorizontalHalfPillar_Tier3"] = "Yatay yarım sağlam kiriş@Üst katlara destek sağlar.";

        d["Block/Stair_Wood"] = "Merdiven@Katlar arası geçmek için birebir.";
        d["Block/HalfStair_Wood"] = "Yarım merdiven@Yarım duvar yüksekliğine çıkmanı sağlar.";
        d["Block/Stair_Tier3"] = "Sağlam merdiven@Katlar arası geçmek için birebir.";
        d["Block/HalfStair_Tier3"] = "Yarım sağlam merdiven@Yarım duvar yüksekliğine çıkmanı sağlar.";
        d["Block/SpiralStair"] = "Döner merdiven@Daha şık bir merdiven.";
        d["Block/SpiralStairHalf"] = "Yarım döner merdiven@Daha şık bir yarım merdiven.";
        d["Block/Ladder"] = "Dik merdiven@İnip çıkmanın pratik yolu.";
        d["Block/Ladder_Half"] = "Yarım dik merdiven@İnip çıkmanın pratik yolu.";
        d["Block/Ladder_Tier3"] = "Sağlam dik merdiven@İnip çıkmanın pratik yolu.";
        d["Block/Ladder_Tier3_Half"] = "Yarım sağlam dik merdiven@İnip çıkmanın pratik yolu.";

        d["Block/Fence_Plank"] = "Kalas çit@Saldan düşmeni önler.";
        d["Block/Fence_Rope"] = "Halat korkuluk@Saldan düşmeni önler.";
        d["Block/Fence_Tier3"] = "Sağlam çit@Saldan düşmeni önler.";

        d["Block/Wall_Wood"] = "Ahşap duvar@Üst katlara destek sağlar.";
        d["Block/Wall_Thatch"] = "Saz duvar@Üst katlara destek sağlar.";
        d["Block/Wall_Tier3"] = "Sağlam duvar@Üst katlara destek sağlar.";
        d["Block/Wall_Slope_Wood"] = "Üçgen ahşap duvar@Üçgen boşlukları kapatır.";
        d["Block/Wall_Slope_Thatch"] = "Üçgen saz duvar@Üçgen boşlukları kapatır.";
        d["Block/Wall_Slope_Tier3"] = "Üçgen sağlam duvar@Üçgen boşlukları kapatır.";
        d["Block/Wall_VSlope_Wood"] = "Piramit ahşap duvar@Piramit boşlukları kapatır.";
        d["Block/Wall_VSlope_Thatch"] = "Piramit saz duvar@Piramit boşlukları kapatır.";
        d["Block/Wall_VSlope_Tier3"] = "Piramit sağlam duvar@Piramit boşlukları kapatır.";
        d["Block/HalfWall_Wood"] = "Yarım ahşap duvar@Üst katlara destek sağlar.";
        d["Block/HalfWall_Thatch"] = "Yarım saz duvar@Üst katlara destek sağlar.";
        d["Block/HalfWall_Tier3"] = "Yarım sağlam duvar@Üst katlara destek sağlar.";

        d["Block/Window_Wood"] = "Ahşap pencere@Üst katlara destek sağlar.";
        d["Block/Window_Thatch"] = "Saz pencere@Üst katlara destek sağlar.";
        d["Block/Window_Tier3"] = "Sağlam pencere@Üst katlara destek sağlar.";
        d["Block/Window_Wood_Half"] = "Yarım ahşap pencere@Üst katlara destek sağlar.";
        d["Block/Window_Thatch_Half"] = "Yarım saz pencere@Üst katlara destek sağlar.";
        d["Block/Window_Tier3_Half"] = "Yarım sağlam pencere@Üst katlara destek sağlar.";

        d["Block/Door_Wood"] = "Ahşap kapı@Üst katlara destek sağlar.";
        d["Block/Door_Thatch"] = "Saz kapı@Üst katlara destek sağlar.";
        d["Block/Door_Tier3"] = "Sağlam kapı@Üst katlara destek sağlar.";
        d["Block/Gate_Wood"] = "Ahşap geçit@Üst katlara destek sağlar.";
        d["Block/Gate_Thatch"] = "Saz geçit@Üst katlara destek sağlar.";
        d["Block/Gate_Tier3"] = "Sağlam geçit@Üst katlara destek sağlar.";

        // === Çatı Parçaları ===
        d["Block/Roof_Straight_Wood"] = "Ahşap çatı@Başını korur.";
        d["Block/Roof_Straight_Thatch"] = "Saz çatı@Başını korur.";
        d["Block/Roof_Straight_Tier3"] = "Sağlam çatı@Başını korur.";
        d["Block/Roof_Corner_Wood"] = "Ahşap köşe çatı@Başını korur.";
        d["Block/Roof_Corner_Thatch"] = "Saz köşe çatı@Başını korur.";
        d["Block/Roof_Corner_Tier3"] = "Sağlam köşe çatı@Başını korur.";
        d["Block/Roof_InvCorner_Wood"] = "Ahşap iç köşe çatı@Başını korur.";
        d["Block/Roof_InvCorner_Thatch"] = "Saz iç köşe çatı@Başını korur.";
        d["Block/Roof_InvCorner_Tier3"] = "Sağlam iç köşe çatı@Başını korur.";
        d["Block/Roof_EndCap_Wood"] = "Ahşap çatı ucu@Başını korur.";
        d["Block/Roof_EndCap_Thatch"] = "Saz çatı ucu@Başını korur.";
        d["Block/Roof_EndCap_Tier3"] = "Sağlam çatı ucu@Başını korur.";
        d["Block/Roof_Pyramid_Wood"] = "Ahşap piramit çatı@Başını korur.";
        d["Block/Roof_Pyramid_Thatch"] = "Saz piramit çatı@Başını korur.";
        d["Block/Roof_Pyramid_Tier3"] = "Sağlam piramit çatı@Başını korur.";
        d["Block/Roof_StraightV_Wood"] = "Ahşap çift çatı@Başını korur.";
        d["Block/Roof_StraightV_Thatch"] = "Saz çift çatı@Başını korur.";
        d["Block/Roof_StraightV_Tier3"] = "Sağlam çift çatı@Başını korur.";
        d["Block/Roof_TJunction_Wood"] = "Ahşap T çatı@Başını korur.";
        d["Block/Roof_TJunction_Thatch"] = "Saz T çatı@Başını korur.";
        d["Block/Roof_TJunction_Tier3"] = "Sağlam T çatı@Başını korur.";
        d["Block/Roof_XJunction_Wood"] = "Ahşap X çatı@Başını korur.";
        d["Block/Roof_XJunction_Thatch"] = "Saz X çatı@Başını korur.";
        d["Block/Roof_XJunction_Tier3"] = "Sağlam X çatı@Başını korur.";
        d["Block/Roof_LJunction_Wood"] = "Ahşap L çatı@Başını korur.";
        d["Block/Roof_LJunction_Thatch"] = "Saz L çatı@Başını korur.";
        d["Block/Roof_LJunction_Tier3"] = "Sağlam L çatı@Başını korur.";

        // === İstasyonlar, Makineler, Tarım ve Seyir ===
        d["Block/ResearchTable"] = "Araştırma masası@Yeni eşyalar araştırmaya yarar.";
        d["Block/CookingPot"] = "Pişirme tenceresi@Temel yiyeceklerden harika yemekler pişirir.";
        d["Block/Juicer"] = "Meyve sıkacağı@Temel malzemelerden harika içecekler hazırlar.";
        d["Block/CookingStand_Food_One"] = "Basit ızgara@Tek parça yiyecek pişirir. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Food_Two"] = "Gelişmiş ızgara@Aynı anda birkaç yiyecek pişirir. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Food_Electric"] = "Elektrikli ızgara@Aynı anda bolca yiyecek pişirir. Pil ile çalışır.";
        d["Block/CookingStand_Purifier_One"] = "Basit arıtıcı@Bir bardak tuzlu suyu arıtır. Yakıt olarak kalas kullanır.";
        d["Block/CookingStand_Purifier_Two"] = "Gelişmiş arıtıcı@Aynı anda birkaç bardak su arıtır. Yakıt gerektirmez.";
        d["Block/ElectricPurifier"] = "Elektrikli arıtıcı@Su borularına bağlanabilir!";
        d["Block/CookingStand_Smelter"] = "Eritme fırını@Metal cevheri, kum ve deniz yosunu eritir.";
        d["Block/CookingStand_Smelter_Electric"] = "Elektrikli fırın@Cevher, kum ve deniz yosununu elektrikle eritir!";
        d["Block/Brick_Wet"] = "Islak tuğla@Kuruması için salına koyulabilir.";
        d["Block/PaintMill"] = "Boya değirmeni@Çiçekleri boyaya çevirir. Su gücüyle çalışır.";
        d["Block/Recycler"] = "Geri dönüştürücü@Temel kaynakları ticaret parasına dönüştürür.";

        d["Block/Anchor_Throwable"] = "Atılır çapa@Salı demirlemeni sağlar. Tek kullanımlıktır.";
        d["Block/Anchor_Stationary"] = "Sabit çapa@Salı demirlemeni sağlar.";
        d["Block/Anchor_Stationary_Remote"] = "Kumandalı çapa@Motor panelinden uzaktan yönetilir.";
        d["Block/Anchor_Stationary_Advanced"] = "Gelişmiş çapa@Motor panelinden uzaktan yönetilir.";
        d["Block/Sail"] = "Yelken@Seni doğru yöne yönlendirmeye yardımcı olur.";
        d["Block/Streamer"] = "Rüzgâr flaması@Hangi yönün ileri olduğunu gösterir.";
        d["Block/Reciever"] = "Alıcı@Yakındaki radyo sinyallerini bulur.";
        d["Block/Antenna"] = "Anten@Alıcı ile birlikte kullanılır.";
        d["Block/MotorWheel"] = "Motor@Farklı yönlere gitmeni sağlar ve hızını artırır.";
        d["Block/SteeringWheel"] = "Dümen@Salını döndürmeni sağlar. Motorla birlikte çok daha etkilidir.";
        d["Block/EngineControls"] = "Motor paneli@Gelişmiş çapayı ve tüm motorları tek yerden yönetmeni sağlar.";
        d["Block/BiofuelExtractor"] = "Biyoyakıt arıtıcı@Çiğ yiyecek ve baldan biyoyakıt üretir.";
        d["Block/BiofuelExtractor_Advanced"] = "Gelişmiş biyoyakıt arıtıcı@Çiğ yiyecek ve baldan biyoyakıt üretir.";
        d["Block/FuelTank"] = "Yakıt tankı@Biyoyakıt depolamak için özel tasarlanmıştır.";
        d["Block/Pipe_Fuel"] = "Yakıt borusu@Makineler arasında biyoyakıt taşır.";
        d["Block/WaterTank"] = "Su tankı@Su borularına bağlanabilir!";
        d["Block/Pipe_Water"] = "Su borusu@Makineler arasında su taşır.";
        d["Block/BatteryCharger"] = "Şarj cihazı@Yakıt borularına bağlanabilir!";
        d["Block/WindTurbine"] = "Rüzgâr türbini@Pilleri rüzgâr gücüyle şarj eder.";
        d["Block/ZiplineBase"] = "Zipline direği@İki direk arasına halat çekip kayabilirsin.";

        d["Block/ItemNet"] = "Basit toplama ağı@İçine sürüklenen eşyaları otomatik yakalar.";
        d["Block/ItemNet_Two"] = "Gelişmiş toplama ağı@İçine sürüklenen eşyaları otomatik yakalar. Basit ağdan daha fazla eşya tutar.";
        d["Block/CollectionNet_Simple"] = "Basit toplama ağı@İçine sürüklenen eşyaları otomatik yakalar.";
        d["Block/CollectionNet"] = "Gelişmiş toplama ağı@İçine sürüklenen eşyaları otomatik yakalar. Basit ağdan daha fazla eşya tutar.";

        d["Block/Cropplot_Shoe"] = "Eski ayakkabı@Belki içine bir şey ekebilirsin...";
        d["Block/Cropplot_Small"] = "Küçük saksı@Bitki yetiştirmeni sağlar.";
        d["Block/Cropplot_Medium"] = "Orta saksı@Daha büyük bitkiler yetiştirmeni sağlar.";
        d["Block/Cropplot_Large"] = "Büyük saksı@Ağaç yetiştirmeni sağlar.";
        d["Block/Cropplot_Small_Tier3"] = "Gelişmiş küçük saksı@Daha çok bitki yetiştiren şık bir saksı.";
        d["Block/Cropplot_Medium_Tier3"] = "Gelişmiş orta saksı@Daha çok büyük bitki yetiştiren şık bir saksı.";
        d["Block/Cropplot_Large_Tier3"] = "Gelişmiş büyük saksı@Ağaç yetiştiren şık bir saksı.";
        d["Block/Cropplot_Grass"] = "Çim alanı@Sula, çim büyüsün, hayvanlarını besle.";
        d["Block/Sprinkler"] = "Fıskiye@Ekinlerini otomatik sular. Ama pili eksik gibi.";
        d["Block/Scarecrow"] = "Korkuluk@Eşsiz endamıyla martıların dikkatini dağıtıp saksılarını korur.";
        d["Block/Scarecrow_Advanced"] = "Gelişmiş korkuluk@Martıları saksılarından kalıcı olarak uzak tutar.";
        d["Block/BirdsNest"] = "Kuş yuvası@Martıların dinlenme yeri. Çabuk ürktükleri için mesafeni koru.";
        d["Block/Beehive"] = "Arı kovanı@Arılara iyi bakarsan sana bal peteği verirler.";

        // === Depolama, Mobilya ve Dekorasyon ===
        d["Block/Storage_Small"] = "Küçük depo@Eşya saklamak için kullanılır.";
        d["Block/Storage_Medium"] = "Orta depo@Daha fazla eşya saklamak için kullanılır.";
        d["Block/Storage_Large"] = "Büyük depo@Çok sayıda eşya saklamak için kullanılır.";
        d["Block/Fridge"] = "Buzdolabı@Yiyecek ve başka her şeyi saklar.";
        d["Block/Cupboard"] = "Dolap@Küçük depolu dekoratif bir parça.";
        d["Block/Wardrobe"] = "Gardırop@Kıyafetlerinin rengini değiştirmeni sağlar.";
        d["Block/Trashcan"] = "Çöp kutusu@Çöpünü okyanus yerine buraya at.";

        d["Block/Bed_Simple"] = "Basit yatak@Geceyi uyuyarak geçirmeni ve baygın arkadaşlarını canlandırmanı sağlar. Yatakta doğmak daha fazla can verir.";
        d["Block/Bed_Hammock"] = "Hamak@Geceyi uyuyarak geçirmeni ve baygın arkadaşlarını canlandırmanı sağlar. Basit yataktan daha fazla canla doğarsın.";
        d["Block/Bed"] = "Yatak@Geceyi uyuyarak geçirmeni ve baygın arkadaşlarını canlandırmanı sağlar. Basit yataktan daha fazla canla doğarsın.";

        d["Block/Chair"] = "Sandalye@Oturmak için ideal. Masayla iyi gider.";
        d["Block/Sofa"] = "Kanepe@Rahat ve zarif.";
        d["Block/Table"] = "Masa@Üstüne eşya koymak için... Ya da altına. Sandalyeyle iyi gider.";
        d["Block/Table_Small"] = "Sehpa@Üstüne eşya koymak için küçük masa.";
        d["Block/Shelf"] = "Raf@Üstüne eşya koymak için.";
        d["Block/Shelf_Large"] = "Geniş raf@";
        // Vanilla Raft'in I2Languages kaydindaki orijinal yazim hatasi ("Blcok/Shelf_Wood") birebir korunur:
        d["Blcok/Shelf_Wood"] = "Ahşap raf@";
        d["Block/Shelf_Wood"] = "Ahşap raf@";

        d["Block/Lantern"] = "Fener@Karanlığı aydınlatır.";
        d["Block/Lantern_Metal"] = "Metal fener@Karanlığı aydınlatır.";
        d["Block/CandleBottle"] = "Şişe mum@Pek parlak değil ama çok hoş.";
        d["Block/Candlestick"] = "Şamdan@Mum ışığında akşam yemeği için.";
        d["Block/StringLight"] = "Dizili ışıklar@Ortamı güzelleştirir.";
        d["Block/Fireplace"] = "Şömine@Sıcak ve huzurlu.";
        d["Block/FireBasket"] = "Ateş sepeti@Sıcak ve huzurlu.";
        d["Block/FirewoodRack"] = "Odunluk@Odunları daha önce hiç görmediğin gibi saklar.";

        d["Block/Rug"] = "Halı@Ayağına kıymık batmasını azaltır.";
        d["Block/Curtain"] = "Perde@Canavarların içeri girmesini engeller.";
        d["Block/Tablecloth"] = "Masa örtüsü@Masaya tam oturur.";
        d["Block/Clock"] = "Saat@Saati gösterir.";
        d["Block/Radio"] = "Radyo@Çalışıp çalışmadığı meçhul.";
        d["Block/Piano"] = "Piyano@Gerçek bir Beet-hoven ol.";
        d["Block/Bathtub"] = "Ahşap küvet@Sıfır kıymık garantili!";
        d["Block/Outhouse"] = "Kabin tuvalet@Sandığın kadar kötü kokmuyor.";
        d["Block/Flag"] = "Bayrak@Her salda en az bir tane olmalı.";
        d["Block/WorldGlobe"] = "Dünya küresi@Hiç de düz olmayan bir nesne.";
        d["Block/Quill"] = "Tüy kalem@Tüyü yumuşacık.";
        d["Block/Bookpile"] = "Kitap yığını@Eski kitaplardan bir yığın.";
        d["Block/PaperBundle"] = "Kâğıt destesi@Sert, pürüzlü ve sıkıcı.";
        d["Block/OpenBook"] = "Açık kitap@Herkesin okuyabileceği açık bir kitap.";
        d["Block/BlanketBasket"] = "Battaniye sepeti@Hava biraz serinlediğinde birebir.";
        d["Block/Plushie"] = "Peluş oyuncak@Yumuşacık ve sevimli!";
        d["Block/Cutlery"] = "Çatal bıçak@Kaşık nerede?";
        d["Block/Mug"] = "Kupa@Her içecek için kullanışlı.";
        d["Block/SaltPepper"] = "Tuzluk ve biberlik@Aşçı baharatı az koyduysa şart.";
        d["Block/WineGoblet"] = "Kadeh@Krallara ve kraliçelere yakışır!";
        d["Block/Surfboard"] = "Sörf tahtası@Birinin şansı yaver gitmemiş.";
        d["Block/TicTacToe"] = "XOX oyunu@Arkadaşınla oynayabileceğin eğlenceli bir oyun.";
        d["Block/Firework"] = "Havai fişek@Sala konduktan sonra boyanabilir.";
        d["Block/HonkHorn1"] = "Havalı korna@Arkadaşlarını sinir etmek için ses çıkarır.";
        d["Block/HonkHorn2"] = "Korna@Arkadaşlarını sinir etmek için ses çıkarır.";
        d["Block/HonkHorn3"] = "Viking borusu@Arkadaşlarını sinir etmek için ses çıkarır.";

        // === Koleksiyonluk Süsler, Çiçekler ve Tablolar ===
        d["Block/SharkTrophy"] = "Köpekbalığı trofesi@Mücadelenin anısına...";
        d["Block/ScrapMechanic"] = "Scrap Mechanic ördeği@Eski bir plastik ördek. Scrap Mechanic oyunundan gelmiş gibi.";
        d["Block/WavingCat"] = "Şans kedisi@Belki sana biraz mutluluk getirir.";
        d["Block/ToyRobot"] = "Oyuncak robot@Küçük mekanik bir dost.";
        d["Block/ToyRobot_Gold"] = "Altın oyuncak robot@İçinde pil yok ama gözleri hâlâ parlıyor...";
        d["Block/MajorTom"] = "Binbaşı Tom@En iyi astronot değil ama en kötüsü de değil.";
        d["Block/TikiPolePiece"] = "Tiki parçası@Tek başına yalnız görünüyor.";
        d["Block/TikiPoleComplete"] = "Tiki totemi@Uzun, renkli ve görkemli.";
        d["Block/Figurine_Llama"] = "Lama figürü@Bir lama çağırır.";
        d["Block/Figurine_Chicken"] = "Tavuk figürü@Bir tavuk çağırır.";
        d["Block/Figurine_Goat"] = "Keçi figürü@Bir keçi çağırır.";

        d["Block/Flower_Rose"] = "Gül@Harika kokuyor.";
        d["Block/Flower_Sunflower"] = "Ayçiçeği@Güneş gibi sapsarı.";
        d["Block/Flower_Monstera"] = "Devetabanı@Büyük ve güzel.";
        d["Block/Flower_Hibiscus"] = "Japon gülü@Çiçekleri borazan biçiminde.";
        d["Block/Flower_Cactus"] = "Kaktüs@Ah!";
        d["Block/Flower_AloeVera"] = "Aloe Vera@Yeşil ve kaygan.";

        d["Block/Painting"] = "Tablo@Dekoratif bir parça.";
        d["Block/MotivationalQuote"] = "Motivasyon levhası@Sinir bozucu derecede kusursuz...";
        d["Block/Sign_RaftSweetRaft"] = "Evim güzel salım@Sinir bozucu derecede kusursuz bir tabela.";
        d["Block/Sign_LiveLaughSail"] = "Yaşa, gül, yelken aç@Sinir bozucu derecede kusursuz bir tabela.";
        d["Block/TangaroaPlant"] = "Tangaroa bitkisi@Tangaroa'dan dekoratif bir bitki.";
        d["Block/Painting_Tangaroa"] = "Tangaroa tablosu@Tangaroa'dan bir tablo.";
        d["Block/RBPainting_Andre"] = "Adam ve Ay@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Ellen"] = "Çömlek@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Felicia"] = "Yağmurdan Sonra@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Gabriel"] = "Ahtapot Anıtı@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Illayda"] = "Komşunun Köpeği@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Petter"] = "Gerçek Otoportre@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_Semih"] = "Bu Da Neyin Nesi?@Gizemli bir topluluktan kalan yadigâr.";
        d["Block/RBPainting_William"] = "Uğursuz Sisler@Gizemli bir topluluktan kalan yadigâr.";

        d["Block/UtopiaPlant"] = "Utopia bitkisi@Utopia'dan dekoratif bir bitki.";
        d["Block/UtopiaBottle"] = "Utopia şişeleri@Utopia'dan dekoratif şişeler.";
        d["Block/UtopiaHerb"] = "Utopia otları@Mutfağın için taze otlar.";
        d["Block/UtopiaLightBottle"] = "Utopia ışıklı şişesi@Utopia'dan dekoratif ışıklı şişe.";
        d["Block/UtopiaDecoration"] = "Utopia oyması@Utopia halkı tarafından elle oyulmuş.";
        d["Block/UtopiaDreamCatcher"] = "Utopia düş kapanı@Tüm rüyalarını kötülüklerden korur.";
        d["Block/TemperancePainting"] = "Temperance tablosu@Kar, bilim insanları ve bir amaç!";
        d["Block/TemperancePlant"] = "Temperance bitkisi@Temperance'tan dekoratif bir bitki.";
        d["Block/TemperanceRug"] = "Temperance kilimi@Genellikle iglolarda bulunan sade bir kilim.";
        d["Block/TemperanceCutlery"] = "Temperance çatal bıçağı@Kullanışlı bir kaşık-çatal ve tabak.";
        d["Block/TemperanceMug"] = "Temperance kupası@Sevimli tasarım!";
    }
}
