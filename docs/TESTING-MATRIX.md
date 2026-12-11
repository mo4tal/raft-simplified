# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v1.3.0`)** platformunun otomatik birim testlerini, **Linux (Steam Proton)** ve **Windows (Native)** doğrulama adımlarını, **Cross-play Multiplayer** senaryolarını ve oyun içi komut referansını tanımlar.

---

## 1. Otomatik Test Katmanları

Geliştirme ve CI ortamlarında çalışan üç temel otomatik doğrulama katmanı vardır:

| Katman | Komut | Kapsam |
| :--- | :--- | :--- |
| **Shell Sözdizimi** | `bash -n scripts/install-linux.sh scripts/setup-toolchain.sh` | POSIX/Bash betik sözdizimi doğrulaması |
| **Python Platform & İkili Sözleşme Testleri** | `make test-py` (`python3 -m unittest discover -s tests -v`) | `config.py`, `BepInEx.cfg` cerrahi sertleştirme, legacy `.cfg` temizliği, `deploy-local.py`, `install-linux.sh`, `install-windows.ps1` (UTF-8 BOM/CRLF/`Join-PathSafe`), `pack-windows.py` (`SHA256SUMS.txt` tam doğrulama), `doctor.py`, mod yaşam döngüsü ve `Assembly-CSharp.dll` ikili hedef sözleşmesi |
| **C# Mod Çekirdek Testleri** | `make test-cs` (`dotnet test` / `BarrelLootBoost.Tests` + `StackSizeBoost.Tests`) | Saf C# loot şans/ilerleme/dilimleme/session motorları ve stack hesaplama/senkronizasyon testleri |
| **Tam Test Paketi** | `make test` | Python + C# testlerinin tamamı |

### Ortam Sağlık Kontrolü (`doctor.py`)
```bash
make doctor
python3 scripts/doctor.py --json
```
- `bepinex.hide_manager_go_enabled`: Yerel `BepInEx/config/BepInEx.cfg` içinde `HideManagerGameObject = true` durumunu doğrular.
- `bepinex.deployed_plugins`: `mods/*/bin/Release/*.dll` ile yerel `BepInEx/plugins/RaftSimplified/*.dll` dosyalarının SHA-256 eşleşmesini (`up_to_date`) denetler.

---

## 2. Linux (Steam Proton / Steam Deck) Test Adımları

1. **Kayıt Yedeği ve Derleme:**
   ```bash
   make backup-saves
   make build
   make test
   ```
2. **Yerel Dağıtım veya Paket Kurulumu:**
   - Geliştirici dağıtımı: `make deploy` (`BepInEx.cfg` zırhı + legacy `Chance =` temizliği otomatik uygulanır).
   - Release ZIP kurulumu: `bash install-linux.sh` (mevcut `.cfg` ayarlarını koruyarak `HideManagerGameObject = true` uygular).
