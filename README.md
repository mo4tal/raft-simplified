# 🛶 Raft Simplified (`v3.5.0`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı; **%100 Türkçe arayüz & seslendirme altyazıları (`1.838` aktif `I2Languages` terimi)**, **Co-op Baş Üstü Ekip Durum Barları (`CrewStatusHud`)**, **dinamik Yarı-3D Su & Rölyef HUD Minimap + Parşömen Deniz Haritası (`SeaChart`)**, **sağ üst zengin Toast bildirim kartları**, kompakt/şeffaf yaratık can barları ve vanilla estetiğine sadık oynanış iyileştirmeleri sunan **9 modluk** koleksiyon. Aynı mod dosyaları hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde birebir çalışır ve co-op odalarında senkron kalır.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#-kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [✨ v3.5.0 Yenilikleri](#-v350-yenilikleri) · [🎁 9 Mod & Kısayollar](#-9-mod-tek-bakışta) · [🗺️ SeaChart Haritası](#️-8-seachart-v130--dinamik-yarı-3d-minimap-3d-su-yüzeyi-ve-parşömen-deniz-haritası-detaylar) · [📦 İndir](#-kurulum-rehberi-oyuncular-için) · [🪟 Windows](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modların-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & Kaldırma](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme--test)

> [!TIP]
> **Doğrudan indir (`v3.5.0`):** [`RaftSimplified-v3.5.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-Full.zip) *(ilk kurulum, önerilen)* · [`RaftSimplified-v3.5.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-ModOnly.zip) *(BepInEx zaten kuruluysa)* · [`SHA256SUMS-v3.5.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/SHA256SUMS-v3.5.0.txt) · [Sürüm notları](https://github.com/mo4tal/raft-simplified/releases/tag/v3.5.0)

---

## ✨ v3.5.0 Yenilikleri

| Alan | Ne Değişti? |
| :--- | :--- |
| 🗺️ **Co-op Harita Kilidi Kalıcılığı & %100 Senkron Hız (`SeaChart v1.3.0`)** | Harita kaydı artık `SaveAndLoad.WorldGuid` kanonik dünya kimliğine (`world_<guid>.chart`) bağlanır, `SaveWorld`/`RestoreWorld` anlarında otomatik kaydedilir ve eski `v1.2.1` dosyalarını veri kaybı olmadan birleştirir. İstemciler dünya yüklendikten sonra `[RSM\|1\|REQ]` ile çift yönlü el sıkışır; kim üretirse üretsin oyundan çıkıp girildiğinde "tekrar yap" sorunu tamamen biter. Sal hızı (`SeaChartTelemetryKinematics`), dünya kayması (`WorldShift`) korumalı yer değiştirme + `sqrt(networkVelocity)` + Host otoriter `[RSM\|1\|TELEM]` yayınıyla Host ve Client'ta (hem minimapte hem `[M]` haritada) virgülden sonraki basamağa kadar eşittir. |
| 🌊 **Yarı-3D Gerçek Yükseklik, 3D Su Yüzeyi, Tam Katman/LOD & Aç/Kapa Anahtarları (`SeaChart v1.3.0`)** | `IsometricProjectionMath` gerçek `+ deltaY * cos(pitch)` 3B yükseklik projeksiyonu ve 3B ışınla sıfır paralakslı pin tıklaması eklendi. `Semi3DReliefRenderer` katman maskesine eksik `BakedBlocks`, `Tree`, `Debris`, `RaycastInteractable`, `Anchor`, `EverythingRaft`, `Entity` ve `LocalPlayer` katmanları ile dinamik `QualitySettings.lodBias` eklendi. Yalnızca `Camera.Render()` içinde etkinleşen (`finally` ile kapanan, ana kameraya sızmayan) optimize 3D deniz yüzeyi düzlemi ve hareketsizken `<= 6 Hz` uyarlamalı GPU tasarrufu getirildi. `[M]` yan panelindeki 6 canlı anahtarla (`3D`, `Su`, `Detay`, `Izgara`, `Oklar`, `Telemetri`) her özellik anında açılıp kapatılabilir. |
| 👥 **Zarif Baş Üstü Ekip Barları & Sahte `BAYGIN` Onarımı (`CrewStatusHud v1.1.0` & `PlayerCompass v1.1.4`)** | Raft'ta uzak oyuncuların pasif can yenilemesi ağdan senkronlanmadığı için sahte `BAYGIN` üreten uzak `Stats.IsDead` / `vanillaHp <= 0` hatası ile yapışkan bayrak kilidi tamamen kaldırıldı (`Player.OnRespawnComplete` + dinamik `SteamId` bağlama + doğrudan `Message_IngameChat` el sıkışması). Barlar **%30 küçültüldü** (`110×9` ana, `53×7` alt), nick **%10 büyütülüp** (`12.8pt`) tam ortalandı, perspektif mesafe ölçeği (`1.00 → 0.46`) + `22m` ötesinde bar kaybolması (`30m` tam gizleme) ve rahatsız etmeyen sakin bağlamsal opaklık (`~0.42` boşta / `0.72` odakta) eklendi. |
| 📦 **Modern, Derli Toplu Kurucular ve Rehberler (`Windows` + `Linux Proton`)** | `KUR-WINDOWS.bat`, `KALDIR-WINDOWS.bat`, `install-windows.ps1`, `install-linux.sh`, `KURULUM-WINDOWS.txt`, `KURULUM-LINUX.txt`, `doctor.py` ve `deploy-local.py` emoji kalabalığı olmadan temiz kutu tipografisi, `[1/5]..[5/5]` adım akışı, hizalı doğrulama/kısayol tabloları ve TTY/renk uyumlu modern tasarımla yenilendi. |

---

## 🎁 9 Mod Tek Bakışta

| Mod | Sürüm | Varsayılan Kısayol | Kısaca |
| :--- | :---: | :---: | :--- |
| [`TurkishLocalization`](mods/TurkishLocalization/README.md) | `1.1.1` | `Insert` | %100 `I2Languages` Türkçe çeviri, dinamik SDF font (`BestFit minSize=12`), tabela desteği & sıfır OS fontu |
| [`CrewStatusHud`](mods/CrewStatusHud/README.md) | `1.1.0` | `F11` | `%30` kompakt barlar, `%10` ortalı isim, mesafeyle küçülme/kaybolma, sakin opaklık & sıfır sahte `BAYGIN` |
| [`MobHealthBar`](mods/MobHealthBar/README.md) | `1.1.3` | `F6` | Vanilla ahşap + terakota/adaçayı kompakt yaratık can barları (`Dialogue_UI` / `SeaChart` uyumlu) |
| [`PlayerCompass`](mods/PlayerCompass/README.md) | `1.1.4` | `F7` | Üst HUD pusulası, `SeaChart` pinleri, temiz acil durum köprüsü & menü çakışma koruması |
| [`BarrelLootBoost`](mods/BarrelLootBoost/README.md) | `3.1.3` | `F8` | Saf ADD varil loot, `PlayerCompass` tarzı kenarlıksız F8 rozeti, vanilya `Tab` kartı & `[RSG]` rölesi |
| [`HarvestEverything`](mods/HarvestEverything/README.md) | `1.1.0` | `F9` | Sınırlı `Landmark` taraması, Layer `15/27`, `Shovel.ChannelItem` ve vignette HUD hapı |
| [`SeaChart`](mods/SeaChart/README.md) | `1.3.0` | `F10` / `M` | `WorldGuid` co-op kalıcılığı, 3D su/yükseklik/tam katman, senkron hız & 6 canlı katman anahtarı |
| [`RaftQoL`](mods/RaftQoL/README.md) | `1.3.2` | — | `+N` birleştirme, `2x` zırh savunması & raycaster'lı `Inventory_Player` Sırala (`[↓≡]`) butonu |
| [`StackSizeBoost`](mods/StackSizeBoost/README.md) | `1.3.5` | — | Güvenli envanter & sandık yığın limitleri (`20 → 50`) ve sıcak parşömen sohbet etiketi |

> [!NOTE]
> **Kısayollar birbirleriyle çakışmaz.** Raft'ın kendi `F1–F11` / `Insert` işleyicileri yalnızca hile modunda (`Cheat.UseCheats`) çalıştığı için normal oyunda vanilla tuşlarla da çakışma olmaz. Tüm kısayollar sohbet yazarken veya tuş ataması yapılırken devre dışıdır ve `BepInEx/config/com.mo4tal.raft.*.cfg` dosyalarından değiştirilebilir. *(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilirsiniz.)*

---

### 🇹🇷 1. `TurkishLocalization` (`v1.1.1`) — %100 Türkçe Raft & Dinamik SDF Font Motoru ([Detaylar](mods/TurkishLocalization/README.md))

- **%100 `I2Languages` kapsamı (`Story/*` seslendirme altyazıları & `SeaChart` dâhil):** Ana menü, ayarlar, HUD ve etkileşim ipuçları, üretim menüsü, tüm eşya (`Item/SeaChart_Parchment` dâhil) ve blok ad/açıklamaları ile Not Defteri sayfalarının yanı sıra Radyo Kulesi, Vasagatan, Balboa, Karavan Kasabası, Tangaroa, Varuna Noktası, Temperance ve Utopia **sesli not / NPC diyalog altyazılarının** tamamını (`1.838` aktif `I2Languages` metin terimi) Türkçeye çevirir; `{[ItemX]}` yer tutucuları, taslak/tarif eşlikleri ve `@` ayraçları birebir korunur.
- **Oyunun kendi dil menüsünde:** `Türkçe` (`tr`) doğrudan `LanguageSourceData` içine kaydedilir; **Ayarlar → Genel → Dil** listesinden seçilebilir. `Insert` ile oyun içinde anında Türkçe ↔ önceki dil geçişi yapılır.
- **Dinamik SDF font motoru, Tabela Desteği & Slot Miktar Koruması (`FontFallbackManager` + `LegacyTextFontPolicy`):** Raft'ın paketli dinamik Unicode fontlarını (`NotoSemiCondensedRussianRegular` / `Bold`) ve `ÂâÎîÛû` + tipografik noktalama glifleriyle ısıtılmış dinamik SDF `TMP_FontAsset` yedeğini kullanır. `Slot`/`Hotbar` ve maliyet kutularındaki vanilla fontlar korunurken boş `UI.Text` nesneleri artık yanlışlıkla `ChineseRocks`'a kilitlenmez; `Text.set_text` hafif postfix'i ve ahşap tabela (`TextWriterObject`) font desteği ile `Cached*` sıfır kilitli ayar önbelleği içerir.
- **Kültür güvenliği & Özel çeviri:** `CultureInfo.CurrentCulture` hiçbir işletim sistemi dilinde değiştirilmez. `BepInEx/config/` altındaki UTF-8 `.tsv` / `.json` dosyalarıyla terimleri özelleştirebilirsiniz.

### 🛢️ 2. `BarrelLootBoost` (`v3.1.3`) — Saf ADD Ganimet, Vanilla × `PlayerCompass` Arayüzü & Co-op Rölesi ([Detaylar](mods/BarrelLootBoost/README.md))

- **%100 Saf ADD:** Elle, basılı tutarak (`PickupChanneling`), kancayla (`Hook`) veya toplama ağıyla (`ItemCollector`) alınan her varil/kasa ganimeti vanilla değerin **üstüne** eklenir (`5` tahta + `+5` bonus = **`10`**). 4 katmanlı olasılık motoru, `+5x / +7x / +10x` Konvoy ikramiyeleri ve Soft Pity koruması korunur.
- **Sağ Üst Zengin Geçici Toast Bildirimleri (`ToastNotificationQueue`):** Otomatik Konvoy seyir kayıtları (`UFUK-01..15`), ustalık seviyesi artışları, evre açılışları ve Tier 1/2/3 ikramiye bildirimleri sağ üstteki 3 yuvalı ahşap/parşömen kartlarda gösterilir (`MirrorAutomaticEventsToChat = false`). `SeaChart` modal haritası (`IsMapModalOpen`) ve `Dialogue_UI.IsShowingDialogue` altyazıları açıkken örtüşmeyi önlemek için kartlar ve `F8` rozeti gizlenir, süreler otomatik duraklatılır.
- **Paylaşımlı Köprü, SDF Kontrast & Uyarlamalı Konum:** `EnqueueExternalToast` ile `RaftQoL` ve `SeaChart` olaylarını taşır; `F8` HUD satırlarında tek geçişli SDF `Underlay` gölgesi, `ÂâÎîÛû` glif ön ısıtması, `Varuna Noktası` / `Elektrikli Eritme Fırını` terim birliği, `text[0] != '['` `O(1)` sohbet çıkışı, atomik `.tsv` kayıt ve `OnDestroy` GPU temizliğiyle `0 B/kare` çalışır.

### ❤️ 3. `MobHealthBar` (`v1.1.3`) — Vanilla Raft Ahşap × Terakota/Adaçayı Yaratık Can Barı ([Detaylar](mods/MobHealthBar/README.md))

- **Daha küçük, şeffaf ve net:** Standart barlar (`128×10 px`), Boss/Alfa barları (`188×13 px`), ayarlanabilir `BarOpacity = 0.78`, `1920×1080` **Screen-Space Overlay** + yarım piksel hizalama, tek geçişli SDF `Underlay` ve RPG gecikmeli hasar izi (`~0.22 sn`).
- **Terim Birliği, `0 B/frame` & Ekran Sınırı Korumalı:** Yaratık kataloğu `TurkishLocalization` ile eşitlenmiştir (`Çığlıkçı Kuş`, `Beyaz Çığlıkçı Kuş`, `Sinsi Sıçan`, `Laboratuvar Sıçanı`); `_canvasRect.rect` kenar kırpma ve `DestroyIfQuitting` GPU temizliği içerir.

### 🪓 4. `HarvestEverything` (`v1.1.0`) — Sınırlı `Landmark`, Katman `15/27` & Kürek Hasadı ([Detaylar](mods/HarvestEverything/README.md))

- **Sıfırdan (clean-room) yazıldı:** Ada çevresindeki dekoratif ağaç, çalı, kaya, kasa, varil, çit, hurda ve enkazı **Balta (`Axe`)**, **Pala (`Machete`)**, **Kürek (`Shovel`)** ve su altında **Kanca (`Hook`)** ile 2–8 vuruşta kırıp kaynak kazandırır; sal, bloklar, yaratıklar, `Terrain` ve hikâye nesneleri **asla kırılmaz**.
- **`v1.0.4` Optimizasyonu, Modal/Altyazı Koruması & Kayıt Güvenliği:** `CachedEnabled`, `CachedShowCrosshairIndicator`, `CachedHarvestRange`, `_cachedHarvestMask` ve `O(1)` `text[0] != '['` sohbet çıkışı ile `0 B/frame` çalışır; `SeaChart` modal haritası ve `Dialogue_UI.IsShowingDialogue` altyazıları açıkken `F9` HUD hapı otomatik gizlenir. `Landmark.landmarkItems` ve `.rgd` kaydına dokunulmaz.

### 🧭 5. `PlayerCompass` (`v1.1.4`) — Tasarım Ölçütü Üst HUD Pusulası & Dinamik Hedefler ([Detaylar](mods/PlayerCompass/README.md))

- **Keskin SDF pusula şeridi:** Üst ortada `15°` + `5°` kadranlı kayar şerit, anlık derece (`0..359`) ve Türkçe yönler (`K, KD, D, GD, G, GB, B, KB`). `ResolveSafeCompassLayout` ile yan HUD sınırlarını korur.
- **Hedefler, Harita Pinleri & Acil Durum Köprüsü:** Co-op arkadaşları, Sal (`20 m / 16 m`), aktif Alıcılar, `SeaChart` özel pinleri (`CompassExternalMarkerApi`) ve `CrewStatusExternalApi` üzerinden baygın/kritik co-op arkadaşlarını nabız atan kırmızı-kehribar renk ve `⚠` ile öne çıkarır (`0 B/frame`).

### 🛡️ 6. `RaftQoL` (`v1.3.2`) — Raycaster'lı `Inventory_Player` Sırala, +N Birleştirme & 2x Zırh ([Detaylar](mods/RaftQoL/README.md))

- `+1 +1 +1` toplama bildirimlerini aktif vanilla satırında tek `+N` olarak birleştirir; zırhlı temeller saldırıda **tam `2.0x`** efektif cana sahiptir (kesirli hasar biriktirici, `O(1)` `[RSG|1|...]` çıkışı, sağ üst Toast uyarısı).
- Oyuncu envanterine (`Tab`) ekipman ve hotbar korumalı vanilla **Sırala (`[↓≡]`)** butonu eklenir; `InventoryHeaderLayoutMath` ile **"Envanter"** panelini ebeveyn alır, `SortButtonOffsetX/Y` önbelleklemesiyle `0 B/frame` çalışır ve `SeaChart` modalı / `Dialogue_UI.IsShowingDialogue` açıkken otomatik gizlenir.

### 📦 7. `StackSizeBoost` (`v1.3.5`) — Güvenli Yığın Limitleri ([Detaylar](mods/StackSizeBoost/README.md))

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Oklar ve mühimmat |
| `1` | **`1`** _(korunur)_ | Aletler, silahlar, ekipman, sırt çantaları, piller, mataralar, planlar |

- Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help`; `CachedEnabled`/`CachedLogModifiedSummary` önbelleği, `OnDestroy` temizliği (`ClearCacheOnQuit`) ve `RaftQoL` **Sırala** motoruyla tam uyum.

### 🗺️ 8. `SeaChart` (`v1.3.0`) — Dinamik Yarı-3D Minimap, 3D Su Yüzeyi ve Parşömen Deniz Haritası ([Detaylar](mods/SeaChart/README.md))

- **Kanonik `WorldGuid` Kalıcılığı & Çift Yönlü Co-op El Sıkışması:** Harita ilerlemesi `SaveAndLoad.WorldGuid` tabanlı `world_<guid>.chart` dosyasına `SaveWorld`/`RestoreWorld` kancalarıyla atomik kaydedilir; eski `v1.2.1` kayıtları otomatik birleştirilir. İstemci yükleme tamamlanınca `[RSM|1|REQ]` ile Host'la karşılıklı kilit + pin + köken eşler; oyundan çıkıp girince tekrar üretim isteme sorunu tamamen giderilmiştir.
- **Yarı-3D Gerçek Yükseklik, Tam Katman/LOD & Optimize 3D Su Yüzeyi (`F10`):** `IsometricProjectionMath` gerçek `+ deltaY * cos(pitch)` yüksekliği ve 3B ışın pin tıklaması uygular; `BakedBlocks`, `Tree`, `Debris`, `RaycastInteractable`, `Anchor`, `EverythingRaft`, `Entity` ve `LocalPlayer` katmanları + dinamik `lodBias` sayesinde eksik/delikli model oluşmaz. Yalnızca `Camera.Render()` içinde etkinleşen 3D su yüzeyi düzlemi su altı tabanlarını doğal turkuaz derinlikle örter; hareketsizken `<= 6 Hz` uyarlamalı tasarrufla yüksek FPS korur.
- **%100 Senkron Sal Hızı & 6 Canlı Katman Anahtarı (`M`):** `SeaChartTelemetryKinematics` ve Host `[RSM|1|TELEM]` yayınıyla Host ve Client birebir aynı hızı, çapa durumunu, sürüklenme okunu ve gökyüzü saatini görür. `[M]` yan panelindeki 6 anahtarla (`3D`, `Su`, `Detay`, `Izgara`, `Oklar`, `Telemetri`) her katman oyun içinde anında açılıp kapatılabilir.

### 👥 9. `CrewStatusHud` (`v1.1.0`) — Zarif Co-op Baş Üstü Ekip Durum Barları ([Detaylar](mods/CrewStatusHud/README.md))

- **Kompakt Boyutlandırma, Ortalı Nick & Doğal Mesafe/Opaklık (`F11`):** Barlar **%30 küçültülmüş** (`110×9` ana, `53×7` alt, `4.5px` nefes), nick **%10 büyütülüp** (`12.8pt`) barların tam üzerine ortalanmıştır (durum rozetleri nickin üstünde ortalı açılır). Perspektif mesafe ölçeğiyle (`1.00 → 0.46`) uzaklaştıkça barlar doğal biçimde küçülür, `22m` ötesinde barlar tamamen kaybolur (`30m` tam gizleme); sakin odak dışı opaklık (`~0.42`) yalnızca nişangâh üstündeyken veya hasar anında `0.72` seviyesine yumuşakça yükselir.
- **Sıfır Sahte `BAYGIN` Hatası & Doğrudan P2P Senkron (`[RSC|1|...]`):** Uzak oyuncularda senkronlanmayan `Stats.IsDead` okuması ve yapışkan bayrak kilidi kaldırıldı; `Player.OnRespawnComplete`, dinamik `SteamId` bağlama, doğrudan `Message_IngameChat` (`RPC`/`SendP2P` + Host `RPCExclude`) ve sınırlı `[RSC|1|REQ]` tekrar denemesi ile durum rozetleri anlık ve hatasız çalışır.

---

## 📦 Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!** Doğrudan **[v3.5.0 sürüm sayfasından](https://github.com/mo4tal/raft-simplified/releases/tag/v3.5.0)** hazır `.zip` paketini indirip kurabilirsiniz.

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır; bu yüzden **iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. v3.5.0 sürüm sayfasını aç"] --> B{"BepInEx 5 zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum (emin değilsen bunu seç)" --> C["İndir: RaftSimplified-v3.5.0-Full.zip (BepInEx 5 + 9 Mod + Kurucular)"]
    B -- "Evet (yalnızca güncelleme)" --> D["İndir: RaftSimplified-v3.5.0-ModOnly.zip (9 Mod DLL'i + Kurucular)"]
    C --> E{"İşletim sistemin?"}
    D --> E
    E -- "Windows" --> F["ZIP'i çıkar, KUR-WINDOWS.bat çift tıkla (Başlatma Seçeneği GEREKMEZ)"]
    E -- "Linux / Steam Deck" --> G["ZIP'i çıkar, bash install-linux.sh çalıştır + Başlatma Seçeneği ekle"]
    F --> H["Steam'den Raft'ı başlat"]
    G --> H
```

| Paket | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **[`RaftSimplified-v3.5.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-Full.zip)** *(Önerilen)* | **İlk kez kuranlar** (Windows ve Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + 9 mod DLL'i + `BepInEx.cfg` yaşam döngüsü zırhı + modern tek tık kurucular + `KURULUM-*.txt` + `SHA256SUMS.txt` |
| **[`RaftSimplified-v3.5.0-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-ModOnly.zip)** | Zaten `BepInEx 5` kurulu olanlar / önceki sürümden güncelleyenler | Yalnızca 9 mod DLL'i + `BepInEx.cfg` zırhı + modern kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

> [!IMPORTANT]
> İndirdiğiniz dosyayı doğrulamak için [`SHA256SUMS-v3.5.0.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/SHA256SUMS-v3.5.0.txt) kullanın: Linux'ta `sha256sum -c SHA256SUMS-v3.5.0.txt`, Windows PowerShell'de `Get-FileHash .\RaftSimplified-v3.5.0-Full.zip -Algorithm SHA256`.

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[`RaftSimplified-v3.5.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-Full.zip)** dosyasını indirin.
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

1. **[`RaftSimplified-v3.5.0-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.5.0/RaftSimplified-v3.5.0-Full.zip)** dosyasını indirip bir klasöre çıkarın.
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
    │       ├── SeaChart.dll                   ◀── Dinamik Yarı-3D minimap (F10) & Harita (M)
    │       ├── RaftQoL.dll                    ◀── +N bildirim + 2x zırh + Sırala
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
[Info   :   BepInEx] Loading [TurkishLocalization 1.1.1]
[Info   :   BepInEx] Loading [CrewStatusHud 1.1.0]
[Info   :   BepInEx] Loading [BarrelLootBoost 3.1.3]
[Info   :   BepInEx] Loading [HarvestEverything 1.1.0]
[Info   :   BepInEx] Loading [MobHealthBar 1.1.3]
[Info   :   BepInEx] Loading [PlayerCompass 1.1.4]
[Info   :   BepInEx] Loading [SeaChart 1.3.0]
[Info   :   BepInEx] Loading [RaftQoL 1.3.2]
[Info   :   BepInEx] Loading [StackSizeBoost 1.3.5]
[Message:   BepInEx] Chainloader startup complete
```

Ardından oyunda: `Insert` → menüler Türkçe olur · `F7` → üstte pusula · `F6` → yaratık can barları · `F11` → co-op ekip durum barları · `F8` → sağ üst varil rozeti · `F9` → çevre hasadı kipi · Araştırma Masası'ndan açıp ürettikten sonra `F10` → dinamik yarı-3D minimap & `M` → tam ekran parşömen harita.

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada oynayabilir. **Tüm oyuncular aynı `v3.5.0` paketini ve aynı `.cfg` oranlarını kullanmalıdır.**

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

# 4. v3.5.0 Full + ModOnly Release ZIP'leri + SHA256SUMS
make pack-release VERSION=3.5.0
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` ile doğrulanmış sınıf, metod ve kanca haritası (`I2.Loc`, `Network_Player`, `PlayerStats`, `AzureSkyController`, `AI_NetworkBehaviour`, hasat, pusula ve `SeaChart` dâhil)
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi, mod yaşam döngüsü ve paketleme akışı
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — `684` otomatik test (`60` Python + `624` C# xUnit), kısayol matrisi ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
