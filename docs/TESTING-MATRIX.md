# Test ve Doğrulama Matrisi (`TESTING-MATRIX.md`)

Bu belge, **Raft Simplified (`v3.9.0`)** platformunun Python + C# xUnit katmanlarından oluşan otomatik doğrulama mimarisini, çakışmasız kısayol matrisini, oyun içi arayüz/komut referansını ve doğrulama sınırlarını tanımlar.

---

## 1. Otomatik Test Katmanları (`make test`)

Hem yerel geliştirme ortamında (`make test`) hem de GitHub Actions CI (`ubuntu-latest` + `windows-latest`) üzerinde çalışan doğrulama katmanları:

| Katman | Komut | Test Sayısı | Kapsam |
| :--- | :--- | :---: | :--- |
| **Python Platform, Paket & İkili Sözleşme Testleri** | `make test-py` | **`79`** | 9 modun kimlik/GUID/sürüm/xUnit eşliği, `SoftDependency` + SDF font yüzü (`Noto` / `RaftTurkishFallback_DynamicSDF`) + sıfır `CreateDynamicFontFromOSFont` / sıfır `System.Linq` sözleşmesi, 9 moddaki `AccessTools` / `[HarmonyPatch]` hedeflerini yerel `Assembly-CSharp.dll` içinde doğrulayan ECMA-335 tarayıcısı, `TestV350Contracts`..`TestV380DynamicHealthBarsAndNameFixContracts`, **`TestV390PerspectiveHealthBarsAndVanillaHarvestContracts`** (`MobHealthBar v1.3.0` `Perspective3D`/FOV/`BodyScaleFactor`/`DetailedPrecision`/`MobHpRulerLayout`/`MobDetailLod`/`ResolveSmoothedWorldAnchor`, `CrewStatusHud v1.3.0` `Perspective3D`/FOV/`ComputeScaledScreenBox`/`CrewDetailLod`/yakın mikro okuma, `HarvestEverything v1.2.0` `Fabric`/`ClayAndCeramic`/`TechScrap`/Landmark yedeği/`ResourceCollector_Shear`/su üstü `Hook`/`EnableToolTierScaling`/27+ arketip/parçalı HUD+önizleme/`DropItem`/`SyncPropBreakInMultiplayer = true` + 8 yeni `Assembly-CSharp.dll` hedefi), `I2Languages` %100 kapsam, ZIP + `SHA256SUMS.txt` bütünlüğü ve ASCII tel protokolleri. |
| **`BarrelLootBoost.Tests`** | `dotnet test` | **`94`** | Saf ADD ganimet garantisi, 4 katmanlı olasılık + Soft Pity, `ToastNotificationQueue`, `BarrelUiLayoutMath`, uzak lore sync'in yerel `SalvageXp`'yi ezmediği sözleşmesi ve ASCII `[RSG\|1\|...]` tel protokolü (`[Sal Savunması]` & `Evre 2: Seyir ve Bakır`). |
| **`CrewStatusHud.Tests`** | `dotnet test` | **`83`** | `[RSC\|1\|...]` saf ASCII serileştirme/ayrıştırma (`Healing`/`DeathPrevention`/`DamageOverTime` dâhil), `ushort` wrap-around, sahte `BAYGIN` bağışıklığı & canlanma temizliği, `NameSafeRectHeight = 28f` TMP güvenliği, kompozit `Hp + BonusHp` chip/iyileşme/delta, `CrewVanillaHealthEstimator`, **`CrewPerspectiveAndDetailLodTests`** (`Perspective3D` `1.2m..28m` monotonluk, canlı FOV telafisi, `0 B` sıcak yol, `%25/%50/%75` çentik & `CrewDetailLod` geçişleri, tek-kaynaklı `ComputeScaledScreenBox`) ve `CrewOverlapSolver`. |
| **`HarvestEverything.Tests`** | `dotnet test` | **`139`** | `HarvestSafetyClassifier` koruma matrisi, **`HarvestV120FeaturesTests`** (`Fabric`/`ClayAndCeramic`/`TechScrap`, çoklu-materyal/`PhysicMaterial`, sınırlı Landmark akıllı yedeği & güvenlik redleri, alet kademe ölçeği & kayıpsız çoklu-vuruş ganimeti, Makas/su üstü yakın Kanca uyumluluğu, 27+ yerelleştirilmiş arketip ve `0 B` parçalı HUD/kaynak önizleme tabloları), `SplitIntoStackChunks` ve `[RSH\|1\|BREAK\|...]` protokolü. |
| **`MobHealthBar.Tests`** | `dotnet test` | **`119`** | `AI_NetworkBehaviourType` (`0..47`) Türkçe kataloğu, 21 türün tamamı için `SpeciesProfileCatalog`, **`PerspectiveAndPrecisionV130Tests`** (`Perspective3D` `1.2m..30m` monotonluk, canlı FOV telafisi, 21-tür `BodyScaleFactor`, yatay gövde-merkezi çapa harmanlama, `0.1 HP` `DetailedPrecision` / ondalık delta / `~N vuruş` telemetri önbellek isabeti, 9 çentikli `MobHpRulerLayout` ve 3 kademeli `MobDetailLod`), `PreSeedAndObserveDamage`, `ScreenOverlapSolver.ResolveWithObstacles` ve sabit boyutlu `WidgetSlotPool`. |
| **`PlayerCompass.Tests`** | `dotnet test` | **`40`** | `+Z = 0°` kerteriz, Hermite smoothstep, `"0".."359"` & `"0m".."9.9km"` tabloları, 15/15 `SeaChart` ile eşit radar/konum etiketleri, `20 m / 16 m` Sal histerezisi, `ResolveSafeCompassLayout`, temiz yedek acil durum değerlendirmesi ve `CustomPin` çözücü. |
| **`RaftQoL.Tests`** | `dotnet test` | **`58`** | `+N` bildirim birleştirme, `2.0x` zırhlı zemin, `InventoryHeaderLayoutMath`, **`SortButtonHierarchyPolicy`** (`highlight` `raycastTarget = false` & alt `ButtonSound`/`EventTrigger`/`UiMagnet` temizliği), `AsciiText` sembol eşleme ve `200` rastgele envanterde sıfır eşya kaybı fuzz testi. |
| **`SeaChart.Tests`** | `dotnet test` | **`44`** | `WorldKeyResolver` (`WorldGuid` kanonik anahtar + legacy adayları), `SeaChartTelemetryKinematics`, `RaftElevationGridMath`, **`Semi3DDynamicDirector`** (varsayılan `Strategic`, 6 bağlam, EMA yumuşatma, sualtı opaklık sönümü + `dynamicNearClip`, ileri odak + 1:1 işaretçi hizalaması, NaN/WorldShift güvenliği), 3B yükseklik + UV paralaks `IsometricProjectionMath`, `MapViewportMath`, `FogOfWarGrid.MergeFrom`, `WaypointRegistry` ve `[RSM\|1\|REQ/TELEM/...]` protokolü. |
| **`StackSizeBoost.Tests`** | `dotnet test` | **`44`** | `2.5x` çarpan + 5'in katına yuvarlama + tavan `250`, alet/ekipman/plan koruma kuralları, eşya bazlı geçersiz kılma ayrıştırıcısı ve Türkçe Unicode / ASCII görüntü biçimlendiricisi (`yığın`). |
| **`TurkishLocalization.Tests`** | `dotnet test` | **`217`** | `LegacyTextFontPolicy` (`BestFit minSize=12` + slot/sayaç koruması), %100 `I2Languages` + `660` sesli not altyazısı + `Item/SeaChart_Parchment` (`Deniz Haritası@`), 38 taslak & 23 tarif kilidi, `Sal küreği`≠`Kürek`, `TurkishTextCasing` 0-alloc hızlı dönüş referans eşitliği testleri, `LocalizationLifecycleGuard` ve `.tsv`/`.json` serileştiricisi. |
| **Shell & PowerShell Doğrulaması** | `bash -n` + Windows CI AST/duman testi | **CI** | `scripts/setup-toolchain.sh` ve `scripts/install-linux.sh` sözdizimi; Windows runner üzerinde UTF-8 BOM + PowerShell Parser AST kontrolü ve **9 DLL** ile `KUR-WINDOWS.bat` / `KALDIR-WINDOWS.bat` gerçek kurulum/kaldırma testi. |
| **Toplam Otomatik Birim Testi** | `make test` | **`917`** | **`79` Python + `838` C# xUnit (`9` proje, `0` uyarı, `0` hata)** |

