# 🛶 Raft Simplified (`v3.7.0`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı; **%100 özlü Türkçe arayüz & seslendirme altyazıları (`1.838` aktif `I2Languages` terimi + `660` sesli not)**, **9 mod arası tam terminoloji birliği**, **Co-op Baş Üstü Ekip Durum Barları (`CrewStatusHud`)**, **varsayılan Stratejik HUD Minimap + `M` ekranından anında değiştirilebilen Dinamik Yarı-3D Otopilot (`SeaChart`)**, **kök neden düzeltmeli Envanter Sırala (`RaftQoL`)**, **sağ üst zengin Toast bildirim kartları**, kompakt/şeffaf yaratık can barları ve Windows/Linux (Steam Proton / Steam Deck) performans optimizasyonları sunan **9 modluk** koleksiyon. Aynı mod dosyaları hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde birebir çalışır ve co-op odalarında senkron kalır.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#-kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [✨ v3.7.0 Yenilikleri](#-v370-yenilikleri) · [🎁 9 Mod & Kısayollar](#-9-mod-tek-bakışta) · [🗺️ SeaChart Haritası](#️-8-seachart-v140--varsayılan-stratejik-minimap-dinamik-yarı-3d-otopilot-ve-deniz-haritası-detaylar) · [📦 İndir](#-kurulum-rehberi-oyuncular-için) · [🪟 Windows](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modların-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & Kaldırma](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme--test)

