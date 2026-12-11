# BarrelLootBoost

**GUID:** `com.mo4tal.raft.barrel-loot-boost`  
**Sürüm:** `1.2.0`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

## Özellikler (`v1.2.0`)

Tüm varil çeşitleri (yüzen variller `Pickup_Floating_Barrel`, yüzen kasalar `Pickup_Floating_Box` ve ada/sal kasaları `LandmarkCrate*` / `Pickup_Landmark_*`) toplandığında **elle toplama**, **basılı tutma (`PickupChanneling`)**, **kanca (`Hook`)** ve **toplama ağı (`ItemCollector`)** fark etmeksizin tek merkezde şans korumalı bonus ve öğrenim tabanlı seviyelendirilmiş ganimet uygular:

### 1. Şans Kademeleri ve Anti-Streak Koruması
| Kademe | Varsayılan Şans (`ChancePercent`) | Normal Loot Çarpanı | Yiyecek | Deri / İlişkili Et *(Evre 1+)* | Ana İlerleme Malzemesi | Yardımcı Malzeme | Tahta / Plastik |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Kademe 1** | `%5.0` | `5x` | `+5` | — | `+1..2` | `+1` | `+2` / `+3` |
| **Kademe 2** | `%3.0` | `7x` | `+5` | `+2` / `+3` | `+2..3` | `+1..2` | `+3` / `+5` |
| **Kademe 3** | `%1.0` | `10x` | `+8` | `+5` / `+5` | `+5..8` | `+2..4` | `+5` / `+8` |

- **Güvenli Yüzde Ayrıştırıcı (`ChancePercent`):** Hem nokta (`5.0`) hem Türkçe virgül (`0,5`) hem `%` işareti (`3%`) güvenle ayrıştırılır; `TomlTypeConverter` kaynaklı yanlışlıkla `%100` tetiklenme hatası oluşmaz.
- **Anti-Streak Soğuma (`MinBarrelsBetweenTriggers = 3`):** Bir bonus tetiklendikten sonraki `3` varilde tekrar tetiklenmez (arka arkaya patlama hissini önler; `0` yapılarak kapatılabilir).
- **Tek-Slot Taşmasız Dağıtım (`SafeInventoryGranter`):** Çarpılan veya ekstra eklenen eşyalar eşyanın `StackSize` sınırına göre otomatik dilimlenerek envanter slotlarına güvenle yerleştirilir; tek bir boş slotun stack limitini aşması önlenir.
- **Çok Tıklı Kanal (`PickupChanneling`) Oturum Koruması:** Ada kasaları gibi basılı tutularak parça parça açılan konteynerlerde ilk etkileşimde tek bir oturum zarı atılır; `E` bırakılıp tekrar basılsa bile aynı oturum sonucu korunur ve konteyner tamamen boşaltıldığında bonuslar yalnızca bir kez verilir.
- **İzole PRNG (`SystemRandomSource`) ve Telemetri:** Oyun içi rastgelelikle çakışmaz; `LogEveryBarrelRoll = true` açıldığında her varilin `roll` değerini ve gerçekleşen oturum oranını loglar.
- **Oyun İçi Sohbet Bildirimi ve Komutlar:** Bonus tetiklendiğinde ve yeni evre açıldığında yerel sohbette renkli özet gösterir. Sohbet komutları:
  - `/barrelstats` — Aktif evreyi ve oturum istatistiklerini gösterir.
  - `/barrelstats test` — Gerçek sayacı ve envanteri bozmadan bellek içi `1000` varil simülasyonu çalıştırır.
  - `/barrelstats reset` — Oturum varil istatistiklerini sıfırlar.
- **Sahne Geçişi Yaşam Döngüsü Koruması:** `HideFlags.HideAndDontSave` ve `GameManager.IsQuittingApplication` kontrolü ile dünya/sahne değişimlerinde Harmony yamaları aktif tutulur.

### 2. Öğrenim & İlerleme Tabanlı 5 Evreli Seviyelendirme
`Inventory_ResearchTable` (araştırılan öğeler + öğrenilen tarifler), `CraftingMenu` ve `NoteBook.unlockedChunkPointType` verilerinden aktif evreyi otomatik tespit eder:

