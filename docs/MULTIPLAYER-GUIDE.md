# Windows ↔ Linux (Proton) Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Windows (Steam)** ve **Linux / Steam Deck (Steam Proton)** oyuncuları arasında Raft modlarını güvenli, eşzamanlı ve desync olmadan çalıştırma kurallarını özetler.

---

## 1. Platform Eşliği (Windows ↔ Linux)

Raft Windows x64 Unity Mono ikilisidir. Linux tarafında Steam Proton ile çalıştığı için **her iki platform da aynı `BepInEx 5 (win_x64)` ve aynı derlenmiş `.dll` mod dosyalarını** kullanır.

| İşlem | Windows (Steam) | Linux / Steam Deck (Proton) |
| :--- | :--- | :--- |
| İndirilecek Release Paketi | `RaftSimplified-v1.3.0-Full.zip` | **Aynı ZIP** |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Mod DLL'leri | `Raft\BepInEx\plugins\RaftSimplified\*.dll` | `Raft/BepInEx/plugins/RaftSimplified/*.dll` |
| Yapılandırma | `Raft\BepInEx\config\BepInEx.cfg` & `com.mo4tal.raft.*.cfg` | `Raft/BepInEx/config/BepInEx.cfg` & `com.mo4tal.raft.*.cfg` |
| Steam Launch Options | **Gerekmez** (boş bırakılır) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Otomatik Kayıt Yedeği | `Belgeler\RaftSimplified-Backups\` | `~/.local/share/raft-simplified/backups/` |
| Oyun Kayıt Klasörü | `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User` | `<SteamLibrary>/steamapps/compatdata/648800/pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft/User` |
| Log Dosyaları | `Raft\BepInEx\LogOutput.log` ve AppData `Player.log` | `Raft/BepInEx/LogOutput.log` ve Proton `Player.log` |

---

## 2. Kurulum ve Güncelleme Akışı

### Oyuncular İçin (Hazır Release ZIP ile)
1. **İlk kurulumda:** [GitHub Releases](https://github.com/mo4tal/raft-simplified/releases/latest) üzerinden `RaftSimplified-v*-Full.zip` indirin ve çıkarın.
   - **Windows:** `KUR-WINDOWS.bat` dosyasına çift tıklayın. Steam Başlatma Seçeneği eklemeyin.
   - **Linux / Steam Deck:** Terminalde `bash install-linux.sh` çalıştırın ve Steam → Raft → Özellikler → Başlatma Seçenekleri alanına `WINEDLLOVERRIDES="winhttp=n,b" %command%` ekleyin.
2. **Sonraki mod güncellemelerinde:** `RaftSimplified-v*-ModOnly.zip` indirip aynı kurucuyu çalıştırmanız yeterlidir; mevcut `.cfg` ayarlarınız otomatik korunur.

### Geliştiriciler İçin (Kaynaktan Paketleme)
- Tüm modları derleyip hem `Full` hem `ModOnly` release paketlerini tek komutla üretmek için:
  ```bash
  make pack-release VERSION=1.3.0
  ```
- Yerel test için Linux'ta `make backup-saves && make deploy`, Windows'ta `python scripts/backup-saves.py && python scripts/deploy-local.py` çalıştırabilirsiniz.

---

## 3. Multiplayer Güvenlik ve Desync Kuralları

1. **İki tarafta da aynı sürüm ve aynı config:** Host ve client aynı `.dll` sürümünü ve aynı `.cfg` oranlarını kullanmalıdır.
2. **Host vs Client otoritesini doğrulama:** Yeni bir mekaniği patch'lemeden önce `Assembly-CSharp.dll` içinde (`Raft_Network.IsHost` veya `Network_Player.IsLocalPlayer`) o işlemin kimin tarafında hesaplandığını kesin olarak doğrulayın.
   - Örneğin oyuncunun kendi topladığı varil/kasa eşyaları yerel istemcide `Pickup` / `RandomDropper` / `Inventory.AddItem` üzerinden mi ekleniyor, yoksa yalnızca host'tan mı geliyor — her modda koddan kanıtlanmalıdır.
3. **Özel ağ paketi gerekmedikçe vanilla protokole sadık kalın:** Yeni eşya/blok tanımlamak yerine oyunun mevcut `ItemManager` eşyalarını ve standart `Inventory.AddItem` / `PickupObjectManager` çağrılarını kullanmak desync ve kayıt bozulması riskini en aza indirir.
4. **Vanilla'ya dönüş:** Modlar kayıt formatını bozmadığı sürece Windows'ta `KALDIR-WINDOWS.bat`, Linux'ta `bash install-linux.sh --uninstall` çalıştırmak (veya `BepInEx/plugins/RaftSimplified` klasörünü kaldırmak) oyunu anında vanilla hâline döndürür.