3. **Steam Başlatma Seçeneği:**
   ```text
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
4. **Oyun İçi Doğrulama:**
   - Oyunu açıp ana menüden bir dünyaya girin (`MainMenu` → `Game` sahne geçişi).
   - `Raft/BepInEx/LogOutput.log` dosyasında `BarrelLootBoost v1.2.0` ve `StackSizeBoost v1.1.0` yüklendi satırlarını ve sahne geçişi sonrası modların aktif kaldığını doğrulayın.
   - `Raft/BepInEx/config/BepInEx.cfg` içinde `[Chainloader]` altında `HideManagerGameObject = true` olduğunu doğrulayın.
   - Vanilla dönüş ve tam kaldırma testleri:
     - `bash install-linux.sh --uninstall` → `plugins/RaftSimplified` kaldırılır, `.cfg` dosyaları korunur.
     - `bash install-linux.sh --full-uninstall` → `winhttp.dll`, `doorstop_config.ini`, `BepInEx/core` ve `BepInEx/cache` kaldırılır, `BepInEx/config` korunur.

---

## 3. Windows (Native Steam) Test Adımları

1. **Kurulum:**
   - `RaftSimplified-v1.3.0-Full.zip` (ilk kurulum) veya `RaftSimplified-v1.3.0-ModOnly.zip` (güncelleme) arşivini klasöre çıkarın.
   - `KUR-WINDOWS.bat` dosyasına çift tıklayın (veya PowerShell ile `.\install-windows.ps1`).
   - Kurucu çıktısında şu satırları doğrulayın:
     - `[OK] BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)`
     - `[OK] BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)`
     - `[OK] Yüklü mod: BarrelLootBoost.dll`
     - `[OK] Yüklü mod: StackSizeBoost.dll`
2. **Steam Kontrolü:**
   - Windows'ta Başlatma Seçenekleri **boş** bırakılır.
3. **Dosya ve Log Doğrulaması:**
   - `Raft\BepInEx\config\BepInEx.cfg` içinde `HideManagerGameObject = true` bulunduğunu doğrulayın.
   - Oyun açılışında `Raft\BepInEx\LogOutput.log` içinde iki modun da hata olmadan yüklendiğini kontrol edin.
   - `KALDIR-WINDOWS.bat` ile vanilla dönüşü, `.\install-windows.ps1 -FullUninstall` ile tam temizliği test edin.

---

## 4. Cross-Play Multiplayer Test Senaryoları

| Senaryo | Beklenen Davranış | Kontrol Noktası |
| :--- | :--- | :--- |
| **Linux Host ↔ Windows Client** | Her iki tarafta `v1.3.0` (`BarrelLootBoost v1.2.0`, `StackSizeBoost v1.1.0`) ve aynı `.cfg` oranları kullanılır. | Bağlantı kopması veya envanter desync'i yaşanmaz. |
| **Windows Host ↔ Linux Client** | Client dünyaya katıldığında `GameManager.Awake` + `Slot.SetItem` senkronizasyonu çalışır. | Mevcut sandık/hotbar slotları yeni yığın limitine güncellenir. |
| **Çok Tıklı Ada Kasası (`PickupChanneling`)** | Kasa üzerinde `E` basılı tutulup bırakılıp tekrar basılsa bile oturum başına tek zar atılır. | Kasa tamamen bittiğinde ekstra bonus tek seferde ve yığın dilimleri hâlinde verilir. |
| **Tek Slota Taşma Koruması** | Boş envanter slotuna `StackSize` üstü loot geldiğinde (`ör. 60 adet`, limit `50`) slot taşmaz. | Eşya `[50, 10]` şeklinde birden fazla slota güvenli dağıtılır. |
| **Sandık ve Kayıt Kalıcılığı** | Yığınlanmış eşyalar sandığa konup dünya kaydedilip yeniden açıldığında miktarlar korunur. | `RGD_Slot.itemAmount` (`Int16`) sınırları içinde kayıpsız yüklenir. |

---

## 5. Oyun İçi Sohbet Komutları

Oyun içinde sohbet penceresini açıp (`Enter`) aşağıdaki komutları çalıştırabilirsiniz:

| Komut | Mod | İşlevi |
| :--- | :--- | :--- |
| `/stackstats` | `StackSizeBoost` | Aktif sürümü, global çarpanı, güncellenen/korunan eşya sayısını, örnek limitleri ve elinizdeki aktif hotbar eşyasının stack limitini yerel sohbette gösterir. |
| `/stackstats reload` | `StackSizeBoost` | `com.mo4tal.raft.stack-size-boost.cfg` dosyasını oyundan çıkmadan yeniden yükler ve mevcut sahne slotlarını anında günceller. |
| `/barrelstats` | `BarrelLootBoost` | Aktif ilerleme evresini, açılan varil/kasa sayısını, kademe tetiklenme sayılarını ve sohbet bildirimi durumunu gösterir. |
| `/barrelstats test` | `BarrelLootBoost` | Gerçek oturum sayaçlarını veya envanteri etkilemeden bellek içinde 1000 varil simülasyonu çalıştırıp kademe dağılımını raporlar. |
| `/barrelstats reset` | `BarrelLootBoost` | Oturum içi varil ve kademe sayaçlarını sıfırlar. |

---

## 6. Sorun Giderme

| Belirti | Olası Neden | Çözüm |
| :--- | :--- | :--- |
| Ana menüden dünyaya girince modlar çalışmayı durduruyor | `BepInEx.cfg` içinde `HideManagerGameObject = false` | Kurucuyu tekrar çalıştırın (`make deploy`, `install-linux.sh` veya `KUR-WINDOWS.bat`); `BepInEx.cfg` içinde `HideManagerGameObject = true` olduğundan emin olun. |
| Linux'ta `LogOutput.log` hiç oluşmuyor | Steam Proton başlatma seçeneği eksik | `WINEDLLOVERRIDES="winhttp=n,b" %command%` satırını Steam Başlatma Seçenekleri'ne ekleyin. |
| `BarrelLootBoost` eski sürümden kalma oran uyarıları veriyor | `v1.0.0` döneminden kalma `Chance =` satırı | Güncel kurucu veya `make deploy` bu yetim satırları `ChancePercent` değerine dokunmadan otomatik temizler. |
| Oyun içi `/stackstats` veya `/barrelstats` yanıt vermiyor | Çok eski mod sürümü veya yanlış komut yazımı | `LogOutput.log` üzerinden `BarrelLootBoost v1.2.0` ve `StackSizeBoost v1.1.0` yüklendiğini doğrulayın. |
