# HarvestEverything (`v1.1.1` — `com.mo4tal.raft.harvest-everything`)

Raft adalarındaki dekoratif ağaçları, çalıları, kayaları, ahşap kasaları, varilleri, çitleri, hurda yığınlarını ve enkaz parçalarını doğal vuruş hissiyle kırıp kaynağa dönüştürmenizi sağlayan yüksek performanslı BepInEx 5 eklentisi.

## Öne Çıkan Özellikler

- **Sıfır Sal Hasarı, Sınırlı `Landmark` Taraması & Layer `15/27` (`v1.1.0`):**
  - Ada kökündeki `Landmark` düğümünün taşıdığı `PickupItem_Networked`, `ValidTerrainPointGenerator` ve enkaz adalarındaki `RaftLandmark` bileşenlerinin tüm ada nesnelerini yanlışlıkla engellemesi `InspectBoundedHierarchyCategories` (sadece owning `Landmark` altına bakan sınırlı tarama) ile giderildi.
  - `LayerMasks.MASK_IgnorePlayer` eksikliği giderilerek Layer `15` (`Tree`) ve `27` (`Debris`) ışın sorgusuna eklendi (`GetHarvestRaycastMask`).
  - `FL_Foundation*`, `FL_Pillar*`, `Parabol_*`, `Coral_*` ve enkazlar hasat edilebilirken gerçek `Raft`, `Block`, `Plane`, `Terrain`, `Ladder`, `AirPillar` ve `Varuna_Boss_*` hedefleri kesin korunur.
- **Sıfır `.rgd` Kayıt Bozulması & Co-op Güvenliği:**
  - `Landmark.landmarkItems` dizisini değiştirmez, sahte `NetworkIDManager` indeksleri üretmez ve fizik katmanlarını (`layer` / `tag`) bozmaz. Modu istediğiniz an kurup kaldırabilirsiniz; kayıt dosyalarınız %100 güvende kalır.
  - Hem **Host** hem de **Client** oyuncular kendi aletleriyle çevre hasadı yapabilir. İsteğe bağlı `SyncPropBreakInMultiplayer` ayarıyla modlu co-op ekipleri kırılan nesneleri aralarında eşleyebilir.
- **Doğal Alet Uyumluluğu, Kürek Onarımı (`Shovel.ChannelItem`) ve Boyut Duyarlı Verim:**
  - Balta (`Axe`), Pala (`Machete`), Kürek (`Shovel` — basılı tutma `ShovelChannelItemPostfix` ile onarıldı) ve su altında Kanca (`Hook`) ile çalışır (`ToolMode` üzerinden özelleştirilebilir).
  - Nesne hacmine göre **2 ile 8 vuruş** arasında ölçeklenir; malzeme türüne göre `Plank`, `Thatch`, `Stone`, `Clay`, `Sand`, `MetalOre`, `Scrap`, `Bolt`, `Hinge`, `Nail`, `Plastic`, `Rope`, `VineGoo`, `Glass` ve ağaç türüne uygun tohum/meyve kazandırır.
  - Yığın-parçalı (`SplitIntoStackChunks`) güvenli envanter ekleme sistemi sayesinde boş slotlar `StackSize` sınırını asla aşmaz.
- **Borderless Vignette HUD, Sade Etiketler & `0 B/frame` Performans (`v1.1.1`):**
  - Nişangâh altı `F9` göstergesi `PlayerCompass` tarzı kenarlıksız yumuşak vinyet (`#18130E`), SDF `Underlay` metin (paylaşılan `RaftTurkishFallback_DynamicSDF` ön ısıtmalı), simetrik `Çevre Hasadı: Açık` / `Çevre Hasadı: Kapalı` bildirimleri ve tek kelimelik sade kategori etiketleriyle (`Nesne`, `Ahşap`, `Bitki`, `Kasa`, `Kaya`, `Hurda`, `Plastik`, `Cam`) çalışır.
  - Sahne genelinde `FindObjectsOfType` taraması yapmaz; `Physics` maskesi ve `ConfigEntry` değerleri (`CachedEnabled`, `CachedHarvestRange`) önbellekten `0 B/frame` okunur, `OnDestroy` ile olay abonelikleri ve nesneler temizlenir.
  - HUD hapı `enableAutoSizing` (`11.5..15 pt`) ve kanvas yüksekliğine göre Y-kırpma kullanarak hiçbir çözünürlükte taşmaz; `SeaChart` tam ekran harita penceresi (`IsMapModalOpen`) ve `Dialogue_UI.IsShowingDialogue` altyazıları açıkken örtüşmeyi önlemek için otomatik gizlenir.
  - **`F9` Güvenlik Tuşu:** İnşa veya dekorasyon sırasında adadaki çevreyi yanlışlıkla kırmamak için `F9` tuşuyla çevre hasadını anında korumalı kipe alabilirsiniz.
