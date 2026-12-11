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
