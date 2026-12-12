# Mods Klasörü (`v3.3.0`)

Bu klasör, **Raft** (`Unity 2021.3.45f2 Mono`) için hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı `.dll` ikilileriyle çalışan **9 bağımsız BepInEx 5 + HarmonyX** modunu içerir.

## Mevcut Modlar (`v3.3.0` Koleksiyonu)

| Mod | Plugin GUID | Sürüm | Kısayol | Özet |
| :--- | :--- | :---: | :---: | :--- |
| **[TurkishLocalization](TurkishLocalization/README.md)** | `com.mo4tal.raft.turkish-localization` | `1.1.0` | `Insert` | Tüm `I2Languages` metin terimleri (**`1.838`** aktif girdi, seslendirme/NPC diyalog altyazıları `Story/*` dâhil) ile %100 Türkçe çeviri, `LegacyTextFontPolicy` + `Text.set_text` koruması (boş `UI.Text` nesnelerini vanilla fonta kilitlemeden dar slot/maliyet rakamlarını korur), ahşap tabela (`TextWriterObject`) font desteği, inceltilmiş `ÂâÎîÛû` glif ön ısıtması ve `Cached*` ayar önbelleği (`0 B/frame`). |
| **[CrewStatusHud](CrewStatusHud/README.md)** | `com.mo4tal.raft.crew-status-hud` | `1.0.0` | `F11` | Vanilla Raft ahşap/parşömen stilinde co-op ekip arkadaşlarının baş üstü durum barları (`Can + Bonus Can + RPG hasar izi`, `%15` kritik çentik, `Susuzluk & Açlık`, bağlamsal `Oksijen/Nefes`, baygın kurtarma göstergesi), saf ASCII `[RSC\|1\|...]` adaptif delta protokolü, vanilla bulanık `playerNameTextMesh` gizleme/geri yükleme, `CrewStatusExternalApi` köprüsü ve `0 B/frame` havuz. |
| **[BarrelLootBoost](BarrelLootBoost/README.md)** | `com.mo4tal.raft.barrel-loot-boost` | `3.1.2` | `F8` | **%100 Saf ADD** varil/kasa ganimet sistemi, 4 katmanlı olasılık + Soft Pity ikramiyeleri (`+5x`/`+7x`/`+10x`), `BarrelUiLayoutMath` uyarlamalı `Tab` ilerleme kartı, sağ üst **Toast UI**, `SeaChart` modal & `Dialogue_UI` altyazı gizleme/duraklatma uyumu, hizalanmış Türkçe terimler (`Varuna Noktası`), `O(1)` `[RSG\|1\|...]` çıkışı ve `0 B/frame`. |
| **[MobHealthBar](MobHealthBar/README.md)** | `com.mo4tal.raft.mob-health-bar` | `1.1.2` | `F6` | Kompakt ve saydam (`BarOpacity = 0.78`) `Screen-Space Overlay` yaratık can barları, `TurkishLocalization` ile hizalanmış yaratık kataloğu (`Çığlıkçı Kuş`, `Sinsi Sıçan`), `_canvasRect.rect` kenar kırpma koruması, RPG `DamageChipState`, tek geçişli SDF `Underlay`, `DestroyIfQuitting` doku temizliği ve `0 B/frame` takip. |
| **[HarvestEverything](HarvestEverything/README.md)** | `com.mo4tal.raft.harvest-everything` | `1.0.4` | `F9` | Hikâye/sal/zemin korumalı (`HarvestSafetyClassifier`), sıfır `.rgd` kayıt mutasyonlu, `_cachedHarvestMask` & `CachedShowCrosshairIndicator` önbellekli (`0 B/frame`), `SeaChart` modal & `Dialogue_UI` altyazılarıyla çakışmayan `autoSize` HUD haplı ve `O(1)` `[RSH\|1\|BREAK\|...]` co-op senkronlu çevre hasadı. |
| **[PlayerCompass](PlayerCompass/README.md)** | `com.mo4tal.raft.player-compass` | `1.1.2` | `F7` | Üst-ortada `ResolveSafeCompassLayout` ile yan HUD'ları (`SeaChart_MinimapRoot`, `CompactHudBadge`, `TopRightToastStack`) koruyan Türkçe yönlü SDF pusula şeridi; co-op oyuncular, `CrewStatusExternalApi` baygın/kritik uyarı köprüsü (`⚠`), Sal histerezisi (`20 m / 16 m`), Alıcı hedefleri ve `SeaChart` pinleri (`0 B/frame`). |
| **[SeaChart](SeaChart/README.md)** | `com.mo4tal.raft.sea-chart` | `1.2.0` | `F10`, `M` | Araştırma Masası (`2x Yosun Yapışkanı + 1x Bakır Külçe + 2x Tüy + 4x Halat`) ile senkron **Denizci Parşömen Haritası**: ahşap/parşömen çerçeveli `256×256` SDF dinamik HUD minimap (`F10`), günün saatine duyarlı kayan deniz dokusu (`AzureSkyController`), bakış konisi & `Raft.Velocity` sürüklenme oku, `Reciever` radar noktaları, `CrewStatusExternalApi` acil durum köprüsü, tam opak Parşömen Harita (`M`) ve `.chart` yan kaydı (`[RSM\|1\|...]`). |
| **[RaftQoL](RaftQoL/README.md)** | `com.mo4tal.raft.raft-qol` | `1.3.1` | — | Sıfır tahsisli `+N` birleştirici, `2.0x` zırhlı temel dayanıklılığı + `O(1)` `[RSG\|1\|...]` çıkışı, `InventoryHeaderLayoutMath` ile doğrudan **"Envanter"** panelinin sağ üst başlığına yerleşen ekipman korumalı **Sırala (`Sort`)** butonu, tam önbellekli `SortButtonOffsetX/Y` ve `IsMapModalOpen` / `Dialogue_UI` çakışmasızlık koruması (`0 B/frame`). |
| **[StackSizeBoost](StackSizeBoost/README.md)** | `com.mo4tal.raft.stack-size-boost` | `1.3.4` | — | İstiflenebilir eşyalar için güvenli yığın artışı (`20 → 50`, `2.5x`, tavan `250`), `CachedEnabled`/`CachedLogModifiedSummary` önbellekli hızlı slot senkronizasyonu, `OnDestroy` temizliği ve `/stackstats` komutları. |

## Yeni Mod Oluşturma

Yeni bir BepInEx 5 + HarmonyX mod iskeleti oluşturmak için proje kökünden şu komutu çalıştırın:

```bash
make new-mod NAME=OrnekMod
# veya doğrudan:
python3 scripts/new-mod.py OrnekMod --description "Kısa mod açıklaması"
```

Önizleme yapmak (dosya yazmadan kontrol etmek) için `--dry-run` bayrağını kullanın.
Her mod kendi alt klasöründe (`mods/<ModAdi>/`) yaşar ve kökteki [Directory.Build.props](../Directory.Build.props) ayarlarını otomatik miras alır.
