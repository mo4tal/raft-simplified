# 👥 `CrewStatusHud` (`v1.1.1`) — Co-op Ekip Durum Barı & Canlı Senkronizasyon

- **Plugin GUID:** `com.mo4tal.raft.crew-status-hud`
- **Sürüm:** `1.1.1`
- **Varsayılan Kısayol:** `F11` (`ToggleHotkey`)

**CrewStatusHud**, co-op Raft oturumlarında ekip arkadaşlarınızın (ve isteğe bağlı olarak 3. şahıs kameradaki kendi karakterinizin) baş üstü **Can**, **Bonus Can**, **Susuzluk**, **Açlık**, **Nefes** ve **Zırh / Durum Rozeti** bilgilerini Vanilla Raft ahşap/parşömen estetiğinde, sıfır bulanıklıklı `Screen-Space Overlay` (`1920x1080`, `sortingOrder = -9`) kanvas üzerinde ve kare başına **`0 B`** GC tahsisatıyla gösterir.

## Öne Çıkan Özellikler

1. **Sahte `"BAYGIN"` & Yapışkan Bayrak Kök Neden Düzeltmesi (`v1.1.0`):**
   - Uzak oyuncularda SteamID gecikmeli bağlanırsa (`steamId == 0 -> gerçek SteamID`) kayıt defteri senkron durumunu dinamik olarak yeniden bağlar.
   - Uzak oyuncularda Raft'ın pasif can yenilenmesini senkronlamamasından kaynaklanan bayat `Stats.IsDead` / `stat_health <= 0` değerleri artık asla sahte baygınlık üretmez; yalnızca `PlayerScript.IsDead` esas alınır ve hayattaki modsuz oyuncuda bayat `<= 0.001` can değeri `1.0` olarak güvenle düzeltilir.
   - `CrewInterpolatedState.ObserveVanillaImmediateSignals` ile kilitlemesiz (non-latching) anlık geçiş gözlemi: yatakta dirilme/yeniden doğma (`Player.OnRespawnComplete` ve `IsDead: true -> false`) anında `Dead` + `BeingCarried` bayraklarını temizler; `EvaluateSummary` yalnızca `CrewStatusFlags.Dead` bayrağını esas alır.
   - Doğrudan `Message_IngameChat` P2P/RPC gönderimi, bayrak geçişlerinde `0.04s` anlık debounce (`FlagTransitionDebounceSeconds`) ve yeni katılan uzak oyuncular için sınırlı `[RSC|1|REQ]` el sıkışma denemesi (`+0.6s`, `+2.2s`, `+5.5s`, en fazla 3 deneme) içerir.

2. **Ergonomik Görsel Yenileme, Perspektif Ölçekleme & Sakin Saydamlık (`v1.1.0`):**
   - **~%30 Daha Zarif Barlar:** `110×9` ana can barı, `53×7` ikili susuzluk/açlık barları, `4.5px` nefes barı, `13.5px` kalp / `10.5px` damla-but parşömen kulakçıkları ve `%45` yumuşatılmış ince gölge.
   - **+%10 Büyütülmüş & Ortalanmış Oyuncu Adı:** `12.8pt` kalın `#FAF5E8` SDF oyuncu adı (`154px` genişlik, `Bottom` ortalama) barın tam üst merkezine oturur; bağlamsal durum rozetleri (`BAYGIN`, `Taşınıyor`, `Uyuyor`, `Nefes`, `Zırh %`, `9.4pt`, `13px`) adın tam üstünde ortalanır ve asla ismi sola itmez.
   - **Doğal Perspektif Ölçekleme & Uzak Mesafe Bar Sönümlemesi:** `FarScale + (NearScale - FarScale) * (1 - t)^1.40` eğrisiyle oyuncu uzaklaştıkça (`3.5m -> 22m -> 30m`) widget doğal biçimde küçülür. Hayattaki oyuncularda barlar `~15m..22m` (`BarMaxDistance * 0.68 .. BarMaxDistance`) arasında yumuşakça `0`'a sönümlenip kaybolur (isim etiketi `30m`'ye kadar kalır; alt barlar `13m` sonrasında nişangâh/kritik yoksa erken kompaktlaşır). Baygın kurtarma modunda barlar `95m`'ye (`DownedMaxDistance`) kadar tam görünür kalır.
   - **Sakin Bağlamsal Saydamlık:** Odak tavanı varsayılan `BarOpacity = 0.72`; sağlıklı ve nişangâh dışındaki arkadaşlarda `BarOpacity * IdleOpacityMultiplier` (`~0.42`) sakin yumuşaklığında durur, nişangâha alındığında veya hasar/kritik durumunda `0.72`'ye, gerçek baygın kurtarma modunda en az `0.86`'ya yumuşakça yükselir.

3. **Kusursuz Online Senkron (`[RSC|1|...]` & Host `RPCExclude` Rölesi):**
   - Host gelen `[RSC|1|...]` istemci paketlerini `RPCExclude` ile diğer istemcilere aktararak 3+ kişilik co-op odalarında da tam senkron sağlar; kendi kendine yankıyı önler.
   - `ChatManager.HandleChatMessageInput` prefix'i (`O(1)` `[` kontrolü) ile sohbete sızmadan çalışır.
   - Tek oyunculuda (`Raft_Network.InSinglePlayerMode` veya `remoteUsers.Count == 0`) **`0`** paket gönderir.
   - Adaptif delta zamanlayıcı (`0.04s` bayrak geçişi, `0.15s` acil hasar debounce, `0.85s` normal değişim, `4.5s` kalp atışı), `ushort` wrap-around sıra numarası koruması, gönderici yankı filtresi ve paketler arası yumuşak interpolasyon içerir.
   - Modsuz arkadaşlarda asla sahte açlık/susuzluk uydurmaz; yalnızca doğrulanabilir vanilla verilerle Can + Durum barı gösterir.

4. **Harici Mod Köprüsü (`CrewStatusExternalApi`):**
   - `RaftSimplified.CrewStatusHud.Runtime.CrewStatusExternalApi.TryGetPlayerSummary(ulong steamId, out float hpNormalized, out bool isDowned, out bool isCritical)` ile `SeaChart` ve `PlayerCompass` modlarına baygın/kritik co-op uyarıları sağlar.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.crew-status-hud.cfg`)

- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F11`), `HideWhenMenuOpen`, `HideVanillaNameTags`, `ShowLocalPlayerInThirdPerson`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`8`), `MaxDistance` (`30`), `BarMaxDistance` (`22`), `DownedMaxDistance` (`95`), `ShowDownedThroughWalls` (`true`), `CheckLineOfSight` (`true`), `ReticleConeDot` (`0.985`), `AutoCompactWhenHealthy` (`true`), `HealthyThreshold` (`0.92`)
- `[03. Gorunum ve Tipografi]`: `ShowPlayerName`, `ShowStatusBadges`, `ShowBreathBar`, `ChipHoldSeconds` (`0.22`), `ChipGlideSpeed` (`1.65`), `UiScaleMultiplier` (`1.0`), `NearScale` (`1.00`), `FarScale` (`0.46`), `BarOpacity` (`0.72`), `IdleOpacityMultiplier` (`0.58`)
- `[04. Ag Senkronizasyonu]`: `EnableNetworkSync` (`true`)
