# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.7.0` Koleksiyonu — 9 Mod)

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

### 7. Varsayılan Stratejik Minimap, Dinamik Yarı-3D Otopilot & Deniz Haritası — `SeaChart` (`v1.4.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi (`Semi3DDynamicDirector` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.4.0`):**
  - Küçük HUD minimap varsayılan olarak **Stratejik (`MinimapDisplayMode.Strategic`)** kiple başlar (128 hücreli deliksiz 2.5D sal silüeti + 24 segmentli havuzlanmış seyir izi, `0` `Camera.Render()` yükü).
  - `[M]` tam ekran Deniz Haritası üst araç çubuğuna (`Minimap: Stratejik / Yarı-3D`) ve sağ yan panele senkron segmentli kip seçici eklendi; seçim anında `.cfg` dosyasına kaydedilir.
  - **`Semi3DDynamicDirector` Dinamik Yarı-3D Otopilotu:** Bakış yönü (yatay/dikey), gidiş/sürüklenme yönü, derinlik/rakım ve 6 bağlama (`RaftDeck`, `OpenSeaSailing`, `SurfaceSwim`, `UnderwaterDive`, `IslandExploration`, `HighAltitude`) göre ileri odak kaydırması, 1:1 piksel kilitli işaretçiler, perspektif FOV konisi, dönüş yatışı, sualtı yüzey opaklık sönümü + dinamik yakın kırpma kesiti, batimetrik/gece ortam ışığı tabanı ve keskin `320×320` RT sunar (`0 B/frame`).

### 8. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.3.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `58` C# xUnit testi (`SortButtonHierarchyPolicy` ve `InventoryHeaderLayoutMath` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.4`):**
  - `Storage_Small` prefab'ından klonlanan `Sort button` yapısındaki `highlight` alt nesnesinin `ButtonSound : IPointerDownHandler` + `targetGraphic.raycastTarget = true` nedeniyle tıklamaları yutması kök nedeninden giderildi: **`SortButtonHierarchyPolicy`** ile kök buton dışındaki tüm alt grafiklerin `raycastTarget = false` yapılması, alt `ButtonSound`/`EventTrigger`/`UiMagnet`/`Selectable` bileşenlerinin temizlenmesi ve sıralama sonrası bayat ipucu (`SetItemDescription(null)`) temizliği eklendi. `[RSG|1|ATTACK|...]` uyumu ve `+N` birleştirme korunur.

### 9. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.6`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.6`):**
  - Türkçe `yığın` / `Eldeki: Yok` terminolojisi, yerelleştirilmiş `DisplayName` önceliği ve `StackSizeEngine` tam sembol eşlemesi eklendi; `CachedEnabled`/`CachedLogModifiedSummary` ve `ClearCacheOnQuit` korunur.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
