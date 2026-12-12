# Platform Mimarisi (`ARCHITECTURE.md`)

**Raft Simplified (`v3.0.1`)**, **Windows** ve **Linux (Steam Proton / Steam Deck)** üzerinde aynı `BepInEx 5 + HarmonyX` altyapısıyla çalışan, 7 bağımsız modu tek tıkla kurulabilir evrensel ZIP paketlerine dönüştüren katmanlı bir Raft mod geliştirme ve dağıtım platformudur.

---

## 1. Katmanlı Mimari

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ 1. Keşif & Sağlık Katmanı (scripts/inspect-raft.py, scripts/doctor.py)     │
│    • Saf Python ECMA-335 PE/CLI metadata okuyucu + opsiyonel ilspycmd      │
│    • Windows Registry/VDF + Linux Native/Flatpak/Proton otomatik tespit    │
├────────────────────────────────────────────────────────────────────────────┤
│ 2. 7 Modluk Uygulama Katmanı (mods/<ModAdi>/, Directory.Build.props)       │
│    • TurkishLocalization (v1.0.1)   • BarrelLootBoost (v3.0.1)             │
│    • MobHealthBar (v1.0.1)          • HarvestEverything (v1.0.1)           │
│    • PlayerCompass (v1.0.1)         • RaftQoL (v1.1.1)                     │
│    • StackSizeBoost (v1.3.1)                                               │
│    • netstandard2.1 hedefi; oyun DLL'leri yerel kurulumdan Private="false" │
├────────────────────────────────────────────────────────────────────────────┤
│ 3. Çekirdek & Sözleşme Test Katmanı (tests/*.Tests/, tests/test_platform.py)│
│    • Unity bağımsız saf C# Core motorları için 7 xUnit projesi (365 test)  │
│    • İkili hedef, kısayol, kurucu ve paket bütünlüğü için 40 Python testi  │
├────────────────────────────────────────────────────────────────────────────┤
│ 4. Evrensel Dağıtım & Kurulum Katmanı (pack-windows.py, KUR-WINDOWS.bat,   │
│                                       install-windows.ps1, install-linux.sh│
│    • Full (BepInEx 5 + 7 Mod) ve ModOnly (7 Mod) evrensel ZIP üretimi      │
│    • Otomatik kayıt yedeği + BepInEx.cfg zırhı + mevcut .cfg koruma        │
└────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Mod İçi Dört Bölmeli Kod Mimarisi

Her mod (`mods/<ModAdi>/`) çalışma zamanı güvenliğini ve birim test edilebilirliği ayırmak için dört alt katmana bölünür:

1. **`Configuration/`**: Tüm olasılıklar, çarpanlar, mesafe eşikleri, görünüm anahtarları ve kısayol tuşları `BepInEx.Configuration.ConfigEntry<T>` ile `BepInEx/config/com.mo4tal.raft.<kebab-ad>.cfg` dosyasına bağlanır; gömülü sabit oyun dengesi sayısı bırakılmaz.
2. **`Core/`**: `UnityEngine.Object` örneği gerektirmeyen **saf C# iş mantığı** (olasılık/ganimet motorları, `TurkishTextCasing`, `HarvestSafetyClassifier`, `CompassMath`, `DamageChipState`, `ScreenOverlapSolver`, `InventorySortEngine`, `StackSizeEngine`, ASCII senkron protokolleri). Bu katman `tests/<ModAdi>.Tests/` altındaki `net8.0` xUnit projelerine `<Compile Include="..." />` ile doğrudan bağlanarak oyun kurulu olmayan CI makinelerinde bile milisaniyeler içinde test edilir.
3. **`Runtime/`**: Unity sahne yaşam döngüsü, `ScreenSpaceOverlay` SDF kanvas kontrolcüleri, dinamik `TMP_FontAsset` yönetimi, prosedürel 9-dilimli (`9-slice`) ahşap/parşömen dokular ve O(1) önbellekli oyun durumu okuyucuları.
4. **`Patches/`**: Dar kapsamlı, yan etkisiz HarmonyX `Prefix` / `Postfix` / `Finalizer` yamaları. Tüm modlar `Plugin.Awake()` içinde `gameObject.hideFlags = HideFlags.HideAndDontSave` uygular ve `OnDestroy()` içinde yalnızca `GameManager.IsQuittingApplication` doğruyken `_harmony?.UnpatchSelf()` çağırır.

---

## 3. Paylaşılan Çalışma Zamanı Sözleşmeleri (`v3.0.1`)

### 3.1. `0 B/frame` HUD ve Önbellekli Tipografi Tasarımı
- **Ekran Uzayı SDF Kanvasları:** `MobHealthBar` (`sortingOrder = -10`, menülerin altında), `BarrelLootBoost` (`sortingOrder = 14`), `HarvestEverything` (`sortingOrder = 14`) ve `PlayerCompass` (`sortingOrder = 15`) `1920×1080` referanslı `ScreenSpaceOverlay` kanvaslar kullanır; etkileşim gerektirmeyen HUD kanvaslarına `GraphicRaycaster` eklenmez.
- **Paylaşılan Türkçe SDF Font Yedeği & Deterministik Yükleme Sırası:** Diğer 6 mod `TurkishLocalization` için `SoftDependency` tanımlar; böylece `TurkishLocalization` her zaman ilk yüklenerek `NotoSemiCondensedRussianRegular` gömülü font verisinden `RaftTurkishFallback_DynamicSDF` (`GlyphRenderMode.SDFAA`, `çğıİöşüÇĞÖŞÜ` ön ısıtmalı) oluşturup `TMP_Settings.fallbackFontAssets` listesine bağlar. `BarrelLootBoost`, `MobHealthBar`, `HarvestEverything` ve `PlayerCompass` bu SDF varlığını sıfır ek doku maliyetiyle paylaşır; `TurkishLocalization` tek başına kurulu değilse gömülü Raft `Noto` font verisinden kendi dinamik SDF yedeğini üretir (`Arial.ttf` veya OS dinamik fontu üzerinde hiçbir zaman `CreateFontAsset` çağrılmaz).
- **Sohbet Unicode Tespiti ve ASCII Geri Dönüşü:** Sohbete yerel/global duyuru yazan modlar (`BarrelLootBoost`, `RaftQoL`, `StackSizeBoost`), `Chainloader.PluginInfos` üzerinden `com.mo4tal.raft.turkish-localization` varlığını ve aktif sohbet fontunun Türkçe glif desteğini denetler; destek varsa doğal Türkçe, yoksa `□` kutu karakteri üretmeyen temiz ASCII Türkçe yazar.
- **Sıfır Tahsisli Sıcak Yol (`Update` / `LateUpdate`):** Hiçbir mod kare döngüsünde `FindObjectsOfType`, `GetComponent`, LINQ veya değişmeyen değerler için `string.Format` çalıştırmaz; sabit widget havuzları ve önceden üretilmiş metin tabloları (`CompassStringTable`, `HarvestHudTextTable`, kirli-demet karşılaştırması) kullanılır.

### 3.2. Çakışmasız Kısayol ve Ekran Yerleşimi
- **Kısayollar:** `Insert` (`TurkishLocalization`), `F6` (`MobHealthBar`), `F7` (`PlayerCompass`), `F8` (`BarrelLootBoost`), `F9` (`HarvestEverything`). Tüm tuşlar `!ChatTextFieldController.IsChatWindowSelected && !KeybindInterface.AssigningKey` koruması altındadır ve `F2` (`CanvasHelper.UIState`) HUD gizleme durumuna uyar.
- **1920×1080 HUD Bölgeleri:** Üst-orta (`~545–1375 px`) `PlayerCompass`, sağ-üst (`≥1484 px`) `BarrelLootBoost` kapsülü ve `Tab` envanter kartı, nişangâh altı `HarvestEverything` hapı, dünya hedefleri üzerinde `-10` katmanında `MobHealthBar` ve oyuncu envanter çerçevesi üstünde `RaftQoL` **Sırala** butonu — hiçbir bileşen birbiriyle örtüşmez.

---

## 4. Referans, Derleme ve Evrensel Paketleme Akışı

1. **Oyun DLL'leri Repoya Kopyalanmaz:** `Directory.Build.props`, `RAFT_DIR` ortam değişkeninden veya standart Windows/Linux Steam kütüphanelerinden `Raft_Data/Managed/*.dll` dosyalarını `Private="false"` olarak okur.
2. **XDG Dostu Araç Zinciri (Linux):** `scripts/setup-toolchain.sh --xdg` `.NET SDK`, NuGet ve `ilspycmd` araçlarını `~/.local/share/` ve `~/.cache/` altında tutar.
3. **Yaşam Döngüsü Zırhı (`BepInEx.cfg`):** `deploy-local.py`, `pack-windows.py`, `install-windows.ps1` ve `install-linux.sh` araçlarının tamamı `BepInEx/config/BepInEx.cfg` içinde `[Chainloader] HideManagerGameObject = true` ayarını mevcut kullanıcı ayarlarını ve satır sonlarını (`CRLF`/`LF`) bozmadan garanti eder.
4. **Evrensel Release Paketleme (`make pack-release VERSION=3.0.1`):**
   - `scripts/pack-windows.py` yalnızca `mods/<Mod>/bin/Release/<Mod>.dll` çıktılarını toplar (ara `obj/`, `.pdb` veya bağımlılık DLL'leri pakete girmez).
   - Hem `RaftSimplified-v3.0.1-Full.zip` (BepInEx 5 `win_x64` + 7 Mod DLL) hem de `RaftSimplified-v3.0.1-ModOnly.zip` (yalnızca 7 Mod DLL) içine `KUR-WINDOWS.bat`, `KALDIR-WINDOWS.bat`, UTF-8 BOM + CRLF biçimli `install-windows.ps1`, `0755` izinli `install-linux.sh`, `KURULUM-WINDOWS.txt`, `KURULUM-LINUX.txt` ve her dosyanın kriptografik özetini içeren `SHA256SUMS.txt` eklenir.
