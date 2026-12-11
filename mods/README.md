# Mods Klasörü

Bu klasör bağımsız BepInEx 5 + HarmonyX Raft modlarını içerir.

## Mevcut Modlar
- **[BarrelLootBoost](BarrelLootBoost/README.md)** (`com.mo4tal.raft.barrel-loot-boost`, v`1.2.0`): Tüm varil ve kasa çeşitleri (çok tıklı `PickupChanneling` ada kasaları dahil) için şans korumalı 5x/7x/10x kademeli loot çarpanı, taşmasız yığın dağıtımı ve öğrenim tabanlı 5 evreli ekstra ganimet.
- **[StackSizeBoost](StackSizeBoost/README.md)** (`com.mo4tal.raft.stack-size-boost`, v`1.1.0`): Envanter ve sandık istif limitlerini güvenli şekilde artırır (`20 -> 50` vb.), canlı slot senkronizasyonu ve `/stackstats reload` sunar; alet, ekipman ve planları korur.

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
