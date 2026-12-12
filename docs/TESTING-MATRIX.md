# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v3.5.0`)** platformunun **684 otomatik testten** oluşan doğrulama mimarisini, çakışmasız kısayol matrisini, oyun içi arayüz/komut referansını ve doğrulama sınırlarını tanımlar.

---

## 1. Otomatik Test Katmanları (`684` Otomatik Test)

Hem yerel geliştirme ortamında (`make test`) hem de GitHub Actions CI (`ubuntu-latest` + `windows-latest`) üzerinde çalışan doğrulama katmanları:

| Katman | Komut | Test Sayısı | Kapsam |
| :--- | :--- | :---: | :--- |
| **Python Platform, Paket & İkili Sözleşme Testleri** | `make test-py` | **`60`** | 9 modun kimlik/GUID/sürüm/xUnit eşliği, `SoftDependency` + SDF font yüzü (`Noto` / `RaftTurkishFallback_DynamicSDF`) + sıfır `CreateDynamicFontFromOSFont` / sıfır `System.Linq` sözleşmesi, 9 moddaki `AccessTools` / `[HarmonyPatch]` ve `v3.5.0` hedeflerini (`WorldGuid`, `SaveWorld`, `RestoreWorld`, `networkVelocity`, `OnRespawnComplete`) yerel `Assembly-CSharp.dll` içinde doğrulayan ECMA-335 tarayıcısı, 3D su düzlemi `SetActive(false)` + katman maskesi + uzak `Stats.IsDead` yasağı (`TestV350Contracts`), `I2Languages` %100 kapsam, ZIP + `SHA256SUMS.txt` bütünlüğü ve ASCII tel protokolleri. |
| **`BarrelLootBoost.Tests`** | `dotnet test` | **`94`** | Saf ADD ganimet garantisi, 4 katmanlı olasılık + Soft Pity, `ToastNotificationQueue`, `BarrelUiLayoutMath`, uzak lore sync'in yerel `SalvageXp`'yi ezmediği sözleşmesi ve ASCII `[RSG\|1\|...]` tel protokolü. |
| **`CrewStatusHud.Tests`** | `dotnet test` | **`73`** | `[RSC\|1\|...]` saf ASCII serileştirme/ayrıştırma, `ushort` wrap-around, `0.04s` bayrak geçişi + adaptif zamanlayıcı, sahte `BAYGIN` bağışıklığı & anında canlanma temizliği, `-30%` bar / `+10%` ortalı isim sabitleri, perspektif mesafe ölçeği + `22m` bar kaybolması, sakin bağlamsal opaklık ve `CrewOverlapSolver`. |
| **`HarvestEverything.Tests`** | `dotnet test` | **`95`** | `HarvestSafetyClassifier` koruma matrisi (gerçek ada/enkaz `FL_*`, `Parabol_*`, `Coral_*`, `RaftLandmark` kabulü vs `Raft`, `Plane`, `Ladder`, `AirPillar`, `Varuna_Boss_*` reddi), hacim tabanlı `2..8` vuruş, `SplitIntoStackChunks` ve `[RSH\|1\|BREAK\|...]` protokolü. |
| **`MobHealthBar.Tests`** | `dotnet test` | **`62`** | `AI_NetworkBehaviourType` (`0..47`) hizalanmış Türkçe yaratık kataloğu, `DamageChipState` matematiği, `_canvasRect.rect` kenar kırpma sınır testleri, evcil hayvan görünürlük değerlendiricisi, `ScreenOverlapSolver` ve sabit boyutlu `WidgetSlotPool`. |
| **`PlayerCompass.Tests`** | `dotnet test` | **`40`** | `+Z = 0°` kerteriz, Hermite smoothstep, `"0".."359"` & `"0m".."9.9km"` tabloları, `20 m / 16 m` Sal histerezisi, `ResolveSafeCompassLayout`, `CrewStatusExternalApi` temiz yedek acil durum değerlendirmesi (`EvaluateVanillaRemotePlayerEmergency`) ve `CustomPin` çözücü. |
| **`RaftQoL.Tests`** | `dotnet test` | **`21`** | `+N` bildirim birleştirme, `2.0x` zırhlı zemin, `InventoryHeaderLayoutMath` (`HasMeasuredChestMargins` varken dahi `"Envanter"` başlığıyla dikey merkezleme), `200` rastgele envanterde sıfır eşya kaybı fuzz testi. |
| **`SeaChart.Tests`** | `dotnet test` | **`38`** | `WorldKeyResolver` (`WorldGuid` kanonik anahtar + FNV-1a hash + legacy adayları), `SeaChartTelemetryKinematics` (Host yer değiştirme / ada çarpışma sönümleme + Client `TELEM` / `sqrt(networkVelocity)` eşliği), `RaftElevationGridMath` (5 kademeli boşluksuz 2.5D sal kat ızgarası), 3B yükseklik + UV paralaks `IsometricProjectionMath`, `MapViewportMath` uyarlamalı yenileme, `FogOfWarGrid.MergeFrom`, `WaypointRegistry` ve `[RSM\|1\|REQ/TELEM/...]` protokolü. |
| **`StackSizeBoost.Tests`** | `dotnet test` | **`44`** | `2.5x` çarpan + 5'in katına yuvarlama + tavan `250`, alet/ekipman/plan koruma kuralları, eşya bazlı geçersiz kılma ayrıştırıcısı ve Türkçe Unicode / ASCII görüntü biçimlendiricisi. |
| **`TurkishLocalization.Tests`** | `dotnet test` | **`157`** | `LegacyTextFontPolicy` (`ComputeAdjustedBestFitMinSize` dahil slot/sayaç ve `BestFit minSize=12` başlık politikası), tüm `I2Languages` metin terimleri + `Story/*` seslendirme altyazıları, `LocalizationLifecycleGuard`, `TurkishTextCasing` ve `.tsv`/`.json` geçersiz kılma serileştiricisi. |
| **Shell & PowerShell Doğrulaması** | `bash -n` + Windows CI AST/duman testi | **CI** | `scripts/setup-toolchain.sh` ve `scripts/install-linux.sh` sözdizimi; Windows runner üzerinde UTF-8 BOM + PowerShell Parser AST kontrolü ve **9 DLL** ile `KUR-WINDOWS.bat` / `KALDIR-WINDOWS.bat` gerçek kurulum/kaldırma testi. |
| **Toplam Otomatik Birim Testi** | `make test` | **`684`** | **`60` Python + `624` C# xUnit (`0` uyarı, `0` hata)** |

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
make pack-release VERSION=3.5.0
```

- **Otomatik Olarak Doğrulananlar:** 9 modun `Release` derlemesi (`0` uyarı / `0` hata), 9 C# xUnit projesi (`624` test) + `60` Python platform/sözleşme testi (`684` toplam), yerel `Assembly-CSharp.dll` hedef sınıf/alan/metod imzaları + `resources.assets` `I2Languages` kapsamı, yerel `BepInEx/plugins/RaftSimplified/` dağıtımı ve Windows/Linux `Full` + `ModOnly` ZIP paketlerinin `SHA256SUMS` bütünlüğü.
- **Canlı Oyun Oturumu Gerektirenler:** Grafiksel HUD yerleşiminin (kompakt can barları, sağ üst Toast bildirim kartları, sol üst minimap, tam ekran parşömen harita) farklı ekran oranlarında görsel incelemesi, Steam P2P üzerinden çok oyunculu canlı oturum testi ve oyun başlatıldığında üretilen çalışma zamanı `BepInEx/LogOutput.log` çıktısı yalnızca etkileşimli Raft oturumu açıldığında gözlemlenir.
