# 🛶 Raft Simplified (`v2.0.0`)

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı, hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı mod dosyalarıyla sorunsuz çalışan, vanilla estetiğine sadık ve co-op senkronlu mod koleksiyonu.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [🎁 Mevcut Modlar (`v2.0.0`)](#mevcut-modlar) · [📦 Hangi Paketi İndirmeliyim?](#kurulum-rehberi-oyuncular-için) · [🪟 Windows Kurulumu](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modun-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & SSS](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme)

---

## Mevcut Modlar

### 🛢️ 1. `BarrelLootBoost` (`v2.0.0`) — Saf ADD Ganimet, 15 Seviye Rehberi & Ufuk Konvoyu Lore ([Detaylar](mods/BarrelLootBoost/README.md))

Denizdeki tüm varil/kasa çeşitleri (`Pickup_Floating_Barrel`, `Pickup_Floating_Box`, `LandmarkCrate*`) **elle**, **kancayla (`Hook`)**, **toplama ağıyla (`ItemCollector`)** veya **basılı tutularak (`PickupChanneling`)** toplandığında vanilla ganimeti asla ezmeden (**%100 Saf ADD / Üstüne Ekleme**) zenginleştirir:

- **Saf ADD Garantisi (`Vanilla + Bonus`):** Varilden normalde `5` tahta çıkacaksa ve mod `+5` tahta bonusu verirse sonuç `5`'e sabitlenmez; orijinal loot'un üstüne eklenerek **`10` tahta** verir (ekranda da tek satırda **`+10`** olarak görünür).
- **Her Varilde 4 Katmanlı Olasılıklı Eşya Motoru + Soft Pity:**
  - **Temel Yapı Takviyesi (`%42`):** `+1..3` `Plank`, `Plastic`, `Thatch`, `Rope`, `Nail`, `Stone`, `Clay`, `Sand`
  - **Zanaat & Ara Bileşen (`%22`):** `+1..2` evreye uygun `Scrap`, `VineGoo`, `Glass`, `Bolt`, `Hinge`, `MetalOre`, `CopperOre`, `CircuitBoard`, `Wool`, `HoneyComb`, `ExplosivePowder`, `TitaniumOre`
  - **Taze Erzak & Mutfak (`%16`):** `+1..2` taze meyve, tohum, merhem, bal ve pişmiş yemekler (`Coconut`, `Mango`, `Pineapple`, `Cooked_Salmon`, `HealingSalve`, `Claybowl_HeartyStew`, `ClayPlate_BBQ` vb.)
  - **Nadir Okyanus Yadigârı (`%5`):** `+1` `FishingBait_*`, `HealingSalve_Good`, `SharkBait`, `Battery*`, külçeler, `TradeToken`, müzik kasetleri (`Cassette_*`)
  - **Konvoy İkramiye Kademeleri (`%5` `+5x`, `%3` `+7x`, `%1` `+10x`):** `3` varil ardışık patlama soğuması + `16` boş varil sonrası devreye giren **Soft Pity** şanssızlık koruması.
- **15 Detaylı Seviye (`Evre 0..4` × `Derece I..III`) ve Komutsuz Rehber Arayüzü:**
  - **Sağ Üst Minimal HUD Rozeti (`F8` ile aç/kapa):** Ekranı doldurmadan Ortak Sal Evresini, açılan Konvoy Kayıtlarını (`X/15`) ve kişisel seviyenizi (`Sv.1..15`, XP ve `+%` bereket bonusu) gösterir.
  - **Envanter (`Tab`) Rehber & Lore Kartı:** Komut yazmaya gerek kalmadan bir sonraki evreye geçmek için hangi araştırma/tarif/hikâye adasının gerektiğini açıkça listeler ve açılan Lore hikâyelerini `<` / `>` oklarıyla okutur.
- **15 Bölümlük "Ufuk Konvoyu" Lore Hikâyesi & Sıfır Sohbet Spam'i:**
  - Normal varillerde sohbet penceresine **sürekli "şunu buldun" yazılmaz**.
  - Seviye ve teknoloji evresi ilerledikçe varillerden sırayla **15 mühürlü Ufuk Konvoyu seyir kaydı (`UFUK-01..15`)** ve o hikâyeye özel yadigâr ödülleri çıkar; yeni Evre, yeni Lore kaydı ve Efsanevi kasa olayları **tüm co-op odasına (Global)** duyurulur.
- **Kutu (`□`) Karakter Sorunsuz ASCII Türkçe Arayüz:** Raft'ın oyun içi fontlarının desteklemediği Türkçe harfler (`ğ, ü, ş, ı, İ, ö, ç`) tüm oyun içi UI ve sohbet mesajlarında temiz İngilizce/ASCII alfabesiyle çizilir.

---

### 🛡️ 2. `RaftQoL` (`v1.0.0`) — `+N` Bildirim Birleştirici, 2x Zırh Canı & Envanter `Sort` ([Detaylar](mods/RaftQoL/README.md))

- **Genel Eşya Bildirimi Birleştirme (`+1 +1 +1` → Tek Seferde `+N`):** Varillerden, toplama ağlarından (`ItemCollector`), kancadan veya yerden eşya toplarken alt alta akan `+1, +1, +1` bildirimlerini aktif vanilla satırında anlık birleştirerek tek seferde **`+3`**, **`+8`** olarak gösterir.
- **Zırhlandırılmış Zeminler İçin Saldırıda `2x` Dayanıklılık + Global Uyarı:** Metal zırhlı temeller (`FoundationArmor` / `Block.Reinforced`) ve güçlendirilmiş sağlam ahşap temeller / gelişmiş ağlar (`Solid Foundation` / `Advanced Collection Net`) köpekbalığı vb. saldırılar altındayken `.rgd` kayıt dosyasını bozmadan **tam `2.0x` efektif cana** (`20` yerine `40` ısırık dayanımına) sahiptir. Saldırı başladığında tüm odaya soğumalı global savunma uyarısı gönderir.
- **Oyuncu Envanterinde Vanilla Sırala (`Sort`) Butonu:** Sandıklardaki orijinal `sortButton` bileşenini oyuncu envanterine (`Tab`) ekler. Kuşanılmış ekipmanlara (sırt çantası, zırh, palet) ve hotbar silah sırasına dokunmadan hotbar'daki yarım yığınları tamamlar, çantadaki tüm eşyaları sıfır eşya/dayanıklılık kaybı garantisiyle birleştirip sıralar.

---

### 📦 3. `StackSizeBoost` (`v1.2.0`) — Güvenli Envanter & Sandık Yığın Limiti ([Detaylar](mods/StackSizeBoost/README.md))

Envanter, hotbar, sırt çantası ve tüm sandıklardaki istiflenebilir (`StackSize > 1`) eşyaların yığın limitlerini güvenli şekilde artırır (`2.5x`, temiz 5'in katına yuvarlama, tavan `250`):

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `CopperIngot`, `TitaniumIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Yüksek stack'li ok ve mühimmatlar |
| `1` | **`1`** _(Korunur)_ | Aletler, silahlar, ekipman/zırhlar, sırt çantaları, piller, mataralar, planlar ve tarifler |

- **ASCII Türkçe Komutlar & Canlı Senkronizasyon:** Sohbete `/stackstats` yazarak aktif limitleri görebilir, `/stackstats reload` ile oyundan çıkmadan `.cfg` ayarlarını yenileyebilirsiniz.

---

## Kurulum Rehberi (Oyuncular İçin)

> [!TIP]
> **Kod indirmenize, Python veya .NET kurmanıza gerek yok!**
> Doğrudan **[Releases sayfasından](https://github.com/mo4tal/raft-simplified/releases/latest)** hazır `.zip` paketini indirip kurabilirsiniz.

### 📦 Hangi Paketi İndirmeliyim?

Raft, Windows ve Linux (Steam Proton) üzerinde aynı x64 Unity Mono ikilisini çalıştırır. Bu yüzden **her iki işletim sistemi de aynı evrensel ZIP paketini** kullanır:

```mermaid
flowchart TD
    A["1. Releases sayfasını aç<br/>github.com/mo4tal/raft-simplified/releases/latest"] --> B{"Bilgisayarında BepInEx 5<br/>zaten kurulu mu?"}
    B -- "Hayır / İlk kurulum<br/>(Emin değilsen bunu seç)" --> C["⬇️ İndir: RaftSimplified-v2.0.0-Full.zip<br/>(BepInEx 5 + 3 Mod + Otomatik Kurucu)"]
    B -- "Evet, zaten BepInEx var<br/>(Sadece güncelleme)" --> D["⬇️ İndir: RaftSimplified-v2.0.0-ModOnly.zip<br/>(Yalnızca 3 Mod DLL'i + Kurucu)"]
    C --> E{"İşletim Sistemin?"}
    D --> E
    E -- "🪟 Windows" --> F["ZIP'i çıkar -> KUR-WINDOWS.bat çift tıkla<br/>(Steam Başlatma Seçeneği GEREKMEZ)"]
    E -- "🐧 Linux / Steam Deck" --> G["ZIP'i çıkar -> bash install-linux.sh çalıştır<br/>+ Steam Başlatma Seçeneği ekle"]
    F --> H["🎮 Steam'den Raft'ı Başlat!"]
    G --> H
```

| Paket Adı | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **`RaftSimplified-v2.0.0-Full.zip`** *(Önerilen)* | **İlk kez kuranlar** (hem Windows hem Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + `BarrelLootBoost.dll`, `RaftQoL.dll`, `StackSizeBoost.dll` + `BepInEx.cfg` yaşam döngüsü zırhı + Tek tık kurucular |
| **`RaftSimplified-v2.0.0-ModOnly.zip`** | Bilgisayarında zaten `BepInEx 5` kurulu olanlar | Yalnızca 3 mod DLL'i + `BepInEx.cfg` zırhı + Tek tık kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[Son Sürüm (Releases)](https://github.com/mo4tal/raft-simplified/releases/latest)** sayfasından **`RaftSimplified-v2.0.0-Full.zip`** dosyasını indirin.
2. İndirilen `.zip` dosyasına **sağ tıklayın → "Tümünü Ayıkla..."** diyerek bir klasöre çıkarın *(örneğin Masaüstü)*.
   - *Önemli: ZIP içindeki dosyaları çıkarmadan doğrudan ZIP içinden `.bat` çalıştırmayın.*
3. Çıkan klasördeki **`KUR-WINDOWS.bat`** dosyasına **çift tıklayın**.
   - **Windows Defender SmartScreen** *"Windows kişisel bilgisayarınızı korudu"* penceresi açarsa: **`Ek bilgi`** → **`Yine de çalıştır`** butonuna tıklayın.
   - Kurucu otomatik olarak Steam/Raft klasörünüzü tüm disklerde bulur, kayıt yedeğinizi `Belgeler\RaftSimplified-Backups\` içine alır ve kurulumu doğrular.
4. **Steam'den Raft'ı normal şekilde başlatın!**

> [!NOTE]
> Windows kullanıcılarının Steam **Başlatma Seçenekleri (Launch Options)** alanına herhangi bir kod yazmasına **GEREK YOKTUR**.

<details>
<summary><b>Yöntem 2 — Windows Manuel Kurulum (Script çalıştırmadan sürükle-bırak)</b></summary>

1. *(Önerilen)* `Win + R` → `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User` klasörünü yedekleyin.
2. Steam Kütüphanesinde **Raft → Sağ Tık → Yönet → Yerel dosyalara göz at** seçeneğine tıklayın.
3. İndirdiğiniz ZIP içindeki **`winhttp.dll`**, **`doorstop_config.ini`**, **`.doorstop_version`** ve **`BepInEx`** klasörünü doğrudan **`Raft.exe` dosyasının yanına** sürükleyip bırakın.
4. Steam'den Raft'ı başlatın.

</details>

---

## 🐧 Linux / Steam Proton / Steam Deck Kurulumu

1. **[Son Sürüm (Releases)](https://github.com/mo4tal/raft-simplified/releases/latest)** sayfasından **`RaftSimplified-v2.0.0-Full.zip`** dosyasını indirin ve bir klasöre çıkarın.
2. Çıkan klasörde terminal açın ve çalıştırın:
   ```bash
   bash install-linux.sh
   ```
3. **Zorunlu Son Adım (Yalnızca Linux / Proton / Steam Deck):**
   Steam → **Raft → Sağ Tık → Özellikler → Genel → Başlatma Seçenekleri** alanına yapıştırın:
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
    │       ├── BarrelLootBoost.dll            ◀── Saf ADD varil loot + 15 seviye + Konvoy Lore
    │       ├── RaftQoL.dll                    ◀── +N bildirim + 2x zırh canı + Envanter Sort
    │       └── StackSizeBoost.dll             ◀── Envanter/sandık stack limiti (20 -> 50)
    ├── config/
    │   ├── BepInEx.cfg                        ◀── HideManagerGameObject = true zırhı
    │   ├── com.mo4tal.raft.barrel-loot-boost.cfg
    │   ├── com.mo4tal.raft.raft-qol.cfg
    │   └── com.mo4tal.raft.stack-size-boost.cfg
    └── LogOutput.log
```

---

## ✅ Modun Çalıştığını 30 Saniyede Doğrula

Oyunu bir kez açtıktan sonra `Raft/BepInEx/LogOutput.log` içinde şu satırları görmelisiniz:

```text
[Info   :   BepInEx] Loading [BarrelLootBoost 2.0.0]
[Info   :BarrelLootBoost] BarrelLootBoost v2.0.0 yuklendi (Saf ADD + 15 Seviye + Konvoy Lore)...
[Info   :   BepInEx] Loading [RaftQoL 1.0.0]
[Info   :   RaftQoL] RaftQoL v1.0.0 yuklendi. BildirimBirlestirici=True | ZirhDayanikliligi=2x (Aktif=True) | EnvanterSortButonu=True
[Info   :   BepInEx] Loading [StackSizeBoost 1.2.0]
[Info   :StackSizeBoost] StackSizeBoost v1.2.0 yuklendi. Carpan=2.5x (5'e yuvarlama=True, tavan=250)
```

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada tam senkron oynayabilir. Ortak Evre, Ufuk Konvoyu Lore kayıtları, Efsanevi ganimetler ve köpekbalığı sal savunma uyarıları tüm ekibe otomatik yayınlanır. Detaylar: [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md)

---

## 🛠️ Geliştiriciler İçin (Kaynaktan Derleme & Test)

```bash
# 1. Ortam sağlık kontrolü
make doctor

# 2. Tüm modları Release olarak derle ve 158 otomatik testi (Python + C# xUnit) çalıştır
make build
make test

# 3. Evrensel v2.0.0 Full + ModOnly Release ZIP paketlerini üret
make pack-release VERSION=2.0.0
```

### Teknik Belgeler
- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — `Assembly-CSharp.dll` doğrulamalı sınıf, metod ve serileştirme haritası
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katmanlı platform mimarisi ve mod yaşam döngüsü
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum, kişisel/global senkronizasyon ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — `158` otomatik test katmanı, arayüz ve komut referansı
- [docs/ROADMAP.md](docs/ROADMAP.md) — Uygulanan modlar ve gelecek planları
