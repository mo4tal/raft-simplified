# Mods Klasörü

Bu klasör bağımsız BepInEx 5 + HarmonyX Raft modlarını içerir.

## Mevcut Modlar
- **[BarrelLootBoost](BarrelLootBoost/README.md)** (`com.mo4tal.raft.barrel-loot-boost`, v`1.0.0`): Tüm varil ve kasa çeşitleri için %5 (5x), %3 (7x), %1 (10x) kademeli loot çarpanı ve ekstra malzeme/yiyecek paketleri.

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