> [!TIP]
> **Doğrudan indir (`v3.7.0`):** [`RaftSimplified-v3.7.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-Full.zip) *(ilk kurulum, önerilen)* · [`RaftSimplified-v3.7.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-ModOnly.zip) *(BepInEx zaten kuruluysa)* · [`SHA256SUMS-v3.7.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/SHA256SUMS-v3.7.0.txt) · [Sürüm notları](https://github.com/mo4tal/raft-simplified/releases/tag/v3.7.0)

---

## ✨ v3.7.0 Yenilikleri

| Alan | Ne Değişti? |
| :--- | :--- |
| 🛠️ **Envanter Sırala (`Sort`) Butonu Tıklama Kök Neden Düzeltmesi (`RaftQoL v1.3.4`)** | Vanilla Raft'ın `Storage_Small` prefab'ından klonlanan `Sort button` yapısında `Button.m_TargetGraphic` alt nesne olan `highlight` (`Image` + `ButtonSound : IPointerDownHandler`) üzerine işaret eder; önceki sürümde `targetGraphic.raycastTarget = true` açıldığında `GraphicRaycaster` ilk olarak `highlight` nesnesine çarpıyor, `ExecuteEvents.ExecuteHierarchy` alt `ButtonSound`'da durduğu için `pointerPress != pointerClickHandler` oluyor ve `onClick` tetiklenmiyordu. Yeni **`SortButtonHierarchyPolicy`** ile yalnızca kök buton grafiğinin `raycastTarget = true` kalması, `highlight` dâhil tüm alt grafiklerin `raycastTarget = false` yapılması ve alt `ButtonSound` / `EventTrigger` / `UiMagnet` / `Selectable` bileşenlerinin temizlenmesiyle Envanter Sırala butonu her tıkta anında çalışır (`0 B/frame`). |
| 🗺️ **Varsayılan Stratejik Minimap & `M` Ekranı Anında Kip Seçicisi (`SeaChart v1.4.0`)** | Küçük HUD minimap artık mevcut `.cfg` kurulumları dâhil varsayılan olarak **Stratejik (`MinimapDisplayMode.Strategic`)** görünümle açılır: deliksiz **128 hücreli** 2.5D sal silüeti ve havuzlanmış **24 segmentli** seyir izi ile **sıfır `Camera.Render()`** yükü oluşturur. **`M` Tam Ekran Deniz Haritası** üst araç çubuğuna (`Minimap: Stratejik / Yarı-3D`) ve sağ yan panele eklenen senkron segmentli seçici (`Stratejik` / `Yarı-3D`) ile küçük HUD minimap kipi oyundan çıkmadan anında ve kalıcı olarak değiştirilebilir. |
| 🧭 **Dinamik, Eller Serbest Yarı-3D Otopilot (`Semi3DDynamicDirector`, `SeaChart v1.4.0`)** | Oyun sırasında elle döndürülüp eğilemeyen küçük HUD minimap için Yarı-3D kipi artık bakış yönüne (yatay kerteriz + dikey eğim), gidiş/sal sürüklenme yönüne, su derinliğine/rakıma ve bulunulan bağlama (**Güverte**, **Açık Deniz Seyri**, **Yüzey Yüzüşü**, **Sualtı Dalışı**, **Ada Keşfi**, **Yüksek Rakım**) göre kendini akıcı biçimde konumlandırıp şekil değiştirir: ileri odak kaydırmasıyla kadranın `%65–70`'ini önünüze ayırırken tüm işaretçiler **1:1 piksel kilitli** kalır; perspektif FOV konisi, dönüş yatışı (`±4.5°`), sualtı yüzey opaklık sönümü + dinamik yakın kırpma kesiti + batimetrik/gece ortam ışığı tabanı, keskin **`320×320` RT** ve **Windows D3D11 + Linux Proton/DXVK `0 B/frame`** sıcak yolu sunar. |

---

## 🎁 9 Mod Tek Bakışta

| Mod | Sürüm | Varsayılan Kısayol | Kısaca |
| :--- | :---: | :---: | :--- |
| [`TurkishLocalization`](mods/TurkishLocalization/README.md) | `1.2.0` | `Insert` | %100 özlü Türkçe (`-6.243` krk.), `0 B` casing/I2/font önbelleği, `BestFit minSize=12` & sıfır OS fontu |
| [`CrewStatusHud`](mods/CrewStatusHud/README.md) | `1.1.1` | `F11` | `%30` kompakt barlar, `%10` ortalı isim, mesafeyle küçülme, `0 B/kare` `Delegate` & sıfır sahte `BAYGIN` |
| [`MobHealthBar`](mods/MobHealthBar/README.md) | `1.1.4` | `F6` | Vanilla ahşap + terakota/adaçayı yaratık can barları, hizalı yaratık adları (`Çığlıkçı`, `Deney Sıçanı`) |
| [`PlayerCompass`](mods/PlayerCompass/README.md) | `1.1.5` | `F7` | Üst HUD pusulası, `SeaChart` ile 15/15 eşit konum etiketleri, pinler & temiz acil durum köprüsü |
| [`BarrelLootBoost`](mods/BarrelLootBoost/README.md) | `3.1.4` | `F8` | Saf ADD varil loot, `Evre 2: Seyir ve Bakır`, `RaftQoL` ile eşit `[Sal Savunması]` & paylaşılan SDF |
| [`HarvestEverything`](mods/HarvestEverything/README.md) | `1.1.1` | `F9` | Sınırlı `Landmark` taraması, Layer `15/27`, `Shovel.ChannelItem`, tek kelimelik etiket & SDF ön ısıtma |
| [`SeaChart`](mods/SeaChart/README.md) | `1.4.0` | `F10` / `M` | Varsayılan Stratejik minimap (`0` kamera yükü), `M` ekranı kip seçicisi & 6 bağlamlı Dinamik Yarı-3D otopilot |
| [`RaftQoL`](mods/RaftQoL/README.md) | `1.3.4` | — | `+N` birleştirme, `2x` zırh savunması & `SortButtonHierarchyPolicy` tıklama düzeltmeli `Inventory_Player` Sırala |
| [`StackSizeBoost`](mods/StackSizeBoost/README.md) | `1.3.6` | — | Güvenli envanter & sandık yığın limitleri (`20 → 50`), `DisplayName` önceliği & `yığın` terminolojisi |

> [!NOTE]
> **Kısayollar birbirleriyle çakışmaz.** Raft'ın kendi `F1–F11` / `Insert` işleyicileri yalnızca hile modunda (`Cheat.UseCheats`) çalıştığı için normal oyunda vanilla tuşlarla da çakışma olmaz. Tüm kısayollar sohbet yazarken veya tuş ataması yapılırken devre dışıdır ve `BepInEx/config/com.mo4tal.raft.*.cfg` dosyalarından değiştirilebilir. *(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilirsiniz.)*

---

### 🇹🇷 1. `TurkishLocalization` (`v1.2.0`) — %100 Özlü Türkçe Raft & 0-Alloc SDF Font Motoru ([Detaylar](mods/TurkishLocalization/README.md))

- **%100 `I2Languages` kapsamı & özlü çeviriler (`1.838` terim + `660` sesli not):** Ana menü, ayarlar, HUD, üretim menüsü (`Crafting/Navigation` → `Seyir`), tüm eşya (`Item/SeaChart_Parchment` → `Deniz Haritası`, `Item/Paddle` → `Sal küreği` ≠ `Item/Shovel` → `Kürek`), blok ad/açıklamaları ve tüm hikâye sesli not/diyalog altyazıları doğal "sen" üslubuyla kısaltıldı (**602 girdide `-6.243` karakter / `-748` kelime**); `{[ItemX]}` yer tutucuları, 38 taslak ve 23 tarif hedef eşya adlarıyla %100 kilitlendi.
- **Oyunun kendi dil menüsünde:** `Türkçe` (`tr`) doğrudan `LanguageSourceData` içine kaydedilir; **Ayarlar → Genel → Dil** listesinden seçilebilir. `Insert` ile oyun içinde anında Türkçe ↔ önceki dil geçişi yapılır.
- **0-Alloc Sıcak Yol & Dinamik SDF Font Motoru (`I2IntegrationManager` + `TurkishTextCasing` + `FontFallbackManager`):** `mCurrentLanguage` için `ReferenceEquals` önbelleği (sıfır `CurrentLanguage` getter), `TurkishTextCasing` 0 B hızlı dönüş korumaları ve `FontFallbackManager` `O(1)` `SwappedLegacyTextsById` atlama + sınırlı `PreservedCounterTextIds` önbelleğiyle Windows ve Linux Proton'da sıfır gereksiz GC baskısı oluşturur. `NotoSemiCondensedRussianRegular`/`Bold` gömülü fontları + tabela (`TextWriterObject`) ve slot/maliyet sayaç koruması (`LegacyTextFontPolicy`) korunur.
- **Kültür güvenliği & Özel çeviri:** `CultureInfo.CurrentCulture` hiçbir işletim sistemi dilinde değiştirilmez. `BepInEx/config/` altındaki UTF-8 `.tsv` / `.json` dosyalarıyla terimleri özelleştirebilirsiniz.

### 🛢️ 2. `BarrelLootBoost` (`v3.1.4`) — Saf ADD Ganimet, Sağ Üst Toast UI & Co-op Rölesi ([Detaylar](mods/BarrelLootBoost/README.md))

- **%100 Saf ADD:** Elle, basılı tutarak (`PickupChanneling`), kancayla (`Hook`) veya toplama ağıyla (`ItemCollector`) alınan her varil/kasa ganimeti vanilla değerin **üstüne** eklenir (`5` tahta + `+5` bonus = **`10`**). 4 katmanlı olasılık motoru, `+5x / +7x / +10x` Konvoy ikramiyeleri ve Soft Pity koruması korunur.
- **Sağ Üst Zengin Geçici Toast Bildirimleri (`ToastNotificationQueue`):** Otomatik Konvoy seyir kayıtları (`UFUK-01..15`), ustalık seviyesi artışları, evre açılışları ve Tier 1/2/3 ikramiye bildirimleri sağ üstteki 3 yuvalı ahşap/parşömen kartlarda gösterilir (`MirrorAutomaticEventsToChat = false`). `SeaChart` modal haritası (`IsMapModalOpen`) ve `Dialogue_UI.IsShowingDialogue` altyazıları açıkken örtüşmeyi önlemek için kartlar ve `F8` rozeti gizlenir, süreler otomatik duraklatılır.
- **Terminoloji Birliği, Paylaşımlı Köprü & SDF Ön Isıtma:** İngilizce `(Smelter)`/`(Receiver)`/`(Recycler)` kalıntıları temizlenerek `TurkishLocalization v1.2.0` istasyon adlarına ve `Evre 2: Seyir ve Bakır` başlığına hizalandı; `[RSG|1|ATTACK|...]` uyarıları `RaftQoL` ile birebir (`SAL SAVUNMASI` / `[Sal Savunması]`) eşitlendi. Paylaşılan `RaftTurkishFallback_DynamicSDF` + `ÂâÎîÛû` ön ısıtması, `text[0] != '['` `O(1)` çıkışı ve `0 B/kare` takip korunur.

### ❤️ 3. `MobHealthBar` (`v1.1.4`) — Vanilla Raft Ahşap × Terakota/Adaçayı Yaratık Can Barı ([Detaylar](mods/MobHealthBar/README.md))

- **Daha küçük, şeffaf ve net:** Standart barlar (`128×10 px`), Boss/Alfa barları (`188×13 px`), ayarlanabilir `BarOpacity = 0.78`, `1920×1080` **Screen-Space Overlay** + yarım piksel hizalama, tek geçişli SDF `Underlay` ve RPG gecikmeli hasar izi (`~0.22 sn`).
- **Terim Birliği, `0 B/frame` & Ekran Sınırı Korumalı:** Yaratık kataloğu `TurkishLocalization v1.2.0` ile birebir eşitlenmiştir (`Çığlıkçı`, `Beyaz Çığlıkçı`, `Balon Balığı`, `Deney Sıçanı`, `Sinsi Sıçan`); `_canvasRect.rect` kenar kırpma ve `DestroyIfQuitting` GPU temizliği içerir.

### 🪓 4. `HarvestEverything` (`v1.1.1`) — Sınırlı `Landmark`, Katman `15/27` & Kürek Hasadı ([Detaylar](mods/HarvestEverything/README.md))

- **Sıfırdan (clean-room) yazıldı:** Ada çevresindeki dekoratif ağaç, çalı, kaya, kasa, varil, çit, hurda ve enkazı **Balta (`Axe`)**, **Pala (`Machete`)**, **Kürek (`Shovel`)** ve su altında **Kanca (`Hook`)** ile 2–8 vuruşta kırıp kaynak kazandırır; sal, bloklar, yaratıklar, `Terrain` ve hikâye nesneleri **asla kırılmaz**.
- **Özlü Etiketler, Paylaşımlı SDF Ön Isıtma & Kayıt Güvenliği:** `Çevre Hasadı: Kapalı` ve tek kelimelik kategori etiketleriyle (`Ağaç`, `Kaya`, `Hurda`, `Enkaz`) nişangâh altı gösterge netleştirildi; `Cached*` ayar önbelleği, paylaşılan SDF ön ısıtması ve `O(1)` `text[0] != '['` sohbet çıkışıyla `0 B/kare` çalışır. `Landmark.landmarkItems` ve `.rgd` kaydına dokunulmaz.

### 🧭 5. `PlayerCompass` (`v1.1.5`) — Tasarım Ölçütü Üst HUD Pusulası & Dinamik Hedefler ([Detaylar](mods/PlayerCompass/README.md))

- **Keskin SDF pusula şeridi:** Üst ortada `15°` + `5°` kadranlı kayar şerit, anlık derece (`0..359`) ve Türkçe yönler (`K, KD, D, GD, G, GB, B, KB`). `ResolveSafeCompassLayout` ile yan HUD sınırlarını korur.
- **`SeaChart` ile 15/15 Konum Birliği & Acil Durum Köprüsü:** Co-op arkadaşları (`Oyuncu` yedek adı), Sal (`20 m / 16 m`), aktif Alıcılar (`Enkaz Sal`, `Sahipsiz Tekne`, `Balboa Adası`, `Karavan Kasabası`, `Varuna Noktası`, `Radar Sinyali`/`Radar Hedefi`), `SeaChart` özel pinleri (`CompassExternalMarkerApi`) ve `CrewStatusExternalApi` üzerinden baygın/kritik co-op arkadaşlarını nabız atan kırmızı-kehribar renk ve `⚠` ile öne çıkarır (`0 B/frame`).

### 🛡️ 6. `RaftQoL` (`v1.3.4`) — `SortButtonHierarchyPolicy` Düzeltmeli Sırala, +N Birleştirme & 2x Zırh ([Detaylar](mods/RaftQoL/README.md))

- `+1 +1 +1` toplama bildirimlerini aktif vanilla satırında tek `+N` olarak birleştirir; zırhlı temeller saldırıda **tam `2.0x`** efektif cana sahiptir (kesirli hasar biriktirici, `O(1)` `[RSG|1|...]` çıkışı, `BarrelLootBoost` ile birebir eşit `SAL SAVUNMASI` Toast & `[Sal Savunması]` sohbet uyarısı).
- Oyuncu envanterine (`Tab`) ekipman ve hotbar korumalı vanilla **Sırala (`[↓≡]`)** butonu eklenir; **`SortButtonHierarchyPolicy`** ile kök buton dışındaki tüm alt grafiklerde (`highlight` dâhil) `raycastTarget = false` uygulanır ve alt `ButtonSound` / `EventTrigger` / `UiMagnet` bileşenleri temizlenerek tıklama yutma hatası kalıcı olarak giderilir. `InventoryHeaderLayoutMath` hizalaması, `0 B/frame` önbellek ve `SeaChart` modalı / `Dialogue_UI.IsShowingDialogue` koruması tamdır.

### 📦 7. `StackSizeBoost` (`v1.3.6`) — Güvenli Yığın Limitleri ([Detaylar](mods/StackSizeBoost/README.md))

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Oklar ve mühimmat |
| `1` | **`1`** _(korunur)_ | Aletler, silahlar, ekipman, sırt çantaları, piller, mataralar, planlar |

- Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help` (`yığın` terminolojisi, `Eldeki: Yok`, yerelleştirilmiş `DisplayName` önceliği); `CachedEnabled`/`CachedLogModifiedSummary` önbelleği, `OnDestroy` temizliği (`ClearCacheOnQuit`) ve `RaftQoL` **Sırala** motoruyla tam uyum.

### 🗺️ 8. `SeaChart` (`v1.4.0`) — Varsayılan Stratejik Minimap, Dinamik Yarı-3D Otopilot ve Deniz Haritası ([Detaylar](mods/SeaChart/README.md))

- **Varsayılan Stratejik Minimap & `M` Ekranı Kip Seçicisi:** Küçük HUD minimap (`F10`) varsayılan olarak **`Stratejik` (`MinimapDisplayMode.Strategic`)** kiple açılır: deliksiz **128 hücreli** 2.5D sal silüeti ve havuzlanmış **24 segmentli** seyir izini **sıfır `Camera.Render()`** maliyetiyle çizer. **`M` Tam Ekran Deniz Haritası** üst çubuğundaki `Minimap: Stratejik / Yarı-3D` butonu ve sağ yan paneldeki segmentli seçiciyle anında ve kalıcı olarak `Stratejik ↔ Yarı-3D` geçişi yapılır.
- **6 Bağlamlı Dinamik Yarı-3D Otopilot (`Semi3DDynamicDirector`):** `Yarı-3D` seçildiğinde kamera, oyuncunun bakış yönüne (yatay + dikey), gidiş/sal sürüklenme yönüne, su derinliğine ve bağlama (**Güverte**, **Açık Deniz Seyri**, **Yüzey Yüzüşü**, **Sualtı Dalışı**, **Ada Keşfi**, **Yüksek Rakım**) göre açı, yakınlaştırma ve ileri odak kaydırmasını akıcı biçimde uyarlar. Tüm işaretçiler **1:1 piksel kilitlidir**; perspektif FOV konisi, dönüş yatışı, sualtı yüzey opaklık sönümü + dinamik yakın kırpma kesiti + batimetrik/gece ortam ışığı tabanı, keskin **`320×320` RT** ve **Windows D3D11 + Linux Proton/DXVK `0 B/frame`** performansı sunar.
- **Kanonik `WorldGuid` Kalıcılığı, `Seyir` Sekmesi & Co-op Senkronu:** Harita ilerlemesi `SaveAndLoad.WorldGuid` tabanlı `world_<guid>.chart` dosyasına atomik kaydedilir; `Crafting/Navigation` (`Seyir`) sekmesinde `Deniz Haritası` adıyla üretilir ve `[RSM|1|REQ]` ile Host ↔ Client kilit, pin ve hız eşlenir. 15/15 radar/konum etiketi `PlayerCompass` ile %100 eşittir.

### 👥 9. `CrewStatusHud` (`v1.1.1`) — Zarif Co-op Baş Üstü Ekip Durum Barları ([Detaylar](mods/CrewStatusHud/README.md))

- **Kompakt Boyutlandırma, Ortalı Nick & Doğal Mesafe/Opaklık (`F11`):** Barlar **%30 küçültülmüş** (`110×9` ana, `53×7` alt, `4.5px` nefes), nick **%10 büyütülüp** (`12.8pt`) barların tam üzerine ortalanmıştır (durum rozetleri nickin üstünde ortalı açılır). Perspektif mesafe ölçeğiyle (`1.00 → 0.46`) uzaklaştıkça barlar doğal biçimde küçülür, `22m` ötesinde barlar tamamen kaybolur (`30m` tam gizleme); sakin odak dışı opaklık (`~0.42`) yalnızca nişangâh üstündeyken veya hasar anında `0.72` seviyesine yumuşakça yükselir.
- **Sıfır Sahte `BAYGIN`, `0 B/kare` Delegate & Doğrudan P2P Senkron (`[RSC|1|...]`):** `IsSeaChartModalOpen` reflection boxing çağrısı `Delegate.CreateDelegate` (`0 B/kare`) ile değiştirildi; uzak oyuncularda senkronlanmayan `Stats.IsDead` okuması yerine `Player.OnRespawnComplete`, dinamik `SteamId` bağlama, doğrudan `Message_IngameChat` (`RPC`/`SendP2P` + Host `RPCExclude`) ve sınırlı `[RSC|1|REQ]` tekrar denemesi ile durum rozetleri anlık ve hatasız çalışır.

---

## 📦 Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!** Doğrudan **[v3.7.0 sürüm sayfasından](https://github.com/mo4tal/raft-simplified/releases/tag/v3.7.0)** hazır `.zip` paketini indirip kurabilirsiniz.

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır; bu yüzden **iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. v3.7.0 sürüm sayfasını aç"] --> B{"BepInEx 5 zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum (emin değilsen bunu seç)" --> C["İndir: RaftSimplified-v3.7.0-Full.zip (BepInEx 5 + 9 Mod + Kurucular)"]
    B -- "Evet (yalnızca güncelleme)" --> D["İndir: RaftSimplified-v3.7.0-ModOnly.zip (9 Mod DLL'i + Kurucular)"]
    C --> E{"İşletim sistemin?"}
    D --> E
    E -- "Windows" --> F["ZIP'i çıkar, KUR-WINDOWS.bat çift tıkla (Başlatma Seçeneği GEREKMEZ)"]
    E -- "Linux / Steam Deck" --> G["ZIP'i çıkar, bash install-linux.sh çalıştır + Başlatma Seçeneği ekle"]
    F --> H["Steam'den Raft'ı başlat"]
    G --> H
```

| Paket | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **[`RaftSimplified-v3.7.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-Full.zip)** *(Önerilen)* | **İlk kez kuranlar** (Windows ve Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + 9 mod DLL'i + `BepInEx.cfg` yaşam döngüsü zırhı + modern tek tık kurucular + `KURULUM-*.txt` + `SHA256SUMS.txt` |
| **[`RaftSimplified-v3.7.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-ModOnly.zip)** | Zaten `BepInEx 5` kurulu olanlar / önceki sürümden güncelleyenler | Yalnızca 9 mod DLL'i + `BepInEx.cfg` zırhı + modern kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

> [!IMPORTANT]
> İndirdiğiniz dosyayı doğrulamak için [`SHA256SUMS-v3.7.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/SHA256SUMS-v3.7.0.txt) kullanın: Linux'ta `sha256sum -c SHA256SUMS-v3.7.0.txt`, Windows PowerShell'de `Get-FileHash .\RaftSimplified-v3.7.0-Full.zip -Algorithm SHA256`.

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[`RaftSimplified-v3.7.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-Full.zip)** dosyasını indirin.
2. ZIP'e **sağ tıklayın → "Tümünü Ayıkla..."** ile bir klasöre çıkarın *(ZIP içinden doğrudan `.bat` çalıştırmayın)*.
3. Çıkan klasördeki **`KUR-WINDOWS.bat`** dosyasına **çift tıklayın**.
   - SmartScreen *"Windows kişisel bilgisayarınızı korudu"* derse: **`Ek bilgi`** → **`Yine de çalıştır`**.
   - Kurucu Steam/Raft klasörünü tüm disklerde otomatik bulur, kayıtlarınızı `Belgeler\RaftSimplified-Backups\` altına yedekler, 9 modu kurar ve kurulumu doğrular.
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

1. **[`RaftSimplified-v3.7.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.7.0/RaftSimplified-v3.7.0-Full.zip)** dosyasını indirip bir klasöre çıkarın.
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
    │       ├── TurkishLocalization.dll        ◀── %100 Türkçe + SDF font motoru (Insert)
    │       ├── CrewStatusHud.dll              ◀── Co-op ekip baş üstü durum barları (F11)
    │       ├── BarrelLootBoost.dll            ◀── Saf ADD varil loot + Sağ Üst Toast UI (F8)
    │       ├── MobHealthBar.dll               ◀── Kompakt & saydam yaratık can barları (F6)
    │       ├── HarvestEverything.dll          ◀── Güvenli çevre hasadı (F9)
    │       ├── PlayerCompass.dll              ◀── Üst HUD pusulası + harita pinleri (F7)
    │       ├── SeaChart.dll                   ◀── Stratejik & Dinamik Yarı-3D minimap (F10) & Harita (M)
    │       ├── RaftQoL.dll                    ◀── +N bildirim + 2x zırh + Sırala (tıklama düzeltmeli)
    │       └── StackSizeBoost.dll             ◀── Yığın limiti (20 -> 50)
    ├── config/
    │   ├── BepInEx.cfg                        ◀── HideManagerGameObject = true zırhı
    │   └── com.mo4tal.raft.*.cfg              ◀── Her modun ayarları (ilk açılışta oluşur)
    └── LogOutput.log
```

---

## ✅ Modların Çalıştığını 30 Saniyede Doğrula

Oyunu bir kez açtıktan sonra `Raft/BepInEx/LogOutput.log` içinde 9 modun yüklendiğini görmelisiniz:

```text
[Info   :   BepInEx] Loading [TurkishLocalization 1.2.0]
[Info   :   BepInEx] Loading [CrewStatusHud 1.1.1]
[Info   :   BepInEx] Loading [BarrelLootBoost 3.1.4]
[Info   :   BepInEx] Loading [HarvestEverything 1.1.1]
[Info   :   BepInEx] Loading [MobHealthBar 1.1.4]
[Info   :   BepInEx] Loading [PlayerCompass 1.1.5]
[Info   :   BepInEx] Loading [SeaChart 1.4.0]
[Info   :   BepInEx] Loading [RaftQoL 1.3.4]
[Info   :   BepInEx] Loading [StackSizeBoost 1.3.6]
[Message:   BepInEx] Chainloader startup complete
```

Ardından oyunda: `Insert` → menüler Türkçe olur · `F7` → üstte pusula · `F6` → yaratık can barları · `F11` → co-op ekip durum barları · `F8` → sağ üst varil rozeti · `F9` → çevre hasadı kipi · Araştırma Masası'ndan açıp `Seyir` sekmesinden ürettikten sonra `F10` → Stratejik minimap & `M` → tam ekran Deniz Haritası (üst çubuk veya sağ panelden anında `Stratejik ↔ Yarı-3D` geçişi).

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada oynayabilir. **Tüm oyuncular aynı `v3.7.0` paketini ve aynı `.cfg` oranlarını kullanmalıdır.**

| Mod | Senkron Davranışı |
| :--- | :--- |
| `TurkishLocalization`, `MobHealthBar`, `PlayerCompass` | Tamamen yerel (yalnızca senin ekranın); karşı tarafın modu olmasa da sorun çıkarmaz. |
| `CrewStatusHud` | Vanilla Can/Durum her oyuncuda görünür; tam açlık/susuzluk/nefes barları adaptif saf ASCII `[RSC\|1\|...]` protokolüyle senkronlanır (tek oyunculuda `0` paket). |
| `BarrelLootBoost`, `RaftQoL` | Ortak Evre, Konvoy kayıtları, Efsanevi ganimet ve sal savunma uyarıları saf ASCII `[RSG\|1\|...]` paketleriyle tüm ekibe duyurulur. |
| `SeaChart` | Tarif öğrenme, harita üretimi ve pin ekleme/silme olayları vanilla RPC yerine saf ASCII `[RSM\|1\|...]` protokolüyle senkronlanır; `.rgd` kayıtlarına dokunmaz. |
| `HarvestEverything` | Herkes kendi aletiyle hasat eder; isteğe bağlı `SyncPropBreakInMultiplayer` ile `[RSH\|1\|BREAK\|...]` paketleri kırılan nesneleri eşler. |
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

# 2. 9 modu Release derle (0 uyarı / 0 hata) ve tüm testleri çalıştır
make build
make test

# 3. Yerel kurulum (önce kayıt yedeği)
make backup-saves && make deploy

# 4. v3.7.0 Full + ModOnly Release ZIP'leri + SHA256SUMS
make pack-release VERSION=3.7.0
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` ile doğrulanmış sınıf, metod ve kanca haritası (`I2.Loc`, `Network_Player`, `PlayerStats`, `PersonController`, `ButtonSound`, `AzureSkyController`, `AI_NetworkBehaviour`, hasat, pusula ve `SeaChart` dâhil)
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi, mod yaşam döngüsü ve paketleme akışı
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — Otomatik Python + C# xUnit doğrulama matrisi, kısayol tablosu ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
