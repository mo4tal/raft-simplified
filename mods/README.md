# Mods Klasörü (`v3.0.1`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **7 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.0.1` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.0.1` | `Insert` | **1.179** `I2.Loc` terimiyle tam Türkçe arayüz/eşya/blok/hikâye çevirisi, oyun içi Dil menüsü entegrasyonu, `CultureInfo` güvenli `tr-TR` başlık dönüşümü, özyineleme korumalı `I2.Loc` başlangıç kancaları ve dinamik SDF Türkçe font motoru (`0 B/frame`). |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.0.1` | `F8` | **%100 Saf ADD** varil/kasa ganimet sistemi, 4 olasılıklı eşya katmanı + Soft Pity korumalı Konvoy ikramiyeleri (`+5x` / `+7x` / `+10x`), 15 seviyeli ilerleme rehberi, 15 bölümlük Türkçe Ufuk Konvoyu seyir defteri ve yeniden tasarlanmış keskin SDF `TextMeshProUGUI` arayüz (`0 B/frame`). |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.0.1` | `F6` | Her mesafede bulanıklıksız `Screen-Space Overlay` yaratık can barları, RPG gecikmeli hasar izi (`DamageChipState`), Boss/Alfa altın çerçevesi, tam canlı evcil hayvan gizleme, Türkçe yaratık adları ve `0 B/frame` Host/Client uyumlu takip. |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.0.1` | `F9` | Ada ağaçları, kayaları, kasaları ve enkaz parçaları için hikâye/sal/zemin korumalı (`HarvestSafetyClassifier`), sıfır `.rgd` kayıt kirletmeli, boyut duyarlı (`2..8` vuruş) ve co-op uyumlu (`[RSH|1|BREAK|...]`) çevre hasadı. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.0.1` | `F7` | Ekranın üst-ortasında Türkçe yönlü (`K, KD, D...`) keskin SDF pusula şeridi; co-op takım arkadaşları, çift eşikli histerezisli (`20 m / 16 m`) **Sal** ve aktif **Alıcı (`Reciever`)** hedef işaretleyicileri (`0 B/frame`). |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.1.1` | — | Sıfır tahsisli `+N` eşya kazanım bildirimi birleştirici, zırhlı/güçlendirilmiş temeller için saldırıda tam `2.0x` efektif dayanıklılık + global uyarı ve ekipman korumalı oyuncu envanteri **Sırala (`Sort`)** butonu. |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.1` | — | İstiflenebilir eşyalar için güvenli yığın limiti artışı (`20 → 50`, `2.5x`, tavan `250`), hızlı slot senkronizasyonu ve Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help` komutları. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
