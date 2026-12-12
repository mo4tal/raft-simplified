# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v3.3.0`)** platformunun **653 otomatik testten** oluşan doğrulama mimarisini, çakışmasız kısayol matrisini, oyun içi arayüz/komut referansını ve doğrulama sınırlarını tanımlar.

---

## 1. Otomatik Test Katmanları (`653` Otomatik Test)

Hem yerel geliştirme ortamında (`make test`) hem de GitHub Actions CI (`ubuntu-latest` + `windows-latest`) üzerinde çalışan doğrulama katmanları:

| Katman | Komut | Test Sayısı | Kapsam |
| :--- | :--- | :---: | :--- |
| **Python Platform, Paket & İkili Sözleşme Testleri** | `make test-py` | **`52`** | 9 modun kimlik/GUID/sürüm/xUnit eşliği, `SoftDependency` + SDF font yüzü (`Noto` / `RaftTurkishFallback_DynamicSDF`) güvenlik sözleşmesi, 9 moddaki `AccessTools` / `[HarmonyPatch]` hedeflerini yerel `Assembly-CSharp.dll` içinde doğrulayan ECMA-335 tarayıcısı (`TestModLifecycleAndBinaryContract`), sıcak yol/GPU kaynak temizliği (`TestV32ArchitectureAndRegressionContracts`), `v3.3.0` `CrewStatusHud` / `Dialogue_UI` / `IsMapModalOpen` / `resources.assets` `I2Languages` %100 kapsam + `{[...]}` sözleşmeleri (`TestV330Contracts`), çakışmasız kısayol sözleşmesi, bağımlılık/ara çıktı sızdırmayan DLL keşfi, `Full` + `ModOnly` ZIP ve `SHA256SUMS.txt` bütünlüğü, Linux `install-linux.sh` ve `[RSG\|1\|...]`, `[RSH\|1\|BREAK\|...]`, `[RSM\|1\|...]`, `[RSC\|1\|...]` ASCII ağ protokolleri. |
| **`BarrelLootBoost.Tests`** | `dotnet test` | **`93`** | Saf ADD ganimet garantisi (`5 + 5 = 10`), 4 katmanlı olasılık + Soft Pity yakınsaması, 15 seviye/evre kapısı, `BarrelUiLayoutMath` ekran oranlarına göre kart/envanter çakışmasız yerleşimi, `ToastNotificationQueue` (en fazla 3 kart, `CoalesceKey`), `TurkishLocalization` terim hizası (`Varuna Noktası`), `BarrelUiFormatter` ve ASCII `[RSG\|1\|...]` tel protokolü. |
| **`CrewStatusHud.Tests`** | `dotnet test` | **`68`** | `[RSC\|1\|...]` `InvariantCulture` saf ASCII serileştirme/ayrıştırma, `ushort` sıra numarası wrap-around, adaptif delta zamanlayıcı (`0.15s / 0.85s / 4.5s`), `%15` kritik çentik & baygınlık mantığı, `AutoCompactWhenHealthy` (`> %92`), `CrewOverlapSolver` ve `_canvasRect.rect` kenar kırpması. |
| **`HarvestEverything.Tests`** | `dotnet test` | **`93`** | `HarvestSafetyClassifier` koruma matrisi (sal, bloklar, makineler, oyuncular, yaratıklar, `Terrain`, 38+ hikâye/görev/bulmaca ailesi, `tr-TR` büyük/küçük harf güvenliği), hacim tabanlı `2..8` vuruş ölçekleme, kayıpsız `SplitIntoStackChunks`, FIFO oturum izleyici ve `[RSH\|1\|BREAK\|...]` protokolü. |
| **`MobHealthBar.Tests`** | `dotnet test` | **`62`** | `AI_NetworkBehaviourType` (`0..47`) hizalanmış Türkçe yaratık kataloğu (`Çığlıkçı Kuş`, `Sinsi Sıçan`), `DamageChipState` matematiği, `_canvasRect.rect` ölçekli kenar kırpma sınır testleri, kompakt ölçek/saydamlık testleri, evcil hayvan görünürlük değerlendiricisi, `ScreenOverlapSolver` ve sabit boyutlu `WidgetSlotPool`. |
| **`PlayerCompass.Tests`** | `dotnet test` | **`39`** | `+Z = 0°` kerteriz, Hermite smoothstep kenar sönümlemesi, `"0".."359"` & `"0m".."9.9km"` tabloları, `20 m / 16 m` Sal histerezisi, `ResolveSafeCompassLayout` ile yan HUD engeli algılama, `CrewStatusExternalApi` acil durum işaretlemesi, `CustomPin` harici pin yerleştirmesi ve 3 satırlı çakışma önleyici çözücü. |
| **`RaftQoL.Tests`** | `dotnet test` | **`20`** | `+N` bildirim birleştirme, `2.0x` zırhlı zemin (`5` hasar × `40` ısırık), `InventoryHeaderLayoutMath` ile panel içi başlık/slot çakışmasız sağ üst yerleşimi ve `200` rastgele envanterde sıfır eşya/dayanıklılık kaybı fuzz testi. |
| **`SeaChart.Tests`** | `dotnet test` | **`29`** | `AbsoluteSeaCoordinates` (`WorldShift` + `0.18s` `DelayedShift`), `IsometricProjectionMath` (500 noktalı fuzz), `SeaChartAtmosphereMath` (`EvaluateSeaColor`, `WrapUv01`), `MapViewportMath` (`1920×1080` CanvasScaler dönüşümü + `90°` pitch + modal/minimap boyutlama), `FogOfWarGrid` (`128×128`), `WaypointRegistry` (`MaxPins=12`) ve `[RSM\|1\|...]` protokolü. |
| **`StackSizeBoost.Tests`** | `dotnet test` | **`44`** | `2.5x` çarpan + 5'in katına yuvarlama + tavan `250`, alet/ekipman/plan koruma kuralları, eşya bazlı geçersiz kılma ayrıştırıcısı ve Türkçe Unicode / ASCII görüntü biçimlendiricisi. |
| **`TurkishLocalization.Tests`** | `dotnet test` | **`153`** | `LegacyTextFontPolicy` (boş `UI.Text` nesnelerini kilitlemeden `Slot`/`Hotbar`/maliyet kutuları için vanilla font koruma & `VerticalWrapMode.Overflow` politikası), tüm `I2Languages` metin terimleri + `Story/*` seslendirme altyazıları ve `{[...]}` yer tutucu bütünlüğü, `LocalizationLifecycleGuard`, global kültürü değiştirmeyen `TurkishTextCasing` (`i → İ`, `ı → I`) ve `.tsv`/`.json` geçersiz kılma serileştiricisi. |
| **Shell & PowerShell Doğrulaması** | `bash -n` + Windows CI AST/duman testi | **CI** | `scripts/setup-toolchain.sh` ve `scripts/install-linux.sh` sözdizimi; Windows runner üzerinde UTF-8 BOM + PowerShell Parser AST kontrolü ve **9 DLL** ile `KUR-WINDOWS.bat` / `KALDIR-WINDOWS.bat` gerçek kurulum/kaldırma testi. |
| **Toplam Otomatik Birim Testi** | `make test` | **`653`** | **`52` Python + `601` C# xUnit (`0` uyarı, `0` hata)** |

