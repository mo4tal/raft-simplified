# Windows ↔ Linux (Proton) Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Windows (Steam)** ve **Linux / Steam Deck (Steam Proton)** oyuncuları arasında Raft modlarını güvenli, eşzamanlı ve desync olmadan çalıştırma kurallarını özetler.

---

## 1. Platform Eşliği (Windows ↔ Linux)

Raft Windows x64 Unity Mono ikilisidir. Linux tarafında Steam Proton ile çalıştığı için **her iki platform da aynı `BepInEx 5 (win_x64)` ve aynı derlenmiş `.dll` mod dosyalarını** kullanır.

| İşlem | Windows (Steam) | Linux / Steam Deck (Proton) |
| :--- | :--- | :--- |
| İndirilecek Release Paketi | `RaftSimplified-v2.0.0-Full.zip` | **Aynı ZIP** |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Mod DLL'leri | `BarrelLootBoost.dll`, `RaftQoL.dll`, `StackSizeBoost.dll` | **Aynı 3 DLL** (`BepInEx/plugins/RaftSimplified/`) |
| Yapılandırma | `Raft\BepInEx\config\BepInEx.cfg` & `com.mo4tal.raft.*.cfg` | `Raft/BepInEx/config/BepInEx.cfg` & `com.mo4tal.raft.*.cfg` |
| Steam Launch Options | **Gerekmez** (boş bırakılır) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Otomatik Kayıt Yedeği | `Belgeler\RaftSimplified-Backups\` | `~/.local/share/raft-simplified/backups/` |

---

## 2. Kişisel vs Global (Ortak Sal) Senkronizasyon Mimarisi (`v2.0.0`)

`Raft Simplified v2.0.0`, standart vanilla `Message_IngameChat` kanalı üzerinden çalışan desync-korumalı **`GlobalSyncProtocol` (`[RSG|1|...]`)** katmanını kullanır:

- **Global (Tüm Odaya Eşzamanlı Gösterilen & Senkronlanan Olaylar):**
  - **Ortak Sal Teknoloji Evresi (`Evre 0..4`):** Herhangi bir oyuncu yeni bir tarif/araştırma/ada açtığında tüm ekibin sağ üst HUD rozeti ve sohbeti güncellenir.
  - **Ufuk Konvoyu Lore Kayıtları (`#1..#15`):** Bir oyuncu varilden mühürlü konvoy şişesi bulduğunda hikâye metni ve kayıt kilidi tüm odadaki oyuncuların Konvoy Seyir Defteri'ne işlenir.
  - **Efsanevi Tufan Kasası (`Tier 3`):** En nadir varil ikramiyesi tüm ekibe duyurulur.
  - **Sal Savunma & 2x Zırh Uyarısı:** Köpekbalığı sal zeminini ısırmaya başladığında Host tüm ekibe soğuma korumalı (`22 sn`) savunma uyarısı ve `7.5 sn` süreli HUD göstergesi gönderir.
- **Kişisel (Yalnızca Oyuncunun Kendisine Gösterilenler):**
  - Normal olasılıklı varil kazançları sohbeti **hiç kirletmez**; sağ/sol eşya bildiriminde `RaftQoL` tarafından birleştirilmiş tek satırlık `+N` olarak görünür.
  - Oyuncunun kendi `Sv.1..15` Kurtarma XP çubuğu, kişisel envanter `Sort` işlemi ve `/barrelstats` / `/stackstats` sorguları yalnızca kendisine gösterilir.

---

## 3. Multiplayer Güvenlik ve Desync Kuralları

1. **İki tarafta da aynı sürüm ve aynı config:** Host ve client aynı `.dll` sürümünü (`v2.0.0`) ve aynı `.cfg` oranlarını kullanmalıdır.
2. **Kayıt Dosyası (`.rgd`) Saflığı:**
   - Zırhlı blokların `2.0x` dayanıklılığı `RGD_Block.BlockMaxHealth` alanını değiştirmeden `Block.Damage` üzerinde kesirli hasar sönümleme ile uygulanır.
   - Konvoy XP ve Lore ilerlemesi `.rgd` dosyasına dokunmadan `RaftSimplified_ConvoyProgress.tsv` yan dosyasında tutulur.
   - Bu sayede modlar kaldırıldığında (`KALDIR-WINDOWS.bat` / `bash install-linux.sh --uninstall`) tüm dünyalar %100 vanilla olarak hatasız açılır.
