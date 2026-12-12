# 🗺️ `SeaChart` (`v1.1.0`) — Yarı-3D HUD Minimap & Üretilebilir Denizci Parşömen Haritası

Plugin GUID: `com.mo4tal.raft.sea-chart`  
Sürüm: `1.1.0`  
Hedef: Raft (`netstandard2.1`, BepInEx 5 + HarmonyX + TextMeshPro SDF)

**SeaChart**, Raft'ın oynanış ilerlemesine ve denizci parşömen estetiğine %100 entegre, Araştırma Masası'ndan öğrenilip üretilebilen çift katmanlı bir navigasyon sistemidir.

## 1. İlerleme & Üretim Akışı (Erken Sal Sonrası Doğal Kazanım)
1. **Araştırma Masası:** `2× Asma Yapışkanı (VineGoo)`, `1× Bakır Külçe (CopperIngot)`, `2× Tüy (Feather)` ve `4× İp (Rope)` araştırıldığında **`Denizci Parşömen Haritası`** tarifi açılır.
2. **Üretim Menüsü (`Tab` → Navigasyon):** Tarifi ürettiğinizde çantada ekstra slot kaplamadan harita kalıcı olarak açılır ve sağ üst bildirim kartıyla duyurulur. (`ShareCraftWithCrew = true` ile co-op ekibi de ortak erişim kazanır; Yaratıcı modda otomatik açıktır.)
3. **Sıfır `.rgd` Mutasyonu:** Harita, keşif sisi ve pin verileri vanilla kayıt dosyasına dokunmadan `RaftSimplified/SeaChart/<dunya>.chart` altında atomik (`.tmp` + `.bak`) olarak saklanır.

## 2. Entegre Yarı-3D HUD Minimap (`F10`)
- Sol üst köşede pirinç perçinli dairesel çerçeve içinde canlı **`52°` yarı-3D izometrik kabartma** görünümü sunar.
- **Ultra Yüksek FPS Optimizasyonu:** Yarı-3D kamera `enabled = false` olarak tutulur, yalnızca `15 Hz` aralıkla manuel `Render()` tetiklenir ve gölge hesaplamasını (`shadowDistance = 0`) ile su/UI katmanlarını dışlar.
- Dönen `K / D / G / B` kerteriz halkası, rüzgâr yönü oku, çapa/seyir hızı telemetrisi (`m/s`), co-op arkadaşlar ve kenara sabitlenen pinler içerir. `F10` tuşuyla menzil (`90m → 200m → 420m → Gizli`) değiştirilebilir.

## 3. Tam Ekran Etkileşimli Parşömen Harita (`M` / `Esc`) & Pusula Pinleri
- **Stratejik Parşömen Modu:** %100 opak kartografik deniz zemini üzerinde pürüzsüz keşif sisi (`ulong[]` bit-paketlenmiş `128×128` ızgara), sürekli mürekkep çizgisiyle `256` noktalı sal seyir rotası, `BlockCreator` olaylarıyla güncellenen 2.5D sal kat planı ve aktif `Reciever` radar sinyallerini gösterir.
- **Yarı-3D Canlı Yakın Plan:** Tek tıkla canlı yarı-3D kamera görünümüne geçip sürükleyerek `360°` döndürme ve `35°..88°` eğim ayarı yapabilirsiniz (`nearClipPlane = 1.0f`, `farClipPlane = 1400f`, dikdörtgen pencereyle 1:1 en/boy eşlemesi).
- **Kalıcı Pinler & `PlayerCompass` Senkronizasyonu:** Haritaya sol tıkla isimli, 6 renkli ve 6 ikonlu pin bırakabilir (`Maks 12`), sağ tıkla veya sağ panelden silebilir, her pin için üst HUD pusula (`PlayerCompass`) yönlendirmesini açıp kapatabilirsiniz.
- **Kayan Dünya (`WorldShiftManager`) Koruması:** Raft dünya merkezini sıfırladığında (`ResetToCenter`) `double` mutlak koordinat sistemi ve `0.18 sn` koruma penceresi sayesinde pinler, seyir rotası ve keşif sisi sıfır kayma ile sabit kalır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.sea-chart.cfg`)
- `[01. Genel]`: `Enabled`, `ToggleMapKey` (`M`), `MinimapCycleKey` (`F10`)
- `[02. Ilerleme ve Uretim]`: `RequireResearchAndCraft` (`true`), `ShareCraftWithCrew` (`true`)
- `[03. Minimap Gorunumu]`: `MinimapAnchor` (`TopLeft`), `MinimapSize` (`196`), `MinimapOpacity` (`0.90`), `Semi3DPitchDegrees` (`52`), `RenderRefreshHz` (`15`), `RotateWithHeading` (`true`)
- `[04. Pin ve Isaretler]`: `MaxPins` (`12`)
