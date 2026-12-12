# 🎯 `MobHealthBar` (`v1.2.0`) — 21-Tür Dinamik Yaratık Can Barı & Vanilla Raft Estetiği

Plugin GUID: `com.mo4tal.raft.mob-health-bar`  
Sürüm: `1.2.0`

**MobHealthBar**, Raft'taki **21 aktif yaratık türünün her biri için ayrı ayrı doğrulanmış davranış profili**, barın tam üstünde çok az bir boşlukla ortalanmış **asla kırpılmayan SDF yaratık adı**, dinamik durum etiketleri, ilk-darbe ve çift yönlü hasar/kombo/iyileşme izleri, **`CrewStatusHud` ile çapraz-mod çakışma önleme** ve Windows/Linux Proton'da **`0 B/frame`** performans sunan ekran uzayı yaratık can barı eklentisidir.

## Öne Çıkan Özellikler (`v1.2.0`)

1. **Barın Tam Üstünde Ortalanmış, %100 Görünür İsim & Güvenli Tipografi:**
   - Yaratık adı doğrudan bar çerçevesinin üst ortasına (`~1.5 px` nefes boşluğuyla) ortalanır.
   - `28 px` güvenli TMP kutusu + `extraPadding = false` + `ShaderUtilities.UpdateShaderRatios` + `EnsureFontReady()` ile `TextMeshProUGUI` `Ellipsis` `0`-glif kesme hatası kökten giderilmiştir; Türkçe karakterler (`ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü`) Windows ve Linux/Proton'da jilet keskinliğinde çizilir.
   - Sayısal can okuması (`85 / 100`, `85`, `%85`, `85 / 100 (%85)`) varsayılan olarak barın tam ortasında (`InsideBarCenter`) ya da istenirse barın hemen altında (`BelowBarCenter`) ortalanır.

2. **21 Yaratık Türünün Her Biri İçin Özel Denetlenmiş Davranış (`SpeciesProfileCatalog`):**
   - **Köpekbalığı:** Salı ısırırken (`biteRaftState.isBitingRaft`) `Salı Isırıyor` kızıl-kor etiketi gösterir, zemin/tahta `MASK_Block` görüş hattı engelini aşarak sal güvertesinden görünür kalır ve sakin devriyede gereksiz kalabalık yapmaz.
   - **Martı & Çığlıkçılar (`Seagull`, `StoneBird`, `StoneBirdCaravan`):** Yuvasında sakin yatan martılar (`SeagullState.Ruva`) ekranı kirletmez; ekin gagalayan martılar (`Ekin Gagalıyor`) ve taş düşüren Çığlıkçılar geniş menzilde anında görünür, kanat çırpma titreşimi yumuşatılır.
   - **Boss / Alfa Yaratıklar (`Anne Ayı`, `Gergedan Köpekbalığı`, `Alfa Sırtlan`):** `198×15 px` altın çerçeveli bar, sol elmas/arma madalyonu, **`%25 / %50 / %75` faz ayrım çentikleri**, `Kalkanlı` (dokunulmazlık fazı) ve `İyileşiyor` (`Alfa Sırtlan` beslenme fazı) dinamik etiketleri.
   - **Özel Kara & Deniz Yaratıkları:** `Buz Böceği` kabuk kalkanında (`Kalkanlı`), `Balon Balığı` şişme/patlama anında (`Zehirli`), şaha kalkan Ayı/Kutup Ayısı/Yaban Domuzu canlı `Renderer.bounds` tavan takibiyle (`SmoothVerticalAnchor`) pürüzsüz izlenir.
   - **Ada Vahşi & Sal Evcil Hayvanları (`Lama`, `Keçi`, `Tavuk`):** Adadaki vahşi hayvanlarda Ağ Atar için `24 m` nişan menzili + nadir renk varyantında `★ Nadir` etiketi; saldaki evcil hayvanlarda açlık anında `Aç` bakım uyarısı; herhangi bir oyuncu taşırken otomatik gizleme.

3. **Dinamik RPG Sağlık Mekaniği (`DamageChipState` & `TrackedMobEntry`):**
   - **İlk-Darbe Tohumlaması (`PreSeedAndObserveDamage`):** Daha önce ekranda görünmeyen bir yaratığa vurulan ilk darbe dahi vuruş öncesi candan başlatılarak tam altın chip izi, parlama ve darbe farkı üretir.
   - **Çift Yönlü Hasar / Kombo / İyileşme:** Ardışık darbelerde toplam hasar + kombo çarpanı (`-45 ×3`), darbe ölçek tepkisi (`+5.5%`), `<%20 HP` kritik nabız, iyileşmelerde zümrüt-adaçayı iyileşme izi + `+15` farkı ve öldürücü darbede `0.38 sn` zarif boşalma (`ShowKillBlowLinger`).
   - **Çapraz-Mod Çakışma Önleme (`0 B/frame`):** `[DefaultExecutionOrder(-10)]` ile `CrewStatusHud` (`-20`) sonrasında çalışır; aktif co-op oyuncu bar kutularını `CrewStatusExternalApi.TryGetActiveScreenBox` üzerinden okuyup `ScreenOverlapSolver.ResolveWithObstacles` ile örtüşmeyi sıfırlar.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.mob-health-bar.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleHotkey` (`F6`), `HideWhenMenuOpen`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`12`), `MaxDistance` (`32`), `BossMaxDistance` (`52`), `AggroShowRadius` (`16`), `CombatHoldSeconds` (`8`), `ReticleConeDot` (`0.985`), `AlwaysShowHostilesInRange`, `CheckLineOfSight`
- `[03. Evcil Hayvanlar]`: `HideFullHpDomestic` (`true`), `ShowDomesticOnAim` (`true`), `DomesticAimMaxDistance` (`10`), `ShowCustomPetNames` (`true`), `ShowStarvingDomesticAlert` (`true`)
- `[04. Gorunum ve Tipografi]`: `LanguageMode` (`Turkish`), `HpFormat` (`CurrentAndMax` / `CurrentOnly` / `Percentage` / `CurrentMaxAndPercent` / `Hidden`), `HpPlacement` (`InsideBarCenter` / `BelowBarCenter`), `ShowCreatureName`, `ShowDynamicStateTags` (`true`), `ShowComboMultiplier` (`true`), `ShowKillBlowLinger` (`true`), `HitDeltaMode` (`InlineMinimal`), `ChipHoldSeconds`, `ChipGlideSpeed`, `UiScaleMultiplier` (`1.0`), `NearScale` (`0.96`), `FarScale` (`0.68`), `BarOpacity` (`0.78`)
