# 🛶 Raft Simplified

**Raft** (`Unity 2021.3.45f2 Mono`) için **BepInEx 5 + HarmonyX** tabanlı, hem **Windows** hem **Linux (Steam Proton / Steam Deck)** üzerinde aynı mod dosyalarıyla sorunsuz çalışan mod koleksiyonu ve geliştirme platformu.

[![CI](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml/badge.svg)](https://github.com/mo4tal/raft-simplified/actions/workflows/ci.yml)
[![Son Sürüm](https://img.shields.io/github/v/release/mo4tal/raft-simplified?label=S%C3%BCr%C3%BCm&color=2ea44f)](https://github.com/mo4tal/raft-simplified/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20Proton%20%7C%20Steam%20Deck-0078D6)](#kurulum-rehberi-oyuncular-için)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x%20%2B%20HarmonyX-orange)](https://github.com/BepInEx/BepInEx)
[![Lisans](https://img.shields.io/badge/Lisans-MIT-blue)](LICENSE)

> **Hızlı Gezinme:** [🎁 Mevcut Modlar](#mevcut-modlar) · [📦 Hangi Paketi İndirmeliyim?](#kurulum-rehberi-oyuncular-için) · [🪟 Windows Kurulumu](#-windows-kurulumu) · [🐧 Linux / Steam Deck](#-linux--steam-proton--steam-deck-kurulumu) · [📁 Klasör Görünümü](#-kurulum-sonrası-klasör-görünümü) · [✅ Doğrulama](#-modun-çalıştığını-30-saniyede-doğrula) · [🤝 Multiplayer](#-multiplayer-windows--linux-co-op) · [⚙️ Ayarlar & SSS](#️-ayarlar-kaldırma-ve-sorun-giderme) · [🛠️ Geliştirici](#️-geliştiriciler-için-kaynaktan-derleme)

---

## Mevcut Modlar

### 🛢️ `BarrelLootBoost` (`v1.2.0`) — [Detaylı Mod Dokümantasyonu](mods/BarrelLootBoost/README.md)

Denizdeki tüm varil/kasa çeşitleri (`Pickup_Floating_Barrel`, `Pickup_Floating_Box`, `LandmarkCrate*`) toplandığında **elle toplama**, **kanca (`Hook`)**, **toplama ağı (`ItemCollector`)** ve **çok tıklı ada kasaları (`PickupChanneling`)** dahil tek oturum merkezinde şans korumalı bonus, **taşmasız yığın dilimli dağıtım** ve **açılmış araştırmalara göre 5 evreli seviyelendirilmiş ganimet** verir:

| Kademe | İhtimal (`ChancePercent`) | Normal Loot Çarpanı | Yiyecek | Deri / Et *(Evre 1+)* | Ana İlerleme Malzemesi *(Evreye Göre)* | Yardımcı Malzeme | Tahta / Plastik |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Kademe 1** | `%5.0` | **`5x`** | `+5` | — | `+1..2` | `+1` | `+2` / `+3` |
| **Kademe 2** | `%3.0` | **`7x`** | `+5` | `+2` / `+3` | `+2..3` | `+1..2` | `+3` / `+5` |
| **Kademe 3** | `%1.0` | **`10x`** | `+8` | `+5` / `+5` | `+5..8` | `+2..4` | `+5` / `+8` |

- **Öğrenim Tabanlı 5 Evre (`Stage 0..4`):** Oyun başlangıcında sadece temel sal malzemeleri (`Scrap`, `Rope`, `Nail`, `Plank`, `Plastic`, `Cooked_Potato`/`Cooked_Beet`) düşer; `Smelter` / `MetalIngot`, `Reciever` / `CopperIngot`, `BiofuelExtractor` / `BioFuel` ve `Smelter_Electric` / `TitaniumIngot` ile hikâye adaları açıldıkça havuz otomatik yükselir.
- **Anti-Streak & Doğru Oran Motoru:** Bonus tetiklendikten sonra varsayılan `3` varil boyunca ardışık patlama engellenir; `.cfg` dosyasında nokta/virgül farkı güvenle ayrıştırılır.
- **Oyun İçi Sohbet Bildirimi & Komutlar:** Bonus tetiklendiğinde veya yeni evre açıldığında yerel sohbette renkli bilgi gösterir; sohbette `/barrelstats` (durum), `/barrelstats test` (1000 varil simülasyonu) ve `/barrelstats reset` (sayaç sıfırlama) komutlarını kullanabilirsiniz.

> [!NOTE]
> - `EnableProgressionScaling = false` yapılarak klasik düz ödül tablosuna dönülebilir.
> - Plan (`Blueprint_*`), yemek tarifi (`Recipe_*`) ve şapka gibi istiflenemeyen eşyalar varsayılan olarak `1` adet kalır.
> - Oyuncu atık kutuları (`Pickup_DropBox`), patlayıcı variller, tüccar kasaları ve hikâye kasaları (`Briefcase`, `Safe`) hariç tutulur.

### 📦 `StackSizeBoost` (`v1.1.0`) — [Detaylı Mod Dokümantasyonu](mods/StackSizeBoost/README.md)

Envanter, hotbar, sırt çantası ve tüm sandıklardaki istiflenebilir (`StackSize > 1`) eşyaların yığın limitlerini güvenli şekilde artırır (`2.5x`, temiz 5'in katına yuvarlama, tavan `250`):

| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `CopperIngot`, `TitaniumIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek ve bileşenler |
| `30` | **`75`** | Yüksek stack'li ok ve mühimmatlar |
| `1` | **`1`** _(Korunur)_ | Aletler, silahlar, ekipman/zırhlar, sırt çantaları, piller, mataralar, planlar ve tarifler |

- **Oyun İçi Komutlar & Canlı Senkronizasyon:** Sohbete `/stackstats` yazarak aktif çarpanı, güncellenen eşya sayısını, örnek dönüşümleri ve elinizdeki aktif eşyanın limitini görebilir; `/stackstats reload` ile oyundan çıkmadan `.cfg` ayarlarını yenileyebilirsiniz. Sahne geçişlerinde ve sandıklarda `Slot.itemInstance` limitleri otomatik senkronize edilir.
- **Kayıt & Multiplayer Güvenliği:** `RGD_Slot.itemAmount` (`short`) sınırı korunur; `com.mo4tal.raft.stack-size-boost.cfg` üzerinden kategori çarpanları ve `Plank:100` gibi eşya bazlı özel limitler tanımlanabilir.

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
    B -- "Hayır / İlk kurulum<br/>(Emin değilsen bunu seç)" --> C["⬇️ İndir: RaftSimplified-v1.3.0-Full.zip<br/>(BepInEx 5 + Modlar + Otomatik Kurucu)"]
    B -- "Evet, zaten BepInEx var<br/>(Sadece güncelleme)" --> D["⬇️ İndir: RaftSimplified-v1.3.0-ModOnly.zip<br/>(Yalnızca Mod DLL'leri + Kurucu)"]
    C --> E{"İşletim Sistemin?"}
    D --> E
    E -- "🪟 Windows" --> F["ZIP'i çıkar -> KUR-WINDOWS.bat çift tıkla<br/>(Steam Başlatma Seçeneği GEREKMEZ)"]
    E -- "🐧 Linux / Steam Deck" --> G["ZIP'i çıkar -> bash install-linux.sh çalıştır<br/>+ Steam Başlatma Seçeneği ekle"]
    F --> H["🎮 Steam'den Raft'ı Başlat!"]
    G --> H
```

| Paket Adı | Kimler İndirmeli? | İçerik |
| :--- | :--- | :--- |
| **`RaftSimplified-v1.3.0-Full.zip`** *(Önerilen)* | **İlk kez kuranlar** (hem Windows hem Linux) | BepInEx 5 (`winhttp.dll` + çekirdek) + `BarrelLootBoost.dll` & `StackSizeBoost.dll` + `BepInEx.cfg` yaşam döngüsü zırhı + Tek tık kurucular |
| **`RaftSimplified-v1.3.0-ModOnly.zip`** | Bilgisayarında zaten `BepInEx 5` kurulu olanlar | Yalnızca mod DLL'leri (`BarrelLootBoost.dll`, `StackSizeBoost.dll`) + `BepInEx.cfg` zırhı + Tek tık kurucular *(mevcut `.cfg` ayarlarınıza dokunmaz)* |

---

## 🪟 Windows Kurulumu

### Yöntem 1 — Tek Tık Otomatik Kurulum *(Önerilen)*

1. **[Son Sürüm (Releases)](https://github.com/mo4tal/raft-simplified/releases/latest)** sayfasından **`RaftSimplified-v1.3.0-Full.zip`** dosyasını indirin.
2. İndirilen `.zip` dosyasına **sağ tıklayın → "Tümünü Ayıkla..."** diyerek bir klasöre çıkarın *(örneğin Masaüstü)*.
   - *Önemli: ZIP içindeki dosyaları çıkarmadan doğrudan ZIP içinden `.bat` çalıştırmayın.*
3. Çıkan klasördeki **`KUR-WINDOWS.bat`** dosyasına **çift tıklayın**.
   - **Windows Defender SmartScreen** *"Windows kişisel bilgisayarınızı korudu"* penceresi açarsa: **`Ek bilgi`** → **`Yine de çalıştır`** butonuna tıklayın.
   - Kurucu otomatik olarak:
     - Steam Registry ve tüm mevcut disklerinizde Raft klasörünüzü bulur *(bulamazsa sizden yolu ister)*.
     - Varsa Raft kayıtlarınızın yedeğini `Belgeler\RaftSimplified-Backups\` içine alır.
     - Mevcut `.cfg` ayarlarınızı bozmadan mod ve BepInEx dosyalarını kopyalar ve kurulumu doğrular.
4. **Steam'den Raft'ı normal şekilde başlatın!**

> [!NOTE]
> Windows kullanıcılarının Steam **Başlatma Seçenekleri (Launch Options)** alanına herhangi bir kod yazmasına **GEREK YOKTUR**.

<details>
<summary><b>Yöntem 2 — Windows Manuel Kurulum (Script çalıştırmadan sürükle-bırak)</b></summary>

1. *(Önerilen)* `Win + R` tuşlarına basın, aşağıdakini yazıp Enter'a basın ve `User` klasörünü yedekleyin:
   ```text
   %USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User
   ```
2. Steam Kütüphanesinde **Raft → Sağ Tık → Yönet → Yerel dosyalara göz at** seçeneğine tıklayın (`Raft.exe` dosyasının bulunduğu klasör açılır).
3. İndirdiğiniz ZIP içindeki **`winhttp.dll`**, **`doorstop_config.ini`**, **`.doorstop_version`** ve **`BepInEx`** klasörünü doğrudan **`Raft.exe` dosyasının yanına** sürükleyip bırakın.
4. Steam'den Raft'ı başlatın.

</details>

---

## 🐧 Linux / Steam Proton / Steam Deck Kurulumu

### Yöntem 1 — Tek Komut Otomatik Kurulum *(Önerilen)*

1. **[Son Sürüm (Releases)](https://github.com/mo4tal/raft-simplified/releases/latest)** sayfasından **`RaftSimplified-v1.3.0-Full.zip`** dosyasını indirin ve bir klasöre çıkarın.
2. Çıkan klasörde terminal açın *(Steam Deck'te Masaüstü Modu → Konsole)* ve çalıştırın:
   ```bash
   bash install-linux.sh
   ```
   - Native Steam, Flatpak Steam ve `libraryfolders.vdf` içindeki tüm ikincil diskler / SD kartlar otomatik tespit edilir.
   - Proton kayıt klasörünüz `~/.local/share/raft-simplified/backups/` içine otomatik yedeklenir.

<details>
<summary><b>Yöntem 2 — Linux / Steam Deck Manuel Kurulum</b></summary>

1. Steam → **Raft (Sağ Tık) → Yönet → Yerel dosyalara göz at** yolunu açın.
2. İndirdiğiniz ZIP içindeki `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` ve `BepInEx/` klasörünü `Raft.exe` dosyasının yanına kopyalayın.

</details>

> [!IMPORTANT]
> **ZORUNLU SON ADIM (Yalnızca Linux / Proton / Steam Deck):**
> 1. Steam'de **Raft → Sağ Tık → Özellikler → Genel → Başlatma Seçenekleri** alanını açın.
> 2. Aşağıdaki satırı **birebir** yapıştırın:
>    ```text
>    WINEDLLOVERRIDES="winhttp=n,b" %command%
>    ```
> *Neden gerekli?* Wine/Proton güvenlik gereği oyun klasöründeki `winhttp.dll` dosyasını varsayılan olarak atlar; bu komut Proton'a yerel `winhttp.dll` üzerinden BepInEx'i yüklemesini söyler.

---

## 📁 Kurulum Sonrası Klasör Görünümü

Kurulum doğru tamamlandığında Steam Raft oyun klasörünüz (`Raft.exe` yanı) tam olarak şu yapıda görünmelidir:

```text
Raft/                                          ◀── Raft.exe'nin bulunduğu ana klasör
├── Raft.exe
├── winhttp.dll                                ◀── BepInEx yükleyicisi (Full paketten gelir)
├── doorstop_config.ini                        ◀── BepInEx yapılandırması (Full paketten gelir)
├── .doorstop_version
└── BepInEx/
    ├── core/
    │   └── BepInEx.dll                        ◀── BepInEx 5 çekirdeği
    ├── plugins/
    │   └── RaftSimplified/
    │       ├── BarrelLootBoost.dll            ◀── Varil loot modu
    │       └── StackSizeBoost.dll             ◀── Envanter/sandık stack modu
    ├── config/                                ◀── Kurulum + ilk açılışta oluşur
    │   ├── BepInEx.cfg                        ◀── HideManagerGameObject = true zırhı
    │   ├── com.mo4tal.raft.barrel-loot-boost.cfg
    │   └── com.mo4tal.raft.stack-size-boost.cfg
    └── LogOutput.log                          ◀── Oyun 1 kez açıldıktan sonra oluşur
```

> [!WARNING]
> **En Sık Yapılan Hata — İç İçe Klasör:**
> ZIP içeriğini manuel kopyalarken dosyaları bir alt klasörün içinde bırakmayın!
> - ❌ **YANLIŞ:** `Raft/RaftSimplified-v1.3.0-Full/winhttp.dll`
> - ✅ **DOĞRU:** `Raft/winhttp.dll`

---

## ✅ Modun Çalıştığını 30 Saniyede Doğrula

1. Oyunu Steam'den başlatıp ana menüye kadar gelin, ardından oyundan çıkabilir veya devam edebilirsiniz.
2. Raft klasörünüzdeki **`BepInEx/LogOutput.log`** dosyasını herhangi bir metin düzenleyiciyle (Not Defteri vb.) açın.
3. Aşağıdaki satırları görüyorsanız kurulum **%100 başarılıdır**:

```text
[Message:   BepInEx] BepInEx 5.4.23.x - Raft
[Info   :   BepInEx] Loading [BarrelLootBoost 1.2.0]
[Info   :BarrelLootBoost] BarrelLootBoost v1.2.0 yüklendi. Oranlar -> 5x: 5,0%, 7x: 3,0%, 10x: 1,0% | Soğuma=3 | İlerleme=Açık (Hybrid) | Kapsam -> Varil=True, Kasa=True, AdaKasası=True
[Info   :   BepInEx] Loading [StackSizeBoost 1.1.0]
[Info   :StackSizeBoost] StackSizeBoost v1.1.0 yüklendi. Çarpan=2.5x (5'e yuvarlama=True, tavan=250)
[Info   :StackSizeBoost] StackSizeBoost uygulandı: 248/584 eşya güncellendi (2.5x, tavan=250, korunan=336) | Örnek: Plank 20->50, Plastic 20->50, MetalIngot 20->50, Cooked_Potato 20->50, Arrow_Metal 30->75
```

4. Ayrıca `BepInEx/config/` altında `com.mo4tal.raft.barrel-loot-boost.cfg` ve `com.mo4tal.raft.stack-size-boost.cfg` dosyaları otomatik oluşturulmuş olacaktır.

---

## 🤝 Multiplayer (Windows ↔ Linux Co-op)

Windows ve Linux (Proton) oyuncuları aynı odada sorunsuz oynayabilir. Tek kural her iki tarafın da aynı mod sürümünü ve aynı `.cfg` oranlarını kullanmasıdır:

| Özellik | 🪟 Windows (Steam) | 🐧 Linux / Steam Deck (Proton) |
| :--- | :--- | :--- |
| Kullanılan ZIP | `RaftSimplified-v1.3.0-Full.zip` | **Aynı ZIP** |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Steam Başlatma Seçeneği | **Gerekmez** (boş) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Kayıt Klasörü | `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User` | `~/.local/share/Steam/steamapps/compatdata/648800/pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft/User` |
| Log & Config Yolu | `Raft\BepInEx\LogOutput.log` & `config\*.cfg` | `Raft/BepInEx/LogOutput.log` & `config/*.cfg` |

Daha fazla multiplayer teknik detayı için: [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md)

---

## ⚙️ Ayarlar, Kaldırma ve Sorun Giderme

<details>
<summary><b>1. Oranları, çarpanları veya ekstra eşyaları nasıl değiştiririm?</b></summary>

Oyun bir kez açıldıktan sonra `Raft/BepInEx/config/` altındaki `.cfg` dosyalarını Not Defteri ile açıp düzenleyebilirsiniz. Yeni ayarlar sonraki oyun açılışında geçerli olur:

**`com.mo4tal.raft.barrel-loot-boost.cfg` (`BarrelLootBoost`):**
- `[General]`: `Enabled`, `LogBonusTriggers`, `LogEveryBarrelRoll`, `MultiplyNonStackableItems`, `MaxSingleGrantAmount`, `MinBarrelsBetweenTriggers`
- `[Feedback]`: `ShowInGameChatNotification`, `ShowStageUnlockNotification`, `BroadcastLegendaryToParty`
- `[Scope]`: `IncludeFloatingBarrels`, `IncludeFloatingCrates`, `IncludeLandmarkCrates`, `ExtraBarrelNamePatterns` ve konteyner şans çarpanları
- `[Progression]`: `EnableProgressionScaling`, `ProgressionMode`, `ManualStageOverride`, `RequireItemUnlockedForSpecialGrants`
- `[Tier1_5x]`, `[Tier2_7x]`, `[Tier3_10x]`: Yüzde olasılık (`ChancePercent`), çarpan (`Multiplier`) ve ekstra eşya miktarları
- `[Stage0_EarlyRaft]` .. `[Stage4_TitaniumElectric]`: Her evrenin kendi yiyecek ve malzeme havuzu (`[Pools]` yalnızca `EnableProgressionScaling = false` olduğunda geçerlidir)

**`com.mo4tal.raft.stack-size-boost.cfg` (`StackSizeBoost`):**
- `[General]`: `Enabled`, `StackMultiplier` (`"2.5"`), `RoundToMultipleOfFive`, `MaxStackSize` (`250`), `MinimumBoostedStackSize`, `ExcludeMultiUseItems`
- `[Categories]`: `ResourceMultiplier`, `FoodMultiplier`, `PlaceableMultiplier`, `AmmunitionMultiplier`
- `[Overrides]`: `ExcludedItems`, `ItemOverrides` (örn. `Plank:100,Plastic:100`)

> [!TIP]
> Güncelleme yaptığınızda otomatik kurucular mevcut `.cfg` dosyanızı **korur** ve üzerine yazmaz.

</details>

<details>
<summary><b>2. Modu nasıl kaldırırım / oyunu Vanilla'ya döndürürüm?</b></summary>

- **Windows (Otomatik):** İndirdiğiniz klasördeki **`KALDIR-WINDOWS.bat`** dosyasına çift tıklayın (sadece modları kaldırır; tam BepInEx temizliği için PowerShell'den `.\install-windows.ps1 -FullUninstall`).
- **Linux (Otomatik):** `bash install-linux.sh --uninstall` (tam temizlik için `--full-uninstall`).
- **Manuel:** Yalnızca modu kapatmak için `Raft/BepInEx/plugins/RaftSimplified` klasörünü silin. BepInEx'i tamamen kaldırmak için `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` ve `BepInEx/` klasörünü silin.

</details>

<details>
<summary><b>3. Sık Karşılaşılan Sorunlar (SSS)</b></summary>

| Sorun | Sebep | Çözüm |
| :--- | :--- | :--- |
| **Linux'ta oyun açılıyor ama `BepInEx/LogOutput.log` oluşmuyor** | Proton `winhttp.dll`'i yüklemiyor | Steam → Raft → Özellikler → Başlatma Seçenekleri'ne `WINEDLLOVERRIDES="winhttp=n,b" %command%` ekleyin. |
| **Windows'ta `KUR-WINDOWS.bat` açınca SmartScreen uyarısı çıkıyor** | İmzalanmamış yerel `.bat`/`.ps1` betiği | Pencerede **`Ek bilgi`** → **`Yine de çalıştır`** seçin. İsterseniz manuel kurulum da yapabilirsiniz. |
| **Raft C: dışında başka bir diskte (D:, E:, SD Kart)** | Özel Steam kütüphanesi | Otomatik kurucular Steam `libraryfolders.vdf` dosyasını okur ve tüm diskleri otomatik bulur. Bulamazsa klasör yolunu sorar. |
| **`BepInEx.dll` eksik / ModOnly hatası** | İlk kurulumda `ModOnly` paketi indirilmiş | İlk kez kuruyorsanız mutlaka `RaftSimplified-v1.3.0-Full.zip` indirin. |
| **Oyun açılmıyor veya eski kayda dönmek istiyorum** | Mod çakışması veya eski kayıt ihtiyacı | `KALDIR-WINDOWS.bat` / `--uninstall` çalıştırın; otomatik alınan kayıt yedeğinizi `Belgeler\RaftSimplified-Backups` (Windows) veya `~/.local/share/raft-simplified/backups` (Linux) altından geri yükleyin. |

</details>

---

## 🛠️ Geliştiriciler İçin (Kaynaktan Derleme & Paketleme)

Projeyi klonlayıp kendi modunuzu geliştirmek veya kaynak koddan derlemek için **.NET 8 SDK** ve **Python 3** yeterlidir.

<details>
<summary><b>Windows (PowerShell) Geliştirici Komutları</b></summary>

```powershell
# 1. Ortam sağlık kontrolü (Raft kurulumunu Registry/VDF'den otomatik bulur)
python scripts/doctor.py

# 2. Modları derle ve C# + Python birim testlerini çalıştır
dotnet build RaftSimplified.sln -c Release
dotnet test tests/BarrelLootBoost.Tests/BarrelLootBoost.Tests.csproj -c Release
python -m unittest discover -s tests -v

# 3. BepInEx indir, yerel Raft klasörüne kur ve derlenen modları dağıt
python scripts/fetch-bepinex.py
python scripts/install-bepinex.py
python scripts/deploy-local.py

# 4. Dağıtım paketi (.zip) üret
python scripts/pack-windows.py --bepinex-zip cache/bepinex/BepInEx_win_x64_*.zip --version 1.3.0
```

</details>

<details>
<summary><b>Linux (Bash / Make) Geliştirici Komutları</b></summary>

```bash
# 1. Ortam sağlık kontrolü
make doctor

# 2. Raft Assembly-CSharp.dll inceleme (dotnet/ilspycmd gerekmez)
make inspect
make inspect Q="Pickup|Dropper|ItemCollector"
python3 scripts/inspect-raft.py show PickupItem

# 3. Araç zinciri (.NET 8 SDK + ilspycmd, rootsuz XDG kurulumu)
make setup-toolchain

# 4. Derleme ve tüm testler (Python + C#)
make build
make test

# 5. Yerel Linux/Proton kurulumu ve Release ZIP paketleme
make backup-saves
make fetch-bepinex
python3 scripts/install-bepinex.py
make deploy
make pack-release VERSION=1.3.0
```

</details>

### Klasör Yapısı ve Teknik Belgeler

```text
Raft Simplified/
├── Makefile                    # Linux geliştirme ve release paketleme hedefleri
├── RaftSimplified.sln          # .NET çözüm dosyası (modlar + xUnit C# testleri)
├── Directory.Build.props       # Windows & Linux otomatik Raft yolu + netstandard2.1 ayarları
├── nuget.config                # BepInEx + resmi NuGet kaynakları
├── .github/workflows/ci.yml    # Ubuntu & Windows otomatik C# + Python + PS1 CI hattı
├── docs/                       # Teknik belgeler
├── mods/                       # BepInEx 5 mod projeleri (BarrelLootBoost, StackSizeBoost)
├── templates/mod-skeleton/     # `scripts/new-mod.py` mod şablonları
├── scripts/                    # Kurucular (PS1/BAT/SH) ve çapraz platform Python araçları
└── tests/                      # Python platform testleri ve xUnit C# mod testleri
```

- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — Yerel Raft kurulumu ve `Assembly-CSharp.dll` sınıf/metod haritası
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Platform mimarisi ve mod yaşam döngüsü
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Windows ↔ Linux eşzamanlı kurulum ve desync kuralları
- [docs/TESTING-MATRIX.md](docs/TESTING-MATRIX.md) — Otomatik test katmanları, Windows/Linux doğrulama ve sohbet komutları
- [docs/ROADMAP.md](docs/ROADMAP.md) — Planlanan ve uygulanan modlar
