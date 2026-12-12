# 🗺️ `SeaChart` (`v1.4.0`) — Stratejik & Dinamik Yarı-3D Mini Harita + Üretilebilir Deniz Haritası

Plugin GUID: `com.mo4tal.raft.sea-chart`  
Sürüm: `1.4.0`  
Hedef: Raft (`netstandard2.1`, BepInEx 5 + HarmonyX + TextMeshPro SDF)

**SeaChart**, Raft'ın oynanış ilerlemesine ve denizci parşömen estetiğine %100 entegre, Araştırma Masası'ndan öğrenilip üretilebilen çift katmanlı bir seyir sistemidir.

## 0. Varsayılan Stratejik Minimap, `[M]` Ekranı Kip Seçicisi & Dinamik Yarı-3D Otopilot (`v1.4.0`)
- **Varsayılan `Stratejik` HUD Minimap (`MinimapDisplayMode.Strategic`):** Küçük HUD minimap artık yeni ve mevcut kurulumlarda varsayılan olarak `0 B/frame` ve `0 Camera.Render()` maliyetiyle çalışan, 128 hücreli boşluksuz 2.5D sal güverte silueti ve 24 segmentli havuzlu seyir izi sunan **Stratejik** kipte açılır.
- **`[M]` Tam Ekran Deniz Haritasından Anında Geçiş:** Üst çubuktaki `Minimap: Stratejik / Yarı-3D` düğmesi ve sağ paneldeki `Mini Harita: [Stratejik] [Yarı-3D]` iki parçalı seçicisi tam senkronize çalışır ve tercihi anında `MinimapDisplayMode` yapılandırmasına kaydeder.
- **Eller Serbest Dinamik Yarı-3D Otopilot (`Semi3DDynamicDirector`):** `Yarı-3D` seçildiğinde kamera, oyuncunun yatay/dikey bakış açısına, sal/hareket rotasına, su derinliği ve rakıma göre 6 farklı bağlama (`3D Güverte`, `3D Seyir`, `3D Yüzüş`, `Dalış -Xm`, `3D Ada`, `Rakım +Xm`) kare hızından bağımsız üstel EMA ile akıcı biçimde uyum sağlar; ileri bakış odak kaydırması (%65-70 ön görüş), ±4.5° ufuk yatışı, `320×320` net RT, 1:1 piksel kilitli işaretçiler, su altı yüzey kesimi (`waterOpacityOverride`), derinlik yakın-kesim (`dynamicNearClip`) ve gece/su altı ortam aydınlatma desteği sunar.

## 1. İlerleme, Üretim & Kurşun Geçirmez Co-op Kalıcılığı (`v1.3.0`)
1. **Araştırma Masası:** `2× Yosun Yapışkanı (VineGoo)`, `1× Bakır Külçe (CopperIngot)`, `2× Tüy (Feather)` ve `4× Halat (Rope)` araştırıldığında **`Deniz Haritası`** tarifi açılır.
2. **Üretim Menüsü (`Tab` → Seyir):** Tarifi ürettiğinizde çantada ekstra slot kaplamadan harita kalıcı olarak açılır ve sağ üst bildirim kartıyla duyurulur. (`ShareCraftWithCrew = true` ile co-op ekibi de ortak erişim kazanır; Yaratıcı modda otomatik açıktır.)
3. **`WorldGuid` Yetkili Kalıcılık & Çift Yönlü El Sıkışma (`REQ`/`STATE`):** Harita, keşif sisi ve pin verileri vanilla `.rgd` dosyasına dokunmadan `RaftSimplified/SeaChart/world_<guidN>.chart` altında atomik (`.tmp` + `.bak`) olarak saklanır. Eski `v1.2.1` kayıtları çakışan `WorldGuid` korumasıyla güvenle göç ettirilir; geçici anahtardan yetkili anahtara geçişte bellek içi ilerleme asla sıfırlanmaz. İstemciler bağlandığında sınırlı yeniden denemeli `[RSM|1|REQ]` el sıkışmasıyla Host ile çift yönlü kilit açma + tüm pin + dünya kökeni eşitlemesi yapar.

