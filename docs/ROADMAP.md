# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.1.1` Koleksiyonu — 8 Mod)

### 1. Tam Türkçe Dil Desteği & Dinamik SDF Font Motoru — `TurkishLocalization` (`v1.0.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `40` C# xUnit testi + Python `I2.Loc` / `ItemManager` özyineleme önleme sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.3`):**
  - **`I2Languages` Tam Çevirisi (`SeaChart` Dâhil):** `Raft_Data/resources.assets` içinden çıkarılan tüm menü, ayar, kontrol, grafik, ses, HUD etkileşim (`Game/*`), üretim, radar, batarya, görev eşyası, `305` eşya (`Item/*`), `238` yapı bloğu (`Block/*`), `87` Not Defteri hikâye sayfası (`Story/*`) ve `Item/SeaChart_Parchment` terimi `%100` `@` ayracı ve `{[ItemX]}` yer tutucu eşliğiyle Türkçeleştirildi.
  - **Yerleşik Dil Seçici & `Insert` Kısayolu:** `LanguageSourceData` içine doğal `Türkçe` (`tr`) dilini ekler; oyun içinde `Insert` tuşuyla anlık dil geçişi ve `.tsv`/`.json` kullanıcı geçersiz kılma desteği sunar.
  - **Başlangıç Özyineleme (`StackOverflowException`) Koruması:** `LocalizationManager.mCurrentLanguage` ham alanı `AccessTools.FieldRefAccess` ile doğrudan O(1) okunarak `InitializeIfNeeded() → UpdateSources()` sırasındaki yeniden girişli sonsuz döngü kesin olarak önlenir; sahne öncesi `Awake` güvenli `LocalizeEvent` yayını ve çok katmanlı yeniden-giriş kilitleri içerir.
  - **Sıfır Global `CultureInfo` Mutasyonu & Dinamik SDF Font Motoru:** `CultureInfo.CurrentCulture` hiçbir ortamda değiştirilmez; `RaftTurkishFallback_DynamicSDF` üzerinden Windows ve Linux/Proton'da `□` oluşumu önlenir.

### 2. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Keskin SDF Arayüz — `BarrelLootBoost` (`v3.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `84` C# xUnit testi (`ToastNotificationQueueTests` dâhil) + Python ikili sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.0`):**
  - **Sağ Üst Geçici Bildirim Kartları (Toast UI) & Bildirim Köprüsü:** Otomatik Konvoy kayıtları, ustalık seviyeleri, evre açılışları ve ikramiyeler sohbet penceresini doldurup metinleri kesmek yerine sağ üstteki 3 yuvalı ahşap/parşömen Toast yığınında net biçimde gösterilir (`MirrorAutomaticEventsToChat = false`). `EnqueueExternalToast` köprüsü sayesinde `RaftQoL` ve `SeaChart` bildirimleri de aynı estetikle sunulur.
  - **%100 Saf ADD Mimarisi & Atomik Kayıt Güvenliği:** Vanilla ganimet (`yieldHandler` + `RandomDropper` + `specificPickups`) üstüne 4 katmanlı olasılıklı eşyalar, Soft Pity korumalı Konvoy ikramiyeleri ve `File.Replace` + `.bak` destekli `.tsv` kaydı uygulanır.
  - **Keskin SDF Arayüz & Önbellekli Sıcak Yol:** `Tab` (`416×306`) ve `F8` rozeti dinamik SDF `TextMeshProUGUI`, 6 antialias prosedürel kategori ikonu, tek geçişli SDF `Underlay` ve `_renderedHotkeyLabel` önbelleğiyle `0 B/frame` çalışır.

### 3. Kompakt/Saydam RPG × Vanilla Yaratık Can Barı — `MobHealthBar` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `61` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - **Kompakt & Saydam Görünüm (`BarOpacity = 0.78`):** Standart (`128×10`) ve Boss/Alfa (`188×13`) bar boyutları küçültüldü, çerçeve/gölge/dolgu opaklıkları yumuşatıldı ve `NearScale = 0.96` / `FarScale = 0.68` ile oyun alanı ferahlatıldı.
  - **Tek Geçişli SDF `Underlay` & Önbellekli Ayarlar:** 72 ek gölge `TMP` nesnesi kaldırılarak tek geçişli SDF `Underlay` materyaline geçildi; `CachedMobHudSettings`, `LastRawPetTag` ve kirli-durum kontrolleriyle kare maliyeti en aza indirildi (`F6` kısayolu).

