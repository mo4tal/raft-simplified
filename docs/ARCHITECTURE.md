# Platform Mimarisi (`ARCHITECTURE.md`)

**Raft Simplified (`v3.9.0`)**, **Windows** ve **Linux (Steam Proton / Steam Deck)** üzerinde aynı `BepInEx 5 + HarmonyX` altyapısıyla çalışan, **9 bağımsız modu** tek tıkla kurulabilir evrensel ZIP paketlerine dönüştüren katmanlı bir Raft mod geliştirme ve dağıtım platformudur.

---

## 1. Katmanlı Mimari

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ 1. Keşif & Sağlık Katmanı (scripts/inspect-raft.py, scripts/doctor.py)     │
│    • Saf Python ECMA-335 PE/CLI metadata okuyucu + opsiyonel ilspycmd      │
│    • Windows Registry/VDF + Linux Native/Flatpak/Proton otomatik tespit    │
├────────────────────────────────────────────────────────────────────────────┤
│ 2. 9 Modluk Uygulama Katmanı (mods/<ModAdi>/, Directory.Build.props)       │
│    • TurkishLocalization (v1.2.0)   • CrewStatusHud (v1.3.0)               │
│    • BarrelLootBoost (v3.1.4)       • MobHealthBar (v1.3.0)                │
│    • HarvestEverything (v1.2.0)     • PlayerCompass (v1.1.5)               │
│    • SeaChart (v1.4.0)              • RaftQoL (v1.3.4)                     │
│    • StackSizeBoost (v1.3.6)                                               │
│    • netstandard2.1 hedefi; oyun DLL'leri yerel kurulumdan Private="false" │
├────────────────────────────────────────────────────────────────────────────┤
│ 3. Çekirdek & Sözleşme Test Katmanı (tests/*.Tests/, tests/test_platform.py)│
│    • Unity bağımsız saf C# Core motorları için 9 xUnit projesi             │
│    • İkili hedef, kısayol, kurucu, I2Languages ve paket için Python testi  │
├────────────────────────────────────────────────────────────────────────────┤
│ 4. Evrensel Dağıtım & Kurulum Katmanı (pack-windows.py, KUR-WINDOWS.bat,   │
│                                       install-windows.ps1, install-linux.sh│
│    • Full (BepInEx 5 + 9 Mod) ve ModOnly (9 Mod) evrensel ZIP üretimi      │
│    • Otomatik kayıt yedeği + BepInEx.cfg zırhı + mevcut .cfg koruma        │
└────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Mod İçi Dört Bölmeli Kod Mimarisi

Her mod (`mods/<ModAdi>/`) çalışma zamanı güvenliğini ve birim test edilebilirliği ayırmak için dört alt katmana bölünür:

1. **`Configuration/`**: Tüm olasılıklar, çarpanlar, mesafe eşikleri, görünüm anahtarları ve kısayol tuşları `BepInEx.Configuration.ConfigEntry<T>` ile `BepInEx/config/com.mo4tal.raft.<kebab-ad>.cfg` dosyasına bağlanır; gömülü sabit oyun dengesi sayısı bırakılmaz. Performans-kritik modlar `Cached*` ayar yapılarıyla kare döngüsünde `ConfigEntry.Value` kilidinden kaçınır.
2. **`Core/`**: `UnityEngine.Object` örneği gerektirmeyen **saf C# iş mantığı** (olasılık/ganimet ve `ToastNotificationQueue` / `BarrelUiLayoutMath` motorları, `TurkishTextCasing`, `LegacyTextFontPolicy`, `CrewSyncProtocol`, `CrewVanillaHealthEstimator`, `CrewWidgetMetrics`, `CrewNumericReadoutFormatter`, `HarvestSafetyClassifier`, `HarvestYieldCalculator`, `CompassMath`, `SpeciesProfileCatalog`, `MobHpRulerLayout`, `DamageChipState`, `ScreenOverlapSolver`, `AbsoluteSeaCoordinates`, `IsometricProjectionMath`, `Semi3DDynamicDirector`, `SeaChartAtmosphereMath`, `MapViewportMath`, `FogOfWarGrid`, `WaypointRegistry`, `InventorySortEngine`, `InventoryHeaderLayoutMath`, `SortButtonHierarchyPolicy`, `StackSizeEngine`, ASCII senkron protokolleri). Bu katman `tests/<ModAdi>.Tests/` altındaki `net8.0` xUnit projelerine `<Compile Include="..." />` ile doğrudan bağlanarak oyun kurulu olmayan CI makinelerinde bile milisaniyeler içinde test edilir.
3. **`Runtime/`**: Unity sahne yaşam döngüsü, `ScreenSpaceOverlay` SDF kanvas kontrolcüleri, dinamik `TMP_FontAsset` yönetimi, prosedürel 9-dilimli (`9-slice`) ve ahşap/parşömen SDF dokular, varsayılan Stratejik 2.5D HUD minimap (128 hücreli sal + 24 segmentli seyir izi) ve isteğe bağlı dinamik Yarı-3D izometrik kamera (`Semi3DReliefRenderer` + `Semi3DDynamicDirector`, `320×320` RT, sualtı kesit ve gece/batimetrik ortam ışığı tabanı), çapraz-mod köprüleri (`BarrelStatusUiController.EnqueueExternalToast`, `CompassExternalMarkerApi`, `CrewStatusExternalApi`) ve O(1) önbellekli oyun durumu okuyucuları.
4. **`Patches/`**: Dar kapsamlı, yan etkisiz HarmonyX `Prefix` / `Postfix` / `Finalizer` yamaları. Tüm `ChatManager.HandleChatMessageInput` dinleyicileri `if (string.IsNullOrEmpty(text) || text[0] != '[') return true;` ile `O(1)` hızlı çıkış yapar. Tüm modlar `Plugin.Awake()` içinde `gameObject.hideFlags = HideFlags.HideAndDontSave` uygular ve `OnDestroy()` içinde yalnızca `GameManager.IsQuittingApplication` doğruyken `_harmony?.UnpatchSelf()` ve GPU/doku kaynak temizliği çağırır.

---

## 3. Paylaşılan Çalışma Zamanı Sözleşmeleri (`v3.9.0`)

### 3.1. `0 B/frame` HUD, Paylaşımlı Köprüler ve Önbellekli Tipografi Tasarımı
- **Ekran Uzayı SDF Kanvasları, 3B Perspektif Ölçekleme & Çapraz-Mod Çakışma Önleme:** `CrewStatusHud` (`[DefaultExecutionOrder(-20)]`, `sortingOrder = -9`) ve `MobHealthBar` (`[DefaultExecutionOrder(-10)]`, `sortingOrder = -10`) gerçek 3B iğne-deliği hiperbolik perspektif (`Perspective3D`) + canlı dikey `cam.fieldOfView` telafisi ve 3 kademeli uzaklık LOD'u kullanır. `CrewStatusHud`, tek kaynaklı `CrewWidgetMetrics.ComputeScaledScreenBox` kutularını `CrewStatusExternalApi.TryGetActiveScreenBox` üzerinden `0 B/frame` yayınlar; hemen ardından çalışan `MobHealthBar` bu sabit engelleri `ScreenOverlapSolver.ResolveWithObstacles` ile ayrıştırır. Her iki sağlık HUD'u da `28 px` güvenli tek-satır kutu (`extraPadding = false`, `TextAlignmentOptions.Bottom`, `ShaderUtilities.UpdateShaderRatios`, `EnsureFontReady`) ile barın tam üstünde ortalanmış, kırpılmayan isim çizer. `BarrelLootBoost` (`14`), `HarvestEverything` (`14`), `PlayerCompass` (`15`) ve `SeaChart` (`22`) `1920×1080` `ScreenSpaceOverlay` kullanır; etkileşim gerektirmeyen kanvaslarda `GraphicRaycaster` yoktur.
- **Modal Harita & Altyazı Çakışmasızlığı (`IsMapModalOpen` & `Dialogue_UI.IsShowingDialogue`):** `BarrelStatusUiController`, `HarvestHudController` ve `PlayerInventorySorterRuntime` (`RaftQoL` Sırala butonu) `SeaChartHudAndModalController.IsMapModalOpen` (önbellekli `Delegate.CreateDelegate`, `0 B/frame`) veya `Dialogue_UI.IsShowingDialogue` (hikâye seslendirme altyazıları) etkinken örtüşmeyi önlemek için otomatik gizlenir ve Toast süreleri duraklatılır.
- **Paylaşılan Sağ Üst Toast Köprüsü (`BarrelLootBoost` ↔ `RaftQoL` / `SeaChart`):** Otomatik Konvoy kayıtları, ustalık seviyeleri, evre/tarif açılışları, Tier 1–3 ganimet ve köpekbalığı saldırı uyarıları sohbet kutusunu taşırıp yarıda kesmek yerine `BarrelStatusUiController.EnqueueExternalToast` üzerinden sağ üstteki 3 yuvalı ahşap/parşömen bildirim yığınında net okunur biçimde gösterilir.
- **Paylaşılan Harita Pin & Acil Durum Köprüleri (`SeaChart` ↔ `PlayerCompass` ↔ `CrewStatusHud`):** `CompassExternalMarkerApi`, `SeaChart` özel pinlerini `PlayerCompass` şeridine sıfır bellek tahsisiyle taşır ve `WorldShiftManager.ResetToCenter` kaymalarını ortak telafi eder. `CrewStatusExternalApi.TryGetPlayerSummary`, baygın (`isDowned`) ve kritik (`isCritical`) co-op arkadaşlarını hem `SeaChart` hem `PlayerCompass` üzerinde öne çıkarır.
- **Paylaşılan Türkçe SDF Font Yedeği & Deterministik Yükleme Sırası:** Diğer **8 mod** `TurkishLocalization` için `SoftDependency` tanımlar; böylece `TurkishLocalization` her zaman ilk yüklenerek `NotoSemiCondensedRussianRegular` gömülü font verisinden `RaftTurkishFallback_DynamicSDF` (`GlyphRenderMode.SDFAA`, `çğıİöşüÇĞÖŞÜ` + `ÂâÎîÛû` ön ısıtmalı) oluşturup `TMP_Settings.fallbackFontAssets` listesine bağlar. Tüm görsel modlar bu SDF varlığını sıfır ek doku maliyetiyle paylaşır; `TurkishLocalization` kurulu değilse gömülü Raft `Noto` font verisinden kendi dinamik SDF yedeğini üretir (`Arial.ttf` veya OS dinamik fontu üzerinde hiçbir zaman `CreateFontAsset` çağrılmaz). Tek geçişli SDF `Underlay` materyaliyle ek gölge `TMP` nesnesi üretilmez.
- **Sıfır Tahsisli Sıcak Yol (`Update` / `LateUpdate`):** Hiçbir mod kare döngüsünde `FindObjectsOfType`, `GetComponent`, LINQ veya değişmeyen değerler için `string.Format` çalıştırmaz; sabit widget havuzları, önbellekli ayar yapıları, `TurkishLocalization` (`ReferenceEquals` I2 dil önbelleği + 0 B casing + `O(1)` `SwappedLegacyTextsById` / sınırlı `PreservedCounterTextIds`), `CrewStatusHud` `Delegate.CreateDelegate` modal köprüsü ve önceden üretilmiş metin tabloları (`CompassStringTable`, `HarvestHudTextTable`, kirli-demet karşılaştırması) kullanılır.

### 3.2. Çakışmasız Kısayol ve Ekran Yerleşimi
- **Kısayollar:** `Insert` (`TurkishLocalization`), `F6` (`MobHealthBar`), `F7` (`PlayerCompass`), `F8` (`BarrelLootBoost`), `F9` (`HarvestEverything`), `F10` (`SeaChart` minimap menzil döngüsü), `F11` (`CrewStatusHud` ekip durum barları), `M` (`SeaChart` etkileşimli Deniz Haritası). Tüm tuşlar `!ChatTextFieldController.IsChatWindowSelected && !KeybindInterface.AssigningKey` koruması altındadır ve `F2` (`CanvasHelper.UIState`) HUD gizleme durumuna uyar.
- **1920×1080 HUD Bölgeleri:** Sol-üst `SeaChart` varsayılan Stratejik / isteğe bağlı Dinamik Yarı-3D minimap (`F10`), üst-orta dar-ekran korumalı `PlayerCompass`, sağ-üst (`≥1484 px`) `BarrelLootBoost` kapsülü + `ToastNotificationQueue` yığını ve `Tab` envanter kartı, nişangâh altı `HarvestEverything` hapı, yaratık hedefleri üzerinde `-10` katmanında `MobHealthBar`, co-op oyuncular üzerinde `-9` katmanında `CrewStatusHud`, oyuncu envanter çerçevesi üstünde `SortButtonHierarchyPolicy` korumalı `RaftQoL` **Sırala** butonu ve `M` tam ekran `SeaChart` Deniz Haritası (üst çubuk + yan panel minimap kip seçicisiyle) — hiçbir bileşen birbiriyle örtüşmez.

---

## 4. Referans, Derleme ve Evrensel Paketleme Akışı

1. **Oyun DLL'leri Repoya Kopyalanmaz:** `Directory.Build.props`, `RAFT_DIR` ortam değişkeninden veya standart Windows/Linux Steam kütüphanelerinden `Raft_Data/Managed/*.dll` dosyalarını `Private="false"` olarak okur.
2. **XDG Dostu Araç Zinciri (Linux):** `scripts/setup-toolchain.sh --xdg` `.NET SDK`, NuGet ve `ilspycmd` araçlarını `~/.local/share/` ve `~/.cache/` altında tutar.
3. **Yaşam Döngüsü Zırhı (`BepInEx.cfg`):** `deploy-local.py`, `pack-windows.py`, `install-windows.ps1` ve `install-linux.sh` araçlarının tamamı `BepInEx/config/BepInEx.cfg` içinde `[Chainloader] HideManagerGameObject = true` ayarını mevcut kullanıcı ayarlarını ve satır sonlarını (`CRLF`/`LF`) bozmadan garanti eder.
4. **Evrensel Release Paketleme (`make pack-release VERSION=3.9.0`):**
   - `scripts/pack-windows.py` yalnızca `mods/<Mod>/bin/Release/<Mod>.dll` çıktılarını toplar (ara `obj/`, `.pdb` veya bağımlılık DLL'leri pakete girmez).
   - Hem `RaftSimplified-v3.9.0-Full.zip` (BepInEx 5 `win_x64` + 9 Mod DLL) hem de `RaftSimplified-v3.9.0-ModOnly.zip` (yalnızca 9 Mod DLL) içine `KUR-WINDOWS.bat`, `KALDIR-WINDOWS.bat`, UTF-8 BOM + CRLF biçimli `install-windows.ps1`, `0755` izinli `install-linux.sh`, `KURULUM-WINDOWS.txt`, `KURULUM-LINUX.txt` ve her dosyanın kriptografik özetini içeren `SHA256SUMS.txt` eklenir.