---

## 2. Varsayılan Kısayol ve Çakışmasızlık Matrisi

| Tuş | Mod | İşlev | Çakışma Koruması |
| :---: | :--- | :--- | :--- |
| `Insert` | `TurkishLocalization` | Türkçe ↔ önceki dil anlık geçişi | Sohbet açıkken / tuş ataması yapılırken devre dışı; eski fontları otomatik geri yükler. |
| `F6` | `MobHealthBar` | Yaratık can barlarını aç/kapat | Sohbet / tuş atama korumalı; `F2` (`CanvasHelper.UIState`) ile uyumlu. |
| `F7` | `PlayerCompass` | Üst HUD pusulasını aç/kapat | Sohbet / tuş atama korumalı; isteğe bağlı `QuickPingKey = None` (çekiç inşa modu korumalı). |
| `F8` | `BarrelLootBoost` | Sağ üst varil/ilerleme rozetini aç/kapat | Sohbet / tuş atama korumalı; sağ üst Toast UI yığını ve `Tab` kartı ile örtüşmez. |
| `F9` | `HarvestEverything` | Çevre hasadı kipini aç/kapat | İnşa/dekorasyon sırasında yanlışlıkla kırmayı önleyen güvenlik anahtarı. |
| `F10` | `SeaChart` | Yarı-3D HUD Minimap menzil döngüsü (`90m → 200m → 420m → Gizli`) | Araştırma Masası & üretim kilidi açıkken (`RequireResearchAndCraft`); sohbet/tuş atama korumalı. |
| `F11` | `CrewStatusHud` | Co-op oyuncu baş üstü durum barlarını aç/kapat | Sohbet / tuş atama korumalı; `playerNameTextMesh` geri yükleme & `F2` (`CanvasHelper.UIState`) ile uyumlu. |
| `M` | `SeaChart` | Tam ekran etkileşimli Parşömen Deniz Haritası aç/kapat | `Esc` kapatmasında `LastEscCloseFrame` ile `PauseMenu` çakışmasını önler; sohbet/tuş atama korumalı. |
| — | `RaftQoL`, `StackSizeBoost` | Kısayol gerektirmez | Envanter `Sırala` butonu otomatik eklenir (`InventorySortHotkey = None`, `!KeybindInterface.AssigningKey` korumalı). |

