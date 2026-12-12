# 🛡️ `RaftQoL` (`v1.3.1`) — Bildirim Birleştirici, 2x Zırh Savunması & Oyuncu Envanteri Sıralama

Plugin GUID: `com.mo4tal.raft.raft-qol`  
Sürüm: `1.3.1`  
Hedef: Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

**RaftQoL**, Raft'ın vanilla görsel dilini ve kayıt dosyası (`.rgd`) uyumluluğunu hiç bozmadan üç temel oynanış iyileştirmesi sunar:

## 1. Sıfır Tahsisli Genel Eşya Kazanım Bildirimi Birleştirme (`+1 +1 +1` → Tek Satırda `+N`)
- Varillerden, yüzen kasalardan, toplama ağlarından (`ItemCollector`), kancadan, ada kasalarından veya ağaç/kaynak toplarken peş peşe gelen aynı eşya bildirimlerini (`InventoryPickup.ShowItem`) ekranda hâlâ aktif olan vanilla satırı üzerinde gerçek zamanlı birleştirir (`+1` → `+2` → `+5` → `+10`).
- Sabit tamponlu sıfır yığın tahsisiyle çalışır ve ekranın sol tarafında bildirim taşmasını önler.

## 2. Zırhlı ve Güçlendirilmiş Zeminler İçin Saldırıda `2x` Dayanıklılık + Global Uyarı
- Metal zırhlı temeller (`FoundationArmor` / `Block.Reinforced`) ve sağlam ahşap temeller / gelişmiş toplama ağları (`Foundation_Tier3`, `Foundation_Triangular_Tier3`, `CollectionNet` — indeks `382, 383, 387, 503`) köpekbalığı veya yaratık saldırısı (`Block.Damage`) altındayken **tam `2.0x` efektif cana** sahiptir.
- **Kesirli Hasar Biriktirici (`ArmoredDefenseEngine`):** Tek sayılı hasarlarda bile (örn. köpekbalığının `5` hasarlık ısırığı → sırayla `2, 3, 2, 3...`) yuvarlama kayması olmadan `100` canlı zemini tam `200` ham hasara (`20` yerine `40` ısırığa) taşır ve `RGD_Block.BlockMaxHealth` kayıt alanını kirletmez.
- **Soğumalı Global Sal Savunma Uyarısı:** Köpekbalığı salı ısırmaya başladığında tüm co-op ekibine (varsayılan `22 sn` soğuma ile) Türkçe Unicode font uyumlu savunma uyarısı gönderir.

## 3. Oyuncu Envanterinde Vanilla Sırala (`Sort`) Butonu
- Sandıklardaki orijinal `sortButton` bileşenini oyuncu envanterine (`Tab` / `PlayerInventory`) ekler; canlı yapılandırma ofset (`SortButtonOffsetX/Y`), görünürlük ve sahne geçişi temizliği içerir.
- **Sıfır Kayıp & Ekipman Korumalı Sıralama (`InventorySortEngine`):**
  - Kuşanılmış ekipman yuvalarına (sırt çantası, zırh, palet, kafa lambası, oksijen tüpü) **asla dokunmaz** (`PlayerInventory.Clear()` tuzağından kaçınır).
  - Hotbar alet/silah dizilimini korur; isteğe bağlı olarak hotbar'daki yarım malzeme yığınlarını çantadan tamamlar (`TopUpHotbarStacksOnSort = true`).
  - Çok kullanımlı/dayanıklılıklı eşyaları (`Uses`), pil/su doluluklarını ve özel isimli evcil hayvanları (`exclusiveString`) 1:1 korur; uygulama öncesi kütle ve kullanım korunumunu matematiksel olarak doğrular.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.raft-qol.cfg`)
- `[General]`: `Enabled`
- `[PickupNotifications]`: `MergePickupNotifications`, `MinMergeableNotificationAlpha`
- `[ArmoredDefense]`: `EnableArmoredBlockDefense`, `ArmoredEffectiveHealthMultiplier` (`2.0`), `IncludeReinforcedFoundations`, `IncludeSolidTier3Foundations`, `BroadcastGlobalAttackAlerts`, `MirrorAttackAlertsToChat` (`false`), `GlobalAttackAlertCooldownSeconds`
- `[InventorySort]`: `EnablePlayerInventorySortButton`, `TopUpHotbarStacksOnSort`, `IncludeHotbarInFullSort`, `InventorySortHotkey`, `SortButtonOffsetX`, `SortButtonOffsetY`

### `v1.3.1` İyileştirmeleri
- **Modal / Altyazı Uyumu, `O(1)` Sohbet Çıkışı & Tam Önbellekli Ofsetler:** `SeaChartHudAndModalController.IsMapModalOpen` veya `Dialogue_UI.IsShowingDialogue` açıkken Sırala butonu ve kısayol tetiklemesi örtüşmeyi önlemek için otomatik gizlenir; `SortButtonOffsetX/Y` değerleri `CachedSortRuntimeOptions` içinde önbelleğe alınarak her kare `0 B/frame` çalışır ve `[RSG|1|...]` saldırı düşüm prefix'i ilk karakterden `O(1)` çıkış yapar.
- **Panel-İçi Doğru Sağ Üst Sırala Butonu Yerleşimi (`InventoryHeaderLayoutMath`):** Önceki sürümde dev `PlayerInventory` kök nesnesine bağlandığı için panonun dışında havada kalan Sırala (`[↓≡]`) butonu artık gerçek kahverengi **"Envanter"** panelini (`RectTransform` sınırları ve başlık metni/slot ızgarası ölçümleriyle) doğrudan ebeveyn alır ve tıpkı sandıklardaki ("Depo") gibi sağ üst başlık şeridine sıfır çakışmayla oturur.
- **Tüm Çözünürlüklere Uyarlı Konumlandırma & `0 B/frame` Önbellek:** `4:3`, `16:10` Steam Deck, `16:9` ve `21:9` / `32:9` ekranlarda panel boyutu, sırt çantası genişletmesi (`SetBackpackActiveSlots`) veya `SortButtonOffsetX/Y` değiştikçe tek seferlik yeniden hizalar; durağan karelerde bellek tahsisatı `0 B/frame` düzeyindedir ve prosedürel ikon varlıkları `ReleaseAssets()` ile serbest bırakılır.
- **Sürekli Korunan Özellikler (`v1.2.0`):** `BarrelLootBoost` sağ üst Toast bildirim köprüsü entegrasyonu, `KeybindInterface.AssigningKey` koruması ve Linux/Proton `NotoSemiCondensedRussian*` font eşliği.
