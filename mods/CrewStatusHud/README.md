# 👥 `CrewStatusHud` (`v1.3.0`) — 3B Perspektif Co-op Ekip Baş Üstü Sağlık & Durum Barları

- **Plugin GUID:** `com.mo4tal.raft.crew-status-hud`
- **Sürüm:** `1.3.0`
- **Varsayılan Kısayol:** `F11` (`ToggleHotkey`)

**CrewStatusHud**, co-op Raft oturumlarında ekip arkadaşlarınızın (ve isteğe bağlı olarak 3. şahıs kameradaki kendi karakterinizin) baş üstü **Can**, **Bonus Can**, **Susuzluk**, **Açlık**, **Nefes**, **Darbe/İyileşme Farkı**, **Yakın Mesafe Sayısal HP/Kalkan & Mesafe Mikro Satırı** ve **Durum Rozetlerini** Vanilla Raft ahşap/parşömen estetiğinde, sıfır bulanıklıklı `Screen-Space Overlay` (`1920x1080`, `sortingOrder = -9`, `[DefaultExecutionOrder(-20)]`) kanvas üzerinde ve kare başına **`0 B`** GC tahsisatıyla gösterir.

## Öne Çıkan Özellikler (`v1.3.0`)

1. **Gerçek 3B Blok Benzeri Perspektif Ölçekleme & FOV Telafisi (`CrewScaleCurveMode.Perspective3D`):**
   - Eski `3.5 m` yakın mesafe donması kaldırıldı; yeni hiperbolik perspektif eğrisi (`PerspectiveCloseScale = 1.38`, `PerspectiveMaxCloseScale = 1.72`, `PerspectiveFarMinScale = 0.36`, `PerspectiveReferenceDistance = 2.5 m`, `PerspectiveSoftOffset = 1.10 m`, `PerspectiveExponent = 0.86`) ile yakın duran arkadaşların barları 3B dünya nesneleriyle orantılı biçimde büyür (`~189 px` @ `1.2 m`, `~152 px` @ `2.5 m`) ve uzaklaştıkça kesintisiz biçimde küçülür (`~40 px` uzak).
   - Canlı kamera dikey FOV telafisi (`EnableFovCompensation = true`, referans `60°`, `[0.55..1.45]` kelepçeli) sayesinde farklı görüş açılarında tutarlı fiziksel oran korunur.
   - Tüm yeni parametreler yeni `v1.3.0` yapılandırma anahtarları olarak bağlanır; mevcut `.cfg` dosyaları üzerine yükseltme yapıldığında Windows (D3D11) ve Linux (Steam Proton/DXVK) üzerinde anında 3B perspektif moduna geçilir (isteyenler `ScaleCurveMode = LegacyCurve` seçebilir).

2. **3 Kademeli Mesafe Ayrıntısı (`CrewDetailLod`), `%25/%50/%75` Kılavuz Çentikleri & Mikro Okuma (`0 B/frame`):**
   - Ana can barına önceden ayrılmış (sıfır çalışma zamanı `Instantiate`) ince `%25 / %50 / %75` kılavuz çentikleri eklendi; uzak mesafede (`FarSilhouette`) tamamen sönümlenip kapatılır.
   - Yakın mesafede (`ClosePrecision`) veya nişangâh odağında isteğe bağlı sayısal can/kalkan (`85 / 100` veya kalkanlı `85+15`) ve mesafe (`2.5 m` / `15 m`) mikro satırı (`ShowNumericHpOnCloseOrAim = true`) önceden oluşturulmuş tablolar ve kirli-demet önbelleğiyle `0 B/frame` (`CultureInfo.InvariantCulture`) çizilir.

3. **Bar Üstü Ortalanmış Sıfır-Kırpmalı Tipografi & Dinamik Kompozit Sağlık:**
   - Oyuncu adı **`28 px` güvenli kutu** (`NameSafeRectHeight = 28f`, `extraPadding = false`) ile ana can barının tam üstünde ortalanır (`NameAboveBarAnchorY = -1.0f`, `TextAlignmentOptions.Bottom`); durum rozetleri (`BAYGIN`, `Taşınıyor`, `Uyuyor`, `Nefes`, `İyileşiyor`, `Koruma`, `Zırh %`) adın üstünde yer alır.
   - `CrewDamageChipState.ObserveCompositeHealth` ile hem ana can hem bonus kalkan (`BonusHp`) kendi gecikmeli hasar izine, darbe parlamasına, hafif ölçek tepkisine (`+4.5%`) ve çift yönlü `-25` / `+18` fark göstergesine sahiptir.
   - `ShaderUtilities.UpdateShaderRatios` ve `LateUpdate` içindeki `EnsureFontReady()` ile geç yüklenen SDF atlasları anında tüm yuvalara yeniden bağlanır.

4. **Modsuz Co-op Yedek Tahmincisi & Çapraz-Mod Ekran Kutusu Köprüsü (`CrewStatusExternalApi`):**
   - Modsuz arkadaşlar için `CrewVanillaHealthEstimator` gerçek hasarı yakalar ve sahte `BAYGIN` oluşmasını önler; modlu arkadaşlar arasında `[RSC|1|...]` P2P + Host `RPCExclude` rölesiyle tam senkron yürütülür (tek oyunculuda `0` paket).
   - `ActiveScreenBoxCount` / `TryGetActiveScreenBox` yeni 3B perspektif ölçeğine ve mikro okuma yüksekliğine tam uyan sınırlayıcı kutuları `0 B/frame` yayınlayarak `MobHealthBar v1.3.0` ile çakışma önlemeyi %100 doğru tutar.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.crew-status-hud.cfg`)

- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F11`), `HideWhenMenuOpen`, `HideVanillaNameTags`, `ShowLocalPlayerInThirdPerson`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`8`), `MaxDistance` (`30`), `BarMaxDistance` (`22`), `DownedMaxDistance` (`95`), `ShowDownedThroughWalls` (`true`), `CheckLineOfSight` (`true`), `ReticleConeDot` (`0.985`), `AutoCompactWhenHealthy` (`true`), `HealthyThreshold` (`0.92`)
- `[03. Gorunum ve Tipografi]`: `ShowPlayerName`, `ShowStatusBadges`, `ShowBreathBar`, `ShowNumericHpOnCloseOrAim` (`true`), `ChipHoldSeconds` (`0.22`), `ChipGlideSpeed` (`1.65`), `ScaleCurveMode` (`Perspective3D`), `PerspectiveReferenceDistance` (`2.5`), `PerspectiveSoftOffset` (`1.10`), `PerspectiveExponent` (`0.86`), `PerspectiveCloseScale` (`1.38`), `PerspectiveMaxCloseScale` (`1.72`), `PerspectiveFarMinScale` (`0.36`), `EnableFovCompensation` (`true`), `UiScaleMultiplier` (`1.0`), `NearScale` (`1.00`), `FarScale` (`0.46`), `BarOpacity` (`0.72`), `IdleOpacityMultiplier` (`0.58`)
- `[04. Ag Senkronizasyonu]`: `EnableNetworkSync` (`true`)
