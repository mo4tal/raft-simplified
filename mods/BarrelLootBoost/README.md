# BarrelLootBoost (`v2.0.0`)

**GUID:** `com.mo4tal.raft.barrel-loot-boost`  
**Sürüm:** `2.0.0`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

## Öne Çıkan Özellikler (`v2.0.0`)

Denizdeki tüm yüzen variller (`Pickup_Floating_Barrel`), yüzen kasalar (`Pickup_Floating_Box`) ve ada/kule/sal kasaları (`LandmarkCrate*`) toplandığında **elle toplama**, **basılı tutma (`PickupChanneling`)**, **kanca (`Hook`)** ve **toplama ağı (`ItemCollector`)** yollarının tamamında **%100 Saf ADD (Üstüne Ekleme)** mantığıyla çalışır:

### 1. Saf ADD Garantisi ("Set" Değil, Her Zaman Vanilla + Ek Bonus)
- `BarrelLootContext` gözlem katmanı, vanilla `Pickup.AddItemToInventory` ve `PickupChanneling.RemoveYield` akışına **hiç müdahale etmez**; oyunun kendi vereceği ganimet (örneğin `5 Plank, 2 Plastic`) eksiksiz envantere girer.
- Modun hesapladığı tüm olasılıklı ek eşyalar, kademe farkları (`+(Multiplier - 1) × Vanilla`) ve Lore yadigârları **vanilla ganimetin ÜSTÜNE (`+`)** eklenir. Örneğin varilden normalde `5` kalas çıkacaksa ve moddan `+5` kalas bonusu gelirse envantere **`10` kalas** girer (ve `RaftQoL` bildirim birleştiricisiyle ekranda tek seferde **`+10`** olarak görünür).

### 2. Her Varilde 4 Katmanlı Bağımsız Olasılık Motoru + Soft Pity
Sadece nadir patlamalar değil, her varil açılışında aktif teknoloji evresine ve oyuncunun 15'li ustalık bereketine göre bağımsız olasılık zarları atılır:

| Katman | Varsayılan Şans | Miktar | Örnek İçerik (Evreye Göre Ölçeklenir) |
| :--- | :---: | :---: | :--- |
| **Temel Yapı Takviyesi** | `%42.0` | `+1..3` | `Plank`, `Plastic`, `Thatch`, `Rope`, `Nail`, `Stone`, `Clay`, `Sand` |
| **Zanaat & Ara Bileşen** | `%22.0` | `+1..2` | `Scrap`, `VineGoo`, `Glass`, `Bolt`, `Hinge`, `Brick_Dry`, `MetalOre`, `CopperOre`, `CircuitBoard`, `Wool`, `HoneyComb`, `ExplosivePowder`, `TitaniumOre` |
| **Taze Erzak & Mutfak** | `%16.0` | `+1..2` | `Coconut`, `Mango`, `Pineapple`, `Watermelon`, `Cooked_Potato`, `Cooked_Mackerel`, `Cooked_Salmon`, `Jar_Honey`, `HealingSalve`, `Claybowl_VegetableSoup`, `Claybowl_HeartyStew`, `ClayPlate_BBQ` |
| **Nadir Okyanus Yadigârı** | `%5.0` | `+1` | `FishingBait_Simple/Advanced/Expert`, `HealingSalve/Good`, `SharkBait`, `MetalIngot`, `CopperIngot`, `Battery/Advanced`, `BioFuel`, `TitaniumIngot`, `TradeToken`, `Cassette_*` |

Ayrıca büyük **Konvoy İkramiye Kademeleri** (`%5.0` Bereketli Akıntı `+5x`, `%3.0` Konvoy Zulası `+7x`, `%1.0` Efsanevi Tufan Kasası `+10x`) hem `MinBarrelsBetweenTriggers = 3` ardışık patlama korumasına hem de `SoftPityThreshold = 16` şanssızlık korumasına sahiptir (16 boş varilden sonra her varilde kademe şansı `+%2.5` artar).

### 3. 15 Detaylı Seviye (`Evre 0..4` × `Derece I..III`) ve Komutsuz Rehber UI
- Varil (`+1 XP`), yüzen kasa (`+2 XP`) ve ada kasası (`+3 XP`) topladıkça **Kurtarma XP** kazanılır; her seviye `+%1.5` göreceli bereket bonusu sağlar (`Sv.15`'te `+%21`).
- **Oyun İçi Kutu (`□`) Karakter Sorununa Kesin Çözüm (`AsciiTurkish`):** Raft'ın oyun içi fontlarının desteklemediği Türkçe harfler (`ğ, ü, ş, ı, İ, ö, ç`) tüm oyun içi UI ve sohbet mesajlarında temiz İngilizce/ASCII alfabesiyle (`g, u, s, i, I, o, c`) çizilir.
- **Sade Sabit Global + Kişisel HUD Rozeti (Sağ Üst, `F8` ile aç/kapa):**
  - Ortak Sal satırı: Aktif Evre, açılan Konvoy Lore sayısı (`X/15`) ve saldırı anında geçici savunma durumu.
  - Kişisel satır: Aktif Seviye (`Sv.1..15`), unvan, XP hedefi ve bereket yüzdesi.
- **Envanter (`Tab`) Rehber & Konvoy Günlüğü Kartı:** Envanter tek başına açıldığında (sandık/araştırma masası açık değilken) bir sonraki evre için hangi araştırma/tarif/hikâye adasının gerektiğini **komut yazmadan** gösterir ve açılan Lore bölümlerini `<` / `>` butonlarıyla okutur.

### 4. 15 Bölümlük "Ufuk Konvoyu" Lore Hikâyesi & Sıfır Sohbet Spam'i
- Sıradan varillerde ve normal olasılıklı eşyalarda sohbet penceresi **asla kirletilmez** (`ChatNotificationLevel = MajorOnly`).
- Seviye ve evre ilerledikçe varillerden sırayla **15 mühürlü Ufuk Konvoyu seyir kaydı (`UFUK-01` .. `UFUK-15`)** ve o hikâyeye özel yadigâr ödül paketleri çıkar.
- Yeni Evre açılışı, yeni Lore kaydı keşfi ve Tier 3 Efsanevi Tufan Kasası `GlobalSyncProtocol` (`Message_IngameChat`) üzerinden odadaki **tüm co-op oyuncularına (Global)** duyurulur ve senkronize edilir.
- Dünya bazlı ilerleme (`WorldProgressStore`) vanilla `.rgd` kayıt dosyalarına hiç dokunmadan `RaftSimplified_ConvoyProgress.tsv` yan dosyasında güvenle saklanır.

## Sohbet Komutları (İsteğe Bağlı)
- `/barrelstats` — Kişisel seviye, XP, bereket, Lore ilerlemesi ve oturum sayaçlarını gösterir.
- `/barrelstats lore` — Son açılan Ufuk Konvoyu hikâye kaydını ve sıradaki hedefi gösterir.
- `/barrelstats test` — Envanteri etkilemeden 1000 varillik bellek içi olasılık simülasyonu çalıştırır.
- `/barrelstats reset` — Aktif dünya için varil/XP/Lore ilerlemesini sıfırlar.
