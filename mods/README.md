# Mods Klasörü

Bu klasör bağımsız BepInEx 5 + HarmonyX Raft modlarını içerir.

## Mevcut Modlar
- **[BarrelLootBoost](BarrelLootBoost/README.md)** (`com.mo4tal.raft.barrel-loot-boost`, `v2.0.0`): Saf **ADD** (vanilla loot üzerine ekleme) mimarisiyle çalışan varil/kasa ganimet sistemi; her varilde bağımsız olasılıklı 4 yeni eşya katmanı + Soft Pity korumalı kademeli ikramiyeler (`+5x` / `+7x` / `+10x`), **15 seviyeli (`Evre 0..4` × `Derece I..III`) komutsuz ilerleme rehberi**, **15 bölümlük Ufuk Konvoyu Lore hikâyesi** ve vanilla uyumlu ASCII Türkçe kişisel/global durum arayüzü.
- **[RaftQoL](RaftQoL/README.md)** (`com.mo4tal.raft.raft-qol`, `v1.0.0`): Genel eşya toplama bildirimlerini (`+1 +1 +1` → tek satırda `+N`) gerçek zamanlı birleştirici, zırhlandırılmış ve sağlam ahşap sal zeminleri için saldırı altında **tam `2.0x` dayanıklılık** + soğumalı global saldırı uyarısı ve oyuncu envanteri (`Tab`) için sıfır kayıplı vanilla **Sırala (`Sort`)** butonu.
- **[StackSizeBoost](StackSizeBoost/README.md)** (`com.mo4tal.raft.stack-size-boost`, `v1.2.0`): Envanter ve sandık istif limitlerini güvenli şekilde artırır (`20 -> 50` vb.), canlı slot senkronizasyonu, ASCII Türkçe oyun içi `/stackstats` & `/stackstats reload` komutları sunar; alet, ekipman ve planları korur.

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