| Evre | Adı | Örnek Açılış Kilometre Taşları | Yiyecek Havuzu | Ana Malzeme Havuzu | Yardımcı Malzeme Havuzu |
| :---: | :--- | :--- | :--- | :--- | :--- |
| **Evre 0** | **Erken Sal** | Başlangıç seviyesi | `Cooked_Potato`, `Cooked_Beet` | `Scrap`, `Rope`, `Nail` | `Thatch`, `Stone` |
| **Evre 1** | **Fırın ve Metal** | `Smelter`, `CookingPot`, `MetalIngot`, `Glass` | `Cooked_Potato`, `Cooked_Beet`, `Cooked_GenericMeat` | `MetalIngot`, `MetalOre` | `Glass`, `VineGoo`, `Bolt`, `Hinge`, `Clay`, `Sand` |
| **Evre 2** | **Navigasyon ve Bakır** | `Reciever`, `MotorWheel`, `CopperIngot`, `Vasagatan`, `Balboa` | `Cooked_GenericMeat`, `Cooked_Salmon`, `Cooked_Catfish` | `CopperIngot`, `MetalIngot` | `CircuitBoard`, `Battery`, `Arrow_Metal`, `Wool` |
| **Evre 3** | **Biyoyakıt ve Endüstri** | `BiofuelExtractor`, `Recycler`, `BioFuel`, `CaravanIsland`, `Tangaroa` | `Claybowl_VegetableSoup`, `Claybowl_HeartyStew`, `Cooked_Shark` | `BioFuel`, `CopperIngot`, `MetalIngot` | `HoneyComb`, `ExplosivePowder`, `TrashCube`, `CircuitBoard`, `Dirt` |
| **Evre 4** | **Titanyum ve Elektrik** | `Smelter_Electric`, `BatteryCharger`, `TitaniumIngot`, `VarunaPoint`, `Temperance`, `Utopia` | `ClayPlate_BBQ`, `ClayPlate_SharkDinner`, `Claybowl_HeartyStew` | `TitaniumIngot`, `TitaniumOre`, `BioFuel` | `Battery_Advanced`, `Arrow_Titanium`, `CircuitBoard`, `ExplosivePowder`, `TrashCube` |

> **Önemli Oyun Tasarımı Notları:**
> - `RequireItemUnlockedForSpecialGrants = true` ile aynı evrede henüz araştırılmamış/önkoşulu açılmamış özel eşyalar erken düşmez; güvenli temel havuza düşülür.
> - Plan (`Blueprint_*`), yemek tarifi (`Recipe_*`) ve şapka gibi istiflenemeyen (`StackSize = 1`) eşyalar varsayılan olarak `1` adet kalır (`MultiplyNonStackableItems = false`).
> - Atılmış eşya kutuları (`Pickup_DropBox`), patlayıcı variller (`ExplosiveBarrel`), tüccar/pazar kasaları ve hikâye kasaları (`Briefcase`, `Safe`) hariç tutulur.

## Multiplayer ve Platform Eşliği

- `PickupObjectManager.RemovePickupItem` toplama işlemini yalnızca toplayan oyuncunun yerel istemcisinde (`IsLocalPlayer`) `Pickup.AddItemToInventory` çağrısına yönlendirir.
- `Inventory_ResearchTable` ve `NoteBook` ilerleme verileri Raft tarafından Host ↔ Client arasında zaten senkronlandığı için ekstra ağ paketi ve desync riski olmadan çalışır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg`)

- `[General]`: `Enabled`, `LogBonusTriggers`, `LogEveryBarrelRoll`, `MultiplyNonStackableItems`, `MaxSingleGrantAmount`, `MinBarrelsBetweenTriggers`
- `[Feedback]`: `ShowInGameChatNotification`, `ShowStageUnlockNotification`, `BroadcastLegendaryToParty`
- `[Scope]`: `IncludeFloatingBarrels`, `IncludeFloatingCrates`, `IncludeLandmarkCrates`, `ExtraBarrelNamePatterns`, konteyner şans çarpanları (`FloatingBarrelChanceMultiplier`, `FloatingCrateChanceMultiplier`, `LandmarkCrateChanceMultiplier`)
- `[Progression]`: `EnableProgressionScaling`, `ProgressionMode` (`Hybrid`/`ResearchOnly`/`StoryOnly`), `ManualStageOverride` (`-1..4`), `RequireItemUnlockedForSpecialGrants`, `AllowLearnedCountFallback`, `CreativeModeStage`
- `[Tier1_5x]`, `[Tier2_7x]`, `[Tier3_10x]`: `ChancePercent`, `Multiplier` ve miktar aralıkları
- `[Stage0_EarlyRaft]` .. `[Stage4_TitaniumElectric]`: Her evreye özel `FoodPool`, `PrimaryMaterialPool`, `SecondaryMaterialPool`, `LeatherMeatPairs`
- `[Pools]`: `EnableProgressionScaling = false` olduğunda klasik `v1.0.0` havuz ayarları
