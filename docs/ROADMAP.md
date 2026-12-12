# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.6.0` Koleksiyonu — 9 Mod)

### 1. Tam Türkçe Dil Desteği & 0-Alloc SDF Font Motoru — `TurkishLocalization` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `217` C# xUnit testi + Python/I2Languages sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - **Özlü Çeviri & Tek "Sen" Üslubu:** %100 `I2Languages` kapsamı (`1.838/1.838` aktif terim + `660/660` sesli not altyazısı) korunarak **602 girdide `-6.243` karakter / `-748` kelime** kısaltma yapıldı; `Item/Paddle` (`Sal küreği`) ≠ `Item/Shovel` (`Kürek`) çakışması giderildi; 38 taslak ve 23 tarif %100 birebir kilitlendi; `Crafting/Navigation` → `Seyir` ve `Item/SeaChart_Parchment` → `Deniz Haritası` olarak hizalandı.
  - **Windows/Linux Sıcak Yol Optimizasyonları:** `I2IntegrationManager` `mCurrentLanguage` okumasına `ReferenceEquals` önbelleği, `TurkishTextCasing` içine 0 B hızlı dönüş korumaları (`NeedsUpper/Lower/UpperFirst/TitleTransform`) ve `FontFallbackManager` içine `O(1)` `SwappedLegacyTextsById` atlama + sınırlı `PreservedCounterTextIds` önbelleği eklendi.

### 2. Co-op Ekip Baş Üstü Durum Barları — `CrewStatusHud` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `73` C# xUnit testi + Python ikili/protokol testleriyle doğrulandı ([mods/CrewStatusHud](../mods/CrewStatusHud/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - `IsSeaChartModalOpen` reflection boxing çağrısı `Delegate.CreateDelegate` (`0 B/kare`) ile değiştirildi; boş oyuncu yedek etiketi `Oyuncu` ile birleştirildi. Sıfır sahte `BAYGIN` onarımı, `%30` kompakt barlar (`110×9` / `53×7`), `%10` ortalı isim (`12.8pt`), mesafe ölçeği (`22m` bar kaybolması) ve sakin odak opaklığı (`~0.42` / `0.72`) korunur.

### 3. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Vanilla Arayüz — `BarrelLootBoost` (`v3.1.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `94` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.4`):**
  - İngilizce `(Smelter)`/`(Receiver)`/`(Recycler)` kalıntıları temizlenerek `TurkishLocalization v1.2.0` istasyon adlarıyla ve `Evre 2: Seyir ve Bakır` başlığıyla hizalandı; `[RSG|1|ATTACK|...]` saldırı bildirimleri `RaftQoL` ile birebir (`SAL SAVUNMASI` / `[Sal Savunması]`) eşitlendi; kısaltılmış XP çubuğu, birleşik `Sal`/`Ustalık`/`Konvoy` etiketleri ve paylaşılan SDF ön ısıtması eklendi.

### 4. Kompakt Vanilla Ahşap × Terakota Yaratık Can Barı — `MobHealthBar` (`v1.1.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `62` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.4`):**
  - `CreatureCatalog` yaratık adları `TurkishLocalization v1.2.0` ile birebir eşitlendi (`Çığlıkçı`, `Beyaz Çığlıkçı`, `Balon Balığı`, `Deney Sıçanı`); paylaşılan `RaftTurkishFallback_DynamicSDF` + vanilla ahşap/terakota stil ve `0 B/frame` takip (`F6`) korunur.

### 5. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `95` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - `Çevre Hasadı: Kapalı` ve tek kelimelik kategori etiketleriyle HUD sadeleştirildi, paylaşılan SDF ön ısıtması eklendi; sınırlı `Landmark` taraması, Layer `15/27` (`Tree`/`Debris`), `Shovel.ChannelItem` ve `0 B/frame` takip korunur.

### 6. Üst HUD Pusulası & Harita Pinleri — `PlayerCompass` (`v1.1.5`) _(Uygulandı)_
- **Durum:** Uygulandı; `40` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.5`):**
  - 15/15 radar ve konum etiketi `SeaChart v1.3.1` ile %100 eşitlendi (`Enkaz Sal`, `Sahipsiz Tekne`, `Balboa Adası`, `Karavan Kasabası`, `Varuna Noktası`, `Radar Sinyali`/`Radar Hedefi`); boş oyuncu yedeği `Oyuncu` olarak hizalandı.

### 7. Yarı-3D Dinamik Minimap, 3D Su Yüzeyi & Deniz Haritası — `SeaChart` (`v1.3.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `38` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.1`):**
  - Eşya ve pencere başlığı `Deniz Haritası`, üretim sekmesi `Seyir` (`Crafting/Navigation`), 15/15 konum adı `PlayerCompass` ile %100 eşitlendi; `[M]` yan panelinde taşmayan 99 px katman anahtarları (`Yarı-3D`, `Su`, `Detay`, `Izgara`, `Akıntı`, `Bilgi`), Türkçe ipuçları, sabit 70 px `Pusula ✓`/`Pusula —` düğmesi ve genişletilmiş SDF ön ısıtması eklendi. `WorldGuid` co-op kalıcılığı, 3D su yüzeyi ve `%100` senkron hız korunur.

### 8. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.3.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `21` C# xUnit testi (`InventoryHeaderLayoutMathTests` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.3`):**
  - `[RSG|1|ATTACK|...]` zırhlı temel saldırı uyarıları `BarrelLootBoost v3.1.4` ile %100 birleştirildi (`SAL SAVUNMASI` / `[Sal Savunması]`), `AsciiText` tam sembol eşlemesi eklendi; raycaster'lı `Inventory_Player` Sırala (`[↓≡]`) butonu ve `+N` birleştirme korunur.

### 9. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.6`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.6`):**
  - Türkçe `yığın` / `Eldeki: Yok` terminolojisi, yerelleştirilmiş `DisplayName` önceliği ve `StackSizeEngine` tam sembol eşlemesi eklendi; `CachedEnabled`/`CachedLogModifiedSummary` ve `ClearCacheOnQuit` korunur.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
