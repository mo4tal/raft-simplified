# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.9.0` Koleksiyonu — 9 Mod)

### 1. Tam Türkçe Dil Desteği & 0-Alloc SDF Font Motoru — `TurkishLocalization` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `217` C# xUnit testi + Python/I2Languages sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - **Özlü Çeviri & Tek "Sen" Üslubu:** %100 `I2Languages` kapsamı (`1.838/1.838` aktif terim + `660/660` sesli not altyazısı) korunarak **602 girdide `-6.243` karakter / `-748` kelime** kısaltma yapıldı; `Item/Paddle` (`Sal küreği`) ≠ `Item/Shovel` (`Kürek`) çakışması giderildi; 38 taslak ve 23 tarif %100 birebir kilitlendi; `Crafting/Navigation` → `Seyir` ve `Item/SeaChart_Parchment` → `Deniz Haritası` olarak hizalandı.
  - **Windows/Linux Sıcak Yol Optimizasyonları:** `I2IntegrationManager` `mCurrentLanguage` okumasına `ReferenceEquals` önbelleği, `TurkishTextCasing` içine 0 B hızlı dönüş korumaları (`NeedsUpper/Lower/UpperFirst/TitleTransform`) ve `FontFallbackManager` içine `O(1)` `SwappedLegacyTextsById` atlama + sınırlı `PreservedCounterTextIds` önbelleği eklendi.

### 2. Co-op Ekip Baş Üstü 3B Perspektif Dinamik Sağlık & Durum Barları — `CrewStatusHud` (`v1.3.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `83` C# xUnit testi (`CrewPerspectiveAndDetailLodTests` dâhil) + Python ikili/protokol testleriyle doğrulandı ([mods/CrewStatusHud](../mods/CrewStatusHud/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.0`):**
  - Gerçek 3B blok benzeri hiperbolik perspektif ölçekleme (`CrewScaleCurveMode.Perspective3D`, varsayılan) ve canlı `cam.fieldOfView` telafisi (ref `60°`, `[0.55..1.45]`) ile eski `3.5 m` yakın donma sınırı kaldırıldı (`1.72x @ 1.2m → 1.38x @ 2.5m → 0.36x` uzak).
  - Önceden ayrılmış `%25/%50/%75` kılavuz çentikleri (`CrewDetailLod` geçişli), yakın menzilde veya nişan alırken açılan `85 / 100` (`85+15`) + mesafe (`2.5 m`) mikro okuması (`CrewNumericReadoutFormatter`, `0 B/frame`) ve hem `CrewOverlapSolver` hem `CrewStatusExternalApi.TryGetActiveScreenBox` için tek kaynaklı `CrewWidgetMetrics.ComputeScaledScreenBox` eklendi. `NameSafeRectHeight = 28f`, kompozit `Can + Bonus Kalkan` izleri ve `CrewVanillaHealthEstimator` korunur.

### 3. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Vanilla Arayüz — `BarrelLootBoost` (`v3.1.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `94` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.4`):**
  - İngilizce `(Smelter)`/`(Receiver)`/`(Recycler)` kalıntıları temizlenerek `TurkishLocalization v1.2.0` istasyon adlarıyla ve `Evre 2: Seyir ve Bakır` başlığıyla hizalandı; `[RSG|1|ATTACK|...]` saldırı bildirimleri `RaftQoL` ile birebir (`SAL SAVUNMASI` / `[Sal Savunması]`) eşitlendi; kısaltılmış XP çubuğu, birleşik `Sal`/`Ustalık`/`Konvoy` etiketleri ve paylaşılan SDF ön ısıtması eklendi.

### 4. 3B Perspektif, `0.1 HP` Hassasiyet & 21-Tür Dinamik Yaratık Can Barı — `MobHealthBar` (`v1.3.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `119` C# xUnit testi (`PerspectiveAndPrecisionV130Tests`, `SpeciesProfileCatalog`, dinamik cetvel ve 3 kademeli LOD dâhil) + Python sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.0`):**
  - Gerçek 3B iğne-deliği hiperbolik perspektif (`MobScaleCurveMode.Perspective3D`, varsayılan), canlı `cam.fieldOfView` telafisi, genişletilmiş temel boyutlar (`184×15 px` standart / `256×19 px` Boss), 21 türün tamamına özel `BodyScaleFactor` (`0.92x..1.10x`) ve 3B yatay+dikey gövde-merkezi çapa yumuşatması (`ResolveSmoothedWorldAnchor`) eklendi.
  - Yeni varsayılan `HpTextFormat.DetailedPrecision` (`0.1 HP` & `%0.1` hassasiyet + ondalıklı hasar/iyileşme izleri), önceden ayrılmış 9 çentikli `MobHpRulerLayout` (`%20` kritik eşik + Boss `%25/%50/%75` fazları) ve 3 kademeli `MobDetailLod` (`ClosePrecision` yakında `3.2 m • ~3 vuruş` taktik satırıyla / `MidTactical` / `FarSilhouette`) tamamen `0 B/frame` çalışır.

### 5. Vanilla Kalitesinde Güvenli Çevre Hasadı — `HarvestEverything` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `139` C# xUnit testi (`HarvestV120FeaturesTests` dâhil) + Python ikili/sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - Çoklu-renderer, çoklu-materyal (`GetSharedMaterials`) ve `Collider.sharedMaterial` taraması, akıllı `ComputePropRoot` alt-nesne seçimi, yeni `Fabric`/`ClayAndCeramic`/`TechScrap` türleri, 150+ anahtar kelime ve sıkı sınırlı Landmark akıllı yedeği (`<= 7.0m`, `<= 36 m³`, `<= 12` renderer) eklendi.
  - Bileşen tabanlı alet tanıma, **Makas (`ResourceCollector_Shear`)**, su üstü yakın **Kanca (`Hook <= 3.35 m`, deniz atışı korumalı)**, **Alet Kademe Ölçeği** (`Basic`/`Standard`/`Titanium`) + kayıpsız çoklu-vuruş biriktirici, 27+ yerelleştirilmiş arketip, 15 çentikli parçalı HUD + kaynak önizleme satırı, vanilla FMOD ses + parçacık, envanter dolunca yere düşürme (`DropItem`) ve varsayılan `SyncPropBreakInMultiplayer = true` ile tam vanilla deneyimi sağlandı.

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