---

## 2. Varsayılan Kısayol ve Çakışmasızlık Matrisi

| Tuş | Mod | İşlev | Çakışma Koruması |
| :---: | :--- | :--- | :--- |
| `Insert` | `TurkishLocalization` | Türkçe ↔ önceki dil anlık geçişi | Sohbet açıkken / tuş ataması yapılırken devre dışı; eski fontları otomatik geri yükler. |
| `F6` | `MobHealthBar` | Yaratık can barlarını aç/kapat | Sohbet / tuş atama korumalı; `F2` (`CanvasHelper.UIState`) ile uyumlu. |
| `F7` | `PlayerCompass` | Üst HUD pusulasını aç/kapat | Sohbet / tuş atama korumalı; isteğe bağlı `QuickPingKey = None` (çekiç inşa modu korumalı). |
| `F8` | `BarrelLootBoost` | Sağ üst varil/ilerleme rozetini aç/kapat | Sohbet / tuş atama korumalı; sağ üst Toast UI yığını ve `Tab` kartı ile örtüşmez. |
| `F9` | `HarvestEverything` | Çevre hasadı kipini aç/kapat | İnşa/dekorasyon sırasında yanlışlıkla kırmayı önleyen güvenlik anahtarı. |
| `F10` | `SeaChart` | HUD Minimap menzil döngüsü (`90m → 200m → 420m → Gizli`; varsayılan Stratejik, `M` ekranından Yarı-3D seçilebilir) | Araştırma Masası & üretim kilidi açıkken (`RequireResearchAndCraft`); sohbet/tuş atama korumalı. |
| `F11` | `CrewStatusHud` | Co-op oyuncu baş üstü durum barlarını aç/kapat | Sohbet / tuş atama korumalı; `playerNameTextMesh` geri yükleme & `F2` (`CanvasHelper.UIState`) ile uyumlu. |
| `M` | `SeaChart` | Tam ekran etkileşimli Deniz Haritası & anında HUD Minimap kip seçicisi (`Stratejik ↔ Yarı-3D`) | `Esc` kapatmasında `LastEscCloseFrame` ile `PauseMenu` çakışmasını önler; sohbet/tuş atama korumalı. |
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
make pack-release VERSION=3.9.0
```

- **Otomatik Olarak Doğrulananlar:** 9 modun `Release` derlemesi (`0` uyarı / `0` hata), `838` C# xUnit (`9` proje) + `79` Python platform/sözleşme testi (toplam `917`), yerel `Assembly-CSharp.dll` hedef sınıf/alan/metod imzaları + `resources.assets` `I2Languages` kapsamı ve Windows/Linux `Full` + `ModOnly` ZIP paketlerinin `SHA256SUMS` bütünlüğü.
- **Canlı Oyun Oturumu Gerektirenler:** Grafiksel HUD yerleşiminin (kompakt can barları, sağ üst Toast bildirim kartları, sol üst minimap, tam ekran parşömen harita) farklı ekran oranlarında görsel incelemesi, Steam P2P üzerinden çok oyunculu canlı oturum testi ve oyun başlatıldığında üretilen çalışma zamanı `BepInEx/LogOutput.log` çıktısı yalnızca etkileşimli Raft oturumu açıldığında gözlemlenir.
