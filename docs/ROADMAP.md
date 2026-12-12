# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.3.0` Koleksiyonu — 9 Mod)

### 1. Tam Türkçe Dil Desteği & Dinamik SDF Font Motoru — `TurkishLocalization` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `153` C# xUnit testi + Python/I2Languages sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - **%100 `I2Languages` Kapsamı:** Tüm `Story/*` sesli not ve NPC diyalog altyazıları eklenerek `resources.assets` içindeki aktif metin terimleri %100 Türkçeleştirildi; `{[ItemX]}` / `{0}` yer tutucuları ve taslak/tarif terim tutarlılığı sağlandı.
  - **Boş `UI.Text` Kilidi Düzeltmesi, Ahşap Tabela (`TextWriterObject`) & `Cached*` Önbellek:** Boş `UI.Text` bileşenleri yalnızca gerçek slot/sayaç hiyerarşisinde vanilla fonta sabitlenir; `Text.set_text` hafif postfix'i ve `TextWriterObject` tabela font yedeği eklendi, `ÂâÎîÛû` + tipografik noktalama glifleri ön ısıtmaya alındı ve `Cached*` önbelleğiyle `0 B/frame` çalışır.

### 2. Co-op Ekip Baş Üstü Durum Barları — `CrewStatusHud` (`v1.0.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `68` C# xUnit testi + Python ikili/protokol testleriyle doğrulandı ([mods/CrewStatusHud](../mods/CrewStatusHud/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.0`):**
  - Vanilla Raft ahşap/parşömen stilinde baş üstü barlar (`Can + Bonus Can + RPG hasar izi`, `%15` kritik çentik, `Susuzluk & Açlık`, bağlamsal `Oksijen/Nefes`, baygın/taşınma/uyuma rozetleri), üçüncü şahısta yerel oyuncu desteği (`F11`), `playerNameTextMesh` geri yükleme koruması, `CrewStatusExternalApi` ve `[RSC|1|...]` saf ASCII co-op delta senkronizasyonu (`0 B/frame`).

### 3. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Keskin SDF Arayüz — `BarrelLootBoost` (`v3.1.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `93` C# xUnit testi (`BarrelUiLayoutMathTests` & `ToastNotificationQueueTests` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.2`):**
  - **`SeaChart` / `Dialogue_UI` Uyumu & Terim Birliği:** `IsMapModalOpen` ve `Dialogue_UI.IsShowingDialogue` açıkken HUD/Toast gizlenip süreler duraklatılır; `ChatManager.HandleChatMessageInput` `O(1)` `[` çıkışı, `ÂâÎîÛû` prewarm, HUD `Underlay` materyali ve `Varuna Noktası` / `Elektrikli Eritme Fırını` / `Pil Şarj Cihazı` terim uyumu eklendi.

### 4. Kompakt/Saydam RPG × Vanilla Yaratık Can Barı — `MobHealthBar` (`v1.1.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `62` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.2`):**
  - `TurkishLocalization` ile yaratık kataloğu (`Çığlıkçı Kuş`, `Beyaz Çığlıkçı Kuş`, `Sinsi Sıçan`, `Laboratuvar Sıçanı`) eşitlendi; `_canvasRect.rect` kenar kırpması, kompakt `BarOpacity = 0.78`, tek geçişli SDF `Underlay` ve `DestroyIfQuitting` GPU temizliğiyle `0 B/frame` takip (`F6`).

### 5. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.0.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `93` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.4`):**
  - `IsMapModalOpen` & `Dialogue_UI.IsShowingDialogue` örtüşme koruması, `NotifyTargetHit` içinde `CachedShowCrosshairIndicator`, `ChatManager` `O(1)` `[` çıkışı, `_cachedHarvestMask`, `autoSize` HUD pill + Y kırpma, `OnDestroy` temizliği ve sıfır `.rgd` mutasyonu (`F9`).

### 6. Üst HUD Pusulası & Harita Pinleri — `PlayerCompass` (`v1.1.2`) _(Uygulandı)_
- **Durum:** Uygulandı; `39` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.2`):**
  - `CrewStatusExternalApi` üzerinden baygın/kritik co-op arkadaşlarını pusulada `⚠` ve kırmızı-kehribar nabızla öne çıkaran acil durum köprüsü, `ResolveSafeCompassLayout` ve `SeaChart` pin köprüsü (`F7`).

### 7. Yarı-3D Dinamik Minimap & Parşömen Deniz Haritası — `SeaChart` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `29` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - **Dinamik Minimap & Vanilla Çerçeve:** Koyu sal ahşabı/parşömen SDF halka, günün saatine (`AzureSkyController`) duyarlı kayan deniz dokusu, bakış konisi (FOV fan), `Raft.Velocity` sürüklenme oku, aktif `Reciever` radar sinyalleri, `CrewStatusExternalApi` acil durum göstergeleri, `Yosun Yapışkanı` / `4 Halat` terim uyumu, tam opak `M` haritası ve Araştırma Masası senkronu.

### 8. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.3.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `20` C# xUnit testi (`InventoryHeaderLayoutMathTests` dâhil) + Python sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.1`):**
  - `IsMapModalOpen` & `Dialogue_UI.IsShowingDialogue` açıkken Sırala butonu ve kısayol gizleme koruması, `SortButtonOffsetX/Y` ayarlarının `CachedSortRuntimeOptions` içinde önbelleklenmesi, `[RSG|1|...]` `O(1)` `[` çıkışı, `+N` birleştirme ve `2.0x` zırh savunması.

### 9. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.4`):**
  - `CachedEnabled`/`CachedLogModifiedSummary` önbellekli slot senkronizasyonu (`ReloadConfigAndNotify` dâhil), `ClearCacheOnQuit` yaşam döngüsü temizliği ve güvenli `2.5x` (`20 → 50`, tavan `250`) istifleme.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
