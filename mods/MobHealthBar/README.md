# 🎯 `MobHealthBar` (`v1.1.2`) — Vanilla Raft Estetiğinde Yaratık Can Barı

Plugin GUID: `com.mo4tal.raft.mob-health-bar`  
Sürüm: `1.1.2`

**MobHealthBar**, Redbeet Interactive tarafından Raft'ın kendi kullanıcı arayüzü için tasarlanmış hissi veren, her mesafede sıfır bulanıklıklı (`Screen-Space Overlay` projeksiyonlu), RPG gecikmeli hasar izli (`damage-chip`) ve kare başına **`0 B` GC tahsisatlı** baş üstü yaratık can barı eklentisidir.

## Öne Çıkan Özellikler

1. **Her Mesafede Jilet Keskinliğinde Görüntü (`0` Bulanıklık):**
   - Dünya uzayı (`World-Space`) kanvasların 10–35 metrede yarattığı titreme ve bulanıklık yerine `1920x1080` referanslı `Screen-Space Overlay` kanvas üzerinde `Camera.WorldToScreenPoint` yansıtması ve yarım-piksel hizalama (`SnapHalfPixel`) kullanır.
   - Envanter, duraklatma menüsü, ara sahne veya vanilla HUD gizleme (`F2`) aktif olduğunda otomatik olarak gizlenir.

2. **%100 Vanilla Raft Görsel Dili × RPG Dokunuşu:**
   - Başlangıçta bir kez üretilen 9-slice prosedürel dokular: koyu ahşap/kömür çerçeve, `1px` sıcak parşömen iç kenarlık, organik dikey ışık vurgulu dolgu barı ve Boss/Alfa yaratıklar (`Anne Ayı`, `Gergedan Köpekbalığı`, `Alfa Sırtlan`) için özel altın çerçeve + elmas/arma madalyonu.
   - **Gecikmeli Hasar İzi (`DamageChipState`):** Hasar anında ana can barı anında düşerken sıcak fildişi/altın ikincil bar `~0.22 sn` tutunup yumuşakça yeni can değerine kayar; isteğe bağlı zarif darbe farkı (`-15`) göstergesi sunar.
   - **Evcil Hayvan Konforu:** Sal üzerindeki tam canlı (`%100 HP`) evcil hayvanlar (`Lama`, `Keçi`, `Tavuk`) varsayılan olarak gizlenir; yalnızca yaralandıklarında veya yakından doğrudan nişan alındığında sakin zeytin/kehribar tonuyla görünür. İsim etiketi (`Name Tag`) verilmiş evcil hayvanların özel adlarını destekler.

3. **Tam Türkçe Yaratık İsimleri & Çapraz Platform Keskin SDF Tipografi:**
   - Windows ve Linux/Proton üzerinde `ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü` karakterlerini kutu (`□`) hatası olmadan keskin SDF `TextMeshProUGUI` ile çizer (`Köpekbalığı`, `Martı`, `Çığlıkçı Kuş`, `Beyaz Çığlıkçı Kuş`, `Balon Balığı`, `Yaban Domuzu`, `Çamur Domuzu`, `Sinsi Sıçan`, `Laboratuvar Sıçanı`, `Ayı`, `Kutup Ayısı`, `Anne Ayı`, `Fener Balığı`, `Gergedan Köpekbalığı`, `Sırtlan`, `Alfa Sırtlan`, `Hizmetçi Robot`, `Buz Böceği`, `Lama`, `Keçi`, `Tavuk`).
   - Yapılandırmadan `Turkish`, `English` veya `GameLocalized` seçilebilir.

4. **Çok Oyunculu (Host & Client) Tam Uyum ve `0 B/frame` Performans:**
   - `Update`/`LateUpdate` içinde **hiçbir zaman** `FindObjectsOfType` veya `GetComponent` çağırmaz; hem `AI_NetworkBehaviour` hem de bağımsız `Seagull` sınıfını doğrudan Harmony yaşam döngüsü kancalarıyla takip eder.
   - `Network_Entity.Damage` kancası ve gerçek zamanlı `Stat_Health` okuma mimarisiyle hem Host hem de Co-op Client oyuncularda anlık can değişimlerini birebir gösterir.
   - Sabit boyutlu önceden ayrılmış widget havuzu, kademeli (round-robin) görüş hattı (`Physics.Linecast`) sönümlemesi, tamsayı demeti değişmedikçe sıfır string üretimi ve üst üste binen barları dikeyde ayrıştıran `ScreenOverlapSolver` içerir.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.mob-health-bar.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleHotkey` (varsayılan `F6`), `HideWhenMenuOpen`
- `[02. Gorunurluk ve Mesafe]`: `MaxVisibleBars` (`12`), `MaxDistance` (`32`), `BossMaxDistance` (`48`), `AggroShowRadius` (`16`), `CombatHoldSeconds` (`8`), `ReticleConeDot` (`0.985`), `AlwaysShowHostilesInRange`, `CheckLineOfSight`
- `[03. Evcil Hayvanlar]`: `HideFullHpDomestic` (`true`), `ShowDomesticOnAim` (`true`), `DomesticAimMaxDistance` (`10`), `ShowCustomPetNames` (`true`)
- `[04. Gorunum ve Tipografi]`: `LanguageMode` (`Turkish`), `HpFormat` (`CurrentAndMax`), `ShowCreatureName`, `HitDeltaMode` (`InlineMinimal`), `ChipHoldSeconds`, `ChipGlideSpeed`, `UiScaleMultiplier` (`1.0`), `NearScale` (`0.96`), `FarScale` (`0.68`), `BarOpacity` (`0.78`)

### `v1.1.1` İyileştirmeleri
- **Kanvas Sınırı Koruması & `OnDestroy` Temizliği:** Tüm bar ve hasar farkı (`HitDeltaGroup`) konumları `_canvasRect.rect` ölçekli ekran kenar boşlukları içinde kırpılarak `4:3`, `16:10` ve ultra geniş (`21:9` / `32:9`) çözünürlüklerde kenardan taşma önlendi; oyun kapanışı dışındaki devre dışı bırakmalarda (`DestroyIfQuitting`) prosedürel dokular güvenle serbest bırakılır.
- **Tek Geçişli SDF Underlay Optimizasyonu (`v1.1.0+`):** Slot başına 3 ekstra gölge `TextMeshProUGUI` bileşeni yerine paylaşımlı SDF `Underlay` shader materyali, daraltılmış bar boyutları (`128×10 px`, Boss `188×13 px`) ve kare içi `ConfigEntry`/kirli-durum önbelleklemesi.
