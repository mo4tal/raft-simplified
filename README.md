# 🛶 Raft Simplified (`v3.1.1`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı; **tam Türkçe arayüz**, **Yarı-3D HUD Minimap & Parşömen Deniz Haritası (`SeaChart`)**, **sağ üst zengin geçici Toast bildirim kartları**, kompakt/şeffaf yaratık can barları ve vanilla estetiğine sadık oynanış iyileştirmeleri sunan **8 modluk** koleksiyon. Aynı mod dosyaları hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde birebir çalışır ve co-op odalarında senkron kalır.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#-kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [✨ v3.1.1 Yenilikleri](#-v311-yenilikleri) · [🎁 8 Mod & Kısayollar](#-8-mod-tek-bakışta) · [🗺️ SeaChart Haritası](#️-8-seachart-v101--yarı-3d-minimap-ve-parşömen-deniz-haritası-detaylar) · [📦 İndir](#-kurulum-rehberi-oyuncular-için) · [🪟 Windows](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modların-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & Kaldırma](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme--test)

> [!TIP]
> **Doğrudan indir (`v3.1.1`):** [`RaftSimplified-v3.1.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-Full.zip) *(ilk kurulum, önerilen)* · [`RaftSimplified-v3.1.1-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-ModOnly.zip) *(BepInEx zaten kuruluysa)* · [`SHA256SUMS-v3.1.1.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/SHA256SUMS-v3.1.1.txt) · [Sürüm notları](https://github.com/mo4tal/raft-simplified/releases/tag/v3.1.1)

---

## ✨ v3.1.1 Yenilikleri

| Alan | Ne Değişti? |
| :--- | :--- |
| 🛠️ **v3.1.1 Başlangıç Donması Düzeltmesi** | `SeaChart v1.0.1` ve `TurkishLocalization v1.0.3` içinde `Settings.Start()` sırasında `ItemManager.LoadAllItems()` postfix'inden `ItemManager.GetAllItems()` çağrılmasıyla oluşan sonsuz özyineleme (`StackOverflowException`) donması giderildi; doğrudan `allAvailableItems` alan okuması + yeniden-giriş kilidi ve kalıcı CI sözleşme testi eklendi. |
| 🗺️ **Yeni Mod: `SeaChart v1.0.1`** | Araştırma Masası'ndan açılıp üretilen (`2x VineGoo + 1x CopperIngot + 2x Feather + 4x Rope`) **Denizci Parşömen Haritası**: `15 Hz` Yarı-3D izometrik HUD Minimap (`F10`), tam ekran etkileşimli parşömen harita (`M`), keşif sisi, sal rotası, 2.5D sal kat planı, adalar, canlı Yarı-3D yakın plan ve `PlayerCompass` üst pusulasıyla senkron **12 özel pin**. |
| 🔔 **Sağ Üst Toast Bildirim UI (`BarrelLootBoost v3.1.0` + `RaftQoL v1.2.0`)** | Otomatik Konvoy kayıtları, ustalık seviyesi, evre/tarif açılışları, Tier 1–3 varil ikramiyeleri ve köpekbalığı saldırı uyarıları artık sol-alt sohbet penceresini doldurup kesilmiyor; sağ üstte oyunun ahşap/parşömen stiline tam uyumlu, 3 yuvalı, yüksek okunaklı **geçici bildirim kartlarında** gösteriliyor (`/barrelstats` komutları sohbette kalır). |
| ❤️ **Daha Kompakt & Saydam Can Barı (`MobHealthBar v1.1.0`)** | Barlar daha ince ve kompakt ölçülere çekildi (`128×10` standart / `188×13` Boss, `NearScale 0.96`, `FarScale 0.68`) ve `BarOpacity` (`0.78`) ile yumuşak şeffaflık kazandı. 72 ek gölge `TMP` nesnesi kaldırılıp tek geçişli SDF `Underlay` materyaline geçildi. |
| 🧭 **Pusula × Harita Pini Senkronu (`PlayerCompass v1.1.0`)** | `CompassExternalMarkerApi` ve `24` yuvalı havuz ile `SeaChart` haritasında konulan özel renkli/ikonlu pinler üst HUD pusulasında gösterilir ve `WorldShiftManager` dünya kaydırmalarında otomatik telafi edilir; dar ekran oranları için genişlik tavanı eklendi. |
| ⚡ **8 Mod Genelinde Derin Optimizasyon** | Sıcak kare döngülerinde `ConfigEntry.Value` kilitleri `Cached*` ayar yapılarıyla sıfırlandı (`MobHealthBar`, `PlayerCompass`, `RaftQoL`, `HarvestEverything`, `SeaChart`), atomik `.tmp`/`.bak` yan dosya kaydı ve uygulama kapanışında tam GPU/doku/materyal temizliği sağlandı. |
| 🇹🇷 **Tam Türkçe & Çekirdek Modlar** | `TurkishLocalization v1.0.3` (**1.179** vanilla + `SeaChart_Parchment` = `1.180` terim), `HarvestEverything v1.0.2` (önbellekli araç araması), `StackSizeBoost v1.3.2`, **425 otomatik test** (384 C# xUnit + 41 Python) ve **Windows ↔ Linux Proton** evrensel dağıtım paketi. |

---

## 🎁 8 Mod Tek Bakışta

| Mod | Sürüm | Varsayılan Kısayol | Kısaca |
| :--- | :---: | :---: | :--- |
| [`TurkishLocalization`](mods/TurkishLocalization/README.md) | `1.0.3` | `Insert` | Türkçe ↔ önceki dil anlık geçiş; tüm menü, HUD, eşya, blok ve hikâye metinleri Türkçe |
| [`MobHealthBar`](mods/MobHealthBar/README.md) | `1.1.0` | `F6` | Kompakt ve saydam yaratık can barlarını aç/kapat |
| [`PlayerCompass`](mods/PlayerCompass/README.md) | `1.1.0` | `F7` | Üst HUD pusulasını ve `SeaChart` pinlerini aç/kapat |
| [`BarrelLootBoost`](mods/BarrelLootBoost/README.md) | `3.1.0` | `F8` | Varil rehberi, `Tab` ilerleme kartı ve sağ üst Toast bildirim UI |
| [`HarvestEverything`](mods/HarvestEverything/README.md) | `1.0.2` | `F9` | Çevre hasadı kipini aç/kapat (güvenlik tuşu) |
| [`SeaChart`](mods/SeaChart/README.md) | `1.0.1` | `F10` / `M` | `F10`: Yarı-3D HUD Minimap menzil döngüsü (`90m/200m/420m/Gizli`) · `M`: Etkileşimli Parşömen Harita |
| [`RaftQoL`](mods/RaftQoL/README.md) | `1.2.0` | — | `+N` bildirim birleştirme, 2x zırh savunması (+ sağ üst Toast uyarısı), envanter **Sırala** butonu *(isteğe bağlı tuş: `InventorySortHotkey`)* |
| [`StackSizeBoost`](mods/StackSizeBoost/README.md) | `1.3.2` | — | Güvenli envanter & sandık yığın limitleri (`20 → 50`) |

> [!NOTE]
> **Kısayollar birbirleriyle çakışmaz.** Raft'ın kendi `F1–F11` / `Insert` işleyicileri yalnızca hile modunda (`Cheat.UseCheats`) çalıştığı için normal oyunda vanilla tuşlarla da çakışma olmaz. Tüm kısayollar sohbet yazarken veya tuş ataması yapılırken devre dışıdır ve `BepInEx/config/com.mo4tal.raft.*.cfg` dosyalarından değiştirilebilir. *(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilirsiniz.)*

---

### 🇹🇷 1. `TurkishLocalization` (`v1.0.3`) — Tam Türkçe Raft & Dinamik SDF Font Motoru ([Detaylar](mods/TurkishLocalization/README.md))

- **Tam `I2Languages` kapsamı (`SeaChart` dâhil):** Ana menü, ayarlar (Genel / Kontroller / Grafik / Ses), HUD ve etkileşim ipuçları, üretim menüsü, radar/alıcı, pil, görev eşyaları, **305 eşya** (`Item/SeaChart_Parchment` dâhil) ve **238 blok** için ad + açıklama, ayrıca **87 Not Defteri hikâye sayfası** (Radyo Kulesi'nden Utopia'ya). `{[ItemX]}` gibi yer tutucular ve `@` ayraçları birebir korunur.
- **Oyunun kendi dil menüsünde:** `Türkçe` (`tr`) doğrudan `LanguageSourceData` içine kaydedilir; **Ayarlar → Genel → Dil** listesinden seçilebilir. `Insert` ile oyun içinde anında Türkçe ↔ önceki dil geçişi yapılır.
- **Dinamik SDF font motoru (`FontFallbackManager`):** Raft'ın paketli dinamik Unicode fontlarını (`NotoSemiCondensedRussianRegular` / `Bold`) ve önbellekli dinamik SDF `TMP_FontAsset` yedeğini kullanır; `ç ğ ı İ ö ş ü` harflerinde Windows'ta da Proton'da da `□` oluşmaz. Eski `UI.Text` fontları yalnızca Türkçe aktifken yükseltilir, başka dile geçildiğinde **orijinal fontlar geri yüklenir**.
- **Kültür güvenliği:** `CultureInfo.CurrentCulture` **hiçbir işletim sistemi dilinde değiştirilmez** (Türkçe Windows dahil). `tr-TR` büyük harf dönüşümü (`i → İ`, `ı → I`) yalnızca ekrana çizilen yerelleştirilmiş başlıklara uygulanır; RichText etiketleri ve yer tutucular korunur. Eski `Localize` bileşeninin sızmasını engelleyen kök-nesne koruması vardır.
- **Kendi çevirini ekle:** `BepInEx/config/` altındaki UTF-8 `.tsv` / `.json` geçersiz kılma dosyalarıyla terimleri özelleştirebilirsiniz.

### 🛢️ 2. `BarrelLootBoost` (`v3.1.0`) — Saf ADD Ganimet, Sağ Üst Toast UI & Keskin Arayüz ([Detaylar](mods/BarrelLootBoost/README.md))

- **%100 Saf ADD:** Elle, basılı tutarak (`PickupChanneling`), kancayla (`Hook`) veya toplama ağıyla (`ItemCollector`) alınan her varil/kasa ganimeti vanilla değerin **üstüne** eklenir (`5` tahta + `+5` bonus = **`10`**). 4 katmanlı olasılık motoru, `+5x / +7x / +10x` Konvoy ikramiyeleri ve Soft Pity koruması korunur.
- **Yeni: Sağ Üst Zengin Geçici Toast Bildirimleri (`ToastNotificationQueue`):** Otomatik Konvoy seyir kayıtları (`UFUK-01..15`), ustalık seviyesi artışları, evre açılışları ve Tier 1/2/3 ikramiye bildirimleri artık sol-alt sohbet penceresine taşmaz (`MirrorAutomaticEventsToChat = false`). Sağ üst `F8` rozetinin hemen altında açılan, 9-dilimli ahşap/parşömen çerçeveli, antialias prosedürel kategori ikonlu (`ConvoyScroll`, `LegendaryStar`, `ArmorShield`, `StageCompass`, `SeaChartMap`, `MasteryBadge`) ve tek geçişli SDF `Underlay` gölgeli en fazla **3 geçici kart** üzerinden %100 okunur biçimde gösterilir. `/barrelstats` sohbet komutları eskisi gibi sohbette çalışır.
- **Paylaşımlı Bildirim Köprüsü (`EnqueueExternalToast`):** `RaftQoL` (köpekbalığı saldırı uyarısı) ve `SeaChart` (tarif öğrenildi / harita üretildi) otomatik bildirimleri de bu sağ üst Toast yığınına aktarılır.
- **Yeni tasarım & Atomik Kayıt:** Sağ üstte kompakt `F8` ahşap kapsül rozeti, envanterde (`Tab`) `416×306` **Sal İlerlemesi & Ufuk Konvoyu** kartı (`0 B/kare`), `File.Replace` + `.bak` Proton/exFAT uyumlu atomik `.tsv` kaydı ve kapanışta tam doku temizliği (`ReleaseAll`).
- **Doğal Türkçe & Saf ASCII Ağ Eşliği:** 15 seviye unvanı, rehber metinleri ve 15 bölümlük **Ufuk Konvoyu** seyir defteri doğal Türkçe; ağ paketleri (`[RSG|1|...]`) geriye dönük uyumlu **saf ASCII** kalır.

### ❤️ 3. `MobHealthBar` (`v1.1.0`) — Kompakt & Saydam RPG × Vanilla Yaratık Can Barı ([Detaylar](mods/MobHealthBar/README.md))

- **Daha küçük, şeffaf ve net:** Kullanıcı geri bildirimiyle standart barlar (`128×10 px`, önceki `144×13`), Boss/Alfa barları (`188×13 px`) daha zarif ölçülere küçültüldü; ayarlanabilir **`BarOpacity = 0.78`** (çerçeve/dolgu/gölge uyumlu saydamlık) ve daha ince mesafe ölçekleri (`NearScale = 0.96`, `FarScale = 0.68`) ile görüş alanı ferahlatıldı.
- **Her mesafede net + 72 Bileşen Tasarrufu:** Dünya uzayı kanvas yerine `1920×1080` referanslı **Screen-Space Overlay** + yarım piksel hizalama; `v1.1.0`'da 3 ek gölge TMP nesnesi tek geçişli SDF `Underlay` materyaliyle değiştirilerek widget havuzundan 72 TMP bileşeni kaldırıldı.
- **RPG gecikmeli hasar izi:** Ana bar anında düşer, fildişi/altın iz `~0.22 sn` tutunup yumuşakça kayar; isteğe bağlı `-15` darbe göstergesi ve Boss/Alfa altın çerçeve.
- **Host & Client uyumlu, `0 B/frame`:** `CachedMobHudSettings` ile kare içi `ConfigEntry.Value` kilidi sıfırlandı; `LastRawPetTag` önbelleği, kirli konum/ölçek/alfa kontrolleri ve kapanışta GPU kaynak temizliği eklendi.

### 🪓 4. `HarvestEverything` (`v1.0.2`) — Hikâye ve Sal Güvenli Çevre Hasadı ([Detaylar](mods/HarvestEverything/README.md))

- **Sıfırdan (clean-room) yazıldı:** Ada çevresindeki dekoratif ağaç, çalı, kaya, kasa, varil, çit, hurda ve enkazı **Balta (`Axe.OnAxeHit`)**, **Pala (`Machete.OnMeleeHit`)**, **Kürek (`Shovel.DigDown`)** ve su altında **Kanca (`Hook.HandleGathering`)** ile 2–8 vuruşta kırıp malzeme türüne uygun kaynak (`Plank`, `Stone`, `Scrap`, `MetalOre`, tohum/meyve…) kazandırır.
- **Kesin koruma matrisi (`HarvestSafetyClassifier`):** Oyuncunun salı ve tüm blokları/makineleri, oyuncular, yaratıklar, araçlar, ada zemini (`Terrain`) ve hikâye nesneleri (görev eşyaları, notlar, bulmacalar, kart okuyucular, asansörler, NPC'ler) **asla kırılmaz** (`ProtectStoryObjects = true`).
- **`v1.0.2` Optimizasyonu & Kayıt Güvenliği:** `CachedEnabled`, `CachedHarvestRange` ve `UniqueIndex` tabanlı alet eşleştirme önbelleğiyle `Update` içinde sıfır ek tahsis. `Landmark.landmarkItems` değiştirilmez, `.rgd` kaydına dokunulmaz.
- **Co-op:** Host ve client kendi aletleriyle hasat yapar; isteğe bağlı `SyncPropBreakInMultiplayer` ile kırılan nesneler ayrı bir ASCII protokolüyle (`[RSH|1|BREAK|...]`) eşlenir. `F9` ile inşa sırasında anında güvenli kipe geçilir.

### 🧭 5. `PlayerCompass` (`v1.1.0`) — Üst HUD Pusulası, Dinamik Hedefler & Harita Pinleri ([Detaylar](mods/PlayerCompass/README.md))

- **Keskin SDF pusula şeridi:** Üst ortada `15°` + `5°` kadranlı kayar şerit, anlık derece (`0..359`) ve Türkçe yönler (`K, KD, D, GD, G, GB, B, KB`; istenirse İngilizce). `800p` Steam Deck'ten `4K`'ya ve ultra dar ekranlara (`ResolveSafeCompassWidth`) tam uyumlu.
- **Hedef işaretleri + Yeni `SeaChart` Pin Köprüsü:** **Co-op arkadaşları** (ad + mesafe), **Sal** işareti (çift eşikli histerezis: `20 m` görün / `16 m` gizle), aktif **Alıcı (`Reciever`)** radar sinyali ve `SeaChart` üzerinden eklenen özel renkli/ikonlu **Harita Pinleri** (`CompassExternalMarkerApi` + `PinFlag`, `PinAnchor`, `PinWarning`, `PinStar` ikonları).
- **`0 B/frame`:** `24` yuvalı hedef havuzu, `CachedCompassSettings`, kirli `LastX`/`Alpha`/`Tint` kontrolleri ve `WorldShiftManager.ResetToCenter` dünya kaydırmasında harita pinleriyle ortak koordinat telafisi.

### 🛡️ 6. `RaftQoL` (`v1.2.0`) — Bildirim Birleştirici, 2x Zırh, Toast Uyarısı & Envanter Sırala ([Detaylar](mods/RaftQoL/README.md))

- `+1 +1 +1` toplama bildirimlerini aktif vanilla satırında tek `+N` olarak birleştirir (sabit tampon, sıfır tahsis).
- Zırhlı / güçlendirilmiş temeller saldırı altında **tam `2.0x`** efektif cana sahiptir (kesirli hasar biriktirici, `.rgd` alanı kirletilmez) ve köpekbalığı saldırı uyarısını `BarrelLootBoost` sağ üst **Toast UI** köprüsü üzerinden net uyarı kartı olarak gösterir (`MirrorAttackAlertsToChat = false`).
- Oyuncu envanterine (`Tab`) ekipmana ve hotbar'a dokunmayan vanilla **Sırala** butonu eklenir. `v1.2.0`'da `CachedSortRuntimeOptions`, `!KeybindInterface.AssigningKey` kısayol koruması, paketli `Noto` font önceliği (Linux/Proton uyumu) ve kapanışta kaynak temizliği eklendi.

### 📦 7. `StackSizeBoost` (`v1.3.2`) — Güvenli Yığın Limitleri ([Detaylar](mods/StackSizeBoost/README.md))

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Oklar ve mühimmat |
| `1` | **`1`** _(korunur)_ | Aletler, silahlar, ekipman, sırt çantaları, piller, mataralar, planlar |

- Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help`; gereksiz sahne taraması yapmayan hızlı slot senkronizasyonu ve `RaftQoL` **Sırala** motoruyla tam uyum.

### 🗺️ 8. `SeaChart` (`v1.0.1`) — Yarı-3D HUD Minimap ve Etkileşimli Parşömen Deniz Haritası ([Detaylar](mods/SeaChart/README.md))

- **Oyun konseptine uygun doğal ilerleme (Başta değil, Bakır aşamasında):** Oyunun en başlarında açık değildir. **Araştırma Masası'nda** **2x Asma Yapışkanı (`VineGoo`) + 1x Bakır Külçe (`CopperIngot`) + 2x Tüy (`Feather`) + 4x İp (`Rope`)** ile öğrenilir; ardından **`Tab` → Navigasyon (`Navigation`)** sekmesinden bir kez üretilip (`envanter slotu kaplamadan`) kalıcı olarak açılır (`RequireResearchAndCraft = true`, Yaratıcı modda otomatik açık).
- **Entegre Yarı-3D HUD Minimap (`F10`):**
  - `Semi3DReliefRenderer`: `camera.enabled = false` disipliniyle yalnızca belirlenen hızda (`15 Hz` varsayılan) manuel `Camera.Render()` çalıştırır; su/gölge/UI/el katmanlarını dışlayarak adaları, çok katlı 3D sal yapısını ve co-op oyuncuları net izometrik açıyla çizer.
  - Pirinç/parşömen dairesel çerçeve içinde dönen `K / D / G / B` kerteriz halkası, gerçek sahne rüzgârı (`Streamer`) yön oku, co-op arkadaş işaretleri, aktif `Reciever` sinyalleri, kenar-kıstırmalı pin okları ve **`F10`** ile `Yakın 90m → Orta 200m → Geniş 420m → Gizli` döngüsü.
- **Tam Ekran Etkileşimli Parşömen Harita (`M` / `Esc`):**
  - Yıpranmış parşömen rulosu temalı tam ekran harita: fare ile sürükleyip kaydırma (`pan`) ve tekerlekle kesintisiz yakınlaştırma (`40m..3500m`).
  - İki görünüm modu: **`128×128` bit-paketlenmiş Keşif Sisi** + `256` adımlı **Sal Seyir İzi** + olay-tabanlı **2.5D Sal Kat Planı** (`BlockCreator` izlemeli) + keşfedilen **Adalar & Aktif Alıcı Noktaları** gösteren **Stratejik Harita**; veya 360° döndürülebilen canlı **Yarı-3D İzometrik Yakın Plan**.
  - Haritada sol tıkla **en fazla `12` özel renkli (`6 renk`) & ikonlu (`6 ikon`) pin** ekleyip adlandırabilir, sağ tıkla odaklanıp/silebilir ve tek tıkla **Üst Pusulada (`PlayerCompass`) Göster/Gizle** yapabilirsiniz.
- **Kayıt & Co-op Güvenliği:** `double` kesinlikli koordinatlar `WorldShiftManager.ResetToCenter` ve `ChunkManager.DelayedShift` (`0.18s`) kaymalarına karşı korunur. `.rgd` kayıt dosyasına ve vanilla P2P RPC paketlerine `24701` sanal indeksi sızdırılmaz; tüm veriler `[RSM|1|...]` saf ASCII protokolüyle paylaşılır ve `.chart` yan dosyasına atomik `.tmp`/`.bak` düzeniyle yazılır.

---

## 📦 Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!** Doğrudan **[v3.1.1 sürüm sayfasından](https://github.com/mo4tal/raft-simplified/releases/tag/v3.1.1)** hazır `.zip` paketini indirip kurabilirsiniz.

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır; bu yüzden **iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. v3.1.1 sürüm sayfasını aç"] --> B{"BepInEx 5 zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum (emin değilsen bunu seç)" --> C["İndir: RaftSimplified-v3.1.1-Full.zip (BepInEx 5 + 8 Mod + Kurucular)"]
    B -- "Evet (yalnızca güncelleme)" --> D["İndir: RaftSimplified-v3.1.1-ModOnly.zip (8 Mod DLL'i + Kurucular)"]
    C --> E{"İşletim sistemin?"}
    D --> E
    E -- "Windows" --> F["ZIP'i çıkar, KUR-WINDOWS.bat çift tıkla (Başlatma Seçeneği GEREKMEZ)"]
    E -- "Linux / Steam Deck" --> G["ZIP'i çıkar, bash install-linux.sh çalıştır + Başlatma Seçeneği ekle"]
    F --> H["Steam'den Raft'ı başlat"]
    G --> H
```

| Paket | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **[`RaftSimplified-v3.1.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-Full.zip)** *(Önerilen)* | **İlk kez kuranlar** (Windows ve Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + 8 mod DLL'i + `BepInEx.cfg` yaşam döngüsü zırhı + tek tık kurucular + `KURULUM-*.txt` + `SHA256SUMS.txt` |
| **[`RaftSimplified-v3.1.1-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-ModOnly.zip)** | Zaten `BepInEx 5` kurulu olanlar / önceki sürümden güncelleyenler | Yalnızca 8 mod DLL'i + `BepInEx.cfg` zırhı + kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

> [!IMPORTANT]
> İndirdiğiniz dosyayı doğrulamak için [`SHA256SUMS-v3.1.1.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/SHA256SUMS-v3.1.1.txt) kullanın: Linux'ta `sha256sum -c SHA256SUMS-v3.1.1.txt`, Windows PowerShell'de `Get-FileHash .\RaftSimplified-v3.1.1-Full.zip -Algorithm SHA256`.

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[`RaftSimplified-v3.1.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-Full.zip)** dosyasını indirin.
2. ZIP'e **sağ tıklayın → "Tümünü Ayıkla..."** ile bir klasöre çıkarın *(ZIP içinden doğrudan `.bat` çalıştırmayın)*.
3. Çıkan klasördeki **`KUR-WINDOWS.bat`** dosyasına **çift tıklayın**.
   - SmartScreen *"Windows kişisel bilgisayarınızı korudu"* derse: **`Ek bilgi`** → **`Yine de çalıştır`**.
   - Kurucu Steam/Raft klasörünü tüm disklerde otomatik bulur, kayıtlarınızı `Belgeler\RaftSimplified-Backups\` altına yedekler, 8 modu kurar ve kurulumu doğrular.
4. **Steam'den Raft'ı normal şekilde başlatın!** Dil menüsünden `Türkçe`'yi seçin veya oyunda `Insert`'e basın.

> [!NOTE]
> Windows'ta Steam **Başlatma Seçenekleri** alanına hiçbir şey yazmanız **gerekmez**.

<details>
<summary><b>Yöntem 2 — Windows Manuel Kurulum (sürükle-bırak)</b></summary>

1. *(Önerilen)* `Win + R` → `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User` klasörünü yedekleyin.
2. Steam → **Raft → Sağ Tık → Yönet → Yerel dosyalara göz at**.
3. ZIP içindeki **`winhttp.dll`**, **`doorstop_config.ini`**, **`.doorstop_version`** ve **`BepInEx`** klasörünü doğrudan **`Raft.exe`'nin yanına** bırakın.
4. Steam'den Raft'ı başlatın.

</details>

---

## 🐧 Linux / Steam Proton / Steam Deck Kurulumu

1. **[`RaftSimplified-v3.1.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.1.1/RaftSimplified-v3.1.1-Full.zip)** dosyasını indirip bir klasöre çıkarın.
2. O klasörde terminal açın *(Steam Deck: Masaüstü Modu → Konsole)* ve çalıştırın:
   ```bash
   bash install-linux.sh
   ```
   Native Steam, Flatpak Steam, ikinci diskler ve Steam Deck SD kartı otomatik bulunur; Proton kayıtlarınız `~/.local/share/raft-simplified/backups/` altına yedeklenir.
3. **Zorunlu son adım (yalnızca Linux / Proton / Steam Deck):** Steam → **Raft → Sağ Tık → Özellikler → Genel → Başlatma Seçenekleri** alanına yapıştırın:
   ```text
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```

---

## 📁 Kurulum Sonrası Klasör Görünümü

```text
Raft/                                          ◀── Raft.exe'nin bulunduğu ana klasör
├── Raft.exe
├── winhttp.dll                                ◀── BepInEx yükleyicisi (Full paketten gelir)
├── doorstop_config.ini
└── BepInEx/
    ├── core/
    │   └── BepInEx.dll
    ├── plugins/
    │   └── RaftSimplified/
    │       ├── TurkishLocalization.dll        ◀── Tam Türkçe + SDF font motoru (Insert)
    │       ├── BarrelLootBoost.dll            ◀── Saf ADD varil loot + Sağ Üst Toast UI (F8)
    │       ├── MobHealthBar.dll               ◀── Kompakt & saydam yaratık can barları (F6)
    │       ├── HarvestEverything.dll          ◀── Güvenli çevre hasadı (F9)
    │       ├── PlayerCompass.dll              ◀── Üst HUD pusulası + harita pinleri (F7)
    │       ├── SeaChart.dll                   ◀── Yarı-3D minimap (F10) & Parşömen Harita (M)
    │       ├── RaftQoL.dll                    ◀── +N bildirim + 2x zırh + Sırala
    │       └── StackSizeBoost.dll             ◀── Yığın limiti (20 -> 50)
    ├── config/
    │   ├── BepInEx.cfg                        ◀── HideManagerGameObject = true zırhı
    │   └── com.mo4tal.raft.*.cfg              ◀── Her modun ayarları (ilk açılışta oluşur)
    └── LogOutput.log
```

---

## ✅ Modların Çalıştığını 30 Saniyede Doğrula

Oyunu bir kez açtıktan sonra `Raft/BepInEx/LogOutput.log` içinde 8 modun yüklendiğini görmelisiniz:

```text
[Info   :   BepInEx] Loading [TurkishLocalization 1.0.3]
[Info   :   BepInEx] Loading [BarrelLootBoost 3.1.0]
[Info   :   BepInEx] Loading [HarvestEverything 1.0.2]
[Info   :   BepInEx] Loading [MobHealthBar 1.1.0]
[Info   :   BepInEx] Loading [PlayerCompass 1.1.0]
[Info   :   BepInEx] Loading [SeaChart 1.0.1]
[Info   :   BepInEx] Loading [RaftQoL 1.2.0]
[Info   :   BepInEx] Loading [StackSizeBoost 1.3.2]
[Message:   BepInEx] Chainloader startup complete
```

Ardından oyunda: `Insert` → menüler Türkçe olur · `F7` → üstte pusula · `F6` → yaratık can barları · `F8` → sağ üst varil rozeti · `F9` → çevre hasadı kipi · Araştırma Masası'ndan açıp ürettikten sonra `F10` → yarı-3D minimap & `M` → tam ekran parşömen harita.

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada oynayabilir. **Tüm oyuncular aynı `v3.1.1` paketini ve aynı `.cfg` oranlarını kullanmalıdır.**

| Mod | Senkron Davranışı |
| :--- | :--- |
| `TurkishLocalization`, `MobHealthBar`, `PlayerCompass` | Tamamen yerel (yalnızca senin ekranın); karşı tarafın modu olmasa da sorun çıkarmaz. |
| `BarrelLootBoost`, `RaftQoL` | Ortak Evre, Konvoy kayıtları, Efsanevi ganimet ve sal savunma uyarıları saf ASCII `[RSG|1|...]` paketleriyle tüm ekibe duyurulur. |
| `SeaChart` | Tarif öğrenme, harita üretimi ve pin ekleme/silme olayları vanilla RPC yerine saf ASCII `[RSM|1|...]` protokolüyle senkronlanır; `.rgd` kayıtlarına dokunmaz. |
| `HarvestEverything` | Herkes kendi aletiyle hasat eder; isteğe bağlı `SyncPropBreakInMultiplayer` ile `[RSH|1|BREAK|...]` paketleri kırılan nesneleri eşler. |
| `StackSizeBoost` | Yığın limitleri herkeste aynı olmalı (aynı `.cfg`); farklı oranlar envanter tutarsızlığına yol açabilir. |

Ayrıntılar: [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md)

---

## ⚙️ Ayarlar, Kaldırma ve Sorun Giderme

- **Ayarlar:** `Raft/BepInEx/config/com.mo4tal.raft.<mod>.cfg` (ilk açılıştan sonra oluşur). Kısayollar, olasılıklar, çarpanlar ve aç/kapa anahtarları buradan değiştirilir.
- **Kaldırma (vanilla'ya dönüş):** Windows'ta `KALDIR-WINDOWS.bat`, Linux'ta `bash install-linux.sh --uninstall` *(`--full-uninstall` BepInEx'i de kaldırır; ayarlarınız korunur)*.
- **Modlar yüklenmiyor (Linux):** Başlatma Seçeneği'nin birebir `WINEDLLOVERRIDES="winhttp=n,b" %command%` olduğundan emin olun.
- **"BepInEx çekirdeği eksik" hatası:** İlk kurulumda `ModOnly` yerine `Full` paketini indirin.
- **Kutu `□` karakterleri:** `TurkishLocalization.dll`'in `plugins/RaftSimplified/` içinde olduğundan emin olun; diğer modlar o yokken otomatik ASCII'ye düşer.

---

## 🛠️ Geliştiriciler İçin (Kaynaktan Derleme & Test)

```bash
# 1. Ortam sağlık kontrolü
make doctor

# 2. 8 modu Release derle (0 uyarı / 0 hata) ve 425 otomatik testi çalıştır
make build
make test

# 3. Yerel kurulum (önce kayıt yedeği)
make backup-saves && make deploy

# 4. v3.1.1 Full + ModOnly Release ZIP'leri + SHA256SUMS
make pack-release VERSION=3.1.1
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` ile doğrulanmış sınıf, metod ve kanca haritası (`I2.Loc`, `AI_NetworkBehaviour`, hasat, pusula ve `SeaChart` dâhil)
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi, mod yaşam döngüsü ve paketleme akışı
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — 425 otomatik test, kısayol matrisi ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
