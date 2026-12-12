# HarvestEverything (`v1.0.4` — `com.mo4tal.raft.harvest-everything`)

Raft adalarındaki dekoratif ağaçları, çalıları, kayaları, ahşap kasaları, varilleri, çitleri, hurda yığınlarını ve enkaz parçalarını doğal vuruş hissiyle kırıp kaynağa dönüştürmenizi sağlayan yüksek performanslı BepInEx 5 eklentisi.

## Öne Çıkan Özellikler

- **Sıfır Sal Hasarı & Sıfır Hikaye Kilitlenmesi (`HarvestSafetyClassifier`):**
  - Oyuncunun kendi salı (`Raft`, `Block`, `BlockCollisionConsolidator`, yerleştirilmiş tüm makineler, depolar, tarlalar, ağlar, çapalar, motorlar), oyuncular, hayvanlar/yaratıklar ve araçlar kesin olarak korunur.
  - Hikaye adalarındaki görev eşyaları, mavi kopyalar (`Blueprint`), not defteri sayfaları, bulmacalar, kart okuyucular, asansörler, zipline noktaları, vinç kolları, otomatlar ve NPC'ler varsayılan olarak (`ProtectStoryObjects = true`) koruma altındadır.
  - Ada ana zemini (`Terrain` ve yürüyüş tabanı) hiçbir zaman silinmez; boşluğa düşme riski yoktur.
- **Sıfır `.rgd` Kayıt Bozulması & Co-op Güvenliği:**
  - `Landmark.landmarkItems` dizisini değiştirmez, sahte `NetworkIDManager` indeksleri üretmez ve fizik katmanlarını (`layer` / `tag`) bozmaz. Modu istediğiniz an kurup kaldırabilirsiniz; kayıt dosyalarınız %100 güvende kalır.
  - Hem **Host** hem de **Client** oyuncular kendi aletleriyle çevre hasadı yapabilir. İsteğe bağlı `SyncPropBreakInMultiplayer` ayarıyla modlu co-op ekipleri kırılan nesneleri aralarında eşleyebilir.
- **Doğal Alet Uyumluluğu ve Boyut Duyarlı Kaynak Verimi:**
  - Balta (`Axe`), Pala (`Machete`), Kürek (`Shovel`) ve su altında Kanca (`Hook`) ile çalışır (`ToolMode` üzerinden özelleştirilebilir).
  - Nesne hacmine göre **2 ile 8 vuruş** arasında ölçeklenir; malzeme türüne göre `Plank`, `Thatch`, `Stone`, `Clay`, `Sand`, `MetalOre`, `Scrap`, `Bolt`, `Hinge`, `Nail`, `Plastic`, `Rope`, `VineGoo`, `Glass` ve ağaç türüne uygun tohum/meyve kazandırır.
  - Yığın-parçalı (`SplitIntoStackChunks`) güvenli envanter ekleme sistemi sayesinde boş slotlar `StackSize` sınırını asla aşmaz.
- **Keskin Türkçe HUD, Uyarlamalı Konum & `0 B/frame` Performans (`v1.0.4`):**
  - Sahne genelinde `FindObjectsOfType` taraması yapmaz; `Physics` maskesi ve `ConfigEntry` değerleri (`CachedEnabled`, `CachedHarvestRange`) önbellekten `0 B/frame` okunur, `OnDestroy` ile olay abonelikleri ve nesneler temizlenir.
  - HUD hapı `enableAutoSizing` (`11.5..15 pt`) ve kanvas yüksekliğine göre Y-kırpma kullanarak hiçbir çözünürlükte taşmaz; `SeaChart` tam ekran harita penceresi (`IsMapModalOpen`) ve `Dialogue_UI.IsShowingDialogue` altyazıları açıkken örtüşmeyi önlemek için otomatik gizlenir.
  - **`F9` Güvenlik Tuşu:** İnşa veya dekorasyon sırasında adadaki çevreyi yanlışlıkla kırmamak için `F9` tuşuyla çevre hasadını anında korumalı kipe alabilirsiniz.
