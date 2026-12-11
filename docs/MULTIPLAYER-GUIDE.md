# Linux (Proton) + Windows Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Linux/Steam Proton** (geliştirici makinesi) ve **Windows/Steam** (arkadaş makinesi) arasında Raft modlarını güvenli, eşzamanlı ve desync olmadan çalıştırma kurallarını özetler.

---

## 1. Platform Eşliği (Linux ↔ Windows)

Raft Windows x64 Unity Mono ikilisidir. Linux tarafında Steam Proton ile çalıştığı için **her iki platform da aynı `BepInEx 5 (win_x64)` ve aynı derlenmiş `.dll` mod dosyalarını** kullanır.

| İşlem | Linux (Steam / Proton) | Windows (Steam) |
| :--- | :--- | :--- |
| BepInEx paketi | `BepInEx_win_x64_5.4.23.x.zip` | Aynı ZIP |
| Mod DLL'leri | `Raft/BepInEx/plugins/RaftSimplified/*.dll` | Aynı yol |
| Yapılandırma | `Raft/BepInEx/config/com.mo4tal.raft.*.cfg` | Aynı yol |
| Steam Launch Options | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` | **Gerekmez** (boş bırakılır) |
| Kayıt Klasörü | `~/.local/share/Steam/steamapps/compatdata/648800/pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft/User` | `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\User` |
| Log Dosyaları | `Raft/BepInEx/LogOutput.log` ve Proton `Player.log` | `Raft\BepInEx\LogOutput.log` ve AppData `Player.log` |

---

## 2. Kurulum ve Güncelleme Akışı

### Linux (Bu Makine)
1. Kayıt yedeği alın: `make backup-saves`
2. BepInEx 5 arşivini önbelleğe alın: `python3 scripts/fetch-bepinex.py`
3. Yerel Raft klasörüne kurun: `python3 scripts/install-bepinex.py`
4. Steam → Raft → Özellikler → Başlatma Seçenekleri alanına ekleyin:
   ```text
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
5. Derlenmiş modları kopyalayın: `make deploy`

### Windows (Arkadaş Makinesi)
1. İlk kurulumda BepInEx dahil tam paket üretin:
   ```bash
   python3 scripts/pack-windows.py --bepinex-zip cache/bepinex/BepInEx_win_x64_*.zip
   ```
2. Sonraki mod güncellemelerinde sadece eklenti ZIP'i üretmek yeterlidir:
   ```bash
   make pack-win
   ```
3. Arkadaşınız ZIP içindekileri Steam → Raft → *Yerel dosyalara göz at* klasörüne çıkarır ve oyunu normal başlatır. Paket içindeki `KURULUM-WINDOWS.txt` adım adım Türkçe talimat içerir.

---

## 3. Multiplayer Güvenlik ve Desync Kuralları

1. **İki tarafta da aynı sürüm ve aynı config:** Host ve client aynı `.dll` sürümünü ve aynı `.cfg` oranlarını kullanmalıdır.
2. **Host vs Client otoritesini doğrulama:** Yeni bir mekaniği patch'lemeden önce `Assembly-CSharp.dll` içinde (`Raft_Network.IsHost` veya `Network_Player.IsLocalPlayer`) o işlemin kimin tarafında hesaplandığını kesin olarak doğrulayın.
   - Örneğin oyuncunun kendi topladığı varil/kasa eşyaları yerel istemcide `Pickup` / `RandomDropper` / `Inventory.AddItem` üzerinden mi ekleniyor, yoksa yalnızca host'tan mı geliyor — her modda koddan kanıtlanmalıdır.
3. **Özel ağ paketi gerekmedikçe vanilla protokole sadık kalın:** Yeni eşya/blok tanımlamak yerine oyunun mevcut `ItemManager` eşyalarını ve standart `Inventory.AddItem` / `PickupObjectManager` çağrılarını kullanmak desync ve kayıt bozulması riskini en aza indirir.
4. **Vanilla'ya dönüş:** Modlar kayıt formatını bozmadığı sürece `BepInEx/plugins/RaftSimplified` klasörünü kaldırmak oyunu anında vanilla hâline döndürür. Yine de her yeni mod testinden önce `make backup-saves` çalıştırılmalıdır.
