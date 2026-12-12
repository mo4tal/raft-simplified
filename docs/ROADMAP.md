# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.0.1` Koleksiyonu — 7 Mod)

### 1. Tam Türkçe Dil Desteği & Dinamik SDF Font Motoru — `TurkishLocalization` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `40` C# xUnit testi + Python `I2.Loc` ikili sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.1`):**
  - **1.179 Gerçek `I2Languages` Terimi:** `Raft_Data/resources.assets` içinden çıkarılan tüm menü, ayar, kontrol, grafik, ses, HUD etkileşim (`Game/*`), üretim, radar, batarya, görev eşyası, `305` eşya (`Item/*`), `238` yapı bloğu (`Block/*`) ve `87` Not Defteri hikâye sayfası (`Story/*`) `%100` `@` ayracı ve `{[ItemX]}` yer tutucu eşliğiyle Türkçeleştirildi.
  - **Yerleşik Dil Seçici & `Insert` Kısayolu:** `LanguageSourceData` içine doğal `Türkçe` (`tr`) dilini ekler; oyun içinde `Insert` tuşuyla anlık dil geçişi ve `.tsv`/`.json` kullanıcı geçersiz kılma desteği sunar.
  - **Başlangıç Özyineleme (`StackOverflowException`) Koruması (`v1.0.1`):** `LocalizationManager.mCurrentLanguage` ham alanı `AccessTools.FieldRefAccess` ile doğrudan O(1) okunarak `InitializeIfNeeded() → UpdateSources()` sırasındaki yeniden girişli sonsuz döngü kesin olarak önlenir; sahne öncesi `Awake` güvenli `LocalizeEvent` yayını ve çok katmanlı yeniden-giriş kilitleri içerir.
  - **Sıfır Global `CultureInfo` Mutasyonu & Kök Korumalı Başlık Dönüşümü:** İşletim sistemi veya oyun iş parçacığı kültürü (`CultureInfo.CurrentCulture`) hiçbir ortamda değiştirilmez (`LocalizationManager.EnableChangingCultureInfo` engellenir); `i → İ` ve `ı → I` dönüşümü yalnızca aktif `Localize` kök nesnesi eşleştiğinde kullanıcıya çizilen başlıklara uygulanır.
  - **Dinamik SDF Font Motoru & Orijinal Font Geri Yükleme:** `RaftTurkishFallback_DynamicSDF` üzerinden hem Windows hem Linux/Proton'da `□` kutu karakteri oluşmasını engeller; klasik `UI.Text` font yükseltmelerini yalnızca Türkçe aktifken uygular ve başka dile geçildiğinde orijinal fontları (`ChineseRocks`, `calibrib` vb.) geri yükler.

### 2. Saf ADD Varil Ganimeti, 15 Seviye Rehberi & Keskin SDF Arayüz — `BarrelLootBoost` (`v3.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `81` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.0.1`):**
  - **%100 Saf ADD Mimarisi:** Vanilla ganimet (`yieldHandler` + `RandomDropper` + `specificPickups`) asla ezilmez; 4 katmanlı olasılıklı eşyalar (`%42 / %22 / %16 / %5`), Soft Pity korumalı Konvoy ikramiyeleri (`+5x / +7x / +10x`) ve Lore ödülleri vanilla miktarın **üstüne (`+`)** eklenir.
  - **SDF `TextMeshProUGUI` Arayüz Yeniden Tasarımı (`v3.0.0`):** Küçük puntoda bulanıklaşan ALL-CAPS `ChineseRocks` bitmap fontu, etiketi atanmamış boş sayfa düğmeleri ve `VerticalWrapMode.Truncate` satır kesilmeleri tamamen giderildi; 9-dilimli prosedürel ahşap/parşömen dokular, görünür `‹` / `X / 15` / `›` sayfalama kümesi ve `0 B/frame` kirli-durum kontrolü eklendi.
  - **Doğal Türkçe "Ufuk Konvoyu" Seyir Defteri & ASCII Ağ Eşliği:** 15 seviye unvanı ve `UFUK-01..15` hikâye kayıtları doğal Türkçe'ye geçirildi; `[RSG|1|...]` ağ paketleri geriye dönük uyumlu saf ASCII tel formatını korur.

