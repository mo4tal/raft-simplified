# Mods Klasörü (`v3.1.1`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **8 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.1.1` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.0.3` | `Insert` | **1.180** `I2.Loc` terimiyle tam Türkçe arayüz/eşya/blok/hikâye çevirisi, oyun içi Dil menüsü entegrasyonu, `CultureInfo` güvenli `tr-TR` başlık dönüşümü, özyineleme korumalı `I2.Loc` & `ItemManager` (`allAvailableItems`) başlangıç kancaları ve paylaşımlı dinamik SDF Türkçe font motoru (`0 B/frame`). |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.1.0` | `F8` | **%100 Saf ADD** varil/kasa ganimet sistemi, 4 olasılıklı eşya katmanı + Soft Pity korumalı Konvoy ikramiyeleri (`+5x` / `+7x` / `+10x`), 15 seviyeli ilerleme rehberi, sağ üstte zengin ahşap/parşömen geçici bildirim kartları (**Toast UI**), paylaşımlı bildirim köprüsü (`EnqueueExternalToast`), atomik kayıt yedekleme ve keskin SDF `TextMeshProUGUI` arayüz (`0 B/frame`). |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.1.0` | `F6` | Kompakt ve ayarlanabilir saydamlıkta (`BarOpacity = 0.78`) `Screen-Space Overlay` yaratık can barları, RPG gecikmeli hasar izi (`DamageChipState`), Boss/Alfa altın çerçevesi, tek geçişli SDF `Underlay` gölge optimizasyonu, önbellekli `CachedMobHudSettings`, tam canlı evcil hayvan gizleme, Türkçe yaratık adları ve `0 B/frame` Host/Client uyumlu takip. |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.0.2` | `F9` | Ada ağaçları, kayaları, kasaları ve enkaz parçaları için hikâye/sal/zemin korumalı (`HarvestSafetyClassifier`), sıfır `.rgd` kayıt kirletmeli, önbellekli araç/ayar okumalı (`0 B/frame`), boyut duyarlı (`2..8` vuruş) ve co-op uyumlu (`[RSH|1|BREAK|...]`) çevre hasadı. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.1.0` | `F7` | Ekranın üst-ortasında dar en-boy oranı korumalı (`ResolveSafeCompassWidth`) Türkçe yönlü SDF pusula şeridi; co-op takım arkadaşları, çift eşikli histerezisli (`20 m / 16 m`) **Sal**, aktif **Alıcı (`Reciever`)** hedefleri ve **`SeaChart` harita pinleri** (`CompassExternalMarkerApi`) desteği (`0 B/frame`). |
| **[SeaChart](SeaChart/README.md)** | `com.mo4tal.raft.sea-chart` | `1.0.1` | `F10`, `M` | Araştırma Masasında öğrenilip **Navigasyon** sekmesinde üretilen (`2x VineGoo + 1x CopperIngot + 2x Feather + 4x Rope`) **Denizci Parşömen Haritası**: `15 Hz` yarı-3D izometrik HUD minimap (`F10`), tam ekran etkileşimli parşömen harita (`M`), keşif sisi, sal rotası, 2.5D sal planı, 12 özel renkli/ikonlu pin (pusula senkronlu), `.chart` yan kaydı (`[RSM|1|...]`) ve özyinelemesiz `ItemManager` kaydı. |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.2.0` | — | Sıfır tahsisli `+N` eşya kazanım bildirimi birleştirici, zırhlı/güçlendirilmiş temeller için saldırıda tam `2.0x` efektif dayanıklılık + sağ üst Toast UI savunma uyarısı, önbellekli `SortRuntimeOptions`, tuş atama kilidi koruması ve ekipman korumalı oyuncu envanteri **Sırala (`Sort`)** butonu. |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.2` | — | İstiflenebilir eşyalar için güvenli yığın limiti artışı (`20 → 50`, `2.5x`, tavan `250`), hızlı slot senkronizasyonu ve Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help` komutları. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
