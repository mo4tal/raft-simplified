# Mods Klasörü (`v3.4.0`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **9 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.4.0` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.1.1` | `Insert` | Tüm `I2Languages` metin terimleri (**`1.838`** aktif girdi, `Story/*` altyazıları dâhil) ile %100 Türkçe çeviri, `BestFit minSize=12` başlık taşma önleme (`Basit toplama ağı`), sıfır `CreateDynamicFontFromOSFont` / çıkış temizliği ve `Cached*` ayar önbelleği (`0 B/frame`). |
| **[CrewStatusHud](CrewStatusHud/README.md)** | `com.mo4tal.raft.crew-status-hud` | `1.0.1` | `F11` | Vanilla Raft dalga odunu/kuyu/parşömen stilinde (`32×32` kalın ikonlar, `10.2pt` `#FAF5E8` rozetler) co-op ekip baş üstü barları, `PlayerCompass` Y-koridoru hizası, `Dialogue_UI`/`SeaChart` gizleme ve `[RSC\|1\|...]` 3+ oyuncu Host `RPCExclude` rölesi. |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.1.3` | `F8` | **%100 Saf ADD** varil loot, `PlayerCompass` tarzı kenarlıksız F8 rozeti (menüde gizli), vanilla mat ahşap `Tab` kartı + beyaz `_xpFillBar`, `Config.Bind` sonrası olay bağlantısı (0 NRE), izole uzak `LoreMask` ve `[RSG\|1\|...]` Host `RPCExclude` rölesi. |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.1.3` | `F6` | Vanilla ahşap (`#6E4E2E`→`#5A3E22`) + terakota (`#B84A39`) / adaçayı (`#7FA35C`) kompakt yaratık can barları, `Dialogue_UI` / `SeaChart` modal gizleme, `PlayerCompass` Y-koridoru koruması ve `0 B/frame` takip. |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.1.0` | `F9` | Sınırlı `Landmark` taraması (`InspectBoundedHierarchyCategories`), Layer `15/27` (`Tree`/`Debris`), `Shovel.ChannelItem` basılı tutma onarımı, `PlayerCompass` vignette HUD hapı, 3+ röle ve sıfır `.rgd` mutasyonu. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.1.3` | `F7` | Tüm HUD yenilemelerine tasarım ölçütü olan üst-orta SDF pusula şeridi; `SeaChart` modal / aktif `CraftingMenu` açıkken otomatik bastırma ve `0 B/frame`. |
| **[SeaChart](SeaChart/README.md)** | `com.mo4tal.raft.sea-chart` | `1.2.1` | `F10`, `M` | Vanilla ahşap (`#543B22` kuyu, terakota kapat/sil) parşömen harita + `PlayerCompass` vinyet telemetrisi, `ColorSwatchSprite` düzeltmesi, `SteamID` salt'lı çakışmasız pinler, Host `RPCExclude` + origin sync ve `0 B/frame` etiket önbelleği. |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.3.2` | — | Raycaster'lı `Inventory_Player` üzerinde korunan Sırala (`[↓≡]`) butonu + başlık dikey hizası, vanilya ahşap fallback stil, `2x` zırh savunması (`BarrelLoot` kapalıyken de çalışan `[RSG\|1\|ATTACK\|...]` sohbet/gizleme) ve `+N` birleştirme. |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.5` | — | İstiflenebilir eşyalar için güvenli yığın artışı (`20 → 50`, `2.5x`, tavan `250`), sıcak `#E6B86A` parşömen sohbet etiketi, `CachedEnabled` ve `ClearCacheOnQuit`. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
