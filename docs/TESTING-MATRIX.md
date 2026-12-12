# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v2.0.0`)** platformunun otomatik birim testlerini, **Linux (Steam Proton)** ve **Windows (Native)** doğrulama adımlarını, **Cross-play Multiplayer** senaryolarını ve oyun içi arayüz/komut referansını tanımlar.

---

## 1. Otomatik Test Katmanları (`158` Otomatik Test)

Geliştirme ve GitHub Actions CI (`ubuntu-latest` + `windows-latest`) ortamlarında çalışan dört doğrulama katmanı vardır:

| Katman | Komut | Kapsam |
| :--- | :--- | :--- |
| **Shell & PowerShell Doğrulaması** | `bash -n scripts/install-linux.sh scripts/setup-toolchain.sh` + Windows CI PS1 AST & duman testi | Linux kurucu sözdizimi ve Windows `KUR-WINDOWS.bat` / `install-windows.ps1` uçtan uca kurulum/kaldırma testi |
| **Python Platform, İkili Sözleşme & ASCII Hijyen Testleri (`30` test)** | `make test-py` | `config.py`, `BepInEx.cfg` cerrahi sertleştirme, kurucular, `pack-windows.py` (`SHA256SUMS.txt`), `Assembly-CSharp.dll` hedef metod/alan sözleşmesi ve oyun içi UI/sohbet dosyalarında kutu (`□`) karakter üretmeyen ASCII Türkçe denetimi |
| **C# Mod Çekirdek Testleri (`128` xUnit testi)** | `make test-cs` (`BarrelLootBoost.Tests` `80` + `StackSizeBoost.Tests` `34` + `RaftQoL.Tests` `14`) | Saf ADD ganimet garantisi (`5 + 5 = 10`), 4 katmanlı olasılık + Soft Pity yakınsaması, 15 seviye/evre kapısı, 15 bölüm sıralı Lore açılışı, `GlobalSyncProtocol`, `+N` bildirim birleştirme, `2.0x` zırhlı zemin `40` ısırık testi ve `200` rastgele envanterde sıfır eşya/dayanıklılık kaybı fuzz testi |
| **Tam Test Paketi** | `make test` | Python + C# testlerinin tamamı |

---

## 2. Oyun İçi Komutsuz Arayüzler ve İsteğe Bağlı Komutlar

### Komutsuz Arayüzler (Varsayılan Açık)
- **Sağ Üst Minimal HUD Rozeti (`F8` ile gizle/göster):** Ortak Sal Evresi, açılan Ufuk Konvoyu Lore sayısı (`X/15`), geçici köpekbalığı saldırı uyarısı ve kişisel Seviye (`Sv.1..15`), XP ve bereket yüzdesi.
- **Envanter (`Tab`) Rehber & Konvoy Günlüğü Kartı:** Sandık kapalıyken `Tab` açıldığında bir sonraki evre için gereken tam araştırma/ada adımlarını gösterir ve açılan Lore hikâyelerini `<` / `>` butonlarıyla okutur.
- **Oyuncu Envanteri `Sort` Butonu:** `Tab` açıldığında oyuncu envanterinin sağ üst çerçevesinde sandıklardaki orijinal sıralama butonu yer alır (ekipman ve hotbar sırasını bozmadan çantayı birleştirip sıralar).

### İsteğe Bağlı Sohbet Komutları
| Komut | Mod | İşlevi |
| :--- | :--- | :--- |
| `/barrelstats` | `BarrelLootBoost` | Aktif evre, `Sv.1..15` ustalık, XP, bereket, Lore ilerlemesi ve oturum sayaçlarını gösterir. |
| `/barrelstats lore` | `BarrelLootBoost` | Son açılan Ufuk Konvoyu hikâye kaydını ve sıradaki kaydın gereksinimini gösterir. |
| `/barrelstats test` | `BarrelLootBoost` | Envanteri etkilemeden bellek içinde 1000 varillik tam ADD + olasılık simülasyonu çalıştırır. |
| `/barrelstats reset` | `BarrelLootBoost` | Aktif dünya için varil/XP/Lore ilerlemesini sıfırlar. |
| `/stackstats` | `StackSizeBoost` | Aktif çarpanı, güncellenen eşya sayısını ve eldeki eşyanın stack limitini gösterir. |
| `/stackstats reload` | `StackSizeBoost` | `.cfg` dosyasını oyundan çıkmadan yeniden yükler ve sahnedeki tüm slotları günceller. |
