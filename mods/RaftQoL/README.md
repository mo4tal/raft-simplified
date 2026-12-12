# 🛡️ `RaftQoL` (`v1.0.0`) — Bildirim Birleştirici, 2x Zırh Savunması & Oyuncu Envanteri Sıralama

Plugin GUID: `com.mo4tal.raft.raft-qol`

**RaftQoL**, Raft'ın vanilla görsel dilini ve kayıt dosyası (`.rgd`) uyumluluğunu hiç bozmadan üç temel oynanış iyileştirmesi sunar:

## 1. Genel Eşya Kazanım Bildirimi Birleştirme (`+1 +1 +1` → Tek Satırda `+N`)
- Varillerden, yüzen kasalardan, toplama ağlarından (`ItemCollector`), kancadan, ada kasalarından veya ağaç/kaynak toplarken peş peşe gelen aynı eşya bildirimlerini (`InventoryPickup.ShowItem`) ekranda hâlâ aktif olan vanilla satırı üzerinde gerçek zamanlı birleştirir (`+1` → `+2` → `+5` → `+10`).
- Ekranın sol tarafında bildirim taşmasını ve eski bildirimlerin kaybolmasını önler.

## 2. Zırhlı ve Güçlendirilmiş Zeminler İçin Saldırıda `2x` Dayanıklılık + Global Uyarı
- Metal zırhlı temeller (`FoundationArmor` / `Block.Reinforced`) ve sağlam ahşap temeller / gelişmiş toplama ağları (`Foundation_Tier3`, `Foundation_Triangular_Tier3`, `CollectionNet` — indeks `382, 383, 387, 503`) köpekbalığı veya yaratık saldırısı (`Block.Damage`) altındayken **tam `2.0x` efektif cana** sahiptir.
- **Kesirli Hasar Biriktirici (`ArmoredDefenseEngine`):** Tek sayılı hasarlarda bile (örn. köpekbalığının `5` hasarlık ısırığı → sırayla `2, 3, 2, 3...`) yuvarlama kayması olmadan `100` canlı zemini tam `200` ham hasara (`20` yerine `40` ısırığa) taşır ve `RGD_Block.BlockMaxHealth` kayıt alanını kirletmez.
- **Soğumalı Global Sal Savunma Uyarısı:** Köpekbalığı salı ısırmaya başladığında tüm co-op ekibine (varsayılan `22 sn` soğuma ile) kısa ASCII Türkçe uyarı ve HUD durum göstergesi gönderir.

## 3. Oyuncu Envanterinde Vanilla Sırala (`Sort`) Butonu
- Sandıklardaki orijinal `sortButton` bileşenini oyuncu envanterine (`Tab` / `PlayerInventory`) ekler.
- **Sıfır Kayıp & Ekipman Korumalı Sıralama (`InventorySortEngine`):**
  - Kuşanılmış ekipman yuvalarına (sırt çantası, zırh, palet, kafa lambası, oksijen tüpü) **asla dokunmaz** (`PlayerInventory.Clear()` tuzağından kaçınır).
  - Hotbar alet/silah dizilimini korur; isteğe bağlı olarak hotbar'daki yarım malzeme yığınlarını çantadan tamamlar (`TopUpHotbarStacksOnSort = true`).
  - Çok kullanımlı/dayanıklılıklı eşyaları (`Uses`), pil/su doluluklarını ve özel isimli evcil hayvanları (`exclusiveString`) 1:1 korur; uygulama öncesi kütle ve kullanım korunumunu matematiksel olarak doğrular.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.raft-qol.cfg`)
- `[General]`: `Enabled`
- `[PickupNotifications]`: `MergePickupNotifications`, `MinMergeableNotificationAlpha`
- `[ArmoredDefense]`: `EnableArmoredBlockDefense`, `ArmoredEffectiveHealthMultiplier` (`2.0`), `IncludeReinforcedFoundations`, `IncludeSolidTier3Foundations`, `BroadcastGlobalAttackAlerts`, `GlobalAttackAlertCooldownSeconds`
- `[InventorySort]`: `EnablePlayerInventorySortButton`, `TopUpHotbarStacksOnSort`, `IncludeHotbarInFullSort`, `InventorySortHotkey`, `SortButtonOffsetX`, `SortButtonOffsetY`
