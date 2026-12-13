# 🎯 `MobHealthBar` (`v1.3.0`) — 3B Perspektif Ölçekli, Yüksek Hassasiyetli 21-Tür Yaratık Can Barı

Plugin GUID: `com.mo4tal.raft.mob-health-bar`  
Sürüm: `1.3.0`

**MobHealthBar**, Raft'taki **21 aktif yaratık türünün her biri için ayrı ayrı doğrulanmış davranış profili**, 3B blok ve yaratık boyutlarıyla orantılı **gerçek iğne-deliği (pinhole) 3B perspektif ölçekleme (`Perspective3D`)**, `0.1 HP` / `%0.1` hassasiyetli can okuması, **havuzlu dinamik HP cetvel çentikleri**, **3 kademeli mesafe LOD**, barın tam üstünde asla kırpılmayan SDF yaratık adı, **`CrewStatusHud` ile çapraz-mod çakışma önleme** ve Windows (D3D11) ile Linux (Steam Proton/DXVK) üzerinde **`0 B/frame`** performans sunan ekran uzayı yaratık can barı eklentisidir.

## Öne Çıkan Özellikler (`v1.3.0`)

1. **Gerçek 3B İğne-Deliği Perspektif Ölçekleme & FOV Telafisi (`MobScaleCurveMode.Perspective3D`):**
   - Standart bar tabanı `184×15 px`, Boss bar tabanı `256×19 px` ve toplam zarf `42 px` olarak büyütülmüş; yakın mesafede (`1.2–3.5 m`) 3B Raft blokları ve yaratıklarıyla doğal orantıda büyüyen, uzaklaştıkça kesintisiz ve monoton biçimde küçülen hiperbolik perspektif eğrisi eklenmiştir.
   - Kamera dikey görüş açısı (FOV) 60° referansına göre otomatik telafi edilir (`EnableFovCompensation = true`, `[0.55..1.45]`).
   - 21 yaratık türü fiziksel gövde boyutlarına göre `BodyScaleFactor` katsayısı taşır (küçük türler `0.92×`, orta `1.00×`, büyük `1.10×`, Bosslar `1.08×`).
   - Uzun gövdeli 3B yaratıklarda (Köpekbalığı, Ayı, Domuz, Bosslar) bar ankoru yatay eksende de `Renderer.bounds.center.x/z` ile `%60` harmanlanıp üstel yumuşatmayla gövde merkezine kilitlenir.

2. **Yüksek Hassasiyet (`0.1 HP` & `%0.1`), Dinamik HP Cetveli & 3 Kademeli Mesafe LOD (`MobDetailLod`):**
   - **`HpTextFormat.DetailedPrecision` (varsayılan):** Tamsayılarda `85 / 100 (%85)`, kesirli canlarda `84.6 / 100 (%84.6)` biçimini ve `-12.5 ×3` / `-13 ×3` kesirli darbe farklarını `0 B/frame` önbellekle üretir.
   - **Dinamik HP Cetvel Çentikleri:** Her yuvada önceden ayrılmış 9 çentik + `%20` kritik eşik işareti (`0` çalışma anı `Instantiate`): `MaxHp` değerine göre otomatik bölücüler (`<=40` için 10 HP, `<=120` için 25 HP, `<=250` için 50 HP; Bosslarda `%25 / %50 / %75` pirinç faz çizgileri + yakın LOD ara çentikleri).
   - **3 Kademeli Mesafe LOD (`MobDetailLod`):**
     - `ClosePrecision` (`scale >= 0.76` veya nişangâh hedefi): tam `DetailedPrecision`, ana + ara cetvel çentikleri, durum etiketi, darbe farkı/kombo ve bar altı taktik telemetri satırı (`3.2 m • ~3 vuruş`).
     - `MidTactical` (`0.46 <= scale < 0.76`): ana çentikler, `Mevcut / Maks`, isim, durum etiketi ve darbe farkı; ara çentikler ve alt telemetri gizlenir.
     - `FarSilhouette` (`scale < 0.46` ve nişangâh dışı): uzaktan sıkışık bulanıklığı önleyen tertemiz kompakt bar + hasar izi + keskin isim.

3. **Güvenli SDF Tipografi, 21-Tür Dinamik Durumlar & Çapraz-Mod Uyum:**
   - `28 px` güvenli TMP isim kutusu (`NameSafeRectHeight = 28f`, `TextAlignmentOptions.Bottom`, `extraPadding = false`, `ShaderUtilities.UpdateShaderRatios`, `EnsureFontReady`) ile Türkçe karakterler (`ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü`) Windows ve Linux/Proton'da jilet keskinliğinde çizilir.
   - Köpekbalığı (`Salı Isırıyor` + `MASK_Block` bypass), Martı (`Ekin Gagalıyor` / yuvada sessiz), Bosslar (`Anne Ayı`, `Gergedan Köpekbalığı`, `Alfa Sırtlan`), `Buz Böceği` (`Kalkanlı`), `Balon Balığı` (`Zehirli`), vahşi ada hayvanları (`24 m` Ağ Atar nişanı + `★ Nadir`) ve evcil hayvan bakım uyarısı (`Aç`).
   - İlk-darbe tohumlaması (`PreSeedAndObserveDamage`), çift yönlü hasar/kombo/iyileşme izi, `0.38 sn` öldürücü darbe boşalması ve `CrewStatusHud` (`[DefaultExecutionOrder(-10)]` + `ScreenOverlapSolver.ResolveWithObstacles`) ile tam çakışma önleme.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.mob-health-bar.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F6`), `HideWhenMenuOpen`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`12`), `MaxDistance` (`32`), `BossMaxDistance` (`52`), `AggroShowRadius` (`16`), `CombatHoldSeconds` (`8`), `ReticleConeDot` (`0.985`), `AlwaysShowHostilesInRange`, `CheckLineOfSight`
- `[03. Evcil Hayvanlar]`: `HideFullHpDomestic` (`true`), `ShowDomesticOnAim` (`true`), `DomesticAimMaxDistance` (`10`), `ShowCustomPetNames` (`true`), `ShowStarvingDomesticAlert` (`true`)
- `[04. Gorunum ve Tipografi]`: `LanguageMode` (`Turkish`), `HpFormat` (`DetailedPrecision` / `CurrentAndMax` / `CurrentOnly` / `Percentage` / `CurrentMaxAndPercent` / `Hidden`), `HpPlacement` (`InsideBarCenter` / `BelowBarCenter`), `ShowCreatureName`, `ShowDynamicStateTags`, `ShowComboMultiplier`, `ShowKillBlowLinger`, `ShowPrecisionRulerTicks` (`true`), `ShowTacticalTelemetry` (`true`), `HitDeltaMode` (`InlineMinimal`), `ChipHoldSeconds`, `ChipGlideSpeed`, `UiScaleMultiplier` (`1.0`), `NearScale` (`0.96`, yalnızca `LegacyLinear`), `FarScale` (`0.68`, yalnızca `LegacyLinear`), `BarOpacity` (`0.78`)
- `[05. 3B Perspektif Olcekleme]`: `ScaleCurveMode` (`Perspective3D` / `LegacyLinear`), `PerspectiveReferenceDistance` (`2.6`), `PerspectiveSoftOffset` (`1.15`), `PerspectiveExponent` (`0.88`), `PerspectiveCloseScale` (`1.08`), `PerspectiveMaxCloseScale` (`1.42`), `PerspectiveFarMinScale` (`0.28`), `EnableFovCompensation` (`true`)
