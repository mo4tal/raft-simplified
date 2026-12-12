using System.Collections.Generic;

namespace RaftSimplified.TurkishLocalization.Core.TranslationDictionary;

internal static class StoryTerms
{
    public static void Populate(Dictionary<string, string> d)
    {
        // === Giriş, Öncü Gözcü Kuralları ve Not Defteri Kapağı ===
        const string prologueText =
            "Daha önce duyduysan sözümü kes: tüm fırtınaların anası kopmadan altı gün önce, on beş sal kara bulmak umuduyla denize açıldı.\n\n" +
            "Hazırlanmamız üç ay sürdü. Fırtınanın bizi paramparça edip dört bir yana savurması ise yalnızca dört gün.\n\n" +
            "Şimdi geriye bir tek ben, Salım, dalgaların sesi ve karnımın gurultusu kaldı. Karamsarlığa kapılırdım ama sanırım az önce bir köpekbalığı gördüm.\n\n" +
            "İşe koyulma vakti.";

        d["Story/Prologue"] = prologueText;
        d["Story/Prologue/Prologue"] = prologueText;
        d["Story/Prologue/ScoutRuleTitle"] = "SEN BİR ÖNCÜ GÖZCÜSÜN";
        d["Story/Prologue/ScoutRule1"] = "Salın senin evindir. Kancan senin dostundur.";
        d["Story/Prologue/ScoutRule2"] = "Salın kırılırsa onarırsın. Kancan kaybolursa yenisini yaparsın.";
        d["Story/Prologue/ScoutRule3"] = "Uçsuz bucaksız mavilik sonsuza dek boş uzanıyorsa yeterince dikkatli bakmıyorsun demektir.";
        d["Story/Prologue/ScoutRule4"] = "Doğru ganimeti topladığın sürece üretemeyeceğin hiçbir şey yoktur.";
        d["Story/Prologue/ScoutRule5"] = "Tüm radyo frekanslarını takip et. Hâlâ yayın yapıyorsa suyun üzerinde demektir.";
        d["Story/Prologue/ScoutRule6"] = "Senden önce gelenler oldu, senden sonra da gelenler olacak. Yolu işaretlemeyi unutma.";
        d["Story/Prologue/ScoutRule7"] = "Dünya sulara gömüldü ama hikâyeleri hâlâ yaşıyor. Toplayabildiğin kadarını topla.";
        d["Story/Prologue/ScoutRuleSharkAlert"] = "Ve Tanrı aşkına, köpekbalıklarına dikkat et.";

        d["Story/FirstPage"] = "İlk sayfa";
        d["Story/Intro/FamilyPicture"] = "Kuru bir kara parçasında görüşeceğiz. //Abla";
        d["Story/Intro/FishingPicture"] = "Büyük balığı yakalamak istiyorsan yakalayana kadar denemekten vazgeçme! //Dede";
        d["Story/Intro/MechanicPicture"] = "Gözlerini kapat yeter, kendini yeniden orada bulacaksın.";
        d["Story/Intro/BikerPicture"] = "Ben ve çocuklar.";
        d["Story/Intro/ExecutivePicture"] = "Ne için mücadele ettiğini asla unutma.";
        d["Story/Intro/ScientistPicture"] = "Dünyanın en büyük şapşalına.";

        // === Radyo Kulesi (Radio Tower) ===
        d["Story/RadioTower/PostIt"] = "İnsanlar mı var?";
        d["Story/RadioTower/Note1"] =
            "12 ARALIK:\n\n" +
            "Geceyi geçirmek için durduk. Owl kuleye tırmandı. Görünüşe göre radyo hâlâ çalışıyor. Selene'ye varmamıza iki hafta var ama ekipten ses çıkmıyor.\n\n" +
            "Ortamın biraz gergin olduğu söylenebilir. Diğer tesislerin tamamı sular altında kaldı. Yani... Selene de düştüyse elimizde hiçbir şey kalmadı demektir. Üstelik Sparrow ikimizle de konuşmuyor.\n\n" +
            "Umarım insanlığın son umudu biz değilizdir.\n~Cuckoo";
        d["Story/RadioTower/Note2"] =
            "OCAK:\n\n" +
            "Haftalar geçti. Bu platformda yalnızca Owl ile ben kaldık. Sparrow tekneyi alıp gitti. Nedenini bir türlü anlayamıyorum... Her şey o kadar gizli tutuluyor ki. Gerçek adlarını bile bilmiyorum!\n\n" +
            "Tek bildiğim, Selene'deki ekibin bir prototipi çalıştırmayı başardığı ve daha fazla insana ihtiyaç duyduğuydu. O insanlar BİZ olacaktık ve bu felaketten birlikte bir çıkış yolu bulacaktık.\n\n" +
            "Owl kulenin tepesinde bağırıyor. Belki radyo bir sinyal yakalamıştır? Sen misin Sparrow?\n~Cuckoo";
        d["Story/RadioTower/Note3"] =
            "Şey... ŞUBAT(?)\n\n" +
            "Pek çok sinyal yakaladık. Belki birileri gelip bize yardım eder. Henüz açlıktan ölmüyoruz... şimdilik.\n\n" +
            "Selene'deki reaktör bu uçsuz bucaksız okyanusa karşı tek şansımız olabilir ve sen de bunu biliyordun Sparrow. Owl bize ihanet ettiğini düşünüyor. Ama bizi burada bırakmak için geçerli bir nedenin olmalı.\n\n" +
            "Umarım Selene'ye ulaşırsın. Umarım reaktörü tamamlarsın. Hepimiz için.\n~Cuckoo";
        d["Story/RadioTower/Note4"] =
            "OWL'UN RADYO NOTLARI:\n" +
            "22 Ara ~Acil yardım çağrısı alındı. Balboa Adası.\n" +
            "9 Oca ~Cuckoo gerçekleri kabullenmiyor.\n" +
            "2 Şub ~Uzaktan silah sesleri. Tangaroa Şehri mi?\n" +
            "14 Şub ~Sparrow'un telsizi. Selene'de mi?\n" +
            "6 Mar ~Yeni bir yardım çağrısı. Varuna Noktası. Kayıp çocuk?\n" +
            "16 Nis ~Salcılar UTOPIA hayali kuruyor. Boş bir umut.";

        // === Vasagatan ===
        d["Story/Vasagatan/HannesLetter1"] =
            "Kaptandan güneydeki yüksek kulelerden birine doğru ilerlediğimizi duydum. Umarım aklın başına gelir ve peşimizden gelirsin.\n\n" +
            "Şehrin başarısızlığa mahkûm olduğunu biliyordun Ruben. Neden her zaman bu kadar inatçı olmak zorundasın?\n~Hanne";
        d["Story/Vasagatan/HannesLetter2"] =
            "Ruben,\n\n" +
            "Bu yat böylesi bir yolculuğa hiç hazır değil. Olof dans pisti için yer ayırmış ama erzak için yer bırakmamış. Şişeler ise barın yolunu çoktan bulmuş bile. Eski bir asker olarak Olof'un en azından pratik düşüneceğini sanmıştım. Oysa hepsi bunu lüks bir tatil gezisi sanıyor.\n\n" +
            "Özür dilerim Ruben. Ayrılmamalıydım.\n~Hanne";
        d["Story/Vasagatan/HannesLetter3"] =
            "Dün gece kocaman bir sıçan gördüm... Ürkütücü derecede büyüktü. Mürettebata kilitli erzak depolarında istila olduğunu anlatmaya çalıştım. Bana güldüler.\n\n" +
            "Seni özlüyorum Ruben.\n~Hanne";
        d["Story/Vasagatan/MagazineClippingFactbox"] = "Bilgi Kutusu";
        d["Story/Vasagatan/MagazineClippingTitle"] = "MAVİLİKTEKİ ŞEHİRLER";
        d["Story/Vasagatan/MagazineClipping1"] =
            "projenin maliyetini \"neredeyse suç niteliğinde\", kapsamını ise \"en hafif tabirle akıl almaz\" olarak nitelendirdi. Sert muhalefete rağmen Yüzen Şehirler Projesi yavaşlayacak gibi görünmüyor. Eski General Olof Wilkstrom'un konuya ilişkin son açıklamasına göre:\n\n" +
            "\"Halkımızın üzerindeki yükün tamamen farkındayız. Ancak seçeneklerimiz giderek daralıyor. Ya bu süreci birlikte atlatacağız ya da Stockholm ile birlikte dalgaların altına gömüleceğiz.\"";
        d["Story/Vasagatan/MagazineClipping2"] =
            "\"Ya bu süreci birlikte atlatacağız ya da Stockholm ile birlikte dalgaların altına gömüleceğiz.\"";
        d["Story/Vasagatan/MagazineClipping3"] =
            "Wilkstrom, kişisel yatında yapılan tadilatlara ilişkin söylentiler hakkında yorum yapmayı reddetti. Yüzen Şehir Projesi'ndeki muhbirler sorulduğunda ise röportajı yarıda kesti. İsimsiz kaynaklara ulaştığımızda şu bilgileri doğruladık -";
        d["Story/Vasagatan/OlofsLog1"] =
            "Kaptan sürekli belirlediğim rotadan şikâyet ediyor. Bir kez daha tekrarlarsa disiplin cezası alacak.\n\n" +
            "Mürettebat emirleri dinlemiyor. Bu disiplinsizlikleri karşısında hayrete düşüyorum. Kuru toprağın yok olmasıyla rütbe ve saygınlığın da ortadan kalktığını sanıyorlar. Hayır, seçkin konuklarımın arasına karışmalarına izin verilmeyecek. Ve kesinlikle ek tayın alamayacaklar.\n\n" +
            "Minnettar olmalılar. Hayatta olmalarının tek sebebi benim.\n~Olof Wilkstrom";
        d["Story/Vasagatan/OlofsLog2"] =
            "Şüphelendiğim gibi mürettebat tamamen beceriksiz. Şimdi de birkaç hafta içinde erzakımızın yarısını SIÇANLARIN yediğini iddia ediyorlar. Bu gülünç 'sinsi sıçanlardan' birini bana canlı getirebilirlerse tayınlarını artıracağıma söz verdim.\n\n" +
            "Elbette gıda kıtlığının çözülmesi gerekecek. Bu gece hangi personelin tasfiye edilmeye daha uygun olduğunu görüşeceğiz.\n~Olof Wilkstrom";
        d["Story/Vasagatan/OlofsLog3"] =
            "Bu 'sinsi sıçanlarda' potansiyel var. Bir zamanlar sıradan sıçan oldukları açık; şimdi ise çok daha vahşi ama bir o kadar da zeki yaratıklara dönüşmüşler.\n\n" +
            "Eğitimlerinde şimdiden ilerleme kaydettim. Ödül olarak yiyecek, ceza olarak acı kullanarak onları hizaya sokabiliyorum. Kanlarını paylaştıkça mutasyonları hızlanıyor. Acaba başka bir tür de aynı tepkiyi verir mi? Buradan çok uzak olmayan Karavan Kasabası adlı bir yerden yayın yakaladım.\n\n" +
            "Orada canlı hayvan sürüleri varmış. Artık bu derme çatma mürettebata ihtiyacım yok. Gerçek askerler yaratacağım. Sadık askerler.\n~Olof Wilkstrom";
        d["Story/Vasagatan/Recording1"] =
            "(Ses Kaydı Dökümü)\n" +
            "(Hanne) - \"Bu da ne demek oluyor? Onları öylece kovamazsın. Açık denizdeyiz!\"\n" +
            "(Olof) - \"Hanne, seni buraya motorları çalışır tutman için getirdik. Görevin-\"\n" +
            "(Sinsi Sıçan) - *Kuduz hırıltılar.*\n" +
            "(Hanne) - \"Bu o kahrolası dev sıçanlardan biri! Ona ne yapıyorsun?!\"\n" +
            "(Olof) - \"Dışarı çık. İşini yap.\"";
        d["Story/Vasagatan/Recording2"] =
            "(Ses Kaydı Dökümü)\n" +
            "(Kaptan) - *Kapı vurulur* \"Wilkstrom, durum acil. Sis çöktü. Suyun ne kadar yükseldiğini bilmiyoruz. Haritalar işe yaramıyor. Hemen-\"\n" +
            "(Olof) - \"Mürettebat isyan planlıyor Kaptan. Harekete geçme vakti.\"\n" +
            "(Kaptan) - \"İsyan mı? İnsanlar sadece hayatta kalmaya çalışıyor, ben- Aklını mı kaçırdın sen?\"\n" +
            "(Olof) - \"Sana yaşama şansı verdim. Şimdi kendimizi kitlelerden korumalıyız. 'Sinsi sıçanları' kendi lehimize kullanacağız.\"";
        d["Story/Vasagatan/Recording3"] =
            "(Ses Kaydı Dökümü)\n" +
            "[Geminin gövdesi sert kayalıklara sürtünerek parçalanır.]\n" +
            "(Kaptan) - \"Filikalara koşun! Çabuk!\"\n" +
            "(Hanne) - \"Olof! Seni korkak!\"\n" +
            "(Sinsi Sıçan) - *Saldırgan hırıltı.*\n" +
            "(Kaptan) - \"Dikkat et!\"\n" +
            "[Kayıt kesilmeden hemen önce boğuk çığlıklar duyulur.]";

        // === Balboa Adası ===
        d["Story/BalboaIsland/Schedule"] = "NÖBET ÇİZELGESİ";
        d["Story/BalboaIsland/CorreasDiary1"] =
            "Üç ay önce kardeşim Astrid ile birlikte Balboa Korucu İstasyonu'nun sorumluluğunu üstlendik. Ayı popülasyonunu kontrol altında tutuyor ve röle kulelerini çalışır halde tutuyorduk. Yeni vardiyanın haftalar önce gelmesi gerekiyordu. Ama yerimize kimse gelmedi.\n\n" +
            "Astrid ortadan kaybolduktan sonra kendimi bu kadar yalnız hissetmemem için HENRY düşüncelerimi yazmamı önerdi.\n~BRUNO";
        d["Story/BalboaIsland/CorreasDiary2"] =
            "Çocuklar kavga ediyor. Astrid olsa onları nasıl susturacağını bilirdi. Açıklıkta onun ingiliz anahtarını buldum. Telsizden sürekli sesleniyorum. Lütfen. Sadece konuşmak istiyorum kardeşim.\n\n" +
            "MIRANDA dışarıda çığlık atıyor. Umarım HENRY ile yakında barışırlar.\n~BRUNO";
        d["Story/BalboaIsland/CorreasDiary3"] =
            "Bütün gece ERROL'u görmedim. MIRANDA'ya sordum ama HENRY ile birlikte bana tek kelime etmiyorlar. Bir şey saklıyorlar. Teknemde yalnızca ikisine yetecek yer olduğunu mu anladılar yoksa? Kararımı verdim. Kalan röle istasyonlarının başına ÜÇÜZLERİ bırakacağım. Ayılarla da BOBBY ilgilenecek. Evet. Böylesi herkes için en iyisi.\n\n" +
            "Bu yerde ne çok anımız var. Seni bulacağız kardeşim. Söz veriyorum.\n~BRUNO";
        d["Story/BalboaIsland/DollNote1"] = "İHANET. BABAM KATİLLERE GÜVENİYOR.\n~BOBBY";
        d["Story/BalboaIsland/DollNote2"] = "BİZİ GERİDE BIRAKACAKTI. BUNA İZİN VEREMEYİZ.\n~N&D&L";
        d["Story/BalboaIsland/DollNote3"] = "BABAM BİR SEÇİM YAPMAK ZORUNDA. BENİ SEÇMEYECEĞİNİ BİLİYORUM, BU YÜZDEN KURTULACAĞIM.\n~BOBBY";
        d["Story/BalboaIsland/DollNote4"] = "TEKNEDE HEPİMİZE YER YOK. ÖZÜR DİLERİM ERROL.\n~MIRANDA";
        d["Story/BalboaIsland/DollNote5"] = "SUÇLULAR HUZUR BULAMAZ. DİNLENMEK İSTİYORSAK CEZALANDIRILMALIYIZ.\n~BOBBY";
        d["Story/BalboaIsland/PictureOfTwoEngineers"] = "HİÇLİĞİN ORTASINDAN MUTLU NOELLER\n~CORREA İKİZLERİ";
        d["Story/BalboaIsland/NoteFromHenry"] = "BABAM KARARINI ÇOKTAN VERDİ. HALAMIN PEŞİNDEN GİDİYOR. MIRANDA DA HER ZAMANKİ GİBİ ONUN PEŞİNDE.\n~HENRY";

        // === Karavan Adası (Caravan Town) ===
        d["Story/CaravanIsland/UpdateRequired1"] = "Karavan Kasabası ve daha fazlası 'İkinci Bölüm' güncellemesiyle geliyor";
        d["Story/CaravanIsland/UpdateRequired2"] = "Geliştirme sürecini takip etmek için aşağıdaki sosyal medya bağlantılarımıza tıklayın.";
        d["Story/CaravanIsland/DettosJournal1"] =
            "DETTO'NUN BİLİMSEL GÜNLÜĞÜ -GİZLİ-\n\n" +
            "Annem aklımdakilerin kalıcı olması için yazmamı söyler, ben de yazıyorum. Karavan Kasabası suyun ortasından yükselen büyük bir kayalık. Domuz yetiştirmeye uygun toprağı var. Balık tutabiliyoruz. Sebze yetiştirebiliyoruz. Tek kusuru sırtlanlar ama onlar da çoğunlukla uysal.\n\n" +
            "Buraya Cakarta'nın yarısıyla birlikte bir teknede geldik. Annem zeki, babam da iyi kaynak ustası olduğu için kalmamıza izin verdiler. Bana fazladan boğaz diyorlar ama onlara göstereceğim! Sorun suyun yükselmesi, değil mi?\n\n" +
            "Peki ya suyu ortadan kaldırırsak?";
        d["Story/CaravanIsland/DettosJournal2"] =
            "DETTO'NUN BİLİMSEL GÜNLÜĞÜ -ÇOK GİZLİ-\n\n" +
            "Sanjay su pompası fikrinin işe yaramadığını söylüyor; çünkü kuyuda bütün okyanus suyuna yetecek yer yokmuş. Üstelik komşular bardaklarından tuzlu su çıkmasından şikâyet ediyor. Şikâyet ediyorlar çünkü bilime sabırları yok!\n\n" +
            "Babama neden bunca suyun olmadığı başka bir gezegene uçmadığımızı sordum. Babam sadece güldü. Ama Sanjay bana harika bir fikir veren bazı resimler gösterdi...\n\n" +
            "İyi adam şu Sanjay.";
        d["Story/CaravanIsland/DettosJournal3"] =
            "DETTO'NUN DENEY GÜNLÜĞÜ -DENEME #733-\n\n" +
            "Babam roketi kaynaklamama yardım etti, Sanjay de ateşlemek için birkaç havai fişek ödünç aldı.\n\n" +
            "Patlama yüzünden babam herkesten özür dilemek zorunda kaldı. Anlamıyorum, alt tarafı bir testti. Ne kadar da abarttılar! Sanjay yangını söndürmeme yardım etmeseydi aletlerime el koyacaklardı.\n\n" +
            "İyi yardımcı şu Sanjay.";
        d["Story/CaravanIsland/DettosJournal4"] =
            "DETTO'NUN BİLİMSEL GÜNLÜĞÜ -SU ALTI ZULALARI-\n\n" +
            "Beni sudan çıkarır çıkarmaz Sanjay ağlayarak kaçtı. Hiç profesyonelce değil.\n\n" +
            "Su altında bir sürü hurda var ama hiçbirini çıkaramadım. Üzücü. Babam yeni deney yapmamı yasakladı. Bence annem hastalandığı için bu kadar öfkeli.\n\n" +
            "Doktor Henry iyileşeceğini söyledi, yani her şey yoluna girecek.";
        d["Story/CaravanIsland/DettosJournal5"] =
            "DETTO'NUN BİLİMSEL GÜNLÜĞÜ -CANAVAR ARAŞTIRMASI-\n\n" +
            "Kasabaya Olof mudur nedir bir yabancı geldi. Babam sürekli onun toplantılarına gidiyor, çocukların girmesi yasak. Ama geceleyin Sanjay'in yardımıyla yabancının gemisine gizlice girdim. Belki annem için ilaç vardır diye düşünmüştüm...\n\n" +
            "Ama Olof'un gemisi kafeslerle doluydu. Kafeslerde dev sıçanlar ve... devasa bir sırtlan vardı. Çok öfkeliydiler! Sanjay onları besleyip kendi 'ordusu' olarak eğitmekten bahseden notlar buldu. Sanjay, Olof'un kötü biri olabileceğini düşünüyor.\n\n" +
            "Sanırım haklı.";
        d["Story/CaravanIsland/DettosJournal6"] =
            "DETTO'NUN MACERA GÜNLÜĞÜ\n\n" +
            "Babam gitmemiz gerektiğini söylüyor. Annemin hastalığı ağırlaşıyor ve o tuhaf adam Olof'un emirler yağdırdığını duydum. Bütün sırtlanları kafeslere topladıklarını gördüm. Sanjay salları kayalıklardan ayırmaya yardım ediyor.\n\n" +
            "Doktor Henrik'e annemi sordum. O da hasta görünüyordu. Domuzlardan uzak durmamı söyledi. Ve Olof'tan.\n\n" +
            "Sanjay korktuğunu söylüyor. Akıllı adam şu Sanjay.";
        d["Story/CaravanIsland/OlofsSpeech"] =
            "SALCILARA HİTAP, 17 Mayıs - BEŞİNCİ TASLAK\n\n" +
            "Neden - Benim, yani Olof Wilkstrom'un o yozlaşmış şehri neden terk ettiğimi sanıyorsunuz? Çünkü sıradan emekçi insanları içeri almayı reddettiler. Dehşete düştüm. Neden kıyametten yalnızca seçkinler kurtulsun? Lükslerini paylaşmaya ZORLANMALILAR.\n\n" +
            "-Alkış için duraksama-\n\n" +
            "Peki onları kim zorlayacak? Çok doğru. Bu yeni güney denizinin en cesur salcıları. SİZ! TANGAROA'YI ALIN! GELECEĞİNİZİ GERİ ALIN!";
        d["Story/CaravanIsland/SanjayMessage"] =
            "Adım Sanjay. Sanırım başım büyük belada.\n\n" +
            "Detto eski bir dalgıç başlığı ve bir bisiklet kullanarak dalgıç kıyafeti yaptı. Dibe inebilmek için ağırlık taktı ama fazla kaçırdı. Şimdi buradan ayrılırsam bisikleti çevirip Detto'ya kimse hava pompalayamayacak!\n\n" +
            "Hapse atılırsam bu not masum olduğumun kanıtıdır!";
        d["Story/CaravanIsland/DoctorsNote"] =
            "Üç gün oldu. Bu kulübede mahsur kaldım, çok ağır hastayım. Bu halimle kimseyi tedavi edemem, insanlar da bunun farkında. Beni burada bırakmalarını kendim istedim.\n\n" +
            "Sebebi domuzlar. Haftalardır tuhaf davranıyorlardı. Görmezden gelmişim. Kasapların hastalandığını bile fark etmemişim. Her şey Olof Wilkstrom geldiğinde başladı ve bunun tesadüf olduğuna inanmıyorum.\n~Dr. Henrik Scholl";
        d["Story/CaravanIsland/RaftTownArticleCaption1"] = "TEK VÜCUT HALİNDE YELKEN AÇMAK";
        d["Story/CaravanIsland/RaftTownArticleCaption2"] = "ENDONEZYA'NIN SAL KASABALARI";
        d["Story/CaravanIsland/RaftTownArticle1"] =
            "Cakarta'nın sular altında kalması, karaya ulaşmaya çalışan bölge halkının birbirine bağlı dev sal yerleşimleri kurmasına yol açtı.\n\n" +
            "Bu sal kasabalarının ilk sakinlerinden Putri Reyes, muhabirlerimizin yaşam koşullarına ilişkin sorusuna \"Elimizdekilerle idare ediyoruz\" yanıtını verdi. Büyük ölçüde deniz akıntılarıyla sürüklenen bu yerleşimler hızla büyüyerek kıyı yönetimleri arasında ciddi endişe yaratıyor.";
        d["Story/CaravanIsland/RaftTownArticle2"] =
            "Dışişleri bakanı bu sabah yaptığı açıklamada durumu \"yaklaşmakta olan bir denizcilik felaketi\" sözleriyle tanımladı. Tüm endişelere karşın pek çok kişi sal kasabalarının geçerli bir alternatif olabileceğine inanıyor. Güney yarımkürede sığınak kuleleri inşa edildiğine dair söylentiler ise gerilimi daha da artırdı.";

        // === Tangaroa ===
        d["Story/Tangaroa/Ruben1"] =
            "Kaptan Tulley motorları son sınırına kadar zorlamamızı emretti. Bir sal filosundan ya da benzeri bir şeyden kaçmaya çalışıyoruz. Bu gidişle reaktör aşırı ısınacak. Kuleye uyarı gönderdim. Tulley'nin umurunda bile değil.\n\n" +
            "Umarım senin durumun daha iyidir Hanne. Çok daha iyi.\n~Ruben";
        d["Story/Tangaroa/Ruben2"] =
            "Motorlar tamamen bitti. Üst kattakiler ağır karne uygulamasından zaten burnundan soluyordu. Şimdi tamamen dalgaların insafına kaldık.\n\n" +
            "Ufuktaki sallar her geçen saat daha da yaklaşıyor. Reaktörü şimdi mühürlüyorum. Kaptan Tulley ne derse desin umurumda değil.\n\n" +
            "Burada olmana gerçekten çok ihtiyacım vardı Hanne.\n~Ruben";
        d["Story/Tangaroa/Ruben3"] =
            "Üst kattan çığlıklar geliyor. Kaptan salcıların üzerine ateş açtıktan sonra tam bir ayaklanma patlak verdi. Bazıları Tulley'nin emirlerini destekledi, bazılarıysa sertçe karşı çıktı.\n\n" +
            "Küçük bir sal su girişinden içeri süzüldü. Ama üzerinde yalnızca bir çocuk vardı. Sanırım anne babası hastaymış. Zavallı çocuk pek konuşmuyor.\n\n" +
            "Tangaroa artık kaybedilmiş bir dava. Buradan çıkıyoruz.\n~Ruben";
        d["Story/Tangaroa/Ruben4"] =
            "Ortalık sessizleşti. Güvenlik ekipleri gülünç golf arabalarıyla hâlâ devriye gezip düzeni sağlamaya çalışıyor. Salcıların içeri bir tür dev sıçan saldığını duydum. Ha, bir de bütün hizmetçi robotlara şok cihazı bağlamışlar! Üst katta saçma sapan bir gerilla savaşı dönüyor.\n\n" +
            "Bir tekneyi onarıyoruz ama motoru yok. Salcı çocuk golf arabalarından birinin motorunu sökebileceğimizi düşünüyor. Hiç de fena fikir değil.\n\n" +
            "Kaptan Tulley ve 'yatırımcılar' hâlâ kulenin tepesinde. Bırakalım orada çürüsünler.\n~Ruben";
        d["Story/Tangaroa/Ruben5"] =
            "Çocuğun adı Detto. Bu yaşta birinin motoru nasıl böyle baştan kurabildiğini aklım almıyor ama artık çalışan bir teknemiz var.\n\n" +
            "Yola çıkmadan önce hayatta kalan birkaç kişiyi daha toplayacağız. Salcılar ya apartmanlara saklandı ya da tekrar denize açıldı. Çoğu hasta görünüyordu. Bu kadar çaresiz olmalarına şaşmamalı.\n\n" +
            "Acele etmeliyiz. Salcılarla gelen o iri sıçanlar çok saldırgan. Bırakalım Tangaroa'yı kemirip bitirsinler. Senin için geliyorum Hanne. Duyduğumuz o yeri hatırlıyor musun? Sığınağı? Orada buluşacağız, biliyorum.\n\n" +
            "Orada görüşürüz. Utopia.\n~Ruben";
        d["Story/Tangaroa/GardenerDiary"] =
            "Olamaz, olamaz, olamaz. Bütün ekosistem mahvoldu!\n\n" +
            "Kaptan Tulley'yi haftalardır bu konuda UYARIYORUM. Sözleşmem başkasına anlatmama izin vermiyor ve bu sır içimi kemiriyor. Muz ağaçları yeterince meyve vermeyecek. Böcek istilasından bahsetmiyorum bile...\n\n" +
            "Yıl sonuna kalmaz açlıktan kırılacağız. Belki daha da erken!\n~Sevgilerle, Bahçıvan Johan";
        d["Story/Tangaroa/RiotLog"] =
            "(Ses Kaydı Dökümü)\n" +
            "(Güvenlik) - \"Hayır efendim, düşmanca bir hareket yapmadılar. Evet, yalnızca slogan atıyorlar.\"\n" +
            "(Kaptan Tulley) - *Boğuk yanıt.*\n" +
            "(Güvenlik) - \"Evet efendim, silahlıyım. Ama açık konuşmama izin verirseniz tazyikli su toplarını kullanabiliriz-\"\n" +
            "(Kaptan Tulley) - *Boğuk emir.*\n" +
            "(Güvenlik) - \"Emredersiniz efendim. Hayır efendim.\"\n" +
            "(Telsiz paraziti kesilirken güvenlik görevlisinin sesi titrer.)\n" +
            "(Güvenlik) - \"Tulley yaralamak için ateş açın mı dedi..?\"";
        d["Story/Tangaroa/TulleyNote"] =
            "Adım James Tulley. Bu benim son mesajım. Tangaroa Şehri neredeyse hiç test edilmemiş motorlarla, tamamen teorik temeller üzerine inşa edildi ve mürettebatımızın alın teriyle ayakta durdu. Ama hiçbir zaman sürdürülebilir değildik. Bunu aylar önce kabullenmeliydim.\n\n" +
            "Salcılar geldiğinde onları bizimle birlikte açlığa terk edebilirdim. Ama yapmadım. Tek doğru karar Tangaroa'yı dalgalara terk etmekti.\n\n" +
            "Şimdi burada, bir zamanlar dünyayı yöneten iki düzine aptalla birlikte köprü üstünde kilitli kalacağım. Merak etmeyin. Sonumuz gelmeden günahlarımızın bedelini ödeyeceğiz.\n~Kaptan Tulley";

        // === Varuna Noktası ===
        d["Story/Varuna/Grabber1"] =
            "Varuna Noktası delik deşik bir yer. Fark edilmeden dolaşmayı çok kolaylaştırıyor.\n\n" +
            "Bugün bir çekiç yürüttüm. Dün de ustabaşının zulasından kurutulmuş et almıştım. Yiyecek aşırmak o kadar eğlenceli değil, sonunda bozuluyor. Geveze sondajcıdan aldığım saat çok daha heyecan vericiydi.\n\n" +
            "Bu gece çok daha iyi bir şey kapmak istiyorum.";
        d["Story/Varuna/Grabber2"] =
            "Bu sabah hakkımda konuştuklarını duydum. Bana 'Kapkaççı' adını takmışlar. Hoşuma gitmeye başladı.\n\n" +
            "Zulamı taşıdım. Artık daha yukarıda, yeni katta. Tam burunlarının dibinde. Ustabaşı kamera olmamasından yakınıyordu. Hah! Sanki fark ederdi. Duvarların gözü olsa yine yakalanmam.\n\n" +
            "Bu işte ustalaşmaya başlıyorum.\n~Kapkaççı";
        d["Story/Varuna/Grabber3"] =
            "Artık yeni katlarda çalışmıyoruz. Herkes 'Kapkaççı'dan korkuyor. 'Sular daha da yükselmeden' ayrılmaktan söz ediyorlar. Salcıların ele geçirdiği diğer inşaat projesine gideceklermiş. Adına Utopia diyorlar.\n\n" +
            "Hah! İhtiyacım olan tek ütopya tam burası! Kuleyi sağlama almaya başladım. Ben yaşadığım sürece kimse hazineme dokunamayacak. Kimse yuvama ulaşamayacak!\n~Kapkaççı";
        d["Story/Varuna/Grabber4"] =
            "Buraya uğrayanlar fazla kalmıyor. Neden mi? Muhtemelen eşyalarını çalıp durduğum için...\n\n" +
            "Bugün Ruben adında bir adamla Detto adında bir çocuk geldi. Fırtınaya yakalanmışlar, erzak arıyorlardı. Uyuduklarında bütün alet çantalarını yürüttüm. Kaba saba şeyler ama yine de iş görür!\n" +
            "Sabah uyandıklarında öyle paniğe kapıldılar ki arkalarına bakmadan yelken açtılar. Çok komikti!\n~Kapkaççı";
        d["Story/Varuna/Grabber5"] =
            "Dün oyuncak bebeklerle konuşan bir adam geldi. Yüksek sesli tartışmalarını epey eğlenceli buldum. Belki ben de biraz insan yüzü özlemişimdir.\n\n" +
            "Adam elinde uydu çanağıyla vincin en tepesine tırmandı. Küçük telsizinden 'Astrid' diye seslendi. Pek... başarılı görünmüyordu.\n\n" +
            "Bebeklerinden birini... çalmış olabilirim. Adı 'Miranda'ymış. Adam bütün gün çıldırdıktan sonra bir saat önce ayrıldı! Hah! Bugünlerde ne tuhaf insanlar var.\n~Kapkaççı";
        d["Story/Varuna/Grabber6"] =
            "Aklımda 'ana hazine deposu' olmasa bugünlerde canım çok sıkılırdı. Yükselen sular onu benden çaldı. Daha erken davranmalıydım.\n\n" +
            "Şimdi yolun ortasında büyük bir bela var. Uğraşmak riskli ama buna değebilir. Düşüncesi bile içimi kemiriyor.\n\n" +
            "Hem alt tarafı tek bir köpekbalığı. Ne kadar zor olabilir ki?\n~Kapkaççı";

        // === Temperance ===
        d["Story/Temperance/Bruno1"] =
            "MIRANDA'yı zaten kaybettim. Seni de kaybetmeyeceğim HENRY.\n\n" +
            "İkimiz uzak güneyden gelen bir sinyali takip ettik. Kardeşimden geldiğini biliyorum. Hiç şüphem yok.\n\n" +
            "HENRY kuşkulu. Soğuğun tehlikeli olacağını düşünüyor. Bense kar fırtınasının içinde gizlenen şeyden daha çok korkuyorum...\n~Bruno";
        d["Story/Temperance/Bruno2"] =
            "Bu donmuş adanın her yanı ayılarla dolu!\n\n" +
            "Kaçmaya çalışırken içlerinden biri tekneyi paramparça etti. Her zamanki numaraların hiçbiri işe yaramadı. Elinde havalı kornayla o çocuk çıkagelmese HENRY ile beni yiyeceklerdi. Adı Detto. Buraya hayatta kalan birkaç kişiyle geldiğini söylüyor.\n\n" +
            "HENRY'ye çocuğa güvenip güvenmemem gerektiğini sordum. Ama yanıt alamadım.\n~Bruno";
        d["Story/Temperance/Bruno3"] =
            "Detto, HENRY ile bana terk edilmiş birkaç iglo gösterdi. Çocuk kablolarla biraz oynayıp kapılarını açtı. Ama büyük iglo hâlâ kapalı. İçinde ne olduğunu merak ediyorum...\n\n" +
            "Detto beni Ruben adında bir adamla tanıştırdı. Yaralıydı. Ayı saldırısı izlerine benziyordu, ben de yaralarını sarmasına yardım ettim. Astrid de yaralarımı hep böyle sarardı.\n\n" +
            "Neredesin kardeşim?\n~Bruno";
        d["Story/Temperance/Bruno4"] =
            "Şu Detto denen çocuk gerçekten çok zeki. Topladığımız hurda malzemelerle teknemi onarmayı başardı. Ruben de iyileşiyor ama... benimle pek konuşmak istemiyor gibi. Ne zaman HENRY ile konuşsam ikisi de dik dik bana bakıyor..?\n\n" +
            "HENRY bize bakışlarından hiç hoşlanmıyor. Sanırım bir şeyler yapmam gerek.\n~Bruno";
        d["Story/Temperance/Bruno5"] =
            "Tekne yola çıkmaya hazır. Detto havalı kornasıyla hazır bekliyor, Ruben de en azından yürüyebiliyor.\n\n" +
            "HENRY geride kalıyor. İçim buruk. Artık benimle konuşmuyor ama birinin geride kalması daha güvenli olacak. Detto pek çok insanın yaşadığı bir yer olduğunu söylüyor. Ruben, Astrid'in orada olabileceğini düşünüyor. Bu buz gibi yerde olmadığı kesin.\n\n" +
            "İnsanlarla konuşmak güzelmiş.\n~Bruno";
        d["Story/Temperance/Sparrow1"] =
            "Bana Sparrow derler. Bunu kim bulursa bilsin ki her zaman insanlığın iyiliğini her şeyin üstünde tuttum. Her zaman.\n\n" +
            "İki meslektaşımla birlikte Selene'ye gönderildim. İçlerinden birinin 'yatırımcıların' köstebeği olduğunu öğrendim. Owl'un Selene'ye gelmesine izin verilseydi, bu sınırsız temiz enerji bilgisi bizi bu felakete sürükleyen aynı insanların tekeline geçecekti.\n\n" +
            "Diğer meslektaşımı... geride bıraktım. Sana güvenemedim Cuckoo. Yapamadım. Risk çok büyüktü. Umarım beni affedersin.\n~Sparrow";
        d["Story/Temperance/Sparrow2"] =
            "Selene tesisi tek bir amaç için kuruldu: yüzen şehirlere güç verecek deneysel reaktörleri mükemmelleştirmek. Kolay iş değildi. Ama teoride başarıldı. Ne var ki temel bir prototip dışında üretim yapacak insan gücümüz yok. Gerçekten kurulabileceğini biliyorum! Yalnızca daha fazla insana ihtiyacımız var.\n\n" +
            "Salcıların eski dünyanın hayatta kalanlarıyla barış içinde yaşadığı bir yer var. Adına Utopia diyorlar. Belki orada verdiğimiz yıkımı tersine çevirmeye başlayabiliriz. Ama dün onlardan bir mesaj aldık. 'Yatırımcılardan' biri topluluğun kontrolünü ele geçirmiş. Olof Wilkstrom. Bu umut dolu Utopia'ya yapacaklarından korkuyorum.\n~Sparrow";

        // === Utopia ve Final ===
        d["Story/Utopia/Captives"] =
            "UTOPIA HALKINDAN ÇAĞRI\n\n" +
            "Olof Wilkstrom'a SAKIN güvenmeyin. Buraya vardığında sözlerine iyi niyetle inandık. Her fırsatta bizi sömürdü. Şimdi tüm 'muhalifleri' demir parmaklıklar ardına kapattı. Ki saydığım kadarıyla bu herkes demek.\n\n" +
            "Bunu okuyan kişi: Olof yukarıda, pazar meydanında olmalı. Kuduz canavarlarına DİKKAT ET! Lütfen ana anahtarı ondan al. Bizi kurtar! Utopia'yı ÖZGÜR BIRAK!\n~Hanne, Utopia Temsilcisi";
        d["Story/Utopia/DettoRaft"] =
            "DETTO'NUN UTOPIA GÜNLÜĞÜ -SÜPER GİZLİ-\n\n" +
            "Artık kendime ait bir salım var! Üstelik gerçek rüzgâr türbinlerine bağlı! Biraz daha gücüm olsa yapabileceğim tüm deneyleri bir düşünsenize...\n\n" +
            "Ama şimdi o kaçık Olof burada da ortaya çıktı. Kafeslerini çoktan kıyıya indirdi ve 'ordusuyla' herkese yardım edeceğine söz veriyor.\n\n" +
            "Onu son gördüğümde Olof Wilkstrom, Karavan Kasabası'nı mahvetmişti. Onu ASLA affetmeyeceğim! Umarım Hanne ve Ruben beni dinler. Ona güvenilmez!\n\n" +
            "Her ihtimale karşı salımın güvenliğini artırmaya karar verdim. Bu harita yalnızca EN ZEKİ insanların içeri girmesine izin verecek!\n\n" +
            "Tıpkı benim gibi!";
        d["Story/Utopia/EndSlides"] =
            "Okyanusun kendisi Öncü Gözcüleri paramparça ettiğinde, hayatta kalanların elinde hiçbir şey kalmamıştı.\n\n" +
            "Yine de pes etmediler; hiçlikten doğrulup sular altındaki dünyamıza meydan okudular ve umudu geri getirdiler.\n\n" +
            "Şimdi onların cesareti sayesinde Utopia bir kez daha özgür.\n\n" +
            "Bu son şansla birlikte iyileşmeye giden yavaş ve zorlu yolculuğa başlayabiliriz.\n\n" +
            "Bugünden itibaren hepimiz birer Öncü Gözcüyüz; insanlığın bir sonraki adımını keşfetmeye hazırız.";
    }
}
