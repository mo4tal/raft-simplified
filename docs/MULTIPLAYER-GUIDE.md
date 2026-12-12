# Windows ↔ Linux (Proton) Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Windows (Steam)** ve **Linux / Steam Deck (Steam Proton)** oyuncuları arasında **Raft Simplified (`v3.2.0`)** 8 modluk koleksiyonunu güvenli, eşzamanlı ve desync veya kayıt bozulması olmadan çalıştırma kurallarını açıklar.

---

## 1. Platform Eşliği (Windows ↔ Linux / Steam Deck)

Raft, Windows x64 Unity Mono (`2021.3.45f2`) ikilisidir. Linux ve Steam Deck tarafında Steam Proton ile çalıştığı için **her iki işletim sistemi de birebir aynı `BepInEx 5 (win_x64)` çekirdeğini ve aynı 8 `.dll` mod dosyasını** kullanır.

| İşlem | Windows (Steam) | Linux / Steam Deck (Steam Proton) |
| :--- | :--- | :--- |
| İndirilecek İlk Kurulum Paketi | `RaftSimplified-v3.2.0-Full.zip` | **Aynı ZIP** (`RaftSimplified-v3.2.0-Full.zip`) |
| Güncelleme Paketi (BepInEx varsa) | `RaftSimplified-v3.2.0-ModOnly.zip` | **Aynı ZIP** (`RaftSimplified-v3.2.0-ModOnly.zip`) |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Hızlı Kaldırma (Vanilla'ya Dönüş) | `KALDIR-WINDOWS.bat` | `bash install-linux.sh --uninstall` |
| Kurulu 8 Mod DLL'i (`BepInEx/plugins/RaftSimplified/`) | `TurkishLocalization.dll`, `BarrelLootBoost.dll`, `MobHealthBar.dll`, `HarvestEverything.dll`, `PlayerCompass.dll`, `SeaChart.dll`, `RaftQoL.dll`, `StackSizeBoost.dll` | **Aynı 8 DLL** |
| Yapılandırma Dosyaları | `Raft\BepInEx\config\BepInEx.cfg` & `com.mo4tal.raft.*.cfg` | `Raft/BepInEx/config/BepInEx.cfg` & `com.mo4tal.raft.*.cfg` |
| Steam Başlatma Seçeneği | **Gerekmez** (boş bırakılır) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Otomatik Kayıt Yedeği (`User/<SteamID>/`) | `Belgeler\RaftSimplified-Backups\` | `~/.local/share/raft-simplified/backups/` |

---

## 2. 8 Modun Otorite, Ağ ve Co-op Senkronizasyon Tablosu

`v3.2.0` koleksiyonundaki hiçbir mod yeni ağ mesaj türü (`Message_*` alt sınıfı) veya `.rgd` kayıt dosyasına özel blok/eşya ID'si yazmaz; böylece vanilla ağ serileştirmesi %100 uyumlu kalır. İsteğe bağlı ekip içi senkronizasyon, oyun içi sohbet arayüzünden gizlenen **saf ASCII tel protokolleri** üzerinden yürütülür:

| Mod | Co-op Kapsamı | Ağ / Otorite Davranışı | Karşı Oyuncuda Kurulu Olmalı mı? |
| :--- | :--- | :--- | :--- |
| **`TurkishLocalization`** (`v1.0.4`) | Yalnızca yerel ekran | `I2.Loc` ve yerel SDF font katmanında çalışır; ağa hiçbir veri göndermez. Bir oyuncu Türkçe, diğeri İngilizce oynayabilir. | İsteğe bağlı |
| **`MobHealthBar`** (`v1.1.1`) | Yalnızca yerel ekran | Hem Host hem Client'ta `AI_NetworkBehaviour`, `Seagull` ve `Network_Entity.Damage` üzerinden yerel `Stat_Health` okur; ağ trafiği üretmez. | İsteğe bağlı |
| **`PlayerCompass`** (`v1.1.1`) | Yalnızca yerel ekran | `Raft_Network.remoteUsers`, `RaftBounds`, aktif `Reciever` ve yerel `SeaChart` harita pinlerini (`CompassExternalMarkerApi`) okur; ağ trafiği üretmez. | İsteğe bağlı |
| **`BarrelLootBoost`** (`v3.1.1`) | Yerel ADD ganimet + Global Evre/Lore + Sağ Üst Toast | Ganimet yalnızca varili toplayan oyuncunun yerel istemcisinde (`player.IsLocalPlayer`) eklenir. Yeni teknoloji evresi, Ufuk Konvoyu kaydı (`UFUK-01..15`) ve Tier 3 Efsanevi kasa olayları **`[RSG|1|...]`** ASCII protokolüyle tüm odaya duyurulur ve varsayılan olarak sağ üstteki geçici Toast kartlarında gösterilir. | **Önerilir** (aynı `.cfg` oranlarıyla) |
| **`SeaChart`** (`v1.1.0`) | Paylaşımlı Tarif/Üretim & Pin Senkronu | Araştırma öğrenme isteği (`LearnButton` ve `LearnItemNetworked` prefix'leri) vanilla P2P RPC (`Message_ResearchTable_ResearchOrLearn`) yerine **`[RSM|1|...]`** protokolü üzerinden eşlenir; böylece sanal `24701` indeksi diğer istemcilerde hata üretmez. Harita üretim durumu (`ShareCraftWithCrew = true`) ve ortak pinler ekipte paylaşılır, yeni katılan oyuncuya otomatik durum gönderilir. | **Önerilir** (ortak harita pinleri için) |
| **`RaftQoL`** (`v1.3.0`) | Yerel `+N` & `Sort` + Host Zırh/Uyarı | `+N` bildirim birleştirme ve panel içi envanter `Sort` yereldir. `2.0x` zırhlı temel hasar sönümlemesi otoriter `Block.Damage` üzerinde çalışır ve köpekbalığı saldırı uyarısını **`[RSG|1|ATTACK|...]`** paketiyle yayınlar (`BarrelLootBoost` yüklüyse sağ üst Toast UI olarak gösterilir ve çift yazdırma önlenir). | **Evet** (Host + Client aynı sürüm) |
| **`HarvestEverything`** (`v1.0.3`) | Yerel alet vuruşu + Opsiyonel Kırılma Eşleme | Hem Host hem Client kendi aletiyle (`player.IsLocalPlayer`) ada nesnelerini kırıp kaynak alabilir. `SyncPropBreakInMultiplayer = true` iken kırılan nesne koordinatları ayrı **`[RSH|1|BREAK|...]`** protokolüyle (`Physics.OverlapSphereNonAlloc` yerel konum eşleştirmesi ve Host rölesi ile) diğer modlu oyuncularla eşlenir ve sohbet penceresinden gizlenir. | **Önerilir** (kırılan ada nesnelerinin herkeste aynı anda kaybolması için) |
| **`StackSizeBoost`** (`v1.3.3`) | Katalog & Envanter/Sandık Yuvaları | `ItemInstance_Inventory.stackSize` değerini (`20 → 50`) günceller. Ortak sandıklarda eşya bölünmesi veya yığın taşması yaşanmaması için odadaki **her oyuncuda aynı çarpan** bulunmalıdır. | **Zorunlu** (aynı `.cfg` değerleriyle) |

---

## 3. Desync Önleme ve `.rgd` Kayıt Dosyası Güvenliği Kuralları

1. **Aynı Sürüm ve Aynı `.cfg` Oranları:** Co-op odasındaki tüm Windows ve Linux oyuncularının aynı `RaftSimplified-v3.2.0` paketini kurması ve özellikle `StackSizeBoost` ile `RaftQoL` zırh çarpanlarını değiştirdilerse aynı `.cfg` dosyasını paylaşması önerilir.
2. **Ayrık ve Saf ASCII Tel Protokolleri:**
   - `[RSG|1|...]` (`GlobalSyncProtocol` — `BarrelLootBoost` & `RaftQoL`), `[RSH|1|BREAK|...]` (`HarvestSyncProtocol` — `HarvestEverything`) ve `[RSM|1|...]` (`SeaChartSyncProtocol` — `SeaChart`) önekleri birbirinden tamamen ayrıdır ve yalnızca ASCII karakterler içerir; Windows Türkçe yerel ayarı ile Linux UTF-8 ortamı arasında kodlama farkı oluşmaz.
3. **%100 Vanilla `.rgd` Kayıt Uyumluluğu:**
   - `HarvestEverything`, `Landmark.landmarkItems` dizisine sahte öğe eklemez ve `SaveAndLoad.GetUniqueObjectIndex()` sayacını ilerletmez.
   - `RaftQoL`, `RGD_Block.BlockMaxHealth` alanını değiştirmeden çalışma zamanı kesirli hasar biriktiricisi kullanır.
   - `BarrelLootBoost`, Konvoy XP ve seyir defteri ilerlemesini `.rgd` dışındaki `RaftSimplified_ConvoyProgress.tsv` yan dosyasında atomik yedeklemeyle saklar.
   - `SeaChart`, `RGD_ResearchTableWorld` içine sızan sanal `24701` indeksini constructor anında temizler; keşif sisi, rota izi ve pin verilerini `RaftSimplified_SeaCharts/<world>.chart` yan dosyasında atomik `.tmp`/`.bak` düzeniyle saklar.
   - Bu sayede modlar kaldırıldığında tüm kayıtlar (`User/<SteamID>/World/*.rgd`) vanilla Raft'ta hatasız açılmaya devam eder.
