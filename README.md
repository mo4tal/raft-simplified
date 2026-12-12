# 🛶 Raft Simplified (`v3.2.0`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı; **tam Türkçe arayüz**, **Yarı-3D HUD Minimap & Parşömen Deniz Haritası (`SeaChart`)**, **sağ üst zengin geçici Toast bildirim kartları**, kompakt/şeffaf yaratık can barları ve vanilla estetiğine sadık oynanış iyileştirmeleri sunan **8 modluk** koleksiyon. Aynı mod dosyaları hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde birebir çalışır ve co-op odalarında senkron kalır.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#-kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [✨ v3.2.0 Yenilikleri](#-v320-yenilikleri) · [🎁 8 Mod & Kısayollar](#-8-mod-tek-bakışta) · [🗺️ SeaChart Haritası](#️-8-seachart-v110--yarı-3d-minimap-ve-etkileşimli-parşömen-deniz-haritası-detaylar) · [📦 İndir](#-kurulum-rehberi-oyuncular-için) · [🪟 Windows](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modların-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & Kaldırma](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme--test)

> [!TIP]
> **Doğrudan indir (`v3.2.0`):** [`RaftSimplified-v3.2.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-Full.zip) *(ilk kurulum, önerilen)* · [`RaftSimplified-v3.2.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-ModOnly.zip) *(BepInEx zaten kuruluysa)* · [`SHA256SUMS-v3.2.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/SHA256SUMS-v3.2.0.txt) · [Sürüm notları](https://github.com/mo4tal/raft-simplified/releases/tag/v3.2.0)

---

## ✨ v3.2.0 Yenilikleri

| Alan | Ne Değişti? |
| :--- | :--- |
| 🔢 **Sandık & Envanter Miktar Yazıları (`TurkishLocalization v1.0.4`)** | Türkçe aktifken sandık, envanter, hotbar, sürüklenen yığın ve üretim maliyet kutularındaki sayıların kaybolma hatası kökten giderildi: `LegacyTextFontPolicy` + `FontFallbackManager` slot/sayaç/maliyet alanlarının dar kutularını (`Slot`, `ItemCostBox.costLabel`, `BuildingUI_CostBox.label`, `UI_Cost.amount`, `Inventory.draggingText`, `SelectedRecipeBox.craftAmountText`) orijinal vanilla fontlarında korur ve `VerticalWrapMode.Truncate` kırpılmasını önler; `PreloadAllItems` sonrası yeniden yerelleştirme eklendi ve `GetAllItems()` tekrar-girişi kaldırıldı. |
| ↕️ **Envanter İçi Sırala Butonu & Uyarlamalı Düzen (`RaftQoL v1.3.0` + `BarrelLootBoost v3.1.1`)** | Oyuncu envanterindeki **Sırala (`[↓≡]`)** butonu artık dev `PlayerInventory` kökü yerine doğrudan gerçek kahverengi **"Envanter"** panelini ebeveyn alır ve tıpkı sandıklardaki **"Depo"** butonu gibi başlık barının sağ üstüne (`InventoryHeaderLayoutMath`) sıfır çakışmayla yerleşir. Tüm HUD/panel konum matematiği (`BarrelUiLayoutMath`, `PlayerCompass.ResolveSafeCompassLayout`, `MobHealthBar` kenar kırpma, `HarvestEverything` pill boyutlama) `4:3`, `16:10` Steam Deck, `16:9` ve `21:9` / `32:9` ekranlara uyarlanır. |
| 🧪 **Araştırma Masası Senkronu (`SeaChart v1.1.0`)** | `SeaChart_Parchment` (`24701`) artık Araştırma Masası açılışında (`Inventory_ResearchTable.CreateMenuItems`, `SetTable`, `Research`) ve kayıt geri yüklemesinde (`RGD_ResearchTableWorld.RestoreResearchTableWorld`) vanilla `BingoMenuItem` yeşil çerçeveleriyle (`2x VineGoo + 1x CopperIngot + 2x Feather + 4x Rope`), yüzde sıralamasıyla (`SortMenuItems`) ve **`Öğren`** buton geçişiyle tam senkron çalışır; `ItemInstance_Equipment.equipType` HarmonyX yansıma uyarısı `slotType` düzeltmesiyle ortadan kaldırıldı. |
| 🗺️ **`M` Harita Arka Planı, Yarı-3D Kabartma & Kontrol İzolasyonu (`SeaChart v1.1.0`)** | Tam ekran Parşömen Harita (`M`) açıldığında arkası artık tamamen opak koyu parşömen kağıdı + koordinat ızgarasıyla kaplanır; `Semi3DReliefRenderer` kamerası `nearClipPlane = 1.0f`, `24-bit` derinlik tamponu + `GL.Clear` ve gerçek arazi katmanlarıyla (`LayerMasks.MASK_GroundMask*` + `(1 << 0)`) adaları ve salı net çizer. Harita açıkken fare/scroll/tuşlar `MouseLook`, `Hotbar`, `Player` ve eldeki aletlere (`UsableTool`, `Axe`, `FishingRod`, `BlockCreator`, `Throwable`) sızmaz; piksel ↔ `1920×1080` CanvasScaler dönüşümü (`MapViewportMath`) kusursuz hizalanır. |
| ⚡ **8 Modda `0 B/frame` & Linux/Windows Eşliği + `552` Test** | 8 modun tamamında kare içi `ConfigEntry.Value` erişimleri `Cached*` yapılarıyla sıfırlandı, kapatma anında GPU/procedural varlık temizliği (`OnDestroy`) garantilendi ve **159** Reflection/Harmony target `Assembly-CSharp.dll` ikili doğrulaması dâhil **552 otomatik test** (504 C# xUnit + 48 Python) ile doğrulandı. |

---

## 🎁 8 Mod Tek Bakışta

| Mod | Sürüm | Varsayılan Kısayol | Kısaca |
| :--- | :---: | :---: | :--- |
| [`TurkishLocalization`](mods/TurkishLocalization/README.md) | `1.0.4` | `Insert` | Türkçe ↔ önceki dil anlık geçiş; menü/eşya/hikâye çevirisi ve slot miktar sayısı koruması |
| [`MobHealthBar`](mods/MobHealthBar/README.md) | `1.1.1` | `F6` | Kompakt ve saydam yaratık can barlarını aç/kapat (kenar kırpma korumalı) |
| [`PlayerCompass`](mods/PlayerCompass/README.md) | `1.1.1` | `F7` | Üst HUD pusulasını ve `SeaChart` pinlerini aç/kapat (uyarlamalı HUD çakışma korumalı) |
| [`BarrelLootBoost`](mods/BarrelLootBoost/README.md) | `3.1.1` | `F8` | Varil rehberi, uyarlamalı `Tab` ilerleme kartı ve sağ üst Toast bildirim UI |
| [`HarvestEverything`](mods/HarvestEverything/README.md) | `1.0.3` | `F9` | Çevre hasadı kipini aç/kapat (güvenlik tuşu, `0 B/frame` maske önbelleği) |
| [`SeaChart`](mods/SeaChart/README.md) | `1.1.0` | `F10` / `M` | `F10`: Yarı-3D HUD Minimap (`90m/200m/420m/Gizli`) · `M`: Opak Etkileşimli Parşömen Harita |
| [`RaftQoL`](mods/RaftQoL/README.md) | `1.3.0` | — | `+N` bildirim birleştirme, 2x zırh savunması (+ Toast uyarısı), panel içi envanter **Sırala** butonu |
| [`StackSizeBoost`](mods/StackSizeBoost/README.md) | `1.3.3` | — | Güvenli envanter & sandık yığın limitleri (`20 → 50`) |

> [!NOTE]
> **Kısayollar birbirleriyle çakışmaz.** Raft'ın kendi `F1–F11` / `Insert` işleyicileri yalnızca hile modunda (`Cheat.UseCheats`) çalıştığı için normal oyunda vanilla tuşlarla da çakışma olmaz. Tüm kısayollar sohbet yazarken veya tuş ataması yapılırken devre dışıdır ve `BepInEx/config/com.mo4tal.raft.*.cfg` dosyalarından değiştirilebilir. *(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilirsiniz.)*

---

### 🇹🇷 1. `TurkishLocalization` (`v1.0.4`) — Tam Türkçe Raft & Dinamik SDF Font Motoru ([Detaylar](mods/TurkishLocalization/README.md))

- **Tam `I2Languages` kapsamı (`SeaChart` dâhil):** Ana menü, ayarlar (Genel / Kontroller / Grafik / Ses), HUD ve etkileşim ipuçları, üretim menüsü, radar/alıcı, pil, görev eşyaları, **305 eşya** (`Item/SeaChart_Parchment` dâhil) ve **238 blok** için ad + açıklama, ayrıca **87 Not Defteri hikâye sayfası** (Radyo Kulesi'nden Utopia'ya). `{[ItemX]}` gibi yer tutucular ve `@` ayraçları birebir korunur.
- **Oyunun kendi dil menüsünde:** `Türkçe` (`tr`) doğrudan `LanguageSourceData` içine kaydedilir; **Ayarlar → Genel → Dil** listesinden seçilebilir. `Insert` ile oyun içinde anında Türkçe ↔ önceki dil geçişi yapılır.
- **Dinamik SDF font motoru & Slot Miktar Koruması (`FontFallbackManager` + `LegacyTextFontPolicy`):** Raft'ın paketli dinamik Unicode fontlarını (`NotoSemiCondensedRussianRegular` / `Bold`) ve önbellekli dinamik SDF `TMP_FontAsset` yedeğini kullanır; `ç ğ ı İ ö ş ü` harflerinde Windows'ta da Proton'da da `□` oluşmaz. `Slot`/`Hotbar` sayıları, `ItemCostBox`/`BuildingUI_CostBox`/`UI_Cost` maliyetleri ve `Inventory.draggingText` gibi dar UI kutularındaki orijinal vanilla font korunarak satır yüksekliği nedeniyle rakamların kaybolması önlenir; gereken dar kutularda `VerticalWrapMode.Overflow` uygulanır ve başka dile geçildiğinde **orijinal font + sarmalama ayarları geri yüklenir**. `CachedEnabled` / `CachedToggleLanguageKey` önbelleğiyle `Update()` sıfır `ConfigEntry` kilidi alır.
- **Kültür güvenliği:** `CultureInfo.CurrentCulture` **hiçbir işletim sistemi dilinde değiştirilmez** (Türkçe Windows dahil). `tr-TR` büyük harf dönüşümü (`i → İ`, `ı → I`) yalnızca ekrana çizilen yerelleştirilmiş başlıklara uygulanır; RichText etiketleri ve yer tutucular korunur. Eski `Localize` bileşeninin sızmasını engelleyen kök-nesne koruması vardır.
- **Kendi çevirini ekle:** `BepInEx/config/` altındaki UTF-8 `.tsv` / `.json` geçersiz kılma dosyalarıyla terimleri özelleştirebilirsiniz.

### 🛢️ 2. `BarrelLootBoost` (`v3.1.1`) — Saf ADD Ganimet, Sağ Üst Toast UI & Keskin Arayüz ([Detaylar](mods/BarrelLootBoost/README.md))

- **%100 Saf ADD:** Elle, basılı tutarak (`PickupChanneling`), kancayla (`Hook`) veya toplama ağıyla (`ItemCollector`) alınan her varil/kasa ganimeti vanilla değerin **üstüne** eklenir (`5` tahta + `+5` bonus = **`10`**). 4 katmanlı olasılık motoru, `+5x / +7x / +10x` Konvoy ikramiyeleri ve Soft Pity koruması korunur.
- **Yeni: Sağ Üst Zengin Geçici Toast Bildirimleri (`ToastNotificationQueue`):** Otomatik Konvoy seyir kayıtları (`UFUK-01..15`), ustalık seviyesi artışları, evre açılışları ve Tier 1/2/3 ikramiye bildirimleri artık sol-alt sohbet penceresine taşmaz (`MirrorAutomaticEventsToChat = false`). Sağ üst `F8` rozetinin hemen altında açılan, 9-dilimli ahşap/parşömen çerçeveli, antialias prosedürel kategori ikonlu (`ConvoyScroll`, `LegendaryStar`, `ArmorShield`, `StageCompass`, `SeaChartMap`, `MasteryBadge`) ve tek geçişli SDF `Underlay` gölgeli en fazla **3 geçici kart** üzerinden %100 okunur biçimde gösterilir. `/barrelstats` sohbet komutları eskisi gibi sohbette çalışır.
- **Paylaşımlı Bildirim Köprüsü (`EnqueueExternalToast`):** `RaftQoL` (köpekbalığı saldırı uyarısı) ve `SeaChart` (tarif öğrenildi / harita üretildi) otomatik bildirimleri de bu sağ üst Toast yığınına aktarılır.
- **Yeni tasarım, Uyarlamalı Konum & Atomik Kayıt:** Sağ üstte kompakt `F8` ahşap kapsül rozeti, envanterde (`Tab`) oyuncu paneli, sırt çantası ve Crafting/Research pencerelerini canlı `GetWorldCorners` ile ölçüp `BarrelUiLayoutMath` üzerinden ölçekleyerek yerleşen **Sal İlerlemesi & Ufuk Konvoyu** kartı (`0 B/kare`, önbellekli `CachedUiOptions`), `File.Replace` + `.bak` Proton/exFAT uyumlu atomik `.tsv` kaydı ve kapanışta tam GPU/doku temizliği (`OnDestroy` / `ReleaseAll`).
- **Doğal Türkçe & Saf ASCII Ağ Eşliği:** 15 seviye unvanı, rehber metinleri ve 15 bölümlük **Ufuk Konvoyu** seyir defteri doğal Türkçe; ağ paketleri (`[RSG|1|...]`) geriye dönük uyumlu **saf ASCII** kalır.

### ❤️ 3. `MobHealthBar` (`v1.1.1`) — Kompakt & Saydam RPG × Vanilla Yaratık Can Barı ([Detaylar](mods/MobHealthBar/README.md))

- **Daha küçük, şeffaf ve net:** Kullanıcı geri bildirimiyle standart barlar (`128×10 px`, önceki `144×13`), Boss/Alfa barları (`188×13 px`) daha zarif ölçülere küçültüldü; ayarlanabilir **`BarOpacity = 0.78`** (çerçeve/dolgu/gölge uyumlu saydamlık) ve daha ince mesafe ölçekleri (`NearScale = 0.96`, `FarScale = 0.68`) ile görüş alanı ferahlatıldı.
- **Her mesafede net + 72 Bileşen Tasarrufu:** Dünya uzayı kanvas yerine `1920×1080` referanslı **Screen-Space Overlay** + yarım piksel hizalama; `v1.1.0`'da 3 ek gölge TMP nesnesi tek geçişli SDF `Underlay` materyaliyle değiştirilerek widget havuzundan 72 TMP bileşeni kaldırıldı.
- **RPG gecikmeli hasar izi:** Ana bar anında düşer, fildişi/altın iz `~0.22 sn` tutunup yumuşakça kayar; isteğe bağlı `-15` darbe göstergesi ve Boss/Alfa altın çerçeve.
- **Host & Client uyumlu, `0 B/frame` & Ekran Sınırı Korumalı:** `CachedMobHudSettings` ile kare içi `ConfigEntry.Value` kilidi sıfırlandı; tüm bar ve hasar farkı (`HitDeltaGroup`) konumları `_canvasRect.rect` ölçekli kenar sınırlarında kırpılır ve devre dışı bırakmalarda (`DestroyIfQuitting`) prosedürel GPU dokuları temizlenir.

### 🪓 4. `HarvestEverything` (`v1.0.3`) — Hikâye ve Sal Güvenli Çevre Hasadı ([Detaylar](mods/HarvestEverything/README.md))

- **Sıfırdan (clean-room) yazıldı:** Ada çevresindeki dekoratif ağaç, çalı, kaya, kasa, varil, çit, hurda ve enkazı **Balta (`Axe.OnAxeHit`)**, **Pala (`Machete.OnMeleeHit`)**, **Kürek (`Shovel.DigDown`)** ve su altında **Kanca (`Hook.HandleGathering`)** ile 2–8 vuruşta kırıp malzeme türüne uygun kaynak (`Plank`, `Stone`, `Scrap`, `MetalOre`, tohum/meyve…) kazandırır.
- **Kesin koruma matrisi (`HarvestSafetyClassifier`):** Oyuncunun salı ve tüm blokları/makineleri, oyuncular, yaratıklar, araçlar, ada zemini (`Terrain`) ve hikâye nesneleri (görev eşyaları, notlar, bulmacalar, kart okuyucular, asansörler, NPC'ler) **asla kırılmaz** (`ProtectStoryObjects = true`).
- **`v1.0.3` Optimizasyonu, HUD Kırpma & Kayıt Güvenliği:** `CachedEnabled`, `CachedHarvestRange`, `_cachedHarvestMask` ve `UniqueIndex` önbelleğiyle `Update` içinde sıfır ek tahsis ve `OnDestroy` olay temizliği sağlar; `autoSize` HUD hapı ekran yüksekliğine göre kırpılır. `Landmark.landmarkItems` değiştirilmez, `.rgd` kaydına dokunulmaz.
- **Co-op:** Host ve client kendi aletleriyle hasat yapar; isteğe bağlı `SyncPropBreakInMultiplayer` ile kırılan nesneler ayrı bir ASCII protokolüyle (`[RSH|1|BREAK|...]`) eşlenir. `F9` ile inşa sırasında anında güvenli kipe geçilir.

### 🧭 5. `PlayerCompass` (`v1.1.1`) — Üst HUD Pusulası, Dinamik Hedefler & Harita Pinleri ([Detaylar](mods/PlayerCompass/README.md))

- **Keskin SDF pusula şeridi:** Üst ortada `15°` + `5°` kadranlı kayar şerit, anlık derece (`0..359`) ve Türkçe yönler (`K, KD, D, GD, G, GB, B, KB`; istenirse İngilizce). `ResolveSafeCompassLayout` ile `SeaChart_MinimapRoot`, `CompactHudBadge` ve `TopRightToastStack` canlı sınırlarını izleyerek dar/ultra-geniş çözünürlüklerde sıfır HUD çakışması sağlar.
- **Hedef işaretleri + Yeni `SeaChart` Pin Köprüsü:** **Co-op arkadaşları** (ad + mesafe), **Sal** işareti (çift eşikli histerezis: `20 m` görün / `16 m` gizle), aktif **Alıcı (`Reciever`)** radar sinyali ve `SeaChart` üzerinden eklenen özel renkli/ikonlu **Harita Pinleri** (`CompassExternalMarkerApi` + `PinFlag`, `PinAnchor`, `PinWarning`, `PinStar` ikonları).
- **`0 B/frame`:** `24` yuvalı hedef havuzu, `CachedCompassSettings`, kirli `LastX`/`Alpha`/`Tint` kontrolleri ve `WorldShiftManager.ResetToCenter` dünya kaydırmasında harita pinleriyle ortak koordinat telafisi.

### 🛡️ 6. `RaftQoL` (`v1.3.0`) — Bildirim Birleştirici, 2x Zırh, Toast Uyarısı & Panel İçi Sırala ([Detaylar](mods/RaftQoL/README.md))

- `+1 +1 +1` toplama bildirimlerini aktif vanilla satırında tek `+N` olarak birleştirir (sabit tampon, sıfır tahsis).
- Zırhlı / güçlendirilmiş temeller saldırı altında **tam `2.0x`** efektif cana sahiptir (kesirli hasar biriktirici, `.rgd` alanı kirletilmez) ve köpekbalığı saldırı uyarısını `BarrelLootBoost` sağ üst **Toast UI** köprüsü üzerinden net uyarı kartı olarak gösterir (`MirrorAttackAlertsToChat = false`).
- Oyuncu envanterine (`Tab`) ekipmana ve hotbar'a dokunmayan vanilla **Sırala (`[↓≡]`)** butonu eklenir. `v1.3.0`'da buton dev `PlayerInventory` kökü yerine doğrudan gerçek kahverengi **"Envanter"** panelini ebeveyn alır, `InventoryHeaderLayoutMath` ile başlık/slot ızgarasına ve sandık **"Depo"** butonuna birebir hizalı sağ üst konuma yerleşir; `SetBackpackActiveSlots` ve çözünürlük değişikliklerinde anlık uyarlanır, prosedürel ikon varlıklarını temizler.

### 📦 7. `StackSizeBoost` (`v1.3.3`) — Güvenli Yığın Limitleri ([Detaylar](mods/StackSizeBoost/README.md))

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Oklar ve mühimmat |
| `1` | **`1`** _(korunur)_ | Aletler, silahlar, ekipman, sırt çantaları, piller, mataralar, planlar |

- Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help`; `CachedEnabled`/`CachedLogModifiedSummary` önbelleğiyle gereksiz kilitsiz hızlı slot senkronizasyonu, `OnDestroy` temizliği (`ClearCacheOnQuit`) ve `RaftQoL` **Sırala** motoruyla tam uyum.

### 🗺️ 8. `SeaChart` (`v1.1.0`) — Yarı-3D HUD Minimap ve Etkileşimli Parşömen Deniz Haritası ([Detaylar](mods/SeaChart/README.md))

- **Oyun konseptine uygun doğal ilerleme (Bakır aşaması + Tam Araştırma Masası Senkronu):** Oyunun en başlarında açık değildir. **Araştırma Masası'nda** **2x Asma Yapışkanı (`VineGoo`) + 1x Bakır Külçe (`CopperIngot`) + 2x Tüy (`Feather`) + 4x İp (`Rope`)** ile öğrenilir; önceden araştırılmış malzemeler (`GetResearchedItems`) otomatik yeşil `BingoMenuItem` kutusuyla işaretlenip yüzdeye göre sıralanır (`SortMenuItems`) ve **`Öğren`** butonuna dönüşür. Ardından **`Tab` → Navigasyon (`Navigation`)** sekmesinden bir kez üretilip kalıcı açılır (`ItemInstance_Equipment.slotType` düzeltmesiyle 0 HarmonyX uyarısı).
- **Entegre Yarı-3D HUD Minimap (`F10`):**
  - `Semi3DReliefRenderer`: `camera.enabled = false` disipliniyle `15 Hz` hızında manuel `Camera.Render()` çalıştırır; `nearClipPlane = 1.0f`, `farClipPlane = 1400f`, `24-bit` derinlik tamponu (`GL.Clear`) ve `LayerMasks.MASK_GroundMask*` + `(1 << 0)` katmanlarıyla adaları, çok katlı 3D sal yapısını ve co-op oyuncuları net izometrik açıyla çizer.
  - Pirinç/parşömen dairesel çerçeve içinde dönen `K / D / G / B` kerteriz halkası, gerçek sahne rüzgârı (`Streamer`) yön oku, co-op arkadaş işaretleri, aktif `Reciever` sinyalleri, kenar-kıstırmalı pin okları ve **`F10`** ile `Yakın 90m → Orta 200m → Geniş 420m → Gizli` döngüsü.
- **Tam Ekran Opak Parşömen Harita & Tam Kontrol İzolasyonu (`M` / `Esc`):**
  - Tam ekran açıldığında arkası tamamen opak koyu parşömen kağıdı + deniz/koordinat ızgarasıyla kaplanır (şeffaf sızıntı olmaz); `1920×1080` CanvasScaler dönüşümü (`MapViewportMath`), `EventSystem.RaycastAll` viewport koruması ve fare sürükle/tekerlek (`40m..3500m`) her çözünürlükte tam isabetle çalışır.
  - Harita açıkken kamera bakışı (`MouseLook`), hotbar geçişi (`Hotbar`), hareket/etkileşim (`Player`) ve eldeki tüm aletler (`UsableTool`, `Axe`, `FishingRod`, `BlockCreator`, `Throwable`) tamamen izole edilir; açılışta önceki imleç/hareket sahipliği korunur.
  - İki görünüm modu: **`128×128` bit-paketlenmiş Keşif Sisi** + birbirine bağlı **Sal Seyir İzi** + `256` hücreli **2.5D Sal Kat Planı** + **Adalar & Aktif Alıcılar** gösteren **Stratejik Harita**; veya 360° döndürülebilen canlı **Yarı-3D İzometrik Yakın Plan**.
  - Haritada sol tıkla **en fazla `12` özel renkli (`6 renk`) & ikonlu (`6 ikon`) pin** ekleyip adlandırabilir, sağ tıkla odaklanıp/silebilir ve tek tıkla **Üst Pusulada (`PlayerCompass`) Göster/Gizle** yapabilirsiniz (`0 B/frame` önbellekli durum metinleri).
- **Kayıt & Co-op Güvenliği:** `double` kesinlikli koordinatlar `WorldShiftManager.ResetToCenter` ve `ChunkManager.DelayedShift` (`0.18s`) kaymalarına karşı korunur. `.rgd` kayıt dosyasına ve vanilla P2P RPC paketlerine `24701` sanal indeksi sızdırılmaz; tüm veriler `[RSM|1|...]` saf ASCII protokolüyle paylaşılır ve `.chart` yan dosyasına atomik `.tmp`/`.bak` düzeniyle yazılır.

---

## 📦 Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!** Doğrudan **[v3.2.0 sürüm sayfasından](https://github.com/mo4tal/raft-simplified/releases/tag/v3.2.0)** hazır `.zip` paketini indirip kurabilirsiniz.

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır; bu yüzden **iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. v3.2.0 sürüm sayfasını aç"] --> B{"BepInEx 5 zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum (emin değilsen bunu seç)" --> C["İndir: RaftSimplified-v3.2.0-Full.zip (BepInEx 5 + 8 Mod + Kurucular)"]
    B -- "Evet (yalnızca güncelleme)" --> D["İndir: RaftSimplified-v3.2.0-ModOnly.zip (8 Mod DLL'i + Kurucular)"]
    C --> E{"İşletim sistemin?"}
    D --> E
    E -- "Windows" --> F["ZIP'i çıkar, KUR-WINDOWS.bat çift tıkla (Başlatma Seçeneği GEREKMEZ)"]
    E -- "Linux / Steam Deck" --> G["ZIP'i çıkar, bash install-linux.sh çalıştır + Başlatma Seçeneği ekle"]
    F --> H["Steam'den Raft'ı başlat"]
    G --> H
```

| Paket | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **[`RaftSimplified-v3.2.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-Full.zip)** *(Önerilen)* | **İlk kez kuranlar** (Windows ve Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + 8 mod DLL'i + `BepInEx.cfg` yaşam döngüsü zırhı + tek tık kurucular + `KURULUM-*.txt` + `SHA256SUMS.txt` |
| **[`RaftSimplified-v3.2.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-ModOnly.zip)** | Zaten `BepInEx 5` kurulu olanlar / önceki sürümden güncelleyenler | Yalnızca 8 mod DLL'i + `BepInEx.cfg` zırhı + kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

> [!IMPORTANT]
> İndirdiğiniz dosyayı doğrulamak için [`SHA256SUMS-v3.2.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/SHA256SUMS-v3.2.0.txt) kullanın: Linux'ta `sha256sum -c SHA256SUMS-v3.2.0.txt`, Windows PowerShell'de `Get-FileHash .\RaftSimplified-v3.2.0-Full.zip -Algorithm SHA256`.

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[`RaftSimplified-v3.2.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-Full.zip)** dosyasını indirin.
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

1. **[`RaftSimplified-v3.2.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.2.0/RaftSimplified-v3.2.0-Full.zip)** dosyasını indirip bir klasöre çıkarın.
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
[Info   :   BepInEx] Loading [TurkishLocalization 1.0.4]
[Info   :   BepInEx] Loading [BarrelLootBoost 3.1.1]
[Info   :   BepInEx] Loading [HarvestEverything 1.0.3]
[Info   :   BepInEx] Loading [MobHealthBar 1.1.1]
[Info   :   BepInEx] Loading [PlayerCompass 1.1.1]
[Info   :   BepInEx] Loading [SeaChart 1.1.0]
[Info   :   BepInEx] Loading [RaftQoL 1.3.0]
[Info   :   BepInEx] Loading [StackSizeBoost 1.3.3]
[Message:   BepInEx] Chainloader startup complete
```

Ardından oyunda: `Insert` → menüler Türkçe olur · `F7` → üstte pusula · `F6` → yaratık can barları · `F8` → sağ üst varil rozeti · `F9` → çevre hasadı kipi · Araştırma Masası'ndan açıp ürettikten sonra `F10` → yarı-3D minimap & `M` → tam ekran parşömen harita.

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada oynayabilir. **Tüm oyuncular aynı `v3.2.0` paketini ve aynı `.cfg` oranlarını kullanmalıdır.**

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

# 2. 8 modu Release derle (0 uyarı / 0 hata) ve 552 otomatik testi çalıştır
make build
make test

# 3. Yerel kurulum (önce kayıt yedeği)
make backup-saves && make deploy

# 4. v3.2.0 Full + ModOnly Release ZIP'leri + SHA256SUMS
make pack-release VERSION=3.2.0
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` ile doğrulanmış sınıf, metod ve kanca haritası (`I2.Loc`, `AI_NetworkBehaviour`, hasat, pusula ve `SeaChart` dâhil)
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi, mod yaşam döngüsü ve paketleme akışı
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — 552 otomatik test, kısayol matrisi ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
