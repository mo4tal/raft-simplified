# Mods Klasörü (`v3.8.0`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **9 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.8.0` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.2.0` | `Insert` | %100 `I2Languages` (`1.838` aktif girdi + `660` sesli not), 602 girdide `-6.243` krk. özlü "sen" üslubu, `Sal küreği`≠`Kürek`, `ReferenceEquals` I2 + `0 B` casing + `O(1)` font önbelleği (`BestFit minSize=12`, sıfır OS fontu). |
| **[CrewStatusHud](CrewStatusHud/README.md)** | `com.mo4tal.raft.crew-status-hud` | `1.2.0` | `F11` | `NameSafeRectHeight = 28f` ile kırpılmaz bar-üstü ortalı isim, kompozit Can+Bonus/İyileşme/Delta izleri, `CrewVanillaHealthEstimator`, `İyileşiyor`/`Koruma` rozetleri ve `CrewStatusExternalApi` ekran kutusu yayını (`0 B/frame`). |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.1.4` | `F8` | **%100 Saf ADD** varil loot, `Evre 2: Seyir ve Bakır`, sıfır `(Smelter)`/`(Receiver)`/`(Recycler)` kalıntısı, `RaftQoL` ile eşit `[RSG\|1\|ATTACK\|...]` (`SAL SAVUNMASI` / `[Sal Savunması]`), paylaşılan SDF ön ısıtma ve Host `RPCExclude` rölesi. |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.2.0` | `F6` | Bar üstü sıkı ortalı kırpılmaz isim (`28 px`), 21-tür `SpeciesProfileCatalog` (`Salı Isırıyor` + LoS bypass, `Kalkanlı`, `İyileşiyor`, `Zehirli`, `Ekin Gagalıyor`, `Aç`, `★ Nadir`), ilk-darbe chip, kombo (`×N`), Boss `%25/%50/%75` çentikleri, `0.38 sn` ölüm kalıcılığı ve `CrewStatusHud` çakışma önleme (`0 B/frame`). |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.1.1` | `F9` | Sınırlı `Landmark` taraması, Layer `15/27` (`Tree`/`Debris`), `Shovel.ChannelItem`, `Çevre Hasadı: Kapalı`, tek kelimelik kategori etiketleri, paylaşılan SDF ön ısıtma ve sıfır `.rgd` mutasyonu. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.1.5` | `F7` | Üst-orta SDF pusula şeridi; `SeaChart` ile 15/15 eşit konum etiketi (`Enkaz Sal`, `Sahipsiz Tekne`, `Balboa Adası`, `Karavan Kasabası`, `Varuna Noktası`), `Oyuncu` yedek etiketi, temiz `CrewEmergencyBridge` ve `0 B/frame`. |
| **[SeaChart](SeaChart/README.md)** | `com.mo4tal.raft.sea-chart` | `1.4.0` | `F10`, `M` | `Deniz Haritası` (`Seyir` sekmesi), varsayılan **Stratejik** minimap (128 hücreli 2.5D sal + 24 segment seyir izi, `0` kamera yükü), `M` ekranı anında kip seçicisi, 6 bağlamlı **Dinamik Yarı-3D Otopilot** (`Semi3DDynamicDirector`, sualtı kesit + gece/batimetrik ışık + `320×320` RT) ve `WorldGuid` co-op kalıcılığı. |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.3.4` | — | `SortButtonHierarchyPolicy` ile alt `highlight` raycast & `ButtonSound` tıklama yutma hatası giderilmiş `Inventory_Player` Sırala (`[↓≡]`) butonu, `2x` zırh savunması (`[Sal Savunması]` uyumlu) ve `+N` birleştirme. |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.6` | — | Güvenli yığın artışı (`20 → 50`, `2.5x`, tavan `250`), `yığın` / `Eldeki: Yok` terminolojisi, yerelleştirilmiş `DisplayName` önceliği, sıcak `#E6B86A` sohbet etiketi ve `ClearCacheOnQuit`. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
