# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan ve ileride geliştirilmesi planlanan modları takip eder.

---

## Uygulanan Modlar

### 1. Varil Loot İyileştirmesi — `BarrelLootBoost` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# (`49` test) + Python (`19` test) birim testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md))
- **Faz 0 (Şans Motoru Düzeltmesi, Anti-Streak & Geri Bildirim — `v1.1.0`):**
  - Türkçe ondalık virgül (`0,05`) veya yüzde (`5`) girişinde BepInEx `TomlTypeConverter`'ın `1.0f (%100)` clamp etme tuzağı `ChancePercent` string parser (`ParsePercentChance`) ile giderildi.
  - `UnityEngine.Random` yerine izole, thread-safe `SystemRandomSource` PRNG kullanılıyor.
  - Ardışık tetiklenmeleri önleyen `MinBarrelsBetweenTriggers` (varsayılan `3`) soğuma sistemi, konteyner türüne göre şans çarpanları, oturum telemetrisi (`BarrelRollTracker`) + isteğe bağlı `LogEveryBarrelRoll` eklendi.
  - Oyun içi sohbette (`ChatTextFieldController.CreateLocalChatMessage`) renkli bonus, yeni evre bildirimleri ve `/barrelstats` bilgi komutu eklendi.
- **Faz 1–2 (Öğrenim Tabanlı 5 Evreli Seviyelendirilmiş Loot — `v1.1.0`):**
  - `Inventory_ResearchTable` (araştırılan öğeler & öğrenilen tarifler), `CraftingMenu` ve `NoteBook.unlockedChunkPointType` üzerinden önbellekli 5 evreli (`Stage0_EarlyRaft` .. `Stage4_TitaniumElectric`) ilerleme takibi.
  - `RequireItemUnlockedForSpecialGrants` koruması ile henüz araştırılmamış üst seviye malzemelerin erken düşmesi engellenir; istenirse `EnableProgressionScaling = false` ile klasik `v1.0.0` düz ödül tablosuna dönülebilir.
- **Kademeler (Varsayılan Oranlar):**
  - **%5 ihtimalle `5x` normal loot**, **%3 ihtimalle `7x` normal loot**, **%1 ihtimalle `10x` normal loot** (varsayılan `3` varil anti-streak soğuma ile efektif oran `~%7.1`).
- **Mimari Doğrulama:**
  - Elle toplama (`Pickup`), kanca (`Hook`) ve toplama ağı (`ItemCollector`) akışlarının tamamı `PickupObjectManager.RemovePickupItem` → `Pickup.AddItemToInventory` noktasında birleştiği için tek patch ile çifte tetiklenme ve multiplayer desync riski olmadan çalışır.

### 2. Envanter ve Sandık Stack Limiti Artışı — `StackSizeBoost` (`v1.0.1`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# + Python birim testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md))
- **Gerçekleştirilen Davranış:**
  - İstiflenebilir (`StackSize > 1`) eşyalar varsayılan olarak `2.5x` çarpılıp 5'in katına yuvarlanır (`20 -> 50`, `10 -> 25`, `5 -> 15`, `30 -> 75`, tavan `250`).
  - Aletler, silahlar, zırhlar/ekipmanlar (`EquipSlotType != None`), planlar (`IsBlueprint`), çoklu kullanımlı (`MaxUses > 1`) eşyalar ve `StackSize <= 1` öğeler korunur.
  - Kategori çarpanları (`Resource`, `Food`, `Placeable`, `Ammunition`), `ItemOverrides` (`Plank:100`), `ExcludedItems` ve sohbet `/stackstats` komutu eklendi.

---

## `BarrelLootBoost` Gelecek İyileştirme Fikirleri
- İsteğe bağlı harici JSON tablo dışa/içe aktarımı (`BarrelLootBoost.Progression.json`).

## Gelecek Mod Fikirleri

1. **Sandık Sıralama ve Hızlı Aktarım Konforu (`QuickSortPlus`):** Sandık içi otomatik istif/sıralama kısayolları.
2. **Pişirme ve Arıtma Hızlandırma (`CookingBoost`):** `CookingStand` ve `CookingStand_Electric` üzerinde yapılandırılabilir pişirme/arıtma hızı çarpanı.
