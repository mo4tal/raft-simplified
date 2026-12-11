# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan ve ileride geliştirilmesi planlanan modları takip eder.

---

## Uygulanan Modlar

### 1. Varil Loot İyileştirmesi — `BarrelLootBoost` (`v1.0.0`) _(Uygulandı)_
- **Durum:** Uygulandı ve C# + Python birim testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md))
- **Gerçekleştirilen Davranış:**
  - **%5 ihtimalle `5x` normal loot** + `+5` pişmiş sebze (`Cooked_Potato` / `Cooked_Beet`), `+1..2` `MetalIngot`, `+2` `Plank`, `+3` `Plastic`.
  - **%3 ihtimalle `7x` normal loot** + `+5` pişmiş sebze, `+2` rastgele deri (`Leather`), `+3` ilişkili pişmemiş et (`Raw_GenericMeat`), `+2..3` `MetalIngot`, `+3` `Plank`, `+5` `Plastic`.
  - **%1 ihtimalle `10x` normal loot** + `+8` pişmiş sebze, `+5` rastgele deri, `+5` ilişkili pişmemiş et, `+5..8` `MetalIngot`, `+5` `Plank`, `+8` `Plastic`.
- **Mimari Doğrulama:**
  - Elle toplama (`Pickup`), kanca (`Hook`) ve toplama ağı (`ItemCollector`) akışlarının tamamı `PickupObjectManager.RemovePickupItem` → `Pickup.AddItemToInventory` noktasında birleştiği için tek patch ile çifte tetiklenme ve multiplayer desync riski olmadan çalışır.
  - Tüm olasılıklar, çarpanlar, eşya havuzları ve kapsam bayrakları `BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg` üzerinden düzenlenebilir.

---

## Gelecek Mod Fikirleri

1. **İstifleme ve Envanter Konforu (`StackSizeBoost` / `QuickSortPlus`):** `ItemInstance_Inventory` üzerinden temel malzeme yığın limitlerini artırma ve sandık sıralama iyileştirmeleri.
2. **Pişirme ve Arıtma Hızlandırma (`CookingBoost`):** `CookingStand` ve `CookingStand_Electric` üzerinde yapılandırılabilir pişirme/arıtma hızı çarpanı.
