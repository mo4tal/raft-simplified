# 👥 `CrewStatusHud` (`v1.2.0`) — Dinamik Co-op Ekip Baş Üstü Sağlık & Durum Barları

- **Plugin GUID:** `com.mo4tal.raft.crew-status-hud`
- **Sürüm:** `1.2.0`
- **Varsayılan Kısayol:** `F11` (`ToggleHotkey`)

**CrewStatusHud**, co-op Raft oturumlarında ekip arkadaşlarınızın (ve isteğe bağlı olarak 3. şahıs kameradaki kendi karakterinizin) baş üstü **Can**, **Bonus Can**, **Susuzluk**, **Açlık**, **Nefes**, **Darbe/İyileşme Farkı** ve **Durum Rozetlerini** Vanilla Raft ahşap/parşömen estetiğinde, sıfır bulanıklıklı `Screen-Space Overlay` (`1920x1080`, `sortingOrder = -9`, `[DefaultExecutionOrder(-20)]`) kanvas üzerinde ve kare başına **`0 B`** GC tahsisatıyla gösterir.

## Öne Çıkan Özellikler (`v1.2.0`)

1. **Görünmez Oyuncu Adı Kök Neden Düzeltmesi & Bar Üstü Ortalanmış Yerleşim:**
   - `Unity.TextMeshPro.dll` incelemesinde `12.8pt` `NotoSemiCondensedRussianRegular` satır yüksekliğinin (`~17.43 px`) eski `16 px` isim kutusunu aşarak TMP `Ellipsis` modunda karakter 0'da `unicode = 3u` (`0` glif) kırpmasına yol açtığı kanıtlandı.
   - Oyuncu adı artık **`28 px` güvenli kutu** (`NameSafeRectHeight = 28f`, `extraPadding = false`) ile doğrudan ana can barının **tam üstünde çok az bir boşlukla ortalanmış** (`NameAboveBarAnchorY = -1.0f`, `TextAlignmentOptions.Bottom`) çizilir; uzak mesafede (`>22 m`) barlar sönümlendiğinde zarifçe tekil isim konumuna kayar.
   - Durum rozetleri (`BAYGIN`, `TAŞINIYOR`, `UYUYOR`, `NEFES`, `İYİLEŞİYOR`, `KORUMALI`, `ZIRH`) `20 px` güvenli kutu ve `TextOverflowModes.Overflow` ile ismin tam üstünde ortalanır.
   - `ShaderUtilities.UpdateShaderRatios` ve `LateUpdate` içindeki `EnsureFontReady()` ile geç yüklenen SDF atlasları anında tüm yuvalara yeniden bağlanır.

2. **Dinamik Kompozit Sağlık, İyileşme, Bonus Kalkan & Çift Yönlü Darbe Farkı:**
   - `CrewDamageChipState.ObserveCompositeHealth` ile hem ana can hem bonus kalkan (`BonusHp`) kendi gecikmeli hasar izine, darbe parlamasına, hafif ölçek tepkisine (`+4.5%`) ve çift yönlü `-25` / `+18` fark göstergesine sahiptir.
   - İyileşme sırasında bar üzerinde zümrüt-adaçayı iyileşme izi parlar; `BuffManager.BuffResult` ve `PlayerStats.hasDeathPrevention` üzerinden `Healing`, `DeathPrevention` ve `DamageOverTime` (`[RSC|1|S]` geriye uyumlu bayrak bitleri) canlı aktarılır.
   - Kalıcı `TrackedCrewMember.PersistentChipState` sayesinde oyuncu kameradan çıkıp geri girdiğinde veya odak opaklığı değiştiğinde darbe izi ve son çatışma uyanıklığı (`4.5 sn`) kaybolmaz.

3. **Modsuz Co-op Arkadaşlar İçin Akıllı Vanilya Sağlık Tahmincisi (`CrewVanillaHealthEstimator`):**
   - `Network_Entity.Damage` kancası modsuz arkadaşların aldığı gerçek hasarı anında yakalar; pasif toparlanma modeliyle uzun süre hasar alınmadığında canın sonsuza dek kritik seviyede takılı kalmasını ve sahte `BAYGIN` oluşmasını engeller.
   - Modlu ekip arkadaşları arasında `[RSC|1|...]` adaptif P2P + Host `RPCExclude` rölesiyle tam Can/Bonus/Açlık/Susuzluk/Nefes/Zırh/Durum senkronu yürütülür (tek oyunculuda `0` paket).

4. **Çapraz-Mod Ekran Kutusu ve Acil Durum Köprüsü (`CrewStatusExternalApi`):**
   - `TryGetPlayerSummary` ile `SeaChart` ve `PlayerCompass`'a baygın/kritik uyarıları sağlar.
   - `ActiveScreenBoxCount` / `TryGetActiveScreenBox` ile aktif ekip barı ekran kutularını `0 B/frame` yayınlayarak `MobHealthBar v1.2.0` ile yaratık ↔ oyuncu barı örtüşmesini tamamen önler.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.crew-status-hud.cfg`)

- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F11`), `HideWhenMenuOpen`, `HideVanillaNameTags`, `ShowLocalPlayerInThirdPerson`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`8`), `MaxDistance` (`30`), `BarMaxDistance` (`22`), `DownedMaxDistance` (`95`), `ShowDownedThroughWalls` (`true`), `CheckLineOfSight` (`true`), `ReticleConeDot` (`0.985`), `AutoCompactWhenHealthy` (`true`), `HealthyThreshold` (`0.92`)
- `[03. Gorunum ve Tipografi]`: `ShowPlayerName`, `ShowStatusBadges`, `ShowBreathBar`, `ChipHoldSeconds` (`0.22`), `ChipGlideSpeed` (`1.65`), `UiScaleMultiplier` (`1.0`), `NearScale` (`1.00`), `FarScale` (`0.46`), `BarOpacity` (`0.72`), `IdleOpacityMultiplier` (`0.58`)
- `[04. Ag Senkronizasyonu]`: `EnableNetworkSync` (`true`)