### 4. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.0.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `93` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.2`):**
  - **Sıfır `.rgd` Mutasyonu, Co-op Eşleme & Önbellekli Okuma:** `Axe`, `Machete`, `Shovel` ve `Hook` üzerinden hem Host hem Client'ta çalışır; `[RSH|1|BREAK|...]` protokolüyle eşlenir, `CachedEnabled`/`CachedHarvestRange` ve `UniqueIndex` önbelleğiyle sıfır tahsisli HUD akışı sunar (`F9` güvenlik tuşu).

### 5. Üst HUD Pusulası & Harita Pinleri — `PlayerCompass` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `31` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - **Dar Ekran Koruması & `SeaChart` Pin Köprüsü:** `ResolveSafeCompassWidth` ile dar en-boy oranlarında HUD çakışması engellenir; `CompassExternalMarkerApi` ve 24 yuvalı havuz ile `SeaChart` üzerinden eklenen özel renkli/ikonlu pinler pusula şeridinde (`PinFlag`, `PinAnchor`, `PinWarning`, `PinStar`) ve `WorldShiftManager` kaydırmasında senkronize izlenir (`F7` kısayolu).

### 6. Yarı-3D HUD Minimap & Parşömen Deniz Haritası — `SeaChart` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `14` C# xUnit testi (`SeaChart.Tests` — 500 noktalı projeksiyon/iz fuzz testi dâhil) + Python ikili/özyineleme sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.1`):**
  - **Özyinelemesiz `ItemManager` Kaydı (`v1.0.1` Başlangıç Düzeltmesi):** `ItemManager.GetAllItems()` her çağrıda `LoadAllItems()` tetiklediği için `LoadAllItemsPostfix` içinden `allAvailableItems` alanı doğrudan okunup `_isRegisteringItems` kilidiyle korunarak `StackOverflowException` başlangıç donması kökten giderildi; `PreloadAllItems` ve `LearnItemNetworked` desteği eklendi.
  - **Doğal İlerleme Kapısı (Araştırma Masası & Navigasyon Üretimi):** Oyunun en başında değil, Bakır ve Asma Yapışkanı evresinde `2x VineGoo + 1x CopperIngot + 2x Feather + 4x Rope` malzemeleriyle Araştırma Masası'ndan açılıp `Tab → Navigasyon` sekmesinden envanter yuvası işgal etmeden üretilir (`[RSM|1|...]`).
  - **Yarı-3D HUD Minimap (`F10`):** `camera.enabled = false` disipliniyle `15 Hz` aralıklı manuel `Render()` yapan `Semi3DReliefRenderer`, dönen K/D/G/B halkası, rüzgâr oku, co-op arkadaşlar, aktif alıcı sinyalleri ve kenar-kıstırmalı pinler.
  - **Tam Ekran Etkileşimli Parşömen Harita (`M` / `Esc`):** `128×128` kayan pencereli bit-paketlenmiş keşif sisi (`FogOfWarGrid`), `256` adımlı sal seyir izi, olay-tabanlı 2.5D sal kat planı, keşfedilmiş adalar, yakınlaştır/kaydır (`40m..3500m`), Stratejik ↔ Yarı-3D Canlı İzometrik görünüm, 12 özel renkli/ikonlu pin ve atomik `.chart` yan kaydı (`0.18s` `DelayedShift` korumalı `double` koordinatlar).

### 7. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `17` C# xUnit testi (200 envanter fuzz testi dahil) + Python ikili sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - `+N` bildirim birleştirme, `2.0x` zırhlı temel dayanıklılığı, sağ üst Toast UI savunma uyarısı (`BarrelLootBoost` köprüsü, `MirrorAttackAlertsToChat = false`), önbellekli `SortRuntimeOptions`, `!KeybindInterface.AssigningKey` tuş koruması, paketli `Noto` font önceliği ve ekipman korumalı **Sırala** butonu.

### 8. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.2`):**
  - İstiflenebilir eşyalar için güvenli `2.5x` artış (`20 → 50`, tavan `250`), alet/ekipman/plan koruması, hızlı slot senkronizasyonu ve Türkçe Unicode uyumlu `/stackstats` komutları.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