## 2. Gerçek & %100 Senkronize Hareket Hızı + Deniz Telemetrisi (`v1.3.0`)
- **`SeaChartTelemetryKinematics` (`0 B/frame`):** `WorldShift`'e duyarsız gerçek mutlak yer değiştirme hızını (`dAbsX/dt, dAbsZ/dt`, EMA `τ = 0.28s`, `< 0.08 m/s` ölü bölge) fizik hızıyla kaynaştırır; çapa inikken kesin `0.0 m/s` verir ve adaya takılma kaynaklı hayalet çarpışma hızını bastırır.
- **Host → İstemci `[RSM|1|TELEM]` Senkronu:** Çok oyunculuda Host yetkili hız (`speedTenths`), çapa durumu, sürüklenme yönü ve oyun içi saati değişim kısıtlamalı (`0.50s` / `2.5s` kalp atışı; tek oyunculuda `0` paket) yayınlar; yedek olarak `sqrt(networkVelocity)` + `networkPosition` füzyonu kullanılır.
- HUD Minimap alt telemetri hapı, sal sürüklenme oku ve `[M]` tam ekran istatistik paneli bu tek birleşik telemetri kaynağından beslenir.

## 3. Gerçek 3D Yükseklik, 3D Su Yüzeyi, Genişletilmiş 3D Model/LOD & Performans Optimizasyonu (`v1.3.0`)
- **Gerçek 3D Yükseklik Projeksiyonu & Paralaks Kilidi:** İzometrik projeksiyon `deltaY * cosPitch` katkısıyla çok katlı sal/ada yüksekliklerini doğru yansıtır; kayan deniz ızgarası yükseklik paralaks düzeltmesiyle deniz düzlemine kilitli kalır; Yarı-3D modalda pin tıklamaları fiziksel/deniz düzlemi ışın izlemeyle (`TryRaycastViewportToWorld`) paralakssız çalışır.
- **3D Deniz Seviyesi Su Yüzeyi & Genişletilmiş Katman/LOD:** Prosedürel `128×128` dalgalı/kostik su yüzeyi yalnızca `Camera.Render()` sırasında aktifleşir (oyuncu kamerası asla görmez); ağaç, enkaz, etkileşimli nesne, canlı ve uzak ada LOD'ları (`lodBias` dinamik yükseltme, `shadowDistance = 0`, `pixelLightCount = 0`) yüksek netlikle çizilir.
- **Uyarlanabilir Boşta Render Hızı:** Oyuncu/kamera sabitken render hızı otomatik olarak `≤ 6 Hz` düzeyine inerek boşta GPU yükünü ~%60 azaltır; hareket/dönüşte anında tam `RenderRefreshHz` hızına çıkar.
- **Bitişik Çok Katlı Sal Izgarası (`Tier 0..4` + İstasyonlar):** Rastgele stride atlaması yerine sıfır tahsisli uzamsal ızgara gruplamasıyla 5 kat yüksekliği ve dümen/motor/çapa/alıcı/yelken istasyonları korunur.
- **Canlı Katman Anahtarları (`[M]` Sağ Panel):** `Yarı-3D`, `Su`, `Detay`, `Izgara`, `Akıntı`, `Bilgi` katmanları doğrudan harita içinden tek tıkla açılıp kapatılabilir (`Yarı-3D` kapalıyken `Camera.Render()` tamamen atlanıp hafif 2.5D güverte/deniz minimapine geçilir).
- **Co-op Acil Durum Köprüsü (`CrewStatusHud` + Vanilla Yedek):** Bayat/senkronlanmamış `0 HP` yanlış alarmı giderilmiştir; yalnızca gerçekten baygın veya kritik sağlığa düşen ekip arkadaşları nabız yapan `⚠` uyarısıyla gösterilir.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.sea-chart.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleMapKey` (`M`), `MinimapCycleKey` (`F10`)
- `[02. Ilerleme ve Uretim]`: `RequireResearchAndCraft` (`true`), `ShareCraftWithCrew` (`true`)
- `[03. Minimap Gorunumu]`: `MinimapAnchor` (`TopLeft`), `MinimapDisplayMode` (`Strategic` / `Semi3D`), `MinimapSize` (`196`), `MinimapOpacity` (`0.90`), `Semi3DPitchDegrees` (`52`), `RenderRefreshHz` (`15`), `RotateWithHeading` (`true`)
- `[04. Pin ve Isaretler]`: `MaxPins` (`12`)
- `[05. Gorunum Katmanlari]`: `EnableSemi3DRelief` (`true`), `EnableWaterRender` (`true`), `EnableDetailModels` (`true`), `EnableOceanGridAndFov` (`true`), `EnableWindAndDriftArrows` (`true`), `EnableTelemetryPill` (`true`)
