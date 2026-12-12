# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan ve ileride geliştirilmesi planlanan modları takip eder.

---

## Uygulanan Modlar (`v2.0.0` Koleksiyonu)

### 1. Saf ADD Varil Ganimeti, 15 Seviye Rehberi & Konvoy Lore — `BarrelLootBoost` (`v2.0.0`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# (`86` birim testi) + Python ikili sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md))
- **Gerçekleştirilen Davranış (`v2.0.0`):**
  - **%100 Saf ADD Mimarisi:** Vanilla ganimet (`yieldHandler` + `RandomDropper` + `specificPickups`) asla ezilmez ("set" edilmez); modun ürettiği tüm olasılıklı eşyalar, kademe artışları ve Lore ödülleri vanilla miktarın **üstüne (`+`)** eklenir.
  - **4 Katmanlı Bağımsız Olasılık + Soft Pity:** Her varilde yapı takviyesi (`%42`), zanaat bileşeni (`%22`), taze erzak/mutfak (`%16`) ve nadir okyanus yadigârı (`%5`) bağımsız zarlarla değerlendirilir; büyük ikramiye kademelerinde (`%5 / %3 / %1`) `3` varil anti-streak soğuma ve `16` varil sonrası `+%2.5/varil` Soft Pity koruması çalışır.
  - **15 Seviyeli İlerleme (`Evre 0..4` × `Derece I..III`) ve Komutsuz UI:** Sağ üstte `F8` ile açılıp kapanabilen sade 2 satırlık Global Sal + Kişisel Seviye HUD rozeti ve envanter (`Tab`) açıldığında görünen vanilla uyumlu **"Nasıl Geliştirilir?" + Konvoy Seyir Defteri** kartı eklendi.
  - **15 Bölümlük "Ufuk Konvoyu" Lore Hikâyesi & Global Senkronizasyon:** Sıradan lootlarda sohbet spam'i kaldırıldı; yalnızca yeni evre, yeni Lore kaydı (`UFUK-01..15`) ve Tier 3 Efsanevi kasa olayları `GlobalSyncProtocol` ile tüm co-op ekibine ASCII Türkçe olarak duyurulur.

### 2. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sort — `RaftQoL` (`v1.0.0`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# (Monte-Carlo + 200 envanter fuzz testi dahil) + Python ikili sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md))
- **Gerçekleştirilen Davranış (`v1.0.0`):**
  - **Genel `+N` Eşya Bildirimi Birleştirme (`PickupNotificationCoalescer`):** Varil, ağ, kanca ve genel lootlamada arka arkaya gelen `+1, +1, +1` bildirimlerini aktif `InventoryPickupMenuItem` satırında tek seferde `+3`, `+10` olarak birleştirir.
  - **Zırhlı/Güçlendirilmiş Zeminler İçin Saldırıda `2x` Can (`ArmoredDefenseEngine`):** Metal zırhlı (`Block.Reinforced`) ve sağlam ahşap (`382, 383, 387, 503`) sal temelleri köpekbalığı saldırısı altında kesirli hasar biriktirici ile `.rgd` kaydını bozmadan **tam `2.0x` efektif cana** (`20` yerine `40` ısırık dayanımına) ulaşır ve tüm odaya soğumalı global uyarı gönderir.
  - **Oyuncu Envanteri Vanilla `Sort` Butonu (`InventorySortEngine`):** Sandıklardaki orijinal `sortButton` bileşenini `PlayerInventory` üzerine klonlar; ekipman slotlarına ve hotbar silah sırasına dokunmadan, hotbar yarım yığınlarını tamamlayıp çantayı sıfır eşya/dayanıklılık kaybı garantisiyle sıralar.

### 3. Envanter ve Sandık Stack Limiti Artışı — `StackSizeBoost` (`v1.2.0`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# + Python birim testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md))
- **Gerçekleştirilen Davranış (`v1.2.0`):**
  - İstiflenebilir (`StackSize > 1`) eşyalar varsayılan `2.5x` çarpılıp 5'in katına yuvarlanır (`20 -> 50`, `30 -> 75`, tavan `250`); ekipmanlar, çok kullanımlı aletler ve planlar korunur.
  - Tüm oyun içi `/stackstats` ve `/stackstats reload` mesajları kutu karakter oluşmaması için %100 ASCII Türkçe'ye geçirildi.

---

## Gelecek Mod Fikirleri

1. **Sandık İçi Hızlı Yakın İstifleme (`NearbyChestStash`):** Tek tuşla yakındaki sandıklarda zaten bulunan eşyaları uzaktan istifleme.
2. **Pişirme ve Arıtma Hızlandırma (`CookingBoost`):** `CookingStand` ve `CookingStand_Electric` üzerinde yapılandırılabilir pişirme/arıtma hızı çarpanı.
