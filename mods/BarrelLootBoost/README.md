# BarrelLootBoost (`v3.0.1`)

**GUID:** `com.mo4tal.raft.barrel-loot-boost`  
**Sürüm:** `3.0.1`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX + TextMeshPro SDF)

## Öne Çıkan Özellikler (`v3.0.1`)

Denizdeki tüm yüzen variller (`Pickup_Floating_Barrel`), yüzen kasalar (`Pickup_Floating_Box`) ve ada/kule/sal kasaları (`LandmarkCrate*`) toplandığında **elle toplama**, **basılı tutma (`PickupChanneling`)**, **kanca (`Hook`)** ve **toplama ağı (`ItemCollector`)** yollarının tamamında **%100 Saf ADD (Üstüne Ekleme)** mantığıyla çalışır.

### 1. Saf ADD Garantisi ("Set" Değil, Her Zaman Vanilla + Ek Bonus)
- `BarrelLootContext` gözlem katmanı, vanilla `Pickup.AddItemToInventory` ve `PickupChanneling.RemoveYield` akışına **hiç müdahale etmez**; oyunun kendi vereceği ganimet eksiksiz envantere girer.
- Modun hesapladığı tüm olasılıklı ek eşyalar, kademe farkları (`+(Multiplier - 1) × Vanilla`) ve Konvoy yadigârları **vanilla ganimetin ÜSTÜNE (`+`)** eklenir.

### 2. Her Varilde 4 Katmanlı Bağımsız Olasılık Motoru + Soft Pity
| Katman | Varsayılan Şans | Miktar | Örnek İçerik (Evreye Göre Ölçeklenir) |
| :--- | :---: | :---: | :--- |
| **Temel Yapı Takviyesi** | `%42.0` | `+1..3` | `Plank`, `Plastic`, `Thatch`, `Rope`, `Nail`, `Stone`, `Clay`, `Sand` |
| **Zanaat & Ara Bileşen** | `%22.0` | `+1..2` | `Scrap`, `VineGoo`, `Glass`, `Bolt`, `Hinge`, `Brick_Dry`, `MetalOre`, `CopperOre`, `CircuitBoard`, `Wool`, `HoneyComb`, `ExplosivePowder`, `TitaniumOre` |
| **Taze Erzak & Mutfak** | `%16.0` | `+1..2` | `Coconut`, `Mango`, `Pineapple`, `Watermelon`, `Cooked_Potato`, `Cooked_Mackerel`, `Cooked_Salmon`, `Jar_Honey`, `HealingSalve`, `Claybowl_VegetableSoup`, `Claybowl_HeartyStew`, `ClayPlate_BBQ` |
| **Nadir Okyanus Yadigârı** | `%5.0` | `+1` | `FishingBait_Simple/Advanced/Expert`, `HealingSalve/Good`, `SharkBait`, `MetalIngot`, `CopperIngot`, `Battery/Advanced`, `BioFuel`, `TitaniumIngot`, `TradeToken`, `Cassette_*` |

Ayrıca büyük **Konvoy İkramiye Kademeleri** (`%5.0` Bereketli Akıntı `+5x`, `%3.0` Konvoy Zulası `+7x`, `%1.0` Efsanevi Tufan Kasası `+10x`) hem `MinBarrelsBetweenTriggers = 3` ardışık patlama korumasına hem de `SoftPityThreshold = 16` şanssızlık korumasına sahiptir.

### 3. `v3.0.0` Keskin SDF Tipografi ve Yenilenen Vanilya Arayüz (`0 B/kare` Tahsisat)
- **Jilet Gibi Keskin SDF Türkçe Tipografi (`BarrelUiStyle` + `TextMeshProUGUI`):**
  - Eski ALL-CAPS `ChineseRocks` bitmap başlık fontu ve küçük puntoda harfleri birbirine karıştıran `Outline` efekti tamamen kaldırıldı.
  - Tüm çözünürlüklerde (`800p` Steam Deck, `1080p`, `1440p`, `4K`) dinamik SDF `TMP_FontAsset` üzerinden tam Türkçe Unicode (`ç, ğ, ı, İ, ö, ş, ü`) ve doğal cümle düzeniyle çizilir.
- **9-Dilimli (Nine-Slice) Ahşap/Parşömen Tasarım ve Çakışmasız Yerleşim:**
  - Sağ üstteki `F8` HUD rozeti yarı saydam sıcak ahşap kapsül formundadır; üst ortadaki pusula veya oyun görüşüyle çakışmaz.
  - Envanter (`Tab`) açıldığında görünen **Sal İlerlemesi ve Ufuk Konvoyu** kartı (`416×306`), oyuncu envanter ızgarası ve `RaftQoL` Sırala (`Sort`) butonuyla asla üst üste binmez; kelime sarma ve otomatik ölçekleme sayesinde hiçbir satır kesilmez.
  - **Konvoy Seyir Defteri** alt kartında görünür `‹` / `›` gezinme düğmeleri ve `X / 15` sayfa göstergesi yer alır.
- **Sıfır Kare-Başı Tahsisat (`0 B/frame`):** Durum değerleri değişmedikçe `Update` döngüsünde tek bir string bile üretilmez; `WorldGuid` ve `Inventory_ResearchTable` sorguları önbelleklidir.

### 4. 15 Bölümlük Doğal Türkçe "Ufuk Konvoyu" Seyir Defteri & Çok Oyunculu Senkron
- 15 mühürlü Ufuk Konvoyu seyir kaydı (`UFUK-01` .. `UFUK-15`), seviye unvanları ve rehber metinleri doğal, akıcı **Türkçe** olarak sunulur.
- `GlobalSyncProtocol` ağ paketleri (`[RSG|1|...]`) geriye dönük uyumlu saf ASCII tel formatını korur; sohbet duyuruları `TurkishLocalization` yüklüyse doğal Türkçe, devre dışıysa ve statik font algılanırsa otomatik temiz ASCII yedeğiyle yazılır.

## Sohbet Komutları (İsteğe Bağlı)
- `/barrelstats` — Kişisel seviye, XP, bereket, seyir defteri ilerlemesi ve oturum sayaçlarını gösterir.
- `/barrelstats lore` — Son açılan Ufuk Konvoyu seyir kaydını ve sıradaki hedefi gösterir.
- `/barrelstats test` — Envanteri etkilemeden 1000 varillik bellek içi olasılık simülasyonu çalıştırır.
- `/barrelstats reset` — Aktif dünya için varil/XP/seyir kaydı ilerlemesini sıfırlar.
