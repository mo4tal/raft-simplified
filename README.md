# 🛶 Raft Simplified (`v3.0.1`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı; **tam Türkçe arayüz**, keskin SDF tipografi, yeni HUD araçları ve vanilla estetiğine sadık oynanış iyileştirmeleri sunan **7 modluk** koleksiyon. Aynı mod dosyaları hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde birebir çalışır ve co-op odalarında senkron kalır.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#-kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [✨ v3.0.1 Yenilikleri](#-v301-yenilikleri) · [🎁 7 Mod & Kısayollar](#-7-mod-tek-bakışta) · [📦 İndir](#-kurulum-rehberi-oyuncular-için) · [🪟 Windows](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modların-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & Kaldırma](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme--test)

> [!TIP]
> **Doğrudan indir (`v3.0.1`):** [`RaftSimplified-v3.0.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-Full.zip) *(ilk kurulum, önerilen)* · [`RaftSimplified-v3.0.1-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-ModOnly.zip) *(BepInEx zaten kuruluysa)* · [`SHA256SUMS-v3.0.1.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/SHA256SUMS-v3.0.1.txt) · [Sürüm notları](https://github.com/mo4tal/raft-simplified/releases/tag/v3.0.1)

---

## ✨ v3.0.1 Yenilikleri

| Alan | Ne Değişti? |
| :--- | :--- |
| 🛠️ **v3.0.1 Başlangıç Düzeltmesi** | `TurkishLocalization v1.0.1` içinde `I2.Loc.LocalizationManager.InitializeIfNeeded() → UpdateSources()` başlangıç akışındaki sonsuz özyineleme (`StackOverflowException`) donması giderildi; deterministik `SoftDependency` yükleme sırası ve tüm modlarda `Player.log` SDF font yüzü (`Arial` / OS dinamik font) hatalarını sıfırlayan paylaşımlı `Noto` SDF çözücüsü eklendi. |
| 🇹🇷 **Tam Türkçe Raft** | `TurkishLocalization`: **1.179** gerçek `I2.Loc` terimi, oyunun **Ayarlar → Genel → Dil** menüsüne yerleşik `Türkçe` seçeneği ve `□` kutu karakteri üretmeyen dinamik SDF font motoru. |
| 🔎 **Keskin Arayüz** | `BarrelLootBoost v3.0.1`: bulanık/kesik `ChineseRocks` yazılar, boş `[ ] [ ]` sayfa düğmeleri ve yarıda kesilen satırlar kök nedenleriyle düzeltildi; tüm panel SDF `TextMeshProUGUI` ile yeniden tasarlandı. |
| ❤️ **Yaratık Can Barı** | `MobHealthBar v1.0.1`: vanilla görsel dilinde, RPG gecikmeli hasar izli, her mesafede net ve kare başına **`0 B`** bellek tahsisli can barları. |
| 🪓 **Çevre Hasadı** | `HarvestEverything v1.0.1`: ada çevresindeki ağaç, kaya, kasa ve enkazı aletinle kırıp kaynağa dönüştür; sal, yaratık ve hikâye nesneleri kesin korumalı, kayıt dosyasına dokunmaz. |
| 🧭 **HUD Pusulası** | `PlayerCompass v1.0.1`: ekranın üstünde Türkçe yönlü pusula şeridi; **Sal**, **co-op arkadaşları** ve **Alıcı (Receiver)** hedef işaretleri. |
| ⚡ **Optimizasyon** | `RaftQoL v1.1.1` ve `StackSizeBoost v1.3.1`: önbellekli sıfır tahsisli UI yolları, Türkçe Unicode uyumlu sohbet geri bildirimi ve daha hızlı slot senkronizasyonu. |
| 🧰 **Kurulum & Test** | 7 modu tek ZIP'te paketleyen Windows/Linux tek tık kurucular, çakışmasız kısayol sözleşmesi ve **405 otomatik test** (365 C# xUnit + 40 Python platform testi). |

---

## 🎁 7 Mod Tek Bakışta

| Mod | Sürüm | Varsayılan Kısayol | Kısaca |
| :--- | :---: | :---: | :--- |
| [`TurkishLocalization`](mods/TurkishLocalization/README.md) | `1.0.1` | `Insert` | Türkçe ↔ önceki dil anlık geçiş; tüm menü, HUD, eşya, blok ve hikâye metinleri Türkçe |
| [`MobHealthBar`](mods/MobHealthBar/README.md) | `1.0.1` | `F6` | Yaratık can barlarını aç/kapat |
| [`PlayerCompass`](mods/PlayerCompass/README.md) | `1.0.1` | `F7` | Üst HUD pusulasını aç/kapat |
| [`BarrelLootBoost`](mods/BarrelLootBoost/README.md) | `3.0.1` | `F8` | Varil rehberi / ilerleme rozetini aç/kapat |
| [`HarvestEverything`](mods/HarvestEverything/README.md) | `1.0.1` | `F9` | Çevre hasadı kipini aç/kapat (güvenlik tuşu) |
| [`RaftQoL`](mods/RaftQoL/README.md) | `1.1.1` | — | `+N` bildirim birleştirme, 2x zırh savunması, envanter **Sırala** butonu *(isteğe bağlı tuş: `InventorySortHotkey`)* |
| [`StackSizeBoost`](mods/StackSizeBoost/README.md) | `1.3.1` | — | Güvenli envanter & sandık yığın limitleri (`20 → 50`) |

> [!NOTE]
> **Kısayollar birbirleriyle çakışmaz.** Raft'ın kendi `F1–F11` / `Insert` işleyicileri yalnızca hile modunda (`Cheat.UseCheats`) çalıştığı için normal oyunda vanilla tuşlarla da çakışma olmaz. Tüm kısayollar sohbet yazarken veya tuş ataması yapılırken devre dışıdır ve `BepInEx/config/com.mo4tal.raft.*.cfg` dosyalarından değiştirilebilir. *(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilirsiniz.)*

---

### 🇹🇷 1. `TurkishLocalization` (`v1.0.1`) — Tam Türkçe Raft & Dinamik SDF Font Motoru ([Detaylar](mods/TurkishLocalization/README.md))

- **1.179 gerçek `I2Languages` terimi:** Ana menü, ayarlar (Genel / Kontroller / Grafik / Ses), HUD ve etkileşim ipuçları, üretim menüsü, radar/alıcı, pil, görev eşyaları, **305 eşya** ve **238 blok** için ad + açıklama, ayrıca **87 Not Defteri hikâye sayfası** (Radyo Kulesi'nden Utopia'ya). `{[ItemX]}` gibi yer tutucular ve `@` ayraçları birebir korunur.
- **Oyunun kendi dil menüsünde:** `Türkçe` (`tr`) doğrudan `LanguageSourceData` içine kaydedilir; **Ayarlar → Genel → Dil** listesinden seçilebilir. `Insert` ile oyun içinde anında Türkçe ↔ önceki dil geçişi yapılır.
- **Dinamik SDF font motoru (`FontFallbackManager`):** Raft'ın paketli dinamik Unicode fontlarını (`NotoSemiCondensedRussianRegular` / `Bold`) ve önbellekli dinamik SDF `TMP_FontAsset` yedeğini kullanır; `ç ğ ı İ ö ş ü` harflerinde Windows'ta da Proton'da da `□` oluşmaz. Eski `UI.Text` fontları yalnızca Türkçe aktifken yükseltilir, başka dile geçildiğinde **orijinal fontlar geri yüklenir**.
- **Kültür güvenliği:** `CultureInfo.CurrentCulture` **hiçbir işletim sistemi dilinde değiştirilmez** (Türkçe Windows dahil). `tr-TR` büyük harf dönüşümü (`i → İ`, `ı → I`) yalnızca ekrana çizilen yerelleştirilmiş başlıklara uygulanır; RichText etiketleri ve yer tutucular korunur. Eski `Localize` bileşeninin sızmasını engelleyen kök-nesne koruması vardır.
- **Kendi çevirini ekle:** `BepInEx/config/` altındaki UTF-8 `.tsv` / `.json` geçersiz kılma dosyalarıyla terimleri özelleştirebilirsiniz.

### 🛢️ 2. `BarrelLootBoost` (`v3.0.1`) — Saf ADD Ganimet, 15 Seviye Rehber & Yeniden Tasarlanan Keskin Arayüz ([Detaylar](mods/BarrelLootBoost/README.md))

- **%100 Saf ADD:** Elle, basılı tutarak (`PickupChanneling`), kancayla (`Hook`) veya toplama ağıyla (`ItemCollector`) alınan her varil/kasa ganimeti vanilla değerin **üstüne** eklenir (`5` tahta + `+5` bonus = **`10`**). 4 katmanlı olasılık motoru, `+5x / +7x / +10x` Konvoy ikramiyeleri ve Soft Pity koruması korunur.
- **Bulanık arayüz hatası kökten düzeltildi:**
  1. **Bulanık ALL-CAPS yazı:** Panel, küçük puntoda bilinear bulanıklaşan ve sahte kalınlıkla harf gövdeleri birbirine karışan statik `ChineseRocks` bitmap fontunu kullanıyordu → dinamik SDF `TextMeshProUGUI` (`SDFAA`) ile değiştirildi.
  2. **Boş `[ ] [ ]` düğmeler:** Sayfa düğmelerinin etiketi hiç atanmıyordu → düğmeler artık görünür `‹` / `0 / 15` / `›` kümesi.
  3. **Kesik satırlar & sarkan `|`:** Sabit yükseklikli `Truncate` kutular → kelime sarma + otomatik ölçekleme; hiçbir satır kesilmez.
- **Yeni tasarım:** Sağ üstte kompakt `F8` ahşap kapsül rozeti, envanterde (`Tab`) `416×306` **Sal İlerlemesi & Ufuk Konvoyu** kartı (envanter ızgarası ve `RaftQoL` **Sırala** butonuyla çakışmaz), 9-dilimli prosedürel ahşap/parşömen dokular.
- **Doğal Türkçe:** 15 seviye unvanı, rehber metinleri ve 15 bölümlük **Ufuk Konvoyu** seyir defteri doğal Türkçe; ağ paketleri (`[RSG|1|...]`) geriye dönük uyumlu **saf ASCII** kalır. `TurkishLocalization` yoksa sohbet mesajları otomatik temiz ASCII'ye düşer.
- **`0 B/kare`:** Değerler değişmedikçe hiçbir string üretilmez; `WorldGuid` ve araştırma masası sorguları önbellekli.

### ❤️ 3. `MobHealthBar` (`v1.0.1`) — RPG × Vanilla Yaratık Can Barı ([Detaylar](mods/MobHealthBar/README.md))

- **Her mesafede net:** Dünya uzayı kanvas yerine `1920×1080` referanslı **Screen-Space Overlay** + yarım piksel hizalama; 10–35 m'de titreme/bulanıklık yok.
- **RPG gecikmeli hasar izi:** Ana bar anında düşer, fildişi/altın iz `~0.22 sn` tutunup yumuşakça kayar; isteğe bağlı `-15` darbe göstergesi. Boss/Alfa yaratıklara (Anne Ayı, Gergedan Köpekbalığı, Alfa Sırtlan) altın çerçeve.
- **Tam Türkçe yaratık adları** (Köpekbalığı, Martı, Taş Atan Kuş, Sırtlan…) ve isim etiketi verilmiş evcil hayvanların özel adları; tam canlı evcil hayvanlar varsayılan olarak gizli.
- **Host & Client uyumlu, `0 B/frame`:** `AI_NetworkBehaviour` ve bağımsız `Seagull` sınıfı Harmony yaşam döngüsü kancalarıyla izlenir, `Network_Entity.Damage` + canlı `Stat_Health` okuması kullanılır. Dünya yüklenirken (`WorldHasBeenRecieved`) yaşanan kayıt yarışı düzeltildi. `Update` içinde `FindObjectsOfType` / `GetComponent` yok; sabit widget havuzu ve çakışma çözücü.

### 🪓 4. `HarvestEverything` (`v1.0.1`) — Hikâye ve Sal Güvenli Çevre Hasadı ([Detaylar](mods/HarvestEverything/README.md))

- **Sıfırdan (clean-room) yazıldı:** Ada çevresindeki dekoratif ağaç, çalı, kaya, kasa, varil, çit, hurda ve enkazı **Balta (`Axe.OnAxeHit`)**, **Pala (`Machete.OnMeleeHit`)**, **Kürek (`Shovel.DigDown`)** ve su altında **Kanca (`Hook.HandleGathering`)** ile 2–8 vuruşta kırıp malzeme türüne uygun kaynak (`Plank`, `Stone`, `Scrap`, `MetalOre`, tohum/meyve…) kazandırır.
- **Kesin koruma matrisi (`HarvestSafetyClassifier`):** Oyuncunun salı ve tüm blokları/makineleri, oyuncular, yaratıklar, araçlar, ada zemini (`Terrain`) ve hikâye nesneleri (görev eşyaları, notlar, bulmacalar, kart okuyucular, asansörler, NPC'ler) **asla kırılmaz** (`ProtectStoryObjects = true`).
- **Kayıt dosyası güvenliği:** `Landmark.landmarkItems` dizisi değiştirilmez, sahte ağ kimliği üretilmez, `.rgd` kaydına dokunulmaz; mod istenildiği an kurulup kaldırılabilir.
- **Co-op:** Host ve client kendi aletleriyle hasat yapar; isteğe bağlı `SyncPropBreakInMultiplayer` ile kırılan nesneler ayrı bir ASCII protokolüyle (`[RSH|1|BREAK|...]`) eşlenir. `F9` ile inşa sırasında anında güvenli kipe geçilir.

### 🧭 5. `PlayerCompass` (`v1.0.1`) — Üst HUD Pusulası & Dinamik Hedefler ([Detaylar](mods/PlayerCompass/README.md))

- **Keskin SDF pusula şeridi:** Üst ortada `15°` + `5°` kadranlı kayar şerit, anlık derece (`0..359`) ve Türkçe yönler (`K, KD, D, GD, G, GB, B, KB`; istenirse İngilizce). `800p` Steam Deck'ten `4K`'ya kadar net.
- **Hedef işaretleri:** **Co-op arkadaşları** (ad + mesafe), **Sal** işareti (salın üzerindeyken gizli; `20 m`'de belirir, `16 m`'de kaybolur — çift eşikli histerezis) ve bataryası açık **Alıcı (`Reciever`)** kilitli hikâye noktası / radar sinyali. İsteğe bağlı kişisel işaret (`QuickPingKey`) `WorldShiftManager.ResetToCenter` dünya kaydırmasına karşı korunur.
- **`0 B/frame`:** Derece/mesafe metinleri önceden önbelleğe alınır; 72 kadran + 16 hedef yuvası sabit havuzda, aynı kerterizdeki etiketler çakışmasız yerleştirilir.

### 🛡️ 6. `RaftQoL` (`v1.1.1`) — Bildirim Birleştirici, 2x Zırh & Envanter Sırala ([Detaylar](mods/RaftQoL/README.md))

- `+1 +1 +1` toplama bildirimlerini aktif vanilla satırında tek `+N` olarak birleştirir (sabit tampon, sıfır tahsis).
- Zırhlı / güçlendirilmiş temeller saldırı altında **tam `2.0x`** efektif cana sahiptir (kesirli hasar biriktirici, `.rgd` alanı kirletilmez) ve soğumalı global savunma uyarısı gönderir.
- Oyuncu envanterine (`Tab`) sandıklardaki vanilla **Sırala** butonu eklenir; kuşanılmış ekipmana ve hotbar dizilimine dokunmadan sıfır kayıpla birleştirir/sıralar.
- **v1.1.0:** Önbellekli metin tabloları, `TurkishLocalization` algılayan Unicode sohbet uyarıları ve `BarrelLootBoost` v3 kartıyla çakışmasız buton yerleşimi.

### 📦 7. `StackSizeBoost` (`v1.3.1`) — Güvenli Yığın Limitleri ([Detaylar](mods/StackSizeBoost/README.md))

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Oklar ve mühimmat |
| `1` | **`1`** _(korunur)_ | Aletler, silahlar, ekipman, sırt çantaları, piller, mataralar, planlar |

- **v1.3.0:** Türkçe Unicode uyumlu `/stackstats`, `/stackstats reload`, `/stackstats help`; gereksiz sahne taraması yapmayan hızlı slot senkronizasyonu ve `RaftQoL` **Sırala** motoruyla tam uyum.

---

## 📦 Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!** Doğrudan **[v3.0.1 sürüm sayfasından](https://github.com/mo4tal/raft-simplified/releases/tag/v3.0.1)** hazır `.zip` paketini indirip kurabilirsiniz.

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır; bu yüzden **iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. v3.0.1 sürüm sayfasını aç"] --> B{"BepInEx 5 zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum (emin değilsen bunu seç)" --> C["İndir: RaftSimplified-v3.0.1-Full.zip (BepInEx 5 + 7 Mod + Kurucular)"]
    B -- "Evet (yalnızca güncelleme)" --> D["İndir: RaftSimplified-v3.0.1-ModOnly.zip (7 Mod DLL'i + Kurucular)"]
    C --> E{"İşletim sistemin?"}
    D --> E
    E -- "Windows" --> F["ZIP'i çıkar, KUR-WINDOWS.bat çift tıkla (Başlatma Seçeneği GEREKMEZ)"]
    E -- "Linux / Steam Deck" --> G["ZIP'i çıkar, bash install-linux.sh çalıştır + Başlatma Seçeneği ekle"]
    F --> H["Steam'den Raft'ı başlat"]
    G --> H
```

| Paket | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **[`RaftSimplified-v3.0.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-Full.zip)** *(Önerilen)* | **İlk kez kuranlar** (Windows ve Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + 7 mod DLL'i + `BepInEx.cfg` yaşam döngüsü zırhı + tek tık kurucular + `KURULUM-*.txt` + `SHA256SUMS.txt` |
| **[`RaftSimplified-v3.0.1-ModOnly.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-ModOnly.zip)** | Zaten `BepInEx 5` kurulu olanlar / önceki sürümden güncelleyenler | Yalnızca 7 mod DLL'i + `BepInEx.cfg` zırhı + kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

> [!IMPORTANT]
> İndirdiğiniz dosyayı doğrulamak için [`SHA256SUMS-v3.0.1.txt`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/SHA256SUMS-v3.0.1.txt) kullanın: Linux'ta `sha256sum -c SHA256SUMS-v3.0.1.txt`, Windows PowerShell'de `Get-FileHash .\RaftSimplified-v3.0.1-Full.zip -Algorithm SHA256`.

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[`RaftSimplified-v3.0.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-Full.zip)** dosyasını indirin.
2. ZIP'e **sağ tıklayın → "Tümünü Ayıkla..."** ile bir klasöre çıkarın *(ZIP içinden doğrudan `.bat` çalıştırmayın)*.
3. Çıkan klasördeki **`KUR-WINDOWS.bat`** dosyasına **çift tıklayın**.
   - SmartScreen *"Windows kişisel bilgisayarınızı korudu"* derse: **`Ek bilgi`** → **`Yine de çalıştır`**.
   - Kurucu Steam/Raft klasörünü tüm disklerde otomatik bulur, kayıtlarınızı `Belgeler\RaftSimplified-Backups\` altına yedekler, 7 modu kurar ve kurulumu doğrular.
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

1. **[`RaftSimplified-v3.0.1-Full.zip`](https://github.com/mo4tal/raft-simplified/releases/download/v3.0.1/RaftSimplified-v3.0.1-Full.zip)** dosyasını indirip bir klasöre çıkarın.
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
    │       ├── BarrelLootBoost.dll            ◀── Saf ADD varil loot + 15 seviye + Konvoy (F8)
    │       ├── MobHealthBar.dll               ◀── Yaratık can barları (F6)
    │       ├── HarvestEverything.dll          ◀── Güvenli çevre hasadı (F9)
    │       ├── PlayerCompass.dll              ◀── Üst HUD pusulası (F7)
    │       ├── RaftQoL.dll                    ◀── +N bildirim + 2x zırh + Sırala
    │       └── StackSizeBoost.dll             ◀── Yığın limiti (20 -> 50)
    ├── config/
    │   ├── BepInEx.cfg                        ◀── HideManagerGameObject = true zırhı
    │   └── com.mo4tal.raft.*.cfg              ◀── Her modun ayarları (ilk açılışta oluşur)
    └── LogOutput.log
```

---

## ✅ Modların Çalıştığını 30 Saniyede Doğrula

Oyunu bir kez açtıktan sonra `Raft/BepInEx/LogOutput.log` içinde 7 modun yüklendiğini görmelisiniz:

```text
[Info   :   BepInEx] Loading [TurkishLocalization 1.0.1]
[Info   :   BepInEx] Loading [BarrelLootBoost 3.0.1]
[Info   :   BepInEx] Loading [HarvestEverything 1.0.1]
[Info   :   BepInEx] Loading [MobHealthBar 1.0.1]
[Info   :   BepInEx] Loading [PlayerCompass 1.0.1]
[Info   :   BepInEx] Loading [RaftQoL 1.1.1]
[Info   :   BepInEx] Loading [StackSizeBoost 1.3.1]
[Message:   BepInEx] Chainloader startup complete
```

Ardından oyunda: `Insert` → menüler Türkçe olur · `F7` → üstte pusula · `F6` → yaratık can barları · `F8` → sağ üst varil rozeti · `F9` → çevre hasadı kipi.

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada oynayabilir. **Tüm oyuncular aynı `v3.0.1` paketini ve aynı `.cfg` oranlarını kullanmalıdır.**

| Mod | Senkron Davranışı |
| :--- | :--- |
| `TurkishLocalization`, `MobHealthBar`, `PlayerCompass` | Tamamen yerel (yalnızca senin ekranın); karşı tarafın modu olmasa da sorun çıkarmaz. |
| `BarrelLootBoost`, `RaftQoL` | Ortak Evre, Konvoy kayıtları, Efsanevi ganimet ve sal savunma uyarıları saf ASCII `[RSG|1|...]` paketleriyle tüm ekibe duyurulur. |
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

# 2. 7 modu Release derle (0 uyarı / 0 hata) ve 405 otomatik testi çalıştır
make build
make test

# 3. Yerel kurulum (önce kayıt yedeği)
make backup-saves && make deploy

# 4. v3.0.1 Full + ModOnly Release ZIP'leri + SHA256SUMS
make pack-release VERSION=3.0.1
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` ile doğrulanmış sınıf, metod ve kanca haritası (`I2.Loc`, `AI_NetworkBehaviour`, hasat ve pusula hedefleri dahil)
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi, mod yaşam döngüsü ve paketleme akışı
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — 405 otomatik test, kısayol matrisi ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