### 3. RPG × Vanilla Ekran Uzayı Yaratık Can Barı — `MobHealthBar` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `60` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.1`):**
  - **`Screen-Space Overlay` Keskinlik & RPG Gecikmeli Hasar İzi:** Dünya uzayı bulanıklığı olmadan yarım-piksel hizalı can barları, `~0.22 sn` tutunan `DamageChipState` ikincil barı, Boss/Alfa altın çerçevesi ve tam canlı evcil hayvan gizleme.
  - **Host/Client Tam Uyum & `0 B/frame`:** `AI_NetworkBehaviour` (`0..47` tür kataloğu), bağımsız `Seagull` sınıfı ve `Network_Entity.Damage` kancalarıyla sıfır `FindObjectsOfType` maliyeti; dünya yüklenirken (`!Raft_Network.WorldHasBeenRecieved`) kayıt listesini koruyan yaşam döngüsü düzeltmesi (`F6` kısayolu).

### 4. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `93` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.1`):**
  - **Sıfır `.rgd` Mutasyonu & Co-op Desteği:** `Landmark.landmarkItems` veya collider `tag`/`layer` değerlerine dokunmadan `Axe.OnAxeHit`, `Machete.OnMeleeHit`, `Shovel.DigDown` ve su altı `Hook.HandleGathering` üzerinden hem Host hem Client oyuncularda çalışır; isteğe bağlı `[RSH|1|BREAK|...]` protokolüyle kırılan nesneleri eşler.
  - **Çok Katmanlı Koruma Matrisi (`HarvestSafetyClassifier`):** Oyuncu salı, tüm blok/makineler, oyuncular/yaratıklar/araçlar, ada ana zemini (`Terrain`) ve 38+ hikâye/görev/bulmaca bileşen ailesi kesin korumalıdır (`F9` güvenlik tuşu).

### 5. Üst HUD Pusulası & Dinamik Hedef İşaretleyicileri — `PlayerCompass` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `30` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.1`):**
  - **`0 B/frame` SDF Pusula Şeridi:** Türkçe (`K, KD, D, GD, G, GB, B, KB`) ve İngilizce yönler, önceden önbellekli `"0".."359"` derece ve mesafe tabloları, `72` sabit kadran + `16` hedef widget havuzu (`F7` kısayolu).
  - **Akıllı Hedefler:** Co-op oyuncu mesafeleri, çift eşikli histerezisli (`20 m` aç / `16 m` kapat) **Sal** işaretleyicisi, elektrikli **Alıcı (`Reciever`)** radar hedefi, `WorldShiftManager.ResetToCenter` telafili kişisel hızlı işaret ve çakışma önleyici etiket çözücü.

### 6. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `17` C# xUnit testi (Monte-Carlo + 200 envanter fuzz testi dahil) + Python ikili sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - Sabit tamponlu sıfır tahsisli `+N` eşya bildirimi birleştirici, `.rgd` kirletmeyen kesirli biriktiricili `2.0x` zırhlı zemin dayanıklılığı + Türkçe Unicode uyumlu global savunma uyarısı ve `List.Sort` tabanlı sıfır kayıplı oyuncu envanteri **Sırala (`Sort`)** butonu.

### 7. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.1`):**
  - İstiflenebilir (`StackSize > 1`) eşyalar için güvenli `2.5x` artış (`20 → 50`, tavan `250`), alet/ekipman/plan koruması, boş yuvalarda C++ `Object.op_Equality` atlayan hızlı slot senkronizasyonu ve Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help` komutları.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Hava Durumu ve Rüzgâr Yönü Göstergesi (`WindStreamerHud`):** Yelken (`Sail`) açısına göre rüzgâr sapmasını pusula şeridiyle bütünleştiren opsiyonel denizcilik göstergesi.
