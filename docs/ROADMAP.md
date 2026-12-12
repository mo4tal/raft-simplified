# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.5.0` Koleksiyonu — 9 Mod)

### 1. Tam Türkçe Dil Desteği & Dinamik SDF Font Motoru — `TurkishLocalization` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `157` C# xUnit testi + Python/I2Languages sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - **%100 `I2Languages` Kapsamı & `BestFit minSize=12`:** Tüm `Story/*` sesli not ve NPC diyalog altyazıları eklenerek aktif metin terimleri %100 Türkçeleştirildi; yükseltilen `BestFit` başlıklarında (`SelectedRecipeBox.recipeLabel` gibi) `ComputeAdjustedBestFitMinSize` ile minimum punto `12`'ye indirilerek taşma giderildi.
  - **Sıfır OS Font & Temiz Kapanış:** `Font.CreateDynamicFontFromOSFont` yedeği tamamen kaldırıldı; yalnızca gömülü `Noto` fontu kullanılır, çıkışta dinamik TMP ve olay abonelikleri (`DetachEvents`) temizlenir.

### 2. Co-op Ekip Baş Üstü Durum Barları — `CrewStatusHud` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `73` C# xUnit testi + Python ikili/protokol testleriyle doğrulandı ([mods/CrewStatusHud](../mods/CrewStatusHud/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - Uzak `Stats.IsDead` ve yapışkan bayrak kaynaklı sahte `BAYGIN` hatası kökten giderildi (`Player.OnRespawnComplete`, dinamik `SteamId` bağlama, doğrudan `Message_IngameChat` + sınırlı `[RSC|1|REQ]` el sıkışması). Barlar `%30` küçültüldü (`110×9` / `53×7`), nick `%10` büyütülüp (`12.8pt`) barların tam üzerine ortalandı; perspektif mesafe ölçeği (`1.00 → 0.46`) + `22m` bar kaybolması (`30m` gizleme) ve sakin odak dışı opaklık (`~0.42` / `0.72`) eklendi.

### 3. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Vanilla Arayüz — `BarrelLootBoost` (`v3.1.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `94` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.3`):**
  - `Bind` sonrası olay bağlantısı (`DetachEvents`), izole uzak `LoreMask` (yerel `SalvageXp` korunur), Host `RPCExclude` rölesi, `PlayerCompass` stili kenarlıksız `F8` rozeti (menüde gizli), vanilla mat ahşap kart/Toast paleti ve beyaz `_xpFillBar` sprite düzeltmesi.

### 4. Kompakt Vanilla Ahşap × Terakota Yaratık Can Barı — `MobHealthBar` (`v1.1.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `62` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.3`):**
  - Vanilla dalga odunu çerçeve (`#6E4E2E`→`#5A3E22`, `#3E2A17`), terakota (`#B84A39`) & adaçayı (`#7FA35C`) dolgular, `Dialogue_UI`/`SeaChart` gizleme, üst-orta `PlayerCompass` Y-koridoru hizası ve `0 B/frame` takip (`F6`).

### 5. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `95` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - Sınırlı `Landmark` taraması (`InspectBoundedHierarchyCategories`), Layer `15` (`Tree`) ve `27` (`Debris`) ışın maskesi, `Shovel.ChannelItem` yaması, genişletilmiş sahne/tag güvenlik kuralları ve `PlayerCompass` kenarlıksız vignette `F9` HUD hapı (`0 B/frame`).

### 6. Üst HUD Pusulası & Harita Pinleri — `PlayerCompass` (`v1.1.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `40` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.4`):**
  - Temiz `CrewEmergencyBridge` (`EvaluateVanillaRemotePlayerEmergency`: uzak bayat `stat_health <= 0` nedeniyle sahte `⚠` uyarısı engellendi), `ResolveSafeCompassLayout` ve `SeaChart` modal / aktif `CraftingMenu` bastırması (`F7`).

### 7. Yarı-3D Dinamik Minimap, 3D Su Yüzeyi & Parşömen Deniz Haritası — `SeaChart` (`v1.3.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `38` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.0`):**
  - `SaveAndLoad.WorldGuid` (`world_<guid>.chart`) kalıcı co-op kilit deposu + `SaveWorld`/`RestoreWorld` kancaları + `[RSM|1|REQ]`/`[RSM|1|STATE]` çift yönlü el sıkışması, `SeaChartTelemetryKinematics` + `[RSM|1|TELEM]` Host↔Client birebir hız/saat/çapa eşitliği, 3B `+ deltaY * cos(pitch)` yükseklik projeksiyonu + 3B ışın pin tıklaması, tam `BakedBlocks`/`Tree`/`Debris`/`RaycastInteractable`/`LocalPlayer` katman + `lodBias` onarımı, yalnızca `Camera.Render()` içinde etkinleşen 3D su yüzeyi düzlemi, `<= 6 Hz` boşta GPU tasarrufu ve `[M]` içi 6 canlı katman anahtarı.

### 8. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.3.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `21` C# xUnit testi (`InventoryHeaderLayoutMathTests` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.2`):**
  - Raycaster'sız `BrownBackground` alt `Canvas`'ı yerine `Inventory_Player` içinde korunan ve yerel sınır dönüşümüyle `"Envanter"` başlığına ortalanan tıklanabilir Sırala (`[↓≡]`) butonu, vanilla ahşap fallback stil ve `BarrelLoot` kapalıyken de çalışan `[RSG|1|ATTACK|...]` uyarısı.

### 9. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.5`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.5`):**
  - Vanilla uyumlu sıcak `#E6B86A` sohbet etiketi, `CachedEnabled`/`CachedLogModifiedSummary` önbelleği ve `ClearCacheOnQuit` yaşam döngüsü temizliği.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
