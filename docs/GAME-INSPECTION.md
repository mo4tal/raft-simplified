# Raft Oyun Teknik İncelemesi (`GAME-INSPECTION.md`)

Bu rapor, yerel Steam Raft kurulumu (`~/.local/share/Steam/steamapps/common/Raft`) ve `Raft_Data/Managed/Assembly-CSharp.dll` dosyasının `scripts/inspect-raft.py` (ECMA-335 PE/CLI metadata okuyucu) ile doğrudan incelenmesiyle üretilmiştir. Tüm sınıf, alan ve metod adları gerçek ikili dosyadan doğrulanmıştır.

> **Not:** Oyuna güncelleme geldikçe `python3 scripts/inspect-raft.py summary` ve `python3 scripts/doctor.py` çalıştırılarak bu belgedeki Build ID ve sınıf haritası güncellenmelidir.

---

## 1. Yerel Kurulum ve Çalışma Zamanı Özeti

| Özellik | Doğrulanan Değer |
| :--- | :--- |
| Steam AppID | `648800` |
| Steam Build ID | `22312909` |
| Unity Motor Sürümü | `2021.3.45f2 (88f88f591b2e)` |
| Scripting Backend | Mono (`MonoBleedingEdge`, IL2CPP değil) |
| Managed DLL Sayısı | `151` (`Raft_Data/Managed/*.dll`) |
| `netstandard.dll` Sürümü | `2.1.0.0` → Mod derleme hedefi: **`netstandard2.1`** |
| `Assembly-CSharp.dll` CLI Sürümü | `v4.0.30319` (3,211,776 bayt) |
| Toplam Metadata | `3,033` TypeDef (`2,742` kullanıcı tipi), `15,810` alan, `18,176` metod |
| Yerel Proton AppData | `~/.local/share/Steam/steamapps/compatdata/648800/pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft/` |
| Windows AppData (Karşılığı) | `%USERPROFILE%\AppData\LocalLow\Redbeet Interactive\Raft\` |

---

## 2. Çekirdek Alt Sistemler ve Sınıf Haritası

### 2.1. Loot, Varil, Kasa, Kanca ve Toplama Ağı

| Sınıf | Rolü | Öne Çıkan Alanlar / Metodlar |
| :--- | :--- | :--- |
| `PickupItem` | Denizde yüzen veya dünyada bulunan toplanabilir nesne (varil, kasa, tahta, plastik vb.) | Alanlar: `pickupItemType`, `pickupTerm`, `yieldHandler`, `itemInstance`, `networkID`, `dropper`, `specificPickups`, `isDropped` · Metodlar: `Start()`, `GetPickupName()` |
| `PickupItemType` | Toplanabilir nesne türü enum'u | 6 alan |
| `Pickup` | Oyuncunun elle/etkileşimle toplama kontrolcüsü | Alanlar: `playerInventory`, `playerNetwork`, `pickupItem` · Metodlar: `PickupItemByType()`, `AddItemToInventory()`, `PickupItem()`, `PickupItemNet()` |
| `RandomDropper` | Varil/kasa gibi nesnelerin rastgele eşya üreticisi | Alanlar: `randomDropperAsset`, `amountOfItems` · Metodlar: `GetRandomItems()`, `GetRandomItem()`, `DebugLogLoot()` |
| `SO_RandomDropper` | ScriptableObject tabanlı rastgele loot tablosu | Alanlar: `randomizer` · Metodlar: `GetRandomItems()`, `GetRandomItem()` |
| `YieldHandler` | Kaynak/loot verimi yönetimi | Alanlar: `yieldAsset`, `yield`, `OnYieldRemoved` · Metodlar: `CollectYield()`, `RemoveYield()`, `ResetYield()` |
| `Hook` | Kanca fırlatma ve çekme mantığı | Alanlar: `hookItemCollector`, `pullSpeed`, `currentGatherItem`, `playerNetwork` · Metodlar: `OnTrow()`, `OnHitWater()`, `ResetHookToPlayer()` |
| `ItemCollector` | Toplama ağı (Collection Net) ve kanca toplayıcısı | Alanlar: `collectedItems`, `maxNumberOfItems`, `playerControlled`, `network` · Metodlar: `CollectItem()`, `AddCollectedItemsToPlayer()`, `RestoreFloatingItemsInCollector()` |
| `PickupObjectManager` | Ağ üzerinden toplanabilir nesne spawn/silme ve drop yönetimi | Metodlar: `RemovePickupItemNetwork()`, `RemovePickupItem()`, `DropItem()`, `SpawnDropItem()` |

### 2.2. Eşya Kataloğu ve Envanter

| Sınıf | Rolü | Öne Çıkan Alanlar / Metodlar |
| :--- | :--- | :--- |
| `ItemManager` | Oyundaki tüm eşyaların (`Item_Base`) merkezi statik kataloğu | Alanlar: `allAvailableItems`, `ItemsLoaded` · Metodlar: `GetItemByName()`, `GetItemByIndex()`, `GetItemByNameContains()`, `UniqueNameToIndex()`, `GetAllItems()` |
| `Item_Base` | Tekil eşya tanımı (benzersiz ad, indeks, kullanım, tarif, yığın vb.) | Alanlar: `uniqueName`, `uniqueIndex`, `maxUses`, `settings_Inventory`, `settings_cookable`, `settings_buildable` · Metodlar: `get_UniqueName()`, `get_UniqueIndex()` |
| `Inventory` | Oyuncu ve sandık envanter yönetimi | Alanlar: `allSlots`, `secondInventory`, `localPlayerInventory` · Metodlar: `AddItem()` (3 overload), `RemoveItem()`, `Sort()`, `SortPlayerInventoryIntoStorage()` |
| `Slot` | Tekil envanter yuvası | 11 alan, 26 metod |

### 2.3. Multiplayer ve Ağ Mimarisi

| Sınıf | Rolü | Öne Çıkan Alanlar / Metodlar |
| :--- | :--- | :--- |
| `Raft_Network` | Ana ağ yöneticisi (Host/Client durumu, Steam bağlantıları, sahne ve dünya senkronizasyonu) | Alanlar: `isHost`, `hostID`, `localPlayer`, `remoteUsers`, `networkIDManager`, `InMenuScene`, `WorldHasBeenRecieved` |
| `Network_Player` | Oyuncu ağı, yerel/uzak oyuncu ayrımı ve alt bileşen referansları | Alanlar: `isLocalPlayer`, `network`, `steamID`, `inventory`, `pickupScript`, `stats`, `blockCreator`, `storageManager`, `playerEquipment` |
| `PickupItem_Networked` | Ağ senkronlu dünya etkileşim nesneleri (türevleri: `DigPile`, `Channeling`, `ChangeMesh`, `SeparateModel`, `CaravanRocket`) | 10 alan, 5 metod |
| `Message_*` | Ağ paket sınıfları (`187` ilgili ağ/mesaj tipi mevcut) | Detaylı arama: `python3 scripts/inspect-raft.py types -q "^Message_"` |

### 2.4. Diğer Modlanabilir Oyun Alt Sistemleri

`Assembly-CSharp.dll` içinde hızlı giriş noktaları:
- **Pişirme:** `CookingStand`, `CookingStand_Electric`
- **Ada & Dünya:** `Landmark`, `LandmarkEntitySpawner`, `LandmarkItem*`
- **Yapay Zeka & Yaratıklar:** `AI_StateMachine`, `AI_StateMachine_Shark`, `AI_NetworkBehaviour`, `AI_NetworkBehaviour_Domestic`

### 2.5. Doğrulanmış Varil/Kasa Loot Akışı ve Eşya Kimlikleri (`ilspycmd` Doğrulaması)

- **Tekilleşmiş Toplama Hattı:**
  - Elle toplama (`Pickup.PickupItem`), kanca (`Hook.hookItemCollector`) ve toplama ağı (`ItemCollector.ClearCollectedItems`) yollarının tamamı `PickupObjectManager.RemovePickupItem(pickupNetwork, pickupPlayerID)` metoduna yakınsar.
  - Bu metod yalnızca toplayan oyuncunun yerel istemcisinde (`playerFromID.IsLocalPlayer`) `playerFromID.PickupScript.AddItemToInventory(pickupNetwork.PickupItem)` çağırır.
  - `Pickup.AddItemToInventory` sırasıyla `itemInstance` (atılmış tekil eşya), `yieldHandler.Yield` (`playerInventory.AddItem(cost.item.UniqueName, cost.amount)`), `dropper.GetRandomItems()` (`playerInventory.AddItem(item.UniqueName, 1)`) ve `specificPickups` (`Blueprint`, `CookingTableRecipe`, `MysteryPackage`) akışlarını yürütür.
- **Varil ve Kasa Varlıkları (`sharedassets1.assets` & sahneler):**
  - Yüzen varil: `Pickup_Floating_Barrel` (`Item/Barrel`, `Dropper_FloatingBarrel`, `ItemYield_Pickup_Floating_Barrel`)
  - Yüzen kasa: `Pickup_Floating_Box` (`Item/Crate`, `ItemYield_Pickup_Floating_Box`)
  - Ada/sal kasaları: `Pickup_Landmark_LandmarkCrateFood`, `LandmarkCrateMetal`, `LandmarkCrateMountain`, `LandmarkCrateRadioTower*`, `LandmarkCrateRaft`, `LandmarkCrateWood`
  - **Hariç tutulması gerekenler:** `Pickup_DropBox` (atılan eşya kutusu), `Game/ExplosiveBarrel`, `Pickup_Landmark_MarketGood_*`, `LandmarkCrate_Treasure_Briefcase`, `LandmarkCrate_Treasure_Safe`
- **Doğrulanmış `Item_Base.UniqueName` Değerleri (`sharedassets0.assets` & `Assembly-CSharp.dll`):**
  - Pişmiş sebzeler: `Cooked_Potato`, `Cooked_Beet`
  - Deri & yün: `Leather` (oyundaki tek deri eşyası), `Wool` (lama yünü)
  - Pişmemiş etler: `Raw_GenericMeat` (kara hayvanı/deri kaynağı genel eti), `Raw_Drumstick` (kuş/martı), `Raw_Shark`, balıklar (`Raw_Herring`, `Raw_Mackerel`, `Raw_Pomfret`, `Raw_Salmon`, `Raw_Tilapia`, `Raw_Catfish`)
  - Temel malzemeler: `MetalIngot`, `Plank`, `Plastic`
  - İstiflenebilirlik kontrolü: `Item_Base.settings_Inventory.Stackable` (`StackSize > 1`). Plan (`Blueprint_*`), tarif (`Recipe_*`) ve şapka gibi eşyalar `Stackable == false` döner.

### 2.6. Doğrulanmış İlerleme, Araştırma, Hikâye ve Sohbet API'leri (`ilspycmd` Doğrulaması)

- **Araştırma Masası ve Tarif Öğrenimi (`Inventory_ResearchTable`, `ResearchMenuItem`, `ItemInstance_Recipe`, `RGD_ResearchTableWorld`):**
  - Dünya genelindeki araştırılan hammaddeler `Inventory_ResearchTable.GetResearchedItems()` (`List<Item_Base>`), öğrenilmiş tarifler ise `Inventory_ResearchTable.GetMenuItems()` (`ResearchMenuItem.Learned` + `ResearchMenuItem.GetItem()`) ve `CraftingMenu.AllRecipes` (`Item_Base.settings_recipe.Learned`, `LearnedFromBeginning`) üzerinden okunur.
  - `Inventory_ResearchTable` örneği oyun içi sahnede `ComponentManager<Inventory_ResearchTable>.Value` üzerinden erişilebilir (`GameObject.FindWithTag("InventoryParent").GetComponentInChildren<Inventory_ResearchTable>(includeInactive: true)`).
  - Tüm veriler `RGD_ResearchTableWorld` ile kaydedilir ve `Research()`, `LearnItem()`, `ResearchBlueprint()` çağrıları Host ↔ Client arasında ağ senkronludur.
  - Creative / serbest mod kontrolü: `GameModeValueManager.GetCurrentGameModeValue().playerSpecificVariables.learnAllRecipiesAtStart`.
- **Hikâye ve Not Defteri İlerlemesi (`NoteBook`, `ChunkPointType`):**
  - `NoteBook.unlockedChunkPointType` (`static List<ChunkPointType>`) kilidi açılan frekans ve hikâye adalarını tutar (`Landmark_RadioTower`, `Landmark_Vasagatan`, `Landmark_Balboa`, `Landmark_CaravanIsland`, `Landmark_Tangaroa`, `Landmark_VarunaPoint`, `Landmark_Temperance`, `Landmark_Utopia`) ve `NoteBook.UnlockFrequency(ChunkPointType)` ile güncellenir.
- **Oyun İçi Sohbet Bildirimi (`ChatManager`, `ChatTextFieldController`):**
  - Yerel bildirim: `ComponentManager<ChatManager>.Value.chatFieldController.CreateLocalChatMessage(string)` (Unity rich-text `<color=...>` destekli).
  - Parti yayını: `ChatManager.SendChatMessage(string, Network_UserId)`.
- **Evre 0–4 Doğrulanmış `Item_Base.UniqueName` Öğeleri (`sharedassets0.assets`):**
  - Evre 0 (Erken Sal): `Plank`, `Plastic`, `Scrap`, `Rope`, `Nail`, `Thatch`, `Stone`, `Cooked_Potato`, `Cooked_Beet`.
  - Evre 1 (Fırın & Metal): `MetalIngot`, `MetalOre`, `Glass`, `VineGoo`, `Bolt`, `Hinge`, `Clay`, `Sand`, `Leather`, `Raw_GenericMeat`, `Cooked_GenericMeat`.
  - Evre 2 (Navigasyon & Bakır): `CopperIngot`, `CopperOre`, `CircuitBoard`, `Battery`, `Arrow_Metal`, `Wool`, `Cooked_Salmon`, `Cooked_Catfish`.
  - Evre 3 (Biyoyakıt & Endüstri): `BioFuel`, `HoneyComb`, `ExplosivePowder`, `ExplosiveGoo`, `TrashCube`, `Dirt`, `Claybowl_VegetableSoup`, `Claybowl_HeartyStew`, `Cooked_Shark`.
  - Evre 4 (Titanyum & Elektrik): `TitaniumIngot`, `TitaniumOre`, `Battery_Advanced`, `Arrow_Titanium`, `ClayPlate_BBQ`, `ClayPlate_SharkDinner`.
  - Kilometre taşı yapı/araç kimlikleri: `Placeable_CookingStand_Smelter`, `Placeable_CookingPot`, `Hook_Scrap`, `Placeable_Reciever`, `Placeable_Reciever_Antenna`, `Placeable_MotorWheel`, `Placeable_SteeringWheel`, `Placeable_Storage_Large`, `Placeable_BiofuelExtractor`, `Placeable_Recycler`, `Placeable_WaterTank`, `Placeable_Juicer`, `Placeable_ZiplineBase`, `Placeable_CookingStand_Smelter_Electric`, `Placeable_BatteryCharger`, `Placeable_Electric_Purifier`, `Placeable_CookingStand_Food_Electric`, `Placeable_WindTurbine`, `Placeable_BiofuelExtractor_Advanced`, `Hook_Titanium`, `Arrow_Titanium`.

### 2.7. Doğrulanmış Stack Limiti, Katalog Yükleme ve Slot Serileştirme (`ilspycmd` Doğrulaması)

- **`ItemInstance_Inventory` & `ItemManager`:**
  - `ItemInstance_Inventory.stackSize` (`private int`, `StackSize => stackSize`, `Stackable => StackSize > 1`).
  - `ItemInstance` kurulumda ve `Clone()` sırasında `itemBase.settings_Inventory.Clone()` kopyalar; oyun açılışında tüm eşya tanımları `ItemManager.PreloadAllItems()` (`IEnumerator`) veya `ItemManager.LoadAllItems()` (`private static void`) içinde `Resources.LoadAll<Item_Base>("IItems")` üzerinden yüklenir (`ItemManager.ItemsLoaded`).
- **`Slot` & `RGD_Slot`:**
  - `Slot.StackIsFull()` yuva doluluğunu `itemInstance.Amount >= itemInstance.settings_Inventory.StackSize` ile kontrol eder; `Inventory.AddItemRepetetivly()` yeni slota geçmeden önce `slot.StackIsFull()` kullanır.
  - `RGD_Slot.itemAmount` tipi `short` (`Int16`, maks `32767`) olduğundan yığın limitleri `<= 9999` (varsayılan tavan `250`) tutulduğunda kayıt/ağ paketlerinde taşma riski yoktur.
- **Güvenli Koruma Alanları:**
  - `EquipSlotType` (`ItemInstance_Equipment.EquipType != EquipSlotType.None`), `ItemInstance_Recipe.IsBlueprint`, `Item_Base.MaxUses > 1` (çoklu kullanım/dayanıklılık) ve `StackSize <= 1` olan tüm eşyalar korunmalıdır.

### 2.8. `PickupChanneling`, Boş Slot Taşması ve `BepInEx` Yaşam Döngüsü (`ilspycmd` Doğrulaması)

- **Çok Tıklı Toplama (`PickupChanneling`):**
  - Alanlar: `itemsTakenPerTick` (`private int`, varsayılan `1`), `collectLastYieldFromPickupScript` (`private bool`), `forcePickupLastYield` (`private bool`), `pickupItem` (`public PickupItem`).
  - `RemoveYield(Network_Player player)` yerel oyuncuda (`player.IsLocalPlayer`) `ItemsRemaining > 1` veya `!collectLastYieldFromPickupScript` durumunda doğrudan `YieldHandler.CollectYield(player)` çağırır; yalnızca son tikte ve `collectLastYieldFromPickupScript == true` iken `RemoveLastObject(player, forcePickupLastYield)` üzerinden `player.PickupScript.PickupItemByType(pickupItem, forcePickup)` yoluna geçer.
  - Ağ senkronizasyonu `Message_PickupChannel` ve `HandleNetworkMessageDeserialze` ile yürütülür; ada kasaları birden fazla `E` basılı tutma veya yarıda bırakma döngüsü yaşayabildiğinden `pickupItem.GetInstanceID()` tabanlı oturum takibi gerektirir.
- **`Inventory.AddItem(string uniqueItemName, int amount)` Boş Slot Davranışı:**
  - `FindSuitableSlot(itemByName)` boş bir yuva (`slot.IsEmpty`) bulduğunda `Inventory.AddItem` doğrudan `slot.SetItem(itemByName, amount)` çağırır ve `amount` değerini `StackSize` dilimlerine bölmez (`AddItemRepetetivly` yalnızca dolu slot üzerine ekleme dalında çalışır).
  - Bu nedenle tek çağrıda `StackSize` üstü miktar verildiğinde (örneğin `60` adet, `StackSize = 50`) tek slotta taşma oluşmaması için miktarın `StackSize` sınırına göre parçalı gönderilmesi gerekir.
- **`BepInEx` `Application..cctor` & `HideManagerGameObject`:**
  - Unity `2021.3.45f2` sahne geçişlerinde (`MainMenu` ↔ `Game`) `BepInEx` yönetici `GameObject`inin sahne temizliğiyle yok edilip `OnDestroy` tetiklemesini önlemek için `BepInEx/config/BepInEx.cfg` içinde `[Chainloader] HideManagerGameObject = true` ayarlanmalıdır.
  - Ek savunma katmanı olarak eklenti `Plugin.Awake()` içinde `HideFlags.HideAndDontSave` uygulanmalı ve `OnDestroy()` içinde `GameManager.IsQuittingApplication` kontrolü yapılmadan Harmony yamaları kaldırılmamalıdır.

### 2.9. Bildirim Havuzu (`InventoryPickup`), Blok Zırhı (`Block` / `AI_State_Attack_Block_Shark`) ve Envanter Sıralama (`ilspycmd` Doğrulaması)

- **Eşya Kazanım Bildirimi (`InventoryPickup` & `InventoryPickupMenuItem`):**
  - `PlayerInventory.AddItem` her çağrıda `inventoryPickup.ShowItem(uniqueItemName, amount)` tetikler; `Pickup.AddItemToInventory` içinde `RandomDropper.GetRandomItems()` eşyaları tek tek `AddItem(name, 1)` döngüsüyle eklediğinden vanilla oyunda peş peşe `+1` satırları oluşur.
  - `InventoryPickup.items` (`private List<InventoryPickupMenuItem>`) havuzundaki aktif (`activeInHierarchy`) ve henüz solmamış (`canvasGroup.alpha >= 0.08f`) aynı eşya satırı üzerinde `CancelInvoke("StartFade")` + `SetItem(item, mergedTotal)` çağrılarak tüm loot kaynaklarında tek satırda `+N` birleştirmesi sağlanır.
- **Zırhlı ve Sağlam Sal Zeminleri (`Block`, `Block_Foundation`, `FoundationArmor`, `AI_State_Attack_Block_Shark`, `RGD_Block`):**
  - `Block_Foundation.Reinforced` (`FoundationArmor`) metal zırh durumunu tutar; `UniqueIndex` `382` (`Foundation_Tier3`), `383`/`387` (`Foundation_Triangular_Tier3`) ve `503` (`CollectionNet` gelişmiş ağ) güçlendirilmiş zemin bloklarıdır.
  - `RGD_Block.BlockMaxHealth` değeri kayıt dosyasına serileştirildiğinden `MaxHealth` değerini kalıcı çarpmak yerine `Block.Damage(int damage)` üzerinde kesirli hasar biriktirici (`incomingDamage / 2.0f + carry`) kullanmak hem tek sayılı köpekbalığı ısırıklarında (`5` hasar → `2, 3, 2, 3...` → `100` HP için tam `40` ısırık = `2.000x` efektif can) sıfır yuvarlama kayması sağlar hem de `.rgd` kayıt dosyalarını %100 vanilla uyumlu tutar.
- **Oyuncu Envanteri Sıralama Güvenliği (`Inventory.Sort()` vs `PlayerInventory.Clear()`):**
  - Vanilla `Inventory.Sort()` içeride `Clear()` çağırdığı ve `PlayerInventory.Clear()` kuşanılmış tüm `equipSlots` (sırt çantası, zırh, palet, kafa lambası) yuvalarını sıfırladığı için `PlayerInventory` üzerinde doğrudan `Sort()` **çağrılmamalıdır**.
  - Bunun yerine `Storage_Small.inventoryPrefab` üzerindeki `sortButton` prefab'ı `PlayerInventory` üzerine klonlanıp `onClick` dinleyicisi sıfırlanarak yalnızca aktif (`slot.active && slot.gameObject.activeSelf`) çanta yuvalarını düzenleyen, `equipSlots` ve `Hotbar` dizilimini koruyan sıfır kayıplı sıralama motoruna bağlanır.
- **Oyun İçi Font Atlası, Dinamik SDF Yedeği ve ASCII Geri Dönüşü:**
  - Vanilla `ChineseRocks` başlık fontu statik bir ALL-CAPS Western bitmap fontudur (küçük harfleri büyük harfe eşler, `(` `)` parantezlerini `[` `]` olarak çizer ve `FontStyle.Bold` + `Outline` ile küçük puntolarda bulanıklaşır); varsayılan `ChatMessagePanel.chatText` ve UI font atlaslarında da Türkçe özel glifler (`ç, ğ, ı, İ, ö, ş, ü`) eksiktir.
  - `TurkishLocalization` yüklendiğinde `RaftTurkishFallback_DynamicSDF` (`GlyphRenderMode.SDFAA`, `AtlasPopulationMode.Dynamic`) varlığını `TMP_Settings.fallbackFontAssets` listesine bağlar; sohbete mesaj yazan diğer modlar `com.mo4tal.raft.turkish-localization` ve font glif desteğini çalışma zamanında denetleyip Türkçe aktifse doğal Unicode, değilse kutu (`□`) üretmeyen ASCII geri dönüşü kullanır.

### 2.10. `I2.Loc` Yerelleştirme Mimarisi, Kültür Güvenliği ve Font Motoru (`TurkishLocalization` Doğrulaması)

- **`I2.Loc.LocalizationManager` & `LanguageSourceData`:**
  - `Raft_Data/resources.assets` içindeki `I2Languages` varlığı tüm UI, menü, ayar, HUD (`Game/*`), eşya (`Item/*` — `Ad@Açıklama` biçiminde `305` kayıt), yapı bloğu (`Block/*` + `Blcok/Shelf_Wood` yazım hatalı vanilla anahtarı dahil `238` kayıt) ve Not Defteri (`Story/*` — `87` sayfa) metinlerini tutar (`1.179` dolu terim).
  - Doğrulanan kancalar:
    - `LocalizationManager.EnableChangingCultureInfo(bool bEnable)` (`Prefix` ile `false` zorlanır): `I2.Loc`'un veya modun `CultureInfo.CurrentCulture` değerini `tr-TR` veya `InvariantCulture` olarak değiştirmesi engellenir; böylece Unity/oyun kodundaki `"I".ToLower()` sabit aramaları ve yerel sayı/tarih biçimlendirmesi hiçbir işletim sistemi dilinde bozulmaz.
    - `LocalizationManager.UpdateSources()`, `TryGetTranslation(string, out string, bool, int, bool, bool, GameObject, string)` (8 parametreli imza) ve `ApplyLocalizationParams(ref string, GameObject, bool)`.
    - `ItemManager.LoadAllItems()` ve `Settings.Start()` (`Ayarlar -> Genel -> Dil` açılır listesine `Türkçe` (`tr`) seçeneğini doğal olarak bağlar).
- **`I2.Loc.Localize` Bayat Referans (`CurrentLocalizeComponent`) Tuzağı:**
  - Vanilla `Localize.OnLocalize(bool Force)` metodu `!FindTarget()` durumunda erken dönerken statik `Localize.CurrentLocalizeComponent` alanını `null` yapmaz.
  - Bu nedenle `ApplyLocalizationParams` sonrası `tr-TR` başlık büyütme (`PrimaryTermModifier.ToUpper` / `ToTitle` → `i -> İ`, `ı -> I`) yalnızca `root != null && ReferenceEquals(root, Localize.CurrentLocalizeComponent.gameObject)` doğrulandığında uygulanmalı ve `Localize.OnLocalize` üzerine eklenen `[HarmonyFinalizer]` ile `CurrentLocalizeComponent = null` temizliği garanti edilmelidir.
- **Aktif Dile Bağlı Klasik `UnityEngine.UI.Text` Font Yükseltme ve Geri Yükleme:**
  - Raft'ın paketinde dinamik Unicode `NotoSemiCondensedRussianRegular` / `Bold` ve `NotoSans-ExtraCondensedSemiBold SDF` fontları yer alır.
  - Klasik `Text.OnEnable` üzerindeki font yükseltmesi yalnızca Türkçe aktifken (`IsTurkishCurrentlyActive()`) çalıştırılmalı ve `InstanceID -> orijinal Font` haritasında tutularak `Insert` veya Ayarlar menüsünden başka dile geçildiğinde orijinal `ChineseRocks` / `calibrib` fontları geri yüklenmelidir.

### 2.11. Yaratık Yaşam Döngüsü, `Seagull` Ayrımı ve `WorldHasBeenRecieved` Yarışı (`MobHealthBar` Doğrulaması)

- **İki Ayrı Yaratık Hiyerarşisi (`AI_NetworkBehaviour` vs `Seagull`):**
  - Kara/deniz düşmanları, evcil hayvanlar (`AI_NetworkBehaviour_Domestic`) ve Boss yaratıklar `AI_NetworkBehaviour` (`AI_NetworkBehaviourType` enum `0..47`) taban sınıfından türer ve can değerini `networkEntity.stat_health` (`Stat_Health`) üzerinde tutar (dekoratif/sürü tipleri hariç tutulur).
  - Martılar (`Seagull`) ise `AI_NetworkBehaviour` sınıfından **türemez**; kendi `Seagull` yaşam döngüsü (`Start` / `OnDestroy`) ve `Network_Entity` bileşeni üzerinden ayrıca izlenmelidir.
- **Host & Client Hasar Bildirimi (`Network_Entity.Damage`):**
  - `AI_NetworkBehaviour` (`Start`, `Initialize`, `OnRestoreFinished`, `OnDestroy`), `Seagull` (`Start`, `OnDestroy`) ve `Network_Entity.Damage` kancaları birleştirildiğinde `Update`/`LateUpdate` içinde hiçbir `FindObjectsOfType` veya `GetComponent` çağrısına gerek kalmadan hem Host hem Client'ta anlık can ve gecikmeli hasar izi takip edilir.
- **Dünya Yükleme Sırasında `Raft_Network.WorldHasBeenRecieved` Yarışı:**
  - Ek sahne ve ada (`Landmark`) yüklemeleri veya Client dünya anlık görüntüsü serileştirmesi sırasında `AI_NetworkBehaviour.Start` kancaları `Raft_Network.WorldHasBeenRecieved` bayrağı `true` olmadan **önce** tetiklenir.
  - HUD kontrolcüsü `!Raft_Network.WorldHasBeenRecieved` iken yalnızca barları gizlemeli (`HideAllWidgetsImmediate`), kayıt defterini (`ResetSession`) **temizlememelidir**; oturum sıfırlama yalnızca `Raft_Network.InMenuScene || GameManager.IsLeavingGame` durumunda çalıştırılmalıdır.

### 2.12. Ada Çevre Hasadı Kancaları ve Eski Mod Kusur Analizi (`HarvestEverything` Doğrulaması)

- **Eski `ANZ.HarvestEverything.dll` (`v1.6.0`) Mimarisinde Tespit Edilen 5 Kritik Kusur:**
  1. **`.rgd` Kayıt ve `NetworkIDManager` Bozulması:** Ada nesnelerine çalışma zamanında sahte `LandmarkItem_PickupItem` + `PickupItem_Networked` ekleyip `landmark.landmarkItems` dizisini değiştirdiği ve `SaveAndLoad.GetUniqueObjectIndex()` çağırdığı için `RGD_Landmark` serileştirmesi kirlenir; mod kaldırıldığında veya ayar değiştiğinde kayıt uyuşmazlığı oluşur.
  2. **Co-op Client Kilitlenmesi:** `!Raft_Network.IsHost` kontrolüyle tüm istemci oyuncuları devre dışı bırakır ve istemcilerde var olmayan sentetik `ObjectIndex` kimlikleri yayınlar.
  3. **Fizik ve Yürüme Katmanı Bozulması:** Kayaların, kasaların ve enkazların alt `Collider` bileşenlerinde `tag = "Tree"` ve `layer = vanillaTreeLayer` ezmesi yaparak zemin/engel ışın sorgularını (`LayerMasks`) bozar.
  4. **Hikâye Adası Kilitlenme (Softlock) Riski:** `QuestEventBase`, `QuestInteractable`, `NoteBookNote`, `Pickup_Specific_Blueprint`, `Keypad`, bulmaca, otomat, asansör ve `"MacheteInteract"` görev sarmaşıklarını korumaz.
  5. **Ağır GC Takılması ve Sürekli Balta İmleci:** Her 5 saniyede tüm adalarda `FindObjectsOfType<Landmark>()` + `GetComponentsInChildren<Transform>(true)` taraması çalıştırır ve oyuncu eli boşken bile her karede `CanvasHelper.SetAimSprite(AimSprite.Choppable)` ezer.
- **Temiz Oda (`Clean-Room`) Çözümü ve Doğrulanan Kancalar:**
  - Doğrulanan metod kancaları: `Axe.OnAxeHit()`, `Machete.OnMeleeHit()`, `Shovel.DigDown()`, `Hook.HandleGathering(PickupItem)`, `Landmark.ResetPickups()`, `Landmark.OnRemove()`, `Helper.OnLeaveGame()`, `ChatManager.HandleChatMessageInput(string, Network_UserId)`.
  - Doğrulanan `AccessTools.FieldRefAccess` özel alanları (`9` alan): `Axe.playerNetwork`, `Axe.aimedAtBlock`, `UsableTool.playerNetwork`, `MeleeWeapon.attackRange`, `Shovel.currentTarget`, `Shovel.treasurePointManager`, `UseableItem.isChanellingItem`, `Hook.playerNetwork`, `Hook.personController`.
  - Hiçbir `LandmarkItem` veya `PickupItem_Networked` eklenmez, collider `tag`/`layer` değiştirilmez; kırılan nesneler yerel `SetActive(false)` ile kapatılıp `Landmark.ResetPickups` sırasında orijinal `localScale` ile geri yüklenir ve isteğe bağlı `[RSH|1|BREAK|...]` ASCII protokolüyle co-op oyuncular arasında eşlenir.

### 2.13. Pusula Koordinat Sistemi, `Reciever`, `WorldShiftManager` ve Kısayol Korumaları (`PlayerCompass` Doğrulaması)

- **Kerteriz, Sal Merkezi ve Alıcı (`Handheld_Compass`, `RaftBounds`, `Reciever`):**
  - `Handheld_Compass` incelemesine göre Raft dünya koordinatlarında Kuzey (`0°`) **`+Z`** eksenidir.
  - Sal merkezi `RaftBounds.Center` / `GameManager.raftTransform`, oyuncunun sal üzerinde olup olmadığı `PersonController.HasRaftAsParent` üzerinden okunur.
  - `Reciever.AllRecievers` listesindeki aktif alıcılar `hasSignal`, `HasCorrectAltitude`, `battery.On`, `battery.CanGiveElectricity` ve `GetRecieverRadarDots()` (`Reciever_Dot.targetedByReciever`, `ChunkPoint.worldPosition`, `ChunkPointType` `0..14`) üzerinden sorgulanır.
- **Dünya Kaydırma (`WorldShiftManager.ResetToCenter`):**
  - Raft, kayan nokta hassasiyet kaybını önlemek için oyuncu merkezden uzaklaştığında `WorldShiftManager.ResetToCenter(Vector3 shift)` çağırarak tüm dünyayı kaydırır; dünya uzayında tutulan kişisel işaretleyiciler (`QuickPing`) bu kaydırma vektörüyle telafi edilmelidir.
  - Sahne olayları `Pickup.OnSceneEvent(SceneEvent)` üzerinden güvenli şekilde yakalanır.
- **Vanilla Kısayol ve Arayüz Durumu Korumaları (`Cheat`, `KeybindInterface`, `CanvasHelper`):**
  - `Player.Update` içindeki vanilla `F1–F11` ve `Insert` kısayollarının tamamı `Cheat.UseCheats` kontrolü arkasındadır.
  - Mod kısayolları (`Insert`, `F6`, `F7`, `F8`, `F9`, `F10`, `F11`, `M`) yalnızca `!ChatTextFieldController.IsChatWindowSelected && !KeybindInterface.AssigningKey` durumunda işlenir; HUD görünürlüğü `CanvasHelper.UIState` (`F2` arayüz gizleme), `CanvasHelper.ActiveMenu` ve `Player.LocalPlayerIsDead` durumlarına uyar.
  - Altyazı ve modal örtüşme koruması için `Dialogue_UI.IsShowingDialogue` (alanlar: `subtitleText`, `displayText`, `backgroundImage`, `inputCancel`; `DisplayTextManager.Update()` de aynı statik bayrağı kullanır) ve `SeaChartHudAndModalController.IsMapModalOpen` denetlenir.

### 2.14. Araştırma Masası, Üretim Menüsü, Harita Sisi/Adalar ve Kamera Katmanları (`SeaChart` & `v3.2.0 / v3.3.0` İkili Doğrulamaları)

- **Özel Eşya, `ItemInstance_Equipment` & Araştırma Masası (`ItemManager`, `RGD_ResearchTableWorld`, `ResearchMenuItem`, `Inventory_ResearchTable`, `CraftingMenu`):**
  - `ItemManager.GetAllItems()` her çağrıda koşulsuz olarak `LoadAllItems()` çağırdığı için `LoadAllItems`/`PreloadAllItems` postfix'leri içerisinden `ItemManager.GetAllItems()` çağrılamaz; bunun yerine `allAvailableItems` statik listesi doğrudan okunarak (`_isRegisteringItems` yeniden-giriş kilidiyle) mevcut `Compass` şablonundan klonlanan `SeaChart_Parchment` (`UniqueIndex = 24701`) `CraftingCategory.Navigation` altına kaydedilir. Araştırma Masası tarifi `2x VineGoo + 1x CopperIngot + 2x Feather + 4x Rope` şeklindedir.
  - `ItemInstance_Equipment` içerisindeki ekipman yuvası alanının gerçek adı `slotType`'tır (`equipType` değildir).
  - `Inventory_ResearchTable` içerisinde ham dizinin adı `AvaialableResearchItem` *(vanilla çift `a` yazımı)* olarak tanımlıdır; `availableResearchItems`, `menuItems`, `Inventory_ResearchTable.GetResearchedItems()` (`BingoMenuItem.Bingo()`, `ResearchMenuItem.LearnInstantly()`) ve `SortMenuItems()` ile eşzamanlı senkronize edilir. `CraftingMenu.InitializeRecipes` çalışan tarif sözlüklerini (`Value` / `ValueConsole`) her çağrıda sıfırladığından `SeaChart_Parchment` (`Learned`) kaydı hem `InitializeRecipes` sonrasında hem de `PreloadAllItems` / `CreateMenuItems` / `SetTable` / `Research` / `RGD_ResearchTableWorld.RestoreResearchTableWorld` kancalarında yenilenir.
  - `.rgd` kayıt dosyasını vanilla temizliğinde tutmak için `RGD_ResearchTableWorld(Inventory_ResearchTable)` ctor sonrası `learnedItems` ve `researchedItems` listelerinden `24701` çıkarılır; `ResearchMenuItem.LearnButton` ve `Inventory_ResearchTable.LearnItemNetworked` prefix'leri vanilla `Message_ResearchTable_ResearchOrLearn` paketine sanal indeks sızdırmadan doğrudan `Inventory_ResearchTable.LearnItem(item, ...)` çağırır ve `[RSM|1|LEARN|...]` ile eşler.
  - `CraftingMenu.CraftItem` Prefix'i `selectedRecipeBox.ItemToCraft` ve `playerInventory` üzerinden malzeme düşümünü (`RemoveCostMultipleIncludeSecondaryInventories`) tek seferlik kalıcı harita erişimi (`ChartCrafted`) olarak uygular.
- **Yuva Sayıları, Maliyet Etiketleri ve `I2.Loc` Bileşeni (`TurkishLocalization v1.0.4` Doğrulaması):**
  - Raft `I2.Loc` `Text` bileşeni hedefi `LocalizeTarget_UnityUI_Text` sınıfıdır (`LocalizeTarget_UnityStandard_Text` değildir).
  - `Slot.textComponent`, `Hotbar`, `BingoMenuItem`, `ItemCostBox.costLabel`, `BuildingUI_CostBox.label`, `UI_Cost.amount`, `Inventory.draggingText`, `SelectedRecipeBox.craftAmountText` ve `InventoryPickupMenuItem.amountTextComponent` alanları dar kutu sınırları ve `VerticalWrapMode.Truncate` kullanır; bu metinler dinamik `Noto*` fontuna geçirildiğinde satır yüksekliği taşarak 0 glif kırpılmasına yol açar (`LegacyTextFontPolicy` bu alanları vanilla fontta korur).
- **Kamera Katman Maskeleri ve Modal Giriş İzolasyonu (`LayerMasks`, `Hotbar`, `UsableTool`, `MouseLook`, `Player`):**
  - `LayerMasks.MASK_Default` bitmask (`1 << 0`) değil tamsayı katman indeksi `0`'dır; arazi/ada yüzeyi taramalarında `LayerMasks.MASK_GroundMask*` ile birlikte `(1 << 0)` açıkça dahil edilir ve `Semi3DReliefRenderer` kamerasında `nearClipPlane >= 1.0f` korunur (negatif `nearClipPlane` D3D11/DXVK derinlik tamponunu bozar).
  - Tam ekran harita açıkken giriş sızıntısını kesmek için `MouseLook.Update`, `Hotbar.HandleHotbarSelection`, `Player.Update`, `UsableTool.Update` (`bool` dönüşlü Prefix), `Axe.Update`, `FishingRod.Update`, `BlockCreator.Update` ve `Throwable.HandleLocalClient` kancalanır; açılış/kapanışta `PlayerItemManager.IsBusy` ve `PersonController.IsMovementFree` önceki sahipliği korunur.
- **Adalar, Dünya Kaydırması ve Yarı-3D Kabartma Kamerası (`ChunkManager`, `WorldShiftManager`, `BlockCreator`, `CanvasHelper`):**
  - `ChunkManager.chunkPoints` (`Dictionary<ChunkPointType, List<ChunkPoint>>`) üzerinden keşfedilen ada konumları okunur; `WorldShiftManager.ResetToCenter` sonrası çalışan `ChunkManager.DelayedShift` gecikmesine karşı `0.18s` koruma penceresi uygulanır.
  - 2.5D sal kat planı `BlockCreator.CreateBlock` ve `BlockCreator.RemoveBlock` postfixes ile olay-tabanlı yenilenir.
  - Yarı-3D izometrik kamera (`Semi3DReliefRenderer`), `camera.enabled = false` disipliniyle su/UI katmanlarını dışlayıp yalnızca zamanlayıcı aralığında (`15 Hz`) manuel `Camera.Render()` çalıştırır.
  ### 2.15. Co-op Oyuncu Durumu, Dinamik Gökyüzü/Sal Telemetrisi ve `I2Languages` / Tabela İncelemeleri (`v3.3.0` Doğrulamaları)

- **Oyuncu Baş Üstü Durum, Baygınlık, Taşınma & İsim Etiketi (`Network_Player`, `PlayerStats`, `RessurectComponent`, `BedComponent`, `GeneralSettingsBox`, `ChatTextFieldController`):**
  - `Network_Player` üzerindeki durum alan ve metodları: `visualName`, `characterSettings`, `playerNameTextMesh`, `currentModel`, `steamID`, `get_IsLocalPlayer()`, `get_Stats()`, `get_RessurectComponent()`, `get_BedComponent()`, `get_PlayerScript()`, `SetNameTagVisibility()`, `Serialize_Create()`, `Serialize_Update()`, `Deserialize()`.
  - `PlayerStats` alanları: `stat_hunger`, `stat_thirst`, `stat_BonusHealth`, `stat_oxygen`, `hasDeathPrevention`, `OnDeath`; metodları: `Damage()`, `Consume()`, `SendOnDeath()`, `UpdateUISliders()`, `HandleBonusSlider()`. `Stat_WellBeing.WellBeingLimit` (`0.15f`) kritik çentik eşiği barların %15 çizgisi için referans alınır.
  - `RessurectComponent` (`get_BeingCarried()`, `get_IsCarrying()`, `StartCarryingPlayer()`, `StopCarryingPlayer()`, `PlaceInBed()`) ve `BedComponent` (`get_Sleeping()`, `Sleep()`, `StopSleep()`) ile baygın, taşınan ve uyuyan co-op oyuncuları belirlenir.
  - `GeneralSettingsBox.ShowNameTag` ve `ApplyNameTagSettingToGame()` sayesinde `Network_Player.playerNameTextMesh` görünürlüğü mod/kısayol aç-kapa sonrasında vanilla ayarla senkron geri yüklenir; yeni katılan oyuncular `ChatTextFieldController.CreatePlayerJoinText()` kancasıyla `[RSC|1|REQ]` durum isteği tetikleyebilir (`SetVisualName` / `RetrieveAvatar` çift çağrısına karşı soğuma korumalı).
- **Gökyüzü Saati, Sal Hızı, Ada Türleri & Ahşap Tabela (`AzureSkyController`, `Raft`, `ChunkPointType`, `TextWriterObject`, `I2Languages`):**
  - `UnityEngine.AzureSky.AzureSkyController`: `timeOfDay` (`AzureSkyTimeOfDayComponent.GetTime()`, `setTimeByCurve`, `hourByCurve`), `TimelineGradientTime`, `get_IsDaytime()` alan/özellikleriyle günün saati okunarak `SeaChart` minimap deniz rengi tonlanır.
  - `Raft`: `get_Velocity()`, `get_VelocityDirection()`, `get_IsAnchored()`, `get_Moving()` ve `direction` ile sal sürüklenme vektörü ve çapa durumu okunur; `ChunkPointType` enum değerleri (`Landmark_RadioTower=4`, `Landmark_Vasagatan..Landmark_Utopia=8..14`) adaları ayırt eder.
  - `TextWriterObject`: `private textMesh` (`TMPro.TextMeshPro`), `SetText()`, `SetTextFiltered()`, `SetTextNetworked()` ile ahşap tabelalarda Türkçe dinamik SDF font yedeği desteklenir (`Network_Player.playerNameTextMesh` kapsam dışı bırakılır).
  - `Raft_Data/resources.assets` içindeki `I2Languages` tablosu `1848` `mTerms` girdisi barındırır (`TermType = 0`: `1842` metin girişi, `4` boş İngilizce girdi hariç **`1.838`** aktif terim; `6` diğer girdi varlık/font referansıdır).

### 2.16. `v3.4.0` Envanter Raycaster, Katman Maskesi, Kürek & Co-op Röle Bulguları

- **`Inventory_Player -> BrownBackground` Raycaster'sız Alt-Canvas (`RaftQoL`):**
  - Oyuncu envanterindeki kahverengi arka plan paneli (`Inventory_Player/SlotParent/BrownBackground`) kendi üzerinde `Canvas(overrideSorting = true, sortingOrder = -1)` bileşenine sahiptir ancak **`GraphicRaycaster` bileşeni taşımaz**. Bu alt nesne altına taşınan UI butonları tüm fare tıklamalarını kaybeder.
  - Doğru çözüm: butonun `GraphicRaycaster` taşıyan **`Inventory_Player`** (`_CanvasGame_New` altı) üzerinde tutulup `BrownBackground` sınırlarının `Inventory_Player` yerel uzayına dönüştürülmesi ve klonlanan `highlight` child rect'inin stretch'e çekilmesidir.
- **`Landmark` Kök Bileşenleri, Eksik `LayerMasks` Katmanları & `Shovel.ChannelItem` (`HarvestEverything`):**
  - Ada kök `Landmark` nesnesi kendi üzerinde `PickupItem_Networked`, `ValidTerrainPointGenerator` ve enkaz adalarında `RaftLandmark` taşıdığından sınırsız `GetComponentInParent<T>()` taraması ada üzerindeki tüm alt dekoratif nesneleri yanlışlıkla bloklar; çözüm `Landmark` sınırında duran `InspectBoundedHierarchyCategories` taramasıdır.
  - `LayerMasks.MASK_IgnorePlayer` (`0x000b7e33`) bitmaskı **`Tree` (`15`) ve `Debris` (`27`)** katmanlarını içermez; hasat ışın sorgularında `(1 << 0) | (1 << 15) | (1 << 16) | (1 << 27)` açıkça birleştirilmelidir.
  - `Shovel.ChannelItem()` yalnızca `"Pickup_Shovel"` nesnelerinde `ItemHit = true` döndürür; `currentTarget == null` iken `base.ChannelItem()` tamamlanırsa `OnShovelDone()` `currentTarget.transform.position` üzerinde `NullReferenceException` fırlatır. Çözüm `Shovel.ChannelItem` postfix'inde `base.ChannelItem()` çağırmadan `ItemHit = true` üretmek ve `ResetShovel` / `OnLeaveGame` içinde durumu sıfırlamaktır.
- **`SelectedRecipeBox.recipeLabel` `BestFit` Taşması (`TurkishLocalization`):**
  - Üretim menüsündeki `SelectedRecipeBox.recipeLabel` (`159.1×52.0` kutu) vanilla olarak `BestFit` (`minSize = 20`, `maxSize = 30`) kullanır; `"Basit toplama ağı"` gibi iki kelimelik Türkçe adlar `20 pt` tabanında 2. satıra sarıp dikey kesilir. `ComputeAdjustedBestFitMinSize` yalnızca yükseltilen non-counter `BestFit` metinlerde minimum puntoyu `12`'ye düşürür.
- **3+ Oyuncu Co-op `ChatManager` Röle Mekanizması (`BarrelLootBoost`, `CrewStatusHud`, `SeaChart`):**
  - `ChatManager.SendChatMessage` istemcide yerel yankı ve Host üzerinde diğer istemcilere otomatik tekrar yayını yapmaz; tel protokolleri (`[RSG]`, `[RSC]`, `[RSM]`, `[RSH]`) `Message_IngameChat` (`RPC(Target.Other)` / `SendP2P(HostID)`) + Host üzerinde `RPCExclude` rölesiyle tüm odaya ulaştırılır.

### 2.17. `v3.5.0` `WorldGuid` Kalıcılığı, `Message_Raft` Hız Senkronu, Uzak `Stats.IsDead` Tuzağı & 32 Katman Haritası

- **Kanonik Dünya Kimliği (`SaveAndLoad.WorldGuid` & `RGD_World.RestoreWorld`):**
  - `SaveAndLoad.CurrentGameFileName`, yeni oyunda ilk kayda kadar boş kalır, `SceneEvent.LeaveGame` sırasında temizlenmez ve Client yüklemesi sırasında sonradan değişir.
  - Buna karşılık `RGD_World.worldGuid` (`SaveAndLoad.WorldGuid`) hem Host hem Client üzerinde `RGD_World.RestoreWorld()` içinde aynı `System.Guid` değerine atanır; `SeaChart` yan dosyalarını `world_<guidN>.chart` anahtarıyla kaydedip `SaveAndLoad.SaveWorld` kancasıyla Raft kayıt anında atomik olarak diske yazar.
- **`Message_Raft.Velocity` ve Client Sal Hızı (`Raft.networkVelocity`):**
  - `Message_Raft` kurucusu `Velocity = raft.Velocity.sqrMagnitude` (`int v = (int)(value * 100f)`) yazar; `Raft.SetNetworkProperties` bunu özel `networkVelocity` alanına aktarır. Bu nedenle Client tarafında `raft.Velocity` (`body.velocity`) sıfır kalırken doğrusal hız yedeği `MathF.Sqrt(MathF.Max(0f, networkVelocity))` şeklindedir. `SeaChart v1.3.0` buna ek olarak Host otoriter `[RSM|1|TELEM]` yayını ve `AbsoluteSeaCoordinates` yer değiştirme doğrulamasıyla Host ↔ Client tam eşitliği sağlar.
- **Uzak Oyuncu `Network_Entity.IsDead` (`stat_health.Value <= 0f`) Tuzağı:**
  - `PlayerStats.Update()` pasif can yenilenmesini yalnızca yerel oyuncuda (`playerNetwork.IsLocalPlayer`) çalıştırır ve uzak oyuncuların iyileşmesini diğer istemcilere bildirmez; bu nedenle hayattaki uzak arkadaşların yerel `remote.Stats.stat_health.Value` kopyası biriken hasarla `<= 0f` değerine düşebilir.
  - Gerçek baygınlık durumu uzak oyuncularda yalnızca `Player.IsDead` (`Messages.PlayerKilled` / `StartRespawn` / `OnRespawnComplete`) veya `[RSC|1|S]` canlı senkronuyla okunmalıdır; `Player.OnRespawnComplete` yatak uyanmasında `IsDead = false` güvencesiyle desteklenir.
- **`globalgamemanagers` 32 Katman Haritası (`Semi3DReliefRenderer`):**
  - Gerçek Raft katmanları arasında `BakedBlocks` (birleştirilmiş sal mesh'leri), `Tree` (`15`), `Debris` (`27`), `RaycastInteractable`, `Anchor`, `EverythingRaft`, `Entity`, `LocalPlayer` (`"Players"` değil), `RemotePlayer` ile dışlanması gereken `Water`, `Particles`, `Projectiles`, `MapIgnore`, `BuildQuad`, `HandCamera`, `AzureSkydome` katmanları doğrulanmıştır.

### 2.18. `v3.7.0` `Inventory_Storage_Small` `Sort button` Alt-Nesne Etkileşimi & `PersonController` Bağlam Alanları

- **`Inventory_Storage_Small` `Sort button` → `highlight` (`ButtonSound`) + `Button.m_TargetGraphic` EventSystem Tuzağı (`RaftQoL`):**
  - `sharedassets0.assets` / `level1` ve `Assembly-CSharp.dll` incelemesine göre vanilla `Storage_Small.inventoryPrefab` içindeki `Sort button` hiyerarşisi iki nesneden oluşur:
    - Kök `Sort button`: `[RectTransform, CanvasRenderer, Image(raycastTarget = true), Button, ButtonSound, UiMagnet]`
    - Alt `highlight` (`active = 1`): `[RectTransform, CanvasRenderer, Image(raycastTarget = false), ButtonSound]`
  - Kritik ayrıntı: `Button.m_TargetGraphic`, kök `Image` yerine alt `highlight` nesnesindeki `Image` bileşenine işaret eder; `ButtonSound` ise doğrudan `UnityEngine.EventSystems.IPointerDownHandler.OnPointerDown` ve `IPointerEnterHandler.OnPointerEnter` uygular.
  - Eğer klonlanan butonda `uiButton.targetGraphic.raycastTarget = true` atanırsa `GraphicRaycaster` fare tıklamasını önce üstte çizilen alt `highlight` nesnesine verir; `ExecuteEvents.ExecuteHierarchy(highlight, pointerDownHandler)` alt nesnedeki `ButtonSound`'da durur ve `pointerEvent.pointerPress = highlight` olur. Fare bırakıldığında (`PointerUp`) `GetEventHandler<IPointerClickHandler>(highlight)` üst nesnedeki `Button`'u çözdüğünden `pointerPress == pointerClickHandler` koşulu `false` döner ve `uiButton.onClick` **asla tetiklenmez**.
  - Kalıcı çözüm (`SortButtonHierarchyPolicy`): yalnızca kök `uiButton.gameObject` üzerindeki `Image` için `raycastTarget = true` açılır; `highlight` (`targetGraphic` olsa dahi, çünkü `Selectable.DoStateTransition` renk geçişi için `raycastTarget` gerektirmez) dâhil tüm alt grafikler `raycastTarget = false` yapılır ve kök dışındaki tüm alt nesnelerdeki `ButtonSound`, `EventTrigger`, `UiMagnet`, `Selectable`, `Button` bileşenleri kaldırılır.
- **`PersonController` Bağlam Özellikleri (`SeaChart v1.4.0` — `Semi3DDynamicDirector`):**
  - `Assembly-CSharp.dll` içinde doğrulanan `PersonController` üyeleri:
    - `HasRaftAsParent` (özellik / `get_HasRaftAsParent()`): Oyuncunun sal güvertesine bağlı olup olmadığını bildirir (`RaftDeck` / `OpenSeaSailing` ayrımı).
    - `controllerType` (`public` alan, `ControllerType.Water` / `Ground`): Oyuncunun suda mı yoksa karada/güvertede mi olduğunu belirler (`SurfaceSwim` / `IslandExploration`).
    - `SubmersionState` (özellik / `get_SubmersionState()`, destek alanı `submersionState`, `UltimateWater.SubmersionState.Full`): Oyuncunun tamamen su altına daldığı anı bildirir (`UnderwaterDive` su yüzeyi opaklık sönümü + dinamik yakın kırpma kesiti + batimetrik ortam ışığı tabanı).
    - `sprinting`, `moving` (`public` alanlar): İleri odak kaydırması (`FocusOffsetWorldX/Z`) ve kamera yatış/menzil geçişlerini besler.

### 2.19. `v3.8.0` `Unity.TextMeshPro` `Ellipsis` `0`-Glif İsim Kök Nedeni, 21 Yaratık Durum Makinesi ve `BuffManager` Sağlık Bulguları

- **`Unity.TextMeshPro.dll` `TextMeshProUGUI.GenerateTextMesh` (`Ellipsis` 0-Glif Kırpma Kanıtı):**
  - `TextMeshProUGUI.GenerateTextMesh` içinde tek satırlı metinde (`m_overflowMode == TextOverflowModes.Ellipsis`) karakter yüksekliği `m_maxTextAscender - m_maxLineDescender > rect.height + 0.0001f` koşulunu ilk karakterde (`m_EllipsisInsertionCandidateStack.Count == 0`) tetiklediğinde TMP `characterSubstitution.index = 0; characterSubstitution.unicode = 3u;` (End-of-Text) uygular ve **sıfır glif** çizer — isim tamamen görünmez olur.
  - Gömülü `NotoSemiCondensedRussianRegular` (`RaftTurkishFallback_DynamicSDF`) satır yüksekliği `~1.362 × fontSize` olduğundan (`12.8pt × 1.362 = 17.43 px > 16 px`), `16 px` yükseklikteki ad kutusu oyuncuların tamamında isimlerin %100 görünmez kalmasına neden oluyordu.
  - Ayrıca `ShaderUtilities.GetPadding` decompile doğrulaması TMP'nin `_Underlay*` dolgusunu `extraPadding = false` iken de zaten hesapladığını; `extraPadding = true` ayarınsa tek satırlı kutuda erken dikey kırpmayı artırdığını göstermiştir.
  - Çözüm: her iki sağlık HUD'unda isim kutusu `NameSafeRectHeight = 28f`, `extraPadding = false`, `TextAlignmentOptions.Bottom` ve doğrudan ana barın üst kenarına ortalanmış (`anchoredPosition = (0, -1.0)`) olarak sabitlendi; kısa rozet/can/delta etiketleri `TextOverflowModes.Overflow` kullanır; her iki `FontProvider` `UNDERLAY_ON` sonrası `ShaderUtilities.UpdateShaderRatios(mat)` çağırır ve `EnsureFontReady()` ile geç yüklenen SDF atlas/materyalleri tüm slotlara yeniden bağlar.
- **21 Aktif Yaratık Türü İçin Doğrulanmış Durum Makinesi Alanları (`MobHealthBar v1.2.0`):**
  - `AI_StateMachine_Shark`: `biteRaftState` (`AI_State_Attack_Block_Shark.isBitingRaft`, `.startedBitingBlock`), `targetToAttack`, `diveState` → `BitingRaft` ("Salı Isırıyor" + `MASK_Block` LoS bypass) ve `AggressiveTarget`.
  - `AI_StateMachine_HyenaBoss`: `eatState` → `HealingPhase` ("İyileşiyor"); `AI_StateMachine_Boss_Varuna`: `enemyTarget` + `Network_Entity.IsInvurnerable` → `ArmoredShell` ("Kalkanlı").
  - `AI_NetworkBehaviour_Roach`: `protectionState` → `ArmoredShell`; `AI_StateMachine_PufferFish`: `state_explode` → `ExplosiveHazard` ("Zehirli").
  - `AI_StateMachine_StoneBird`: `dropStoneState`, `target`; `AI_StateMachine_Bear`: `closestTargetPlayer`; `AI_StateMachine_Boar`: `enemyTarget`, `IsCurrentlyFearless`.
  - `Seagull`: `currentState` (`SeagullState.Ruva` → `PeacefulNesting`, `Peck` / `Dive + targetCropplot` → `CropRaider`).
  - `AI_NetworkBehaviour_Domestic`: `IsTamed`, `IsStarving`, `carryScript.carryingPlayer`, `rareMaterialScript.randomizer.lastRandomizedIndex > 0` (`RareVariant`).
- **`BuffManager` Negatif Hasar İyileşmesi & `PlayerStats.hasDeathPrevention` (`CrewStatusHud v1.2.0`):**
  - `BuffManager.HandleBuffs`, sağlık iksirleri/buff etkilerini `Network_Entity.Damage(negativeAmount)` üzerinden uygular; `BuffManager.BuffResult.estimatedDamage` anlık iyileşme/zehir yönünü bildirir.
  - `Network_Entity.Damage` postfix'i hem `MobHealthBar` (ilk darbede `PreSeedAndObserveDamage` + negatif hasar iyileşme izi) hem `CrewStatusHud` (modsuz co-op oyuncuları için `CrewVanillaHealthEstimator`) tarafında gerçek zamanlı beslenir.
  - `CrewStatusExternalApi.TryGetActiveScreenBox` (`[DefaultExecutionOrder(-20)]` → `MobHealthBar [-10]`) ile yaratık barları co-op oyuncu barlarıyla `0 B/frame` çakışmasız ayrıştırılır.

### 2.20. `v3.9.0` `HarvestEverything v1.2.0` Alet Ekosistemi, `ResourceCollector_Shear`, `Hook`/`Throwable` Kilidi, `ParticleManager` Havuzları ve Envanter Taşması

- **`ItemManager.Paths` (`584` Girdi — Kesin `UniqueName` Doğrulaması):**
  - Hasat ganimeti eşyaları: `Plank`, `Plastic`, `Thatch`, `Scrap`, `Stone`, `Clay`, `Sand`, `Dirt`, `Rope`, `VineGoo`, `Nail`, `Bolt`, `Hinge`, `MetalOre`, `CopperOre`, `Glass`, `Seed_Palm`, `Seed_Mango`, `Seed_Banana`, `Seed_Birch`, `Seed_Pine`, `Coconut`, `Mango`, `Banana`.
  - Alet adları: `Axe_Stone`, `Axe`, `Axe_Titanium`, `Hook_Plastic`, `Hook_Scrap`, `Hook_Titanium`, `Machete`, `Shovel` ve **tekil `Shear`** (`Shears` değil).
- **`ResourceCollector_Shear : ResourceCollector : UseableItem : UsableTool`:**
  - Doğrulanan üyeler: `er_shearUse` (`FMODUnity.EventReference`), `Animation_Shear()`, `OnToolDeSelect()` ve `Update()` (`shearAnimator.SetBool("ItemHit", playerNetwork.Animator.anim.GetBool("ItemHit"))`).
  - Taban sınıf `ResourceCollector.ChannelItem()` yalnızca `toolInteractableLayer` / `toolInteractTag` üzerindeki `ResourceRegenerative` (evcil hayvan kırkımı vb.) nesnelerini hedefler; bu nedenle `HarvestEverything` Makas yaması `ResourceRegenerative` ve `AI_NetworkBehaviour` hedeflerine asla müdahale etmez.
- **`Hook` & `Throwable` Su Üstü Kanca Kilidi ve FMOD Ses Kaynakları:**
  - `Hook.Update()`, oyuncu su altındayken veya `playerNetwork.GetMineableItemAtCursor() != null` iken `throwable.IsLocked` alanını kilitler.
  - `Throwable.HandleLocalClient()` `IsLocked` kontrolünü yapıp `needToReleaseBeforeThrow = true` ve `CanThrow` bayrağını yönetir; `Throwable.ResetCanThrow()` `CanThrow = true` yaparak yükleme/atma çemberini sıfırlar — bu sayede su üstünde yakın dekoratif nesne kazıma (`<= 3.35 m`) denize kanca atışını asla engellemez.
  - Doğrulanan alet FMOD alanları: `Hook.eventEmitter_gather` (`FMODUnity.StudioEventEmitter`, `EventReference` alanı), `Throwable.er_Impact`, `Axe.axeSoundEmitter`, `Shovel.er_DigDown` / `dirtParticles`, `MeleeWeapon.er_weaponSwing`.
- **`ParticleManager.PlaySystem` & `level1` `PoolManager` Parçacık Havuzları:**
  - `ParticleManager.PlaySystem` + `level1` içindeki `PoolManager` havuz adları doğrulandı: `ReefPick`, `Particle_TreeBreak`, `Vulture_StoneBreak`, `Particle_DamageDeflect` (log gürültüsünü önlemek için oturum başına bir kez `PoolManager.GetPoolByName` ile yoklanır).
- **`Inventory.AddItem` / `PlayerInventory.DropItem` / `Helper.DropItem` Taşma Güvenliği:**
  - Vanilla `Inventory.AddItem(string, int)`, `localPlayerInventory == this` iken envanter dolduğunda otomatik `DropItem` çağırıp `0` döner; `localPlayerInventory` eşleşmediği durumda artan `leftover > 0` miktarını döndürür. `SafeHarvestGranter`, çift düşürme yapmadan yalnızca `leftover > 0` için `PlayerInventory.DropItem(Item_Base, int)` / `Helper.DropItem(ItemInstance, Vector3, Vector3, bool)` çağırır.
- **`UnityEngine.CoreModule.dll` Sıfır Tahsisli Çoklu Materyal Okuması:**
  - `Renderer.GetSharedMaterials(List<Material>)` imzası doğrulanmıştır; `TargetHierarchyResolver` yeniden kullanılan bir `List<Material>` ile sıfır bellek tahsisli çoklu-materyal ve shader taraması yapar.

---

## 3. Hızlı İnceleme Komutları

Herhangi bir yeni mod tasarlamadan önce sınıf/metod adlarını tahmin etmek yerine doğrudan sorgulayın:

```bash
# Sınıf ara
python3 scripts/inspect-raft.py types -q "Barrel|Crate|Dropper"

# Bir sınıfın tüm alan ve metodlarını gör
python3 scripts/inspect-raft.py show Pickup

# Tüm assembly içinde metod ara
python3 scripts/inspect-raft.py methods -q "AddItem|GetRandom"

# ilspycmd kuruluysa tam C# kaynak kodunu oku
python3 scripts/inspect-raft.py decompile RandomDropper
```
