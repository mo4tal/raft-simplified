# 🧭 `PlayerCompass` (`v1.1.5`) — Vanilla Uyumlu SDF HUD Pusulası & Dinamik Hedef İşaretleyicileri

Plugin GUID: `com.mo4tal.raft.player-compass`  
Sürüm: `1.1.5`  
Hedef: Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

**PlayerCompass**, ekranın üst-ortasına Raft'ın sıcak ahşap/fildişi görsel diliyle %100 uyumlu, her çözünürlükte (`800p` Steam Deck, `1080p`, `1440p`, `4K`) jilet netliğinde SDF `TextMeshProUGUI` tipografisiyle çizilen ve kare başına **sıfır bellek tahsisi (`0 B/frame`)** yapan modern bir pusula şeridi ekler.

## Özellikler

1. **Keskin SDF Tipografi & Vanilla Raft Renk Uyumu:**
   - Raft'ın küçük puntolarda bulanıklaşan ALL-CAPS başlık fontu ve harf gövdelerini bozan `Outline` efekti **kullanılmaz**.
   - Windows ve Linux/Proton üzerinde Türkçe karakterleri (`ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü`) eksiksiz destekleyen dinamik SDF `TextMeshProUGUI` fontu ve tek geçişli ince SDF alt gölgesi (`Underlay`) kullanılır.
   - Parlak öğle güneşi ve gökyüzü önünde bile zahmetsiz okunabilirlik sağlayan isteğe bağlı ultra-hafif sıcak koyu ahşap vinyet şerit ve merkez `▼` kerteriz oku içerir.

2. **Panoramik Kayar Pusula Şeridi (`15°` + `5°` Kadran & Yumuşak Kenar Sönümlemesi):**
   - Üst merkezde tam sayı anlık bakış açısı (`0`..`359`, örn. `170`).
   - Türkçe ana ve ara yönler varsayılan olarak aktiftir (`K, KD, D, GD, G, GB, B, KB` — Kuzey `K` anında yön bulmak için sıcak kehribar-altın tonuyla vurgulanır; ayarlardan `N, NE, E, SE, S, SW, W, NW` seçilebilir).
   - Şeridin sol ve sağ uçlarına yaklaşan çizgi ve etiketler Hermite smoothstep pencere eğrisiyle yumuşakça sönümlenir.

3. **Şerit Altı Dinamik Hedef İşaretleyicileri:**
   - **Co-op Takım Arkadaşları & Acil Durum Köprüsü (`v1.1.4`):** Çok oyunculu oturumdaki her oyuncunun adını ve anlık mesafesini (`Ahmet` / `24m`, `Tromb` / `101m`) gerçek zamanlı gösterir. `CrewStatusHud` (`CrewStatusExternalApi.TryGetPlayerSummary`, `Delegate.CreateDelegate` önbellekli) veya vanilla baygınlık yedeği (`PlayerScript.IsDead`, hayattaki uzak oyuncunun bayat `<= 0` HP değeri asla sahte baygın/kritik uyarısı vermez) üzerinden baygın (`isDowned`) ya da kritik (`isCritical`) arkadaşları nabız yapan kırmızı-kehribar renk, uyarı üçgeni ve `⚠` etiketiyle pusulada öne çıkarır (`isDowned` oyuncular arka yönde kalsa bile pusula kenarına sabitlenir).
   - **Akıllı `Sal` İşaretleyicisi (`ShowRaftMarker = true`):** Salın üzerindeyken ekranı kirletmemek için tamamen gizlenir; adaya çıktığınızda veya dalış yaptığınızda (`>= 20m`, çift eşikli histerezis ile `16m` altında kapanır) otomatik belirerek salınızın yönünü ve mesafesini gösterir.
   - **Aktif Alıcı (`Reciever`) Radar Hedefi:** Salınızda bataryası açık ve anten sinyali tam bir `Reciever` çalışıyorsa kilitlenen hikâye noktasını (`Radyo Kulesi`, `Vasagatan`, `Balboa Adası`, `Karavan Kasabası`, `Tangaroa`, `Varuna Noktası`, `Temperance`, `Utopia`) veya en yakın radar sinyalini gösterir.
   - **Kişisel Hızlı İşaret (`QuickPingKey`):** İsteğe bağlı tuş atamasıyla baktığınız noktaya `WorldShiftManager` kaydırma korumalı kişisel hedef işareti bırakabilirsiniz.
   - **Çakışma Önleyici Pusula, Üretim Menüsü Bastırma & Etiket Çözücü:** Aynı kerterizde üst üste gelen hedeflerin isimlerini yatayda nazikçe ayırıp dikeyde kademelendirir; `SeaChart` modal haritası veya `Tab` içinde aktif `CraftingMenu` açıkken otomatik gizlenir ve `ResolveSafeCompassLayout` ile yan HUD sınırlarını korur (`v1.1.3`).

4. **Aşırı Performans (`0 B/frame` GC Tahsisi):**
   - `"0"`..`"359"` derece ve `"0m"`..`"999m"` / `"1.0km"`..`"9.9km"` mesafe metinleri başlangıçta önbelleğe alınır.
   - `72` kadran yuvası ve `24` hedef yuvası sabit havuzda tutulur; `LateUpdate` içinde hiçbir string birleştirme, LINQ veya yığın tahsisi yapılmaz.
- **Harita Pin Entegrasyonu (`CompassExternalMarkerApi`):** `SeaChart` parşömen haritasında yerleştirilen özel pinler (bayrak, çapa, tehlike, yıldız vb.) kendi renk ve mesafeleriyle otomatik olarak pusula şeridinde görünür.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.player-compass.cfg`)
- `[General]`: `Enabled`, `ToggleCompassKey` (`F7`), `UseTurkishDirections` (`true`), `HideWhenMenuOpen` (`false`)
- `[Appearance]`: `CompassScale` (`1.0`), `CompassWidth` (`740`), `TopOffset` (`14`), `VisibleAngleSpan` (`195`), `CompassOpacity` (`0.96`), `ShowBackdropStrip` (`true`), `ShowMinorFiveDegreeTicks` (`true`)
- `[Waypoints]`: `ShowPlayerMarkers` (`true`), `ShowRaftMarker` (`true`), `RaftShowDistanceMeters` (`20`), `ShowReceiverMarker` (`true`), `ShowExternalChartPins` (`true`), `ClampOffscreenWaypoints` (`false`), `QuickPingKey` (`None`), `QuickPingMaxDistance` (`1500`)
