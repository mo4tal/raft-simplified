# BarrelLootBoost (`v3.1.4`)

**GUID:** `com.mo4tal.raft.barrel-loot-boost`  
**Sürüm:** `3.1.4`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX + TextMeshPro SDF)

## Öne Çıkan Özellikler (`v3.1.4`)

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

### 3. `v3.1.3` Vanilla × `PlayerCompass` Tasarımı, İzole Co-op Rölesi & `0 B/kare` Tahsisat
- **Vanilla Ahşap Kartlar & `PlayerCompass` Tarzı F8 Rozeti:** Sağ üst `F8` rozeti `PlayerCompass` ile uyumlu kenarlıksız yumuşak vinyet formunda olup menüler açıkken (`CanvasHelper.ActiveMenu != None`) otomatik gizlenir. `Tab` ilerleme kartı ve sağ üst Toast kartları vanilla Envanter mat dalga odunu (`#735334`→`#63462A`, `#3E2A17`, `#9E7D54`) tonlarına geçirilmiş, `_xpFillBar` koyu-sprite tint hatası beyaz/şerit dolguyla (`GetWhiteFillSprite()`) giderilmiştir.
- **`Bind` Sonrası Olaylar & 3+ Oyuncu Rölesi:** `SettingChanged`/`ConfigReloaded` olayları tüm `Config.Bind` çağrıları tamamlandıktan sonra bağlanır ve `DetachEvents()` ile temizlenir; `Message_IngameChat` + Host `RPCExclude` rölesiyle 3+ oyuncu co-op senkronu sağlanır, uzak `[RSG]` lore eşlemesi yerel `SalvageXp`'yi ezmez ve `WorldProgressStore` UTF-8 ile okur/yazar.
- **Sohbet Kirliliği Olmadan Sağ Üst Geçici Bildirimler (`ToastNotificationQueue` + `BarrelStatusUiController`):**
  - Konvoy (`Lore`), Ustalık (`1..15`), Sal (`Evre 1..4`), Efsanevi İkramiye (`10x`) ve Sal Savunması uyarıları artık sol alt sohbet kutusuna (`CreateLocalChatMessage`) kesilerek düşmek yerine **sağ üst köşede** 9-dilimli sıcak ahşap/parşömen bildirim kartları olarak görünür (`MirrorAutomaticEventsToChat = false` varsayılan); `[RSG|1|ATTACK|...]` metin ve renkleri `RaftQoL` ile %100 aynıdır ve istasyon/evre adları `TurkishLocalization` v1.2.0 ile birebir hizalıdır (`Evre 2: Seyir ve Bakır`, `Eritme Fırını`, `Elektrikli Fırın`, `Şarj Cihazı`, `Alıcı`, `Geri Dönüştürücü`, `Biyoyakıt Arıtıcı`).
  - Her kartta kategori vurgu şeridi, yüksek kontrastlı prosedürel ikon, tek satır üst etiket, `%100` net `WordWrap` açıklama ve yumuşak süre çubuğu bulunur; aynı olaylar `CoalesceKey` ile yerinde güncellenir, envanter, `SeaChart` tam ekran haritası ve `Dialogue_UI` altyazıları açıkken örtüşmeyi önlemek için gizlenip süreleri otomatik duraklatılır.
  - `BarrelStatusUiController.EnqueueExternalToast(...)` köprüsü sayesinde diğer modlar (`RaftQoL`, `SeaChart`) da aynı sağ üst bildirim tasarımını kullanır.
- **Jilet Gibi Keskin SDF Türkçe Tipografi (`BarrelUiStyle` + `TextMeshProUGUI`):**
  - Eski ALL-CAPS `ChineseRocks` bitmap başlık fontu ve küçük puntoda harfleri birbirine karıştıran `Outline` efekti tamamen kaldırıldı.
  - Tüm çözünürlüklerde (`800p` Steam Deck, `1080p`, `1440p`, `4K`) dinamik SDF `TMP_FontAsset` üzerinden tam Türkçe Unicode (`ç, ğ, ı, İ, ö, ş, ü`) ve doğal cümle düzeniyle çizilir.
- **9-Dilimli (Nine-Slice) Ahşap/Parşömen Tasarım ve Çakışmasız Yerleşim:**
  - Sağ üstteki `F8` HUD rozeti yarı saydam sıcak ahşap kapsül formundadır; üst ortadaki pusula veya oyun görüşüyle çakışmaz.
  - Envanter (`Tab`) açıldığında görünen **Sal İlerlemesi ve Ufuk Konvoyu** kartı (`BarrelUiLayoutMath`) oyuncu envanteri, sırt çantası genişletmesi, Research/Crafting panelleri ve `RaftQoL` Sırala butonu (`GetWorldCorners`) ile canlı ölçülerek güvenli alana yerleşir; `4:3`, `16:10` Steam Deck (`1280×800`) ve geniş (`21:9` / `32:9`) ekranlarda sıkıştırılıp ölçeklenerek üst üste binmez.
  - Sağ üst `CompactHudBadge` ve `TopRightToastStack` önbellekli yapılandırma (`CachedUiOptions`) ve `OnDestroy` GPU kaynak temizliğiyle `0 B/frame` tahsisatla çalışır.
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
