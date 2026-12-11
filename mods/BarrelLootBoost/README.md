# BarrelLootBoost

**GUID:** `com.mo4tal.raft.barrel-loot-boost`  
**Sürüm:** `1.0.0`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

## Özellikler

Tüm varil çeşitleri (yüzen variller `Pickup_Floating_Barrel`, varsayılan olarak açık olan yüzen kasalar `Pickup_Floating_Box` ve ada/sal kasaları `LandmarkCrate*`) toplandığında **elle toplama**, **kanca (`Hook`)** ve **toplama ağı (`ItemCollector`)** fark etmeksizin tek merkezde aşağıdaki bağımsız bonus tablosunu uygular:

| Kademe | Olasılık | Normal Loot Çarpanı | Pişmiş Sebze | Rastgele Deri | İlişkili Pişmemiş Et | Metal Ingot | Tahta | Plastik |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Kademe 1** | `%5` | `5x` | `+5` (`Cooked_Potato` / `Cooked_Beet`) | — | — | `+1..2` (`MetalIngot`) | `+2` (`Plank`) | `+3` (`Plastic`) |
| **Kademe 2** | `%3` | `7x` | `+5` (`Cooked_Potato` / `Cooked_Beet`) | `+2` (`Leather`) | `+3` (`Raw_GenericMeat`) | `+2..3` (`MetalIngot`) | `+3` (`Plank`) | `+5` (`Plastic`) |
| **Kademe 3** | `%1` | `10x` | `+8` (`Cooked_Potato` / `Cooked_Beet`) | `+5` (`Leather`) | `+5` (`Raw_GenericMeat`) | `+5..8` (`MetalIngot`) | `+5` (`Plank`) | `+8` (`Plastic`) |

> **Önemli Oyun Tasarımı Notu:**
> - Raft'ın ikili (`Assembly-CSharp.dll`) veri tabanında yalnızca tek deri eşyası (`Leather`) vardır; yün ise `Wool` olarak ayrıdır. İlişkili pişmemiş et havuzu `Leather:Raw_GenericMeat` çifti olarak yapılandırılır ve istenirse `.cfg` üzerinden yeni çiftler eklenebilir.
> - Plan (`Blueprint_*`), yemek tarifi (`Recipe_*`) ve şapka gibi istiflenemeyen (`StackSize = 1`) eşyalar varsayılan olarak `1` adet kalır (`MultiplyNonStackableItems = false`).
> - Atılmış eşya kutuları (`Pickup_DropBox`), patlayıcı variller (`ExplosiveBarrel`), tüccar/pazar kasaları ve hikâye kasaları (`Briefcase`, `Safe`) hariç tutulur.

## Multiplayer ve Platform Eşliği

- `PickupObjectManager.RemovePickupItem` toplama işlemini yalnızca toplayan oyuncunun yerel istemcisinde (`IsLocalPlayer`) `Pickup.AddItemToInventory` çağrısına yönlendirir.
- Linux (Proton) Host ve Windows Client aynı `.dll` ve aynı `BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg` dosyasıyla çifte tetiklenme ve desync olmadan çalışır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg`)

İlk çalıştırmada tüm ayarlar otomatik oluşur:
- `[General]`: `Enabled`, `LogBonusTriggers`, `MultiplyNonStackableItems`, `MaxSingleGrantAmount`
- `[Scope]`: `IncludeFloatingBarrels`, `IncludeFloatingCrates`, `IncludeLandmarkCrates`, `ExtraBarrelNamePatterns`
- `[Pools]`: `CookedVegetablePool`, `LeatherMeatPairs`, `MetalIngotItem`, `PlankItem`, `PlasticItem`
- `[Tier1_5x]`, `[Tier2_7x]`, `[Tier3_10x]`: Tüm olasılıklar, çarpanlar ve ekstra miktar aralıkları.
