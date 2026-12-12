# Windows ↔ Linux (Proton) Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Windows (Steam)** ve **Linux / Steam Deck (Steam Proton)** oyuncuları arasında **Raft Simplified (`v3.3.0`)** **9 modluk** koleksiyonunu güvenli, eşzamanlı ve desync veya kayıt bozulması olmadan çalıştırma kurallarını açıklar.

---

## 1. Platform Eşliği (Windows ↔ Linux / Steam Deck)

Raft, Windows x64 Unity Mono (`2021.3.45f2`) ikilisidir. Linux ve Steam Deck tarafında Steam Proton ile çalıştığı için **her iki işletim sistemi de birebir aynı `BepInEx 5 (win_x64)` çekirdeğini ve aynı 9 `.dll` mod dosyasını** kullanır.

| İşlem | Windows (Steam) | Linux / Steam Deck (Steam Proton) |
| :--- | :--- | :--- |
| İndirilecek İlk Kurulum Paketi | `RaftSimplified-v3.3.0-Full.zip` | **Aynı ZIP** (`RaftSimplified-v3.3.0-Full.zip`) |
| Güncelleme Paketi (BepInEx varsa) | `RaftSimplified-v3.3.0-ModOnly.zip` | **Aynı ZIP** (`RaftSimplified-v3.3.0-ModOnly.zip`) |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Hızlı Kaldırma (Vanilla'ya Dönüş) | `KALDIR-WINDOWS.bat` | `bash install-linux.sh --uninstall` |
| Kurulu 9 Mod DLL'i (`BepInEx/plugins/RaftSimplified/`) | `TurkishLocalization.dll`, `CrewStatusHud.dll`, `BarrelLootBoost.dll`, `MobHealthBar.dll`, `HarvestEverything.dll`, `PlayerCompass.dll`, `SeaChart.dll`, `RaftQoL.dll`, `StackSizeBoost.dll` | **Aynı 9 DLL** |
| Yapılandırma Dosyaları | `Raft\BepInEx\config\BepInEx.cfg` & `com.mo4tal.raft.*.cfg` | `Raft/BepInEx/config/BepInEx.cfg` & `com.mo4tal.raft.*.cfg` |
| Steam Başlatma Seçeneği | **Gerekmez** (boş bırakılır) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Otomatik Kayıt Yedeği (`User/<SteamID>/`) | `Belgeler\RaftSimplified-Backups\` | `~/.local/share/raft-simplified/backups/` |

---

## 2. 9 Modun Otorite, Ağ ve Co-op Senkronizasyon Tablosu

`v3.3.0` koleksiyonundaki hiçbir mod yeni ağ mesaj türü (`Message_*` alt sınıfı) veya `.rgd` kayıt dosyasına özel blok/eşya ID'si yazmaz; böylece vanilla ağ serileştirmesi %100 uyumlu kalır. İsteğe bağlı ekip içi senkronizasyon, oyun içi sohbet arayüzünden gizlenen **saf ASCII tel protokolleri** üzerinden yürütülür:

| Mod | Co-op Kapsamı | Ağ / Otorite Davranışı | Karşı Oyuncuda Kurulu Olmalı mı? |
| :--- | :--- | :--- | :--- |
| **`TurkishLocalization`** (`v1.1.0`) | Yalnızca yerel ekran | `I2.Loc`, ahşap tabela (`TextWriterObject`) ve yerel SDF font katmanında çalışır; ağa hiçbir veri göndermez. Bir oyuncu Türkçe, diğeri İngilizce oynayabilir. | İsteğe bağlı |
| **`CrewStatusHud`** (`v1.0.0`) | Yerel baş üstü HUD + Co-op tam durum senkronu | Can, baygınlık, taşınma ve uyuma durumunu vanilla `Network_Player`/`RessurectComponent`/`BedComponent` üzerinden her oyuncuda gösterir. Modlu ekip arkadaşları arasında açlık/susuzluk/nefes/zırh ayrıntıları adaptif delta zamanlayıcıyla (`0.15s / 0.85s / 4.5s`) saf ASCII **`[RSC|1|...]`** ve `[RSC|1|REQ]` paketleri üzerinden paylaşılır; tek oyunculuda `0` paket gönderir. Modsuz oyuncularda sahte açlık/susuzluk gösterilmez (yalnızca doğrulanabilir Can + Durum gösterilir). | İsteğe bağlı (tam açlık/susuzluk/nefes barı için önerilir) |
| **`MobHealthBar`** (`v1.1.2`) | Yalnızca yerel ekran | Hem Host hem Client'ta `AI_NetworkBehaviour`, `Seagull` ve `Network_Entity.Damage` üzerinden yerel `Stat_Health` okur; ağ trafiği üretmez. | İsteğe bağlı |
| **`PlayerCompass`** (`v1.1.2`) | Yalnızca yerel ekran | `Raft_Network.remoteUsers`, `RaftBounds`, aktif `Reciever`, `CrewStatusExternalApi` baygınlık köprüsü ve yerel `SeaChart` harita pinlerini (`CompassExternalMarkerApi`) okur; ağ trafiği üretmez. | İsteğe bağlı |
| **`BarrelLootBoost`** (`v3.1.2`) | Yerel ADD ganimet + Global Evre/Lore + Sağ Üst Toast | Ganimet yalnızca varili toplayan oyuncunun yerel istemcisinde (`player.IsLocalPlayer`) eklenir. Yeni teknoloji evresi, Ufuk Konvoyu kaydı (`UFUK-01..15`) ve Tier 3 Efsanevi kasa olayları **`[RSG|1|...]`** ASCII protokolüyle tüm odaya duyurulur (`text[0] != '['` O(1) hızlı çıkış) ve varsayılan olarak sağ üstteki geçici Toast kartlarında gösterilir. | **Önerilir** (aynı `.cfg` oranlarıyla) |
| **`SeaChart`** (`v1.2.0`) | Paylaşımlı Tarif/Üretim & Pin Senkronu + Acil Durum Köprüsü | Araştırma öğrenme isteği (`LearnButton` ve `LearnItemNetworked` prefix'leri) vanilla P2P RPC (`Message_ResearchTable_ResearchOrLearn`) yerine **`[RSM|1|...]`** protokolü üzerinden eşlenir; böylece sanal `24701` indeksi diğer istemcilerde hata üretmez. Harita üretim durumu (`ShareCraftWithCrew = true`) ve ortak pinler ekipte paylaşılır; baygın/kritik co-op oyuncuları minimap ve haritada `⚠` ile öne çıkarılır. | **Önerilir** (ortak harita pinleri için) |
| **`RaftQoL`** (`v1.3.1`) | Yerel `+N` & `Sort` + Host Zırh/Uyarı | `+N` bildirim birleştirme ve panel içi envanter `Sort` yereldir. `2.0x` zırhlı temel hasar sönümlemesi otoriter `Block.Damage` üzerinde çalışır ve köpekbalığı saldırı uyarısını **`[RSG|1|ATTACK|...]`** paketiyle yayınlar (`text[0] != '['` O(1) çıkış; `BarrelLootBoost` yüklüyse sağ üst Toast UI olarak gösterilir ve çift yazdırma önlenir). | **Evet** (Host + Client aynı sürüm) |
| **`HarvestEverything`** (`v1.0.4`) | Yerel alet vuruşu + Opsiyonel Kırılma Eşleme | Hem Host hem Client kendi aletiyle (`player.IsLocalPlayer`) ada nesnelerini kırıp kaynak alabilir. `SyncPropBreakInMultiplayer = true` iken kırılan nesne koordinatları ayrı **`[RSH|1|BREAK|...]`** protokolüyle (`text[0] != '['` O(1) çıkış, `Physics.OverlapSphereNonAlloc` yerel konum eşleştirmesi ve Host rölesi ile) diğer modlu oyuncularla eşlenir. | **Önerilir** (kırılan ada nesnelerinin herkeste aynı anda kaybolması için) |
| **`StackSizeBoost`** (`v1.3.4`) | Katalog & Envanter/Sandık Yuvaları | `ItemInstance_Inventory.stackSize` değerini (`20 → 50`) günceller. Ortak sandıklarda eşya bölünmesi veya yığın taşması yaşanmaması için odadaki **her oyuncuda aynı çarpan** bulunmalıdır. | **Zorunlu** (aynı `.cfg` değerleriyle) |

---

## 3. Desync Önleme ve `.rgd` Kayıt Dosyası Güvenliği Kuralları

1. **Aynı Sürüm ve Aynı `.cfg` Oranları:** Co-op odasındaki tüm Windows ve Linux oyuncularının aynı `RaftSimplified-v3.3.0` paketini kurması ve özellikle `StackSizeBoost` ile `RaftQoL` zırh çarpanlarını değiştirdilerse aynı `.cfg` dosyasını paylaşması önerilir.
2. **Ayrık ve Saf ASCII Tel Protokolleri:**
   - `[RSG|1|...]` (`GlobalSyncProtocol` — `BarrelLootBoost` & `RaftQoL`), `[RSH|1|BREAK|...]` (`HarvestSyncProtocol` — `HarvestEverything`), `[RSM|1|...]` (`SeaChartSyncProtocol` — `SeaChart`) ve `[RSC|1|...]` (`CrewSyncProtocol` — `CrewStatusHud`) önekleri birbirinden tamamen ayrıdır ve yalnızca ASCII karakterler içerir; tüm `ChatManager.HandleChatMessageInput` dinleyicileri `text[0] != '['` ile sıfır tahsisli çıkış yapar ve `CultureInfo.InvariantCulture` kullanır.
3. **%100 Vanilla `.rgd` Kayıt Uyumluluğu:**
   - `HarvestEverything`, `Landmark.landmarkItems` dizisine sahte öğe eklemez ve `SaveAndLoad.GetUniqueObjectIndex()` sayacını ilerletmez.
   - `RaftQoL`, `RGD_Block.BlockMaxHealth` alanını değiştirmeden çalışma zamanı kesirli hasar biriktiricisi kullanır.
   - `BarrelLootBoost`, Konvoy XP ve seyir defteri ilerlemesini `.rgd` dışındaki `RaftSimplified_ConvoyProgress.tsv` yan dosyasında atomik yedeklemeyle saklar.
   - `SeaChart`, `RGD_ResearchTableWorld` içine sızan sanal `24701` indeksini constructor anında temizler; keşif sisi, rota izi ve pin verilerini `RaftSimplified_SeaCharts/<world>.chart` yan dosyasında atomik `.tmp`/`.bak` düzeniyle saklar.
   - Bu sayede modlar kaldırıldığında tüm kayıtlar (`User/<SteamID>/World/*.rgd`) vanilla Raft'ta hatasız açılmaya devam eder.
