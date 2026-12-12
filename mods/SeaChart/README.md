# 🗺️ `SeaChart` (`v1.2.1`) — Yarı-3D Dinamik HUD Minimap & Üretilebilir Denizci Parşömen Haritası

Plugin GUID: `com.mo4tal.raft.sea-chart`  
Sürüm: `1.2.1`  
Hedef: Raft (`netstandard2.1`, BepInEx 5 + HarmonyX + TextMeshPro SDF)

**SeaChart**, Raft'ın oynanış ilerlemesine ve denizci parşömen estetiğine %100 entegre, Araştırma Masası'ndan öğrenilip üretilebilen çift katmanlı bir navigasyon sistemidir.

## 1. İlerleme & Üretim Akışı (Erken Sal Sonrası Doğal Kazanım)
1. **Araştırma Masası:** `2× Yosun Yapışkanı (VineGoo)`, `1× Bakır Külçe (CopperIngot)`, `2× Tüy (Feather)` ve `4× Halat (Rope)` araştırıldığında **`Denizci Parşömen Haritası`** tarifi açılır.
2. **Üretim Menüsü (`Tab` → Navigasyon):** Tarifi ürettiğinizde çantada ekstra slot kaplamadan harita kalıcı olarak açılır ve sağ üst bildirim kartıyla duyurulur. (`ShareCraftWithCrew = true` ile co-op ekibi de ortak erişim kazanır; Yaratıcı modda otomatik açıktır.)
3. **Sıfır `.rgd` Mutasyonu:** Harita, keşif sisi ve pin verileri vanilla kayıt dosyasına dokunmadan `RaftSimplified/SeaChart/<dunya>.chart` altında atomik (`.tmp` + `.bak`) olarak saklanır.

## 2. Entegre Yarı-3D Dinamik HUD Minimap (`F10`)
- Sol üst köşede vanilla Raft ahşap/parşömen tasarım diliyle uyumlu (`#3E2816` / `#593B21` / `#C4AA72`, `15°`/`45°` çentikli) `256×256` SDF dairesel çerçeve ve iç derinlik gölgesi içinde canlı **`52°` yarı-3D izometrik kabartma** görünümü sunar.
- **Dinamik Deniz & Günün Saati Atmosferi (`0 B/frame`):** `AzureSkyController` üzerinden şafak/gündüz/günbatımı/gece deniz tonlarını yumuşakça uygular; düşük opaklıklı `ScrollingNauticalGridSprite` katmanı `uvRect` kaydırmasıyla oyuncunun dünya hareketiyle akan canlı okyanus hissi verir.
- **Bakış Konisi, Sal Sürüklenme Vektörü & Aktif Radar Sinyalleri:** Merkez okun önünde yarı-saydam görüş açısı yelpazesi, sal hareket halindeyken rüzgâr okundan ayrışan sıcak kehribar/altın `Raft.Velocity` rota oku ve `Reciever.AllRecievers` üzerindeki enerjili/sinyalli radar noktaları (`1.0s` önbellekli) kenar-kıstırmalı ikonlarla gösterilir.
- **Co-op Acil Durum Köprüsü (`CrewStatusHud` + Vanilla Yedek):** `Delegate.CreateDelegate` ile `CrewStatusExternalApi.TryGetPlayerSummary` bağlanır; baygın veya kritik sağlığa düşen co-op arkadaşları minimap ve tam ekran haritada nabız yapan kırmızı-kehribar renk ve `⚠` etiketiyle öne çıkarılır.
- **Zenginleştirilmiş Alt Telemetri & Yüksek FPS:** Yarı-3D kamera `enabled = false` disipliniyle `15 Hz` aralıkla manuel `Render()` tetikler; alt telemetri hapı saat + çapa/hız + en yakın aktif alıcı mesafesini yalnızca değer değiştiğinde (`0 B/frame`) günceller. `F10` tuşuyla menzil (`90m → 200m → 420m → Gizli`) değiştirilebilir.

## 3. Tam Ekran Etkileşimli Parşömen Harita (`M` / `Esc`) & Pusula Pinleri
- **Stratejik Parşömen Modu & Vanilla Ahşap Panel Yenilemesi (`v1.2.1`):** %100 opak kartografik deniz zemini, koyu siyah yerine **vanilla dalga odunu (`#543B22` kuyu, terakota kapat/sil butonları)**, `ColorSwatchSprite` renk seçici düzeltmesi, `PlayerCompass` stili `11pt` telemetri vinyeti ve `0 B/frame` pin etiketi önbelleği (`GetOrFormatPinMarkerText`) ile gelir.
- **Co-op Pin İzolasyonu & 3+ Oyuncu Rölesi (`SteamID` Salt):** Her oyuncu `SteamID` tabanlı pin ID ad alanı (`SetIdNamespaceSeed`) kullanır; Host `RPCExclude` rölesi ve istemci `WorldOriginX/Z` senkronuyla çakışma ve kayma yaşanmaz.
- **Yarı-3D Canlı Yakın Plan:** Tek tıkla canlı yarı-3D kamera görünümüne geçip sürükleyerek `360°` döndürme ve `35°..88°` eğim ayarı yapabilirsiniz (`nearClipPlane = 1.0f`, `farClipPlane = 1400f`, dikdörtgen pencereyle 1:1 en/boy eşlemesi).
- **Kalıcı Pinler & `PlayerCompass` Senkronizasyonu:** Haritaya sol tıkla isimli, 6 renkli ve 6 ikonlu pin bırakabilir (`Maks 12`), sağ tıkla veya sağ panelden silebilir, her pin için üst HUD pusula (`PlayerCompass`) yönlendirmesini açıp kapatabilirsiniz.
- **Kayan Dünya (`WorldShiftManager`) Koruması:** Raft dünya merkezini sıfırladığında (`ResetToCenter`) `double` mutlak koordinat sistemi ve `0.18 sn` koruma penceresi sayesinde pinler, seyir rotası ve keşif sisi sıfır kayma ile sabit kalır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.sea-chart.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleMapKey` (`M`), `MinimapCycleKey` (`F10`)
- `[02. Ilerleme ve Uretim]`: `RequireResearchAndCraft` (`true`), `ShareCraftWithCrew` (`true`)
- `[03. Minimap Gorunumu]`: `MinimapAnchor` (`TopLeft`), `MinimapSize` (`196`), `MinimapOpacity` (`0.90`), `Semi3DPitchDegrees` (`52`), `RenderRefreshHz` (`15`), `RotateWithHeading` (`true`)
- `[04. Pin ve Isaretler]`: `MaxPins` (`12`)