> **Vanilla Tuş Notu:** `Assembly-CSharp.dll` incelemesinde `Player.Update` içindeki `F1–F11` ve `Insert` geliştirici kısayollarının tamamının `Cheat.UseCheats` bayrağı arkasında olduğu doğrulanmıştır; normal oyun oturumlarında hiçbir vanilla kısayolla çakışma yaşanmaz.

---

## 3. İsteğe Bağlı Oyun İçi Sohbet Komutları

| Komut | Mod | İşlevi |
| :--- | :--- | :--- |
| `/barrelstats` | `BarrelLootBoost` | Aktif evre, `Sv.1..15` ustalık, XP, bereket, Konvoy seyir defteri ilerlemesi ve oturum sayaçlarını gösterir. |
| `/barrelstats lore` | `BarrelLootBoost` | Son açılan Ufuk Konvoyu seyir kaydını ve sıradaki kaydın gereksinimini gösterir. |
| `/barrelstats test` | `BarrelLootBoost` | Envanteri etkilemeden bellek içinde 1000 varillik Saf ADD + olasılık simülasyonu çalıştırır. |
| `/barrelstats reset` | `BarrelLootBoost` | Aktif dünya için varil/XP/seyir kaydı ilerlemesini sıfırlar. |
| `/stackstats` | `StackSizeBoost` | Aktif çarpanı, güncellenen eşya sayısını ve eldeki eşyanın yığın limitini gösterir. |
| `/stackstats reload` | `StackSizeBoost` | `.cfg` dosyasını oyundan çıkmadan yeniden yükler ve sahnedeki yuvaları günceller. |
| `/stackstats help` | `StackSizeBoost` | Komut özetini gösterir. |

---

## 4. Hızlı Doğrulama Komutları ve Kapsam Notu

```bash
make doctor
make clean && make build
make test
bash -n scripts/setup-toolchain.sh scripts/install-linux.sh
make pack-release VERSION=3.3.0
```

- **Otomatik Olarak Doğrulananlar:** 9 modun `Release` derlemesi (`0` uyarı / `0` hata), 9 C# xUnit projesi + `52` Python platform/sözleşme testi, yerel `Assembly-CSharp.dll` hedef sınıf/alan/metod imzaları + `resources.assets` `I2Languages` kapsamı, yerel `BepInEx/plugins/RaftSimplified/` dağıtımı ve Windows/Linux `Full` + `ModOnly` ZIP paketlerinin `SHA256SUMS` bütünlüğü.
- **Canlı Oyun Oturumu Gerektirenler:** Grafiksel HUD yerleşiminin (kompakt can barları, sağ üst Toast bildirim kartları, sol üst minimap, tam ekran parşömen harita) farklı ekran oranlarında görsel incelemesi, Steam P2P üzerinden çok oyunculu canlı oturum testi ve oyun başlatıldığında üretilen çalışma zamanı `BepInEx/LogOutput.log` çıktısı yalnızca etkileşimli Raft oturumu açıldığında gözlemlenir.
