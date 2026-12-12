# Mods Klasörü (`v3.2.0`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **8 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.2.0` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.0.4` | `Insert` | **1.180** `I2.Loc` terimiyle tam Türkçe çeviri, `LegacyTextFontPolicy` ile slot/maliyet miktar rakamlarını (`Slot`, `ItemCostBox`, `BuildingUI_CostBox`, `UI_Cost`, `draggingText`) koruyan dinamik SDF font motoru, `PreloadAllItems` uyumlu özyinelemesiz başlangıç ve `0 B/frame` ayar önbelleği. |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.1.1` | `F8` | **%100 Saf ADD** varil/kasa ganimet sistemi, 4 katmanlı olasılık + Soft Pity ikramiyeleri (`+5x`/`+7x`/`+10x`), canlı ekran ölçümüyle (`BarrelUiLayoutMath`) çakışmasız yerleşen `Tab` ilerleme kartı, sağ üst **Toast UI**, önbellekli `CachedUiOptions` ve `0 B/frame`. |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.1.1` | `F6` | Kompakt ve saydam (`BarOpacity = 0.78`) `Screen-Space Overlay` yaratık can barları, `_canvasRect.rect` kenar kırpma koruması, RPG `DamageChipState`, tek geçişli SDF `Underlay`, `DestroyIfQuitting` doku temizliği ve `0 B/frame` takip. |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.0.3` | `F9` | Hikâye/sal/zemin korumalı (`HarvestSafetyClassifier`), sıfır `.rgd` kayıt mutasyonlu, `_cachedHarvestMask` & `CachedEnabled`/`CachedHarvestRange` önbellekli (`0 B/frame`), uyarlamalı `autoSize` HUD haplı ve co-op uyumlu (`[RSH\|1\|BREAK\|...]`) çevre hasadı. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.1.1` | `F7` | Üst-ortada `ResolveSafeCompassLayout` ile yan HUD'ları (`SeaChart_MinimapRoot`, `CompactHudBadge`, `TopRightToastStack`) koruyan Türkçe yönlü SDF pusula şeridi; co-op oyuncular, Sal histerezisi (`20 m / 16 m`), Alıcı hedefleri ve `SeaChart` pinleri (`0 B/frame`). |
| **[SeaChart](SeaChart/README.md)** | `com.mo4tal.raft.sea-chart` | `1.1.0` | `F10`, `M` | Araştırma Masasında yeşil `BingoMenuItem` ilerlemesi ve yüzde sıralamasıyla tam senkron **Denizci Parşömen Haritası**: `nearClipPlane=1.0f` yarı-3D izometrik minimap (`F10`), tam opak arka planlı Parşömen Harita (`M`) + tam kamera/alet/hotbar giriş izolasyonu, `MapViewportMath`, 12 özel pin ve `.chart` yan kaydı (`[RSM\|1\|...]`). |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.3.0` | — | Sıfır tahsisli `+N` birleştirici, `2.0x` zırhlı temel dayanıklılığı + sağ üst Toast uyarısı ve `InventoryHeaderLayoutMath` ile doğrudan kahverengi **"Envanter"** panelinin sağ üst başlığına sıfır çakışmayla yerleşen ekipman korumalı **Sırala (`Sort`)** butonu (`0 B/frame`). |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.3` | — | İstiflenebilir eşyalar için güvenli yığın artışı (`20 → 50`, `2.5x`, tavan `250`), `CachedEnabled`/`CachedLogModifiedSummary` önbellekli hızlı slot senkronizasyonu, `OnDestroy` temizliği ve `/stackstats` komutları. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
