# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v3.1.1`)** platformunun **425 otomatik testten** oluşan doğrulama mimarisini, çakışmasız kısayol matrisini, oyun içi arayüz/komut referansını ve doğrulama sınırlarını tanımlar.

---

## 1. Otomatik Test Katmanları (`425` Otomatik Test)

Hem yerel geliştirme ortamında (`make test`) hem de GitHub Actions CI (`ubuntu-latest` + `windows-latest`) üzerinde çalışan doğrulama katmanları:

| Katman | Komut | Test Sayısı | Kapsam |
| :--- | :--- | :---: | :--- |
| **Python Platform, Paket & İkili Sözleşme Testleri** | `make test-py` | **`41`** | 8 modun kimlik/GUID/sürüm/xUnit eşliği, `SoftDependency` yükleme sırası ve SDF font yüzü (`Noto` / `RaftTurkishFallback_DynamicSDF`) güvenlik sözleşmesi, `ItemManager.LoadAllItems` postfix özyineleme önleme sözleşmesi, çakışmasız kısayol sözleşmesi (`pack-windows.py` ve C# `ConfigEntry` çapraz denetimi), bağımlılık/ara çıktı sızdırmayan DLL keşfi, `Full` + `ModOnly` ZIP ve `SHA256SUMS.txt` bütünlüğü, Linux `install-linux.sh` uçtan uca kurulum/kaldırma, `BepInEx.cfg` cerrahi sertleştirme, `[RSG\|1\|...]`, `[RSH\|1\|BREAK\|...]` ve `[RSM\|1\|...]` ASCII ağ protokolleri ile yerel `Assembly-CSharp.dll` hedef sınıf/metod sözleşmesi. |
| **`BarrelLootBoost.Tests`** | `dotnet test` | **`84`** | Saf ADD ganimet garantisi (`5 + 5 = 10`), 4 katmanlı olasılık + Soft Pity yakınsaması, 15 seviye/evre kapısı, 15 bölüm sıralı Türkçe Konvoy seyir defteri, `ToastNotificationQueue` (en fazla 3 kart, `CoalesceKey` yerinde güncelleme, duraklatma), `BarrelUiFormatter` ve ASCII `[RSG\|1\|...]` tel protokolü. |
| **`HarvestEverything.Tests`** | `dotnet test` | **`93`** | `HarvestSafetyClassifier` koruma matrisi (sal, bloklar, makineler, oyuncular, yaratıklar, `Terrain`, 38+ hikâye/görev/bulmaca ailesi, `tr-TR` büyük/küçük harf güvenliği), hacim tabanlı `2..8` vuruş ölçekleme, kayıpsız yığın-parçalı (`SplitIntoStackChunks`) verim dağıtımı, FIFO oturum izleyici ve `[RSH\|1\|BREAK\|...]` protokolü. |
| **`MobHealthBar.Tests`** | `dotnet test` | **`61`** | `AI_NetworkBehaviourType` (`0..47`) Türkçe yaratık kataloğu ve hariç tutulan sürü/dekor tipleri, `DamageChipState` tutunma ve yumuşak kayma matematiği, kompakt ölçek/saydamlık sınır testleri (`CompactScaleOptions_ClampSafelyWithinBounds`), görüş konisi/mesafe/evcil hayvan görünürlük değerlendiricisi, `ScreenOverlapSolver` dikey ayrıştırma ve sabit boyutlu `WidgetSlotPool`. |
| **`PlayerCompass.Tests`** | `dotnet test` | **`31`** | `+Z = 0°` kerteriz ve açı farkı matematiği, Hermite smoothstep kenar sönümlemesi, `"0".."359"` ve `"0m".."9.9km"` önbellekli metin tabloları, `20 m / 16 m` çift eşikli Sal histerezisi, `CustomPin` harici pin yerleştirmesi ve 3 satırlı çakışma önleyici işaretleyici çözücüsü. |
| **`RaftQoL.Tests`** | `dotnet test` | **`17`** | `+N` bildirim birleştirme durumu, kesirli hasar biriktirici ile `2.0x` zırhlı zeminin `5` hasarlık ısırıklarda tam `40` ısırığa dayanması ve `200` rastgele envanter üzerinde sıfır eşya/dayanıklılık kaybı fuzz testi. |
| **`SeaChart.Tests`** | `dotnet test` | **`14`** | `AbsoluteSeaCoordinates` (`double` hassasiyet + `WorldShift` + `0.18s` `DelayedShift` koruması + `InvariantCulture` denizcilik biçimlendirme), `IsometricProjectionMath` (500 noktalı dönüşüm/ters-dönüşüm fuzz testi + kenar kıstırma), `FogOfWarGrid` (`128×128` kayan pencereli bit-haritası + `256`-adımlı rota izi + Base64 serileştirme), `WaypointRegistry` (`MaxPins=12`, temizleme) ve `[RSM\|1\|...]` ASCII co-op protokolü. |
| **`StackSizeBoost.Tests`** | `dotnet test` | **`44`** | `2.5x` çarpan + 5'in katına yuvarlama + tavan `250`, alet/ekipman/plan koruma kuralları, eşya bazlı geçersiz kılma ayrıştırıcısı ve Türkçe Unicode / ASCII görüntü biçimlendiricisi. |
| **`TurkishLocalization.Tests`** | `dotnet test` | **`40`** | `1.179` vanilla `I2.Loc` + `SeaChart_Parchment` terim kataloğu bütünlüğü (`%100` `@` ayracı ve `{[ItemX]}` yer tutucu eşliği), `LocalizationLifecycleGuard` ile `null` dil başlangıç durumunda sıfır `UpdateSources` özyinelemesi (`StackOverflowException` önleme), global kültürü değiştirmeyen `TurkishTextCasing` (`i → İ`, `ı → I`, RichText ve yer tutucu koruma) ve `.tsv` / `.json` kullanıcı çeviri geçersiz kılma serileştiricisi. |
| **Shell & PowerShell Doğrulaması** | `bash -n` + Windows CI AST/duman testi | **CI** | `scripts/setup-toolchain.sh` ve `scripts/install-linux.sh` sözdizimi; Windows runner üzerinde UTF-8 BOM + PowerShell Parser AST kontrolü ve 8 DLL ile `KUR-WINDOWS.bat` / `KALDIR-WINDOWS.bat` gerçek kurulum/kaldırma testi. |
| **Toplam Otomatik Birim Testi** | `make test` | **`425`** | **`41` Python + `384` C# xUnit (`0` uyarı, `0` hata)** |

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
make pack-release VERSION=3.1.1
```

- **Otomatik Olarak Doğrulananlar:** 8 modun `Release` derlemesi (`0` uyarı / `0` hata), `425` birim ve ikili sözleşme testi, yerel `Assembly-CSharp.dll` hedef sınıf/alan/metod imzaları, yerel `BepInEx/plugins/RaftSimplified/` dağıtımı ve Windows/Linux `Full` + `ModOnly` ZIP paketlerinin `SHA256SUMS` bütünlüğü.
- **Canlı Oyun Oturumu Gerektirenler:** Grafiksel HUD yerleşiminin (kompakt can barları, sağ üst Toast bildirim kartları, sol üst minimap, tam ekran parşömen harita) farklı ekran oranlarında görsel incelemesi, Steam P2P üzerinden çok oyunculu canlı oturum testi ve oyun başlatıldığında üretilen çalışma zamanı `BepInEx/LogOutput.log` çıktısı yalnızca etkileşimli Raft oturumu açıldığında gözlemlenir.
