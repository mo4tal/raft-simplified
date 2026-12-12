# 👥 `CrewStatusHud` (`v1.0.1`) — Co-op Ekip Durum Barı & Canlı Senkronizasyon

- **Plugin GUID:** `com.mo4tal.raft.crew-status-hud`
- **Sürüm:** `1.0.1`
- **Varsayılan Kısayol:** `F11` (`ToggleHotkey`)

**CrewStatusHud**, co-op Raft oturumlarında ekip arkadaşlarınızın (ve isteğe bağlı olarak 3. şahıs kameradaki kendi karakterinizin) baş üstü **Can**, **Bonus Can**, **Susuzluk**, **Açlık**, **Nefes** ve **Zırh / Durum Rozeti** bilgilerini Vanilla Raft Görsel 1 & Envanter ahşap/parşömen estetiğinde, sıfır bulanıklıklı `Screen-Space Overlay` (`1920x1080`, `sortingOrder = -9`) kanvas üzerinde ve kare başına **`0 B`** GC tahsisatıyla gösterir.

## Öne Çıkan Özellikler

1. **Vanilla Raft Tasarım Dili, Y-Koridoru & Sıfır Bulanıklık (`v1.0.1`):**
   - Kalınlaştırılmış `32×32` damla/but silüetleri, vanilla kuyu/ahşap çerçeve tonları ve sıcak parşömen (`10.2pt` `#FAF5E8`) durum rozetleri içerir.
   - `Dialogue_UI.IsShowingDialogue` ve `SeaChart` modal haritası açıkken otomatik gizlenir; ekran üst-orta bölgesindeki barlar `PlayerCompass` şeridinin Y-koridorunu koruyacak şekilde hizalanır.
   - Uzak oyunculardaki bulanık 3B `Network_Player.playerNameTextMesh` `MeshRenderer` bileşeni mod aktifken gizlenir (`Destroy` edilmez); `F11` veya mod kapatıldığında ve `GeneralSettingsBox.ShowNameTag` değiştiğinde eksiksiz geri yüklenir.
   - Üst satırda `CrewFontProvider` (`RaftTurkishFallback_DynamicSDF` + tek geçişli SDF `Underlay` gölge) ile keskin `#FAF5E8` oyuncu adı ve yalnızca aktif durumlarda küçük bağlamsal rozet (`BAYGIN`, `Taşınıyor`, `Uyuyor`, `Nefes`, `Zırh %`).
   - Ana can barında ahşap oyuk çerçeve (`#3E2816` / `#593B21` / `#2B1B0E`), sol `%15` (`WellBeingLimit = 0.15f`) vanilla kritik çentik çizgisi, sıcak terakota-kırmızı can dolgusu (`#BA4932`), `0.22s` gecikmeli fildişi hasar izi, `stat_BonusHealth` altın-kehribar uzantısı (`#D9A84E`) ve sol dışta yuvarlatılmış parşömen kalp kulakçığı (`#B59B67` / `#3F2613`).
   - Alt ikili simetrik barlarda sol yarıda su damlası rozeti + susuzluk barı (`#C0A66D` + altın bonus), sağ yarıda açlık barı (`#C0A66D` + altın bonus) + but rozeti ve her ikisinde `%15` kritik çentik.
   - Su altı veya `oxygen < 0.98f` iken altta ince okyanus-camgöbeği (`#6CC4D8`) nefes barı; `%15` altı barlarda vanilla `UISlider_Stat` sinüs nabzı; baygın (`IsDead`) durumda kırmızı-kehribar kurtarma modu (`ShowDownedThroughWalls = true`, `120m` menzil); tüm değerler `> %92` ve nişangâh üstünde değilken alt barların zarifçe yumuşaması (`AutoCompactWhenHealthy = true`).

2. **Kusursuz Online Senkron (`[RSC|1|...]` & Host `RPCExclude` Rölesi):**
   - Host gelen `[RSC|1|...]` istemci paketlerini `RPCExclude` ile diğer istemcilere aktararak 3+ kişilik co-op odalarında da tam senkron sağlar; kendi kendine yankıyı önler.
   - `ChatManager.HandleChatMessageInput` prefix'i (`O(1)` `[` kontrolü) ile sohbete sızmadan çalışır.
   - Tek oyunculuda (`Raft_Network.InSinglePlayerMode` veya `remoteUsers.Count == 0`) **`0`** paket gönderir.
   - Adaptif delta zamanlayıcı (`0.15s` acil debounce, `0.85s` normal değişim, `4.5s` kalp atışı), `ushort` wrap-around sıra numarası koruması, gönderici yankı filtresi ve paketler arası yumuşak interpolasyon içerir.
   - Modsuz arkadaşlarda asla sahte açlık/susuzluk uydurmaz; yalnızca doğrulanabilir vanilla `Stats.stat_health`, `PlayerScript.IsDead`, `RessurectComponent.BeingCarried` ve `BedComponent.Sleeping` verileriyle Can + Durum barı gösterir.

3. **Harici Mod Köprüsü (`CrewStatusExternalApi`):**
   - `RaftSimplified.CrewStatusHud.Runtime.CrewStatusExternalApi.TryGetPlayerSummary(ulong steamId, out float hpNormalized, out bool isDowned, out bool isCritical)` ile `SeaChart` ve `PlayerCompass` modlarına baygın/kritik co-op uyarıları sağlar.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.crew-status-hud.cfg`)

- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F11`), `HideWhenMenuOpen`, `HideVanillaNameTags`, `ShowLocalPlayerInThirdPerson`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`8`), `MaxDistance` (`56`), `DownedMaxDistance` (`120`), `ShowDownedThroughWalls` (`true`), `CheckLineOfSight` (`true`), `ReticleConeDot` (`0.985`), `AutoCompactWhenHealthy` (`true`), `HealthyThreshold` (`0.92`)
- `[03. Gorunum ve Tipografi]`: `ShowPlayerName`, `ShowStatusBadges`, `ShowBreathBar`, `ChipHoldSeconds` (`0.22`), `ChipGlideSpeed` (`1.65`), `UiScaleMultiplier` (`1.0`), `NearScale` (`0.98`), `FarScale` (`0.72`), `BarOpacity` (`0.90`)
- `[04. Ag Senkronizasyonu]`: `EnableNetworkSync` (`true`)
