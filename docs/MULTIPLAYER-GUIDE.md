# Windows ↔ Linux (Proton) Multiplayer Rehberi (`MULTIPLAYER-GUIDE.md`)

Bu rehber, **Windows (Steam)** ve **Linux / Steam Deck (Steam Proton)** oyuncuları arasında **Raft Simplified (`v3.9.0`)** **9 modluk** koleksiyonunu güvenli, eşzamanlı ve desync veya kayıt bozulması olmadan çalıştırma kurallarını açıklar.

---

## 1. Platform Eşliği (Windows ↔ Linux / Steam Deck)

Raft, Windows x64 Unity Mono (`2021.3.45f2`) ikilisidir. Linux ve Steam Deck tarafında Steam Proton ile çalıştığı için **her iki işletim sistemi de birebir aynı `BepInEx 5 (win_x64)` çekirdeğini ve aynı 9 `.dll` mod dosyasını** kullanır.

| İşlem | Windows (Steam) | Linux / Steam Deck (Steam Proton) |
| :--- | :--- | :--- |
| İndirilecek İlk Kurulum Paketi | `RaftSimplified-v3.9.0-Full.zip` | **Aynı ZIP** (`RaftSimplified-v3.9.0-Full.zip`) |
| Güncelleme Paketi (BepInEx varsa) | `RaftSimplified-v3.9.0-ModOnly.zip` | **Aynı ZIP** (`RaftSimplified-v3.9.0-ModOnly.zip`) |
| Otomatik Kurucu | `KUR-WINDOWS.bat` (çift tık) | `bash install-linux.sh` |
| Hızlı Kaldırma (Vanilla'ya Dönüş) | `KALDIR-WINDOWS.bat` | `bash install-linux.sh --uninstall` |
| Kurulu 9 Mod DLL'i (`BepInEx/plugins/RaftSimplified/`) | `TurkishLocalization.dll`, `CrewStatusHud.dll`, `BarrelLootBoost.dll`, `MobHealthBar.dll`, `HarvestEverything.dll`, `PlayerCompass.dll`, `SeaChart.dll`, `RaftQoL.dll`, `StackSizeBoost.dll` | **Aynı 9 DLL** |
| Yapılandırma Dosyaları | `Raft\BepInEx\config\BepInEx.cfg` & `com.mo4tal.raft.*.cfg` | `Raft/BepInEx/config/BepInEx.cfg` & `com.mo4tal.raft.*.cfg` |
| Steam Başlatma Seçeneği | **Gerekmez** (boş bırakılır) | **Zorunlu:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` |
| Otomatik Kayıt Yedeği (`User/<SteamID>/`) | `Belgeler\RaftSimplified-Backups\` | `~/.local/share/raft-simplified/backups/` |

---

## 2. 9 Modun Otorite, Ağ ve Co-op Senkronizasyon Tablosu

`v3.9.0` koleksiyonundaki hiçbir mod yeni ağ mesaj türü (`Message_*` alt sınıfı) veya `.rgd` kayıt dosyasına özel blok/eşya ID'si yazmaz; böylece vanilla ağ serileştirmesi %100 uyumlu kalır. İsteğe bağlı ekip içi senkronizasyon, `Message_IngameChat` P2P (`RPC(Target.Other)` / `SendP2P(HostID)`) + 3+ oyuncu odaları için **Host `RPCExclude` rölesi** üzerinden oyun içi sohbet arayüzünden gizlenen **saf ASCII tel protokolleriyle** yürütülür:

| Mod | Co-op Kapsamı | Ağ / Otorite Davranışı | Karşı Oyuncuda Kurulu Olmalı mı? |
| :--- | :--- | :--- | :--- |
| **`TurkishLocalization`** (`v1.2.0`) | Yalnızca yerel ekran | `I2.Loc`, ahşap tabela (`TextWriterObject`) ve yerel SDF font katmanında çalışır; ağa hiçbir veri göndermez. Bir oyuncu Türkçe, diğeri İngilizce oynayabilir. | İsteğe bağlı |
| **`CrewStatusHud`** (`v1.3.0`) | Yerel 3B perspektif HUD + Co-op tam durum senkronu | `Perspective3D` + canlı FOV telafisi, `%25/%50/%75` hassasiyet çentikleri, yakın menzil HP/mesafe mikro okuması ve modsuz arkadaşlar için `CrewVanillaHealthEstimator` sunar. Modlu oyuncular arasında **`[RSC\|1\|...]`** (P2P + Host `RPCExclude` rölesi) ile tam senkron çalışır; `ComputeScaledScreenBox` ile üretilen ekran kutularını `CrewStatusExternalApi` üzerinden `MobHealthBar` ile `0 B/frame` paylaşır. Tek oyunculuda `0` paket gönderir. | İsteğe bağlı (tam açlık/susuzluk/nefes barı için önerilir) |
| **`MobHealthBar`** (`v1.3.0`) | Yalnızca yerel ekran | Hem Host hem Client'ta `Perspective3D` + FOV telafisi, `0.1 HP` hassasiyet, 9 çentikli HP cetveli, 3 kademeli LOD, 21-tür durum makinesi ve `Network_Entity.Damage` okur; `CrewStatusHud` kutularıyla çakışmayı `0 B/frame` önler; ağ trafiği üretmez. | İsteğe bağlı |
| **`PlayerCompass`** (`v1.1.5`) | Yalnızca yerel ekran | `Raft_Network.remoteUsers`, `RaftBounds`, aktif `Reciever`, temiz `CrewStatusExternalApi` baygınlık köprüsü ve yerel `SeaChart` harita pinlerini (`CompassExternalMarkerApi`) okur; ağ trafiği üretmez. | İsteğe bağlı |
| **`BarrelLootBoost`** (`v3.1.4`) | Yerel ADD ganimet + Global Evre/Lore + Sağ Üst Toast | Ganimet yalnızca varili toplayan oyuncunun yerel istemcisinde eklenir. Olaylar `Message_IngameChat` (`RPC`/`SendP2P` + Host `RPCExclude` rölesi) üzerinden **`[RSG\|1\|...]`** ile paylaşılır; uzak lore eşlemesi yerel `SalvageXp` sayaçlarını asla ezmez (`UnlockLoreMask` birleştirilir). | **Önerilir** (aynı `.cfg` oranlarıyla) |
| **`SeaChart`** (`v1.4.0`) | `WorldGuid` Kalıcılığı, Otoriter Hız/Telemetri & Pin Senkronu | Harita açılma/tarif durumu `SaveAndLoad.WorldGuid` anahtarıyla saklanır; istemci yükleme sonrası **`[RSM\|1\|REQ]`** ile çift yönlü el sıkışır, Host ise **`[RSM\|1\|STATE]`**, **`[RSM\|1\|TELEM]`** (sal hızı, çapa, rota, saat, `WorldOrigin`) ve tüm pinleri `RPCExclude` rölesiyle eşler. | **Önerilir** (ortak harita kilidi, pinler ve birebir hız senkronu için) |
| **`RaftQoL`** (`v1.3.4`) | Yerel `+N` & `Sort` + Host Zırh/Uyarı | `+N` bildirim birleştirme ve `SortButtonHierarchyPolicy` düzeltmeli `Inventory_Player` Sırala (`[↓≡]`) yereldir. `2.0x` zırhlı temel hasar sönümlemesi otoriter `Block.Damage` üzerinde çalışır; `BarrelLootBoost` kapalıyken bile **`[RSG|1|ATTACK|...]`** paketi sohbete gösterilip tel gizlenir. | **Evet** (Host + Client aynı sürüm) |
| **`HarvestEverything`** (`v1.2.0`) | Yerel alet vuruşu + Varsayılan Kırılma Eşleme | Hem Host hem Client kendi aletiyle (Balta, Pala, Kürek, Makas, Kanca) ada nesnelerini kırabilir. Varsayılan olarak açık **`SyncPropBreakInMultiplayer = true`** ile kırılan nesne koordinatları **`[RSH|1|BREAK|...]`** + Host `RPCExclude` rölesi üzerinden tüm modlu oyuncularla anında eşlenir; taşan eşyalar vanilla `DropItem` ile yere düşer. | **Önerilir** (kırılan ada nesnelerinin herkeste aynı anda kaybolması için) |
| **`StackSizeBoost`** (`v1.3.6`) | Katalog & Envanter/Sandık Yuvaları | `ItemInstance_Inventory.stackSize` değerini (`20 → 50`) günceller. Ortak sandıklarda eşya bölünmesi yaşanmaması için odadaki **her oyuncuda aynı çarpan** bulunmalıdır. | **Zorunlu** (aynı `.cfg` değerleriyle) |

---

## 3. Desync Önleme ve `.rgd` Kayıt Dosyası Güvenliği Kuralları

1. **Aynı Sürüm ve Aynı `.cfg` Oranları:** Co-op odasındaki tüm Windows ve Linux oyuncularının aynı `RaftSimplified-v3.9.0` paketini kurması ve özellikle `StackSizeBoost` ile `RaftQoL` zırh çarpanlarını değiştirdilerse aynı `.cfg` dosyasını paylaşması önerilir.
2. **Ayrık ve Saf ASCII Tel Protokolleri:**
   - `[RSG|1|...]` (`GlobalSyncProtocol` — `BarrelLootBoost` & `RaftQoL`), `[RSH|1|BREAK|...]` (`HarvestSyncProtocol` — `HarvestEverything`), `[RSM|1|...]` (`SeaChartSyncProtocol` — `SeaChart`) ve `[RSC|1|...]` (`CrewSyncProtocol` — `CrewStatusHud`) önekleri birbirinden tamamen ayrıdır ve yalnızca ASCII karakterler içerir; tüm `ChatManager.HandleChatMessageInput` dinleyicileri `text[0] != '['` ile sıfır tahsisli çıkış yapar ve `CultureInfo.InvariantCulture` kullanır.
3. **%100 Vanilla `.rgd` Kayıt Uyumluluğu:**
   - `HarvestEverything`, `Landmark.landmarkItems` dizisine sahte öğe eklemez ve `SaveAndLoad.GetUniqueObjectIndex()` sayacını ilerletmez.
   - `RaftQoL`, `RGD_Block.BlockMaxHealth` alanını değiştirmeden çalışma zamanı kesirli hasar biriktiricisi kullanır.
   - `BarrelLootBoost`, Konvoy XP ve seyir defteri ilerlemesini `.rgd` dışındaki `RaftSimplified_ConvoyProgress.tsv` yan dosyasında atomik yedeklemeyle saklar.
   - `SeaChart`, `RGD_ResearchTableWorld` içine sızan sanal `24701` indeksini constructor anında temizler; keşif sisi, rota izi ve pin verilerini `RaftSimplified_SeaCharts/<world>.chart` yan dosyasında atomik `.tmp`/`.bak` düzeniyle saklar.
   - Bu sayede modlar kaldırıldığında tüm kayıtlar (`User/<SteamID>/World/*.rgd`) vanilla Raft'ta hatasız açılmaya devam eder.
