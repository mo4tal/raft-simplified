# HarvestEverything (`v1.2.0` — `com.mo4tal.raft.harvest-everything`)

Raft adalarındaki dekoratif ağaçları, çalıları, kayaları, ahşap kasaları, varilleri, çitleri, kumaş/çadırları, kil/çömlekleri, elektronik hurdaları ve enkaz parçalarını doğal Raft vuruş hissiyle kırıp kaynağa dönüştürmenizi sağlayan yüksek performanslı BepInEx 5 eklentisi.

## Öne Çıkan Özellikler

- **Daha Geniş Kapsam, Çoklu Mesh/Materyal Analizi & Sınırlı `Landmark` Akıllı Yedek (`v1.2.0`):**
  - `TargetHierarchyResolver.BuildSnapshot` artık ilk renderer'da durmaz; bir nesnenin tüm alt `Renderer` mesh'lerini, tüm `sharedMaterials` materyallerini (`Renderer.GetSharedMaterials`, sıfır tahsis) ve `Collider.sharedMaterial` (`PhysicMaterial`) kimliğini tek seferde okuyup önbelleğe alır (`0 B/frame`).
  - Akıllı `ComputePropRoot`: Büyük ada bina kümelerindeki devasa `LODGroup` sınırını aşan durumlarda başarısız olmak yerine vurulan dekoratif alt parçaya iner; tek mesh'li alt parçaları (masa ayağı, dolap kapağı vb.) kompakt ebeveyn prop kökünde (`<= 8` renderer) birleştirir.
  - **10 Malzeme Sınıfı & 150+ Raft Çevre Anahtar Kelimesi:** Mevcut `Wood`, `Foliage`, `Crate`, `Stone`, `Metal`, `Plastic`, `Glass` sınıflarına ek olarak `Fabric` (çadır, tente, hamak, halat, ağ -> `Rope`, `Thatch`, `Plastic`), `ClayAndCeramic` (çömlek, vazo, saksı, kum torbası, hasır sepet -> `Clay`, `Sand`, `Stone`, `Dirt`/`Thatch`) ve `TechScrap` (dekoratif radyo, monitör, sokak lambası, güneş paneli, sigorta kutusu -> `Scrap`, `Bolt`, `Hinge`, `CopperOre`/`Glass`/`Plastic`) eklendi.
  - **Sınırlı `Landmark` Akıllı Prop Yedeği (`EnableSmartLandmarkPropFallback = true`):** Tüm 10 güvenlik filtresini geçen ada içi kompakt (`<= 7.0m`, `<= 7.5m`, `<= 36m³`, `<= 12` renderer, düz zemin ve `Obstruction` hariç) jenerik isimli dekoratif nesneleri katman (`Tree`/`Debris`) ve `PhysicMaterial` ipuçlarıyla güvenle sınıflandırır.
- **Tam Alet Ekosistemi, Seviye Ölçekleme & Su Üstü Yakın Kanca Kazıma (`v1.2.0`):**
  - Bileşen tabanlı alet tespitiyle (`Axe`, `Machete`, `Shovel`, `Hook`, `ResourceCollector_Shear`) tüm seviyeler otomatik tanınır.
  - **Makas (`Shear` / `ResourceCollector_Shear`):** Çalı, sarmaşık, deniz bitkisi ve kumaş/halat nesnelerini keser; evcil hayvan (`Lama` / `ResourceRegenerative`) kırkımına asla müdahale etmez.
  - **Su Üstü Yakın Kanca Kazıma (`AllowHookCloseScrapeAboveWater = true`, `<= 3.35m`):** Kanca hem su altında hem de kıyı/ada enkazlarında yakın mesafede `SetLoadCircle` + kazıma sesiyle çalışır; denize kanca fırlatmayı asla engellemez.
  - **Alet Seviyesi Ölçeklemesi (`EnableToolTierScaling = true`):** Temel (`Axe_Stone`, `Hook_Plastic`) = `1` güç (`0.58s`), Standart (`Axe`, `Machete`, `Shovel`, `Hook_Scrap`, `Shear`) = `1` güç ve çok vuruşlu uygun malzemede `+1` verimlilik bonusu (`0.48s`), Titanyum (`Axe_Titanium`, `Hook_Titanium`) = **`2` vuruş gücü** (`0.34s`).
- **Doğal Raft Hissi: 27+ Arketip, Çentikli HUD, Ses/Parçacık & Dolu Envanter Koruması (`v1.2.0`):**
  - Türkçe ve İngilizce (`GameLocalized`) 27+ özgül nesne arketipi (`Palmiye Ağacı`, `Ahşap Mobilya`, `Mercan / Resif`, `Kil / Çömlek`, `Elektronik Hurda`, `Kumaş / Halat` vb.), vuruş sayısına bölünmüş dayanıklılık çubuğu çentikleri ve beklenen kaynak önizleme satırı (`ShowYieldPreviewOnHud = true`, `0 B/frame`).
  - Balta, Pala, Kürek, Kanca ve Makas için doğrulanmış vanilla FMOD vuruş/kırılma sesleri ve malzeme uyumlu `ParticleManager` parçacıkları (sessiz vuruş yok).
  - Envanter doluyken taşan hasat eşyaları `PlayerInventory.DropItem` / `Helper.DropItem` ile oyuncunun önüne güvenle düşürülür.
- **Sıfır Sal Hasarı, Sıfır `.rgd` Kayıt Bozulması & Co-op Eşleme:**
  - `InspectBoundedHierarchyCategories` (sadece owning `Landmark` altına bakan sınırlı tarama), Layer `15` (`Tree`) / `27` (`Debris`) desteği, gerçek `Raft`, `Block`, `Terrain`, `Ladder`, `AirPillar`, `Varuna_Boss_*`, hikaye/görev ve vanilla ganimet korumaları %100 korunur.
  - `SyncPropBreakInMultiplayer` varsayılan olarak açıktır (`true`); `.rgd` dosyalarına dokunmadan `[RSH|1|BREAK|...]` protokolü ve Host `RPCExclude` rölesiyle 3+ oyunculu co-op oturumlarında kırılan nesneleri eşler.
  - **`F9` Güvenlik Tuşu:** İnşa veya dekorasyon sırasında adadaki çevreyi yanlışlıkla kırmamak için `F9` tuşuyla çevre hasadını anında açıp kapatabilirsiniz.
